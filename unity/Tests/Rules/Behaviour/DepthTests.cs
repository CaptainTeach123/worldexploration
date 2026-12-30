using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    public sealed class DepthTests
    {
        private static readonly WorldMap Map = new WorldMap();

        private static int StepOnRoad(double along) { RoadPoint p = Map.Terrain.Road.At(along); return Depth.StepAt(p.X, p.Z); }

        [Test]
        public void ItsBordersLieAtTheMetresOfThePlan()
        {
            var borders = new List<double>();
            for (double s = 1; s < Map.Terrain.Road.Length; s++) if (StepOnRoad(s) != StepOnRoad(s - 1)) borders.Add(s);
            TestContext.WriteLine(string.Join(", ", borders));
            // Without the first and the last, which are the edges of the sanctuaries. See the test below.
            double[] wanted = { 440, 2125, 2960, 4110, 5280, 6740 };
            Assert.That(borders, Has.Count.EqualTo(wanted.Length + 2));
            for (int i = 0; i < wanted.Length; i++) Assert.That(borders[i + 1], Is.EqualTo(wanted[i]).Within(5));
            Assert.That(new[] { 50.0, 300, 1500, 2500, 3500, 4500, 6000, 6900 }.Select(StepOnRoad), Is.EqualTo(new[] { 0, 1, 2, 3, 4, 3, 2, 1 }));
        }

        [Test]
        public void KnownPlacesLieInTheirSteps()
        {
            int At(string id) { Landmark l = Map.FindLandmark(id)!; return Depth.StepAt(l.X, l.Z); }
            Assert.That((At("gravehaven"), At("abbey"), At("lastlight"), At("bridge")), Is.EqualTo((0, 0, 1, 4)));
            foreach (Landmark l in Map.Landmarks) TestContext.WriteLine($"{l.Name}: {Depth.NameOf(Depth.StepAt(l.X, l.Z))}, {Depth.Metres(l.X, l.Z):0} m out");
        }

        /// <summary>Hallowed is what the wards protect, and nothing else.</summary>
        [Test]
        public void HallowedGroundIsTheGroundOfTheSanctuaries()
        {
            Assert.That(Depth.Abbey.DistanceTo(Map.Terrain.Abbey), Is.LessThan(1e-9));
            var random = new Random(3);
            for (int i = 0; i < 200000; i++)
            {
                bool abbey = i % 2 == 0;
                double x = (abbey ? 40 : 0) + (random.NextDouble() - 0.5) * 300, z = (abbey ? -4790 : 0) + (random.NextDouble() - 0.5) * 300;
                bool hallowed = Depth.StepAt(x, z) == 0;
                Assert.That(hallowed, Is.EqualTo(Map.IsSanctuary(x, z)), $"{x} {z}");
                Assert.That(Depth.Metres(x, z) == 0, Is.EqualTo(hallowed));
            }
        }

        [Test]
        public void EveryThreadGivesTheSameAnswer()
        {
            (double X, double Z)[] places = Enumerable.Range(0, 50000).Select(i => (Noise.Hash(i, 1) * 3000 - 1500, Noise.Hash(i, 2) * -6000 + 500)).ToArray();
            int[] alone = places.Select(p => Depth.StepAt(p.X, p.Z)).ToArray(), together = new int[places.Length];
            Parallel.For(0, places.Length, i => together[i] = Depth.StepAt(places[i].X, places[i].Z));
            Assert.That(together, Is.EqualTo(alone));
            foreach (DepthBorder b in Depth.Borders)
            {
                Assert.That((Depth.StepAt(0, -b.CityRadius + 0.01), Depth.StepAt(0, -b.CityRadius - 0.01)), Is.EqualTo((b.Step, b.Step + 1)));
                Assert.That((Depth.StepAt(40, -4790 + b.AbbeyRadius - 0.01), Depth.StepAt(40, -4790 + b.AbbeyRadius + 0.01)), Is.EqualTo((b.Step, b.Step + 1)));
            }
        }

        [Test]
        public void ItOnlyGrowsWorseOutwards()
        {
            Assert.That(Enumerable.Range(0, 5).Select(Depth.NameOf), Is.Unique);
            Assert.That(Depth.Of(0).Bodies, Is.Zero, "Nothing rises on hallowed ground.");
            for (int i = 1; i <= Depth.Deepest; i++)
            {
                DepthNumbers n = Depth.Of(i);
                Assert.That(n.Edge1 + n.Edge2 + n.Edge3, Is.EqualTo(1).Within(1e-9));
                if (i == 1) continue;
                DepthNumbers m = Depth.Of(i - 1);
                foreach ((double now, double before) in new[] { (n.SmallHealth, m.SmallHealth), (n.LeaderHealth, m.LeaderHealth), (n.Harm, m.Harm), (n.Bodies, m.Bodies), (n.Siege, m.Siege), (n.Nerve, m.Nerve), (n.Worth, m.Worth), (n.Coin, m.Coin), (n.Materials, m.Materials), (n.Iron, m.Iron), (n.Charms, m.Charms), (n.Piece, m.Piece), (n.TwoQualities, m.TwoQualities), (n.Named, m.Named) }) Assert.That(now, Is.GreaterThan(before));
                foreach ((double now, double before) in new[] { (n.Pause, m.Pause), (n.Stands, m.Stands), (n.LandingGap, m.LandingGap), (n.WavePause, m.WavePause), (n.Opening, m.Opening) }) Assert.That(now, Is.LessThan(before));
                Assert.That((n.Turns >= m.Turns, n.LetsGo >= m.LetsGo, n.TeachesBelow >= m.TeachesBelow), Is.EqualTo((true, true, true)));
            }
        }
    }
}
