using System;
using System.Collections.Generic;
using System.Linq;
using LongNight.Rules;
using LongNight.Session;
using NUnit.Framework;

namespace LongNight.Play.Tests
{
    /// <summary>Pushed by a pack over a slow line: what the player sees is nearly what the server decides, and nothing trembles.</summary>
    public sealed class ThrongTests
    {
        internal sealed class Result
        {
            public double Worst, Mean, Drawn, Jump, Tremble, Ninety;
            public int Corrections, Steps;
            public override string ToString() => $"largest {Worst * 100:F1} cm, 9 of 10 under {Ninety * 100:F1}, mean {Mean * 100:F2}, drawn into one another by {Drawn * 100:F1} at most, tremble {Tremble * 100:F2} cm a frame, {Corrections} in {Steps} steps";
        }

        /// <param name="delay">Ticks each way.</param>
        /// <param name="loss">Share of messages that are lost once. The line sends them again, so everything behind them waits.</param>
        internal static Result Fight(int delay, double loss, string kind, int count, Func<double, Random, Intent> hands, double seconds = 40, bool harmless = false, uint seed = 7, double along = 1240)
        {
            GameServer server = Worlds.Server(seed: seed);
            var link = new LossyLink(server, delay, loss, 3);
            var session = new ClientSession(link, new WorldMap(), new PlainPhysics(new WorldMap()));
            session.Join("Tester", null, CallingId.Soldier);
            double now = 1, owed = 0;
            var random = new Random(5); var will = new Random(9);
            var want = new Intent();
            session.Controls = () => want;
            var r = new Result();
            var errors = new List<double>();
            long seen = 0;
            double next = 0, start = 0;
            (double X, double Z) was = default, wasStep = default;
            void Run(double time, Action each)
            {
                for (double end = now + time; now < end;)
                {
                    double dt = 1 / 60.0 * (0.8 + random.NextDouble() * 0.4);
                    now += dt; owed += dt;
                    while (owed >= Simulation.Step) { owed -= Simulation.Step; link.Tick(); }
                    session.Update(now, dt);
                    each();
                }
            }
            Run(1.5, () => { });
            session.Send(new DevMessage("road", along)); session.Send(new DevMessage("night")); Run(1.5, () => { });
            session.Send(new DevMessage("demons " + kind, count, 5)); Run(0.5, () => { });
            start = now;
            Run(seconds, () =>
            {
                ServerPlayer p = server.Players[0];
                p.Health = Math.Max(p.Health, 60);
                if (harmless) server.Packs.ForEach(k => k.HoldsUntil = server.Now + 1);
                if (server.FiendCount < count / 2 && server.TickCount % 90 == 0) session.Send(new DevMessage("demons " + kind, count - server.FiendCount, 5));
                if (now > next) { next = now + 0.15 + will.NextDouble() * 0.7; want = hands(now - start, will); }
                if (session.Snapshot!.Tick != seen) { seen = session.Snapshot.Tick; errors.Add(session.Prediction!.Error); }
                var at = (session.View.X, session.View.Z);
                double sx = at.X - was.X, sz = at.Z - was.Z, change = Math.Sqrt((sx - wasStep.X) * (sx - wasStep.X) + (sz - wasStep.Z) * (sz - wasStep.Z));
                if (now - start > 0.2) { r.Tremble += change; r.Steps++; r.Jump = Math.Max(r.Jump, Math.Sqrt(sx * sx + sz * sz)); }
                foreach (Remote f in session.Remotes.Values) if (Throng.IsSolid(f.State)) r.Drawn = Math.Max(r.Drawn, 0.68 - GameMath.Distance(f.Pose.X, f.Pose.Z, at.X, at.Z));
                was = at; wasStep = (sx, sz);
            });
            errors.Sort();
            r.Worst = errors.Last(); r.Mean = errors.Average(); r.Ninety = errors[errors.Count * 9 / 10]; r.Corrections = session.Prediction!.Corrections; r.Tremble /= r.Steps;
            return r;
        }

