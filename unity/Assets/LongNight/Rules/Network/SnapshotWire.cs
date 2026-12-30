#nullable enable
using System;
using System.Collections.Generic;
using System.IO;

namespace LongNight.Rules
{
    /// <summary>
    /// How snapshots travel. A line keeps its order and loses nothing, so each snapshot tells only what differs from the
    /// one sent before it. Both ends keep the last one in whole numbers and work out the same values from them.
    /// A packer and an unpacker belong to one connection. Whoever comes back gets new ones, and so a whole snapshot.
    /// </summary>
    internal static class SnapshotWire
    {
        /// <summary>The first byte of a packed snapshot. A message in JSON begins with a brace.</summary>
        public const byte Mark = 1;

        /// <summary>An act that runs on as expected is not sent. It may be off by this many milliseconds, a third of what a client would notice.</summary>
        public const long Drift = 60;

        /// <summary>What a snapshot holds besides the player's numbers and the things around.</summary>
        [Flags]
        public enum Part { None = 0, Numbers = 1, Traits = 2, World = 4, Belongings = 8, Quest = 16, Party = 32, Blows = 64 }

        [Flags]
        public enum Field
        {
            None = 0, X = 1, Z = 2, Yaw = 4, Y = 8, Time = 16, Speed = 32, Act = 64,
            Health = 128, Light = 256, Kind = 512, Name = 1024, Weapon = 2048, Look = 4096, Prop = 8192, Calling = 16384, Manner = 32768, Target = 65536, Bare = 131072, Aura = 262144, Ails = 524288, Gleam = 1048576, Tempo = 2097152, Reach = 4194304,
        }

        /// <summary>One thing in whole numbers: thousandths of a metre and of a radian, milliseconds, hundredths. Null is 0, and everything else one more than itself.</summary>
        public struct Thing
        {
            public long X, Y, Z, Yaw, Time, Speed, Health, Light, Weapon, Look, Calling, Manner, Target, Aura, Ails, Gleam, Tempo, Reach;
            public int Kind;
            public string? Act, Name, Prop;
            public bool Bare;
            /// <summary>The snapshot in which it was told of last.</summary>
            public long Seen;
        }

        /// <summary>One mark on the ground in whole numbers: hundredths of a metre and thousandths of a radian, as the server rounds them.</summary>
        public struct Blow
        {
            public long By, Move, X, Z, Yaw, At;
            public bool IsSet;
            /// <summary>Middles of what falls, to the last bit, because the server strikes exactly there. They never change.</summary>
            public GroundPoint[] Points;
            public long Seen;
        }

        [Flags]
        public enum BlowField { None = 0, New = 1, X = 2, Z = 4, Yaw = 8, At = 16, Set = 32 }

        /// <summary>No blow falls in more places than this.</summary>
        public const int MostPoints = 64;

        public static Blow Reduce(in TelegraphState t)
        {
            var points = new GroundPoint[t.Mark.Points.Count];
            for (int i = 0; i < points.Length; i++) points[i] = t.Mark.Points[i];
            return new Blow { By = t.By, Move = t.Move.Number, X = Whole(t.Mark.X, 100), Z = Whole(t.Mark.Z, 100), Yaw = Whole(t.Mark.Yaw, 1000), At = t.LandsAtMs, IsSet = t.IsSet, Points = points };
        }

        public static TelegraphState Restore(int id, in Blow b) => new TelegraphState(id, (int)b.By, Moves.All[(int)b.Move], new Mark(b.X / 100.0, b.Z / 100.0, b.Yaw / 1000.0, b.Points), b.At, b.IsSet);

        private static long Whole(double v, double parts) => (long)GameMath.RoundHalfUp(v * parts);
        private static long Maybe(double? v) => v == null ? 0 : Zigzag(Whole(v.Value, 100)) + 1;
        private static long Maybe(int? v) => v == null ? 0 : Zigzag(v.Value) + 1;
        private static long Zigzag(long v) => (v << 1) ^ (v >> 63);
        private static long Back(long v) => (v >> 1) ^ -(v & 1);
        private static double? Share(long v) => v == 0 ? (double?)null : Back(v - 1) / 100.0;
        private static int? Number(long v) => v == 0 ? (int?)null : (int)Back(v - 1);

