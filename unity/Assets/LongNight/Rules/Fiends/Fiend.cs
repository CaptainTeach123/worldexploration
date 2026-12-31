#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>How a demon goes where its pack sends it.</summary>
    internal enum Gait
    {
        /// <summary>Stands and looks.</summary>
        Hold,
        /// <summary>Slowly, while it is not looked at.</summary>
        Creep,
        /// <summary>Stands for a while, is suddenly nearer, and stands again.</summary>
        Burst,
        /// <summary>Beside somebody who walks, as fast as they do. It stops when they stop, one step late.</summary>
        Follow,
        Run,
        /// <summary>Shoulder to shoulder against somebody, to walk them where the pack wants them.</summary>
        Press,
        /// <summary>In to strike.</summary>
        Strike,
    }

    /// <summary>What the pack wants of one of its members until it thinks again.</summary>
    internal struct Order
    {
        public Gait Gait;
        /// <summary>Whom it is about, or 0. A press and a strike go to them, and everything else to the place.</summary>
        public int Prey;
        public double X, Z;
        /// <summary>For a press and for whoever circles: the side of them on which it stands, as a yaw, and how far away.</summary>
        public double Side, Away;
    }

    /// <summary>
    /// One demon: its body and the rules of that body. Where it goes and whom it hunts is thought by its
    /// <see cref="Rules.Pack"/>. The names of its animations go to the clients as they are.
    /// </summary>
    internal sealed partial class Fiend : IFoe
    {
        public enum State { Free, Act, Stumble, Reel, Thrown, Out, Burn }

        /// <summary>Ways to slide around an obstacle, tried in this order.</summary>
        private static readonly double[] Detours = { 0.6, -0.6, 1.2, -1.2, 1.9, -1.9 };

        /// <summary>Of its full health: a single blow that throws it off its feet.</summary>
        private const double HeavyShare = 0.34;
        /// <summary>From this weight on a blow is a heavy one: every heavy stroke and every quarrel, and no light stroke.</summary>
        private const double HeavyStagger = 0.65;
        /// <summary>Seconds in which a small one, and a leader, cannot be robbed of another blow.</summary>
        internal const double SmallRest = 4, LeaderRest = 12;
        private const double ReelTime = 0.5, ThrownTime = 1.05, PersonThrownTime = 1.45, LeaderReel = 2, LeaderProof = 6;
        /// <summary>A shade is gone for so long, and shows itself again no nearer than this to anybody.</summary>
        internal const double OutTime = 0.55, OutClear = 3, OutFar = 3;
        /// <summary>From sunrise until nothing is left of it, and how much later the last of them begin to burn.</summary>
        internal const double BurnTime = 1.6, LeaderBurn = 2.6, BurnSpread = 0.9;
        /// <summary>For this share of a throw it lies on the ground, or is on its way there. It cannot be thrown again before it gets up.</summary>
        private const double LiesFor = 0.8;
        /// <summary>How quickly a throw spends itself.</summary>
        private const double Slide = 7;
        /// <summary>
        /// After a blow it is spent: it stands with its head hanging, and then drags itself along, and leans on nobody. This is
        /// when it is struck back. Seconds, multiplied by the pause of the depth, the share of them that it stands, and its pace.
        /// </summary>
        private const double SpentTime = 1.5, LeaderSpentTime = 1.1, SpentStands = 0.6, SpentPace = 0.6;

        private readonly double[] _readyAt;
        private readonly List<GroundPoint> _path = new List<GroundPoint>();
        private readonly Func<double, double, bool> _isBlocked;
        private Ails _ails;
        private int _pathAt;
        private double _stuck, _nextSearch, _pushX, _pushZ, _wasX, _wasZ, _until, _loss, _shaken, _proofUntil, _burstEnds, _wrongUntil, _wrongSide;
        private bool _isBursting;

        public Fiend(int id, FiendKind kind, int look, Pack pack, GameServer world)
        {
            Id = id; Nature = FiendNature.Of(kind); Look = look; Pack = pack; World = world;
            _readyAt = new double[FiendMoves.Of(kind).Count];
            _isBlocked = (x, z) => !CanStand(x, z);
        }

        public int Id { get; }
        public FiendNature Nature { get; }
        public FiendKind Kind => Nature.Kind;
        /// <summary>Picks a tint and a size, 0 to 2.</summary>
        public int Look { get; }
        public Pack Pack { get; }
        private GameServer World { get; }

        public double X { get; private set; }
        public double Y { get; private set; }
        public double Z { get; private set; }
        public double Yaw { get; private set; }
        public double VelocityX { get; private set; }
        public double VelocityZ { get; private set; }
        public double Speed => StableMath.Hypot(VelocityX, VelocityZ);
        public double Health { get; private set; }
        public double FullHealth { get; private set; }
        public State Now { get; private set; }
        public string Animation { get; private set; } = "still";
        public double AnimationStart { get; private set; }
        public Order Order;

        public Move? Move { get; private set; }
        public Telegraph? Blow { get; private set; }
        private double _clock;
        private double _spentAt, _spentUntil;
        /// <summary>It has struck a moment ago and has not come to itself again.</summary>
        public bool IsSpent => Now == State.Free && World.Now < _spentUntil;
        /// <summary>No new blow before then.</summary>
        public double RestsUntil { get; set; }
        /// <summary>Somebody looks at it, and it can still bear to stand still. See <see cref="LookBack"/>.</summary>
        public bool IsWatched { get; private set; }
        /// <summary>Seconds of standing still that it has used up.</summary>
        public double Stood { get; private set; }
        /// <summary>It leans on somebody at this moment.</summary>
        public bool Presses { get; private set; }
        public bool IsGone { get; private set; }
        /// <summary>For the mind alone: it has its order for this thought.</summary>
        public bool IsSent { get; set; }
        public double BurnsAt { get; private set; }
        /// <summary>Since when it can lose another blow. See <see cref="SmallRest"/>.</summary>
        public double LostUntil { get; private set; }

        FoeRank IFoe.Rank => Nature.Rank;
        double IFoe.Radius => Nature.Radius;
        double IFoe.Height => Nature.Height;
        double IFoe.Weight => Nature.Weight;
        public bool IsSolid => Now != State.Burn && !(Now == State.Out && World.Now > AnimationStart + 0.12);
        bool IFoe.CanBeStruck => IsSolid;
        int IFoe.Quarry => Order.Prey;
        double IFoe.Openness => Now == State.Reel && Nature.IsLeader ? 1.35 : 1;
        Muster IFoe.Muster => Pack.Muster;
        ref Ails IFoe.Ails => ref _ails;
        /// <summary>Every weapon counts in full against them. Silver counts for more.</summary>
        double IFoe.HurtBy(WeaponId weapon, bool silvered) => silvered ? 1.5 : 1;

        public bool IsFree => Now == State.Free;
        /// <summary>From here on it limps, and is bolder or more careful by the temper of its pack.</summary>
        public bool IsBadlyHurt => Health < FullHealth / 3;
        /// <summary>It is about to strike, and can still be robbed of it.</summary>
        public bool IsWindingUp => Now == State.Act && Blow != null && !Blow.HasLanded;

        public void PutAt(double x, double z, double yaw, double health)
        {
            X = _wasX = x; Z = _wasZ = z; Y = World.Physics.GroundHeight(x, z); Yaw = yaw; Health = FullHealth = health;
            Play("run");
        }

        // --- Every tick ---

        public void Step(double dt)
        {
            if (IsGone) return;
            _wasX = X; _wasZ = Z;
            Presses = false;
            bool slides = SlideOn(dt);
            switch (Now)
            {
                case State.Free: Obey(dt); break;
                case State.Act: PlayMove(dt); break;
                case State.Out: if (World.Now >= _until) Return(); break;
                case State.Burn: if (World.Now >= _until) IsGone = true; else if (World.Now >= BurnsAt && Animation != "burn") Replay("burn"); break;
                default: if (World.Now >= _until && !slides) { Now = State.Free; _loss = 0; } break;
            }
            if (Now != State.Reel) _shaken = Math.Max(0, _shaken - dt * 3);
        }

        /// <summary>After every body has been moved apart: how fast it really went.</summary>
        public void Settle(double dt)
        {
            VelocityX = (X - _wasX) / dt; VelocityZ = (Z - _wasZ) / dt;
            if (Now == State.Out || StableMath.Hypot(VelocityX, VelocityZ) > 40) VelocityX = VelocityZ = 0;
        }

        /// <summary>Notes that somebody looks at it. It bears that for a while, and less each time, until it has been unseen for as long.</summary>
        /// <param name="patience">Seconds. 0 when nobody looks.</param>
        public void LookBack(double patience, double dt)
        {
            if (patience <= 0) { Stood = Math.Max(0, Stood - 0.4 * dt); IsWatched = false; return; }
            Stood = Math.Min(patience + 0.4, Stood + dt);
            IsWatched = Stood < patience;
        }

        // --- Under orders ---

        private void Obey(double dt)
        {
            Prey? p = Order.Prey == 0 ? null : Pack.FindPrey(Order.Prey);
            // It has only just come back, and stands there.
            if (Animation == "in" && World.Now < AnimationStart + 0.4) { if (p != null) Face(p.X, p.Z, dt, 4); return; }
            if (IsSpent) { Drag(p, dt); return; }
            // Leaders turn their face to whoever looks, and go on. And so does whoever has come so far that it can lean on them.
            if (IsWatched && !Nature.IsLeader && Order.Gait != Gait.Run && Order.Gait != Gait.Press) { Play("stare"); if (p != null) Face(p.X, p.Z, dt, 2); return; }
            switch (Order.Gait)
            {
                case Gait.Hold: Play(Pack.Tilts ? "tilt" : "still"); if (p != null) Face(p.X, p.Z, dt, 5); break;
                case Gait.Creep: GoTo(Order.X, Order.Z, Nature.Creep, 0.4, p, dt); break;
                case Gait.Burst: Burst(p, dt); break;
                case Gait.Follow: Follow(p, dt); break;
                case Gait.Run: GoTo(Order.X, Order.Z, Nature.Run, 0.8, p, dt); break;
                case Gait.Press: if (p != null) LeanOn(p, dt); break;
                case Gait.Strike: if (p != null) CloseIn(p, dt); break;
            }
        }

        private void Drag(Prey? p, double dt)
        {
            bool stands = World.Now < _spentAt + (_spentUntil - _spentAt) * SpentStands || Order.Gait == Gait.Hold || Order.Gait == Gait.Press || Order.Gait == Gait.Strike;
            // The same act while it goes: its feet go along under a head that hangs.
            Play("spent");
            if (stands || Walk(Order.X, Order.Z, Nature.Creep * SpentPace, 0.4, dt)) { if (p != null) Face(p.X, p.Z, dt, 1.2); }
        }

        private void GoTo(double x, double z, double speed, double stop, Prey? look, double dt)
        {
            if (Walk(x, z, speed, stop, dt)) { Play(Pack.Tilts ? "tilt" : "still"); if (look != null) Face(look.X, look.Z, dt, 5); return; }
            Play(speed > Nature.Creep * 1.5 ? "run" : "creep");
        }

        private void Follow(Prey? p, double dt)
        {
            if (p != null && p.Speed > 0.4) _followsUntil = World.Now + 0.35;
            double far = GameMath.Distance(X, Z, Order.X, Order.Z);
            if (World.Now > _followsUntil && far < 2.5) { Play(Pack.Tilts ? "tilt" : "still"); if (p != null) Face(p.X, p.Z, dt, 7); return; }
            GoTo(Order.X, Order.Z, GameMath.Clamp((p?.Speed ?? 0) + (far - 0.8) * 0.9, Nature.Creep, Nature.Run), 0.5, p, dt);
        }
        private double _followsUntil;

        /// <summary>It stands, it is suddenly somewhere else, and it stands again. Now and then it sets out the wrong way.</summary>
        private void Burst(Prey? p, double dt)
        {
            double now = World.Now, away = GameMath.Distance(X, Z, Order.X, Order.Z);
            if (!_isBursting)
            {
                Play(Pack.Tilts ? "tilt" : "still");
                if (p != null) Face(p.X, p.Z, dt, 7);
                if (now < _burstEnds || away < 0.9 || Pack.Tilts || !Pack.MayBurst(this)) return;
                if (Kind == FiendKind.Murmur && away > 1.4 && World.PackRandom.Next() < 0.55 && GoOut(Order.X, Order.Z)) { _burstEnds = now + World.PackRandom.Range(1.2, 2.4); return; }
                _isBursting = true;
                _burstEnds = now + World.PackRandom.Range(0.25, 0.45) * (away > 6 ? 1.7 : 1);
                _wrongUntil = World.PackRandom.Next() < 1.0 / 6 ? now + 0.1 : 0; _wrongSide = World.PackRandom.Next() < 0.5 ? 2 : -2;
            }
            double yaw = GameMath.Heading(Order.X - X, Order.Z - Z) + (now < _wrongUntil ? _wrongSide : 0);
            Play("dart");
            bool arrived = Walk(X + StableMath.Sin(yaw) * Math.Max(1, away), Z + StableMath.Cos(yaw) * Math.Max(1, away), Kind == FiendKind.Ribling ? Nature.Dart : Nature.Run, 0.3, dt);
            if (!arrived && now < _burstEnds && away > 0.5) return;
            _isBursting = false;
            _burstEnds = now + World.PackRandom.Range(0.6, 1.8) * Pack.Restless;
        }

        /// <summary>Comes up against somebody and leans. From there on its weight does the rest: see <see cref="Crowd"/>.</summary>
        private void LeanOn(Prey p, double dt)
        {
            double at = Nature.Radius + Moving.Radius - 0.04, d = GameMath.Distance(X, Z, p.X, p.Z);
            double x = p.X + StableMath.Sin(Order.Side) * at, z = p.Z + StableMath.Cos(Order.Side) * at, off = GameMath.Distance(X, Z, x, z);
            // Round them and not through them, when its place is on the other side.
            double turn = GameMath.WrapAngle(Order.Side - GameMath.Heading(X - p.X, Z - p.Z));
            if (d < 2.6 && Math.Abs(turn) > 0.7)
            {
                double a = GameMath.Heading(X - p.X, Z - p.Z) + Math.Sign(turn) * 0.7, r = Math.Max(at + 0.45, Math.Min(d, 1.7));
                x = p.X + StableMath.Sin(a) * r; z = p.Z + StableMath.Cos(a) * r;
            }
            if (d < at + 0.2 && Math.Abs(turn) < 1.3)
            {
                Presses = !p.Down; Play("press");
                Face(p.X, p.Z, dt, 10);
                // It keeps its place against them as they go, and no more.
                Walk(x, z, Math.Min(Nature.Run, 1.8 + p.Speed), 0.02, dt, false);
                return;
            }
            Play(off > 0.6 ? "run" : "creep");
            Walk(x, z, off > 1 ? Nature.Run : 2.4 + p.Speed, 0.05, dt);
            if (d < 2) Face(p.X, p.Z, dt, 8);
        }

        /// <summary>Goes in for a blow, and begins the first one that it may.</summary>
        private void CloseIn(Prey p, double dt)
        {
            double d = GameMath.Distance(X, Z, p.X, p.Z);
            if (World.Now >= RestsUntil && Choose(p, d) is Move m) { Begin(m, p); return; }
            double keep = Math.Max(Nature.Strike, 0);
            // Something solid between them: round it, however near they are.
            if (d < 3 && !Reaches(p.X, p.Y, p.Z)) keep = 0.7;
            if (d > keep + 0.25) { Play(d > 3 ? "run" : "creep"); Walk(p.X, p.Z, d > 3 ? Nature.Run : 2.6 + p.Speed * 0.6, keep, dt); if (d < 4) Face(p.X, p.Z, dt, Nature.Spin); return; }
            Play("still"); Face(p.X, p.Z, dt, Nature.Spin);
        }

        // --- Going out like a candle ---

        /// <summary>A shade is gone, and stands somewhere else a moment later. False when there is no such place.</summary>
        internal bool GoOut(double x, double z)
        {
            if (Now != State.Free || Kind != FiendKind.Murmur || IsSpent) return false;
            double d = GameMath.Distance(X, Z, x, z), k = d > OutFar ? OutFar / d : 1, tx = X + (x - X) * k, tz = Z + (z - Z) * k;
            if (!CanStand(tx, tz) || Pack.NearestGap(tx, tz) < OutClear) return false;
            Now = State.Out; _until = World.Now + OutTime; _outX = tx; _outZ = tz;
            Replay("out");
            return true;
        }
        private double _outX, _outZ;

        private void Return()
        {
            // Somebody may have come here in the meantime.
            if (CanStand(_outX, _outZ) && Pack.NearestGap(_outX, _outZ) >= OutClear) { X = _wasX = _outX; Z = _wasZ = _outZ; Y = World.Physics.GroundHeight(X, Z); }
            Now = State.Free;
            Prey? p = Order.Prey == 0 ? null : Pack.FindPrey(Order.Prey);
            if (p != null)
            {
                Yaw = GameMath.Heading(p.X - X, p.Z - Z);
                // Never behind somebody without the sound of it.
                if (GameMath.Distance(X, Z, p.X, p.Z) < 9 && !p.Sees(X, Z)) World.PlaySound("voice_closer", X, Y + 1.5, Z, 0.25, 1.5);
            }
            Replay("in");
        }

        // --- Blows ---

        private Move? Choose(Prey p, double d)
        {
            IReadOnlyList<Move> moves = FiendMoves.Of(Kind);
            double total = 0, angle = Math.Abs(GameMath.WrapAngle(GameMath.Heading(p.X - X, p.Z - Z) - Yaw));
            if (angle > 0.6) return null;
            for (int i = 0; i < moves.Count; i++) total += Appeal(moves[i], i, d);
            if (total <= 0) return null;
            double roll = World.PackRandom.Next() * total;
            Move? m = null;
            for (int i = 0; i < moves.Count; i++) { double a = Appeal(moves[i], i, d); if (a <= 0) continue; m = moves[i]; if ((roll -= a) <= 0) break; }
            if (m == null || !World.Turns.May(this, p, m)) return null;
            return Reaches(p.X, p.Y, p.Z) ? m : null;
        }

        /// <summary>Whether a blow could get to somebody at all: nothing solid between them, a thin trunk included, and not from the river up to the bridge.</summary>
        internal bool Reaches(double x, double y, double z) =>
            Math.Abs(y - Y) < 1.6 + 0.6 * GameMath.Distance(X, Z, x, z) && World.Physics.HasClearReach(X, Z, x, z);

        private double Appeal(Move m, int place, double d) => d < m.Near || d > m.Far || Pack.Step < m.Manner || _readyAt[place] > World.Now ? 0 : m.Weight;

        private void Begin(Move m, Prey p)
        {
            IReadOnlyList<Move> moves = FiendMoves.Of(Kind);
            for (int i = 0; i < moves.Count; i++) if (moves[i] == m) _readyAt[i] = World.Now + m.Windup + m.Cooldown;
            Move = m; _clock = 0; Now = State.Act;
            Replay(m.Id);
            Blow = ((ICreatureWorld)World).Announce(this, m, X, Z, Yaw, null);
            World.Turns.Take(this, p, Blow);
            World.PlaySound(m.Cue, X, Y + Nature.Height * 0.7, Z);
        }

        private void PlayMove(double dt)
        {
            Move m = Move!;
            _clock += dt;
            if (_clock < m.Windup)
            {
                if (_clock >= m.Commit) { Blow!.IsSet = true; return; }
                if (Pack.FindPrey(Order.Prey) is Prey p) Face(p.X, p.Z, dt, m.Turn);
                // It may be shoved while it winds up. The mark goes with it, so it never lies.
                Blow!.X = X; Blow.Z = Z; Blow.Yaw = Yaw;
                return;
            }
            double since = _clock - m.Windup;
            if (since < m.Active) { if (m.Lunge > 0) Surge(m.Lunge / m.Active * dt); return; }
            if (since < m.Active + m.Recover * Pack.Numbers.Pause) return;
            Now = State.Free; Move = null; Blow = null;
            Tire(World.Now, World.Now);
        }

        /// <summary>Its blow has landed, however that went for it, and it is spent.</summary>
        /// <param name="at">When it is back on its feet, and stands there spent.</param>
        /// <param name="from">From when its time counts: never before its blow would have run its course.</param>
        private void Tire(double at, double from)
        {
            Prey? prey = Pack.FindPrey(Order.Prey);
            _spentAt = at; _spentUntil = from + (Nature.IsLeader ? LeaderSpentTime : SpentTime) * Pack.Numbers.Pause;
            RestsUntil = _spentUntil + World.PackRandom.Range(0.1, 0.7) * Pack.Numbers.Pause * (prey != null && prey.Party > 1 && prey.Apart > 8 ? 0.5 : 1);
        }

        /// <summary>Carried ahead by its own leap. It stops against whatever stands there, and against whoever.</summary>
        private void Surge(double metres)
        {
            metres = World.UntilBody(X, Z, Yaw, Nature.Radius, metres);
            double x = X + StableMath.Sin(Yaw) * metres, z = Z + StableMath.Cos(Yaw) * metres;
            if (metres > 0 && CanStand(x, z)) MoveTo(x, z);
        }

        /// <summary>Takes back what has not landed, and the turn with it.</summary>
        private bool TakeBack()
        {
            if (!IsWindingUp) return false;
            ((ICreatureWorld)World).Hush(this);
            World.Turns.Drop(this);
            Move = null; Blow = null;
            return true;
        }

        // --- What happens to it ---

        void IFoe.Suffer(double harm, ServerPlayer by, double stagger, HarmKind how)
        {
            if (Now == State.Burn) return;
            Pack.Muster.TookHand(by.Id);
            Health -= harm;
            bool isBlow = how <= HarmKind.Bolt, isHeavy = isBlow && (stagger >= HeavyStagger || harm >= FullHealth * HeavyShare);
            Pack.WasHurt(this, by, isBlow);
            if (Health <= 0) { World.Fell(this, by, isHeavy, how); return; }
            if (!isBlow) return;
            double dx = X - by.Body.X, dz = Z - by.Body.Z;
            if (Nature.IsLeader)
            {
                _shaken += stagger * 20 / Math.Max(1, FullHealth / (Nature.Health * Pack.Numbers.LeaderHealth));
                if (_shaken >= 100 && World.Now > _proofUntil) { _shaken = 0; _proofUntil = World.Now + LeaderReel + LeaderProof; Lose(State.Reel, "reel", LeaderReel, LeaderRest, false); }
                return;
            }
            _loss += harm;
            if (isHeavy)
            {
                // Whoever has just been robbed of a blow sets its feet for the next one, and stands.
                bool stands = IsWindingUp && World.Now < LostUntil;
                Shove(dx, dz, stands ? 0.25 : Bodies.HeavyThrow * by.Calling.Push);
                if (!Lose(State.Thrown, "thrown", Kind == FiendKind.Murmur ? PersonThrownTime : ThrownTime, SmallRest, false)) Trip();
                _loss = 0;
            }
            else if (_loss >= FullHealth * Bodies.FootingShare) { Shove(dx, dz, 0.4); Lose(State.Reel, "reel", ReelTime, SmallRest, false); _loss = 0; }
            else Shove(dx, dz, 0.15);
        }

        /// <summary>It loses its footing, and with it the blow that it was about to strike. Not twice within its rest, unless it was turned aside.</summary>
        /// <returns>False when it bears that at present.</returns>
        private bool Lose(State state, string animation, double seconds, double rest, bool isTurnedAside)
        {
            if (Now == State.Burn || Now == State.Out) return false;
            // Whoever lies on the ground cannot stagger. A blow only shoves it.
            if (Now == State.Thrown && (state == State.Reel || World.Now < AnimationStart + (_until - AnimationStart) * LiesFor)) return false;
            bool hadBlow = IsWindingUp, hasStruck = Now == State.Act && !hadBlow;
            if (hadBlow && !isTurnedAside && World.Now < LostUntil) return false;
            if (hadBlow) { TakeBack(); if (!isTurnedAside) LostUntil = World.Now + rest; }
            double over = hasStruck ? World.Now - _clock + Move!.Windup + Move.Active + Move.Recover * Pack.Numbers.Pause : 0;
            Move = null; Blow = null; _isBursting = false;
            Now = state; _until = World.Now + seconds;
            // Parried or cut after its own blow it is no sooner itself again than when it is left alone, or the best answer would earn the least time.
            if (hasStruck) Tire(_until, Math.Max(_until, over)); else RestsUntil = Math.Max(RestsUntil, _until + 0.4);
            Replay(animation);
            return true;
        }

        /// <summary>Its feet are gone from under it for a moment. A blow that it has begun goes on.</summary>
        internal void Trip()
        {
            if (Now != State.Free) return;
            Now = State.Stumble; _until = World.Now + Bodies.Stumble; _isBursting = false;
            Replay("stumble");
        }

        bool IFoe.Break(ServerPlayer? by)
        {
            bool had = IsWindingUp || Now == State.Act;
            if (!had) return false;
            // The blow has landed already when it is turned aside, and the rest of it comes to nothing. It keeps its turn as after any other.
            Lose(State.Reel, "reel", Nature.IsLeader ? Exchange.ThrownTime : 0.9, 0, true);
            if (by != null) Shove(X - by.Body.X, Z - by.Body.Z, Nature.IsLeader ? 0.3 : 0.8);
            return true;
        }

        public void Shove(double dx, double dz, double metres)
        {
            double length = StableMath.Hypot(dx, dz);
            if (length < 1e-6) { dx = StableMath.Sin(Id); dz = StableMath.Cos(Id); length = 1; }
            if (Nature.IsLeader) metres *= 0.25;
            // What throws it twice in the same moment throws it once.
            double had = StableMath.Hypot(_pushX, _pushZ), speed = Math.Max(had, metres * Slide);
            _pushX += dx / length * metres * Slide; _pushZ += dz / length * metres * Slide;
            double now = StableMath.Hypot(_pushX, _pushZ);
            if (now > speed && now > 0) { _pushX *= speed / now; _pushZ *= speed / now; }
        }

        /// <summary>How fast it is thrown at this moment, whatever it does by itself.</summary>
        public double Thrown => StableMath.Hypot(_pushX, _pushZ);
        public double ThrownX => _pushX;
        public double ThrownZ => _pushZ;

        private bool SlideOn(double dt)
        {
            double speed = Thrown;
            if (speed < 0.15) { _pushX = _pushZ = 0; return false; }
            Nudge(_pushX * dt, _pushZ * dt);
            double k = StableMath.Exp(-Slide * dt);
            _pushX *= k; _pushZ *= k;
            return speed > 1.2;
        }

        /// <summary>Moved by others, as far as there is room. Along a wall when not straight on.</summary>
        internal void Nudge(double dx, double dz)
        {
            if (CanStand(X + dx, Z + dz)) MoveTo(X + dx, Z + dz);
            else if (CanStand(X + dx, Z)) MoveTo(X + dx, Z);
            else if (CanStand(X, Z + dz)) MoveTo(X, Z + dz);
        }

        /// <summary>First light. Whatever it was about to do comes to nothing.</summary>
        public void Burn(double later)
        {
            if (Now == State.Burn) return;
            TakeBack(); World.Turns.Drop(this);
            Move = null; Blow = null; _pushX = _pushZ = 0; Presses = false; IsWatched = false;
            Now = State.Burn; BurnsAt = World.Now + later; _until = BurnsAt + (Nature.IsLeader ? LeaderBurn : BurnTime);
            Play("still");
        }

        /// <summary>Nothing more of it, without an end that anybody could see. For whoever has gone far away.</summary>
        public void Vanish() { TakeBack(); World.Turns.Drop(this); Now = State.Free; Move = null; Blow = null; IsGone = true; }

        // --- Body ---

        private void MoveTo(double x, double z) { X = x; Z = z; Y = World.Physics.GroundHeight(x, z); }
        private void Face(double x, double z, double dt, double rate) => Yaw = GameMath.DampAngle(Yaw, GameMath.Heading(x - X, z - Z), rate, dt);
        internal void TurnTo(double x, double z, double dt) => Face(x, z, dt, 4);
        internal void Play(string animation) { if (animation != Animation) Replay(animation); }
        private void Replay(string animation) { Animation = animation; AnimationStart = World.Now; }

        /// <summary>Walks towards a place, sliding around obstacles, and asks for a path when that fails. True on arrival.</summary>
        private bool Walk(double x, double z, double speed, double stop, double dt, bool turns = true)
        {
            if (GameMath.Distance(X, Z, x, z) <= stop) { _path.Clear(); _pathAt = 0; return true; }
            double toX = x, toZ = z;
            if (_pathAt < _path.Count && _path[_pathAt].DistanceTo(X, Z) < 1.1) _pathAt++;
            if (_pathAt < _path.Count) { toX = _path[_pathAt].X; toZ = _path[_pathAt].Z; }
            double dx = toX - X, dz = toZ - Z, length = Math.Max(1e-9, StableMath.Hypot(dx, dz)), step = Math.Min(length, speed * dt * World.MireAt(X, Z));
            if (turns) Yaw = GameMath.DampAngle(Yaw, GameMath.Heading(dx, dz), Nature.Spin * 1.3, dt);
            double nx = X + dx / length * step, nz = Z + dz / length * step;
            if (CanStand(nx, nz)) _stuck = Math.Max(0, _stuck - dt * 0.5);
            else if (TryDetour(dx / length, dz / length, step, out nx, out nz)) _stuck += dt;
            else { _stuck += dt * 3; nx = X; nz = Z; }
            if (_stuck > 0.5 && World.Now > _nextSearch && World.MaySearch())
            {
                _nextSearch = World.Now + 2; _stuck = 0; _pathAt = 0;
                ((ICreatureWorld)World).Paths.Find(X, Z, x, z, _isBlocked, _path);
            }
            if (nx != X || nz != Z) MoveTo(nx, nz);
            return false;
        }

        private bool TryDetour(double dx, double dz, double step, out double x, out double z)
        {
            foreach (double a in Detours)
            {
                double s = StableMath.Sin(a), c = StableMath.Cos(a);
                x = X + (dx * c + dz * s) * step; z = Z + (dz * c - dx * s) * step;
                if (CanStand(x, z)) return true;
            }
            x = X; z = Z;
            return false;
        }

        /// <summary>The shades walk into the river after somebody. Some of them come from there. Everything else in a pack stays on the bank.</summary>
        internal bool Wades => Kind == FiendKind.Murmur;
        private bool IsClosed(double x, double z) => Wades ? World.Physics.IsWalled(x, z, Nature.Radius) : World.Physics.IsBlocked(x, z, Nature.Radius);

        /// <summary>Whether it could be at a place at all: open ground, outside every sanctuary, and nothing there that it will not cross. Whoever is caught in something may get out of it.</summary>
        internal bool CanStand(double x, double z) => (!IsClosed(x, z) || IsClosed(X, Z)) && !(Wades && World.IsBridgeEdge(X, Z, x, z)) && !World.Map.IsSanctuary(x, z) && !Pack.IsBarred(this, x, z);
    }
}
