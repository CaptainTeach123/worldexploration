using System;
using System.Collections.Generic;
using System.Linq;
using LongNight.Rules;
using LongNight.Session;
using NUnit.Framework;

namespace LongNight.Play.Tests
{
    public class SessionTests
    {
        private static ClientSession Join(GameServer server, int delay, out SlowLink link)
        {
            link = new SlowLink(server, delay);
            var map = new WorldMap();
            var session = new ClientSession(link, map, new PlainPhysics(map));
            session.Join("Mara", null, CallingId.Soldier);
            return session;
        }

        /// <summary>Runs both ends with frames of an uneven length, as a real game does.</summary>
        private static void Play(ClientSession session, SlowLink link, double seconds, ref double now, Action? each = null)
        {
            var random = new Random(5);
            double owed = 0;
            for (double end = now + seconds; now < end;)
            {
                double dt = 0.006 + random.NextDouble() * 0.014;
                now += dt; owed += dt;
                while (owed >= Simulation.Step) { owed -= Simulation.Step; link.Tick(); }
                each?.Invoke();
                session.Update(now, dt);
            }
        }

        [TestCase(0), TestCase(3), TestCase(6)]
        public void PredictionAgreesWithTheServer(int delay)
        {
            GameServer server = Worlds.Server();
            ClientSession session = Join(server, delay, out SlowLink link);
            double now = 1;
            Play(session, link, 1.5, ref now);
            Assert.That(session.Body, Is.Not.Null);
            double start = now, worst = 0, walked = 0, x = session.View.X, z = session.View.Z;
            var random = new Random(3);
            var want = new Intent();
            double next = 0;
            session.Controls = () => want;
            // Every kind of movement, among the walls of the city, where sliding is hardest to agree on.
            Play(session, link, 60, ref now, () =>
            {
                worst = Math.Max(worst, session.Prediction!.Error);
                walked += GameMath.Distance(x, z, session.View.X, session.View.Z); x = session.View.X; z = session.View.Z;
                if (now < next) return;
                next = now + 0.2 + random.NextDouble() * 0.8;
                double a = random.NextDouble() * Math.PI * 2;
                Buttons[] some = { Buttons.None, Buttons.Sprint, Buttons.Dodge, Buttons.Light, Buttons.Heavy, Buttons.Block, Buttons.Jump, Buttons.Crouch, Buttons.Walk };
                want = new Intent { MoveX = Math.Sin(a), MoveZ = Math.Cos(a), Yaw = a, Buttons = some[random.Next(some.Length)] };
            });
            Assert.That(session.Prediction!.Corrections, Is.LessThanOrEqualTo(2), "The server had to correct the player.");
            Assert.That(worst, Is.LessThan(0.35));
            Assert.That(walked, Is.GreaterThan(60));
            Assert.That(now - start, Is.GreaterThan(59));
        }

        [Test]
        public void OthersMoveEvenly()
        {
            GameServer server = Worlds.Server();
            ClientSession session = Join(server, 2, out SlowLink link);
            double now = 1;
            Play(session, link, 3, ref now);
            Assert.That(session.Remotes, Is.Not.Empty);
            var last = session.Remotes.ToDictionary(r => r.Key, r => r.Value.Pose);
            double longest = 0;
            Play(session, link, 20, ref now, () =>
            {
                foreach (KeyValuePair<int, Remote> r in session.Remotes)
                {
                    if (last.TryGetValue(r.Key, out DrawnPose p)) longest = Math.Max(longest, GameMath.Distance(p.X, p.Z, r.Value.Pose.X, r.Value.Pose.Z));
                    last[r.Key] = r.Value.Pose;
                }
            });
            // Townsfolk walk at about 1.2 m/s and no frame here lasts over 20 ms.
            Assert.That(longest, Is.LessThan(0.08));
        }