        public static Thing Reduce(in EntityState e) => new Thing
        {
            X = Whole(e.X, 1000), Y = Whole(e.Y, 1000), Z = Whole(e.Z, 1000), Yaw = Whole(e.Yaw, 1000), Time = Whole(e.AnimationTime, 1000), Speed = Maybe(e.Speed), Health = Maybe(e.Health), Light = Maybe(e.Light),
            Weapon = Maybe((int?)e.Weapon), Look = Maybe(e.Look), Calling = Maybe((int?)e.Calling), Manner = Maybe(e.Manner), Target = Maybe(e.Target), Aura = Maybe((int?)e.Aura), Ails = (long)e.Ails, Gleam = e.Gleam, Tempo = Maybe(e.Tempo), Reach = Maybe(e.Reach), Kind = (int)e.Kind, Act = e.Animation, Name = e.Name, Prop = e.Prop, Bare = e.Bare,
        };

        public static EntityState Restore(int id, in Thing t) => new EntityState
        {
            Id = id, X = t.X / 1000.0, Y = t.Y / 1000.0, Z = t.Z / 1000.0, Yaw = t.Yaw / 1000.0, AnimationTime = t.Time / 1000.0, Speed = Share(t.Speed), Health = Share(t.Health), Light = Share(t.Light),
            Weapon = (WeaponId?)Number(t.Weapon), Look = Number(t.Look), Calling = (CallingId?)Number(t.Calling), Manner = Number(t.Manner), Target = Number(t.Target), Aura = (AuraKind?)Number(t.Aura), Ails = (Ail)t.Ails, Gleam = (int)t.Gleam, Tempo = Share(t.Tempo), Reach = Share(t.Reach), Kind = (EntityKind)t.Kind, Animation = t.Act ?? "", Name = t.Name, Prop = t.Prop, Bare = t.Bare,
        };

        /// <summary>The time of an act a moment later, if it only runs on at its tempo. A time of zero stands still.</summary>
        /// <param name="tempo">As in <see cref="Thing"/>.</param>
        public static long RunsTo(long time, long passed, long tempo) => time == 0 ? 0 : time + (tempo == 0 ? passed : passed * Back(tempo - 1) / 100);

        /// <summary>The player's own numbers, in the order in which they are sent. What is not there is not a number.</summary>
        public const int NumberCount = 35;

        public static void Read(SnapshotMessage m, double[] n)
        {
            SelfState s = m.Self; Body b = s.Body;
            n[0] = b.X; n[1] = b.Z; n[2] = b.Y; n[3] = b.VelocityX; n[4] = b.VelocityZ; n[5] = b.Yaw; n[6] = b.ActionTime; n[7] = b.VelocityY; n[8] = b.Stamina; n[9] = b.StaminaDelay;
            n[10] = b.DodgeX; n[11] = b.DodgeZ; n[12] = s.Health; n[13] = s.Oil; n[14] = s.Food; n[15] = s.Owed; n[16] = s.Mending; n[17] = s.Cooking ?? double.NaN; n[18] = s.TimeLeft ?? double.NaN; n[19] = m.World.Time;
            n[20] = s.Mana; n[21] = s.SpellWait; n[22] = s.AuraWait; n[23] = s.Answered;
            n[24] = b.Tempo; n[25] = s.MaxHealth; n[26] = s.Experience; n[27] = b.Hemmed;
            n[28] = b.Riposte; n[29] = b.HookX; n[30] = b.HookY; n[31] = b.HookZ; n[32] = b.HookYaw; n[33] = b.HookOut; n[34] = b.HookHolds;
        }

        public static Body BodyOf(double[] n, ulong traits, int held) => new Body
        {
            X = n[0], Z = n[1], Y = n[2], VelocityX = n[3], VelocityZ = n[4], Yaw = n[5], ActionTime = n[6], VelocityY = n[7], Stamina = n[8], StaminaDelay = n[9], DodgeX = n[10], DodgeZ = n[11],
            Action = (ActionId)(traits & 15), Weapon = (WeaponId)(traits >> 4 & 7), Calling = (CallingId)(traits >> 7 & 15), Boons = (Boons)(traits >> 22 & 255), Grounded = (traits >> 13 & 1) != 0, Hungry = (traits >> 14 & 1) != 0,
            Aura = (AuraKind)(traits >> 20 & 3), Tempo = n[24], Hemmed = n[27], Held = (Buttons)held,
            Riposte = n[28], HookX = n[29], HookY = n[30], HookZ = n[31], HookYaw = n[32], HookOut = n[33], HookHolds = (int)n[34],
        };

