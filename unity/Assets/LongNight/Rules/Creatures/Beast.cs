#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>One creature: its body, its memory and the ways in which it can move. What it decides is in its states.</summary>
    public sealed class Beast : IFoe
    {
        /// <summary>Ways to slide around an obstacle, tried in this order.</summary>
        private static readonly double[] Detours = { 0.6, -0.6, 1.2, -1.2, 1.8, -1.8 };

        private readonly List<GroundPoint> _path = new List<GroundPoint>();
        private readonly Func<double, double, bool> _isBlocked;
        /// <summary>When each move can come again, in the order of <see cref="Moves.Of"/>.</summary>
        private readonly double[] _readyAt;
        private int _pathAt;
        private double _nextSearch, _stuck;

        internal Beast(int id, Territory home, ICreatureWorld world)
        {
            Id = id; Home = home; World = world;
            Species = Species.Of(home.Creature);
            Health = FullHealth = Species.Health;
            States = new StateMachine<Beast>(this, Fight.Seek);
            _readyAt = new double[Moves.Of(Kind).Count];
            _isBlocked = (x, z) => !CanStand(x, z);
            X = home.X; Z = home.Z;
        }

        public int Id { get; }
        public Species Species { get; }
        public CreatureKind Kind => Species.Kind;
        public StateMachine<Beast> States { get; }
        public Territory Home { get; internal set; }
        public double X { get; internal set; }
        public double Y { get; internal set; }
        public double Z { get; internal set; }
        public double Yaw { get; internal set; }
        public double Health { get; internal set; }
        /// <summary>Health with the present number of hunters.</summary>
        public double FullHealth { get; internal set; }
        public double Speed { get; internal set; }
        /// <summary>A state, or the id of a move.</summary>
        public string Animation { get; private set; } = "";
        /// <summary>When the animation began.</summary>
        public double AnimationStart { get; private set; }
        /// <summary>Not sent to anyone, and cannot be struck.</summary>
        public bool Hidden { get; internal set; } = true;
        /// <summary>Not simulated at all.</summary>
        public bool Asleep { get; private set; } = true;
        /// <summary>The player it is after, or 0.</summary>
        public int Target { get; internal set; }
        /// <summary>The player who has it on a chain: until then it has eyes for nobody else.</summary>
        internal int BoundTo { get; set; }
        internal double BoundUntil { get; set; }
        /// <summary>0 at first, then 1 and 2 as it weakens. See <see cref="Hunting.MannerAt"/>.</summary>
        public int Manner { get; internal set; }
        /// <summary>Has shown itself in this hunt.</summary>
        public bool HasMet { get; private set; }

        /// <summary>Met by people who have never met one. See <see cref="Gentle"/>.</summary>
        public bool IsGentle { get; internal set; }

        internal ICreatureWorld World { get; }
        internal Memory Memory { get; } = new Memory();
        /// <summary>What moves it: the nerve of a hound, the stride of a warden, or how often a voice has called.</summary>
        internal double Drive { get; set; }
        /// <summary>For use by the current state.</summary>
        internal double Timer { get; set; }
        /// <summary>For use by the current state.</summary>
        internal bool Flag { get; set; }
        internal GroundPoint? Goal { get; set; }

        // --- In a fight ---

        /// <summary>The move in progress, the seconds spent in it, and the blow that it announced.</summary>
        internal Move? Move { get; set; }
        internal double Clock { get; set; }
        internal Telegraph? Blow { get; set; }
        internal Move? LastMove { get; private set; }
        /// <summary>How close it is to losing its footing. At 100 it reels.</summary>
        internal double Shaken { get; set; }
        /// <summary>Until when it lies open to every blow, and by how much.</summary>
        internal double OpenUntil { get; set; }
        private double _open = 1;
        /// <summary>Whoever parried it has until then to strike a telling blow.</summary>
        internal int RiposteBy { get; set; }
        internal double RiposteUntil { get; set; }
        /// <summary>Until when the weakness of its kind counts, and from when it can be used again.</summary>
        internal double BareUntil { get; set; }
        internal double BareAgain { get; set; }
        /// <summary>Seconds kept off by something that it will not cross, and since when nobody was within reach.</summary>
        internal double Kept { get; set; }
        internal double Lonely { get; set; }
        /// <summary>Seconds for which its quarry has done nothing but run, since anybody last wounded it.</summary>
        internal double Shunned { get; set; }
        /// <summary>Seconds that it has spent in the sun since dawn found it.</summary>
        internal double InSun { get; set; }
        /// <summary>Manner in which a promise or a prayer was last accepted.</summary>
        internal int BowedIn { get; set; } = -1;
        /// <summary>Went home because a promise was kept, not because it was driven off.</summary>
        internal bool IsAtPeace { get; set; }

        // --- As a foe among others ---

        private Ails _ails;

        /// <summary>Who has taken part in the fight with it.</summary>
        internal Muster Muster { get; } = new Muster();
        FoeRank IFoe.Rank => FoeRank.Great;
        double IFoe.Radius => Species.Radius;
        double IFoe.Height => Species.Height;
        double IFoe.VelocityX => _velocityX;
        double IFoe.VelocityZ => _velocityZ;
        double IFoe.Weight => Bodies.Great;
        bool IFoe.IsSolid => !Asleep && !Hidden;
        bool IFoe.Presses => false;
        bool IFoe.CanBeStruck => !Asleep && !Hidden;
        int IFoe.Quarry => Target;
        double IFoe.Openness => Openness;
        Muster IFoe.Muster => Muster;
        ref Ails IFoe.Ails => ref _ails;
        double IFoe.HurtBy(WeaponId weapon, bool silvered) => Species.HurtBy(this, weapon, silvered);
        /// <summary>Only a parry, lost footing and a change of manner stop it, as they always did. See <see cref="Fight"/>.</summary>
        bool IFoe.Break(ServerPlayer? by) => false;
        void IFoe.Shove(double dx, double dz, double metres) => Shove(dx, dz, metres);

        void IFoe.Suffer(double harm, ServerPlayer by, double stagger, HarmKind how)
        {
            bool isBlow = how <= HarmKind.Bolt;
            Health -= harm;
            Muster.TookHand(by.Id);
            if (isBlow) Memory.Note(by.Id, by.Body.X, by.Body.Z, World.Now, 1);
            if (Health <= 0) { World.Fell(this); return; }
            Fight.Wounded(this, stagger);
            // Harm without a blow does not draw it out of its stalking. But it does not stand outside a ring of salt and waste away.
            if (isBlow || !HasMet || Kept > 3) Fight.Provoked(this, by.Id);
        }

        /// <summary>1 against one hunter, and more against a company.</summary>
        internal double Crowd => FullHealth / Species.Health;
        /// <summary>Its weakness has been used and still counts: dried out, or stripped of its shape.</summary>
        public bool IsBare => World.Now < BareUntil;
        /// <summary>The sun has risen on its fight. It should smoke and shrink from the light.</summary>
        public bool IsInSun => HasMet && !Asleep && World.Phase == DayPhase.Day;
        /// <summary>Multiplies every blow that it takes.</summary>
        internal double Openness => (World.Now < OpenUntil ? _open : 1) * (IsInSun ? Hunting.SunWound : 1);
        /// <summary>Already helpless, turning or leaving, so that nothing more can stop it.</summary>
        internal bool IsHeld => States.Current == Fight.Reel || States.Current == Fight.Thrown || States.Current == Fight.Bow || States.Current == Fight.Turn || States.Current == Fight.Leave;
        /// <summary>Which way it likes to circle.</summary>
        internal int Side => Id % 2 != 0 ? 1 : -1;

        internal bool IsTiredOf(Move m) => _readyAt[Place(m)] > World.Now;

        internal void Begin(Move m)
        {
            Move = LastMove = m; Clock = 0; Speed = 0;
            _readyAt[Place(m)] = World.Now + m.Windup + m.Cooldown;
            Replay(m.Id);
        }

        private int Place(Move m)
        {
            IReadOnlyList<Move> moves = Moves.Of(Kind);
            for (int i = 0; i < moves.Count; i++) if (moves[i] == m) return i;
            throw new ArgumentException($"{m.Id} does not belong to {Species.Name}.", nameof(m));
        }

        internal void LieOpen(double seconds, double by) { OpenUntil = Math.Max(OpenUntil, World.Now + seconds); _open = by; }

        internal void Meet()
        {
            Hidden = false;
            if (HasMet) return;
            HasMet = true;
            World.Report(this, BeastDeed.Meet);
        }

        /// <summary>Puts it into the world, awake and unseen by anybody.</summary>
        internal void Wake(double x, double z, double health = 1)
        {
            PutAt(x, z);
            Health = FullHealth * health; Asleep = false; Hidden = Species.StartsUnseen; HasMet = false; Target = 0; Drive = 0; Flag = false; Goal = null;
            Kept = Lonely = Shaken = InSun = Shunned = 0; OpenUntil = BareUntil = BareAgain = RiposteUntil = 0; BowedIn = -1; IsAtPeace = false; Move = null; Blow = null; LastMove = null; BoundUntil = 0;
            Array.Clear(_readyAt, 0, _readyAt.Length);
            Memory.Clear(); ClearPath();
            Manner = Hunting.MannerAt(health);
            States.Restart(Fight.Seek);
        }

        /// <summary>A hunt goes on that was broken off before the server stopped.</summary>
        internal void WasMet(double health) { HasMet = true; Health = FullHealth * health; }

        internal void Sleep()
        {
            Asleep = true; Hidden = true; Target = 0; Move = null; Blow = null; Speed = 0;
            World.Hush(this);
        }

        // --- What it knows ---

        /// <summary>The player it is after, if they are still in the world.</summary>
        internal Prey? FindPrey()
        {
            IReadOnlyList<Prey> prey = World.Prey;
            for (int i = 0; i < prey.Count; i++) if (prey[i].Id == Target) return prey[i];
            return null;
        }

        /// <summary>Whether any traveller, fallen or not, is near a point.</summary>
        internal bool IsAnyoneWithin(double x, double z, double distance)
        {
            for (int i = 0; i < World.Prey.Count; i++) { Prey p = World.Prey[i]; if (!p.IsDecoy && !p.Safe && GameMath.Distance(p.X, p.Z, x, z) < distance) return true; }
            return false;
        }

        internal double DistanceTo(double x, double z) => GameMath.Distance(x, z, X, Z);
        internal double DistanceTo(Prey p) => DistanceTo(p.X, p.Z);
        /// <summary>How far it would have to turn to face a point.</summary>
        internal double AngleTo(double x, double z) => Math.Abs(GameMath.WrapAngle(GameMath.Heading(x - X, z - Z) - Yaw));
        internal double AngleTo(Prey p) => AngleTo(p.X, p.Z);
        /// <summary>True when a player looks towards it.</summary>
        internal bool IsWatchedBy(Prey p) => Math.Abs(GameMath.WrapAngle(GameMath.Heading(X - p.X, Z - p.Z) - p.Yaw)) < 0.6;

        /// <summary>Looks and listens.</summary>
        internal void Sense(double dt)
        {
            Senses senses = Species.Senses;
            for (int i = 0; i < World.Prey.Count; i++)
            {
                Prey p = World.Prey[i];
                if (!p.IsOpen || p.IsOverlooked) continue;
                double seen = senses.Visibility(X, Z, Yaw, p, World.Ambient);
                if (seen > 0 && DistanceTo(p) > 4 && !World.Physics.HasClearLine(X, Z, p.X, p.Z)) seen *= 0.15;
                if (seen > 0) Memory.Note(p.Id, p.X, p.Z, World.Now, seen * dt * 0.8);
            }
            for (int i = 0; i < World.Noises.Count; i++)
            {
                NoiseMade n = World.Noises[i];
                double heard = senses.Audibility(X, Z, n);
                if (heard > 0 && !World.IsSanctuary(n.X, n.Z)) Memory.Note(n.By, n.X, n.Z, World.Now, heard * 0.12);
            }
            Memory.Fade(World.Now, dt);
        }

        // --- What it does ---

        internal void Play(string animation)
        {
            if (animation == Animation) return;
            Animation = animation;
            AnimationStart = World.Now;
        }

        /// <summary>Begins an animation again, even when it is the same one.</summary>
        internal void Replay(string animation) { Animation = animation; AnimationStart = World.Now; }

        /// <summary>Makes a sound at a height above its feet.</summary>
        internal void Sound(string sound, double height, double volume, double pitch = 1) => World.PlaySound(sound, X, Y + height, Z, volume, pitch);
        internal void Sound(in SoundCue cue, double height) => World.PlaySound(cue, X, Y + height, Z);

        internal void Face(Prey p, double dt, double rate = 6) => Yaw = GameMath.DampAngle(Yaw, GameMath.Heading(p.X - X, p.Z - Z), World.IsMired(X, Z) ? rate * 0.35 : rate, dt);

        internal void PutAt(double x, double z) { X = x; Z = z; Y = World.Physics.GroundHeight(x, z); }

        private double _wasX, _wasZ, _velocityX, _velocityZ;

        /// <summary>After everything that has moved it in a tick: how fast it really went. A leap from one place to another is no speed.</summary>
        internal void Settle(double dt)
        {
            _velocityX = (X - _wasX) / dt; _velocityZ = (Z - _wasZ) / dt;
            if (_velocityX * _velocityX + _velocityZ * _velocityZ > 1600) _velocityX = _velocityZ = 0;
            _wasX = X; _wasZ = Z;
        }

        /// <summary>Carried straight ahead by its own weight. Stops at whatever stands in the way, and against whoever.</summary>
        internal void Surge(double metres, double dt)
        {
            metres = World.UntilBody(X, Z, Yaw, Species.Radius, metres);
            if (metres <= 0) { Speed = 0; return; }
            double x = X + StableMath.Sin(Yaw) * metres, z = Z + StableMath.Cos(Yaw) * metres;
            if (!CanStand(x, z)) return;
            Speed = metres / dt;
            PutAt(x, z);
        }

        /// <summary>Pushed along a direction, if there is room.</summary>
        internal void Shove(double dx, double dz, double metres)
        {
            double length = StableMath.Hypot(dx, dz);
            if (length < 1e-6) { dx = 1; length = 1; }
            double x = X + dx / length * metres, z = Z + dz / length * metres;
            if (CanStand(x, z)) PutAt(x, z);
        }

        internal bool MoveTo(GroundPoint p, double speed, double dt, double stop = 0.8, double turn = 7) => MoveTo(p.X, p.Z, speed, dt, stop, turn);
        internal bool MoveTo(Prey p, double speed, double dt, double stop, double turn) => MoveTo(p.X, p.Z, speed, dt, stop, turn);

        /// <summary>Walks towards a point, sliding around obstacles, and plans a path when that fails. Returns true on arrival.</summary>
        internal bool MoveTo(double x, double z, double speed, double dt, double stop = 0.8, double turn = 7)
        {
            Speed = 0;
            if (DistanceTo(x, z) <= stop) { ClearPath(); return true; }

            double toX = x, toZ = z;
            if (_pathAt < _path.Count && _path[_pathAt].DistanceTo(X, Z) < 1.1) _pathAt++;
            if (_pathAt < _path.Count) { toX = _path[_pathAt].X; toZ = _path[_pathAt].Z; }

            double dx = toX - X, dz = toZ - Z, length = StableMath.Hypot(dx, dz), step = speed * dt * (World.IsMired(X, Z) ? 0.4 : 1);
            if (length == 0) length = 1;
            Yaw = GameMath.DampAngle(Yaw, GameMath.Heading(dx, dz), turn, dt);
            double nx = X + dx / length * step, nz = Z + dz / length * step;
            if (CanStand(nx, nz)) _stuck = Math.Max(0, _stuck - dt * 0.5);
            else if (TryDetour(dx, dz, length, step, out nx, out nz)) _stuck += dt;
            else _stuck += dt * 3;

            if (_stuck > 0.5 && World.Now > _nextSearch)
            {
                _nextSearch = World.Now + 1.5; _stuck = 0; _pathAt = 0;
                World.Paths.Find(X, Z, x, z, _isBlocked, _path);
            }
            Speed = StableMath.Hypot(nx - X, nz - Z) / dt;
            X = nx; Z = nz; Y = World.Physics.GroundHeight(nx, nz);
            return false;
        }

        private bool TryDetour(double dx, double dz, double length, double step, out double x, out double z)
        {
            foreach (double a in Detours)
            {
                double s = StableMath.Sin(a), c = StableMath.Cos(a);
                x = X + (dx * c + dz * s) / length * step; z = Z + (dz * c - dx * s) / length * step;
                if (CanStand(x, z)) return true;
            }
            x = X; z = Z;
            return false;
        }

        private void ClearPath() { _path.Clear(); _pathAt = 0; }

        internal bool CanStand(double x, double z)
        {
            // The river is no obstacle to what lives in it.
            bool isAtHome = Kind == CreatureKind.Marrow && World.IsRiver(x, z);
            if (!isAtHome && World.Physics.IsBlocked(x, z, Math.Min(1, Species.Radius))) return false;
            return !World.IsSanctuary(x, z) && !(Kind == CreatureKind.Voice && World.WardNear(x, z) != null);
        }
    }
}
