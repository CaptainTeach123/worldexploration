using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>What townsfolk do with one another: meetings, the noon bell, a funeral that passes, and the rain.</summary>
    public sealed class TownStreetTests
    {
        private static readonly WorldMap Map = new WorldMap();
        private static readonly TownPlan Plan = TownPlan.Of(Map);

        private static (GameServer, Bot) Day(int day, double seconds)
        {
            var s = new GameServer(Map, new GameServerOptions { Seed = 7, AllowDevCommands = true, Hunts = false });
            Bot a = Bot.Join(s, "Watcher");
            s.Clock.Day = day; s.Clock.Time = seconds / DayCycle.Default.Length; s.Run(0.5);
            return (s, a);
        }

        private static bool IsAt(GameServer s, double seconds) => Math.Abs(s.Clock.Seconds - seconds) < 0.02;

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void AtLeastADozenMeetingsAreKeptEveryDay(int day)
        {
            (GameServer s, Bot _) = Day(day, 1);
            var halves = new HashSet<string>();
            int apart = 0, together = 0;
            var acts = new HashSet<string>();
            s.Run(420, () =>
            {
                Townsperson[] busy = s.Townspeople.Where(t => !t.Indoors).ToArray();
                foreach (Townsperson t in busy) acts.Add(t.Act);
                foreach (Townsperson t in busy.Where(t => t.Act == Pastime.Converse || t.Act == Pastime.Whisper || t.Act == Pastime.Comfort))
                {
                    Townsperson other = busy.Where(o => o != t).OrderBy(o => GameMath.Distance(o.X, o.Z, t.X, t.Z)).First();
                    if (other.Act == Pastime.HalfOf(t.Act)) { together++; if (Math.Abs(other.ActSince - t.ActSince) > 0.2) apart++; }
                }
            });
            int met = ((TownFolk)s.TownOf).Meetings;
            TestContext.WriteLine($"day {day}: {met} meetings, {acts.Count} different acts");
            Assert.That(met, Is.GreaterThanOrEqualTo(12));
            Assert.That(together, Is.GreaterThan(1000));
            Assert.That(apart, Is.LessThan(together / 20), "both halves run at the same time");
            Assert.That(acts.Count, Is.GreaterThan(30));
        }

        [Test]
        public void NoTwoDaysAreTheSameForACitizen()
        {
            foreach (string id in new[] { "folk0", "folk5", "folk10", "folk15", "folk20", "folk4" })
            {
                Timetable t = Plan.WithPeople().Timetables.First(x => x.Who.Id == id);
                string[] days = Enumerable.Range(1, 3).Select(d => string.Join(",", t.For(d, Weather.Clear).Duties.SelectMany(q => q.Stops).Select(q => q.Act + q.At))).ToArray();
                Assert.That(days.Distinct().Count(), Is.EqualTo(3), id);
                Assert.That(t.For(4, Weather.Clear), Is.SameAs(t.For(1, Weather.Clear)));
            }
        }

        [Test]
        public void AtNoonEverybodyStandsStillAndThenGoesOn()
        {
            (GameServer s, Bot _) = Day(3, TownDay.Noon.In(DayCycle.Default) - 5);
            int walking = 0, still = 0, honour = 0;
            s.Run(16, () =>
            {
                double since = s.Clock.Seconds - TownDay.Noon.In(DayCycle.Default);
                int now = s.Townspeople.Count(t => !t.Indoors && t.Speed > 0.3);
                if (since < -1) walking = Math.Max(walking, now);
                if (since > 2.5 && since < 5) { still = Math.Max(still, now); honour = Math.Max(honour, s.Townspeople.Count(t => t.Act == Pastime.Cross || t.Act == Pastime.LookUp)); }
                if (since > 9.5) walking = Math.Max(walking, now);
            });
            Assert.That(walking, Is.GreaterThan(6));
            Assert.That(still, Is.LessThan(4), "only those in a doorway go on");
            Assert.That(honour, Is.GreaterThan(12));
        }

        [Test]
        public void TheyLetAFuneralPass()
        {
            (GameServer s, Bot _) = Day(1, 125);
            var bowed = new HashSet<string>();
            CrowdPlan plan = new CrowdPlanner(new WorldMap()).Solemn(1, s.WildSeed, DayCycle.Default);
            double nearest = double.PositiveInfinity;
            s.Run(100, () =>
            {
                double t = TownDay.Moving(s.Clock.Seconds, DayCycle.Default);
                foreach (Townsperson n in s.Townspeople.Where(n => !n.Indoors))
                {
                    if (n.Act == Pastime.Cross || n.Act == Pastime.Mourn) bowed.Add(n.Info.Id);
                    foreach (CrowdMember m in plan.Members) if (!m.IsHidden(t) && m.LegAt(t) == 0) { GroundPoint p = m.PlaceAt(t, out _); nearest = Math.Min(nearest, p.DistanceTo(n.X, n.Z)); }
                }
            });
            TestContext.WriteLine($"{bowed.Count} bowed, nearest {nearest:F2} m");
            Assert.That(bowed.Count, Is.GreaterThan(5));
            Assert.That(nearest, Is.GreaterThan(0.45), "nobody stands in its way");
        }

        [Test]
        public void TheCrierNamesWhatTheDayBrings()
        {
            (GameServer s, Bot a) = Day(1, 84);
            Townsperson crier = s.Townspeople.First(n => n.Info.Id == "folk15");
            a.Events.Clear();
            s.Run(34, () => { if (s.TickCount % 30 == 0) a.Dev("tp", -3.2, 5.5); });
            string[] said = a.Events.OfType<SayEvent>().Where(e => e.Speaker == crier.Id).Select(e => e.Text).ToArray();
            Assert.That(said.Length, Is.GreaterThan(1)); Assert.That(said.Any(t => t.Contains("coffin")));
        }

        [Test]
        public void RainSendsCitizensUnderARoofAndAStormEverybodyWhoNeedNotBeOut()
        {
            (GameServer s, Bot a) = Day(2, 150);
            int before = s.Townspeople.Count(n => !n.Indoors);
            a.Dev("weather storm"); s.Run(110);
            int storm = s.Townspeople.Count(n => !n.Indoors);
            Assert.That(before - storm, Is.GreaterThan(9), $"{before} before and {storm} in the storm");
            Assert.That(s.Townspeople.Where(n => n.Info.IsChild).All(n => n.Indoors));
            a.Dev("weather clear"); s.Run(60);
            Assert.That(s.Townspeople.Count(n => !n.Indoors), Is.GreaterThan(storm + 5), "and they come out again");
        }
    }
}
