using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LongNight.Rules;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace LongNight.Day.Tests
{
    /// <summary>The exported detail has to fit the town that the rules know. Both sides find each other by position.</summary>
    public sealed class DetailTests
    {
        private static readonly WorldMap Map = new WorldMap();
        private static JObject Read(string file) => JObject.Parse(File.ReadAllText(Path.Combine(DayTests.Root, "Assets/LongNight/World", file)));
        private static double[] Spot(JToken t) => t["position"]!.ToObject<double[]>()!;

        [Test]
        public void KnowsEveryHouseOfTheTown()
        {
            var homes = Read("detail.json")["homes"]!.Select(Spot).ToList();
            foreach (HouseDoor h in TownPlan.Of(Map).Houses)
                Assert.That(homes.Count(p => Math.Abs(p[0] + h.House.X) < 0.6 && Math.Abs(p[2] - h.House.Z) < 0.6), Is.EqualTo(1), h.House.Id);
        }

        [Test]
        public void KnowsEveryLampOfTheTown()
        {
            var lamps = Read("lights.json")["lights"]!.Where(l => (string?)l["kind"] == "lamp").Select(Spot).ToList();
            foreach (StreetLamp l in TownPlan.Of(Map).Lamps)
                Assert.That(lamps.Count(p => Math.Pow(p[0] + l.Lamp.X, 2) + Math.Pow(p[2] - l.Lamp.Z, 2) < 1.5), Is.EqualTo(1), l.Lamp.Id);
        }

        /// <summary>Townspeople go round what lies on the ground. Run tools/unity/detail/litter.py after every export.</summary>
        [Test]
        public void KnowsWhatLiesAboutInTheTown()
        {
            var shoes = Read("placements.json")["placements"]!.Where(p => (string?)p["kind"] == "shoes" || (string?)p["kind"] == "circle").Select(Spot).Where(p => p[0] * p[0] + p[2] * p[2] < 110 * 110 && Math.Abs(p[1] - 24) < 0.3).ToList();
            Assert.That(shoes, Is.Not.Empty);
            IReadOnlyList<float> known = Litter.InTown;
            foreach (double[] p in shoes)
                Assert.That(Enumerable.Range(0, known.Count / 3).Any(i => Math.Abs(known[i * 3] + p[0]) < 0.06 && Math.Abs(known[i * 3 + 1] - p[2]) < 0.06), $"{p[0]:F1}, {p[2]:F1}");
        }

        /// <summary>A mark that hangs in the air would show on whatever stands behind it.</summary>
        [Test]
        public void KeepsMarksOnWalls()
        {
            var houses = Map.Settlements.Where(p => p.Kind == "house").ToList();
            var bad = new List<string>();
            foreach (JToken w in Read("detail.json")["walls"]!)
            {
                double[] p = Spot(w);
                bool held = houses.Any(h =>
                {
                    double dx = -p[0] - h.X, dz = p[2] - h.Z, s = Math.Sin(h.Yaw), c = Math.Cos(h.Yaw), across = dx * c - dz * s, out_ = dx * s + dz * c - h.Sizes["d"] / 2;
                    return Math.Abs(across) < h.Sizes["w"] / 2 && out_ > -0.4 && out_ < 0.45;
                });
                if (!held) bad.Add($"{p[0]:F1} {p[2]:F1}");
            }
            Assert.That(bad, Is.Empty);
        }

        /// <summary>Three metres of every street and of the road stay open to people, whatever the detail adds.</summary>
        [Test]
        public void LeavesThreeMetresOpen()
        {
            var physics = new PlainPhysics(Map);
            var bad = new List<string>();
            void Check(double x, double z, double alongX, double alongZ, string name)
            {
                // The widest gap across the way, in steps of a quarter of a metre.
                int run = 0, best = 0;
                for (double o = -4; o <= 4; o += 0.25) { run = physics.IsBlocked(x + alongZ * o, z - alongX * o, 0.05) ? 0 : run + 1; best = Math.Max(best, run); }
                if (best * 0.25 < 3) bad.Add($"{name} {best * 0.25:F2} m");
            }
            for (double z = -110; z < -28; z += 0.5) if (Math.Abs(z + 62) > 2) Check(0, z, 0, 1, $"main street {z:F1}");
            Road road = Map.Terrain.Road;
            for (double s = 130; s < road.Length - 40; s += 1) { RoadPoint a = road.At(s), b = road.At(s + 0.5); double l = GameMath.Distance(a.X, a.Z, b.X, b.Z); if (GameMath.Distance(a.X, a.Z, Map.Terrain.Bridge.X, Map.Terrain.Bridge.Z) < 28) continue; Check(a.X, a.Z, (b.X - a.X) / l, (b.Z - a.Z) / l, $"road {s:F0}"); }
            Assert.That(bad, Is.Empty);
        }
    }
}