        /// <summary>Bit 12 is free.</summary>
        public static ulong TraitsOf(SelfState s)
        {
            Body b = s.Body;
            return (ulong)b.Action | (ulong)b.Weapon << 4 | (ulong)b.Calling << 7 | Bit(s.IsDim, 11) | Bit(b.Grounded, 13) | Bit(b.Hungry, 14) | Bit(s.LanternLit, 15) | Bit(s.IsSpared, 16) | Bit(s.IsOverlooked, 17) | Bit(s.IsUnderPact, 18) | Bit(s.IsResting, 19) | (ulong)b.Aura << 20 | (ulong)b.Boons << 22;
        }

        private static ulong Bit(bool b, int at) => b ? 1ul << at : 0;
    }

    /// <summary>Makes frames of snapshots for one client. Only the thread that sends to them may use it, in the order of sending.</summary>
    internal sealed class SnapshotPacker
    {
        private readonly ByteWriter _out = new ByteWriter(), _text = new ByteWriter();
        private readonly JsonWriter _json = new JsonWriter();
        private readonly Dictionary<int, SnapshotWire.Thing> _things = new Dictionary<int, SnapshotWire.Thing>();
        private readonly Dictionary<string, int> _words = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly List<int> _gone = new List<int>();
        private readonly double[] _numbers = new double[SnapshotWire.NumberCount], _now = new double[SnapshotWire.NumberCount];
        private readonly List<PartyMember> _party = new List<PartyMember>();
        private readonly Dictionary<int, SnapshotWire.Blow> _blows = new Dictionary<int, SnapshotWire.Blow>();
        private readonly ByteWriter _marks = new ByteWriter();
        private long _tick, _time, _acknowledged, _count, _id;
        private ulong _traits;
        private int _held;
        private WorldState _world;
        private string _belongings = "", _quest = "";

        public byte[] Pack(SnapshotMessage m)
        {
            _out.Clear(); _count++;
            long passed = m.TimeMs - _time;
            _out.Byte(SnapshotWire.Mark);
            _out.Signed(m.Tick - _tick); _out.Signed(passed); _out.Signed(m.Self.Acknowledged - _acknowledged);
            _tick = m.Tick; _time = m.TimeMs; _acknowledged = m.Self.Acknowledged;
            Changes(m);
            Things(m.Entities, passed);
            return _out.ToFrame();
        }

        private void Changes(SnapshotMessage m)
        {
            var parts = SnapshotWire.Part.None;
            SnapshotWire.Read(m, _now);
            ulong which = 0;
            for (int i = 0; i < _now.Length; i++) if (BitConverter.DoubleToInt64Bits(_now[i]) != BitConverter.DoubleToInt64Bits(_numbers[i])) which |= 1ul << i;
            if (which != 0) parts |= SnapshotWire.Part.Numbers;
            ulong traits = SnapshotWire.TraitsOf(m.Self);
            int held = (int)m.Self.Body.Held;
            if (traits != _traits || held != _held || m.Self.Id != _id) parts |= SnapshotWire.Part.Traits;
            WorldState w = m.World;
            if (w.Day != _world.Day || w.Weather != _world.Weather || w.Wetness != _world.Wetness || w.GateOpen != _world.GateOpen || w.Hush != _world.Hush) parts |= SnapshotWire.Part.World;
            _json.Clear(); _json.BeginObject(); ServerMessageJson.WriteBelongings(m.Self, _json); _json.EndObject();
            if (Differs(ref _belongings)) parts |= SnapshotWire.Part.Belongings;
            _json.Clear(); ServerMessageJson.Write(m.Quest, _json);
            if (Differs(ref _quest)) parts |= SnapshotWire.Part.Quest;
            if (HasPartyChanged(m.Party)) parts |= SnapshotWire.Part.Party;
            if (Blows(m.Telegraphs)) parts |= SnapshotWire.Part.Blows;

            _out.Number((ulong)parts);
            if (which != 0) { _out.Number(which); for (int i = 0; i < _now.Length; i++) if ((which >> i & 1) != 0) { _out.Exact(_now[i]); _numbers[i] = _now[i]; } }
            if ((parts & SnapshotWire.Part.Traits) != 0) { _out.Number(traits); _out.Number((ulong)held); _out.Number((ulong)m.Self.Id); _traits = traits; _held = held; _id = m.Self.Id; }
            if ((parts & SnapshotWire.Part.World) != 0) { _out.Signed(w.Day); _out.Byte((byte)w.Weather); _out.Exact(w.Wetness); _out.Byte((byte)(w.GateOpen ? 1 : 0)); _out.Exact(w.Hush); _world = w; }
            if ((parts & SnapshotWire.Part.Belongings) != 0) _out.Text(_belongings);
            if ((parts & SnapshotWire.Part.Quest) != 0) _out.Text(_quest);
            if ((parts & SnapshotWire.Part.Party) != 0) Party(m.Party);
            if ((parts & SnapshotWire.Part.Blows) != 0) _out.Append(_marks);
        }

