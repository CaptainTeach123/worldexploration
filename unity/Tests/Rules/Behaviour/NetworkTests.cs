using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Reflection;
using System.Threading;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>Playing over a real TCP connection on this machine, and saves on a real disk.</summary>
    public sealed class NetworkTests
    {
        /// <summary>Remembers what arrives from a server.</summary>
        private sealed class Guest : IDisposable
        {
            public readonly IServerLink Link;
            public readonly List<ServerMessage> Heard = new List<ServerMessage>();
            private long _sequence;

            public Guest(IServerLink link, string name, CallingId calling, string? token = null) { Link = link; link.Send(new JoinMessage(Protocol.Version, name, token, calling)); }

            public T? Last<T>() where T : ServerMessage => Heard.OfType<T>().LastOrDefault();
            public void Listen() { while (Link.TryReceive(out ServerMessage m)) Heard.Add(m); }
            public void Walk() => Link.Send(new InputMessage(new InputCommand(++_sequence, 0, -1, 3)));
            public void Dispose() => Link.Dispose();
        }

        private static void Until(Func<bool> done, string what, params Guest[] guests)
        {
            var clock = Stopwatch.StartNew();
            while (true)
            {
                foreach (Guest g in guests) g.Listen();
                if (done()) return;
                if (clock.Elapsed.TotalSeconds > 20) Assert.Fail($"waited in vain for {what}");
                Thread.Sleep(5);
            }
        }

        private static ServerLoop Host(GameServerOptions? game = null)
        {
            var loop = new ServerLoop(new ServerLoopOptions { Port = 0, Game = game ?? new GameServerOptions { AllowDevCommands = true } });
            Assert.That(loop.WaitUntilReady(TimeSpan.FromSeconds(30)));
            Assert.That(loop.Problem, Is.Null);
            return loop;
        }

        private static NetClient Connect(ServerLoop loop) => NetClient.ConnectAsync($"127.0.0.1:{loop.Port}").GetAwaiter().GetResult();

        [Test]
        public void FourPlayTogetherOneOnTheHostsOwnMachine()
        {
            using ServerLoop loop = Host();
            Guest[] all = { new Guest(loop.Join(), "Host", CallingId.Soldier), new Guest(Connect(loop), "Mara", CallingId.Merchant), new Guest(Connect(loop), "Fen", CallingId.Farmer), new Guest(Connect(loop), "Kit", CallingId.Cook) };
            Until(() => all.All(g => g.Last<SnapshotMessage>()?.Party.Count == 4), "a company of four", all);
            double z = all[1].Last<SnapshotMessage>()!.Self.Body.Z;
            Until(() => { foreach (Guest g in all) g.Walk(); Thread.Sleep(20); return all[1].Last<SnapshotMessage>()!.Self.Body.Z < z - 2; }, "somebody to walk", all);
            Assert.That(all[0].Last<SnapshotMessage>()!.Entities.Count(e => e.Kind == EntityKind.Player), Is.EqualTo(3));
            var fifth = new Guest(Connect(loop), "Late", CallingId.Cook);
            Until(() => fifth.Last<RefusedMessage>() != null, "a refusal", fifth);
            string token = all[2].Last<WelcomeMessage>()!.Token;
            int id = all[2].Last<WelcomeMessage>()!.Id;
            all[2].Dispose();
            var back = new Guest(Connect(loop), "Fen", CallingId.Cook, token);
            Until(() => back.Last<SnapshotMessage>() != null, "a return", back);
            Assert.That((back.Last<WelcomeMessage>()!.Id, back.Last<SnapshotMessage>()!.Self.Body.Calling), Is.EqualTo((id, CallingId.Farmer)));
            Assert.That(all[1].Link.IsOpen);
            foreach (Guest g in all) g.Dispose();
            back.Dispose(); fifth.Dispose();
        }

        [Test]
        public void TellsAGuestWhenTheHostHasGone()
        {
            ServerLoop loop = Host();
            var g = new Guest(Connect(loop), "G", CallingId.Cook);
            Until(() => g.Last<SnapshotMessage>() != null, "a snapshot", g);
            loop.Dispose();
            Until(() => !g.Link.IsOpen, "the end", g);
            Assert.That(g.Link.Problem, Is.Not.Null);
        }

        [Test]
        public void ThrowsOutWhoeverDoesNotSpeakTheLanguage()
        {
            using ServerLoop loop = Host();
            bool IsDropped(byte[] sent)
            {
                using var c = new TcpClient("127.0.0.1", loop.Port);
                NetworkStream stream = c.GetStream();
                stream.ReadTimeout = 8000;
                try { stream.Write(sent, 0, sent.Length); } catch (IOException) { return true; }
                try { return stream.Read(new byte[1], 0, 1) == 0; } catch (IOException e) { return e.InnerException is SocketException s && s.SocketErrorCode != SocketError.TimedOut; }
            }
            Assert.That(IsDropped(System.Text.Encoding.ASCII.GetBytes("GET / HTTP/1.1\r\n\r\n")), "a browser");
            Assert.That(IsDropped(new byte[] { 255, 255, 255, 127, 0 }), "a huge length");
            Assert.That(IsDropped(new byte[] { 0, 0, 0, 0 }), "no length");
            Assert.That(IsDropped(Enumerable.Repeat(Frames.Pack("{\"t\":\"nonsense\"}"), 25).SelectMany(f => f).ToArray()), "too much nonsense");
            var g = new Guest(Connect(loop), "Honest", CallingId.Cook);
            Until(() => g.Last<SnapshotMessage>() != null, "a snapshot after all that", g);
            g.Dispose();
        }

        [Test]
        public void SaysWhyNobodyAnswers()
        {
            Assert.That(() => NetClient.ConnectAsync("127.0.0.1:1").GetAwaiter().GetResult(), Throws.InstanceOf<IOException>().With.Message.Contains("No game"));
            Assert.That(() => NetClient.ConnectAsync("what is this").GetAwaiter().GetResult(), Throws.InstanceOf<IOException>().With.Message.Contains("address"));
            Assert.That(NetClient.TryParse(" example.org:99 ", out string host, out int port) && host == "example.org" && port == 99);
            Assert.That(NetClient.TryParse("fe80::1", out host, out port) && host == "fe80::1" && port == NetHost.DefaultPort);
        }

        [Test]
        public void NewSnapshotsTakeThePlaceOfOnesThatStillWait()
        {
            using var slow = new SlowStream();
            var box = new Outbox(slow, "test", () => { });
            box.Add(new byte[] { 1 }); Thread.Sleep(50);
            for (byte i = 10; i < 20; i++) { byte b = i; box.AddLate(() => new[] { b }); }
            box.Add(new byte[] { 2 });
            slow.Gate.Set(); box.Close(); Thread.Sleep(200);
            Assert.That(slow.Written, Is.EqualTo(new byte[] { 1, 19, 2 }));
        }

        private sealed class SlowStream : MemoryStream
        {
            public readonly ManualResetEventSlim Gate = new ManualResetEventSlim();
            public readonly List<byte> Written = new List<byte>();
            public override void Write(byte[] buffer, int offset, int count) { Gate.Wait(); lock (Written) Written.AddRange(buffer.Skip(offset).Take(count)); }
        }

        /// <summary>Everything that a server says in a fight, a shop and a death survives the way over the wire.</summary>
        [Test]
        public void EveryMessageReadsAsItWasWritten()
        {
            var seen = new HashSet<string>();
            var w = new JsonWriter();
            string Text(ServerMessage m) { w.Clear(); ServerMessageJson.Write(m, w); return w.ToString(); }
            void Check(ServerMessage m)
            {
                string text = Text(m);
                ServerMessage? read = ServerMessageReader.Read(text);
                Assert.That(read, Is.Not.Null, text);
                Assert.That(Text(read!), Is.EqualTo(text));
                seen.Add(m.GetType().Name);
                if (m is EventsMessage e) foreach (GameEvent g in e.Events) seen.Add(g.GetType().Name);
                if (m is SnapshotMessage { Telegraphs: { Count: > 0 } }) seen.Add("telegraph");
            }
            GameServer s = World.Server(new DayCycle(3, 100, 3000), 5);
            var link = new Relay(Check);
            ClientConnection c = s.Connect(link);
            void Say(ClientMessage m) => c.Receive(m);
            Say(new JoinMessage(Protocol.Version, "Ada “the” \\ Łö", null, CallingId.Merchant));
            void Dev(string command, double a = 0, double b = 0) => Say(new DevMessage(command, a, b));
            foreach (CreatureKind k in Names.Creatures.All) Dev($"trophy {k.Name()}");
            Dev("tp", World.Inn.X, World.Inn.Z); s.Run(0.5);
            Say(new InteractMessage(link.Snapshot!.Entities.First(e => e.Name == World.Bram).Id)); Say(new PingMessage(4.5)); s.Run(0.3);
            ClueSpot clue = World.Map.Clues[0];
            Dev("tp", clue.X, clue.Z); s.Run(0.7); Say(new InteractMessage(link.Snapshot!.Entities.First(e => e.Name == clue.Id).Id));
            Say(new UseMessage(ItemId.Bandage)); Dev("road", 1500); s.Run(3);
            s.Tell(new OmenEvent(CreatureKind.Hound, 1, "Words.", new GroundPoint(1, 2), link.Id), s.Players[0]);
            s.Tell(new CureEvent(CureKind.Herb, link.Id, 7), s.Players[0]);
            s.Tell(new PackEvent(PackDeed.Rush, 3, link.Id, 7, 1.5, -2), s.Players[0]);
            s.Tell(new FellEvent(9, link.Id, FiendKind.Murmur, true, HarmKind.Bolt), s.Players[0]);
            s.Tell(new TauntEvent(TauntMoment.Alone, 9, link.Id, 1, 2, 3), s.Players[0]);
            Dev("summon saint", 0, 5); s.BeastOf(CreatureKind.Saint).Manner = 2; s.Run(20, () => { if (s.Players.Count > 0 && s.Now < 20) s.Players[0].Health = 100; });
            Dev("fall"); s.Run(6);
            Say(new JoinMessage(1, "Old")); s.Run(0.1);
            Check(new WaitMessage("Wait."));
            Assert.That(link.Death, Is.Not.Null);
            var kinds = typeof(GameServer).Assembly.GetTypes().Where(t => !t.IsAbstract && (t.IsSubclassOf(typeof(ServerMessage)) || t.IsSubclassOf(typeof(GameEvent)))).Select(t => t.Name).Append("telegraph");
            Assert.That(kinds.Except(seen), Is.Empty, "every kind was tried");
        }

        private sealed class Relay : IClientLink
        {
            private readonly Action<ServerMessage> _check;
            public Relay(Action<ServerMessage> check) => _check = check;
            public SnapshotMessage? Snapshot { get; private set; }
            public DeathReport? Death { get; private set; }
            public int Id { get; private set; }
            public void Send(ServerMessage m) { _check(m); if (m is SnapshotMessage s) Snapshot = s; if (m is WelcomeMessage w) Id = w.Id; if (m is DeadMessage d) Death = d.Report; }
            public void Close() { }
        }

        [Test]
        public void KeepsSavesOnADisk()
        {
            string folder = Path.Combine(TestContext.CurrentContext.WorkDirectory, "saves-" + Guid.NewGuid());
            string token;
            using (var files = new FilePersistence(folder))
            {
                GameServer s = World.Server(persistence: files);
                Bot a = Bot.Join(s, "Disk", null, CallingId.Farmer);
                a.Dev("trophy warden"); a.Dev("give coin", 33); s.Run(0.2); s.SaveAll();
                token = a.Token;
                Assert.That(files.LoadCharacterAsync(token).Result!.Name, Is.EqualTo("Disk"), "even before it is written");
            }
            using (var files = new FilePersistence(folder))
            {
                GameServer s = World.Server(persistence: files);
                s.Restore(files.LoadWorld()!);
                Bot a = Bot.Connect(s);
                a.Send(new JoinMessage(Protocol.Version, "Disk", token));
                for (int i = 0; i < 200 && a.Id == 0; i++) { Thread.Sleep(5); s.Tick(); }
                s.Run(0.2);
                Assert.That(a.Self.Trophies.Single().Id, Is.EqualTo(TrophyId.WardenFarmer));
                Assert.That(files.Problem, Is.Null);
                Assert.That(() => files.SaveCharacter("../../etc", new CharacterSave()), Throws.ArgumentException);
            }
            File.WriteAllText(Path.Combine(folder, "world.json"), "{half");
            using (var files = new FilePersistence(folder))
            {
                Assert.That(files.LoadWorld(), Is.Null);
                Assert.That(File.Exists(Path.Combine(folder, "world.damaged.json")));
            }
            Directory.Delete(folder, true);
        }
    }
}
