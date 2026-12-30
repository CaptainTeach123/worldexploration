using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>Shops that can be entered: their doors, their rooms, those who keep them and those who buy there.</summary>
    public sealed class ShopTests
    {
        private static readonly WorldMap Map = new WorldMap();
        private static readonly IReadOnlyList<ShopRoom> Rooms = ShopRoom.In(Map);
        private static IEnumerable<ShopId> Behind() => Rooms.Where(r => !r.IsWorkshop).Select(r => r.Shop);
        private static ShopRoom Room(ShopId shop) => Rooms.First(r => r.Shop == shop);

        internal static bool IsOnStairs(WorldMap map, double x, double z, double within) =>
            ShopRoom.In(map).Any(r => !r.IsWorkshop && Math.Min(r.Stairs.DistanceTo(x, z), within > 1 ? r.StairFoot.DistanceTo(x, z) : double.PositiveInfinity) < within);
        /// <summary>The place before the counter of a shop, or before its trader in a world without rooms.</summary>
        internal static GroundPoint Before(WorldMap map, ShopId shop)
        {
            ShopRoom? r = ShopRoom.In(map).FirstOrDefault(q => q.Shop == shop);
            return r != null ? r.PointOf(r.Buyer) : new GroundPoint(-23.6, -14.5);
        }

        private static GameServer Server(uint seed = 9, IPersistence? persistence = null) => new GameServer(Map, new GameServerOptions { Seed = seed, AllowDevCommands = true, Hunts = false, Persistence = persistence });
        private static Townsperson Trader(GameServer s, ShopId shop) => s.Townspeople.First(n => n.Info.Shop == shop);

        /// <summary>Walks a body along a straight line through the real physics, and says how near it came.</summary>
        private static double Push(PlainPhysics physics, ref GroundPoint at, GroundPoint to, double seconds = 6)
        {
            double x = at.X, z = at.Z, y = physics.GroundHeight(x, z);
            for (int i = 0; i < seconds * 30; i++)
            {
                double dx = to.X - x, dz = to.Z - z, d = Math.Sqrt(dx * dx + dz * dz);
                if (d < 0.05) break;
                double k = Math.Min(0.1, d) / d;
                physics.MoveCapsule(ref x, ref y, ref z, dx * k, -0.1, dz * k);
            }
            at = new GroundPoint(x, z);
            return at.DistanceTo(to);
        }

        private static PlainPhysics Physics(ShopRoom r)
        {
            var physics = new PlainPhysics(Map);
            physics.Focus(new[] { new GroundPoint(r.House.X, r.House.Z) });
            return physics;
        }

        [Test]
        public void SevenCanBeEnteredAndTheBareWorldHasNone()
        {
            Assert.That(Rooms.Select(r => r.Shop), Is.EquivalentTo(new[] { ShopId.Apothecary, ShopId.Smith, ShopId.Innkeep, ShopId.Baker, ShopId.Merchant, ShopId.Pawnbroker, ShopId.Chandler }));
            Assert.That(ShopRoom.In(WorldMap.Bare()), Is.Empty);
        }

        [TestCaseSource(nameof(Behind))]
        public void DoorsAreWhereTheHousesHaveThem(ShopId shop) => Assert.That(Room(shop).DoorAt, Is.EqualTo(HouseDoor.AlongFront(Room(shop).House)).Within(0.002));

        [TestCaseSource(nameof(Behind))]
        public void APlayerWalksInToTheCounterAndOutAgain(ShopId shop)
        {
            ShopRoom r = Room(shop);
            PlainPhysics physics = Physics(r);
            GroundPoint at = r.Outside, inside = r.Entry;
            Assert.That(physics.IsBlocked(at.X, at.Z, TownGrid.Body), Is.False, "the step is free");
            Assert.That(Push(physics, ref at, inside), Is.LessThan(0.1), "through the door");
            var path = new List<GroundPoint>();
            Assert.That(r.TryFind(at, r.PointOf(r.Buyer), path));
            foreach (GroundPoint p in path) Assert.That(Push(physics, ref at, p), Is.LessThan(0.2), $"to the counter by {p.X:F1}, {p.Z:F1}");
            Assert.That(r.TryFind(at, r.Outside, path));
            foreach (GroundPoint p in path) Assert.That(Push(physics, ref at, p), Is.LessThan(0.2), $"out by {p.X:F1}, {p.Z:F1}");
        }

        [TestCaseSource(nameof(Behind))]
        public void EveryPlaceOfWorkCanBeReachedAndIsFree(ShopId shop)
        {
            ShopRoom r = Room(shop);
            PlainPhysics physics = Physics(r);
            var path = new List<GroundPoint>();
            GroundPoint[] all = r.Works.Concat(r.Looks).Concat(r.Seats).Concat(new[] { r.Counter, r.Buyer, r.Latch, r.Foot }).Select(p => r.PointOf(p)).Append(r.Entry).Append(r.Outside).ToArray();
            foreach (GroundPoint p in all) Assert.That(physics.IsBlocked(p.X, p.Z, TownGrid.Body), Is.False, $"room to stand at {p.X:F2}, {p.Z:F2}");
            foreach (GroundPoint a in all)
                foreach (GroundPoint b in all)
                {
                    Assert.That(r.TryFind(a, b, path), $"from {a.X:F1}, {a.Z:F1} to {b.X:F1}, {b.Z:F1}");
                    GroundPoint last = a;
                    foreach (GroundPoint p in path)
                    {
                        for (int i = 0; i <= 20; i++) Assert.That(physics.IsBlocked(last.X + (p.X - last.X) * i / 20, last.Z + (p.Z - last.Z) * i / 20, TownGrid.Body), Is.False, $"{a.X:F1}, {a.Z:F1} to {b.X:F1}, {b.Z:F1} near {p.X:F1}, {p.Z:F1}");
                        last = p;
                    }
                }
        }

        /// <summary>From everywhere in a room where somebody can stand, the door can be reached. No gap between two shelves holds anybody.</summary>
        [TestCaseSource(nameof(Behind))]
        public void ThereIsNoPlaceFromWhichOneCannotLeave(ShopId shop)
        {
            ShopRoom r = Room(shop);
            PlainPhysics physics = Physics(r);
            const double cell = 0.1, body = Moving.Radius;
            var free = new HashSet<(int, int)>();
            for (int i = -90; i <= 90; i++) for (int j = -90; j <= 90; j++) { double x = r.House.X + i * cell, z = r.House.Z + j * cell; if (r.Contains(x, z) && !physics.IsBlocked(x, z, body)) free.Add((i, j)); }
            var reached = new HashSet<(int, int)>();
            var queue = new Queue<(int, int)>();
            (int, int) door = ((int)Math.Round((r.Entry.X - r.House.X) / cell), (int)Math.Round((r.Entry.Z - r.House.Z) / cell));
            Assert.That(free, Does.Contain(door));
            queue.Enqueue(door); reached.Add(door);
            while (queue.Count > 0) { (int i, int j) = queue.Dequeue(); foreach ((int, int) q in new[] { (i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1) }) if (free.Contains(q) && reached.Add(q)) queue.Enqueue(q); }
            Assert.That(free.Except(reached).Select(q => $"{r.House.X + q.Item1 * cell:F1}, {r.House.Z + q.Item2 * cell:F1}").Take(8), Is.Empty);
            Assert.That(free, Has.Count.GreaterThan(900), "square decimetres to walk on");
        }

        [TestCaseSource(nameof(Behind))]
        public void AShutDoorKeepsPeopleOutAndLetsThemOut(ShopId shop)
        {
            ShopRoom r = Room(shop);
            PlainPhysics physics = Physics(r);
            int others = ~(1 << (int)shop);
            GroundPoint at = r.Outside;
            physics.SetShops(others);
            Push(physics, ref at, r.Entry, 4);
            Assert.That(r.Contains(at.X, at.Z), Is.False, "nobody comes in");
            double ray = physics.Raycast(r.Outside.X, r.House.Y + 1.2, r.Outside.Z, (r.Entry.X - r.Outside.X) / r.Entry.DistanceTo(r.Outside), 0, (r.Entry.Z - r.Outside.Z) / r.Entry.DistanceTo(r.Outside), 9);
            Assert.That(ray, Is.LessThan(1.5));
            foreach (double part in new[] { 0.0, 0.3, 0.5, 0.7 })
            {
                at = new GroundPoint(r.Entry.X + (r.Outside.X - r.Entry.X) * part, r.Entry.Z + (r.Outside.Z - r.Entry.Z) * part);
                if (!r.Contains(at.X, at.Z)) continue;
                Assert.That(Push(physics, ref at, r.Outside), Is.LessThan(0.1), $"out from {part} of the way");
            }
            physics.SetShops(-1); at = r.Outside;
            Assert.That(Push(physics, ref at, r.Entry), Is.LessThan(0.1), "in by day");
        }

        [Test]
        public void NobodyTradesThroughAWallAndEverybodyAcrossACounter()
        {
            GameServer s = Server();
            Bot b = Bot.Join(s, "Buyer");
            ServerPlayer p = s.Player(b);
            b.Dev("time", 0.3); s.Run(1);
            foreach (ShopRoom r in Rooms)
            {
                GroundPoint buyer = r.PointOf(r.Buyer);
                b.Dev("tp", buyer.X, buyer.Z); s.Run(16);
                Townsperson t = Trader(s, r.Shop);
                if (!r.IsWorkshop) Assert.That((t.Act, r.PointOf(r.Counter).DistanceTo(t.X, t.Z) < 0.5), Is.EqualTo((Pastime.Trade, true)), $"{t.Info.Id} has come to the counter");
                Assert.That(p.DistanceTo(t.X, t.Z), Is.LessThan(r.IsWorkshop ? 9 : 3.2), t.Info.Id);
                if (r.IsWorkshop) { b.Dev("tp", t.X + 1.2, t.Z); s.Run(0.2); }
                p.Pack[ItemId.Coin] = 200; p.Pack[ItemId.Oil] = 0;
                Goods first = Shops.StockOf(r.Shop, p.CallingId).First(g => !g.IsWeapon && g.Item != ItemId.Bandage);
                int had = p.Pack[first.Item], cost = Prices.Buy(first);
                b.Send(new InteractMessage(t.Id)); s.Run(0.2);
                b.Send(new BuyMessage(t.Id, first)); s.Run(0.2);
                if (had < Items.Capacity(first.Item, Callings.Get(p.CallingId))) Assert.That((p.Pack[first.Item], p.Pack[ItemId.Coin]), Is.EqualTo((Math.Min(Items.Capacity(first.Item, Callings.Get(p.CallingId)), had + Prices.Lot(first)), 200 - cost)), $"{first} from {t.Info.Id}");
            }
            // Through the wall of the baker, two steps from him.
            ShopRoom baker = Room(ShopId.Baker);
            Townsperson marthe = Trader(s, ShopId.Baker);
            GroundPoint latch = baker.PointOf(baker.Latch);
            b.Dev("tp", latch.X, latch.Z); s.Run(12);
            b.Dev("tp", baker.Outside.X, baker.Outside.Z); s.Run(0.2);
            int coin = p.Pack[ItemId.Coin];
            for (int i = 0; i < 40; i++) { s.Run(1); if (p.DistanceTo(marthe.X, marthe.Z) < 5) b.Send(new BuyMessage(marthe.Id, ItemId.Turnip)); }
            Assert.That(p.Pack[ItemId.Coin], Is.EqualTo(coin));
        }

        /// <summary>Whoever looks at a shelf can call the trader from there, but not from the pavement.</summary>
        [Test]
        public void GoodsCanBeAskedForAtTheShelf()
        {
            GameServer s = Server();
            Bot b = Bot.Join(s, "Browser");
            b.Dev("time", 0.3); s.Run(1);
            foreach (ShopRoom r in Rooms) Assert.That(Trader(s, r.Shop).Info.Look, Is.EqualTo(ShopRoom.LookOfKeeper(r.Shop)), r.Shop.ToString());
            ShopRoom baker = Room(ShopId.Baker);
            Townsperson marthe = Trader(s, ShopId.Baker);
            GroundPoint shelf = baker.PointOf(baker.Looks[0]);
            b.Dev("tp", shelf.X, shelf.Z);
            for (int i = 0; i < 40 && b.Events.OfType<ShopEvent>().All(e => e.Trader != marthe.Id); i++) { s.Run(1); if (s.Player(b).DistanceTo(marthe.X, marthe.Z) > 3.6) b.Send(new InteractMessage(marthe.Id)); }
            Assert.That(b.Events.OfType<ShopEvent>().Any(e => e.Trader == marthe.Id), "she answers across the room");
            s.Run(0.3);
            int before = b.Events.OfType<ShopEvent>().Count();
            b.Dev("tp", baker.Outside.X, baker.Outside.Z); s.Run(0.3);
            b.Send(new InteractMessage(marthe.Id)); s.Run(0.3);
            Assert.That(b.Events.OfType<ShopEvent>().Count(), Is.EqualTo(before), "but not through the door");
        }

        [Test]
        public void TwoAreServedAtOneCounter()
        {
            GameServer s = Server();
            Bot a = Bot.Join(s, "One"), b = Bot.Join(s, "Two");
            a.Dev("time", 0.3); s.Run(1);
            ShopRoom r = Room(ShopId.Merchant);
            GroundPoint at = r.PointOf(r.Buyer);
            a.Dev("tp", at.X, at.Z); b.Dev("tp", at.X, at.Z - 1); s.Run(14);
            Townsperson t = Trader(s, ShopId.Merchant);
            foreach (Bot q in new[] { a, b })
            {
                ServerPlayer p = s.Player(q);
                p.Pack[ItemId.Coin] = 50; int had = p.Pack[ItemId.Wood];
                q.Send(new BuyMessage(t.Id, ItemId.Wood)); s.Run(0.2);
                Assert.That(p.Pack[ItemId.Wood], Is.EqualTo(had + 1));
            }
        }

        /// <summary>At closing time somebody stands before the counter, in the doorway, or behind the counter. The shop shuts, and everybody gets out.</summary>
        [Test]
        public void ClosingTimeShutsNobodyIn([Values(0, 1, 2)] int where)
        {
            GameServer s = Server();
            Bot b = Bot.Join(s, "Late");
            ServerPlayer p = s.Player(b);
            ShopRoom r = Room(ShopId.Baker);
            GroundPoint at = where == 0 ? r.PointOf(r.Buyer) : where == 1 ? new GroundPoint((r.Entry.X + r.Outside.X) / 2, (r.Entry.Z + r.Outside.Z) / 2) : r.PointOf(r.Works[1]);
            b.Dev("time", 0.49); b.Dev("tp", at.X, at.Z); s.Run(1);
            Assert.That(s.Town!.Shops[(int)ShopId.Baker]);
            s.Run(70, () => p.Health = 100);
            Assert.That(s.Town!.Shops[(int)ShopId.Baker], Is.False, "shut");
            Assert.That(Trader(s, ShopId.Baker).Indoors, "gone upstairs");
            Assert.That(b.Events.OfType<SayEvent>().Count(e => e.Name == "Marthe the Baker"), Is.GreaterThanOrEqualTo(2), "asked twice to go");
            Assert.That(r.Contains(p.Body.X, p.Body.Z));
            GroundPoint place = new GroundPoint(p.Body.X, p.Body.Z);
            var path = new List<GroundPoint>();
            Assert.That(r.TryFind(place, r.Outside, path));
            var physics = Physics(r); physics.SetShops(s.Town!.Shops.ToBits());
            foreach (GroundPoint q in path) Assert.That(Push(physics, ref place, q), Is.LessThan(0.25));
            Assert.That(r.Contains(place.X, place.Z), Is.False);
            Push(physics, ref place, r.Entry, 4);
            Assert.That(r.Contains(place.X, place.Z), Is.False, "and not in again");
        }

        [Test]
        public void KeepTheirHours()
        {
            GameServer s = Server();
            Bot b = Bot.Join(s, "Watcher");
            var open = new Dictionary<ShopId, List<double>>();
            foreach (ShopRoom r in Rooms) open[r.Shop] = new List<double>();
            b.Dev("tp", 0, -8); b.Dev("time", 0.97); s.Run(1);
            s.Run(DayCycle.Default.Length * 0.96, () => { if (s.TickCount % 30 == 0) foreach (ShopRoom r in Rooms) if (s.Town!.Shops[(int)r.Shop]) open[r.Shop].Add(s.Clock.Seconds); });
            DayCycle c = DayCycle.Default;
            void Hours(ShopId shop, Hour from, Hour to)
            {
                List<double> l = open[shop].Where(t => t < c.Length * 0.95).ToList();
                TestContext.WriteLine($"{shop}: {l.Min():F0} to {l.Max():F0}");
                Assert.That(l.Min(), Is.EqualTo(from.In(c)).Within(25), $"{shop} opens"); Assert.That(l.Max(), Is.EqualTo(to.In(c)).Within(25), $"{shop} shuts");
            }
            Hours(ShopId.Baker, Hour.Dawn(0.03), Hour.Dusk(0.1)); Hours(ShopId.Apothecary, Hour.Dawn(0.2), Hour.Night(0.62)); Hours(ShopId.Innkeep, Hour.Dawn(0.25), Hour.Night(0.78));
            Hours(ShopId.Merchant, Hour.Dawn(0.3), Hour.Dusk(0.8)); Hours(ShopId.Pawnbroker, Hour.Day(0.1), Hour.Night(0.3)); Hours(ShopId.Chandler, Hour.Dawn(0.4), Hour.Night(0.25));
        }

        [Test]
        public void TradersWorkAndCustomersComeInAndBuy()
        {
            GameServer s = Server();
            Bot b = Bot.Join(s, "Watcher");
            b.Dev("tp", 0, -8); b.Dev("time", 0.08); s.Run(1);
            var acts = new Dictionary<string, HashSet<string>>();
            var visits = new Dictionary<string, HashSet<ShopId>>();
            int most = 0, drinkers = 0, bought = 0;
            s.Run(DayCycle.Default.Length * 0.62, () =>
            {
                if (s.TickCount % 10 != 0) return;
                foreach (Townsperson t in s.Townspeople)
                {
                    if (t.Indoors) continue;
                    if (t.Info.Shop != null && t.Act != "move") { if (!acts.TryGetValue(t.Info.Id, out HashSet<string>? a)) acts[t.Info.Id] = a = new HashSet<string>(); a.Add(t.Act); }
                    if (!t.Info.Id.StartsWith("shopper", StringComparison.Ordinal)) continue;
                    if (t.Act == Shopwork.Pay) bought++;
                    foreach (ShopRoom r in Rooms) if (!r.IsWorkshop && r.Contains(t.X, t.Z)) { if (!visits.TryGetValue(t.Info.Id, out HashSet<ShopId>? v)) visits[t.Info.Id] = v = new HashSet<ShopId>(); v.Add(r.Shop); }
                }
                most = Math.Max(most, Rooms.Where(r => !r.IsWorkshop && r.Shop != ShopId.Innkeep).Max(r => s.Townspeople.Count(t => !t.Indoors && t.Info.Shop == null && r.Contains(t.X, t.Z))));
                drinkers = Math.Max(drinkers, s.Townspeople.Count(t => !t.Indoors && t.Act == Shopwork.Seated));
            });
            foreach (KeyValuePair<string, HashSet<ShopId>> v in visits) TestContext.WriteLine($"{v.Key}: {string.Join(", ", v.Value)}");
            foreach (ShopRoom r in Rooms.Where(r => !r.IsWorkshop)) Assert.That(acts[Trader(s, r.Shop).Info.Id], Is.SupersetOf(r.Works.Select(w => w.Act).Distinct()), $"{r.Shop} does everything there is to do");
            Assert.That(visits, Has.Count.EqualTo(4)); Assert.That(visits.Values.Min(v => v.Count), Is.GreaterThanOrEqualTo(2), "shops that each has been in");
            Assert.That((most, drinkers), Is.EqualTo((2, 3)).Or.EqualTo((1, 3))); Assert.That(bought, Is.GreaterThan(0));
        }

        /// <summary>A save made where a wall stands now, or inside what was a solid house, still loads, and its owner can walk away.</summary>
        [Test]
        public void OldSavesLoadBesideAndInsideTheNewRooms()
        {
            foreach (ShopRoom r in Rooms.Where(r => !r.IsWorkshop))
            {
                PlainPhysics physics = Physics(r);
                foreach ((double x, double z) in new[] { (r.DoorAt + r.DoorWidth / 2 + 0.6, r.House.Sizes["d"] / 2 + 0.45), (r.DoorAt - r.DoorWidth / 2 - 0.6, r.House.Sizes["d"] / 2 + 0.45), (r.DoorAt, r.House.Sizes["d"] / 2 + 0.36), (r.Buyer.X, r.Buyer.Z) })
                {
                    GroundPoint at = GroundPoint.FromLocal(r.House.X, r.House.Z, r.House.Yaw, x, z), away = GroundPoint.FromLocal(r.House.X, r.House.Z, r.House.Yaw, x, r.House.Sizes["d"] / 2 + 2.4);
                    if (r.Contains(at.X, at.Z)) away = r.Entry;
                    var path = new List<GroundPoint> { away };
                    if (r.Contains(at.X, at.Z)) r.TryFind(at, away, path);
                    foreach (GroundPoint p in path) Assert.That(Push(physics, ref at, p), Is.LessThan(0.25), $"{r.Shop} from {x:F1}, {z:F1}");
                }
            }
        }

        // --- What a review found ---

        /// <summary>Wherever one stands in a shop, a call is answered at once and the trader is at the counter within ten seconds, the smith from his fire as well.</summary>
        [Test]
        public void EveryTraderComesToWhoeverWaitsAndStays([Values(0.3, 0.36, 0.42)] double hour)
        {
            foreach (ShopRoom r in Rooms)
            {
                GameServer s = Server((uint)(3 + hour * 100));
                Bot b = Bot.Join(s, "Buyer");
                GroundPoint buyer = r.PointOf(r.Buyer), counter = r.PointOf(r.Counter);
                b.Dev("time", hour); b.Dev("tp", r.Outside.X, r.Outside.Z); s.Run(r.IsWorkshop ? 23 : 7);
                Townsperson t = Trader(s, r.Shop);
                b.Dev("tp", buyer.X, buyer.Z); s.Run(0.2);
                double took = 0;
                while (took < 30 && (counter.DistanceTo(t.X, t.Z) > 0.6 || t.Act != Pastime.Trade)) { s.Run(0.5); took += 0.5; }
                TestContext.WriteLine($"{t.Info.Id}: {took:F1} s");
                Assert.That(took, Is.LessThanOrEqualTo(10), t.Info.Id);
                int answered = 0;
                for (int i = 0; i < 90; i++) { int before = b.Events.OfType<ShopEvent>().Count(); b.Send(new InteractMessage(t.Id)); s.Run(1); if (b.Events.OfType<ShopEvent>().Count() > before) answered++; Assert.That(counter.DistanceTo(t.X, t.Z), Is.LessThan(0.8), $"{t.Info.Id} stays"); }
                Assert.That(answered, Is.EqualTo(90), t.Info.Id);
            }
        }

        [Test]
        public void SixtyPurchasesInARowFromEveryShelf()
        {
            foreach (ShopRoom r in Rooms)
                foreach (ShopRoom.Place look in r.Looks)
                {
                    GameServer s = Server();
                    Bot b = Bot.Join(s, "Browser");
                    ServerPlayer p = s.Player(b);
                    GroundPoint at = r.PointOf(look);
                    b.Dev("time", 0.33); b.Dev("tp", at.X, at.Z); s.Run(9);
                    Townsperson t = Trader(s, r.Shop);
                    Goods g = Shops.StockOf(r.Shop, p.CallingId).First(q => !q.IsWeapon);
                    b.Send(new InteractMessage(t.Id)); s.Run(0.3);
                    Assert.That(b.Events.OfType<ShopEvent>().Any(e => e.Trader == t.Id), $"{t.Info.Id} is called from {look.X}, {look.Z}");
                    for (int i = 0; i < 60; i++)
                    {
                        p.Pack[ItemId.Coin] = 500; p.Pack[g.Item] = 0;
                        b.Send(new BuyMessage(t.Id, g)); s.Run(1);
                        Assert.That(p.Pack[ItemId.Coin], Is.EqualTo(500 - Prices.Buy(g)), $"{t.Info.Id}, purchase {i + 1} from {look.X}, {look.Z}");
                    }
                    Assert.That(r.PointOf(r.Counter).DistanceTo(t.X, t.Z), Is.LessThan(0.8), $"{t.Info.Id} has come to the counter");
                }
        }

        /// <summary>An open leaf is solid where it is drawn, in nobody's way, and in no furniture.</summary>
        [TestCaseSource(nameof(Behind))]
        public void OpenLeavesAreSolidAndAShutDoorHasNone(ShopId shop)
        {
            ShopRoom r = Room(shop);
            PlainPhysics physics = Physics(r);
            for (int side = 0; side < 2; side++)
            {
                Solid leaf = r.LeafOf(side);
                double sx = Math.Cos(r.House.Yaw), sz = -Math.Sin(r.House.Yaw), fx = Math.Sin(r.House.Yaw), fz = Math.Cos(r.House.Yaw);
                // The hinge lies in the frame, so that end touches the wall. The end in the room must be clear of everything.
                foreach (double along in new[] { -1.0, -0.6, -0.3 }) Assert.That(r.IsInFurniture(leaf.X + fx * leaf.HalfZ * along, leaf.Z + fz * leaf.HalfZ * along, 0.05), Is.False, $"leaf {side} at {along}");
                GroundPoint a = new GroundPoint(leaf.X - fx * 0.3 + sx * 0.6, leaf.Z - fz * 0.3 + sz * 0.6), b = new GroundPoint(leaf.X - fx * 0.3 - sx * 0.6, leaf.Z - fz * 0.3 - sz * 0.6);
                foreach ((GroundPoint from, GroundPoint to) in new[] { (a, b), (b, a) })
                {
                    physics.SetShops(-1);
                    Assert.That(physics.IsBlocked(leaf.X, leaf.Z, 0.05));
                    if (physics.IsBlocked(from.X, from.Z, Moving.Radius)) continue;
                    GroundPoint at = from;
                    double ray = physics.Raycast(from.X, r.House.Y + 1.2, from.Z, (to.X - from.X) / 1.2, 0, (to.Z - from.Z) / 1.2, 1.2);
                    Assert.That(ray, Is.InRange(0.5, 0.6), "a bolt sticks in it");
                    Push(physics, ref at, to, 1);
                    Assert.That((at.X - leaf.X) * sx + (at.Z - leaf.Z) * sz, Is.EqualTo((from.X - leaf.X) * sx + (from.Z - leaf.Z) * sz).Within(0.3), "nobody walks through it");
                    physics.SetShops(0); at = from;
                    Assert.That(physics.IsBlocked(leaf.X - fx * 0.3, leaf.Z - fz * 0.3, 0.05), Is.False, "at night it hangs in the frame");
                }
            }
        }

        /// <summary>The door opens in the morning with somebody standing where its leaf comes to rest. He is not thrown aside, and gets out.</summary>
        [TestCaseSource(nameof(Behind))]
        public void NobodyIsCaughtBehindAnOpeningDoor(ShopId shop)
        {
            ShopRoom r = Room(shop);
            PlainPhysics physics = Physics(r);
            var path = new List<GroundPoint>();
            int tried = 0;
            for (int side = 0; side < 2; side++)
                for (int i = -8; i <= 8; i++)
                    for (int j = -8; j <= 8; j++)
                    {
                        Solid leaf = r.LeafOf(side);
                        GroundPoint at = new GroundPoint(leaf.X + i * 0.1, leaf.Z + j * 0.1);
                        physics.SetShops(0);
                        if (!r.Contains(at.X, at.Z) || physics.IsBlocked(at.X, at.Z, Moving.Radius + 0.03)) continue;
                        physics.SetShops(-1); tried++;
                        GroundPoint still = at;
                        Push(physics, ref still, new GroundPoint(at.X + 0.06, at.Z), 0.1);
                        Assert.That(still.DistanceTo(at), Is.LessThan(0.12), "no jerk");
                        GroundPoint start = at;
                        // Straight away from the front wall or along it, and then the usual way.
                        if (!r.TryFind(at, r.Outside, path)) { Push(physics, ref at, r.Entry, 3); Assert.That(r.TryFind(at, r.Outside, path), $"a way from {start.X:F1}, {start.Z:F1}"); }
                        foreach (GroundPoint q in path) Push(physics, ref at, q, 4);
                        Assert.That(at.DistanceTo(r.Outside), Is.LessThan(0.3), $"out from {start.X:F1}, {start.Z:F1}");
                    }
            Assert.That(tried, Is.GreaterThan(40));
        }

        /// <summary>Townsfolk walk round the leaves between the door and every place, by the physics that everybody has.</summary>
        [Test]
        public void NobodyWalksThroughAnOpenLeaf()
        {
            GameServer s = Server();
            Bot b = Bot.Join(s, "Watcher");
            b.Dev("tp", 0, -8); b.Dev("time", 0.2); s.Run(1);
            var worst = new List<string>();
            int seen = 0;
            s.Run(DayCycle.Default.Length * 0.35, () =>
            {
                foreach (Townsperson t in s.Townspeople)
                    if (!t.Indoors)
                        foreach (ShopRoom r in Rooms)
                        {
                            if (r.IsWorkshop || !r.Contains(t.X, t.Z) || !s.Town!.Shops[(int)r.Shop]) continue;
                            seen++;
                            for (int side = 0; side < 2; side++) if (r.LeafOf(side).Overlaps(t.X, t.Z, TownGrid.Body - 0.04)) worst.Add($"{t.Info.Id} at {r.Shop} {t.X:F2}, {t.Z:F2}");
                        }
            });
            Assert.That(seen, Is.GreaterThan(1000)); Assert.That(worst.Take(6), Is.Empty);
        }

        /// <summary>Somebody stands at a stool, or at a place of work, all day. Nobody sits or works in the air beside him.</summary>
        [Test]
        public void NobodySitsOrWorksBesideThePlace([Values(0, 1, 2)] int stool)
        {
            GameServer s = Server((uint)(20 + stool));
            ShopRoom tavern = Room(ShopId.Innkeep);
            Bot[] bots = Behind().Select((shop, i) => Bot.Join(s, "Block" + i)).Take(4).ToArray();
            var blocked = new[] { tavern.PointOf(tavern.Seats[stool]), Room(ShopId.Baker).PointOf(Room(ShopId.Baker).Works[0]), Room(ShopId.Pawnbroker).PointOf(Room(ShopId.Pawnbroker).Works[0]), Room(ShopId.Merchant).PointOf(Room(ShopId.Merchant).Works[stool]) };
            bots[0].Dev("time", 0.25); s.Run(1);
            for (int i = 0; i < bots.Length; i++) bots[i].Dev("tp", blocked[i].X, blocked[i].Z);
            var wrong = new Dictionary<string, int>(); var right = new Dictionary<string, int>();
            HashSet<string> work = new HashSet<string>(Rooms.Where(r => !r.IsWorkshop).SelectMany(r => r.Works).Select(w => w.Act)) { Shopwork.Seated };
            s.Run(DayCycle.Default.Length * 0.38, () =>
            {
                foreach (Bot q in bots) { ServerPlayer p = s.Player(q); p.Health = 100; p.Food = 80; }
                foreach (Townsperson t in s.Townspeople)
                {
                    if (t.Indoors || !work.Contains(t.Act)) continue;
                    ShopRoom? r = Rooms.FirstOrDefault(q => !q.IsWorkshop && q.Contains(t.X, t.Z));
                    if (r == null) continue;
                    double off = (t.Act == Shopwork.Seated ? r.Seats : r.Works).Where(w => w.Act == t.Act).Select(w => r.PointOf(w).DistanceTo(t.X, t.Z)).DefaultIfEmpty(0).Min();
                    string key = $"{t.Info.Id} {t.Act}";
                    Dictionary<string, int> into = off > (t.Act == Shopwork.Seated ? 0.06 : 0.36) ? wrong : right;
                    into.TryGetValue(key, out int had); into[key] = had + 1;
                }
            });
            Assert.That(wrong.Select(w => $"{w.Key} for {w.Value * Simulation.Step:F1} s"), Is.Empty);
            foreach (KeyValuePair<string, int> w in right) TestContext.WriteLine($"{w.Key} {w.Value * Simulation.Step:F0} s");
            Assert.That(right.Keys.Count(k => k.EndsWith(Shopwork.Seated, StringComparison.Ordinal)), Is.GreaterThanOrEqualTo(1), "the other stools are used");
            // The second place of the merchant is so near his counter that he serves whoever stands there.
            foreach (string id in new[] { "baker", "pawnbroker", "merchant" }) if (id != "merchant" || stool != 1) Assert.That(right.Keys.Count(k => k.StartsWith(id, StringComparison.Ordinal)), Is.GreaterThanOrEqualTo(2), $"{id} does something else");
        }

        /// <summary>Travellers have all three stools. The regulars drink standing, and sit down once the stools are free.</summary>
        [Test]
        public void WithoutAStoolTheyDrinkStanding()
        {
            GameServer s = Server();
            ShopRoom tavern = Room(ShopId.Innkeep);
            Bot[] bots = Enumerable.Range(0, 3).Select(i => Bot.Join(s, "Guest" + i)).ToArray();
            bots[0].Dev("time", 0.36); s.Run(1);
            void All(Action<Bot, int> act) { for (int i = 0; i < 3; i++) act(bots[i], i); }
            All((b, i) => { GroundPoint at = tavern.PointOf(tavern.Seats[i]); b.Dev("tp", at.X, at.Z); });
            int drank = 0, sat = 0;
            s.Run(DayCycle.Default.Length * 0.16, () => { foreach (Bot b in bots) s.Player(b).Health = 100; foreach (Townsperson t in s.Townspeople) if (!t.Indoors && tavern.Contains(t.X, t.Z)) { if (t.Act == Pastime.Drink) drank++; else if (t.Act == Shopwork.Seated) sat++; } });
            Assert.That(sat, Is.EqualTo(0)); Assert.That(drank, Is.GreaterThan(300), "somebody drinks");
            All((b, _) => b.Dev("tp", tavern.Outside.X, tavern.Outside.Z)); s.Run(40);
            Assert.That(s.Townspeople.Count(t => t.Act == Shopwork.Seated && !t.Indoors), Is.GreaterThan(0));
        }

        [Test]
        public void PursesFitTheShopAndNoShelfHoldsWhatDoesNotExistYet()
        {
            Assert.That(new[] { ShopId.Apothecary, ShopId.Smith, ShopId.Innkeep, ShopId.Abbey }.Select(Shops.PurseOf), Is.All.EqualTo(Prices.DailyPurse));
            Assert.That(new[] { ShopId.Baker, ShopId.Merchant, ShopId.Pawnbroker, ShopId.Chandler }.Select(Shops.PurseOf), Is.EqualTo(new[] { 40, 80, 160, 60 }));
            foreach (ShopId shop in Names.Shops.All)
            {
                Assert.That(Shops.OddPieces(shop, 3), Is.Empty);
                foreach (Goods g in Shops.StockOf(shop, CallingId.Merchant)) { Assert.That(g.Worth, Is.GreaterThan(0), $"{g} has a price"); if (shop != ShopId.Abbey) Assert.That(g.Equals(ItemId.Relic), Is.False); }
            }
        }
    }
}
