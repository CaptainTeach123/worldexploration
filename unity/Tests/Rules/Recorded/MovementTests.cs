using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>
    /// <see cref="PlainPhysics"/> against recordings of the browser version's physics engine, which is Rapier. They are
    /// different programs, so these have tolerances. Rapier now and then drops the whole move of one tick (11 cm at a
    /// walk) on level floors and beside walls. PlainPhysics does not, and that is most of what the wider limits allow.
    /// </summary>
    public sealed class MovementTests
    {
        private static readonly JsonElement Recorded = Fixture.Load("movement");

        private static IEnumerable<string> Traces() => Recorded.GetProperty("traces").EnumerateArray().Select(t => t.S("name"));

        /// <summary>How far apart the two may be, in metres, and how many ticks count.</summary>
        private static (double Sideways, double Height, int Ticks) Limits(string name)
        {
            if (name.StartsWith("cross-country")) return (0.35, 0.03, int.MaxValue);
            // After this it falls down a cliff, and the two bounce differently.
            if (name == "the crag at 4.4") return (0.02, 0.1, 130);
            return (0.8, 0.1, int.MaxValue);
        }

        [TestCaseSource(nameof(Traces))]
        public void WalksWhereTheBrowserVersionWalks(string name)
        {
            JsonElement trace = Recorded.GetProperty("traces").EnumerateArray().First(t => t.S("name") == name), rows = trace.GetProperty("trace");
            // Rapier loses a third of its speed along this rail. See the next test.
            bool rail = name == "over the bridge against the rail";
            (double sideways, double height, int last) = Limits(name);
            int sample = Recorded.I("sample"), n = 0;
            Body b = BodyOf(trace);
            var physics = new PlainPhysics(World.Map);
            foreach (JsonElement leg in trace.GetProperty("legs").EnumerateArray())
            {
                for (int i = 0; i < leg.I(0) && n < last; i++)
                {
                    PlayerStep.Run(b, new InputCommand(++n, leg.D(1), leg.D(2), leg.D(3), (Buttons)leg.I(4)), physics);
                    if (n % sample != 0) continue;
                    JsonElement row = rows[n / sample - 1];
                    string where = $"{name}, tick {n}: ({b.X:F3}, {b.Y:F3}, {b.Z:F3}) against {row.GetRawText()}";
                    // What somebody does and how tired they are does not depend on physics at all.
                    Assert.That((b.Action.Name(), b.Grounded), Is.EqualTo((row[0].GetString(), row.I(4) == 1)), where);
                    Assert.That(b.Stamina, Is.EqualTo(row.D(5)).Within(1e-9), where);
                    Assert.That(b.Y, Is.EqualTo(row.D(2)).Within(height), where);
                    if (!rail) Assert.That(GameMath.Distance(b.X, b.Z, row.D(1), row.D(3)), Is.LessThan(sideways), where);
                }
            }
        }

        [Test]
        public void KeepsToTheRailOfTheBridge()
        {
            JsonElement trace = Recorded.GetProperty("traces").EnumerateArray().First(t => t.S("name") == "over the bridge against the rail"), rows = trace.GetProperty("trace");
            Body b = BodyOf(trace);
            var physics = new PlainPhysics(World.Map);
            BridgeSite bridge = World.Map.Terrain.Bridge;
            int n = 0;
            foreach (JsonElement leg in trace.GetProperty("legs").EnumerateArray()) for (int i = 0; i < leg.I(0); i++) PlayerStep.Run(b, new InputCommand(++n, leg.D(1), leg.D(2), leg.D(3), (Buttons)leg.I(4)), physics);
            JsonElement end = rows[rows.GetArrayLength() - 1];
            (double along, double across) = OnBridge(b.X, b.Z);
            (double alongThen, double acrossThen) = OnBridge(end.D(1), end.D(3));
            Assert.That(across, Is.EqualTo(acrossThen).Within(0.1), "the same distance from the middle of the deck");
            Assert.That(along, Is.InRange(alongThen, alongThen + 8), "no slower, and less than 8 m ahead after 13 seconds");

            (double, double) OnBridge(double x, double z)
            {
                double s = Math.Sin(bridge.Yaw), c = Math.Cos(bridge.Yaw), dx = x - bridge.X, dz = z - bridge.Z;
                return (dx * s + dz * c, dx * c - dz * s);
            }
        }

        [Test]
        public void RaysHitWhatRapierHits()
        {
            var physics = new PlainPhysics(World.Map);
            int i = 0, hits = 0;
            foreach (JsonElement r in Recorded.GetProperty("rays").EnumerateArray())
            {
                double max = i++ % 3 == 0 ? 100 : 40;
                Assert.That(physics.Raycast(r.D(0), r.D(1), r.D(2), r.D(3), r.D(4), r.D(5), max), Is.EqualTo(r.D(6)).Within(0.005), r.GetRawText());
                if (r.D(6) < max) hits++;
            }
            Assert.That(hits, Is.GreaterThan(200));
        }

        [Test]
        public void WalksTheWholeRoadInTheSameTime()
        {
            JsonElement walk = Recorded.GetProperty("walk");
            var physics = new PlainPhysics(World.Map);
            Road road = World.Map.Terrain.Road;
            double along = walk.D("from");
            RoadPoint start = road.At(along);
            var b = new Body(start.X, physics.GroundHeight(start.X, start.Z) + 0.05, start.Z, Math.PI);
            int n = 0, limit = Simulation.TickRate * 60 * 50, minute = 0;
            JsonElement trace = walk.GetProperty("trace");
            for (; n < limit && World.Map.RegionAt(b.X, b.Z) != Region.Abbey; n++)
            {
                if (road.TryNearest(b.X, b.Z, out RoadHit hit)) along = hit.Along;
                RoadPoint p = road.At(along + 9);
                double d = GameMath.Distance(p.X, p.Z, b.X, b.Z);
                PlayerStep.Run(b, new InputCommand(n + 1, (p.X - b.X) / d, (p.Z - b.Z) / d, 0), physics);
                if (n % (Simulation.TickRate * 60) == 0) { Assert.That(along, Is.EqualTo(trace[minute].D(1)).Within(1 + along * 0.02), $"after {minute} minutes"); minute++; }
            }
            Assert.That(n, Is.EqualTo(walk.I("arrival")).Within(2).Percent, "ticks to the abbey");
        }

        [Test]
        public void PushesOutOfWallsAndStopsAtTheGate()
        {
            var physics = new PlainPhysics(World.Map);
            double x = 0, y = 24, z = -116;
            physics.SetGate(false);
            for (int i = 0; i < 60; i++) physics.MoveCapsule(ref x, ref y, ref z, 0, -0.05, -0.2);
            Assert.That(z, Is.EqualTo(-118 + 0.3 + Moving.Radius + 0.03).Within(0.01));
            Assert.That(physics.Raycast(0, 26, -110, 0, 0, -1, 40), Is.EqualTo(7.7).Within(1e-6));
            physics.SetGate(true);
            for (int i = 0; i < 60; i++) physics.MoveCapsule(ref x, ref y, ref z, 0, -0.05, -0.2);
            Assert.That(z, Is.LessThan(-125));
        }

        [Test]
        public void NeverWalksThroughAWall()
        {
            // Wander at a run, and never stand inside anything solid.
            var physics = new PlainPhysics(World.Map);
            var index = new SolidIndex(World.Map);
            var random = new Rng(5);
            foreach ((double x, double z) in new[] { (0.0, -70.0), (0.0, 40.0), (30.0, 40.0), (-50.0, -3.0), (40.0, -4735.0) })
            {
                var b = new Body(x, physics.GroundHeight(x, z), z, 0);
                double a = 0;
                for (int i = 0; i < 3000; i++)
                {
                    if (i % 25 == 0) a = random.Range(0, GameMath.Tau);
                    PlayerStep.Run(b, new InputCommand(i, Math.Sin(a), Math.Cos(a), a, i % 200 < 100 ? Buttons.Sprint : i % 40 == 0 ? Buttons.Dodge : Buttons.None), physics);
                    // Boxes are tested with square corners, so a little less than the full radius.
                    foreach (Solid s in index.Near(b.X, b.Z).Walls)
                        if (s.Top > b.Y + 0.5 && s.Bottom < b.Y + 1.7) Assert.That(s.Overlaps(b.X, b.Z, 0.2), Is.False, $"inside a wall at ({b.X:F2}, {b.Z:F2})");
                    Assert.That(b.Y, Is.GreaterThan(physics.Ground.Height(b.X, b.Z) - 0.01));
                }
            }
        }

        private static Body BodyOf(JsonElement trace)
        {
            var b = new Body(trace.D("x"), trace.D("start"), trace.D("z"), 0) { Hungry = trace.Maybe("hungry")?.GetBoolean() ?? false };
            if (Names.Weapons.TryParse(trace.Maybe("weapon")?.GetString(), out WeaponId weapon)) b.Weapon = weapon;
            if (Names.Callings.TryParse(trace.Maybe("cls")?.GetString(), out CallingId calling)) b.Calling = calling;
            return b;
        }
    }
}
