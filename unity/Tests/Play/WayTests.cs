using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using LongNight.Rules;
using LongNight.Session;
using NUnit.Framework;

namespace LongNight.Play.Tests
{
    /// <summary>The way out of the city, and every other way that the map can show.</summary>
    public class WayTests
    {
        private static readonly WorldMap Map = new WorldMap();
        private static readonly Goals Goals = new Goals(Map);
        private static readonly SolidIndex Solids = new SolidIndex(Map);
        private static readonly Lazy<Ways> Known = new Lazy<Ways>(() => new Ways(new WorldMap()));

        [OneTimeSetUp]
        public void Measure()
        {
            var clock = Stopwatch.StartNew();
            var map = new WorldMap();
            double world = clock.Elapsed.TotalMilliseconds;
            var ways = new Ways(map);
            double grid = clock.Elapsed.TotalMilliseconds - world;
            var path = new List<GroundPoint>();
            ways.TryFind(new GroundPoint(90, -3), Goals.Threshold, path);
            TestContext.Progress.WriteLine($"World {world:0} ms, ground of the city {grid:0} ms, first way {clock.Elapsed.TotalMilliseconds - world - grid:0.0} ms");
        }

        private static List<GroundPoint> Find(GroundPoint from, GroundPoint to)
        {
            var path = new List<GroundPoint>();
            Assert.That(Known.Value.TryFind(from, to, path), $"No way from {from} to {to}.");
            return path;
        }

        /// <summary>Nothing solid on any step, with the room that a body needs.</summary>
        private static void AssertIsWalkable(List<GroundPoint> path, double body = 0.32)
        {
            for (int i = 1; i < path.Count; i++)
            {
                GroundPoint a = path[i - 1], b = path[i];
                int n = Math.Max(1, (int)Math.Ceiling(a.DistanceTo(b) / 0.2));
                for (int k = 0; k <= n; k++)
                {
                    double t = (double)k / n, x = a.X + (b.X - a.X) * t, z = a.Z + (b.Z - a.Z) * t;
                    Assert.That(Solids.IsBlocked(x, z, body), Is.False, $"Something stands at {x:0.0}, {z:0.0}, between {a} and {b}.");
                }
            }
        }

        private static IEnumerable<GroundPoint> PlacesInside()
        {
            var random = new Rng(99);
            for (int n = 0; n < 160;)
            {
                double x = random.Range(-112, 112), z = random.Range(-112, 112);
                if (GameMath.Distance(x, z, 0, 0) > 112 || Solids.IsBlocked(x, z, 0.5)) continue;
                // Yards that are closed on every side have no way out for anybody, and nobody can get in.
                if (!Known.Value.TryStand(new GroundPoint(x, z), out GroundPoint at, 0.2)) continue;
                n++;
                yield return at;
            }
        }

        [Test]
        public void EveryPlaceInsideTheWallsHasAWayOut()
        {
            double longest = 0;
            foreach (GroundPoint from in PlacesInside())
            {
                List<GroundPoint> path = Find(from, Goals.WayOut.At);
                AssertIsWalkable(path);
                Assert.That(path[0].DistanceTo(from), Is.LessThan(0.01));
                Assert.That(path[path.Count - 1].DistanceTo(Goals.WayOut.At), Is.LessThan(1.5));
                // Through the arch and over no wall.
                GroundPoint gate = path.OrderBy(p => Math.Abs(p.Z - Gravehaven.GateZ)).First();
                Assert.That(Math.Abs(gate.X), Is.LessThan(2.8), $"From {from} the way leaves the city at {gate}.");
                double length = path.Zip(path.Skip(1), (a, b) => a.DistanceTo(b)).Sum();
                longest = Math.Max(longest, length / Math.Max(20, from.DistanceTo(Goals.WayOut.At)));
            }
            Assert.That(longest, Is.LessThan(3), "No detour is absurd.");
        }

