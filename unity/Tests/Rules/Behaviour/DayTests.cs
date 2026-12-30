using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>A day of twelve minutes, and everything whose length follows from it.</summary>
    public sealed class DayTests
    {
        private static readonly DayCycle Day = DayCycle.Default;

        [Test]
        public void LastsTwelveMinutesInFourParts()
        {
            Assert.That(new[] { Day.Dawn, Day.Day, Day.Twilight, Day.Night, Day.Length }, Is.EqualTo(new double[] { 45, 315, 75, 285, 720 }));
            var clock = new DayClock(Day);
            Assert.That((clock.Sunrise, clock.Dusk, clock.Nightfall), Is.EqualTo((0.0625, 0.5, 435 / 720.0)));
            clock.Time = 0.03;
            Assert.That((clock.IsDawn, clock.Phase, Hour.At(clock).Part), Is.EqualTo((true, DayPhase.Day, DayPart.Dawn)));
        }

        [Test]
        public void GrowsLightWithoutAStepAllTheWayRound()
        {
            var clock = new DayClock(Day);
            double Light(double t) => DayClock.DaylightAt(t - Math.Floor(t), clock.Sunrise, clock.Dusk, clock.Nightfall);
            for (double t = 0; t < 1; t += 0.001) Assert.That(Light(t + 0.001), Is.EqualTo(Light(t)).Within(0.07), $"at {t:F3}");
            Assert.That((Light(0.2), Light(0.75), Light(0.5)), Is.EqualTo((1.0, 0.0, 1.0)));
            Assert.That(Light(0.02), Is.InRange(0.35, 0.8));
        }

        [TestCase(1)]
        [TestCase(3.75)]
        public void OilWoodAndFoodFollowFromTheLengthOfTheDay(double times)
        {
            // The same must hold on a server that somebody has set to a day of 45 minutes.
            var c = new DayCycle(45 * times, 315 * times, 75 * times, 285 * times);
            Pace p = Pace.Of(c);
            Assert.That(p.LanternLasts / c.Night, Is.InRange(1.05, 1.35), "a full lantern lasts one night and a little more");
            Assert.That(p.FirePerWood * 5, Is.EqualTo(c.Night).Within(1e-9), "a camp of five pieces lasts one night");
            Assert.That(p.FireFuelMax, Is.EqualTo(c.Night).Within(1e-9));
            Assert.That(p.BellyLasts, Is.EqualTo(2 * c.Length).Within(1e-9), "a full belly lasts two days");
            Assert.That(p.SatedFor(Items.Get(ItemId.Pottage).Food!), Is.EqualTo(c.Length).Within(1e-9), "a cooked meal holds hunger off for a day");
            Assert.That(p.TripwireLasts, Is.EqualTo(c.Twilight + c.Night).Within(1e-9));
            Assert.That(p.OmensMost + p.HuntWaitMost, Is.LessThan(c.Twilight + c.Night * 0.6), "a beast that comes leaves time to meet it");
        }

        [Test]
        public void ALanternLitAtNightfallStillBurnsAtDawnAndACampOfFiveAsWell()
        {
            GameServer s = World.Server(hunts: false);
            Bot a = Bot.Join(s, "Lamp");
            a.Dev("weather clear"); a.Dev("road", 1240); a.Dev("give wood", 9); a.Dev("time", s.Clock.Nightfall); s.Run(0.3);
            a.Send(new LanternMessage()); a.Send(new CampMessage()); s.Run(0.2);
            for (int i = 0; i < 2; i++) { a.Send(new InteractMessage(a.Find(e => e.Kind == EntityKind.Fire).Id)); s.Run(0.2); }
            s.Run(Day.Night - 3);
            Assert.That(s.Clock.Phase, Is.EqualTo(DayPhase.Night));
            Assert.That(a.Self.LanternLit && a.Self.Oil > 5);
            Assert.That(a.Sees(e => e.Kind == EntityKind.Fire && e.Light > 0));
            s.Run(Day.Night * 0.4);
            Assert.That(a.Self.LanternLit, Is.False);
            Assert.That(a.Sees(e => e.Kind == EntityKind.Fire && e.Light > 0), Is.False);
        }

        [Test]
        public void TollsThroughDuskAndChangesTheWeatherAFewTimesADay()
        {
            GameServer s = World.Server(seed: 5, hunts: false);
            Bot a = Bot.Join(s, "Ear");
            // Within earshot of the cathedral, and too far away for anybody in the city to be simulated for ten days.
            a.Dev("tp", 0, -380);
            int changes = 0, days = 10;
            Weather was = s.Weather;
            var wet = new List<double>();
            s.Run(days * Day.Length, () => { if (s.Weather != was) { was = s.Weather; changes++; } wet.Add(s.WeatherSystem.Wetness); });
            double strokes = a.Events.OfType<SoundEvent>().Count(e => e.Sound == "bell" && e.Z > 30) / (double)days;
            TestContext.WriteLine($"{strokes} strokes in a dusk, {changes / (double)days} changes of weather in a day, wetness {wet.Min():F2} to {wet.Max():F2}");
            Assert.That(strokes, Is.InRange(3, 9));
            Assert.That(changes / (double)days, Is.InRange(2, 8));
            Assert.That((wet.Min() < 0.25, wet.Max() > 0.9), Is.EqualTo((true, true)), "it must get wet and dry again");
        }

        [Test]
        public void PursesFillOverThreeDaysAndAnInsultIsRememberedForTwo()
        {
            GameServer s = World.Server(hunts: false);
            Bot m = Bot.Join(s, "Seller", null, CallingId.Merchant);
            m.Dev("tp", World.Inn.X, World.Inn.Z); m.Dev("give stew", 6); s.Run(0.5);
            Townsperson bram = s.Townspeople.First(n => n.Info.Id == "innkeep");
            s.Visit(m, World.Bram);
            for (int i = 0; i < 6; i++) { m.Send(new SellMessage(bram.Id, ItemId.Stew)); s.Run(0.1); }
            int left = m.Shop.Purse;
            Assert.That(left, Is.LessThan(Prices.DailyPurse - 40));
            var save = new List<int>();
            for (int day = 1; day <= 4; day++) { s.Clock.Day++; s.Run(0.1); s.Visit(m, World.Bram); save.Add(m.Shop.Purse); }
            Assert.That(save[0], Is.EqualTo(Math.Min(Prices.DailyPurse, left + s.Pace.PursePerDay)));
            Assert.That(save[3], Is.EqualTo(Prices.DailyPurse));

            ServerPlayer p = s.Player(m);
            p.Deals["innkeep"] = new Deal(s.Clock.Day, 0, true, true);
            double Price() { s.Visit(m, World.Bram); return m.Shop.Stock.First(l => l.Goods.Equals(ItemId.Oil)).Price; }
            double dear = Price();
            s.Clock.Day++; Assert.That(Price(), Is.EqualTo(dear), "still sour on the next day");
            s.Clock.Day++; Assert.That(Price(), Is.LessThan(dear), "forgiven on the day after");
        }

        // --- Sunrise on a fight ---

        [Test]
        public void AFightGoesOnAfterSunriseWeakerAndEndsWhenTheRoadIsEmpty()
        {
            GameServer s = World.Server(new DayCycle(40, 0.2, 60));
            Bot a = Bot.Join(s, "Prey");
            a.Dev("road", 1240); a.Dev("time", 0.6); s.Run(2); a.Dev("summon hound", 0, 8);
            Beast b = s.BeastOf(CreatureKind.Hound);
            b.States.Go(Fight.Close); s.Run(2, () => s.Player(a).Health = 100);
            Assert.That(b.HasMet && !b.Asleep);
            a.Dev("time", 0.9999); s.Run(0.3);
            Assert.That((s.Clock.Phase, b.IsInSun, b.Asleep), Is.EqualTo((DayPhase.Day, true, false)));
            Assert.That(b.Openness, Is.GreaterThanOrEqualTo(Hunting.SunWound));
            Assert.That(b.States.Current, Is.Not.EqualTo(Fight.Leave));
            // Whoever is far enough away has survived it.
            a.Dev("road", 1240 + 60); s.Run(9);
            Assert.That(b.Asleep);
            Assert.That(s.Director.Awake, Is.Null);
        }

        [Test]
        public void ABeastThatHasNotShownItselfGoesAtFirstLight()
        {
            GameServer s = World.Server(new DayCycle(40, 0.2, 60));
            Bot a = Bot.Join(s, "Prey");
            a.Dev("road", 1240); a.Dev("time", 0.6); s.Run(2);
            Beast b = s.BeastOf(CreatureKind.Hound);
            RoadPoint p = World.Map.Terrain.Road.At(1240);
            b.Wake(p.X + 70, p.Z); s.Director.Force(b);
            a.Dev("time", 0.9999); s.Run(8);
            Assert.That(b.Asleep);
        }
    }
}
