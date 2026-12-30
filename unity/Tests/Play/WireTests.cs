using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using LongNight.Rules;
using LongNight.Session;
using NUnit.Framework;

namespace LongNight.Play.Tests
{
    public class WireTests
    {
        [TestCase(0.0), TestCase(-0.0), TestCase(0.07), TestCase(-1234.567), TestCase(1e300), TestCase(double.NaN), TestCase(1 / 3.0), TestCase(29.83)]
        public void NumbersArriveExactly(double v)
        {
            var w = new WireWriter();
            w.Number(v);
            Assert.That(BitConverter.DoubleToInt64Bits(new WireReader(w.Written).Number()), Is.EqualTo(BitConverter.DoubleToInt64Bits(v)));
        }

        private sealed class Tap : IClientLink
        {
            public readonly List<ServerMessage> Messages = new List<ServerMessage>();
            public void Send(ServerMessage message) => Messages.Add(message);
            public void Close() { }
        }

        [Test]
        public void EverythingAServerSaysCanBeReadAgain()
        {
            GameServer server = Worlds.Server();
            var tap = new Tap();
            ClientConnection c = server.Connect(tap);
            c.Receive(new JoinMessage(Protocol.Version, "Mara", null, CallingId.Merchant));
            server.Tick();
            c.Receive(new DevMessage("time", 0.75));
            c.Receive(new PingMessage(1.25));
            for (int i = 0; i < 1500; i++)
            {
                if (i == 60) foreach (Townsperson n in server.Townspeople.Where(n => n.Info.Shop != null).Take(1)) { c.Receive(new DevMessage("tp", n.X + 1, n.Z)); server.Tick(); c.Receive(new InteractMessage(n.Id)); }
                server.Tick();
            }
            Assert.That(tap.Messages.Select(m => m.GetType()).Distinct().Count(), Is.GreaterThanOrEqualTo(4));
            var first = new WireWriter(); var again = new WireWriter();
            long bytes = 0; int snapshots = 0;
            foreach (ServerMessage m in tap.Messages)
            {
                first.Clear(); again.Clear();
                MessageCodec.Write(m, first);
                MessageCodec.Write(MessageCodec.ReadServer(first.Written), again);
                Assert.That(again.Written.SequenceEqual(first.Written), m.GetType().Name);
                if (m is SnapshotMessage) { bytes += first.Length; snapshots++; }
            }
            TestContext.WriteLine($"{bytes / snapshots} bytes for each snapshot");
            Assert.That(bytes / snapshots, Is.LessThan(6000));
        }

        [Test]
        public void NonsenseIsRefusedAndNothingElse()
        {
            var random = new Random(2);
            var w = new WireWriter();
            MessageCodec.Write(new InputMessage(new InputCommand(1, 0.5, 0.25, 1, Buttons.Light)), w);
            byte[] good = w.ToArray();
            for (int i = 0; i < 20000; i++)
            {
                byte[] bad;
                if (i % 2 == 0) { bad = new byte[random.Next(1, 60)]; random.NextBytes(bad); }
                else { bad = (byte[])good.Clone(); bad[random.Next(bad.Length)] = (byte)random.Next(256); }
                try { MessageCodec.ReadClient(bad); }
                catch (InvalidDataException) { }
            }
        }

        [Test]
        public void ACompanyMeetsOverTheNetwork()
        {
            string folder = Worlds.Folder();
            using var thread = new ServerThread(() => Worlds.Server(new FileSaves(folder)));
            using var door = new OpenDoor(thread, 0);
            Assert.That(SpinWait.SpinUntil(() => thread.IsReady, 30000));

            var map = new WorldMap();
            using var host = new ClientSession(new LocalLink(thread), map, new PlainPhysics(map));
            var map2 = new WorldMap();
            RemoteLink link = RemoteLink.ConnectAsync(new ServerAddress("127.0.0.1", door.Port)).GetAwaiter().GetResult();
            using var guest = new ClientSession(link, map2, new PlainPhysics(map2));
            string token = "";
            guest.Joined += t => token = t;
            host.Join("Mara", null, CallingId.Soldier);
            guest.Join("Osric", null, CallingId.Cook);
            guest.Controls = () => new Intent { MoveZ = -1 };
            var clock = System.Diagnostics.Stopwatch.StartNew();
            double last = 0, start = double.NaN;
            while (clock.Elapsed.TotalSeconds < 4)
            {
                double now = clock.Elapsed.TotalSeconds;
                host.Update(now + 1, now - last); guest.Update(now + 1, now - last);
                last = now;
                if (double.IsNaN(start) && guest.Body != null) start = guest.Body.Z;
                Thread.Sleep(8);
            }
            Assert.That(token, Has.Length.EqualTo(36));
            Assert.That(guest.Snapshot!.Party, Has.Count.EqualTo(2));
            Assert.That(host.Remotes.Values.Any(r => r.State.Name == "Osric"));
            Assert.That(start - guest.Body!.Z, Is.GreaterThan(5), "The guest should have walked north.");
            Assert.That(guest.Prediction!.Error, Is.LessThan(0.5));
            Assert.That(guest.Ping, Is.LessThan(150));

            string? ended = null;
            guest.Closed += why => ended = why;
            door.Dispose();
            Assert.That(SpinWait.SpinUntil(() => { guest.Update(clock.Elapsed.TotalSeconds + 1, 0.01); return ended != null; }, 3000));
        }

        [Test]
        public void SomethingElseBehindThePortIsNotAServer()
        {
            var other = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
            other.Start();
            int port = ((System.Net.IPEndPoint)other.LocalEndpoint).Port;
            var answer = new Thread(() => { using System.Net.Sockets.TcpClient c = other.AcceptTcpClient(); byte[] b = System.Text.Encoding.ASCII.GetBytes("HTTP/1.1 400 Bad Request\r\n\r\n"); c.GetStream().Write(b, 0, b.Length); Thread.Sleep(500); });
            answer.Start();
            RemoteLink link = RemoteLink.ConnectAsync(new ServerAddress("127.0.0.1", port)).GetAwaiter().GetResult();
            Assert.That(SpinWait.SpinUntil(() => link.Ended != null, 3000));
            Assert.That(link.Ended, Does.Contain("does not answer"));
            answer.Join(); other.Stop();
        }

        [TestCase("192.168.0.5", "192.168.0.5", 8787), TestCase(" example.org:9000 ", "example.org", 9000), TestCase("ws://localhost:8787/", "localhost", 8787), TestCase("::1", "::1", 8787), TestCase("[::1]:99", "::1", 99)]
        public void AddressesAreUnderstood(string text, string host, int port)
        {
            Assert.That(ServerAddress.TryParse(text, out ServerAddress a));
            Assert.That((a.Host, a.Port), Is.EqualTo((host, port)));
        }

        [TestCase(""), TestCase("two words"), TestCase("host:0"), TestCase("host:x"), TestCase("[::1")]
        public void BadAddressesAreRefused(string text) => Assert.That(ServerAddress.TryParse(text, out _), Is.False);
    }
}