        [Test]
        public void EveryShopAndGreatHouseCanBeReached()
        {
            var spawn = new GroundPoint(Gravehaven.SpawnX, Gravehaven.SpawnZ);
            Assert.That(Goals.Houses.Count, Is.EqualTo(Goals.Shops.Count));
            Assert.That(Goals.Shops.Where(s => s != null).Select(s => s!.Value), Is.EquivalentTo(new[] { ShopId.Apothecary, ShopId.Smith, ShopId.Innkeep, ShopId.Baker, ShopId.Merchant, ShopId.Pawnbroker, ShopId.Chandler }));
            foreach (Goal g in Goals.Houses)
            {
                foreach (GroundPoint from in new[] { spawn, new GroundPoint(80, -3), new GroundPoint(-40, 60) })
                {
                    List<GroundPoint> path = Find(from, g.At);
                    AssertIsWalkable(path);
                    // Near enough to speak with whoever stands there.
                    Assert.That(path[path.Count - 1].DistanceTo(g.At), Is.LessThan(2.2), g.Name);
                }
            }
        }

        [Test]
        public void EveryPlaceOnTheRoadCanBeReachedFromTheSquare()
        {
            var spawn = new GroundPoint(Gravehaven.SpawnX, Gravehaven.SpawnZ);
            foreach (Goal g in Goals.Places)
            {
                List<GroundPoint> path = Find(spawn, g.At);
                AssertIsWalkable(path);
                Assert.That(path[path.Count - 1].DistanceTo(g.At), Is.LessThan(8), g.Name);
                // Back again. Only the door of the cottage is too narrow for a way through it.
                AssertIsWalkable(Find(g.At, spawn).Skip(g.Id == "cottage" ? 2 : 1).ToList());
            }
        }

        [Test]
        public void WhoeverStandsBehindTheCityIsLedRoundIt()
        {
            foreach ((double x, double z) in new[] { (0.0, 150.0), (150, 20), (-145, 60), (-300, 100) })
                foreach (GroundPoint p in Find(new GroundPoint(x, z), Goals.Threshold).Skip(1)) Assert.That(GameMath.Distance(p.X, p.Z, 0, 0) > 125 || p.Z < -115, p.ToString());
        }

        [Test]
        public void NoWayLeadsThroughTheRiver()
        {
            LandTerrain land = Map.Terrain;
            RoadPoint abbey = land.Road.At(land.Road.Length);
            GroundPoint[] ends = { Goals.Threshold, new GroundPoint(abbey.X, abbey.Z), new GroundPoint(land.Bridge.X, land.Bridge.Z) };
            // Some of the way along both banks, near the water and well into the wood.
            var banks = new List<GroundPoint>();
            for (double x = -300; x <= 400; x += 25)
                foreach (double off in new[] { 10.0, 16, 30, 70 })
                    foreach (int side in new[] { -1, 1 })
                    {
                        double z = RiverAt(x) + side * off / 0.92;
                        if (!Solids.IsBlocked(x, z, 0.5)) banks.Add(new GroundPoint(x, z));
                    }
            Assert.That(banks.Count, Is.GreaterThan(150));
            foreach (GroundPoint from in banks)
                foreach (GroundPoint to in ends) { AssertIsDry(Find(from, to)); AssertIsDry(Find(to, from)); }
            for (int i = 0; i + 37 < banks.Count; i += 3) AssertIsDry(Find(banks[i], banks[i + 37]));

            // The middle of the river, from how far away it is.
            double RiverAt(double x)
            {
                double best = 0, least = double.PositiveInfinity;
                for (double z = LandTerrain.RiverZ - 80; z < LandTerrain.RiverZ + 80; z += 0.5) { double d = land.RiverDistance(x, z); if (d < least) { least = d; best = z; } }
                return best;
            }

            void AssertIsDry(List<GroundPoint> path)
            {
                for (int i = 1; i < path.Count; i++)
                    for (double k = 0, n = Math.Ceiling(path[i - 1].DistanceTo(path[i])); k <= n; k++)
                    {
                        double x = GameMath.Lerp(path[i - 1].X, path[i].X, k / Math.Max(1, n)), z = GameMath.Lerp(path[i - 1].Z, path[i].Z, k / Math.Max(1, n));
                        Assert.That(land.RiverDistance(x, z) >= 7.9 || land.Bridge.Covers(x, z), $"The way from {path[0]} to {path[path.Count - 1]} is wet at {x:0}, {z:0}.");
                    }
            }
        }

