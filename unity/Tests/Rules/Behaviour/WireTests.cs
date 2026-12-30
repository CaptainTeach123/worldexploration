using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>Snapshots are sent as differences. What comes out at the other end has to be what went in.</summary>
    public sealed class WireTests
    {
        private static string Text(SnapshotMessage m)
        {
            // Things have no order, and the time of an act may be off by a little.
            var w = new JsonWriter();
            var same = new SnapshotMessage(m.Tick, m.TimeMs, m.Self, m.Entities.OrderBy(e => e.Id).Select(e => { e.AnimationTime = 0; return e; }).ToArray(), m.World, m.Quest, m.Party, m.Telegraphs);
            ServerMessageJson.Write(same, w);
            return w.ToString();
        }

        /// <summary>One end to the other. Snapshots that a slow line would have replaced are never packed.</summary>
        private sealed class Line
        {
            private readonly SnapshotPacker _packer = new SnapshotPacker();
            private readonly SnapshotUnpacker _unpacker = new SnapshotUnpacker();
            private readonly Random _random = new Random(4);
            public double Lost;
            public int Sent, Bytes, Largest;

            public void Carry(ServerMessage m)
            {
                if (m is not SnapshotMessage s || _random.NextDouble() < Lost) return;
                byte[] frame = _packer.Pack(s);
                Sent++; Bytes += frame.Length; Largest = Math.Max(Largest, frame.Length);
                SnapshotMessage back = _unpacker.Unpack(frame.Skip(4).ToArray());
                Assert.That(Text(back), Is.EqualTo(Text(s)));
                var acts = back.Entities.ToDictionary(e => e.Id, e => e.AnimationTime);
                foreach (EntityState e in s.Entities) Assert.That(acts[e.Id], Is.EqualTo(e.AnimationTime).Within(0.0601), e.Name);
            }
        }

        [TestCase(0.0)]
        [TestCase(0.6)]
        public void ATownAFightAndADeathArriveAsTheyWere(double lost)
        {
            GameServer s = World.Server(new DayCycle(3, 100, 3000), 5);
            Bot a = Bot.Join(s, "Ada “the” Łö", null, CallingId.Merchant), b = Bot.Join(s, "Bran", null, CallingId.Farmer);
            var line = new Line { Lost = lost };
            a.Arrived = line.Carry;
            var random = new Random(9);
            foreach (CreatureKind k in Names.Creatures.All) a.Dev($"trophy {k.Name()}");
            s.Run(20, () => { if (s.TickCount % 20 == 0) a.Move(random.NextDouble() - 0.5, random.NextDouble() - 0.5, (Buttons)random.Next(256)); });
            a.Dev("road", 1500); b.Dev("road", 1505); s.Run(2);
            a.Send(new LanternMessage()); b.Send(new CampMessage());
            a.Dev("summon saint", 0, 5);
            s.Run(25, () => { foreach (ServerPlayer p in s.Players) p.Health = Math.Max(p.Health, 60); });
            a.Dev("fall"); s.Run(20);
            Assert.That(line.Sent, Is.GreaterThan(lost > 0 ? 300 : 700));
        }

        [Test]
        public void WhoeverStandsInSilenceIsSentAlmostNothing()
        {
            GameServer s = World.Server(hunts: false);
            Bot a = Bot.Join(s, "Still");
            a.Dev("road", 1200); s.Run(3);
            var line = new Line();
            a.Arrived = line.Carry;
            s.Run(30);
            TestContext.WriteLine($"{line.Bytes / 30} B/s, the first and largest {line.Largest} B");
            Assert.That(line.Bytes / 30, Is.LessThan(900));
        }

        [Test]
        public void ABrokenSnapshotIsNoticed()
        {
            GameServer s = World.Server(hunts: false);
            Bot a = Bot.Join(s, "Broken");
            var frames = new List<byte[]>();
            var packer = new SnapshotPacker();
            a.Arrived = m => { if (m is SnapshotMessage snap) frames.Add(packer.Pack(snap).Skip(4).ToArray()); };
            s.Run(1);
            // One is missing: a second one cannot be the first.
            Assert.That(() => new SnapshotUnpacker().Unpack(frames[1]), Throws.InstanceOf<InvalidDataException>());
            var random = new Random(2);
            for (int i = 0; i < 400; i++)
            {
                byte[] bad = (byte[])frames[0].Clone();
                if (i % 2 == 0) Array.Resize(ref bad, random.Next(bad.Length)); else bad[random.Next(1, bad.Length)] ^= (byte)(1 << random.Next(8));
                try { new SnapshotUnpacker().Unpack(bad); } catch (InvalidDataException) { }
            }
        }
    }
}
