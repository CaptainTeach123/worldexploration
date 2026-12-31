using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>Crows, rats, deer, moths, frogs and bats: their hours, their manners, and that nobody sees one appear.</summary>
    public sealed class WildTests
    {
        private static readonly WorldMap Map = new WorldMap();
        private static readonly DayCycle Day = DayCycle.Default;

        private sealed class Walk
        {
            public readonly WildLife Life;
            public readonly PlainPhysics Physics = new PlainPhysics(Map);
            public WildFacts Now;
            private readonly Dictionary<int, Animal> _was = new Dictionary<int, Animal>();
            public readonly List<string> Faults = new List<string>();
            public readonly HashSet<int>[] Seen = Enumerable.Range(0, 10).Select(_ => new HashSet<int>()).ToArray();
            public int Calls;

            public Walk(Hour hour, double x, double z, Weather weather = Weather.Overcast, uint seed = 11)
            {
                Life = new WildLife(Map, Physics, seed);
                Now = new WildFacts { X = x, Z = z, Seconds = hour.In(Day), Day = 2, Cycle = Day, Weather = weather };
            }

            public void Run(double seconds, double vx = 0, double vz = 0)
            {
                Now.Speed = Math.Sqrt(vx * vx + vz * vz);
                for (int k = 0; k < seconds * 60; k++)
                {
                    Now.X += vx / 60; Now.Z += vz / 60; Now.Seconds += 1 / 60.0;
                    bool first = _was.Count == 0;
                    Life.Step(1 / 60.0, Now);
                    Calls += Life.Calls.Count;
                    Watch(first);
                }
            }

            private void Watch(bool first)
            {
                var now = new Dictionary<int, Animal>();
                for (int i = 0; i < Life.Count; i++)
                {
                    Animal a = Life[i];
                    if (a.Size <= 0) continue;
                    now[a.Id] = a;
                    if (a.IsVisible) Seen[(int)a.Kind].Add(a.Id);
                    double d = GameMath.Distance(a.X, a.Z, Now.X, Now.Z);
                    if (_was.TryGetValue(a.Id, out Animal b))
                    {
                        if (a.IsVisible && b.IsVisible && GameMath.Distance(a.X, a.Z, b.X, b.Z) > 0.45) Faults.Add($"{a.Kind} jumped {GameMath.Distance(a.X, a.Z, b.X, b.Z):F2}");
                        if (a.IsVisible && b.IsVisible && Math.Abs(a.Y - b.Y) > 0.35) Faults.Add($"{a.Kind} leapt {a.Y - b.Y:F2}");
                    }
                    else if (!first && a.IsVisible && d < 30 && a.Size > 0.1) Faults.Add($"{a.Kind} appeared {d:F0} m away");
                    if (a.IsVisible && (a.Kind == AnimalKind.Deer || (a.Kind == AnimalKind.Crow && a.Act != AnimalAct.Fly)) && Physics.IsBlocked(a.X, a.Z, 0.1)) Faults.Add($"{a.Kind} stood in something");
                    if (a.Y < Physics.GroundHeight(a.X, a.Z) - 0.3 && a.IsVisible) Faults.Add($"{a.Kind} under the ground");
                }
                foreach (KeyValuePair<int, Animal> w in _was)
                    if (!now.ContainsKey(w.Key) && w.Value.IsVisible && w.Value.Size > 0.1 && GameMath.Distance(w.Value.X, w.Value.Z, Now.X, Now.Z) < 30) Faults.Add($"{w.Value.Kind} vanished");
                _was.Clear();
                foreach (KeyValuePair<int, Animal> n in now) _was.Add(n.Key, n.Value);
            }

            public int Of(AnimalKind kind) => Seen[(int)kind].Count;
            public string Report() => string.Join(", ", Seen.Select((s, i) => $"{s.Count} {(AnimalKind)i}")) + $", {Calls} calls";
        }

        private static (double X, double Z) River()
        {
            for (double x = -60; x < 60; x += 5) for (double z = -2300; z < -2000; z += 1) if (Map.Terrain.RiverDistance(x, z) < 12 && !Map.Terrain.IsInRiver(x, z)) return (x, z);
            throw new InvalidOperationException();
        }

        private static readonly (double X, double Z)[] Places = { (0, -60), (-20, 0), (40, -75), (0, -300) };

        private static Walk[] Everywhere(Hour hour, Weather weather = Weather.Overcast)
        {
            var all = new List<Walk>();
            foreach ((double x, double z) in Places.Append(River())) all.Add(new Walk(hour, x, z, weather));
            foreach (double along in new[] { 900.0, 1500, 2600, 3500, 5000 }) { RoadPoint p = Map.Terrain.Road.At(along); all.Add(new Walk(hour, p.X, p.Z, weather)); }
            foreach (Walk w in all) w.Run(20);
            return all.ToArray();
        }

        private static int Total(Walk[] all, AnimalKind kind) => all.Sum(w => w.Of(kind));
        private static string Say(Walk[] all) => string.Join(", ", Enumerable.Range(0, 6).Select(k => $"{Total(all, (AnimalKind)k)} {(AnimalKind)k}")) + $", {all.Sum(w => w.Calls)} calls";

        [Test]
        public void EachKindHasItsHours()
        {
            Walk[] dawn = Everywhere(Hour.Dawn(0.4)), noon = Everywhere(Hour.Day(0.5)), dusk = Everywhere(Hour.Dusk(0.45)), night = Everywhere(Hour.Night(0.6)), storm = Everywhere(Hour.Dusk(0.45), Weather.Storm);
            foreach ((string name, Walk[] w) in new[] { ("dawn", dawn), ("noon", noon), ("dusk", dusk), ("night", night), ("storm at dusk", storm) }) TestContext.WriteLine($"{name}: {Say(w)}");
            Assert.That(Total(noon, AnimalKind.Crow), Is.GreaterThan(5));
            Assert.That(Total(noon, AnimalKind.Rat) + Total(noon, AnimalKind.Moth) + Total(noon, AnimalKind.Bat) + Total(noon, AnimalKind.Frog) + Total(noon, AnimalKind.Deer), Is.Zero);
            Assert.That(Total(night, AnimalKind.Crow) + Total(night, AnimalKind.Deer), Is.Zero);
            Assert.That(Total(night, AnimalKind.Rat), Is.GreaterThan(2));
            Assert.That(Total(night, AnimalKind.Moth), Is.GreaterThan(5));
            Assert.That(Total(night, AnimalKind.Frog), Is.GreaterThan(1));
            Assert.That(Total(dusk, AnimalKind.Bat), Is.GreaterThan(5));
            Assert.That(Total(dawn, AnimalKind.Deer) + Total(dusk, AnimalKind.Deer), Is.GreaterThan(1));
            Assert.That(Total(storm, AnimalKind.Crow) + Total(storm, AnimalKind.Moth) + Total(storm, AnimalKind.Bat) + Total(storm, AnimalKind.Deer), Is.Zero);
        }

        [TestCase("day")]
        [TestCase("dusk")]
        [TestCase("night")]
        public void NothingAppearsVanishesJumpsOrStandsInAWallWhileSomebodyWalksPast(string part)
        {
            Hour hour = part == "day" ? Hour.Day(0.3) : part == "dusk" ? Hour.Dusk(0.2) : Hour.Night(0.3);
            foreach (double along in new[] { 150.0, 900, 2900, 4800 })
            {
                RoadPoint p = Map.Terrain.Road.At(along);
                var w = new Walk(hour, p.X, p.Z);
                w.Run(0.1);
                for (int k = 0; k < 40; k++) { RoadPoint q = Map.Terrain.Road.At(along + k * 3.4); w.Run(1, (q.X - w.Now.X), (q.Z - w.Now.Z)); }
                Assert.That(w.Faults.Distinct().Take(8), Is.Empty, $"at {along} m");
            }
            foreach ((double x, double z) in Places)
            {
                var w = new Walk(hour, x, z);
                w.Run(0.1); w.Run(12, 2, -1.5); w.Run(12, -2.4, 0); w.Run(5);
                Assert.That(w.Faults.Distinct().Take(8), Is.Empty, $"at {x}, {z}");
            }
        }

        [Test]
        public void CrowsAndDeerFleeFromWhoeverComesTooNearAndLessFromWhoeverCreeps()
        {
            double Reach(AnimalKind kind, Hour hour, bool creeps)
            {
                foreach (Walk start in Everywhere(hour))
                {
                    int at = Enumerable.Range(0, start.Life.Count).FirstOrDefault(i => start.Life[i].Size > 0 && start.Life[i].Kind == kind, -1);
                    if (at < 0) continue;
                    Animal a = start.Life[at];
                    var w = new Walk(hour, a.X + 34, a.Z);
                    w.Now.Crouched = creeps; w.Run(0.2);
                    for (int k = 0; k < 330; k++)
                    {
                        w.Run(0.1, creeps ? -1.3 : -3.4, 0);
                        for (int i = 0; i < w.Life.Count; i++) if (w.Life[i].Size > 0 && w.Life[i].Kind == kind && w.Life[i].IsLeaving) return Math.Sqrt(Math.Pow(w.Life[i].HomeX - w.Now.X, 2) + Math.Pow(w.Life[i].HomeZ - w.Now.Z, 2));
                    }
                }
                return -1;
            }
            double crow = Reach(AnimalKind.Crow, Hour.Day(0.3), false), quiet = Reach(AnimalKind.Crow, Hour.Day(0.3), true), deer = Reach(AnimalKind.Deer, Hour.Dawn(0.6), false);
            TestContext.WriteLine($"crow {crow:F1} m, creeping {quiet:F1} m, deer {deer:F1} m");
            Assert.That(crow, Is.InRange(3, 14));
            Assert.That(quiet, Is.InRange(0, crow));
            Assert.That(deer, Is.GreaterThan(crow));
        }

        [Test]
        public void AllFallSilentAndThenGoBeforeABeastComes()
        {
            (double x, double z) = River();
            var w = new Walk(Hour.Night(0.2), x, z);
            w.Run(20);
            Assert.That(w.Of(AnimalKind.Frog), Is.GreaterThan(0));
            Assert.That(w.Calls, Is.GreaterThan(2));
            w.Now.Hush = 0.25; w.Calls = 0; w.Run(20);
            Assert.That(w.Calls, Is.Zero, "first they stop calling");
            Assert.That(Enumerable.Range(0, w.Life.Count).Any(i => w.Life[i].Size > 0), "but they are still there");
            w.Now.Hush = 0.8; w.Run(25);
            Assert.That(Enumerable.Range(0, w.Life.Count).Count(i => w.Life[i].Size > 0 && w.Life[i].IsVisible && GameMath.Distance(w.Life[i].X, w.Life[i].Z, x, z) < 30), Is.Zero, "and then nothing is left");
            Assert.That(w.Faults.Where(f => !f.Contains("vanished")), Is.Empty);
        }

        [Test]
        public void PigeonsGoUpTogetherAndComeDownAgain()
        {
            var w = new Walk(Hour.Day(0.3), 0, -40);
            w.Run(3);
            int Up() => Enumerable.Range(0, w.Life.Count).Count(i => w.Life[i].Size > 0 && w.Life[i].Kind == AnimalKind.Pigeon && w.Life[i].Act == AnimalAct.Fly);
            Assert.That(w.Of(AnimalKind.Pigeon), Is.GreaterThan(15)); Assert.That(Up(), Is.Zero);
            // Straight at the first flock, as fast as anybody can run.
            w.Run(4.5, 1.2, 5.4); int up = Up(); w.Run(1.5);
            Assert.That(up, Is.GreaterThan(6), "all of one flock");
            w.Run(30); Assert.That(Up(), Is.Zero, "and down again");
            Assert.That(w.Faults.Distinct(), Is.Empty);
        }

        [Test]
        public void ADogFollowsForAWhileAndCatsAreAwakeAtNight()
        {
            var w = new Walk(Hour.Day(0.3), -2.6, -72); w.Run(2);
            double least = 99;
            for (int k = 0; k < 40; k++) { w.Run(0.5, 0, k < 24 ? 1.2 : -1.2); for (int i = 0; i < w.Life.Count; i++) if (w.Life[i].Size > 0 && w.Life[i].Kind == AnimalKind.Dog) least = Math.Min(least, GameMath.Distance(w.Life[i].X, w.Life[i].Z, w.Now.X, w.Now.Z)); }
            Assert.That(least, Is.InRange(0.8, 4));
            var night = new Walk(Hour.Night(0.4), 4.7, -86); night.Run(3);
            Assert.That(night.Of(AnimalKind.Cat), Is.GreaterThan(0)); Assert.That(night.Of(AnimalKind.Dog) + night.Of(AnimalKind.Pigeon) + night.Of(AnimalKind.Hen), Is.Zero);
            night.Run(5, 0, 1.4); Assert.That(night.Faults.Concat(w.Faults).Distinct(), Is.Empty);
        }

        [Test]
        public void CompanionsFindTheSameAnimalsInTheSameField()
        {
            var a = new Walk(Hour.Day(0.4), 40, -75); var b = new Walk(Hour.Day(0.4), 40, -75); var c = new Walk(Hour.Day(0.4), 40, -75, seed: 12);
            foreach (Walk w in new[] { a, b, c }) w.Run(3);
            string Where(Walk w) => string.Join(" ", Enumerable.Range(0, w.Life.Count).Where(i => w.Life[i].Size > 0).Select(i => $"{w.Life[i].Kind} {w.Life[i].HomeX:F1},{w.Life[i].HomeZ:F1}").OrderBy(s => s));
            Assert.That(Where(a), Is.Not.Empty.And.EqualTo(Where(b)));
            Assert.That(Where(c), Is.Not.EqualTo(Where(a)));
        }

        [Test]
        public void CostsLittleAndMakesNoGarbage()
        {
            var w = new Walk(Hour.Night(0.2), 0, -60);
            for (int k = 0; k < 7200; k++) w.Life.Step(1 / 60.0, w.Now);
            long before = GC.GetAllocatedBytesForCurrentThread();
            var watch = Stopwatch.StartNew();
            for (int k = 0; k < 3600; k++) w.Life.Step(1 / 60.0, w.Now);
            double ms = watch.Elapsed.TotalMilliseconds / 3600;
            long made = GC.GetAllocatedBytesForCurrentThread() - before;
            TestContext.WriteLine($"{ms:F4} ms a frame, {made} bytes in a minute");
            Assert.That(made, Is.LessThan(4096));
            Assert.That(ms, Is.LessThan(0.5));
        }

        [Test]
        public void MovesInEveryPictureAndNotOnlyInEveryStep()
        {
            // A bat never stops, so on a screen of 144 Hz it has to be somewhere else in each picture.
            var life = new WildLife(Map, new PlainPhysics(Map), 11);
            var now = new WildFacts { X = 0, Z = -1500, Seconds = Hour.Dusk(0.5).In(Day), Day = 2, Cycle = Day, Weather = Weather.Clear };
            int pictures = 0, stood = 0;
            double furthest = 0;
            for (int place = 0; place < 40 && pictures < 400; place++)
            {
                now.Z -= 60;
                var was = new Dictionary<int, Animal>();
                for (int k = 0; k < 288; k++)
                {
                    life.Step(1 / 144.0, now);
                    for (int i = 0; i < life.Count; i++)
                    {
                        Animal a = life.Shown(i);
                        if (a.Size <= 0 || a.Kind != AnimalKind.Bat) continue;
                        // Only where somebody could see it. Out there they have just begun.
                        if (k > 60 && GameMath.Distance(a.X, a.Z, now.X, now.Z) < WildLife.Hidden && was.TryGetValue(a.Id, out Animal b)) { double d = GameMath.Distance(a.X, a.Z, b.X, b.Z); pictures++; if (d < 0.005) stood++; furthest = Math.Max(furthest, d); }
                        was[a.Id] = a;
                    }
                }
            }
            Assert.That(pictures, Is.GreaterThan(400), "there are bats at dusk");
            Assert.That(stood, Is.Zero);
            Assert.That(furthest, Is.LessThan(8 / 144.0 * 1.3));
        }

        [Test]
        public void TheServerGivesTheSeed()
        {
            GameServer s = World.Server();
            WelcomeMessage? welcome = null;
            Bot a = Bot.Connect(s);
            a.Arrived = m => welcome ??= m as WelcomeMessage;
            a.Send(new JoinMessage(Protocol.Version, "Seed")); s.Tick();
            Assert.That(welcome!.Wild, Is.Not.Zero);
            var w = new JsonWriter();
            ServerMessageJson.Write(welcome, w);
            var read = (WelcomeMessage)ServerMessageReader.Read(w.ToString())!;
            Assert.That((read.Wild, read.Cycle.Dawn, read.Cycle.Daylight, read.Cycle.Night), Is.EqualTo((welcome.Wild, Day.Dawn, Day.Daylight, Day.Night)));
        }
    }
}
