using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>What tools/unity/streets set into the streets of the played world.</summary>
    public sealed class StreetTests
    {
        private static readonly WorldMap Map = new WorldMap();
        private static readonly PlainPhysics Physics = new PlainPhysics(Map);
        private static readonly string[] Stone = { "stair", "pier", "corner" };

        [Test]
        public void ThreeMetresStayFreeAlongEachStreet()
        {
            var bad = new List<string>();
            for (double z = -117; z < -29; z += 0.5) if (Physics.IsBlocked(0, z, 1.5)) bad.Add($"main {z}");
            // The side streets begin at the gates of iron, x 31.
            for (double x = 27; x < 98; x += 0.5) foreach (int side in new[] { -1, 1 }) if (Physics.IsBlocked(x * side, -3, 1.5)) bad.Add($"side {x * side}");
            Assert.That(bad, Is.Empty);
        }

        /// <summary>A save from before the streets were rebuilt may put somebody where a tower stands now.</summary>
        [Test]
        public void WhoWakesInsideNewStoneCanWalkOutOfIt()
        {
            var before = new PlainPhysics(World.Map);
            // A gate has two piers, across the street from one another.
            var stones = Map.Settlements.Where(p => Stone.Contains(p.Kind)).Select(p => (p.Kind, p.X, p.Y, p.Z)).ToList();
            Assert.That(stones, Has.Count.EqualTo(23));
            Placement[] gates = Map.Settlements.Where(p => p.Kind == "gateway").ToArray();
            Assert.That(gates, Has.Length.EqualTo(2));
            foreach (Placement g in gates) foreach (double e in new[] { -3.6, 3.6 }) stones.Add((g.Kind, g.X, g.Y, g.Z + e));
            var stuck = new List<string>();
            int tried = 0, far = 0;
            foreach ((string Kind, double X, double Y, double Z) p in stones)
            {
                for (double ox = -1.4; ox <= 1.4; ox += 0.2)
                {
                    for (double oz = -1.4; oz <= 1.4; oz += 0.2)
                    {
                        double x = p.X + ox, y = p.Y, z = p.Z + oz, fromX = x, fromZ = z;
                        if (before.IsBlocked(x, z, Moving.Radius) || !Physics.IsBlocked(x, z, Moving.Radius)) continue;
                        tried++;
                        Wedged.Free(Physics, ref x, y, ref z);
                        if (GameMath.Distance(x, z, fromX, fromZ) > 2.5) far++;
                        if (Wedged.Is(Physics, x, y, z)) stuck.Add($"{p.Kind} {p.X:F1} {p.Z:F1} from {ox:F1} {oz:F1} to {x:F2} {z:F2}");
                    }
                }
            }
            Assert.That(tried, Is.GreaterThan(100));
            Assert.That(stuck, Is.Empty);
            Assert.That(far, Is.Zero, "nobody is set down far from where he lay down");
            foreach ((double x, double z) in new[] { (0.0, -70.0), (0.0, 12.0), (-60.0, -3.0) }) Assert.That(Wedged.Is(Physics, x, Physics.GroundHeight(x, z), z), Is.False);
        }
    }
}