        internal static Intent Wander(double time, Random random)
        {
            double a = random.NextDouble() * Math.PI * 2;
            Buttons[] some = { Buttons.None, Buttons.None, Buttons.None, Buttons.Sprint, Buttons.Dodge, Buttons.Light, Buttons.Heavy, Buttons.Block, Buttons.Walk };
            bool stands = random.Next(4) == 0;
            return new Intent { MoveX = stands ? 0 : Math.Sin(a), MoveZ = stands ? 0 : Math.Cos(a), Yaw = a, Buttons = some[random.Next(some.Length)] };
        }

        /// <summary>
        /// Nobody strikes here, so that every difference comes from bodies alone. Measured on 30 December 2026: walking in a
        /// circle through eight Riblings nine answers of ten move the player by less than 3 cm on the same machine, 8 at a
        /// round trip of 66 ms, 13 at 200, and 18 when one message in fifty is lost besides. Whoever stands there is moved by
        /// less than 3 in every case. Without the crowd in the prediction the circle gave 11, 14, 16 and 18 already when the
        /// packs pressed much less. A trunk behind a demon, and the player's own stroke among those who lean on them, are
        /// foretold too. Walking is judged at five places, each by the same limits. The largest single answers were 10 cm on the
        /// same machine and 23 at 66 ms before demons were spent after a blow, and are 11 and 23 since.
        /// With one message in fifty lost they are 60 to 65 in the middle and 85 at most, over 96 walks at 32 places, the same with
        /// and without the crowd of the town. One of these fifteen reached 96 when that crowd changed the order of the numbers.
        /// </summary>
        [TestCase(0, 0.0, 0.03, 0.12), TestCase(1, 0.0, 0.09, 0.24), TestCase(3, 0.0, 0.14, 0.75), TestCase(3, 0.02, 0.22, 1.05)]
        public void ThePushOfAPackIsForetold(int delay, double loss, double usual, double worst)
        {
            foreach ((string kind, int count) in new[] { ("ribling", 8), ("murmur", 6), ("ribling", 12) })
            {
                Result walk = Fight(delay, loss, kind, count, (time, _) => new Intent { MoveX = Math.Sin(time * 0.5), MoveZ = Math.Cos(time * 0.5) }, harmless: true);
                Result wander = Fight(delay, loss, kind, count, Wander, harmless: true), stand = Fight(delay, loss, kind, count, (_, _) => default, harmless: true);
                TestContext.Out.WriteLine($"{delay * 2 * 33} ms, {loss:P0} lost, {count} {kind}\n  walking  {walk}\n  anything {wander}\n  standing {stand}");
                IEnumerable<Result> elsewhere = new[] { 820.0, 1000, 1420, 1610 }.Select(at => Fight(delay, loss, kind, count, (time, _) => new Intent { MoveX = Math.Sin(time * 0.5), MoveZ = Math.Cos(time * 0.5) }, harmless: true, along: at));
                foreach (Result r in new[] { walk, wander, stand }.Concat(elsewhere))
                {
                    Assert.That(r.Ninety, Is.LessThan(usual), r.ToString()); Assert.That(r.Worst, Is.LessThan(worst), r.ToString());
                }
                // Somebody who only stands there is pushed evenly.
                Assert.That(stand.Tremble, Is.LessThan(0.006));
                // Nobody is drawn inside somebody who walks, however slow the line. A dodge goes through them on purpose.
                Assert.That(walk.Drawn, Is.LessThan(0.08)); Assert.That(stand.Drawn, Is.LessThan(0.08));
            }
        }