        /// <summary>Wherever a body has room there is an answer, also between two trunks where only just one fits.</summary>
        [Test]
        public void EveryPlaceBesideTheRoadHasAWay()
        {
            var random = new Rng(7);
            var path = new List<GroundPoint>();
            foreach (GroundPoint tight in new[] { new GroundPoint(-309.15, -1592.59) }) Assert.That(Known.Value.TryFind(tight, Goals.Threshold, path), tight.ToString());
            for (int n = 0; n < 700;)
            {
                RoadPoint p = Map.Terrain.Road.At(random.Range(80, Map.Terrain.Road.Length - 100));
                double a = random.Range(0, GameMath.Tau), r = random.Range(6, 50), x = p.X + Math.Sin(a) * r, z = p.Z + Math.Cos(a) * r;
                if (Solids.IsBlocked(x, z, 0.42)) continue;
                n++;
                Assert.That(Known.Value.TryFind(new GroundPoint(x, z), Goals.Threshold, path), $"{x}, {z}");
            }
        }

        [Test]
        public void NobodyIsSentIntoAWall()
        {
            Assert.That(Known.Value.TryStand(new GroundPoint(0, 118), out _, 1), Is.False);
            Placement house = Map.Settlements.First(p => p.Kind == "house" && p.Tag == "Guild of Wardens");
            var path = new List<GroundPoint>();
            Assert.That(Known.Value.TryFind(default, new GroundPoint(house.X, house.Z), path) && path[path.Count - 1].DistanceTo(house.X, house.Z) < 4, Is.False);
        }

        [Test]
        public void EachStageHasItsGoal()
        {
            Goal? At(int stage) { QuestState q = Expedition.StateAt(stage, Map); return Goals.OfStage(stage, q.Title, q.Target); }
            Assert.That(At(0)!.Name, Is.EqualTo("Captain Ysolde"));
            Assert.That(At(0)!.At.DistanceTo(24.5, 9), Is.LessThan(0.01));
            Assert.That(At(1)!.Name, Is.EqualTo("The north gate"));
            Assert.That(At(1)!.IsOutside, Is.True);
            for (int i = 2; i <= 4; i++) Assert.That(At(i)!.At.DistanceTo(Expedition.StateAt(i, Map).Target!.Value), Is.LessThan(31), i.ToString());
            Assert.That((At(2)!.Name, At(3)!.Name, At(4)!.Name, At(5)!.Name), Is.EqualTo(("Signs of the caravan", "The rest of the caravan", "Saint Veyr's Abbey", "Prior Anselm")));
            Assert.That(At(6), Is.Null, "The last stage leads nowhere.");
            var spawn = new GroundPoint(Gravehaven.SpawnX, Gravehaven.SpawnZ);
            for (int i = 0; i <= 5; i++) AssertIsWalkable(Find(spawn, At(i)!.At));
            // The first way of the game, from where everybody wakes.
            Assert.That(new Route(At(0)!, Find(spawn, At(0)!.At)).Length, Is.InRange(35, 75));
            Assert.That(new Route(At(1)!, Find(spawn, At(1)!.At)).Length, Is.InRange(100, 130));
        }

        [Test]
        public void AStageThatNobodyKnowsUsesWhatTheServerSays()
        {
            Goal g = Goals.OfStage(6, "Something new", new GroundPoint(5, -300))!;
            Assert.That((g.Name, g.At.Z), Is.EqualTo(("Something new", -300.0)));
        }

        [Test]
        public void TheCaptainSleepsWhenTheMapSaysSo()
        {
            GameServer server = Worlds.Server();
            var link = new SlowLink(server, 0);
            link.Send(new JoinMessage(Protocol.Version, "Mara", null, CallingId.Soldier));
            for (int i = 0; i < 40; i++) link.Tick();
            Goal captain = Goals.OfStage(0, "", null)!;
            foreach (double time in new[] { 0.2, 0.5, 0.7, 0.9, 0.99 })
            {
                server.Clock.Time = time;
                for (int i = 0; i < 1500; i++) link.Tick();
                double x = double.NaN, z = 0;
                while (link.TryReceive(out ServerMessage m))
                    if (m is SnapshotMessage s) { x = double.NaN; foreach (EntityState e in s.Entities) if (e.Name == captain.Name) { x = e.X; z = e.Z; } }
                bool isAtPost = !double.IsNaN(x) && captain.At.DistanceTo(x, z) < 3;
                Assert.That(isAtPost, Is.EqualTo(!Goals.IsAbed(captain, server.Clock.Time, server.Clock.Cycle)), $"at {server.Clock.Time:0.000}");
            }
        }

