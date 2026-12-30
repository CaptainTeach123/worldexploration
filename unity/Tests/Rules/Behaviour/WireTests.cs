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

        /// <summary>Everything that has a place on the line and is still empty in play.</summary>
        [Test]
        public void WhatIsStillEmptyArrivesAsWell()
        {
            GameServer s = World.Server(hunts: false);
            Bot a = Bot.Join(s, "A", null, CallingId.Professor);
            a.Dev("road", 1200); s.Run(0.5);
            var line = new Line();
            SnapshotMessage last = a.Snapshot;
            var random = new Random(8);
            for (int n = 0; n < 200; n++)
            {
                Body b = last.Self.Body.Copy();
                b.Boons = (Boons)random.Next(256); b.Aura = (AuraKind)random.Next(3); b.Tempo = 1 + random.Next(46) / 100.0; b.Hemmed = random.NextDouble(); b.Grounded = random.Next(2) == 0; b.Hungry = random.Next(2) == 0;
                var self = new SelfState(last.Self.Id, n, b, last.Self.Weapons, last.Self.Pack) { MaxHealth = 80 + random.Next(23), Experience = random.Next(4000), IsResting = random.Next(2) == 0, IsDim = random.Next(2) == 0 };
                var things = new List<EntityState>();
                foreach (EntityKind k in new[] { EntityKind.Ribling, EntityKind.Snuffer, EntityKind.Gleaner, EntityKind.Reeve, EntityKind.Sexton, EntityKind.Find, EntityKind.Murmur, EntityKind.Player })
                    if (random.Next(6) > 0) things.Add(new EntityState { Id = 100 + (int)k, Kind = k, Animation = "light1", AnimationTime = 0.4, Ails = (Ail)random.Next(256), Gleam = random.Next(1 << 14), Tempo = random.Next(2) == 0 ? (double?)null : 1.25, Reach = random.Next(2) == 0 ? (double?)null : 7 });
                PartyMember[] party = { new PartyMember(1, "A", CallingId.Professor, 1, 0, 0, random.Next(2) == 0, random.Next(2) == 0, random.Next(2) == 0) };
                line.Carry(new SnapshotMessage(n, n * 66, self, things, last.World, last.Quest, party, Array.Empty<TelegraphState>()));
            }
            Assert.That(line.Sent, Is.EqualTo(200));
        }

        /// <summary>An act with a tempo of its own runs on at it, or it would be sent again and again.</summary>
        [Test]
        public void AFastActRunsOnByItself()
        {
            Assert.That((SnapshotWire.RunsTo(0, 66, 0), SnapshotWire.RunsTo(100, 66, 0)), Is.EqualTo((0L, 166L)));
            SnapshotWire.Thing t = SnapshotWire.Reduce(new EntityState { Animation = "light1", AnimationTime = 0.1, Tempo = 1.25 });
            Assert.That(SnapshotWire.RunsTo(t.Time, 80, t.Tempo), Is.EqualTo(200));
        }

        /// <summary>Marks turn until they are set. As text nine of them took 13 KB a second.</summary>
        [Test]
        public void ManyMarksCostLittle()
        {
            GameServer s = World.Server(hunts: false);
            Bot a = Bot.Join(s, "A");
            SnapshotMessage last = a.Snapshot;
            var line = new Line();
            GroundPoint[] points = { new GroundPoint(1 / 3.0, -2 / 7.0), new GroundPoint(4, 5) };
            var marks = new List<(int Id, int Began)>();
            int announced = 0;
            for (int n = 0; n < 300; n++)
            {
                // Each stands for a second and a half and turns for the first second. Nine of them at any time.
                marks.RemoveAll(m => n - m.Began >= 22);
                if (marks.Count < 9 && (n % 2 == 0 || n > 60)) marks.Add((++announced, n));
                TelegraphState[] told = marks.Select(m => new TelegraphState(m.Id, 50 + m.Id % 9, Moves.All[m.Id * 7 % Moves.All.Count],
                    new Mark(GameMath.RoundTo(m.Id * 1.25), GameMath.RoundTo(-m.Id * 3.17), GameMath.RoundTo(m.Id + Math.Min(n - m.Began, 14) * 0.031, 1000), m.Id % 4 == 0 ? points : null), m.Began * 66 + 1450, n - m.Began > 14)).ToArray();
                line.Carry(new SnapshotMessage(n, n * 66, last.Self, Array.Empty<EntityState>(), last.World, last.Quest, last.Party, told));
            }
            Assert.That(announced, Is.GreaterThan(80));
            TestContext.WriteLine($"{line.Bytes * 15 / 300} B/s for nine marks");
            Assert.That(line.Bytes * 15 / 300, Is.LessThan(1500));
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