        private bool Differs(ref string was) { string now = _json.ToString(); if (now == was) return false; was = now; return true; }

        // --- The company ---

        private static bool IsSame(in PartyMember a, in PartyMember b) => a.Id == b.Id && a.Name == b.Name && a.Calling == b.Calling && a.Health == b.Health && a.X == b.X && a.Z == b.Z && a.Down == b.Down && a.Closed == b.Closed && a.Chosen == b.Chosen;

        private bool HasPartyChanged(IReadOnlyList<PartyMember> now)
        {
            if (now.Count != _party.Count) return true;
            for (int i = 0; i < now.Count; i++) if (!IsSame(now[i], _party[i])) return true;
            return false;
        }

        private void Party(IReadOnlyList<PartyMember> now)
        {
            _party.Clear();
            _out.Number((ulong)now.Count);
            for (int i = 0; i < now.Count; i++)
            {
                PartyMember p = now[i];
                _out.Number((ulong)p.Id); Word(p.Name); _out.Byte((byte)((int)p.Calling | (p.Down ? 16 : 0) | (p.Closed ? 32 : 0) | (p.Chosen ? 64 : 0))); _out.Signed((long)GameMath.RoundHalfUp(p.Health * 100)); _out.Signed(p.X); _out.Signed(p.Z);
                _party.Add(p);
            }
        }

        // --- Marks on the ground ---

        /// <summary>
        /// Writes what differs beside the snapshot. False when nothing does. A mark that turns takes some five bytes. As
        /// text, a pack about to strike would have been the largest part of all that is sent.
        /// </summary>
        private bool Blows(IReadOnlyList<TelegraphState> now)
        {
            if (now.Count == 0 && _blows.Count == 0) return false;
            _marks.Clear();
            bool differs = false;
            for (int i = 0; i < now.Count; i++)
            {
                int id = now[i].Id;
                bool isKnown = _blows.TryGetValue(id, out SnapshotWire.Blow was);
                SnapshotWire.Blow b = SnapshotWire.Reduce(now[i]);
                b.Seen = _count;
                if (!isKnown) was.At = _time;
                SnapshotWire.BlowField f = (isKnown ? SnapshotWire.BlowField.None : SnapshotWire.BlowField.New) | (b.X != was.X ? SnapshotWire.BlowField.X : 0) | (b.Z != was.Z ? SnapshotWire.BlowField.Z : 0)
                    | (b.Yaw != was.Yaw ? SnapshotWire.BlowField.Yaw : 0) | (b.At != was.At ? SnapshotWire.BlowField.At : 0) | (b.IsSet != was.IsSet ? SnapshotWire.BlowField.Set : 0);
                _blows[id] = b;
                if (f == SnapshotWire.BlowField.None) continue;
                differs = true;
                _marks.Number((ulong)id); _marks.Number((ulong)f);
                if (!isKnown)
                {
                    _marks.Number((ulong)b.By); _marks.Number((ulong)b.Move); _marks.Number((ulong)b.Points.Length);
                    foreach (GroundPoint p in b.Points) { _marks.Exact(p.X); _marks.Exact(p.Z); }
                }
                if ((f & SnapshotWire.BlowField.X) != 0) _marks.Signed(b.X - was.X);
                if ((f & SnapshotWire.BlowField.Z) != 0) _marks.Signed(b.Z - was.Z);
                if ((f & SnapshotWire.BlowField.Yaw) != 0) _marks.Signed(b.Yaw - was.Yaw);
                if ((f & SnapshotWire.BlowField.At) != 0) _marks.Signed(b.At - was.At);
            }
            _marks.Number(0);
            _gone.Clear();
            foreach (KeyValuePair<int, SnapshotWire.Blow> b in _blows) if (b.Value.Seen != _count) _gone.Add(b.Key);
            _marks.Number((ulong)_gone.Count);
            foreach (int id in _gone) { _marks.Number((ulong)id); _blows.Remove(id); }
            return differs || _gone.Count > 0;
        }

