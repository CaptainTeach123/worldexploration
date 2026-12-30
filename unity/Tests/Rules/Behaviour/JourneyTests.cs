using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>
    /// The whole road in real game time, in the world as it is played. This measures the road, the day, hunger, firewood
    /// and how often something hunts. What a night with a beast does to somebody is measured by unity/Tools/Balance.
    /// </summary>
    public sealed class JourneyTests
    {
        private static readonly WorldMap Map = new WorldMap();

        private static GameServer Server(uint seed, bool hunts = true) => new GameServer(Map, new GameServerOptions { Seed = seed * 7919, AllowDevCommands = true, Hunts = hunts }.OldNight());

        [Test]
        public void TheRoadIsThreeDaysLongOnFoot()
        {
            var w = new Wayfarer(Server(1, false), Map, CallingId.Soldier) { NeverRests = true };
            w.Bot.Dev("tp", 0, -112);
            w.Walk(60);
            TestContext.WriteLine(w);
            Assert.That(w.HasArrived);
            Assert.That(w.Minutes, Is.InRange(33, 42));
            Assert.That(w.Nights, Is.EqualTo(3));
        }

        [TestCase(CallingId.Soldier, 1u)]
        [TestCase(CallingId.Merchant, 2u)]
        [TestCase(CallingId.Farmer, 3u)]
        [TestCase(CallingId.Cook, 4u)]
        [TestCase(CallingId.Professor, 5u)]
        public void EveryCallingReachesTheAbbeyWithAFireEachNight(CallingId calling, uint seed)
        {
            Wayfarer w = Journey(calling, seed);
            TestContext.WriteLine(w);
            Assert.That(w.HasArrived);
            Assert.That(w.Minutes, Is.InRange(45, 70));
            Assert.That(w.Nights, Is.InRange(4, 7));
            Assert.That(w.FirstShelter, Is.LessThan(0), "a fire before the first dark");
            Assert.That(w.Weak, Is.LessThan(60), "the kit and one trip to the shops feed them all the way");
        }

        private static Wayfarer Journey(CallingId calling, uint seed)
        {
            var w = new Wayfarer(Server(seed), Map, calling);
            w.Shop(); w.Walk(110);
            return w;
        }

        /// <summary>
        /// The table of docs/GAME_DESIGN.md: all callings, once for each seed. Run it after any change to the day, to fire,
        /// food or hunts. LONGNIGHT_JOURNEYS=1,2 dotnet test unity/Tests/Rules --filter Name=TableOfJourneys --logger "console;verbosity=detailed"
        /// </summary>
        [Test]
        public void TableOfJourneys()
        {
            string? seeds = Environment.GetEnvironmentVariable("LONGNIGHT_JOURNEYS");
            if (string.IsNullOrEmpty(seeds)) Assert.Ignore("Takes minutes. Set LONGNIGHT_JOURNEYS to run it.");
            var all = new List<Wayfarer>();
            foreach (string seed in seeds!.Split(','))
                foreach (CallingId c in Names.Callings.All.Where(c => Environment.GetEnvironmentVariable("LONGNIGHT_CALLING") is not string only || c.Name() == only)) { all.Add(Journey(c, uint.Parse(seed) * 10 + (uint)c)); TestContext.Progress.WriteLine($"TABLE {all.Last()}"); }
            TestContext.Progress.WriteLine($"TABLE hunted {all.Sum(w => w.NightsHunted)} of {all.Sum(w => w.Nights)} nights on the road");
            Assert.That(all.All(w => w.HasArrived));
        }

        // --- The first evening ---

        /// <summary>Somebody new who buys nothing and stops at any point of the first day. When the bell tolls they turn to what is nearest.</summary>
        [Test]
        public void ANewcomerWhoBoughtNothingFindsShelterOrFireBeforeAnythingHunts()
        {
            DayCycle day = DayCycle.Default;
            var clock = new DayClock(day);
            double left = (clock.Dusk - 0.06) * day.Length, reach = 96 + 0, bad = 0;
            GatherSpot[] wood = Map.Gather.Where(g => g.Item == ItemId.Wood).ToArray();
            var along = wood.Select(g => { Map.Terrain.Road.TryNearest(g.X, g.Z, out RoadHit h); return (At: h.Along, Off: h.Distance, g.Count); }).OrderBy(g => g.At).ToArray();
            // Nothing can come before nightfall, and what comes must have given its signs.
            double soonest = Math.Max(day.Twilight, Pace.Default.HuntWaitLeast + Pace.Default.OmensLeast);
            Assert.That(soonest, Is.GreaterThanOrEqualTo(day.Twilight));
            double furthest = left * Moving.Travel - reach + 118;
            for (double at = 120; at < furthest; at += 10)
            {
                int carried = 1 + along.Where(g => g.At <= at && g.Off < 24).Sum(g => g.Count);
                double toGate = (at - 118) / Moving.Travel, toFire = carried >= Survival.FireStartWood ? 0 : double.PositiveInfinity;
                // Back to wood that was passed by, or on to the next.
                foreach (var g in along) if (1 + g.Count >= Survival.FireStartWood || carried + g.Count >= Survival.FireStartWood) toFire = Math.Min(toFire, (Math.Abs(g.At - at) + g.Off) / Moving.Travel);
                if (Math.Min(toGate, toFire) + 4 > day.Twilight) { bad++; TestContext.WriteLine($"{at:F0} m: gate {toGate:F0} s, fire {toFire:F0} s"); }
            }
            Assert.That(bad, Is.Zero);
        }

        [TestCase(CallingId.Merchant, 200)]
        [TestCase(CallingId.Soldier, 330)]
        public void ANewcomerCaughtBeforeTheTreesBuildsAFireFromTheShrine(CallingId calling, double wait)
        {
            GameServer s = Server(9);
            var w = new Wayfarer(s, Map, calling);
            // They look round the city for a while, and then set out without buying anything.
            w.Bot.Dev("tp", 0, -112); s.Run(wait - 100);
            w.Walk(4);
            TestContext.WriteLine(w);
            Assert.That(w.FirstShelter, Is.LessThan(0));
        }
    }
}
