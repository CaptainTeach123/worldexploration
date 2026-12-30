using System;
using System.Collections.Generic;
using System.Linq;
using LongNight.Balance;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>Where a pack can get, and where it can put somebody: the river, its banks, and whatever stands between two.</summary>
    public sealed class ReachTests
    {
        /// <summary>Open places on both banks, so far from the water, in the reach of the night.</summary>
        private static List<(double X, double Z)> Banks(double metres)
        {
            LandTerrain land = World.Map.Terrain;
            var physics = new PlainPhysics(World.Map);
            var places = new List<(double, double)>();
            foreach (double along in new[] { -150.0, -90, -52, -30, -14, 14, 30, 52, 90, 150 })
                foreach (int side in new[] { -1, 1 })
                {
                    double x = land.Bridge.X + along, z = LandTerrain.RiverZ;
                    while (!land.IsInRiver(x, z)) z += land.BeyondRiver(x, z) > 0 ? 0.5 : -0.5;
                    while (land.RiverDistance(x, z) < 8 + metres) z += side * 0.05;
                    if (!physics.IsBlocked(x, z, 0.4) && Depth.StepAt(x, z) > 0) places.Add((x, z));
                }
            Assert.That(places.Count, Is.GreaterThan(8), "banks to stand on");
            return places;
        }

        private static (GameServer, Bot, ServerPlayer) At(double x, double z)
        {
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
            a.Dev("tp", x, z); s.Run(0.3);
            return (s, a, p);
        }

        /// <summary>Ten who only lean, for half a minute, from whichever side they come to stand and going round.</summary>
        [TestCase(0.5)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void NobodyIsPushedIntoTheRiver(double metres)
        {
            int runs = 0; double moved = 0;
            foreach ((double x, double z) in Banks(metres))
                for (int turn = -1; turn <= 4; turn++)
                {
                    (GameServer s, Bot a, ServerPlayer p) = At(x, z);
                    Assert.That(s.Physics.IsBlocked(p.Body.X, p.Body.Z, 0), Is.False);
                    Pack k = s.Puppets(p, FiendKind.Ribling, Demons.Ring(10, 2.5).Where(q => !s.Physics.IsBlocked(p.Body.X + q.Item1, p.Body.Z + q.Item2, 0.35)).ToArray());
                    double x0 = p.Body.X, z0 = p.Body.Z;
                    for (int i = 0; i < 30 * 30; i++)
                    {
                        foreach (Fiend f in k.Members) f.Order = new Order { Gait = Gait.Press, Prey = p.Id, Side = turn < 2 ? GameMath.Heading(f.X - p.Body.X, f.Z - p.Body.Z) + turn * 0.3 : (turn - 2) * 2.1 + i / 150 * 0.9 + i % 12 * 0.1 };
                        s.Tick(a);
                        if (s.Physics.IsBlocked(p.Body.X, p.Body.Z, 0)) Assert.Fail($"in the water after {i / 30.0:F1} s, {metres} m from the bank at {x:F0}, {z:F0}, turning {turn}");
                    }
                    runs++; moved += GameMath.Distance(x0, z0, p.Body.X, p.Body.Z);
                    Assert.That(p.Health, Is.EqualTo(p.FullHealth));
                }
            TestContext.Out.WriteLine($"{runs} runs, moved by {moved / runs:F1} m on average");
            Assert.That(moved / runs, Is.GreaterThan(0.5), "they are still pushed about, only not into the water");
        }

        /// <summary>Only shades come in after somebody, and they push nobody further out.</summary>
        [Test]
        public void WhoeverStandsInTheWaterIsPushedNoDeeper()
        {
            foreach ((double x, double z) in from along in new[] { -90.0, 40, 120 } from depth in new[] { 0.6, 1.5, 3 } select InWater(depth, along))
            {
                (GameServer s, Bot a, ServerPlayer p) = At(x, z);
                Pack k = s.Puppets(p, FiendKind.Murmur, Demons.Ring(6, 1.6));
                double deepest = World.Map.Height(p.Body.X, p.Body.Z);
                for (int i = 0; i < 15 * 30; i++) { k.AllLean(p); s.Tick(a); Assert.That(World.Map.Height(p.Body.X, p.Body.Z), Is.GreaterThan(deepest - 0.12)); }
            }
        }

        private static (double X, double Z) InWater(double fromBank, double along = 40)
        {
            LandTerrain land = World.Map.Terrain;
            double x = land.Bridge.X + along, z = LandTerrain.RiverZ;
            for (double least = double.PositiveInfinity, q = LandTerrain.RiverZ - 80; q < LandTerrain.RiverZ + 80; q += 0.05) { double d = Math.Abs(land.RiverDistance(x, q) - (8 - fromBank)); if (d < least) { least = d; z = q; } }
            return (x, z);
        }

        /// <summary>From every side of him, at every distance from the bank and on the bridge, with and without a guard.</summary>
        [Test]
        public void ThePartingThrowsNobodyIntoTheWaterOrAgainstAnythingSolid()
        {
            Move m = Moves.Get("reeve_part");
            int thrown = 0, all = 0; double furthest = 0;
            var places = new[] { 0.5, 1.0, 2, 3, 4, 5, 6 }.SelectMany(Banks).ToList();
            BridgeSite bridge = World.Map.Terrain.Bridge;
            places.Add((bridge.X, bridge.Z)); places.Add((bridge.X + 1, bridge.Z + 2));
            (GameServer s, Bot a, ServerPlayer p) = Demons.Road();
            foreach ((double x, double z) in places)
                for (int from = 0; from < 8; from++)
                {
                    bool guards = from % 4 == 3;
                    double yaw = from * GameMath.Tau / 8;
                    a.Dev("tp", x, z); s.Run(0.2);
                    p.Health = p.FullHealth; p.StaggeredAt = -99; p.Body.Stamina = 100; p.Body.VelocityX = p.Body.VelocityZ = 0; p.Body.Yaw = yaw + Math.PI; p.Body.Action = guards ? ActionId.Block : ActionId.Move; p.Body.ActionTime = 1;
                    double x0 = p.Body.X, z0 = p.Body.Z;
                    Pack k = s.Puppets(p, FiendKind.Reeve, (-Math.Sin(yaw) * 1.5, -Math.Cos(yaw) * 1.5));
                    Fiend f = k.Members[0];
                    s.Strike(f, new Telegraph(-1, f.Id, m, f.X, f.Z, yaw, s.Now, null));
                    f.Vanish(); all++;
                    if (p.Body.Action == ActionId.Drag) thrown++;
                    for (int i = 0; i < 40; i++) { s.Tick(a, yaw + Math.PI, guards ? Buttons.Block : 0); Assert.That(s.Physics.IsBlocked(p.Body.X, p.Body.Z, 0), Is.False, $"from {x:F1}, {z:F1}, side {from}, tick {i}"); }
                    furthest = Math.Max(furthest, GameMath.Distance(x0, z0, p.Body.X, p.Body.Z));
                }
            TestContext.Out.WriteLine($"{thrown} of {all} were thrown, the furthest by {furthest:F2} m");
            Assert.That(thrown, Is.GreaterThan(all / 3)); // 4.84 on level ground, and a little more down a slope.
            Assert.That(furthest, Is.InRange(4.5, 6));
        }

        /// <summary>The river keeps off what goes on four legs. The shades walk in, and strike there.</summary>
        [Test]
        public void TheRiverIsNoRefugeFromShades()
        {
            (double x, double z) = InWater(7);
            (GameServer s, Bot a, ServerPlayer p) = At(x, z);
            (double bx, double bz) = InWater(-3);
            Pack k = s.PackOf(p, FiendKind.Murmur, 1e6, (bx - p.Body.X, bz - p.Body.Z), (bx - p.Body.X + 2, bz - p.Body.Z), (bx - p.Body.X - 2, bz - p.Body.Z));
            k.IsRelentless = true;
            double least = p.Health;
            for (int i = 0; i < 40 * 30 && least > p.FullHealth - 20; i++) { s.Tick(a); least = Math.Min(least, p.Health); }
            Assert.That(least, Is.LessThan(p.FullHealth), "they come in and strike");
            Assert.That(a.Events.OfType<CounselEvent>().Any(e => e.Title.Contains("river")), "and it is said");
        }

        /// <summary>A pack in which nobody is left who could follow waits for a moment on the bank and goes, so that the night goes on.</summary>
        [Test]
        public void APackThatCannotFollowIntoTheWaterGoes()
        {
            (double x, double z) = InWater(6);
            (GameServer s, Bot a, ServerPlayer p) = At(x, z);
            (double bx, double bz) = InWater(-4);
            Pack k = s.PackOf(p, FiendKind.Ribling, 0, (bx - p.Body.X, bz - p.Body.Z), (bx - p.Body.X + 2, bz - p.Body.Z), (bx - p.Body.X - 2, bz - p.Body.Z), (bx - p.Body.X + 3.5, bz - p.Body.Z));
            double left = 0, gone = 0;
            for (int i = 0; i < 60 * 30 && s.FiendCount > 0; i++)
            {
                s.Tick(a);
                foreach (Fiend f in s.Fiends) Assert.That(World.Map.Terrain.IsInRiver(f.X, f.Z), Is.False);
                if (left == 0 && k.Mind.Current == PackMind.Leave) left = s.Now;
                gone = s.Now;
            }
            Assert.That(left, Is.GreaterThan(0)); Assert.That(s.FiendCount, Is.Zero); Assert.That(p.Health, Is.EqualTo(p.FullHealth));
            // A step into the water in the middle of a fight sends nobody away.
            (s, a, p) = At(x, z);
            k = s.PackOf(p, FiendKind.Ribling, 0, (bx - p.Body.X, bz - p.Body.Z));
            s.Run(4); Assert.That(k.Mind.Current, Is.Not.EqualTo(PackMind.Leave));
        }

        /// <summary>Somebody on the bridge and a shade in the water below neither push nor strike one another.</summary>
        [Test]
        public void NobodyIsReachedFromBelowTheBridge()
        {
            BridgeSite bridge = World.Map.Terrain.Bridge;
            (GameServer s, Bot a, ServerPlayer p) = At(bridge.X, bridge.Z);
            Assert.That(p.Body.Y, Is.GreaterThan(World.Map.Terrain.RiverHeight + 3));
            double r = 0; while (bridge.Covers(bridge.X + r, bridge.Z)) r += 0.1;
            p.Body.X = bridge.X + r - 1.1; s.Run(0.3); double x = p.Body.X;
            Pack k = s.Puppets(p, FiendKind.Murmur, (1.4, 0));
            Fiend f = k.Members[0];
            Assert.That(f.Y, Is.LessThan(p.Body.Y - 3));
            for (int i = 0; i < 6 * 30; i++) { f.Order = new Order { Gait = i % 60 < 30 ? Gait.Press : Gait.Strike, Prey = p.Id, Side = Math.PI / 2 }; s.Tick(a); Assert.That(f.Y, Is.LessThan(p.Body.Y - 3), "it does not climb up either"); }
            Assert.That(p.Health, Is.EqualTo(p.FullHealth)); Assert.That(p.Body.X, Is.EqualTo(x).Within(0.05));
        }

        // --- Walls and trunks ---

        /// <summary>Places where something solid stands between two who are 1.6 m apart, thin trunks and walls alike.</summary>
        private static List<(double X, double Z, double Yaw)> Hidden(int count)
        {
            var physics = new PlainPhysics(World.Map);
            var random = new Random(4);
            var found = new List<(double, double, double)>();
            for (int i = 0; i < 400000 && found.Count < count; i++)
            {
                RoadPoint r = World.Map.Terrain.Road.At(300 + random.NextDouble() * 3500);
                double x = r.X + (random.NextDouble() - 0.5) * 70, z = r.Z + (random.NextDouble() - 0.5) * 70, yaw = random.NextDouble() * GameMath.Tau, bx = x + Math.Sin(yaw) * 1.6, bz = z + Math.Cos(yaw) * 1.6;
                if (physics.IsBlocked(x, z, 0.36) || physics.IsBlocked(bx, bz, 0.36) || physics.HasClearReach(x, z, bx, bz) || Depth.StepAt(x, z) == 0 || Math.Abs(World.Map.Height(x, z) - World.Map.Height(bx, bz)) > 0.6) continue;
                found.Add((x, z, yaw));
            }
            Assert.That(found.Count, Is.EqualTo(count));
            return found;
        }

        [Test]
        public void NothingBitesThroughAWallOrATrunk()
        {
            int hits = 0, wentRound = 0;
            foreach ((double x, double z, double yaw) in Hidden(40))
            {
                (GameServer s, Bot a, ServerPlayer p) = At(x, z);
                Pack k = s.Puppets(p, FiendKind.Ribling, (x + Math.Sin(yaw) * 1.6 - p.Body.X, z + Math.Cos(yaw) * 1.6 - p.Body.Z));
                Fiend f = k.Members[0];
                // A blow that is on its way already does not go through either.
                double health = p.Health;
                s.Strike(f, new Telegraph(-1, f.Id, Moves.Get("ribling_nip"), f.X, f.Z, yaw + Math.PI, s.Now, null));
                Assert.That(p.Health, Is.EqualTo(health));
                bool struck = false;
                for (int i = 0; i < 12 * 30 && !struck; i++)
                {
                    f.Order = new Order { Gait = Gait.Strike, Prey = p.Id };
                    double before = p.Health; s.Tick(a);
                    if (p.Health >= before) continue;
                    struck = true; hits++;
                    Assert.That(s.Physics.HasClearReach(f.X, f.Z, p.Body.X, p.Body.Z), $"bitten through something at {x:F0}, {z:F0}");
                }
                if (struck) wentRound++;
            }
            TestContext.Out.WriteLine($"in {wentRound} of 40 places it came round and bit");
            Assert.That(wentRound, Is.GreaterThan(30), "a trunk is no refuge: they come round it");
        }
    }
}