        // --- Things ---

        private void Things(IReadOnlyList<EntityState> all, long passed)
        {
            for (int i = 0; i < all.Count; i++)
            {
                EntityState e = all[i];
                SnapshotWire.Thing now = SnapshotWire.Reduce(e);
                now.Seen = _count;
                bool isKnown = _things.TryGetValue(e.Id, out SnapshotWire.Thing was);
                long runs = SnapshotWire.RunsTo(was.Time, passed, was.Tempo);
                SnapshotWire.Field f = Compare(now, was);
                if (isKnown && (now.Time == 0) == (runs == 0) && Math.Abs(now.Time - runs) <= SnapshotWire.Drift && (f & SnapshotWire.Field.Act) == 0) now.Time = runs; else if (!isKnown || now.Time != runs) f |= SnapshotWire.Field.Time;
                if (f != 0 || !isKnown) Thing(e.Id, f, now, was);
                _things[e.Id] = now;
            }
            _out.Number(0);
            _gone.Clear();
            foreach (KeyValuePair<int, SnapshotWire.Thing> t in _things) if (t.Value.Seen != _count) _gone.Add(t.Key);
            _out.Number((ulong)_gone.Count);
            foreach (int id in _gone) { _out.Number((ulong)id); _things.Remove(id); }
        }

        private static SnapshotWire.Field Compare(in SnapshotWire.Thing a, in SnapshotWire.Thing b)
        {
            var f = SnapshotWire.Field.None;
            if (a.X != b.X) f |= SnapshotWire.Field.X;
            if (a.Y != b.Y) f |= SnapshotWire.Field.Y;
            if (a.Z != b.Z) f |= SnapshotWire.Field.Z;
            if (a.Yaw != b.Yaw) f |= SnapshotWire.Field.Yaw;
            if (a.Speed != b.Speed) f |= SnapshotWire.Field.Speed;
            if (a.Act != b.Act) f |= SnapshotWire.Field.Act;
            if (a.Health != b.Health) f |= SnapshotWire.Field.Health;
            if (a.Light != b.Light) f |= SnapshotWire.Field.Light;
            if (a.Kind != b.Kind) f |= SnapshotWire.Field.Kind;
            if (a.Name != b.Name) f |= SnapshotWire.Field.Name;
            if (a.Weapon != b.Weapon) f |= SnapshotWire.Field.Weapon;
            if (a.Look != b.Look) f |= SnapshotWire.Field.Look;
            if (a.Prop != b.Prop) f |= SnapshotWire.Field.Prop;
            if (a.Calling != b.Calling) f |= SnapshotWire.Field.Calling;
            if (a.Manner != b.Manner) f |= SnapshotWire.Field.Manner;
            if (a.Target != b.Target) f |= SnapshotWire.Field.Target;
            if (a.Aura != b.Aura) f |= SnapshotWire.Field.Aura;
            if (a.Bare != b.Bare) f |= SnapshotWire.Field.Bare;
            if (a.Ails != b.Ails) f |= SnapshotWire.Field.Ails;
            if (a.Gleam != b.Gleam) f |= SnapshotWire.Field.Gleam;
            if (a.Tempo != b.Tempo) f |= SnapshotWire.Field.Tempo;
            if (a.Reach != b.Reach) f |= SnapshotWire.Field.Reach;
            return f;
        }