        /// <summary>What a swarm costs whoever plays it, without the picture: news, prediction, and the places at which everybody is drawn.</summary>
        [Test]
        public void ASwarmCostsTheSessionLittle()
        {
            foreach (int count in new[] { 6, 6, 12, 24, 48, 96, 120 })
            {
                GameServer server = Worlds.Server(seed: 7); var link = new LossyLink(server, 1, 0, 3); var session = new ClientSession(link, new WorldMap(), new PlainPhysics(new WorldMap())); session.Join("Tester", null, CallingId.Soldier);
                double now = 1, owed = 0, turn = 0; session.Controls = () => new Intent { MoveX = Math.Sin(turn), MoveZ = Math.Cos(turn), Yaw = turn }; var clock = new System.Diagnostics.Stopwatch(); var ms = new List<double>(); long made = 0;
                void Run(double seconds, bool counts) { for (double end = now + seconds; now < end;) { now += 1 / 60.0; owed += 1 / 60.0; turn += 0.01; while (owed >= Simulation.Step) { owed -= Simulation.Step; link.Tick(); foreach (ServerPlayer p in server.Players) p.Health = p.FullHealth; } long before = GC.GetAllocatedBytesForCurrentThread(); clock.Restart(); session.Update(now, 1 / 60.0); if (counts) { ms.Add(clock.Elapsed.TotalMilliseconds); made += GC.GetAllocatedBytesForCurrentThread() - before; } } }
                Run(1.5, false); session.Send(new DevMessage("road", 1240)); Run(0.5, false); session.Send(new DevMessage("swarm", count)); Run(5, false); Run(20, true); ms.Sort();
                TestContext.Out.WriteLine($"{count,3}: {ms.Average():F3} ms a frame, 99 of 100 under {ms[ms.Count * 99 / 100]:F2}, {made / ms.Count} bytes; {session.Remotes.Values.Count(r => Targets.IsFiend(r.State.Kind))} seen, {session.Prediction!.Throng.Ahead.Count} near");
                Assert.That(session.Remotes.Values.Count(r => Targets.IsFiend(r.State.Kind)), Is.EqualTo(count)); Assert.That(ms.Average(), Is.LessThan(2));
            }
        }

        /// <summary>With an empty crowd the step is the old one to the last bit, or no recording would hold.</summary>
        [Test]
        public void AnEmptyCrowdChangesNothing()
        {
            var map = new WorldMap();
            var physics = new PlainPhysics(map);
            RoadPoint at = map.Terrain.Road.At(1240);
            Body a = new Body(at.X, physics.GroundHeight(at.X, at.Z), at.Z, 0), b = a.Copy();
            physics.Focus(new[] { new GroundPoint(at.X, at.Z) });
            var random = new Random(4);
            var empty = new Crowd();
            Intent want = default;
            for (int i = 0; i < 6000; i++)
            {
                if (i % 9 == 0) want = Wander(0, random);
                var c = new InputCommand(i + 1, want.MoveX, want.MoveZ, want.Yaw, want.Buttons);
                PlayerStep.Run(a, c, physics); PlayerStep.Run(b, c, physics, empty);
                Assert.That((b.X, b.Y, b.Z, b.VelocityX, b.VelocityZ, b.Stamina, b.Yaw, b.Action, b.Hemmed), Is.EqualTo((a.X, a.Y, a.Z, a.VelocityX, a.VelocityZ, a.Stamina, a.Yaw, a.Action, 0.0)));
            }
        }

