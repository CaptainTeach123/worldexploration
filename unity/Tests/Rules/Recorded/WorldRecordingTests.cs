using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>The world against the browser version. No tolerance: heights, trees and walls agree in every bit.</summary>
    public sealed class WorldRecordingTests
    {
        private static readonly JsonElement Recorded = Fixture.Load("world");
        private static readonly WorldMap Map = World.Map;

        [Test]
        public void RoadAndRiverAreTheSame()
        {
            JsonElement e = Recorded.GetProperty("road");
            LandTerrain t = Map.Terrain;
            Assert.That((t.Road.Length, t.Abbey.X, t.Abbey.Z, t.RiverHeight), Is.EqualTo((e.D("length"), e.GetProperty("abbey").D(0), e.GetProperty("abbey").D(1), e.D("river"))));
            Assert.That(new[] { t.Bridge.Along, t.Bridge.X, t.Bridge.Y, t.Bridge.Z, t.Bridge.Yaw }, Is.EqualTo(e.GetProperty("bridge").EnumerateArray().Select(v => v.GetDouble())));
            foreach (JsonElement row in Recorded.GetProperty("waysides").EnumerateArray())
            {
                Wayside w = t.Road.Beside(row.D(0), row.D(1));
                Assert.That((w.X, w.Z, w.Yaw, t.RoadHeight(row.D(0))), Is.EqualTo((row.D(2), row.D(3), row.D(4), row.D(5))));
            }
        }

        [Test]
        public void GroundIsTheSame()
        {
            foreach (JsonElement row in Recorded.GetProperty("ground").EnumerateArray())
            {
                double x = row.D(0), z = row.D(1);
                bool near = Map.Terrain.Road.TryNearest(x, z, out RoadHit road);
                Assert.That((Map.Height(x, z), Map.Terrain.Slope(x, z), Map.Terrain.RiverDistance(x, z), Map.Forest(x, z)), Is.EqualTo((row.D(2), row.D(3), row.D(4), row.D(5))), row.GetRawText());
                Assert.That((Map.RegionAt(x, z).ToString().ToLowerInvariant(), near ? road.Distance : -1, near ? road.Along : -1), Is.EqualTo((row[6].GetString(), row.D(7), row.D(8))), row.GetRawText());
            }
        }

        [Test]
        public void EverythingPlacedIsTheSame()
        {
            JsonElement rows = Recorded.GetProperty("placements");
            Assert.That(Map.Settlements.Count, Is.EqualTo(rows.GetArrayLength()));
            var all = new StateHash();
            for (int i = 0; i < Map.Settlements.Count; i++)
            {
                Placement p = Map.Settlements[i];
                Add(all, p);
                Assert.That((p.Id, Add(new StateHash(), p).Value), Is.EqualTo((rows[i][0].GetString(), rows[i][1].GetUInt32())), $"placement {i}");
            }
            Assert.That(all.Value, Is.EqualTo(Recorded.GetProperty("settlements").GetProperty("hash").GetUInt32()));

            var lights = new StateHash();
            foreach (LightSpot l in Map.Lights) lights.Exact(l.X, l.Y, l.Z, l.Red, l.Green, l.Blue, l.Intensity, l.Radius).Text(l.Kind.ToString().ToLowerInvariant());
            Assert.That((Map.Lights.Count, lights.Value), Is.EqualTo((Recorded.GetProperty("lights").I("count"), Recorded.GetProperty("lights").GetProperty("hash").GetUInt32())));
        }

        [Test]
        public void SolidsAreTheSame()
        {
            foreach (JsonElement e in Recorded.GetProperty("solids").EnumerateArray())
            {
                JsonElement expected = e.GetProperty("solids");
                Solid[] actual = Map.SolidsIn(new Chunk(e.GetProperty("chunk").I(0), e.GetProperty("chunk").I(1))).ToArray();
                Assert.That(actual.Length, Is.EqualTo(expected.GetArrayLength()));
                for (int i = 0; i < actual.Length; i++)
                {
                    Assert.That(actual[i].Shape == SolidShape.Box ? "box" : "cyl", Is.EqualTo(expected[i][0].GetString()));
                    Assert.That(NumbersOf(actual[i]), Is.EqualTo(expected[i].EnumerateArray().Skip(1).Select(v => v.GetDouble())));
                }
            }
        }

        [Test]
        public void TreesAndSolidsOfManyChunksAreTheSame()
        {
            int trees = 0;
            foreach (JsonElement row in Recorded.GetProperty("chunks").EnumerateArray())
            {
                var chunk = new Chunk(row.I(0), row.I(1));
                StateHash wild = new StateHash(), solid = new StateHash();
                foreach (Placement p in Map.WildIn(chunk)) { Add(wild, p); trees++; }
                foreach (Solid s in Map.SolidsIn(chunk)) solid.Text(s.Shape == SolidShape.Box ? "box" : "cyl").Exact(NumbersOf(s));
                Assert.That((Map.WildIn(chunk).Count, wild.Value, Map.SolidsIn(chunk).Length, solid.Value), Is.EqualTo((row.I(2), row[3].GetUInt32(), row.I(4), row[5].GetUInt32())), $"chunk {chunk}");
            }
            Assert.That(trees, Is.GreaterThan(1000));
        }

        [Test]
        public void ObstaclesAreTheSame()
        {
            var index = new SolidIndex(Map);
            int blocked = 0;
            foreach (JsonElement row in Recorded.GetProperty("blocked").EnumerateArray())
            {
                bool actual = index.IsBlocked(row.D(0), row.D(1), row.D(2));
                blocked += actual ? 1 : 0;
                Assert.That(actual, Is.EqualTo(row.I(3) == 1), row.GetRawText());
            }
            Assert.That(blocked, Is.GreaterThan(50));
        }

        [Test]
        public void PlacesThatMatterAreTheSame()
        {
            Assert.That(Map.Landmarks.Select(l => (l.Id, l.Name, l.X, l.Z, l.Radius, l.Along)), Is.EqualTo(Rows("landmarks").Select(e => (e.S("id"), e.S("name"), e.D("x"), e.D("z"), e.D("radius"), e.D("s")))));
            Assert.That(Map.Territories.Select(t => (t.Id, t.Creature.Name(), t.X, t.Z, t.Radius)), Is.EqualTo(Rows("territories").Select(e => (e.S("id"), e.S("creature"), e.D("x"), e.D("z"), e.D("radius")))));
            Assert.That(Map.Clues.Select(c => (c.Id, c.X, c.Z)), Is.EqualTo(Rows("clues").Select(e => (e.S("id"), e.D("x"), e.D("z")))));
            Assert.That(Map.Gather.Select(g => (g.X, g.Z, g.Item.Name(), g.Count)), Is.EqualTo(Rows("gather").Select(e => (e.D("x"), e.D("z"), e.S("item"), e.I("n")))));
            List<GatherSpot> forage = Forage.Build(Map);
            Assert.That(forage.Select(g => (g.X, g.Z, g.Item.Name(), g.Count)), Is.EqualTo(Rows("forage").Select(e => (e.D("x"), e.D("z"), e.S("item"), e.I("n")))));
            var physics = new PlainPhysics(Map);
            Assert.That(forage.Select(g => Forage.OpenGround(physics, g.X, g.Z)).Select(p => (p.X, p.Z)), Is.EqualTo(Rows("forage").Select(e => (e.D("openX"), e.D("openZ")))));
        }

        private static IEnumerable<JsonElement> Rows(string name) => Recorded.GetProperty(name).EnumerateArray();

        private static StateHash Add(StateHash h, Placement p)
        {
            h.Text(p.Kind).Exact(p.X, p.Y, p.Z, p.Yaw, p.Scale).Whole(p.Seed).Text(p.Tag ?? "");
            foreach (KeyValuePair<string, double> s in p.Sizes.OrderBy(s => s.Key, System.StringComparer.Ordinal)) h.Text(s.Key).Exact(s.Value);
            return h;
        }

        private static double[] NumbersOf(Solid s) =>
            s.Shape == SolidShape.Box ? new[] { s.X, s.Y, s.Z, s.HalfX, s.HalfY, s.HalfZ, s.Yaw } : new[] { s.X, s.Y, s.Z, s.Radius, s.HalfY };
    }
}