        private void Thing(int id, SnapshotWire.Field f, in SnapshotWire.Thing now, in SnapshotWire.Thing was)
        {
            _out.Number((ulong)id); _out.Number((ulong)f);
            if ((f & SnapshotWire.Field.X) != 0) _out.Signed(now.X - was.X);
            if ((f & SnapshotWire.Field.Z) != 0) _out.Signed(now.Z - was.Z);
            if ((f & SnapshotWire.Field.Yaw) != 0) _out.Signed(now.Yaw - was.Yaw);
            if ((f & SnapshotWire.Field.Y) != 0) _out.Signed(now.Y - was.Y);
            if ((f & SnapshotWire.Field.Time) != 0) _out.Signed(now.Time);
            if ((f & SnapshotWire.Field.Speed) != 0) _out.Number((ulong)now.Speed);
            if ((f & SnapshotWire.Field.Act) != 0) Word(now.Act);
            if ((f & SnapshotWire.Field.Health) != 0) _out.Number((ulong)now.Health);
            if ((f & SnapshotWire.Field.Light) != 0) _out.Number((ulong)now.Light);
            if ((f & SnapshotWire.Field.Kind) != 0) _out.Number((ulong)now.Kind);
            if ((f & SnapshotWire.Field.Name) != 0) Word(now.Name);
            if ((f & SnapshotWire.Field.Weapon) != 0) _out.Number((ulong)now.Weapon);
            if ((f & SnapshotWire.Field.Look) != 0) _out.Number((ulong)now.Look);
            if ((f & SnapshotWire.Field.Prop) != 0) Word(now.Prop);
            if ((f & SnapshotWire.Field.Calling) != 0) _out.Number((ulong)now.Calling);
            if ((f & SnapshotWire.Field.Manner) != 0) _out.Number((ulong)now.Manner);
            if ((f & SnapshotWire.Field.Target) != 0) _out.Number((ulong)now.Target);
            if ((f & SnapshotWire.Field.Aura) != 0) _out.Number((ulong)now.Aura);
            if ((f & SnapshotWire.Field.Ails) != 0) _out.Number((ulong)now.Ails);
            if ((f & SnapshotWire.Field.Gleam) != 0) _out.Number((ulong)now.Gleam);
            if ((f & SnapshotWire.Field.Tempo) != 0) _out.Number((ulong)now.Tempo);
            if ((f & SnapshotWire.Field.Reach) != 0) _out.Number((ulong)now.Reach);
        }

        /// <summary>Each word is written out once and afterwards called by its number. 0 is none.</summary>
        private void Word(string? word)
        {
            if (word == null) { _out.Number(0); return; }
            if (_words.TryGetValue(word, out int known)) { _out.Number((ulong)known); return; }
            _words[word] = _words.Count + 1;
            _out.Number((ulong)_words.Count); _out.Text(word);
        }
    }

    /// <summary>Puts snapshots together again on the side of the client.</summary>
    internal sealed class SnapshotUnpacker
    {
        private readonly Dictionary<int, SnapshotWire.Thing> _things = new Dictionary<int, SnapshotWire.Thing>();
        private readonly List<int> _ids = new List<int>();
        private readonly List<string> _words = new List<string>();
        private readonly double[] _numbers = new double[SnapshotWire.NumberCount];
        private long _tick, _time, _acknowledged;
        private ulong _traits;
        private int _held, _id;
        private WorldState _world;
        private JsonValue? _belongings;
        private QuestState _quest;
        private PartyMember[] _party = Array.Empty<PartyMember>();
        private readonly Dictionary<int, SnapshotWire.Blow> _marks = new Dictionary<int, SnapshotWire.Blow>();
        /// <summary>Their ids in the order in which they were announced.</summary>
        private readonly List<int> _marked = new List<int>();
        private TelegraphState[] _blows = Array.Empty<TelegraphState>();
        private SelfState? _kept;

        /// <exception cref="InvalidDataException">This is not a snapshot, or not the one that follows the last.</exception>
        public SnapshotMessage Unpack(byte[] bytes)
        {
            var r = new ByteReader(bytes);
            if (r.Byte() != SnapshotWire.Mark) throw new InvalidDataException("This is not a snapshot.");
            _tick += r.Signed();
            long passed = r.Signed();
            _time += passed; _acknowledged += r.Signed();
            Changes(ref r);
            Things(ref r, passed);
            if (!r.IsAtEnd || _kept == null) throw new InvalidDataException("A snapshot does not fit the last one.");
            return new SnapshotMessage(_tick, _time, Self(_kept), Entities(), new WorldState(_numbers[19], _world.Day, _world.Weather, _world.Wetness, _world.GateOpen, _world.Hush), _quest, _party, _blows);
        }