        [Test]
        public void AWayIsFollowedToItsEnd()
        {
            var points = new List<GroundPoint> { new GroundPoint(0, 0), new GroundPoint(10, 0), new GroundPoint(10, 10), new GroundPoint(0, 10) };
            var route = new Route(Goals.WayOut, points);
            Assert.That((route.Length, route.Left), Is.EqualTo((30.0, 30.0)));
            route.Follow(5, 1);
            Assert.That((route.Left, route.Off), Is.EqualTo((25.0, 1.0)));
            Assert.That((route.Ahead(8).X, route.Ahead(8).Z), Is.EqualTo((10.0, 3.0)));
            route.Follow(10, 5); route.Follow(5, 10);
            Assert.That(route.Left, Is.EqualTo(5).Within(1e-9));
            Assert.That(route.Ahead(50).DistanceTo(0, 10), Is.Zero);
        }

        // --- The guide ---

        private static void Settle(Guide guide, Study study, double x, double z)
        {
            for (int i = 0; i < 4000; i++) { guide.Step(x, z, 0.02); if (study.IsIdle && (guide.Goal == null || guide.Route != null)) return; System.Threading.Thread.Sleep(2); }
            Assert.Fail(study.Fault?.ToString() ?? "No way was found in time.");
        }

        [Test]
        public void TheGuideLeadsOutOfTheCityAndBackToTheErrand()
        {
            using var study = new Study();
            var guide = new Guide(Map, study);
            guide.SetStage(Expedition.StateAt(0, Map));
            Settle(guide, study, 0, -22);
            Assert.That(guide.Route!.Goal.Name, Is.EqualTo("Captain Ysolde"));

            Assert.That(guide.ToggleWayOut(), Is.True);
            Goal? arrived = null;
            guide.Arrived += g => arrived = g;
            Settle(guide, study, 0, -22);
            Assert.That(guide.Route!.Goal, Is.SameAs(Goals.WayOut).Or.Property("Name").EqualTo("The north gate"));
            GroundPoint at = new GroundPoint(0, -22);
            for (int i = 0; i < 400 && arrived == null; i++)
            {
                GroundPoint to = guide.Route!.Ahead(1.2);
                Assert.That(Solids.IsBlocked(to.X, to.Z, 0.32), Is.False);
                at = to;
                guide.Step(at.X, at.Z, 0.2);
            }
            Assert.That(arrived?.Kind, Is.EqualTo(GoalKind.WayOut));
            Assert.That(guide.Goal!.Name, Is.EqualTo("Captain Ysolde"));

            // The same key outside the walls leads home, through the arch.
            guide.ToggleWayOut();
            Settle(guide, study, 0, -160);
            Assert.That(guide.Route!.End.DistanceTo(Goals.Within), Is.LessThan(1));
            AssertIsWalkable(guide.Route.Points.ToList());
            guide.Step(0, -112, 0.02);
            Assert.That(guide.Chosen, Is.Null, "The player is home.");

            // A second press takes it back.
            guide.ToggleWayOut();
            Assert.That(guide.ToggleWayOut(), Is.False);
            guide.Wander();
            Assert.That(guide.Goal, Is.Null);
            guide.SetStage(Expedition.StateAt(1, Map));
            Assert.That(guide.Goal!.Name, Is.EqualTo("The north gate"));
        }

        [Test]
        public void AMarkThatNobodyCanWalkToIsRefused()
        {
            using var study = new Study();
            var guide = new Guide(Map, study);
            guide.SetStage(Expedition.StateAt(1, Map));
            Goal? refused = null;
            guide.Refused += g => refused = g;
            guide.ChoosePlace(new GroundPoint(-2000, 0));
            for (int i = 0; i < 4000 && refused == null; i++) { guide.Step(0, -22, 0.02); System.Threading.Thread.Sleep(1); }
            Assert.That(refused?.Kind, Is.EqualTo(GoalKind.Own));
            Assert.That(guide.Goal!.Kind, Is.EqualTo(GoalKind.Errand));
        }

        [Test]
        public void AStrayingPlayerGetsANewWayAndAFrameMakesNoGarbage()
        {
            using var study = new Study();
            var guide = new Guide(Map, study);
            guide.SetStage(Expedition.StateAt(1, Map));
            Settle(guide, study, 0, -22);
            int had = guide.Version;
            long before = GC.GetAllocatedBytesForCurrentThread();
            for (int i = 0; i < 1000; i++) guide.Step(0, -22 - i * 0.004, 0.01);
            Assert.That(GC.GetAllocatedBytesForCurrentThread() - before, Is.Zero);
            for (int i = 0; i < 3000 && guide.Version == had; i++) { guide.Step(60, -3, 0.02); System.Threading.Thread.Sleep(1); }
            Assert.That(guide.Route!.Points[0].DistanceTo(60, -3), Is.LessThan(0.1));
        }

