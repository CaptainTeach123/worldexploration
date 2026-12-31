#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>The people without names, with the real town round them: nobody pops up, walks through a wall or through somebody, and the day has a shape.</summary>
    public sealed class CrowdTests
    {
        private static readonly WorldMap Map = new WorldMap();
        private static readonly TownPlan Plan = TownPlan.Of(Map);
        private static readonly DayCycle Cycle = DayCycle.Default;
        private const uint Seed = 4711;

        private static bool IsInDoorway(double x, double z) => Plan.Houses.Any(h => Math.Min(h.Sill.DistanceTo(x, z), h.Hall.DistanceTo(x, z)) < 1.45);

        /// <summary>A crowd round one player, beside a server that plays those with names.</summary>
        private sealed class Street
        {
            public readonly GameServer Server;
            public readonly StreetCrowd Crowd;
            public readonly List<CrowdOther> Others = new List<CrowdOther>();
            public double X, Z, Hush;
            public Weather Weather = Weather.Overcast;
            private readonly ServerPlayer _me;

            public Street(int day, double seconds, double x, double z, uint seed = Seed)
            {
                Crowd = new StreetCrowd(seed, () => new WorldMap(), true);
                Server = new GameServer(Map, new GameServerOptions { Seed = 7, AllowDevCommands = true, Hunts = false });
                _me = Server.Player(Bot.Join(Server, "Watcher"));
                Server.Clock.Day = day; Server.Clock.Time = seconds / Cycle.Length; X = x; Z = z;
            }

            public double Seconds => Server.Clock.Seconds;

            public void Run(double seconds, Action? each = null, double vx = 0, double vz = 0)
            {
                for (int i = 0; i < seconds * 30; i++)
                {
                    X += vx / 30; Z += vz / 30;
                    Server.Tick(); _me.Body.X = X; _me.Body.Z = Z; _me.Body.VelocityX = vx; _me.Body.VelocityZ = vz; _me.Health = 100;
                    Others.Clear(); Others.Add(new CrowdOther { X = X, Z = Z, VelocityX = vx, VelocityZ = vz, IsPlayer = true });
                    foreach (Townsperson t in Server.Townspeople) if (!t.Indoors) Others.Add(new CrowdOther { X = t.X, Z = t.Z, VelocityX = StableMath.Sin(t.Yaw) * t.Speed, VelocityZ = StableMath.Cos(t.Yaw) * t.Speed });
                    Crowd.Step(1 / 30.0, new CrowdFacts { X = X, Z = Z, Day = Server.Clock.Day, Seconds = Server.Clock.Seconds, Cycle = Cycle, Weather = Weather, Hush = Hush, Others = Others });
                    each?.Invoke();
                }
            }

            public Passer[] People => Enumerable.Range(0, Crowd.Count).Select(i => Crowd.Shown(i)).ToArray();
        }

        [TestCase(1, 0, -70)]
        [TestCase(1, 58, -3)]
        [TestCase(2, 0, -14)]
        [TestCase(3, -11, -12)]
        public void NobodyPopsUpClipsOrJumpsInAWholeDay(int day, double x, double z)
        {
            var street = new Street(day, 2, x, z);
            var solids = new SolidIndex(Map);
            var was = new Dictionary<int, Passer>();
            var faults = new Dictionary<string, (int Count, string First)>();
            void Fault(string what, Passer p) { faults.TryGetValue(what, out (int Count, string First) f); faults[what] = (f.Count + 1, f.First ?? $"{p.Id} look {p.Look} at {p.X:F1}, {p.Z:F1}, {street.Seconds:F0} s, {p.Act} {p.Prop}"); }
            int ticks = 0, most = 0;
            street.Run(438, () =>
            {
                ticks++;
                Passer[] now = street.People;
                most = Math.Max(most, now.Length);
                foreach (Passer p in now)
                {
                    double d = GameMath.Distance(p.X, p.Z, street.X, street.Z);
                    if (was.TryGetValue(p.Id, out Passer b))
                    {
                        if (GameMath.Distance(p.X, p.Z, b.X, b.Z) * 30 > 3.8 && d < 27) Fault("jumped", p);
                        if (Math.Abs(GameMath.WrapAngle(p.Yaw - b.Yaw)) > 0.13 && d < 27) Fault("spun", p);
                    }
                    else if (ticks > 3 && d < 27 && !IsInDoorway(p.X, p.Z)) Fault("popped up", p);
                    if (IsInDoorway(p.X, p.Z)) continue;
                    if (solids.IsBlocked(p.X, p.Z, 0.22)) Fault("stood in a wall", p);
                    foreach (Passer o in now) if (o.Id > p.Id && GameMath.Distance(o.X, o.Z, p.X, p.Z) < 0.42) Fault("touched somebody", p);
                    foreach (CrowdOther o in street.Others) if (GameMath.Distance(o.X, o.Z, p.X, p.Z) < 0.33) Fault(o.IsPlayer ? "walked through the player" : "walked through somebody with a name", p);
                }
                foreach (Passer b in was.Values) if (GameMath.Distance(b.X, b.Z, street.X, street.Z) < 27 && !IsInDoorway(b.X, b.Z) && now.All(p => p.Id != b.Id)) Fault("vanished", b);
                was = now.ToDictionary(p => p.Id);
            });
            TestContext.WriteLine($"at most {most} at once; {string.Join("; ", faults.Select(f => $"{f.Key} {f.Value.Count}"))}");
            Assert.That(most, Is.LessThanOrEqualTo(StreetCrowd.Most + 8));
            // Among a hundred people in seven minutes a shoulder may brush a post, for a few ticks out of thirteen thousand.
            Assert.That(faults.Where(f => f.Value.Count > (f.Key == "stood in a wall" || f.Key.StartsWith("touched") ? 25 : f.Key.StartsWith("walked through somebody") ? 25 : 0)).Select(f => $"{f.Key}: {f.Value.Count}, first {f.Value.First}"), Is.Empty);
        }

        [Test]
        public void SomebodyWhoRunsThroughTheStreetsSeesNobodyAppear()
        {
            var street = new Street(3, 180, 0, -108);
            var was = new HashSet<int>();
            int ticks = 0, popped = 0;
            void Watch()
            {
                ticks++;
                Passer[] now = street.People;
                foreach (Passer p in now) if (!was.Contains(p.Id) && ticks > 3 && GameMath.Distance(p.X, p.Z, street.X, street.Z) < 26 && !IsInDoorway(p.X, p.Z)) popped++;
                was = now.Select(p => p.Id).ToHashSet();
            }
            street.Run(17, Watch, 0, 5.6); street.Run(10, Watch, 5.6, 0); street.Run(12, Watch, -5.6, 0);
            Assert.That(popped, Is.Zero);
        }

        [Test]
        public void TheDayHasAShapeAndTheNightIsEmpty()
        {
            var planner = new CrowdPlanner(new WorldMap());
            for (int day = 1; day <= 3; day++)
            {
                CrowdPlan plan = planner.Make(day, Seed, Cycle);
                int At(double s) => plan.CountOut(TownDay.Moving(s, Cycle));
                TestContext.WriteLine($"day {day}: " + string.Join(", ", new double[] { 5, 60, 120, 200, 300, 335, 360, 400, 436 }.Select(s => $"{s:0} s {At(s)}")));
                Assert.That(At(200), Is.GreaterThan(80)); Assert.That(At(200), Is.GreaterThan(At(335))); Assert.That(At(360), Is.LessThan(At(200) * 0.65)); Assert.That(At(400), Is.LessThan(30));
                for (double s = 436; s < 719; s += 20) Assert.That(At(s), Is.Zero, $"day {day} at {s} s");
                foreach (Quarter q in new[] { Quarter.Main, Quarter.Square, Quarter.East, Quarter.West })
                    foreach (double s in new double[] { 60, 200, 300 })
                    {
                        double t = TownDay.Moving(s, Cycle);
                        int there = plan.Members.Count(m => { if (m.IsHidden(t)) return false; GroundPoint p = m.PlaceAt(t, out _); return CrowdSpots.QuarterOf(p.X, p.Z) == q; });
                        Assert.That(there, Is.GreaterThanOrEqualTo(5), $"day {day}, {q} at {s} s");
                    }
            }
        }

        [Test]
        public void TwoPlayersSeeTheSamePeopleOnTheSameErrands()
        {
            Street a = new Street(3, 150, 0, -72), b = new Street(3, 150, 2, -60);
            // One has been here for a while, and the other comes later.
            a.Run(40); b.Server.Clock.Time = a.Server.Clock.Time; b.Run(6); a.Run(6);
            Dictionary<int, Passer> mine = a.People.ToDictionary(p => p.Id), theirs = b.People.ToDictionary(p => p.Id);
            int[] both = mine.Keys.Intersect(theirs.Keys).ToArray();
            Assert.That(both.Length, Is.GreaterThan(7));
            double[] apart = both.Select(i => GameMath.Distance(mine[i].X, mine[i].Z, theirs[i].X, theirs[i].Z)).OrderBy(d => d).ToArray();
            TestContext.WriteLine($"{both.Length} in both, half of them within {apart[apart.Length / 2]:F1} m, the furthest {apart.Last():F1} m");
            // Whoever is held up by one of them is behind for the other, and catches up.
            Assert.That(apart[apart.Length / 2], Is.LessThan(4)); Assert.That(apart[apart.Length / 3], Is.LessThan(1.5));
            Assert.That(both.All(i => mine[i].Look == theirs[i].Look));
        }

        /// <summary>The camera of the game, worked out apart from <see cref="CrowdViews"/>: 26 degrees, looking down 42, from the south-east, 18 m away.</summary>
        private static bool IsInPicture(double x, double y, double z, double px, double pz)
        {
            const double Pitch = 42 * Math.PI / 180, Yaw = -45 * Math.PI / 180, Zoom = 18;
            // Unity's east is the rules' west.
            double fx = Math.Sin(Yaw) * Math.Cos(Pitch), fy = -Math.Sin(Pitch), fz = Math.Cos(Yaw) * Math.Cos(Pitch), dx = -(x - px) + fx * Zoom, dy = y - 1.2 + fy * Zoom, dz = z - pz + fz * Zoom;
            double depth = dx * fx + dy * fy + dz * fz, right = dx * Math.Cos(Yaw) - dz * Math.Sin(Yaw), up = dx * Math.Sin(Yaw) * Math.Sin(Pitch) + dy * Math.Cos(Pitch) + dz * Math.Cos(Yaw) * Math.Sin(Pitch), high = Math.Tan(13 * Math.PI / 180) * depth;
            return depth > 0 && Math.Abs(up) < high && Math.Abs(right) < high * 16 / 9;
        }

        private static readonly (string Name, double X, double Z)[] Views = { ("Main gate", 0, -104), ("Main middle", 0, -82), ("the archway", 0, -60), ("Main top", 0, -40), ("Square", -9, -12), ("Square east", 12, 0), ("East near", 48, -3), ("East far", 78, -3), ("West near", -48, -3), ("West far", -78, -3), ("South row", 0, 94) };

        [TestCase(1, 11u, Weather.Overcast, 5, 3)]
        [TestCase(2, 23u, Weather.Overcast, 5, 3)]
        [TestCase(3, 4711u, Weather.Overcast, 5, 3)]
        [TestCase(2, 11u, Weather.Rain, 3, 1.5)]
        public void EveryPictureOfTheTownHasPeopleInIt(int day, uint seed, Weather weather, double usual, double least)
        {
            var means = new List<double>(); var poor = new List<string>(); int empty = 0;
            foreach ((string name, double x, double z) in Views)
                foreach (double at in new double[] { 60, 130, 215, 300 })
                {
                    var street = new Street(day, at - 20, x, z, seed) { Weather = weather };
                    street.Run(20);
                    int n = 0, sum = 0, fewest = 99;
                    street.Run(20, () =>
                    {
                        if (n++ % 15 != 0) return;
                        int seen = street.People.Count(p => IsInPicture(p.X, 0.9, p.Z, x, z)) + street.Server.Townspeople.Count(t => !t.Indoors && IsInPicture(t.X, 0.9, t.Z, x, z));
                        sum += seen; fewest = Math.Min(fewest, seen);
                    });
                    double mean = sum / (double)((n + 14) / 15);
                    means.Add(mean); if (fewest == 0) empty++; if (mean < usual) poor.Add($"{name} at {at} s {mean:F1}, at least {fewest}");
                    Assert.That(mean, Is.GreaterThan(least), $"{name} at {at} s");
                }
            TestContext.WriteLine($"{means.Average():F1} in the picture on average, {poor.Count} of {means.Count} below {usual}: {string.Join("; ", poor)}. {empty} had a moment with nobody");
            Assert.That(poor.Count, Is.LessThanOrEqualTo(means.Count / 5)); Assert.That(empty, Is.LessThanOrEqualTo(weather == Weather.Rain ? 3 : 0));
        }

        [Test]
        public void NobodyIsLeftInTheStreetAtNight()
        {
            var left = new List<string>();
            var places = new[] { (0.0, -82.0), (0.0, -40.0), (-9.0, -12.0), (48.0, -3.0), (-78.0, -3.0) };
            for (uint seed = 20; seed < 40; seed++)
            {
                (double x, double z) = places[seed % 5];
                var street = new Street((int)(seed % 3) + 1, 340, x, z, seed);
                street.Run(110);
                if (street.Crowd.Count > 0) left.Add($"seed {seed} at {street.People[0].X:F1}, {street.People[0].Z:F1}");
                Assert.That(street.Crowd.Doors, Is.Empty);
            }
            Assert.That(left, Is.Empty);
        }

        [TestCase(3, -9, -12)]
        [TestCase(3, -60, -3)]
        public void TwoWhoStandTogetherSeeTheSamePeople(int day, double x, double z)
        {
            var street = new Street(day, 120, x, z);
            // The other one comes half a minute later and stands beside the first.
            street.Run(30);
            var other = new StreetCrowd(Seed, () => new WorldMap(), true);
            int n = 0, seen = 0, missing = 0, apart = 0, far = 0;
            street.Run(100, () =>
            {
                other.Step(1 / 30.0, new CrowdFacts { X = x + 4, Z = z, Day = day, Seconds = street.Seconds, Cycle = Cycle, Weather = street.Weather, Others = street.Others });
                if (n++ < 600 || n % 15 != 0) return;
                Dictionary<int, Passer> theirs = Enumerable.Range(0, other.Count).Select(i => other.Shown(i)).ToDictionary(p => p.Id);
                foreach (Passer p in street.People)
                {
                    if (!IsInPicture(p.X, 0.9, p.Z, x + 2, z)) continue;
                    seen++;
                    if (!theirs.TryGetValue(p.Id, out Passer q)) { missing++; continue; }
                    double d = GameMath.Distance(p.X, p.Z, q.X, q.Z);
                    if (d > 1) apart++; if (d > 3) far++;
                }
            });
            TestContext.WriteLine($"{seen} looks: {100.0 * missing / seen:F1}% missing for the other, {100.0 * apart / seen:F1}% more than 1 m apart, {100.0 * far / seen:F1}% more than 3 m");
            Assert.That(seen, Is.GreaterThan(500)); Assert.That(missing, Is.LessThan(seen * 0.03)); Assert.That(apart, Is.LessThan(seen * 0.15)); Assert.That(far, Is.LessThan(seen * 0.05));
        }

        [TestCase(1.6)]
        [TestCase(3.2)]
        [TestCase(5.6)]
        public void WhoeverWalksThroughACrowdTouchesNobody(double speed)
        {
            foreach (uint seed in new[] { 11u, 12u, 13u })
            {
                var street = new Street(3, 166, 0, -106, seed);
                street.Run(4);
                double nearest = 9;
                street.Run(100 / speed, () => { foreach (Passer p in street.People) nearest = Math.Min(nearest, GameMath.Distance(p.X, p.Z, street.X, street.Z)); }, 0, speed);
                Assert.That(nearest, Is.GreaterThan(0.33), $"seed {seed}");
            }
        }

        [Test]
        public void AFuneralThatIsBrokenOffStaysWhereItIs()
        {
            var street = new Street(1, 120, 58, -3);
            street.Run(35);
            Assert.That(street.Crowd.TryCoffin(out double x0, out _, out double z0, out _));
            street.Hush = 1; street.Run(3);
            Assert.That(street.Crowd.TryCoffin(out double x, out double y, out double z, out _)); Assert.That(GameMath.Distance(x, z, x0, z0), Is.LessThan(0.6)); Assert.That(y - Map.Height(x, z), Is.LessThan(0.1));
            Assert.That(street.People.Any(p => p.Prop == TownProp.CoffinLeft || p.Prop == TownProp.CoffinRight), Is.False);
            street.Run(20); street.Hush = 0;
            // Long after they would have been at the grave it still lies in the street.
            street.Run(100);
            Assert.That(street.Seconds, Is.GreaterThan(260)); Assert.That(street.Crowd.TryCoffin(out double x1, out _, out double z1, out _)); Assert.That(GameMath.Distance(x, z, x1, z1), Is.Zero);
        }

        [Test]
        public void HalvesRunTogetherAndTheCoffinIsCarried()
        {
            var street = new Street(1, 118, 58, -3);
            double carried = 0, low = 9, high = 0;
            var there = new HashSet<int>();
            street.Run(60, () =>
            {
                if (!street.Crowd.TryCoffin(out double x, out double y, out double z, out _)) return;
                carried += 1 / 30.0;
                double up = y - Map.Height(x, z); low = Math.Min(low, up); high = Math.Max(high, up);
                Passer[] four = street.People.Where(p => p.Prop == TownProp.CoffinRight || p.Prop == TownProp.CoffinLeft).ToArray();
                foreach (Passer p in four) { there.Add(p.Id); Assert.That(GameMath.Distance(p.X, p.Z, x, z), Is.LessThan(0.85), $"{p.Id} at {street.Seconds:F1} s"); }
            });
            Assert.That(carried, Is.GreaterThan(35)); Assert.That(there, Has.Count.EqualTo(4)); Assert.That(low, Is.GreaterThan(1.3)); Assert.That(high, Is.LessThan(1.6));
        }

        [Test]
        public void RainThinsTheStreetsAndFearEmptiesThem()
        {
            var dry = new Street(3, 160, 0, -70); dry.Run(40);
            var wet = new Street(3, 160, 0, -70) { Weather = Weather.Rain }; wet.Run(40);
            Assert.That(wet.Crowd.Count, Is.LessThan(dry.Crowd.Count * 0.8));
            Assert.That(wet.People.All(p => p.IsWet));
            dry.Hush = 1; dry.Run(28);
            TestContext.WriteLine($"{dry.Crowd.Count} left after 28 seconds of fear, and {wet.Crowd.Count} in the rain");
            Assert.That(dry.Crowd.Count, Is.LessThan(5));
        }

        [Test]
        public void TheNextDayIsReadyWhenItBeginsOnAnotherThread()
        {
            var crowd = new StreetCrowd(Seed, () => new WorldMap());
            CrowdFacts At(int day, double seconds) => new CrowdFacts { X = 0, Z = -70, Day = day, Seconds = seconds, Cycle = Cycle, Weather = Weather.Overcast };
            var watch = System.Diagnostics.Stopwatch.StartNew();
            while (!crowd.IsReady && watch.Elapsed.TotalSeconds < 20) { crowd.Step(1 / 60.0, At(1, 600)); System.Threading.Thread.Sleep(5); }
            Assert.That(crowd.IsReady); Assert.That(crowd.Count, Is.Zero, "nobody at night");
            for (int i = 0; i < 400; i++) { crowd.Step(1 / 60.0, At(1, 600 + i / 60.0)); System.Threading.Thread.Sleep(10); }
            int late = 0;
            for (int i = 0; i < 60 * 40; i++) { crowd.Step(1 / 60.0, At(2, i / 60.0)); if (!crowd.IsReady) late++; if (late > 0 && !crowd.IsReady) System.Threading.Thread.Sleep(1); }
            Assert.That(late, Is.LessThan(5)); Assert.That(crowd.Count, Is.GreaterThan(5));
        }

        [Test]
        public void CostsLittle()
        {
            var street = new Street(3, 190, -11, -12); street.Run(5);
            var others = street.Others;
            var watch = new System.Diagnostics.Stopwatch();
            var allocated = new List<long>();
            for (int i = 0; i < 900; i++)
            {
                var facts = new CrowdFacts { X = street.X, Z = street.Z, Day = 3, Seconds = street.Seconds + i / 60.0, Cycle = Cycle, Others = others };
                long before = GC.GetAllocatedBytesForCurrentThread(); watch.Start(); street.Crowd.Step(1 / 60.0, facts); watch.Stop(); allocated.Add(GC.GetAllocatedBytesForCurrentThread() - before);
            }
            allocated.Sort();
            TestContext.WriteLine($"{watch.Elapsed.TotalMilliseconds / 900:F3} ms a frame for {street.Crowd.Count} people, usually {allocated[450]} bytes");
            Assert.That(watch.Elapsed.TotalMilliseconds / 900, Is.LessThan(1)); Assert.That(allocated[450], Is.LessThan(200));
        }
    }
}