        private void Changes(ref ByteReader r)
        {
            var parts = (SnapshotWire.Part)r.Number();
            if ((parts & SnapshotWire.Part.Numbers) != 0) { ulong which = r.Number(); for (int i = 0; i < _numbers.Length; i++) if ((which >> i & 1) != 0) _numbers[i] = r.Exact(); }
            if ((parts & SnapshotWire.Part.Traits) != 0) { _traits = r.Number(); _held = (int)r.Number(); _id = (int)r.Number(); }
            if ((parts & SnapshotWire.Part.World) != 0) { int day = (int)r.Signed(); var weather = (Weather)r.Byte(); double wet = r.Exact(); bool gate = r.Byte() != 0; _world = new WorldState(0, day, weather, wet, gate, r.Exact()); }
            if ((parts & SnapshotWire.Part.Belongings) != 0) { _belongings = Json(r.Text()); _kept = null; }
            if (_kept == null && _belongings != null) _kept = ServerMessageReader.ReadBelongings(_belongings, 0, 0, new Body());
            if ((parts & SnapshotWire.Part.Quest) != 0) _quest = ServerMessageReader.ReadQuest(Json(r.Text()));
            if ((parts & SnapshotWire.Part.Party) != 0)
            {
                ulong count = r.Number();
                if (count > 64) throw new InvalidDataException("A company is too large.");
                // The last message may still be in use, so a new list is made.
                _party = new PartyMember[count];
                for (int i = 0; i < _party.Length; i++)
                {
                    int id = (int)r.Number(); string name = Word(ref r) ?? ""; byte what = r.Byte(); double health = r.Signed() / 100.0; int x = (int)r.Signed();
                    _party[i] = new PartyMember(id, name, (CallingId)(what & 15), health, x, (int)r.Signed(), (what & 16) != 0, (what & 32) != 0, (what & 64) != 0);
                }
            }
            if ((parts & SnapshotWire.Part.Blows) != 0) Blows(ref r);
        }

        private void Blows(ref ByteReader r)
        {
            for (int id = (int)r.Number(); id != 0; id = (int)r.Number())
            {
                bool isKnown = _marks.TryGetValue(id, out SnapshotWire.Blow b);
                var f = (SnapshotWire.BlowField)r.Number();
                if (isKnown == ((f & SnapshotWire.BlowField.New) != 0)) throw new InvalidDataException("A mark does not fit the last ones.");
                if (!isKnown)
                {
                    b.At = _time; b.By = (long)r.Number();
                    ulong move = r.Number(), points = r.Number();
                    if (move >= (ulong)Moves.All.Count || points > SnapshotWire.MostPoints) throw new InvalidDataException("A mark cannot be read.");
                    b.Move = (long)move; b.Points = new GroundPoint[points];
                    for (int i = 0; i < b.Points.Length; i++) { double x = r.Exact(); b.Points[i] = new GroundPoint(x, r.Exact()); }
                    _marked.Add(id);
                }
                if ((f & SnapshotWire.BlowField.X) != 0) b.X += r.Signed();
                if ((f & SnapshotWire.BlowField.Z) != 0) b.Z += r.Signed();
                if ((f & SnapshotWire.BlowField.Yaw) != 0) b.Yaw += r.Signed();
                if ((f & SnapshotWire.BlowField.At) != 0) b.At += r.Signed();
                if ((f & SnapshotWire.BlowField.Set) != 0) b.IsSet = !b.IsSet;
                _marks[id] = b;
            }
            for (ulong left = r.Number(); left > 0; left--) { int id = (int)r.Number(); if (!_marks.Remove(id)) throw new InvalidDataException("An unknown mark has gone."); _marked.Remove(id); }
            // The last message may still be in use, so a new list is made.
            _blows = new TelegraphState[_marked.Count];
            for (int i = 0; i < _blows.Length; i++) _blows[i] = SnapshotWire.Restore(_marked[i], _marks[_marked[i]]);
        }

        private static JsonValue Json(string text) => JsonValue.Parse(text) ?? throw new InvalidDataException("Part of a snapshot cannot be read.");

