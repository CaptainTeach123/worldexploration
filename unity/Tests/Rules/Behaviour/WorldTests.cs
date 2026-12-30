using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    // From tests/unit/world.test.ts.
    public sealed class WorldTests
    {
        private static readonly WorldMap Map = World.Map;

        [Test]
        public void PutsTheAbbeyBeyondOneDaylight() => Assert.That(Map.Terrain.Road.Length / Moving.Travel, Is.GreaterThan(DayCycle.Default.Daylight * 1.1));

        [Test]
        public void IsTheSameEveryTime()
        {
            WorldMap other = WorldMap.Bare();
            foreach ((double x, double z) in new[] { (10, -900), (200, -2100), (-150, -4000) }) Assert.That(other.Height(x, z), Is.EqualTo(Map.Height(x, z)));
            var chunk = new Chunk(1, -30);
            Assert.That(other.WildIn(chunk).Select(p => (p.Kind, p.X, p.Y, p.Z, p.Yaw, p.Scale, p.Seed)), Is.EqualTo(Map.WildIn(chunk).Select(p => (p.Kind, p.X, p.Y, p.Z, p.Yaw, p.Scale, p.Seed))));
        }

        [Test]
        public void KeepsTheWholeRoadWalkable()
        {
            var physics = new PlainPhysics(Map);
            Road road = Map.Terrain.Road;
            var bad = new List<string>();
            for (double s = 70; s < road.Length - 4; s += 2)
            {
                RoadPoint p = road.At(s), q = road.At(s + 2);
                if (physics.IsBlocked(p.X, p.Z, 0.5)) bad.Add($"blocked at {s}");
                double grade = Math.Abs(physics.GroundHeight(q.X, q.Z) - physics.GroundHeight(p.X, p.Z)) / 2;
                if (grade > 0.7) bad.Add($"grade {grade:F2} at {s}");
            }
            Assert.That(bad, Is.Empty);
        }

        [Test]
        public void PlacesPeopleAndCluesOnOpenGround()
        {
            var physics = new PlainPhysics(Map);
            Assert.That(People.In(Map).Where(n => physics.IsBlocked(n.X, n.Z, 0.3)).Select(n => n.Id), Is.Empty);
            Assert.That(Map.Clues.Where(c => physics.IsBlocked(c.X, c.Z, 0.05)).Select(c => c.Id), Is.Empty);
        }

        [Test]
        public void HasARecordingForEverySpokenLineAndSound()
        {
            string audio = Path.Combine(Fixture.Repository, "assets", "audio"), rules = Path.Combine(Fixture.Repository, "unity", "Assets", "LongNight", "Rules");
            var names = new HashSet<string>();
            foreach (PersonInfo n in People.In(Map))
            {
                for (int i = 0; i < n.ByDay.Count; i++) names.Add($"say_{n.Voice}_d{i}");
                for (int i = 0; i < (n.ByNight?.Count ?? 0); i++) names.Add($"say_{n.Voice}_n{i}");
            }
            foreach (string file in Directory.GetFiles(rules, "*.cs", SearchOption.AllDirectories))
                foreach (Match m in Regex.Matches(File.ReadAllText(file), @"Sound\((?:\w+ \? )?""(\w+)""(?: : ""(\w+)"")?|\(""(voice_\w+)"", """))
                    foreach (Group g in m.Groups.Cast<Group>().Skip(1)) if (g.Success) names.Add(g.Value);
            Assert.That(names, Does.Contain("howl").And.Contain("voice_sister").And.Contain("gate_call").And.Contain("flesh"));
            Assert.That(names.Where(n => !File.Exists(Path.Combine(audio, n + ".mp3"))), Is.Empty);
        }

        [Test]
        public void GivesPhysicsTheSameGroundAsTheTerrain()
        {
            var physics = new PlainPhysics(Map);
            foreach ((double x, double z) in new[] { (-150, -420), (25, -870), (190, -2330), (-300, -3100) })
            {
                for (int i = 0; i < 12; i++)
                {
                    double px = x + Math.Sin(i * 2.4) * i * 3, pz = z + Math.Cos(i * 2.4) * i * 3;
                    bool crowded = false;
                    foreach (Solid s in Map.SolidsIn(Chunk.At(px, pz))) crowded |= GameMath.Distance(s.X, s.Z, px, pz) < 4;
                    if (!crowded) Assert.That(200 - physics.Raycast(px, 200, pz, 0, -1, 0, 400), Is.EqualTo(Map.Height(px, pz)).Within(0.6));
                }
            }
        }

        [Test]
        public void AppliesAStudioScene()
        {
            Placement well = Map.Settlements.First(p => p.Kind == "well"), added = new Placement("rock", -6, 24, -80);
            var edited = new WorldMap(new[] { added }, new[] { well.Id });
            Assert.That(edited.Settlements.Count, Is.EqualTo(Map.Settlements.Count - Map.Settlements.Count(p => p.Id == well.Id) + 1));
            Assert.That(edited.Settlements.Any(p => p.Id == well.Id), Is.False);
            Assert.That(new PlainPhysics(edited).IsBlocked(-6, -80, 0));
        }
    }
}