        [Test]
        public void ATeleportIsShownAtOnce()
        {
            GameServer server = Worlds.Server();
            ClientSession session = Join(server, 1, out SlowLink link);
            double now = 1;
            Play(session, link, 1, ref now);
            session.Send(new DevMessage("road", 900));
            Play(session, link, 0.4, ref now);
            RoadPoint there = server.Map.Terrain.Road.At(900);
            Assert.That(GameMath.Distance(session.View.X, session.View.Z, there.X, there.Z), Is.LessThan(1));
        }

        [Test]
        public void TheClockNeverRunsBackwards()
        {
            var playback = new Playback(140);
            var random = new Random(1);
            double last = double.MinValue, local = 0, server = 0;
            for (int i = 0; i < 4000; i++)
            {
                local += 16;
                if (i % 4 == 0) { server = local - 40; playback.Arrived(server, local + random.NextDouble() * 30); }
                double t = playback.Advance(local);
                if (i > 60) { Assert.That(t, Is.GreaterThanOrEqualTo(last)); Assert.That(t, Is.LessThan(server + 61)); }
                last = t;
            }
        }

        [Test]
        public void TownsfolkAreDrawnInCurvesAndNotRoundCorners()
        {
            // Somebody walks round a well at 1.3 m/s, is told of fifteen times a second and drawn 165 times.
            var track = new PoseTrack();
            const double step = 1000.0 / 15, turn = 1.3 / 1.5;
            DrawnPose True(double ms) => new DrawnPose(Math.Sin(ms / 1000 * turn) * 1.5, 0, Math.Cos(ms / 1000 * turn) * 1.5, ms / 1000 * turn + Math.PI / 2);
            (double Off, double Kink) Follow(Func<double, DrawnPose> draw)
            {
                double off = 0, kink = 0, told = 0; double? way = null; DrawnPose? last = null;
                for (double now = 0; now < 8000; now += 1000.0 / 165)
                {
                    while (told <= now) { track.Add(told, True(told)); told += step; }
                    if (now < 1000) continue;
                    double at = now - 80 - step; DrawnPose p = draw(at), q = True(at); off = Math.Max(off, GameMath.Distance(p.X, p.Z, q.X, q.Z));
                    if (last is DrawnPose l) { double h = GameMath.Heading(p.X - l.X, p.Z - l.Z); if (way is double was) kink = Math.Max(kink, Math.Abs(GameMath.WrapAngle(h - was))); way = h; }
                    last = p;
                }
                return (off, kink * 180 / Math.PI);
            }
            (double Off, double Kink) curve = Follow(track.Along); track = new PoseTrack(); (double Off, double Kink) line = Follow(ms => track.At(ms));
            TestContext.WriteLine($"CURVE off {curve.Off * 1000:0.00} mm, turns at most {curve.Kink:0.00} degrees in a frame | LINE off {line.Off * 1000:0.00} mm, {line.Kink:0.00} degrees");
            Assert.That(curve.Off, Is.LessThan(line.Off / 5));
            Assert.That(curve.Kink, Is.LessThan(line.Kink / 3));
        }

        [Test]
        public void ACurveNeitherLeapsNorRunsAheadOfWhatIsKnown()
        {
            var track = new PoseTrack();
            for (int i = 0; i < 8; i++) track.Add(i * 66, new DrawnPose(i < 4 ? 0 : 50, 0, 0, 0));
            for (double t = 66; t < 460; t += 3) Assert.That(track.Along(t).X, Is.EqualTo(0).Or.EqualTo(50), $"at {t}");
            track = new PoseTrack();
            for (int i = 0; i < 8; i++) track.Add(i * 66, new DrawnPose(Math.Min(i, 4) * 0.08, 0, 0, 0));
            double last = 0;
            for (double t = 66; t < 460; t += 3) { double x = track.Along(t).X; Assert.That(x, Is.InRange(last - 0.004, 0.33)); last = x; }
        }

        [Test]
        public void ALeapIsNotDrawnAsAWalk()
        {
            var track = new PoseTrack();
            track.Add(0, new DrawnPose(0, 0, 0, 0));
            track.Add(100, new DrawnPose(50, 0, 0, 0));
            Assert.That(track.At(50).X, Is.EqualTo(0));
            Assert.That(track.At(100).X, Is.EqualTo(50));
        }
    }
}