        private SelfState Self(SelfState kept) => new SelfState(_id, _acknowledged, SnapshotWire.BodyOf(_numbers, _traits, _held), kept.Weapons, kept.Pack)
        {
            Health = _numbers[12], Oil = _numbers[13], Food = _numbers[14], Owed = _numbers[15], Mending = _numbers[16], Cooking = Maybe(_numbers[17]), TimeLeft = Maybe(_numbers[18]),
            Mana = _numbers[20], SpellWait = _numbers[21], AuraWait = _numbers[22], Answered = (int)_numbers[23], MaxHealth = _numbers[25], Experience = (int)_numbers[26],
            LanternLit = Has(15), IsDim = Has(11), IsSpared = Has(16), IsOverlooked = Has(17), IsUnderPact = Has(18), IsResting = Has(19), Sated = kept.Sated, Trophies = kept.Trophies, Worn = kept.Worn, Rites = kept.Rites, Tracks = kept.Tracks,
        };

        private bool Has(int bit) => (_traits >> bit & 1) != 0;
        private static double? Maybe(double v) => double.IsNaN(v) ? (double?)null : v;

        // --- Things ---

        private void Things(ref ByteReader r, long passed)
        {
            // Acts run on by themselves.
            foreach (int id in _ids) { SnapshotWire.Thing t = _things[id]; t.Time = SnapshotWire.RunsTo(t.Time, passed, t.Tempo); _things[id] = t; }
            for (int id = (int)r.Number(); id != 0; id = (int)r.Number())
            {
                if (!_things.TryGetValue(id, out SnapshotWire.Thing t)) _ids.Add(id);
                var f = (SnapshotWire.Field)r.Number();
                if ((f & SnapshotWire.Field.X) != 0) t.X += r.Signed();
                if ((f & SnapshotWire.Field.Z) != 0) t.Z += r.Signed();
                if ((f & SnapshotWire.Field.Yaw) != 0) t.Yaw += r.Signed();
                if ((f & SnapshotWire.Field.Y) != 0) t.Y += r.Signed();
                if ((f & SnapshotWire.Field.Time) != 0) t.Time = r.Signed();
                if ((f & SnapshotWire.Field.Speed) != 0) t.Speed = (long)r.Number();
                if ((f & SnapshotWire.Field.Act) != 0) t.Act = Word(ref r);
                if ((f & SnapshotWire.Field.Health) != 0) t.Health = (long)r.Number();
                if ((f & SnapshotWire.Field.Light) != 0) t.Light = (long)r.Number();
                if ((f & SnapshotWire.Field.Kind) != 0) t.Kind = (int)r.Number();
                if ((f & SnapshotWire.Field.Name) != 0) t.Name = Word(ref r);
                if ((f & SnapshotWire.Field.Weapon) != 0) t.Weapon = (long)r.Number();
                if ((f & SnapshotWire.Field.Look) != 0) t.Look = (long)r.Number();
                if ((f & SnapshotWire.Field.Prop) != 0) t.Prop = Word(ref r);
                if ((f & SnapshotWire.Field.Calling) != 0) t.Calling = (long)r.Number();
                if ((f & SnapshotWire.Field.Manner) != 0) t.Manner = (long)r.Number();
                if ((f & SnapshotWire.Field.Target) != 0) t.Target = (long)r.Number();
                if ((f & SnapshotWire.Field.Aura) != 0) t.Aura = (long)r.Number();
                if ((f & SnapshotWire.Field.Bare) != 0) t.Bare = !t.Bare;
                if ((f & SnapshotWire.Field.Ails) != 0) t.Ails = (long)r.Number();
                if ((f & SnapshotWire.Field.Gleam) != 0) t.Gleam = (long)r.Number();
                if ((f & SnapshotWire.Field.Tempo) != 0) t.Tempo = (long)r.Number();
                if ((f & SnapshotWire.Field.Reach) != 0) t.Reach = (long)r.Number();
                _things[id] = t;
            }
            for (ulong left = r.Number(); left > 0; left--) { int id = (int)r.Number(); if (!_things.Remove(id)) throw new InvalidDataException("Something unknown has gone."); _ids.Remove(id); }
        }

        private EntityState[] Entities()
        {
            var all = new EntityState[_ids.Count];
            for (int i = 0; i < all.Length; i++) all[i] = SnapshotWire.Restore(_ids[i], _things[_ids[i]]);
            return all;
        }

        private string? Word(ref ByteReader r)
        {
            ulong n = r.Number();
            if (n == 0) return null;
            if (n == (ulong)_words.Count + 1) _words.Add(r.Text());
            if (n > (ulong)_words.Count) throw new InvalidDataException("A word is not known.");
            return _words[(int)n - 1];
        }
    }
}
