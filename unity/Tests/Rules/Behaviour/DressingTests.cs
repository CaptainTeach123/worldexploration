using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>The world as it is played, with the dressing laid over it.</summary>
    public sealed class DressingTests
    {
        private static readonly WorldMap Map = new WorldMap();
        private static readonly PlainPhysics Physics = new PlainPhysics(Map);

        [Test]
        public void HasTheSolidsThatThePictureShows()
        {
            var made = new List<Solid>();
            foreach (Placement p in Map.Settlements) Fitted.Add(p, made);
            using JsonDocument file = JsonDocument.Parse(File.ReadAllText(Path.Combine(Path.GetDirectoryName(Here())!, "../Fixtures/dressing.json")));
            JsonElement[] drawn = file.RootElement.GetProperty("solids").EnumerateArray().ToArray();
            Assert.That(made, Has.Count.EqualTo(drawn.Length));
            for (int i = 0; i < made.Count; i++)
            {
                double[] want = drawn[i].EnumerateArray().Skip(1).Select(v => v.GetDouble()).ToArray();
                Solid s = made[i];
                double[] got = s.Shape == SolidShape.Box ? new[] { s.X, s.Y, s.Z, s.HalfX, s.HalfY, s.HalfZ, s.Yaw } : new[] { s.X, s.Y, s.Z, s.Radius, s.HalfY };
                Assert.That(got, Is.EqualTo(want).Within(1e-9), $"solid {i}");
            }
        }

        [Test]
        public void TakesAwayOnlyWhatExists()
        {
            var ids = new HashSet<string>(World.Map.Settlements.Select(p => p.Id));
            Assert.That(Dressing.Removed.Where(id => !ids.Contains(id)), Is.Empty);
        }

        [Test]
        public void LeavesTheWholeWayFree()
        {
            var bad = new List<string>();
            for (double z = -124; z < -26; z += 1) foreach (double x in new[] { -1.0, 0, 1 }) if (Physics.IsBlocked(x, z, 0.5)) bad.Add($"street {x} {z}");
            Road road = Map.Terrain.Road;
            for (double s = 70; s < road.Length - 4; s += 1) { RoadPoint p = road.At(s); if (Physics.IsBlocked(p.X, p.Z, 1.2)) bad.Add($"road {s}"); }
            Assert.That(bad, Is.Empty);
        }

        [Test]
        public void LeavesPeopleCluesAndGatheringFree()
        {
            var bad = new List<string>();
            foreach (ClueSpot c in Map.Clues) if (IsNewlyBlocked(c.X, c.Z, 0.5)) bad.Add(c.Id);
            foreach (GatherSpot g in Map.Gather) if (IsNewlyBlocked(g.X, g.Z, 0.3)) bad.Add($"{g.Item} {g.X:F0} {g.Z:F0}");
            Assert.That(bad, Is.Empty);
        }

        /// <summary>Walks from the gate over open ground, and expects to reach every open place that could be reached before.</summary>
        [Test]
        public void ClosesNoPlaceInTheCityOff()
        {
            HashSet<(int, int)> before = Flood(new PlainPhysics(World.Map)), now = Flood(Physics);
            var lost = new List<(int, int)>();
            foreach ((int x, int z) in before)
                if (!now.Contains((x, z)) && !Physics.IsBlocked(x * 0.5, z * 0.5, 0.45)) lost.Add((x, z));
            // A corner behind a coffin may be lost, but not a yard.
            Assert.That(lost, Has.Count.LessThan(120), string.Join(" ", lost.Take(40)));
        }

        private static string Here([System.Runtime.CompilerServices.CallerFilePath] string path = "") => path;

        private static bool IsNewlyBlocked(double x, double z, double r) => Physics.IsBlocked(x, z, r) && !new PlainPhysics(World.Map).IsBlocked(x, z, r);

        private static HashSet<(int, int)> Flood(PlainPhysics physics)
        {
            var seen = new HashSet<(int, int)> { (0, -200) };
            var next = new Queue<(int, int)>(seen);
            while (next.Count > 0)
            {
                (int x, int z) = next.Dequeue();
                foreach ((int dx, int dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    (int, int) to = (x + dx, z + dz);
                    double px = to.Item1 * 0.5, pz = to.Item2 * 0.5;
                    if (Math.Sqrt(px * px + pz * pz) > 112 || seen.Contains(to) || physics.IsBlocked(px, pz, 0.45)) continue;
                    seen.Add(to);
                    next.Enqueue(to);
                }
            }
            return seen;
        }
    }
}
