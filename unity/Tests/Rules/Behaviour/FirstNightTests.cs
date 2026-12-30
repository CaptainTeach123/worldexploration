using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>The first beast is a warning, running away works, and a night by the fire need not be sat through.</summary>
    public sealed class FirstNightTests
    {
        private static IEnumerable<CounselEvent> Advice(Bot b) => b.Events.OfType<CounselEvent>();

        [TestCaseSource(nameof(Kinds))]
        public void TheFirstBeastKillsNobodyWhoOnlyStandsThere(CreatureKind kind)
        {
            GameServer s = World.Server(new DayCycle(3, 1, 3000), 5);
            Bot a = Bot.Join(s, "New", null, CallingId.Cook);
            RoadPoint at = World.Map.Terrain.Road.At(1700); a.Dev("tp", at.X, at.Z); s.Run(1);
            a.Dev($"meet {kind.Name()}", 0, 10);
            s.Run(150, () => { if (s.TickCount % 15 == 0) a.Move(0, 0); });
            Assert.That(a.Death, Is.Null);
            Assert.That(a.Self.Health, Is.InRange(Gentle.Leaves, 60), "it was a beast all the same");
            Assert.That(s.BeastOf(kind).Asleep, "and it has gone");
            Assert.That(s.Player(a).Encounters, Is.EqualTo(1));
            Assert.That(Advice(a).Select(e => e.Text), Has.Some.Contains(Counsel.Of(kind).Escape).And.Some.EqualTo(Counsel.LetGo));
            // The next one is met as it is.
            s.Player(a).Health = 100;
            a.Dev($"summon {kind.Name()}", 0, 10);
            s.Run(200, () => { if (a.Death == null && s.TickCount % 15 == 0) a.Move(0, 0); });
            Assert.That(a.Death, Is.Not.Null);
        }

        private static IReadOnlyList<CreatureKind> Kinds => Names.Creatures.All;

        [Test]
        public void WhoeverHurtsTheFirstOneEnoughDrivesItOffForTheNight()
        {
            GameServer s = World.Server(new DayCycle(3, 1, 3000), 5);
            Bot a = Bot.Join(s, "New");
            RoadPoint at = World.Map.Terrain.Road.At(1700); a.Dev("tp", at.X, at.Z); s.Run(1);
            a.Dev("meet hound", 0, 10); s.Run(4);
            Beast b = s.BeastOf(CreatureKind.Hound);
            Assert.That(b.IsGentle && b.HasMet);
            s.Wound(b, s.Player(a), b.FullHealth, WeaponId.Sword, false, 0.1);
            s.Run(400);
            Assert.That((b.Asleep, s.Slain.Count), Is.EqualTo((true, 0)));
            Assert.That(Advice(a).Last().Text, Is.EqualTo(Counsel.DrivenOff));
        }

        [Test]
        public void AFireHoldsTheFirstHuntOffForTheWholeNightAndTheNextOnlyForAWhile()
        {
            int met = 0, nights = 0, warned = 0;
            for (uint seed = 1; seed < 9; seed++)
            {
                GameServer s = new GameServer(World.Map, new GameServerOptions { Seed = seed, AllowDevCommands = true }.OldNight());
                Bot a = Bot.Join(s, "Camper");
                a.Dev("road", 1700); a.Dev("give wood", 12); a.Dev("time", DayCycle.Default.Daylight / DayCycle.Default.Length - 0.01); s.Run(1);
                a.Send(new CampMessage()); s.Run(1);
                double left = (1 - s.Clock.Time) * s.Clock.Cycle.Length + 3;
                s.Run(left, () => { if (s.TickCount % 900 == 0) { EntityState? f = a.Entities.Where(e => e.Kind == EntityKind.Fire).Cast<EntityState?>().FirstOrDefault(); if (f != null) a.Send(new InteractMessage(f.Value.Id)); s.Player(a).Pack[ItemId.Wood] = 12; } });
                nights++;
                if (Advice(a).Any(e => e.Title == "Something has found you")) warned++;
                Assert.That(a.Events.OfType<BeastEvent>(), Is.Empty, $"seed {seed}");
                if (!s.Player(a).WasSheltered) continue;
                Assert.That(Advice(a).Last().Text, Is.EqualTo(Counsel.Waited));
                met++;
            }
            TestContext.WriteLine($"{nights} first nights by a fire, {warned} with a hunt, {met} times it waited until morning");
            Assert.That(warned, Is.GreaterThan(2));
            Assert.That(met, Is.GreaterThan(1));
        }

        [Test]
        public void TheSignsTellWhatIsComingAndWhatItCannotBear()
        {
            for (uint seed = 1; seed < 12; seed++)
            {
                GameServer s = new GameServer(World.Map, new GameServerOptions { Seed = seed, AllowDevCommands = true }.OldNight());
                Bot a = Bot.Join(s, "Walker");
                a.Dev("road", 1500); a.Dev("time", DayCycle.Default.Daylight / DayCycle.Default.Length - 0.01); s.Run(1);
                s.Run(330);
                if (!a.Events.OfType<BeastEvent>().Any()) continue;
                string[] told = Advice(a).Select(e => e.Text).ToArray();
                Assert.That(told.Take(2), Is.EqualTo(new[] { Counsel.Of(CreatureKind.Hound).Shelter, Counsel.Of(CreatureKind.Hound).Weakness }));
                Assert.That(a.Events.OfType<LoreEvent>().Select(l => (l.Lesson.Entry, l.Lesson.Line)), Does.Contain((LoreId.Hound, 3)));
                Assert.That(s.BeastOf(CreatureKind.Hound).IsGentle);
                double first = a.Events.FindIndex(e => e is CounselEvent), meet = a.Events.FindIndex(e => e is BeastEvent);
                Assert.That(first, Is.LessThan(meet));
                return;
            }
            Assert.Fail("Nothing ever came.");
        }

        [Test]
        public void AdviceIsTrueInTheJournalAndNamesOnlyActionsThatExist()
        {
            foreach (Counsel c in Counsel.All)
            {
                Assert.That(Lore.Entries[(int)c.Lesson.Entry].Lines[c.Lesson.Line].Reliable, c.Beast.ToString());
                Assert.That(c.Lesson.Entry.ToString(), Is.EqualTo(c.Beast.ToString()));
            }
        }

        [TestCaseSource(nameof(Kinds))]
        public void WhoeverOnlyRunsIsLetGo(CreatureKind kind)
        {
            GameServer s = World.Server(new DayCycle(3, 1, 3000), 5);
            Bot a = Bot.Join(s, "Runner");
            a.Dev("road", kind == CreatureKind.Marrow ? 2900 : 2000); s.Run(1);
            a.Dev($"summon {kind.Name()}", 0, 9); s.Run(2);
            Beast b = s.BeastOf(kind);
            b.Meet();
            double from = s.Now;
            Road road = World.Map.Terrain.Road;
            s.Run(90, () =>
            {
                s.Player(a).Health = 100;
                road.TryNearest(a.Self.Body.X, a.Self.Body.Z, out RoadHit hit);
                RoadPoint to = road.At(hit.Along + 6);
                a.Move(Math.Sin(GameMath.Heading(to.X - a.Self.Body.X, to.Z - a.Self.Body.Z)), Math.Cos(GameMath.Heading(to.X - a.Self.Body.X, to.Z - a.Self.Body.Z)), Buttons.Sprint);
            });
            BeastEvent? off = a.Events.OfType<BeastEvent>().FirstOrDefault(e => e.Deed == BeastDeed.BreakOff);
            Assert.That(off, Is.Not.Null, $"{kind} never let go");
        }

        // --- Rest ---

        private static Bot AtFire(GameServer s, string name, double along = 1200)
        {
            Bot a = Bot.Join(s, name);
            a.Dev("road", along); a.Dev("give wood", 12); s.Run(0.5);
            return a;
        }

        [Test]
        public void TheNightGoesByQuicklyForWhoeverKneelsByAFire()
        {
            GameServer s = new GameServer(World.Map, new GameServerOptions { Seed = 3, AllowDevCommands = true, Hunts = false }.OldNight());
            Bot a = AtFire(s, "Sleeper");
            a.Dev("time", 0.62); a.Dev("weather clear"); a.Send(new CampMessage()); s.Run(0.5);
            double food = a.Self.Food, light = a.Find(e => e.Kind == EntityKind.Fire).Light!.Value;
            for (int i = 0; i < 60; i++) { a.Move(0, 0, Buttons.Crouch); s.Tick(); }
            Assert.That(a.Self.IsResting);
            double time = s.Clock.Time;
            s.Run(10);
            double passed = (s.Clock.Time - time) * s.Clock.Cycle.Length;
            Assert.That(passed, Is.EqualTo(10 * GameServer.RestHaste).Within(1));
            Assert.That(a.Find(e => e.Kind == EntityKind.Fire).Light!.Value, Is.EqualTo(light - (passed + 2.5) / s.Pace.FireFuelMax).Within(0.03), "the wood burns as in any night");
            Assert.That(food - a.Self.Food, Is.EqualTo(passed * s.Pace.HungerDrain / 2).Within(0.5), "and hunger is halved");
            // One step ends it.
            a.Move(0, 1); s.Run(0.3, () => a.Move(0, 1));
            Assert.That(a.Self.IsResting, Is.False);
            time = s.Clock.Time; s.Run(5);
            Assert.That((s.Clock.Time - time) * s.Clock.Cycle.Length, Is.EqualTo(5).Within(0.1));
        }

        [Test]
        public void NobodyRestsWhileACompanionIsUpOrSomethingIsOutThere()
        {
            GameServer s = new GameServer(World.Map, new GameServerOptions { Seed = 3, AllowDevCommands = true }.OldNight());
            Bot a = AtFire(s, "One"), b = AtFire(s, "Two");
            a.Dev("time", 0.62); a.Dev("hush"); a.Send(new CampMessage()); s.Run(0.5);
            for (int i = 0; i < 60; i++) { a.Move(0, 0, Buttons.Crouch); s.Tick(); }
            double time = s.Clock.Time; s.Run(5);
            Assert.That(a.Self.IsResting);
            Assert.That((s.Clock.Time - time) * s.Clock.Cycle.Length, Is.EqualTo(5).Within(0.1), "the other one is awake");
            for (int i = 0; i < 60; i++) { b.Move(0, 0, Buttons.Crouch); s.Tick(); }
            time = s.Clock.Time; s.Run(5);
            Assert.That((s.Clock.Time - time) * s.Clock.Cycle.Length, Is.GreaterThan(20));
            a.Dev("summon hound", 0, 30); s.Run(0.2);
            Assert.That(a.Self.IsResting || b.Self.IsResting, Is.False);
        }
    }
}
