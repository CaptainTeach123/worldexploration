using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>The town keeps hours. All of these run in the world as it is played, with everything that stands in its streets.</summary>
    public sealed class TownTests
    {
        private static readonly WorldMap Map = new WorldMap();
        private static readonly TownPlan Plan = TownPlan.Of(Map);

        private static GameServer Server(uint seed = 7, IPersistence? persistence = null) => new GameServer(Map, new GameServerOptions { Seed = seed, AllowDevCommands = true, Hunts = false, Persistence = persistence });
        private static Townsperson Who(GameServer s, string id) => s.Townspeople.First(n => n.Info.Id == id);
        private static int Count(Marks m) => Enumerable.Range(0, m.Count).Count(i => m[i]);

        [Test]
        public void KnowsWhereTheDoorsAreInTheMeshes()
        {
            System.Text.Json.JsonElement doors = Fixture.Load("doors");
            int found = 0;
            foreach (HouseDoor d in Plan.Houses)
            {
                if (!(doors.Maybe(d.House.Id) is System.Text.Json.JsonElement along)) continue;
                found++;
                Assert.That(d.Along, Is.EqualTo(along.GetDouble()).Within(0.02), d.House.Id);
            }
            Assert.That(found, Is.GreaterThan(70));
        }

        [TestCase(7u)]
        [TestCase(20u)]
        public void NobodyClipsVanishesOrJerksInAWholeDayAndNight(uint seed)
        {
            GameServer s = Server(seed);
            Bot.Join(s, "Watcher");
            var solids = new SolidIndex(Map);
            var faults = new Dictionary<string, int>();
            void Fault(string what) => faults[what] = faults.GetValueOrDefault(what) + 1;
            int n = s.Townspeople.Count;
            var was = new (double X, double Z, double Yaw, double Speed, bool In)[n];
            void Note() { for (int i = 0; i < n; i++) { Townsperson t = s.Townspeople[i]; was[i] = (t.X, t.Z, t.Yaw, t.Speed, t.Indoors); } }
            bool IsInDoorway(double x, double z) => Plan.Houses.Any(h => Math.Min(h.Sill.DistanceTo(x, z), h.Hall.DistanceTo(x, z)) < 1.4) || ShopTests.IsOnStairs(Map, x, z, 1.4);
            Note();
            s.Run(DayCycle.Default.Length, () =>
            {
                for (int i = 0; i < n; i++)
                {
                    Townsperson t = s.Townspeople[i];
                    if (t.Indoors != was[i].In) { if (!Plan.Houses.Any(h => h.Hall.DistanceTo(t.X, t.Z) < 0.3) && !ShopTests.IsOnStairs(Map, t.X, t.Z, 0.3)) Fault($"{t.Info.Id} vanished in the street"); }
                    else if (!t.Indoors)
                    {
                        if (GameMath.Distance(t.X, t.Z, was[i].X, was[i].Z) > 0.09) Fault($"{t.Info.Id} jumped");
                        if (Math.Abs(GameMath.WrapAngle(t.Yaw - was[i].Yaw)) > 0.1) Fault($"{t.Info.Id} spun");
                        if (Math.Abs(t.Speed - was[i].Speed) > 0.2 && t.Speed > 0) Fault($"{t.Info.Id} started or stopped at a stroke");
                        if (solids.IsBlocked(t.X, t.Z, 0.3) && !IsInDoorway(t.X, t.Z)) Fault($"{t.Info.Id} stood in a wall");
                        for (int j = i + 1; j < n; j++) { Townsperson o = s.Townspeople[j]; if (!o.Indoors && GameMath.Distance(o.X, o.Z, t.X, t.Z) < 0.55) Fault($"{t.Info.Id} and {o.Info.Id} touched"); }
                    }
                }
                Note();
            });
            Assert.That(faults.Select(f => $"{f.Key} ({f.Value})"), Is.Empty);
        }

        [Test]
        public void NobodyIsStuckOnTheWay()
        {
            GameServer s = Server();
            Bot.Join(s, "Watcher");
            var still = new Dictionary<string, int>();
            int longest = 0;
            string who = "";
            s.Run(DayCycle.Default.Length, () =>
            {
                foreach (Townsperson t in s.Townspeople)
                {
                    if (t.Info.Id == "prior" || t.Info.Id == "monk") continue;
                    still[t.Info.Id] = !t.Indoors && t.Act == "move" && t.Speed < 0.05 ? still.GetValueOrDefault(t.Info.Id) + 1 : 0;
                    if (still[t.Info.Id] > longest) { longest = still[t.Info.Id]; who = t.Info.Id; }
                }
            });
            TestContext.WriteLine($"longest wait {longest / 30.0:F1} s, by {who}");
            Assert.That(longest / 30.0, Is.LessThan(16));
        }

        [Test]
        public void ThirtyOneKeepTheirNamesAndTheNewOnesComeAfterThem()
        {
            GameServer s = Server();
            IReadOnlyList<PersonInfo> before = People.In(Map);
            Assert.That(before, Has.Count.EqualTo(31));
            for (int i = 0; i < before.Count; i++) Assert.That((s.Townspeople[i].Info.Id, s.Townspeople[i].Info.Name, s.Townspeople[i].Info.Look), Is.EqualTo((before[i].Id, before[i].Name, before[i].Look)));
            Assert.That(s.Townspeople.Skip(31).Select(n => n.Info.Id), Is.EquivalentTo(new[] { "guard_w_night", "guard_e_night", "sweeper_a", "sweeper_b", "water_a", "water_b", "preacher", "gravedigger", "watch_a", "watch_b", "child_a", "child_b", "child_c", "child_d",
                "baker", "merchant", "pawnbroker", "chandler", "shopper_a", "shopper_b", "shopper_c", "shopper_d" }));
            foreach (Timetable t in Plan.WithPeople().Timetables.SelectMany(t => t.All))
                foreach (Duty d in t.Duties)
                    foreach (Stop stop in d.Stops)
                    {
                        Assert.That(Pastime.All.Concat(Shopwork.All), Does.Contain(stop.Act));
                        foreach (string? prop in new[] { stop.Prop, d.Prop }) if (!string.IsNullOrEmpty(prop)) Assert.That(TownProp.All, Does.Contain(prop));
                        Assert.That(Plan.Grid.IsOpen(stop.At.X, stop.At.Z) || ShopRoom.In(Map).Any(r => r.Contains(stop.At.X, stop.At.Z)), $"{t.Who.Id} at {stop.At}");
                    }
        }

        // --- Lamps ---

        [Test]
        public void LampsAreLitInOrderAtDuskAndPutOutAfterDawn()
        {
            GameServer s = Server();
            Bot a = Bot.Join(s, "Watcher");
            a.Dev("time", 0.4); s.Run(0.5);
            Assert.That(Count(s.Town!.Lamps), Is.Zero);
            var order = new List<int>();
            s.Run(DayCycle.Default.Length * 0.25, () => { for (int i = 0; i < Plan.Lamps.Count; i++) if (s.Town!.Lamps[i] && !order.Contains(i)) order.Add(i); });
            Assert.That(order, Has.Count.EqualTo(Plan.Lamps.Count), "every lamp burns early in the night");
            // Those of the main street are lit from the gate to the square, one after another.
            double[] street = order.Select(i => Plan.Lamps[i].Lamp).Where(l => Math.Abs(l.X) < 5 && l.Z < -27).Select(l => l.Z).ToArray();
            Assert.That(street, Has.Length.EqualTo(6));
            Assert.That(street, Is.Ordered);
            a.Dev("time", 0.8); s.Run(DayCycle.Default.Length * 0.35);
            Assert.That(s.Clock.Time, Is.InRange(0.1, 0.2));
            Assert.That(Count(s.Town!.Lamps), Is.Zero, "and none by day");
        }

        [Test]
        public void ALampStaysDarkWhenTheLamplighterIsKeptFromIt()
        {
            GameServer s = Server();
            Bot a = Bot.Join(s, "Chatterbox");
            Townsperson lighter = Who(s, "folk4");
            a.Dev("time", 0.46); s.Run(0.5);
            s.Run(DayCycle.Default.Length * 0.2, () => { if (s.TickCount % 30 != 0 || lighter.Indoors) return; a.Dev("tp", lighter.X + 1.5, lighter.Z); a.Send(new InteractMessage(lighter.Id)); });
            Assert.That(s.Clock.Phase, Is.EqualTo(DayPhase.Night));
            Assert.That(Plan.Lamps.Select((l, i) => (l, i)).Count(x => Math.Abs(x.l.Lamp.X) < 5 && x.l.Lamp.Z < -27 && s.Town!.Lamps[x.i]), Is.LessThan(4));
            Assert.That(Count(s.Town!.Lamps), Is.GreaterThan(10), "the others went about their rounds");
        }

        // --- Hours ---

        [Test]
        public void TheGateIsNeverWithoutAGuard()
        {
            GameServer s = Server();
            Bot.Join(s, "Watcher");
            s.Run(2);
            int alone = 0;
            s.Run(DayCycle.Default.Length, () => { if (!s.Townspeople.Any(n => !n.Indoors && n.Info.Id.StartsWith("guard_") && Math.Abs(n.X) < 4.5 && Math.Abs(n.Z + 110.5) < 1.5)) alone++; });
            Assert.That(alone, Is.Zero);
        }

        [Test]
        public void PeopleAreWhereTheHourWantsThem()
        {
            GameServer s = Server();
            Bot a = Bot.Join(s, "Watcher");
            string[] Out(double time) { a.Dev("time", time); s.Run(1); return s.Townspeople.Where(n => !n.Indoors).Select(n => n.Info.Id).ToArray(); }
            string[] noon = Out(0.3), dusk = Out(0.5), night = Out(0.7), late = Out(0.93);
            string[] children = { "child_a", "child_b", "child_c", "child_d" };
            Assert.That(children, Is.SubsetOf(noon));
            Assert.That(dusk.Intersect(children), Is.Empty, "no child is out when dusk begins");
            Assert.That(noon, Has.Length.GreaterThan(35));
            Assert.That(night, Does.Contain("watch_a").And.Contain("watch_b").And.Contain("innkeep").And.Contain("warden_captain"));
            Assert.That(night.Where(id => id.StartsWith("folk")), Is.Empty);
            Assert.That(late, Does.Contain("gravedigger").And.Not.Contain("innkeep"));
            foreach (string[] any in new[] { noon, dusk, night, late }) Assert.That(any, Does.Contain("prior"), "whoever reaches the abbey finds the prior");
        }

        [Test]
        public void ChildrenAreIndoorsBeforeDuskEvenWhenNobodySettlesThem()
        {
            GameServer s = Server();
            Bot a = Bot.Join(s, "Watcher");
            a.Dev("time", 0.3); s.Run(1);
            s.Run((s.Clock.Dusk - 0.3) * DayCycle.Default.Length);
            Assert.That(s.Townspeople.Where(n => n.Info.IsChild).All(n => n.Indoors));
        }

        [Test]
        public void TheMarketOpensAndClosesAndShuttersFollowThePeople()
        {
            GameServer s = Server();
            Bot a = Bot.Join(s, "Watcher");
            a.Dev("time", 0.99); s.Run(1);
            Assert.That((Count(s.Town!.Stalls), Count(s.Town.Shops)), Is.EqualTo((0, 0)));
            s.Run(100);
            Assert.That((Count(s.Town.Stalls), Count(s.Town.Shops)), Is.EqualTo((8, 7)));
            Assert.That(Count(s.Town.Shutters), Is.GreaterThan(40));
            Assert.That(Count(s.Town.Smoke), Is.GreaterThan(40));
            a.Dev("time", 0.47); s.Run(1); s.Run(DayCycle.Default.Length * 0.15);
            Assert.That(Count(s.Town.Stalls), Is.Zero);
            Assert.That(Count(s.Town.Windows), Is.GreaterThan(40), "windows are lit");
            Assert.That(Count(s.Town.Shutters), Is.LessThan(12));
        }

        [Test]
        public void ArrivingFromFarAwayFindsTheTownAsItShouldBe()
        {
            GameServer s = Server();
            Bot a = Bot.Join(s, "Traveller");
            a.Dev("tp", 0, -600); a.Dev("time", 0.55); s.Run(1);
            s.Run(DayCycle.Default.Length * 0.15);
            Assert.That(Count(s.Town!.Lamps), Is.EqualTo(Plan.Lamps.Count), "seen from the hills");
            a.Dev("tp", 0, -300); s.Run(0.5);
            Assert.That(a.Entities.Any(e => e.Kind == EntityKind.Npc), Is.False, "nobody can be seen from here");
            Assert.That(s.Townspeople.Count(n => !n.Indoors), Is.InRange(5, 19));
            a.Dev("tp", 0, -100); s.Run(0.5);
            Assert.That(a.Sees(e => e.Name == "Gate Warden" && e.Animation == Pastime.Guard && e.Prop == TownProp.Halberd));
        }

        // --- What clients are told ---

        [Test]
        public void TellsOfTheTownCompactlyAndOnlyWhoeverIsNear()
        {
            GameServer s = Server();
            Bot near = Bot.Join(s, "Near"), far = Bot.Join(s, "Far");
            far.Dev("road", 2000); s.Run(1);
            far.Towns.Clear(); near.Towns.Clear();
            var writer = new JsonWriter();
            var packer = new SnapshotPacker();
            long snapshots = 0, towns = 0, people = 0, whole = 0;
            near.Arrived = m =>
            {
                writer.Clear(); ServerMessageJson.Write(m, writer);
                int n = writer.ToString().Length;
                if (m is TownMessage) towns += n; else if (m is SnapshotMessage snap) { whole += n; snapshots += packer.Pack(snap).Length; people += snap.Entities.Count; }
            };
            const int seconds = 400;
            s.Run(seconds);
            TestContext.WriteLine($"town {towns / seconds} B/s in {near.Towns.Count} messages, snapshots {snapshots / 1024.0 / seconds:F1} KiB/s, and {whole / 1024.0 / seconds:F1} if they were whole, with {people / (seconds * 15.0):F1} people on average");
            Assert.That(far.Towns, Is.Empty);
            Assert.That(near.Towns.Count, Is.InRange(20, seconds * 2));
            Assert.That(towns / seconds, Is.LessThan(300));
            Assert.That(snapshots / 1024.0 / seconds, Is.LessThan(6));

            // The same comes out of the wire.
            writer.Clear();
            ServerMessageJson.Write(new TownMessage(s.Town!), writer);
            TownState read = ((TownMessage)ServerMessageReader.Read(writer.ToString())!).State;
            foreach ((Marks x, Marks y) in new[] { (s.Town!.Lamps, read.Lamps), (s.Town.Doors, read.Doors), (s.Town.Shutters, read.Shutters), (s.Town.Windows, read.Windows), (s.Town.Smoke, read.Smoke), (s.Town.Stalls, read.Stalls), (s.Town.Shops, read.Shops) })
                for (int i = -1; i < x.Count + 5; i++) Assert.That(y[i], Is.EqualTo(x[i]));
        }

        [Test]
        public void CostsLittleAndNothingWhenNobodyIsThere()
        {
            GameServer s = Server();
            Bot a = Bot.Join(s, "Clock");
            s.Run(20);
            double Mean(int ticks)
            {
                var watch = Stopwatch.StartNew();
                for (int i = 0; i < ticks; i++) s.Tick();
                return watch.Elapsed.TotalMilliseconds / ticks;
            }
            double there = Mean(3000);
            a.Dev("road", 3000); s.Run(5);
            double away = Mean(3000);
            var allocated = new List<long>();
            a.Dev("tp", 0, -22); s.Run(3);
            for (int i = 0; i < 400; i++) { long before = GC.GetAllocatedBytesForCurrentThread(); s.Tick(); if (s.TickCount % 2 != 0) allocated.Add(GC.GetAllocatedBytesForCurrentThread() - before); }
            allocated.Sort();
            TestContext.WriteLine($"a tick takes {there:F3} ms in the square and {away:F3} ms on the road, and allocates {allocated[allocated.Count / 2]} bytes between snapshots");
            Assert.That(there, Is.LessThan(4));
            Assert.That(allocated[allocated.Count / 2], Is.LessThanOrEqualTo(64));
        }

        // --- Talk ---

        private static string Ask(GameServer s, Bot a, string id)
        {
            Townsperson n = Who(s, id);
            a.Events.Clear();
            a.Dev("tp", n.X + 1.2, n.Z); s.Run(0.3);
            a.Send(new InteractMessage(n.Id)); s.Run(0.2);
            return a.Events.OfType<SayEvent>().Last(e => e.Speaker == n.Id).Text;
        }

        [Test]
        public void TalksOfTheHourTheWeatherAndTheCallingButGivesTheCommissionFirst()
        {
            GameServer s = Server();
            Bot a = Bot.Join(s, "Listener", null, CallingId.Cook);
            a.Dev("time", 0.3); a.Dev("weather rain"); s.Run(1);
            Assert.That(Ask(s, a, "warden_captain"), Does.StartWith("You fed them"), "the greeting for the calling");
            Assert.That(Ask(s, a, "warden_captain"), Does.StartWith("Corvin’s caravan"), "and then the commission");
            Assert.That(a.Snapshot.Quest.Stage, Is.GreaterThanOrEqualTo(1));
            Dictionary<string, string> names = TownTalk.All.ToDictionary(l => l.Value, l => l.Key);
            var subjects = new HashSet<string>();
            foreach (string id in new[] { "folk1", "folk3", "folk6", "folk8", "folk11", "folk13", "folk16" })
                for (int i = 0; i < 6; i++) { string said = Ask(s, a, id); if (names.TryGetValue(said, out string? name)) subjects.Add(name.Split('_')[1]); }
            Assert.That(subjects, Does.Contain("rain").And.Contain("cook"));
            Assert.That(subjects.Intersect(new[] { "morning", "noon", "afternoon" }), Is.Not.Empty);
            Assert.That(subjects.Intersect(new[] { "dawn", "dusk", "night", "clear", "storm", "soldier", "merchant", "farmer", "known" }), Is.Empty);
        }

        [Test]
        public void TellsEachPieceOfNewsOnce()
        {
            GameServer s = Server();
            Bot a = Bot.Join(s, "Slayer");
            a.Dev("time", 0.3); s.Run(1);
            s.Director.HasSlain(CreatureKind.Hound);
            string first = Ask(s, a, "folk1");
            Assert.That(TownTalk.All.Where(l => l.Key.StartsWith("town_slain_hound")).Select(l => l.Value), Does.Contain(first));
            Assert.That(Ask(s, a, "folk1"), Is.Not.EqualTo(first));
            Assert.That(TownTalk.All.Where(l => l.Key.StartsWith("town_slain_hound")).Select(l => l.Value), Does.Contain(Ask(s, a, "folk3")));
        }

        [Test]
        public void HasSomethingToSayOfEveryBeastEveryHourAndEveryCalling()
        {
            HashSet<string> subjects = TownTalk.All.Select(l => l.Key.Substring(5, l.Key.LastIndexOf('_') - 5)).ToHashSet();
            foreach (CreatureKind k in Names.Creatures.All) Assert.That(subjects, Does.Contain("slain_" + k.Name()));
            foreach (CallingId c in Names.Callings.All) Assert.That(subjects, Does.Contain(c.Name()));
            Assert.That(TownTalk.All.Select(l => l.Value).Distinct().Count(), Is.EqualTo(TownTalk.All.Count()));
        }
    }
}
