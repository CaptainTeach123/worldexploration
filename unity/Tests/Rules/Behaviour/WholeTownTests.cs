using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>Streets, shops and crowd in one town: what each of them promised has to hold while the other two are there.</summary>
    public sealed class WholeTownTests
    {
        private static readonly WorldMap Map = new WorldMap();
        private static readonly TownPlan Plan = TownPlan.Of(Map).WithPeople();
        private static readonly IReadOnlyList<ShopRoom> Rooms = ShopRoom.In(Map);
        private static readonly DayCycle Cycle = DayCycle.Default;

        private static GameServer Server(uint seed = 9, IPersistence? persistence = null) => new GameServer(Map, new GameServerOptions { Seed = seed, AllowDevCommands = true, Hunts = false, Persistence = persistence });

        /// <summary>Walks by keys to one place after another, and says at which it was stopped.</summary>
        private static bool Walk(GameServer s, Bot b, IEnumerable<GroundPoint> way, out string where, double patience = 6, Action? each = null)
        {
            ServerPlayer p = s.Player(b);
            where = "";
            foreach (GroundPoint to in way)
            {
                double left = to.DistanceTo(p.Body.X, p.Body.Z), until = left / 1.5 + patience;
                for (int i = 0; i < until * 30 && left > 0.25; i++)
                {
                    b.Move((to.X - p.Body.X) / left, (to.Z - p.Body.Z) / left); s.Tick(); each?.Invoke();
                    p.Health = 100; left = to.DistanceTo(p.Body.X, p.Body.Z);
                }
                b.Move(0, 0); s.Tick();
                if (left <= 0.4) continue;
                where = $"stopped at {p.Body.X:F1}, {p.Body.Z:F1} on the way to {to.X:F1}, {to.Z:F1}";
                return false;
            }
            return true;
        }

        /// <summary>On the pavement before a shop, as wide as its house and as deep as its benches and doors want.</summary>
        private static bool IsBefore(ShopRoom r, double x, double z)
        {
            double s = StableMath.Sin(r.House.Yaw), c = StableMath.Cos(r.House.Yaw), dx = x - r.House.X, dz = z - r.House.Z, along = dx * c - dz * s, ahead = dx * s + dz * c - r.House.Sizes["d"] / 2;
            return Math.Abs(along) < r.House.Sizes["w"] / 2 && ahead > 0 && ahead < 1.8;
        }

        /// <summary>Under every bridge, through both gates of iron, round the square, past every shop and back to the city gate.</summary>
        [Test]
        public void ABotWalksThroughEveryStreet()
        {
            GameServer s = Server();
            Bot b = Bot.Join(s, "Walker");
            b.Dev("time", 0.2); b.Dev("tp", 0, -112); s.Run(1);
            var places = new List<GroundPoint> { new GroundPoint(0, -30), new GroundPoint(28, -3), new GroundPoint(97, -3), new GroundPoint(35, -3), new GroundPoint(20, -28), new GroundPoint(-20, -28), new GroundPoint(-28, -3), new GroundPoint(-97, -3), new GroundPoint(-35, -3), new GroundPoint(-24, 24), new GroundPoint(-24, 80), new GroundPoint(0, 96), new GroundPoint(24, 80), new GroundPoint(24, 24) };
            places.AddRange(Rooms.Select(r => r.Outside)); places.Add(new GroundPoint(0, -112));
            GroundPoint at = new GroundPoint(0, -112);
            var path = new List<GroundPoint>();
            foreach (GroundPoint to in places)
            {
                Assert.That(Plan.Grid.TryNearest(to.X, to.Z, out GroundPoint open, 4, 1, null), $"room at {to}");
                Assert.That(Plan.Grid.TryFind(at.X, at.Z, open, path), $"a way from {at} to {open}");
                Assert.That(Walk(s, b, path.ToArray(), out string where), where);
                at = open;
            }
        }

        [Test]
        public void EveryShopLetsPeopleInByItsHoursAndOutAtAny()
        {
            GameServer s = Server();
            Bot b = Bot.Join(s, "Buyer");
            ServerPlayer p = s.Player(b);
            var wrong = new List<string>();
            int open = 0, shut = 0;
            foreach (double hour in new[] { 0.01, 0.05, 0.12, 0.28, 0.45, 0.52, 0.58, 0.64, 0.75, 0.9 })
                foreach (ShopRoom r in Rooms)
                {
                    b.Dev("time", hour); b.Dev("tp", r.Outside.X, r.Outside.Z); s.Run(0.6);
                    var path = new List<GroundPoint>();
                    r.TryFind(r.Outside, r.PointOf(r.Buyer), path);
                    // Whoever opens or bars the door at this very moment decides it.
                    bool before = s.Town!.Shops[(int)r.Shop];
                    bool came = Walk(s, b, path.ToArray(), out string where, 5);
                    bool after = s.Town!.Shops[(int)r.Shop];
                    if (before != after) continue;
                    if (r.IsWorkshop || before) { open++; if (!came) wrong.Add($"{r.Shop} at {hour}: {where}"); }
                    else { shut++; if (r.Contains(p.Body.X, p.Body.Z)) wrong.Add($"{r.Shop} at {hour}: walked in through a shut door"); }
                    // And out again, or away from the door.
                    path.Clear(); r.TryFind(new GroundPoint(p.Body.X, p.Body.Z), r.Outside, path);
                    if (!came && !r.Contains(p.Body.X, p.Body.Z)) continue;
                    if (!Walk(s, b, path.ToArray(), out where, 5)) wrong.Add($"{r.Shop} at {hour}, out: {where}");
                    // Somebody who is in there when it is shut is let out as well.
                    b.Dev("tp", r.PointOf(r.Buyer).X, r.PointOf(r.Buyer).Z); s.Run(0.3); path.Clear(); r.TryFind(r.PointOf(r.Buyer), r.Outside, path);
                    if (!Walk(s, b, path.ToArray(), out where, 5)) wrong.Add($"{r.Shop} at {hour}, shut in: {where}");
                }
            TestContext.WriteLine($"{open} times open, {shut} times shut");
            Assert.That(wrong, Is.Empty);
            Assert.That(open, Is.GreaterThan(25)); Assert.That(shut, Is.GreaterThan(12));
        }

        /// <summary>
        /// Two players, one in the square and one who goes from street to street, from first light until nobody is out. The crowd never goes into a
        /// shop or stands before one, customers buy all day, and the funeral or the market goes on.
        /// </summary>
        [Test]
        public void AWholeDayWithTwoPlayersAndEverybodyInTheStreets([Values(1, 3)] int day)
        {
            GameServer s = Server();
            Bot[] bots = { Bot.Join(s, "Aldith"), Bot.Join(s, "Corvin") };
            ServerPlayer[] players = bots.Select(s.Player).ToArray();
            StreetCrowd[] crowds = players.Select(_ => new StreetCrowd(4711, () => new WorldMap(), true)).ToArray();
            s.Clock.Day = day; s.Clock.Time = 2 / Cycle.Length;
            (double X, double Z)[] round = { (0, -100), (0, -70), (0, -38), (60, -3), (85, -3), (26, -10), (-24, -10), (-48, -3), (-80, -3), (0, -14) };
            var faults = new Dictionary<string, (int Count, string First)>();
            void Fault(string what, string who) { faults.TryGetValue(what, out (int Count, string First) f); faults[what] = (f.Count + 1, f.First ?? $"{who}, {s.Clock.Seconds:F0} s"); }
            var others = new List<CrowdOther>();
            var stood = new Dictionary<(int, int), int>();
            int visits = 0, most = 0, left = 0; var inside = new HashSet<string>();
            string[] behind = { "apothecary", "innkeep", "baker", "merchant", "pawnbroker", "chandler", "shopper_a", "shopper_b", "shopper_c", "shopper_d" };
            for (int tick = 0; s.Clock.Seconds < 712; tick++)
            {
                (double X, double Z) at = round[(int)(s.Clock.Seconds / 47) % round.Length];
                (players[0].Body.X, players[0].Body.Z, players[1].Body.X, players[1].Body.Z) = (2, -14, at.X + 0.8, at.Z);
                foreach (ServerPlayer p in players) p.Health = 100;
                s.Tick();
                for (int k = 0; k < 2; k++)
                {
                    others.Clear();
                    for (int j = 0; j < 2; j++) others.Add(new CrowdOther { X = players[j].Body.X, Z = players[j].Body.Z, IsPlayer = true });
                    foreach (Townsperson t in s.Townspeople) if (!t.Indoors) others.Add(new CrowdOther { X = t.X, Z = t.Z, VelocityX = StableMath.Sin(t.Yaw) * t.Speed, VelocityZ = StableMath.Cos(t.Yaw) * t.Speed });
                    crowds[k].Step(1 / 30.0, new CrowdFacts { X = players[k].Body.X, Z = players[k].Body.Z, Day = s.Clock.Day, Seconds = s.Clock.Seconds, Cycle = Cycle, Weather = Weather.Overcast, Others = others });
                    most = Math.Max(most, crowds[k].Count);
                    if (s.Clock.Seconds > 450 && s.Clock.Day == day && crowds[k].Count > 0) left++;
                    for (int i = 0; i < crowds[k].Count; i++)
                    {
                        Passer p = crowds[k].Shown(i);
                        string who = $"{p.Id} at {p.X:F1}, {p.Z:F1} {p.Act}";
                        // Who goes by along the open side of the smithy is not in it.
                        foreach (ShopRoom r in Rooms) if (r.Contains(p.X, p.Z) && (!r.IsWorkshop || (r.Contains(p.X + 0.4, p.Z + 0.4) && r.Contains(p.X - 0.4, p.Z - 0.4)))) Fault("crowd in a shop", who);
                        bool stands = p.Act != "move" && !p.IsSolemn && Rooms.Any(r => IsBefore(r, p.X, p.Z));
                        stood[(k, p.Id)] = stands ? stood.GetValueOrDefault((k, p.Id)) + 1 : 0;
                        // A nod in passing, the noon bell and a bow before the dead are no stop.
                        if (stood[(k, p.Id)] == 30 * 12) Fault("crowd stands before a shop", who);
                    }
                }
                if (tick % 5 != 0) continue;
                foreach (Townsperson t in s.Townspeople)
                {
                    if (t.Indoors) continue;
                    ShopRoom? r = Rooms.FirstOrDefault(q => !q.IsWorkshop && q.Contains(t.X, t.Z));
                    if (r == null) continue;
                    if (!behind.Contains(t.Info.Id)) Fault("a stranger in a shop", $"{t.Info.Id} at {t.X:F1}, {t.Z:F1}");
                    if (t.Info.Id.StartsWith("shopper") && inside.Add(t.Info.Id + r.Shop + (int)(s.Clock.Seconds / 60))) visits++;
                }
            }
            string[] night = s.Townspeople.Where(t => !t.Indoors && GameMath.Distance(t.X, t.Z, 0, 0) < 130).Select(t => t.Info.Id).ToArray();
            TestContext.WriteLine($"day {day}: at most {most} of the crowd, {visits} visits to shops, out at the end: {string.Join(", ", night)}; {string.Join("; ", faults.Select(f => $"{f.Key} {f.Value.Count}"))}");
            Assert.That(faults.Select(f => $"{f.Key}: {f.Value.Count}, first {f.Value.First}"), Is.Empty);
            Assert.That(left, Is.Zero, "somebody of the crowd is out at night");
            Assert.That(visits, Is.GreaterThan(8));
            Assert.That(night, Is.SubsetOf(new[] { "watch_a", "watch_b", "guard_w", "guard_e", "guard_w_night", "guard_e_night", "gravedigger", "priest", "folk4", "folk9", "folk14", "folk19" }));
            for (int i = 0; i < s.Town!.Shops.Count; i++) Assert.That(s.Town.Shops[i], Is.False, $"{(ShopId)i} at the end of the night");
        }

        /// <summary>The customers have weather like everybody else: in a storm they stay at home, and the traders keep to their shops.</summary>
        [Test]
        public void EveryDayOfATraderKnowsHisShop()
        {
            foreach (Timetable t in Plan.Timetables)
                foreach (Timetable d in t.All) Assert.That((d.Shop, d.Workshop), Is.EqualTo((t.Shop, t.Workshop)), t.Who.Id);
            Assert.That(Plan.Timetables.Where(t => t.Who.Id.StartsWith("shopper")).All(t => t.InStorm != null));
            Assert.That(Rooms.All(r => CrowdSpots.IsShopFront(r.Outside.X, r.Outside.Z)), "the crowd knows the front of every shop");
        }

        /// <summary>A swarm that is after somebody stays outside when he runs home and into the tavern, and no pack of a night comes in by itself.</summary>
        [Test]
        public void NoDemonFollowsAnybodyThroughTheGateOrIntoAShop()
        {
            var s = new GameServer(Map, new GameServerOptions { Seed = 5, AllowDevCommands = true });
            Bot b = Bot.Join(s, "Runner");
            ServerPlayer p = s.Player(b);
            b.Dev("time", 0.62); b.Dev("tp", 0, -150); s.Run(0.2); b.Dev("swarm", 48); s.Run(2);
            Assert.That(s.Fiends.Count(f => !f.IsGone), Is.GreaterThan(20));
            ShopRoom tavern = Rooms.First(r => r.Shop == ShopId.Innkeep);
            GroundPoint inside = tavern.PointOf(tavern.Buyer);
            double nearest = double.PositiveInfinity;
            void Watch() { p.Health = 100; foreach (Fiend f in s.Fiends) if (!f.IsGone) nearest = Math.Min(nearest, GameMath.Distance(f.X, f.Z, 0, 0)); }
            foreach ((double x, double z) in new[] { (0.0, -119.0), (0, -112), (0, -100), (inside.X, inside.Z) }) { b.Dev("tp", x, z); s.Run(12, Watch); }
            TestContext.WriteLine($"the nearest demon came to {nearest:F1} m from the fountain");
            Assert.That(nearest, Is.GreaterThan(Gravehaven.WallRadius));
        }

        /// <summary>A save from before all of it, taken where a tower, a pier, a gate, a sign post or a counter stands now.</summary>
        [Test]
        public void AnOldSaveWakesWhereItCanWalkAway()
        {
            var physics = new PlainPhysics(Map);
            var places = Map.Settlements.Where(p => p.Kind == "stair" || p.Kind == "pier" || p.Kind == "corner" || p.Kind == "shoppost").Select(p => new GroundPoint(p.X, p.Z)).ToList();
            foreach (ShopRoom r in Rooms) { places.Add(r.PointOf(r.Counter)); places.Add(new GroundPoint(r.House.X, r.House.Z)); places.Add(r.Doorstep); for (double k = -r.House.Sizes["w"] / 2 + 0.6; k < r.House.Sizes["w"] / 2; k += 0.5) places.Add(GroundPoint.FromLocal(r.House.X, r.House.Z, r.House.Yaw, k, r.House.Sizes["d"] / 2 + 0.5)); }
            Assert.That(places, Has.Count.GreaterThan(100));
            foreach (GroundPoint p in places)
            {
                physics.Focus(new[] { p });
                double x = p.X, z = p.Z, y = physics.GroundHeight(x, z);
                Wedged.Free(physics, ref x, y, ref z);
                Assert.That(Wedged.Is(physics, x, physics.GroundHeight(x, z), z), Is.False, $"{p.X:F1}, {p.Z:F1} to {x:F1}, {z:F1}");
            }
        }
    }
}
