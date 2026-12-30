#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>One creature: its body, its memory and the ways in which it can move. What it decides is in its states.</summary>
    public sealed class Beast
    {
        private const double AnyDirection = 6.283;
        /// <summary>Ways to slide around an obstacle, tried in this order.</summary>
        private static readonly double[] Detours = { 0.6, -0.6, 1.2, -1.2, 1.8, -1.8 };

        private readonly List<GroundPoint> _path = new List<GroundPoint>();
        private readonly Func<double, double, bool> _isBlocked;
        private int _pathAt;
        private double _nextSearch, _stuck;

        internal Beast(int id, Territory home, ICreatureWorld world)
        {
            Id = id; Home = home; World = world;
            Species = Species.Of(home.Creature);
            Health = Species.Health;
            States = new StateMachine<Beast>(this, Species.Initial);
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
        public double Speed { get; internal set; }
        public string Animation { get; private set; } = "";
        /// <summary>When the animation began.</summary>
        public double AnimationStart { get; private set; }
        /// <summary>Not sent to anyone, and cannot be struck.</summary>
        public bool Hidden { get; internal set; } = true;
        /// <summary>Not simulated at all.</summary>
        public bool Asleep { get; internal set; } = true;
        /// <summary>The player it is after, or 0.</summary>
        public int Target { get; internal set; }

        internal ICreatureWorld World { get; }
        internal Memory Memory { get; } = new Memory();
        /// <summary>What moves it: the nerve of a hound, the anger of a warden, or how often a voice has called.</summary>
        internal double Drive { get; set; }
        /// <summary>For use by the current state.</summary>
        internal double Timer { get; set; }
        /// <summary>For use by the current state.</summary>
        internal bool Flag { get; set; }
        internal GroundPoint? Goal { get; set; }

        // --- What it knows ---

        /// <summary>The player it is after, if they are still in the world.</summary>
        internal Prey? FindPrey()
        {
            IReadOnlyList<Prey> prey = World.Prey;
            for (int i = 0; i < prey.Count; i++) if (prey[i].Id == Target) return prey[i];
            return null;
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
                if (!p.IsOpen) continue;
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

        /// <summary>Makes a sound at a height above its feet.</summary>
        internal void Sound(string sound, double height, double volume) => World.PlaySound(sound, X, Y + height, Z, volume);

        internal void Face(Prey p, double dt, double rate = 6) => Yaw = GameMath.DampAngle(Yaw, GameMath.Heading(p.X - X, p.Z - Z), rate, dt);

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

            double dx = toX - X, dz = toZ - Z, length = StableMath.Hypot(dx, dz), step = speed * dt;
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

        private bool CanStand(double x, double z) =>
            !World.Physics.IsBlocked(x, z, Species.Radius) && !World.IsSanctuary(x, z) && !(Kind == CreatureKind.Voice && World.IsWarded(x, z));

        /// <summary>
        /// Somewhere to go next. Travellers inside the territory draw its creature towards them, but only to a
        /// cautious distance: what happens then is up to its senses.
        /// </summary>
        internal GroundPoint Roam(double near)
        {
            Rng random = World.Random;
            Prey? visitor = null;
            for (int i = 0; i < World.Prey.Count && visitor == null; i++) if (World.Prey[i].IsOpen && Home.Contains(World.Prey[i].X, World.Prey[i].Z)) visitor = World.Prey[i];
            if (visitor != null && random.Next() < 0.35 + World.Menace * 0.4)
            {
                for (int i = 0; i < 8; i++)
                {
                    double a = random.Next() * AnyDirection, d = 38 + random.Next() * 40, x = visitor.X + StableMath.Sin(a) * d, z = visitor.Z + StableMath.Cos(a) * d;
                    if (CanStand(x, z)) return new GroundPoint(x, z);
                }
            }
            return Wander(near);
        }

        /// <summary>A random place inside the territory where it can stand.</summary>
        private GroundPoint Wander(double near)
        {
            Rng random = World.Random;
            for (int i = 0; i < 12; i++)
            {
                double a = random.Next() * AnyDirection, d = 10 + random.Next() * near, x = X + StableMath.Sin(a) * d, z = Z + StableMath.Cos(a) * d;
                if (Home.Contains(x, z) && CanStand(x, z)) return new GroundPoint(x, z);
            }
            return new GroundPoint(Home.X, Home.Z);
        }

        /// <summary>Far from every player, only a rough position is kept up to date.</summary>
        internal void Drift(double dt)
        {
            if (Goal == null || DistanceTo(Goal.Value.X, Goal.Value.Z) < 3) Goal = Roam(90);
            GroundPoint goal = Goal.Value;
            double d = DistanceTo(goal.X, goal.Z);
            if (d == 0) d = 1;
            double step = Math.Min(d, (Kind == CreatureKind.Hound ? 4.6 : 2.4) * dt);
            X += (goal.X - X) / d * step; Z += (goal.Z - Z) / d * step; Y = World.Physics.GroundHeight(X, Z);
        }
    }
}
