using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>The town with travellers in it who get in everybody's way: on doorsteps, under lamps, behind counters.</summary>
    public sealed class TownCrowdTests
    {
        private static readonly WorldMap Map = new WorldMap();
        private static readonly TownPlan Plan = TownPlan.Of(Map);

        private static GameServer Server(uint seed, IPersistence? persistence = null) => new GameServer(Map, new GameServerOptions { Seed = seed, AllowDevCommands = true, Hunts = false, Persistence = persistence });
        private static bool IsInDoorway(double x, double z) => Plan.Houses.Any(h => Math.Min(h.Sill.DistanceTo(x, z), h.Hall.DistanceTo(x, z)) < 1.4) || ShopTests.IsOnStairs(Map, x, z, 1.4);

        /// <summary>Moves a traveller without regard for walls, which is worse for everybody than any player could be.</summary>
        private static void Walk(ServerPlayer p, GroundPoint to)
        {
            Body b = p.Body;
            double dx = to.X - b.X, dz = to.Z - b.Z, d = Math.Sqrt(dx * dx + dz * dz), v = Math.Min(4.4, d * 6), k = d < 1e-6 ? 0 : v / d;
            b.VelocityX = dx * k; b.VelocityZ = dz * k; b.X += dx * k / 30; b.Z += dz * k / 30; p.Health = 100;
        }

        [TestCase(3u, 0.0)]
        [TestCase(4u, 0.45)]
        [TestCase(22u, 0.2)]
        [TestCase(24u, 0.2)]
        public void FourInTheWayMakeNobodyStumbleClipOrVanish(uint seed, double start)
        {
            GameServer s = Server(seed);
            Bot[] bots = Enumerable.Range(0, 4).Select(i => Bot.Join(s, "Nuisance" + i)).ToArray();
            ServerPlayer[] ps = bots.Select(b => s.Player(b)).ToArray();
            s.Clock.Time = start; s.Run(1);
            var solids = new SolidIndex(Map);
            var random = new Random((int)seed);
            Timetable[] homes = Plan.WithPeople().Timetables.Where(t => t.Home != null).ToArray();
            var faults = new Dictionary<string, (int Count, string First)>();
            void Fault(string what, Townsperson t) { faults.TryGetValue(what, out (int Count, string First) f); faults[what] = (f.Count + 1, f.First ?? $"{t.Info.Id} at {t.X:F1}, {t.Z:F1}, time {s.Clock.Time:F3}"); }
            int n = s.Townspeople.Count, stumbles = 0;
            var was = s.Townspeople.Select(t => (t.X, t.Z, t.Yaw, VX: 0.0, VZ: 0.0, In: t.Indoors)).ToArray();
            var back = Enumerable.Range(0, n).Select(_ => new Queue<long>()).ToArray();
            var goal = new GroundPoint[4];
            var until = new double[4];
            // People wait five seconds for somebody in a doorway, and then squeeze past.
            var stood = new double[4];
            s.Run(DayCycle.Default.Length / 2, () =>
            {
                for (int p = 0; p < 4; p++)
                {
                    if (s.Now > until[p])
                    {
                        Townsperson[] outside = s.Townspeople.Where(t => !t.Indoors && Math.Abs(t.X) < 100 && Math.Abs(t.Z) < 110).ToArray();
                        Townsperson any = outside[random.Next(outside.Length)];
                        until[p] = s.Now + 4 + random.NextDouble() * 12 + (p == 1 || p == 2 ? 25 : 0);
                        goal[p] = p == 1 ? homes[random.Next(homes.Length)].Home!.Step : p == 2 ? Plan.Lamps[random.Next(Plan.Lamps.Count)].Stand : new GroundPoint(any.X + random.NextDouble(), any.Z + random.NextDouble());
                        if (p == 0) bots[p].Send(new InteractMessage(any.Id));
                    }
                    Walk(ps[p], goal[p]);
                    stood[p] = Math.Abs(ps[p].Body.VelocityX) + Math.Abs(ps[p].Body.VelocityZ) < 0.05 ? stood[p] + 1 / 30.0 : 0;
                }
                for (int i = 0; i < n; i++)
                {
                    Townsperson t = s.Townspeople[i];
                    double vx = (t.X - was[i].X) * 30, vz = (t.Z - was[i].Z) * 30;
                    if (t.Indoors != was[i].In) { if (!Plan.Houses.Any(h => h.Hall.DistanceTo(t.X, t.Z) < 0.3) && !ShopTests.IsOnStairs(Map, t.X, t.Z, 0.3)) Fault("vanished", t); vx = vz = 0; }
                    else if (!t.Indoors)
                    {
                        if (GameMath.Distance(vx, vz, 0, 0) > 3.4) Fault("jumped", t);
                        if (Math.Abs(GameMath.WrapAngle(t.Yaw - was[i].Yaw)) > 0.1) Fault("spun", t);
                        double nearest = ps.Min(p => p.DistanceTo(t.X, t.Z));
                        if (nearest > 1.3 && GameMath.Distance(vx, vz, was[i].VX, was[i].VZ) > 0.35) stumbles++;
                        if (vx * was[i].VX + vz * was[i].VZ < -0.02) back[i].Enqueue(s.TickCount);
                        while (back[i].Count > 0 && back[i].Peek() < s.TickCount - 30) back[i].Dequeue();
                        if (back[i].Count >= 4) Fault("trembled", t);
                        if (solids.IsBlocked(t.X, t.Z, 0.3) && !IsInDoorway(t.X, t.Z)) Fault("stood in a wall", t);
                        for (int j = i + 1; j < n; j++) { Townsperson o = s.Townspeople[j]; if (!o.Indoors && GameMath.Distance(o.X, o.Z, t.X, t.Z) < 0.55) Fault("touched " + o.Info.Id, t); }
                        if (IsInDoorway(t.X, t.Z) && Enumerable.Range(0, 4).Any(p => ps[p].DistanceTo(t.X, t.Z) < 0.4 && stood[p] > 0 && stood[p] < 4.5)) Fault("walked through a traveller", t);
                    }
                    was[i] = (t.X, t.Z, t.Yaw, vx, vz, t.Indoors);
                }
            });
            TestContext.WriteLine($"{stumbles} sudden changes of pace in six minutes");
            Assert.That(faults.Select(f => $"{f.Key}: {f.Value.Count}, first {f.Value.First}"), Is.Empty);
            // Before people slid along walls and finished their last step there were about 350.
            Assert.That(stumbles, Is.LessThan(40));
        }

        [TestCase("innkeep")]
        [TestCase("baker")]
        [TestCase("merchant")]
        [TestCase("chandler")]
        [TestCase("smith")]
        [TestCase("apothecary")]
        [TestCase("warden_captain")]
        public void NobodyCanKeepAShopShutByStandingInTheWay(string id)
        {
            foreach (bool atDoor in new[] { true, false })
            {
                GameServer s = Server(5);
                ServerPlayer p = s.Player(Bot.Join(s, "Nuisance"));
                Timetable t = Plan.WithPeople().Timetables.First(x => x.Who.Id == id);
                GroundPoint at = atDoor ? t.Home!.Step : t.Duties[0].Stops[t.Duties[0].Stops.Count - 1].At;
                Townsperson n = s.Townspeople.First(q => q.Info.Id == id);
                s.Clock.Time = 0.97;
                s.Run(30 + DayCycle.Default.Dawn * 1.2, () => Walk(p, at));
                Assert.That(s.Clock.Day, Is.EqualTo(2));
                Assert.That((n.Indoors, n.Act == "move"), Is.EqualTo((false, false)), $"{id} is at work, at door {atDoor}");
                if (n.Info.Shop is ShopId shop) Assert.That(s.Town!.Shops[(int)shop], $"{id}, at door {atDoor}");
            }
        }

        /// <summary>One shops, one stands under the gate, one is on the road and one at the abbey. The town lives for the first two as if they were alone.</summary>
        [Test]
        public void ACompanyInFourPlacesFindsEachOfThemAlive()
        {
            GameServer s = Server(11);
            Bot[] bots = Enumerable.Range(0, 4).Select(i => Bot.Join(s, "Far" + i)).ToArray();
            bots[1].Dev("tp", 0, -118); bots[2].Dev("road", 2200); bots[3].Dev("tp", Map.Terrain.Abbey.X + 6, Map.Terrain.Abbey.Z + 20);
            s.Clock.Time = 0.97; s.Run(1);
            int most = 0, dark = 0;
            var was = new Dictionary<int, GroundPoint>();
            var watch = System.Diagnostics.Stopwatch.StartNew();
            for (int part = 0; part < 24; part++)
            {
                s.Run(DayCycle.Default.Length / 24);
                // Half a minute on the way without a step. The two at the abbey have no errands.
                string[] stuck = s.Townspeople.Where(t => !t.Indoors && t.Z > -1000 && t.Act == "move" && was.TryGetValue(t.Id, out GroundPoint p) && p.DistanceTo(t.X, t.Z) < 0.05).Select(t => t.Info.Id).ToArray();
                Assert.That(stuck, Is.Empty, $"at {s.Clock.Time:F2}");
                foreach (Townsperson t in s.Townspeople) if (t.Act == "move" && !t.Indoors) was[t.Id] = new GroundPoint(t.X, t.Z); else was.Remove(t.Id);
                int open = Enumerable.Range(0, s.Town!.Shops.Count).Count(i => s.Town.Shops[i]);
                most = Math.Max(most, open);
                if (s.Clock.Time > 0.3 && s.Clock.Time < 0.4) Assert.That(open, Is.EqualTo(7), "every shop at noon");
                if (s.Clock.Phase == DayPhase.Night && s.Clock.Time < 0.8) dark = Math.Max(dark, Enumerable.Range(0, s.Town.Lamps.Count).Count(i => !s.Town.Lamps[i]));
                Assert.That(bots[3].Sees(e => e.Kind == EntityKind.Npc), "somebody at the abbey");
                Assert.That(bots[2].Sees(e => e.Kind == EntityKind.Npc), Is.False);
            }
            TestContext.WriteLine($"{watch.Elapsed.TotalMilliseconds / (DayCycle.Default.Length * 30):F2} ms for a tick, at most {dark} lamps dark at night");
            Assert.That(dark, Is.LessThan(3));
            // Whoever comes back from the road finds the town at its present hour.
            bots[2].Dev("tp", 6, -10); s.Run(1);
            Assert.That(bots[2].Entities.Count(e => e.Kind == EntityKind.Npc), Is.EqualTo(bots[0].Entities.Count(e => e.Kind == EntityKind.Npc)).Within(8));
        }

        [Test]
        public void AWorldThatIsLoadedAtAnyHourHasTheTownOfThatHour()
        {
            var save = new MemoryPersistence();
            GameServer s = Server(5, save);
            string token = Bot.Join(s, "Sleeper").Token;
            for (int k = 0; k < 12; k++)
            {
                s.Run(60);
                s.SaveAll();
                GameServer o = Server(5, save);
                o.Restore(save.LoadWorld());
                Bot.Join(o, "Sleeper", token);
                int Differ(Marks x, Marks y) => Enumerable.Range(0, x.Count).Count(i => x[i] != y[i]);
                TownState a = s.Town!, b = o.Town!;
                // Whoever is in the middle of a round may be a lamp or a stall ahead, and those on their way home are home already.
                Assert.That(Differ(a.Lamps, b.Lamps), Is.LessThan(7), $"lamps at {s.Clock.Seconds:F0} s");
                Assert.That(Differ(a.Stalls, b.Stalls), Is.LessThan(6), $"stalls at {s.Clock.Seconds:F0} s");
                Assert.That(Enumerable.Range(0, s.Townspeople.Count).Count(i => s.Townspeople[i].Indoors != o.Townspeople[i].Indoors), Is.LessThan(18), $"people at {s.Clock.Seconds:F0} s");
            }
        }
    }
}