        /// <summary>From deep in the wood the first way is only a direction. Near the road it becomes a real one.</summary>
        [Test]
        public void ADirectionBecomesAWayOnceTheRoadIsNear()
        {
            using var study = new Study();
            var guide = new Guide(Map, study);
            int walks = 0;
            foreach (double along in new[] { 900.0, 1500, 3000 })
            {
                Wayside deep = Map.Terrain.Road.Beside(along, 120);
                if (!Known.Value.TryStand(new GroundPoint(deep.X, deep.Z), out GroundPoint at)) continue;
                guide.Choose(null); guide.SetStage(Expedition.StateAt(1, Map));
                Settle(guide, study, at.X, at.Z);
                if (double.IsPositiveInfinity(guide.Route!.RoughLeft)) continue;
                walks++;
                int had = guide.Version;
                for (int i = 0; i < 400 && guide.Route!.RoughLeft > 45 && !double.IsPositiveInfinity(guide.Route.RoughLeft); i++) { at = guide.Route.Ahead(0.5); guide.Step(at.X, at.Z, 0.1); }
                for (int i = 0; i < 3000 && guide.Version == had; i++) { guide.Step(at.X, at.Z, 0.02); System.Threading.Thread.Sleep(1); }
                Assert.That(guide.Version, Is.GreaterThan(had));
                Assert.That(guide.Route!.RoughLeft, Is.EqualTo(double.PositiveInfinity), $"beside {along}");
                AssertIsWalkable(guide.Route.Points.Skip(1).ToList());
            }
            Assert.That(walks, Is.GreaterThan(0));
        }

        /// <summary>A search that fails must not leave the player waiting.</summary>
        [Test]
        public void AFaultInTheStudyIsARefusal()
        {
            using var study = new Study(() => null!);
            var guide = new Guide(Map, study);
            Goal? refused = null;
            guide.Refused += g => refused = g;
            guide.ChoosePlace(new GroundPoint(double.NaN, double.NaN));
            for (int i = 0; i < 4000 && refused == null; i++) { guide.Step(0, -22, 0.02); System.Threading.Thread.Sleep(1); }
            Assert.That(refused, Is.Not.Null);
            Assert.That(study.Fault, Is.Not.Null, "It is not hidden either.");
        }

        // --- What is known ---

        [Test]
        public void OnlyWhatWasComeNearIsKnown()
        {
            var d = new Discovery();
            Assert.That(d.Knows(0, 0), Is.True, "Everybody knows the city.");
            Landmark wagon = Map.FindLandmark("wagon")!, bridge = Map.FindLandmark("bridge")!;
            Assert.That(d.Knows(wagon.X, wagon.Z), Is.False);
            for (double s = 0; s < wagon.Along; s += 3) { RoadPoint p = Map.Terrain.Road.At(s); d.Visit(p.X, p.Z); }
            foreach (Landmark l in Map.Landmarks) Assert.That(d.Knows(l.X, l.Z), Is.EqualTo(l.Along <= wagon.Along), l.Name);
            int version = d.Version;
            RoadPoint again = Map.Terrain.Road.At(500);
            Assert.That(d.Reveal(again.X, again.Z), Is.False);
            Assert.That(d.Version, Is.EqualTo(version));

            var back = new Discovery(d.ToText());
            Assert.That(back.Knows(wagon.X, wagon.Z), Is.True);
            Assert.That(back.Knows(bridge.X, bridge.Z), Is.False);
            Assert.That(back.ToText(), Is.EqualTo(d.ToText()));
            Assert.That(new Discovery("nonsense").Knows(wagon.X, wagon.Z), Is.False);
            Assert.That(new Discovery("bm9uc2Vuc2U=").Knows(wagon.X, wagon.Z), Is.False);
            // The whole of the world is on the sheet.
            foreach (Landmark l in Map.Landmarks) { back.Reveal(l.X, l.Z); Assert.That(back.Knows(l.X, l.Z), l.Name); }
        }
    }
}