        /// <summary>Whoever stands beside the player is drawn where they are when the player acts, and whoever is far away in the past.</summary>
        [Test]
        public void TheNearAreDrawnAtTheTimeOfThePlayer()
        {
            GameServer server = Worlds.Server();
            var link = new LossyLink(server, 3, 0, 1);
            var session = new ClientSession(link, new WorldMap(), new PlainPhysics(new WorldMap()));
            session.Join("Tester", null, CallingId.Soldier);
            double now = 1, owed = 0;
            void Run(double time) { for (double end = now + time; now < end;) { now += 1 / 60.0; owed += 1 / 60.0; while (owed >= Simulation.Step) { owed -= Simulation.Step; link.Tick(); } session.Update(now, 1 / 60.0); } }
            Run(1.5); session.Send(new DevMessage("road", 1240)); session.Send(new DevMessage("night")); Run(1); session.Send(new DevMessage("demons ribling", 6, 12));
            var off = new List<double>();
            var drawn = new Queue<Dictionary<int, (double X, double Z, double PastX, double PastZ)>>();
            double way = 0;
            for (int i = 0; i < 480; i++)
            {
                server.Packs.ForEach(k => k.HoldsUntil = server.Now + 1); server.Players[0].Health = 100;
                // They walk along with somebody who walks, so that the past is another place.
                session.Controls = () => new Intent { MoveX = 0, MoveZ = -1 };
                Run(1 / 60.0);
                var seen = new Dictionary<int, (double, double, double, double)>();
                foreach (Remote r in session.Remotes.Values) if (Throng.IsSolid(r.State) && r.Nearness > 0.99) { DrawnPose past = r.Track.At(session.DrawnTime); seen[r.Id] = (r.Pose.X, r.Pose.Z, past.X, past.Z); }
                drawn.Enqueue(seen);
                // What is drawn now is where they stand on the server when it uses what the player does now: 100 ms later.
                if (drawn.Count <= 7) continue;
                foreach (KeyValuePair<int, (double X, double Z, double PastX, double PastZ)> d in drawn.Dequeue())
                    if (server.Fiends.FirstOrDefault(f => f.Id == d.Key) is Fiend f) { off.Add(GameMath.Distance(d.Value.X, d.Value.Z, f.X, f.Z)); way += GameMath.Distance(d.Value.PastX, d.Value.PastZ, f.X, f.Z); }
            }
            Assert.That(off.Count, Is.GreaterThan(200));
            TestContext.Out.WriteLine($"mean {off.Average() * 100:F0} cm, in the past it would be {way / off.Count * 100:F0}");
            // They change their mind and their pace all the time, so this is no more than nearly right. In the past it is always behind.
            Assert.That(off.Average(), Is.LessThan(0.24)); Assert.That(off.Average(), Is.LessThan(way / off.Count));
        }
    }

    /// <summary>A line that keeps its order, as TCP does: what is lost comes a little later, and everything behind it waits.</summary>
    internal sealed class LossyLink : IServerLink, IClientLink
    {
        private readonly Queue<(long Due, ServerMessage Message)> _in = new Queue<(long, ServerMessage)>();
        private readonly Queue<(long Due, ClientMessage Message)> _out = new Queue<(long, ClientMessage)>();
        private readonly GameServer _server;
        private readonly ClientConnection _connection;
        private readonly int _delay;
        private readonly double _loss;
        private readonly Random _random;
        private long _lastIn, _lastOut;

        public LossyLink(GameServer server, int delayTicks, double loss, int seed) { _server = server; _delay = delayTicks; _loss = loss; _random = new Random(seed); _connection = server.Connect(this); }

        public bool IsOpen { get; private set; } = true;
        public string? Problem => null;
        /// <summary>Lost once is found out after a round trip and a little more.</summary>
        private long Due(ref long last) => last = Math.Max(last, _server.TickCount + _delay + (_delay > 0 && _random.Next(4) == 0 ? 1 : 0) + (_random.NextDouble() < _loss ? 2 * _delay + 3 : 0));
        public void Send(ClientMessage message) => _out.Enqueue((Due(ref _lastOut), message));
        public bool TryReceive(out ServerMessage message)
        {
            message = null!;
            if (_in.Count == 0 || _in.Peek().Due > _server.TickCount) return false;
            message = _in.Dequeue().Message;
            return true;
        }
        void IClientLink.Send(ServerMessage message) => _in.Enqueue((Due(ref _lastIn), message));
        public void Close() { IsOpen = false; _connection.Closed(); }
        public void Dispose() => Close();
        public void Tick() { while (_out.Count > 0 && _out.Peek().Due <= _server.TickCount) _connection.Receive(_out.Dequeue().Message); _server.Tick(); }
    }
}
