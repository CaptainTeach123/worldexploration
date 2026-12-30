#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules.Tests
{
    /// <summary>
    /// The townsfolk of the browser version, who wander about their places and vanish at nightfall. The Unity version
    /// has <see cref="TownFolk"/> instead. They live on here because its recordings of nights, trade and cooking hold
    /// their positions and the random numbers that they draw.
    /// How they move: they move on every tick, so that snapshots show them advancing evenly. They turn before
    /// they walk, walk the way they face, ease in and out of each stop, and give way to people and to one another.
    /// </summary>
    internal sealed class BrowserTown : ITown
    {
        private const double PersonalSpace = 1.9;
        /// <summary>Beyond this nobody can see them, and they run at a fifth of the rate.</summary>
        private const double FarAway = 120;
        private const int FarRate = 5;

        private IReadOnlyList<Townsperson> _people = new List<Townsperson>();
        private readonly List<ServerPlayer> _players;
        private readonly IPhysics _physics;
        private readonly Rng _random;

        public BrowserTown(GameServer world, List<ServerPlayer> players, Rng random)
        {
            _players = players; _physics = world.Physics; _random = random; Residents = People.In(world.Map);
        }

        public IReadOnlyList<PersonInfo> Residents { get; }
        public TownState? State => null;
        public int Version => 0;
        public int UsualEvery => 1;
        public void Begin(IReadOnlyList<Townsperson> people) => _people = people;
        public TownLine? Topic(ServerPlayer p, Townsperson n) => null;

        /// <summary>Somebody said something. A longer line takes longer to say.</summary>
        public void Speak(Townsperson n, int textLength, double now)
        {
            n.TalkUntil = now + GameMath.Clamp(textLength * 0.065, 2, 9);
            double nearest = 9;
            foreach (ServerPlayer p in _players)
            {
                double d = GameMath.Distance(p.Body.X, p.Body.Z, n.X, n.Z);
                if (d < nearest) { nearest = d; n.TalkTo = p.Id; }
            }
        }

        public void Step(double dt, double now, long tick, DayClock clock)
        {
            bool night = clock.Phase == DayPhase.Night;
            foreach (Townsperson n in _people)
            {
                ServerPlayer? visitor = Nearest(n, out double near);
                // Nobody fades from the street in front of a traveller.
                n.Indoors = night && n.Info.GoesIndoors && (n.Indoors || near > 28);
                if (n.Indoors) { n.Speed = 0; n.Goal = null; continue; }
                double step = dt;
                if (near > FarAway)
                {
                    if ((tick + n.Id) % FarRate != 0) continue;
                    step = dt * FarRate;
                }
                Step(n, step, now, visitor, near);
            }
        }

        /// <summary>What somebody means to do this tick, before others get in the way.</summary>
        private struct Intent
        {
            public double Facing, Pace;
            /// <summary>Metres left to the goal.</summary>
            public double Left;
            public double AsideX, AsideZ;
            /// <summary>A traveller does not wait, so people step smartly out of the way.</summary>
            public bool Hurry;
        }

        private void Step(Townsperson n, double dt, double now, ServerPlayer? visitor, double near)
        {
            bool talking = n.TalkUntil > now;
            n.Wait -= dt;
            ServerPlayer? company = talking ? Find(n.TalkTo) ?? visitor : visitor;
            var intent = new Intent { Facing = n.FacingWhenIdle };
            if (company != null && (talking ? near < 9 : near < 2.4))
            {
                intent.Facing = n.FacingWhenIdle = GameMath.Heading(company.Body.X - n.X, company.Body.Z - n.Z);
                n.Wait = Math.Max(n.Wait, 1.2);
            }
            else ChooseGoal(n, dt, near, ref intent);

            bool mayWalk = company == null || (near >= 2.4 && !talking);
            if (n.Goal != null) HeadForGoal(n, mayWalk, ref intent);
            GiveWay(n, visitor != null && near < 2, ref intent);
            double turnLeft = TurnAndPace(n, dt, ref intent);
            Move(n, dt, intent);
            GiveUpWhenStuck(n, dt, near, intent.Pace, turnLeft);
        }

        private void ChooseGoal(Townsperson n, double dt, double near, ref Intent intent)
        {
            PersonInfo info = n.Info;
            if (info.Roam == 0)
            {
                double fromPost = GameMath.Distance(n.X, n.Z, info.X, info.Z);
                if (fromPost > 0.2 && n.Goal == null && near > 1.2) n.Goal = new GroundPoint(info.X, info.Z);
                else if (n.Goal == null) intent.Facing = n.FacingWhenIdle = info.Yaw;
            }
            else if (n.Goal == null && n.Wait < 0)
            {
                double a = _random.Next() * 6.283, r = Math.Sqrt(_random.Next()) * info.Roam, x = info.X + StableMath.Sin(a) * r, z = info.Z + StableMath.Cos(a) * r;
                bool good = GameMath.Distance(x, z, n.X, n.Z) > 1.8 && !_physics.IsBlocked(x, z, 0.55) && _physics.IsOpenWay(n.X, n.Z, x, z) && !IsTaken(n, x, z);
                if (good) n.Goal = new GroundPoint(x, z); else n.Wait = 0.4;
            }
            else if (n.Goal == null && n.Wait > 1.5 && _random.Next() < dt * 0.09)
            {
                // Look at something else for a while. The turn begins on the next tick.
                n.FacingWhenIdle = GameMath.WrapAngle(n.Yaw + (_random.Next() - 0.5) * 1.9);
            }
        }

        private bool IsTaken(Townsperson n, double x, double z)
        {
            foreach (Townsperson o in _people)
                if (o != n && !o.Indoors && GameMath.Distance(o.Goal?.X ?? o.X, o.Goal?.Z ?? o.Z, x, z) < 1.3) return true;
            return false;
        }

        private void HeadForGoal(Townsperson n, bool mayWalk, ref Intent intent)
        {
            GroundPoint goal = n.Goal!.Value;
            intent.Left = goal.DistanceTo(n.X, n.Z);
            if (intent.Left < 0.22 || (intent.Left < 0.6 && n.Speed < 0.08 && n.Stuck > 0.5))
            {
                n.Goal = null; n.Stuck = 0; n.Wait = 3 + _random.Next() * 9;
                intent.Facing = n.FacingWhenIdle = n.Info.Roam != 0 ? GameMath.WrapAngle(n.Yaw + (_random.Next() - 0.5) * 0.8) : n.Info.Yaw;
            }
            else if (mayWalk)
            {
                double stride = 0.92 + n.Info.Look * 37 % 11 * 0.022;
                intent.Facing = GameMath.Heading(goal.X - n.X, goal.Z - n.Z);
                intent.Pace = Math.Min(stride, Math.Sqrt(2 * 1.1 * Math.Max(0, intent.Left - 0.14)) + 0.08);
            }
        }

        /// <summary>Slows behind someone, passes on the right, and moves aside when somebody stands too close.</summary>
        private void GiveWay(Townsperson n, bool playersClose, ref Intent intent)
        {
            double forwardX = StableMath.Sin(n.Yaw), forwardZ = StableMath.Cos(n.Yaw);
            foreach (Townsperson o in _people)
                if (o != n && !o.Indoors) Avoid(n, o.X, o.Z, 0.72, n.Info.Roam != 0 || o.Info.Roam == 0, false, forwardX, forwardZ, ref intent);
            if (!playersClose) return;
            foreach (ServerPlayer p in _players)
                if (p.Health > 0) Avoid(n, p.Body.X, p.Body.Z, 0.78, true, true, forwardX, forwardZ, ref intent);
        }

        private static void Avoid(Townsperson n, double x, double z, double room, bool yields, bool hurry, double forwardX, double forwardZ, ref Intent intent)
        {
            double dx = x - n.X, dz = z - n.Z, d = StableMath.Hypot(dx, dz);
            if (d > PersonalSpace || d < 1e-4) return;
            double ahead = (dx * forwardX + dz * forwardZ) / d;
            if (intent.Pace > 0 && ahead > 0.45 && intent.Left > d - 0.4)
            {
                intent.Pace *= GameMath.Clamp((d - 0.7) / 0.7);
                intent.Facing -= 0.75 * GameMath.Clamp((PersonalSpace - d) / 1.1);
            }
            if (!yields || d >= room) return;
            intent.Hurry |= hurry;
            double push = (room - d) * (hurry ? 4.5 : 2.4) / d;
            intent.AsideX -= dx * push; intent.AsideZ -= dz * push;
        }

        /// <summary>Turns first. The feet follow once the body faces the way it means to go. Returns how far there was to turn.</summary>
        private static double TurnAndPace(Townsperson n, double dt, ref Intent intent)
        {
            double turn = GameMath.WrapAngle(intent.Facing - n.Yaw), rate = Math.Abs(turn) < 0.02 ? 0 : GameMath.Clamp(turn * 3.6, -2.5, 2.5);
            n.TurnSpeed += (rate - n.TurnSpeed) * Math.Min(1, dt * 9);
            n.Yaw = GameMath.WrapAngle(n.Yaw + n.TurnSpeed * dt);
            intent.Pace *= GameMath.Clamp((StableMath.Cos(turn) - 0.35) / 0.5);
            n.Speed += GameMath.Clamp(intent.Pace - n.Speed, -2 * dt, 1.3 * dt);
            if (n.Speed < 0.02 && intent.Pace == 0) n.Speed = 0;
            return turn;
        }

        private void Move(Townsperson n, double dt, in Intent intent)
        {
            double push = StableMath.Hypot(intent.AsideX, intent.AsideZ), most = intent.Hurry ? 1.5 : 0.55, limit = push > most ? most / push : 1;
            double mx = (StableMath.Sin(n.Yaw) * n.Speed + intent.AsideX * limit) * dt, mz = (StableMath.Cos(n.Yaw) * n.Speed + intent.AsideZ * limit) * dt;
            if (mx == 0 && mz == 0) return;
            double x = n.X + mx, z = n.Z + mz;
            // Somebody already pressed against a wall may always move, or they would never get free.
            if (_physics.IsBlocked(n.X, n.Z, 0.3) || !_physics.IsBlocked(x, z, 0.3)) { n.X = x; n.Z = z; n.Y = _physics.GroundHeight(x, z); }
            else if (n.Goal != null) { n.Goal = null; n.Wait = 0.6 + _random.Next(); n.FacingWhenIdle = n.Yaw; n.Speed = 0; }
        }

        private void GiveUpWhenStuck(Townsperson n, double dt, double near, double pace, double turnLeft)
        {
            if (n.Goal != null && pace < 0.15 && Math.Abs(turnLeft) < 0.6 && near > 2.4)
            {
                n.Stuck += dt;
                if (n.Stuck > 2.2) { n.Goal = null; n.Stuck = 0; n.Wait = 0.5 + _random.Next() * 2; n.FacingWhenIdle = n.Yaw; }
            }
            else if (pace > 0.3) n.Stuck = 0;
        }

        private ServerPlayer? Nearest(Townsperson n, out double distance)
        {
            ServerPlayer? nearest = null;
            distance = double.PositiveInfinity;
            foreach (ServerPlayer p in _players)
            {
                double d = GameMath.Distance(p.Body.X, p.Body.Z, n.X, n.Z);
                if (d < distance) { distance = d; nearest = p; }
            }
            return nearest;
        }

        private ServerPlayer? Find(int id)
        {
            foreach (ServerPlayer p in _players) if (p.Id == id) return p;
            return null;
        }
    }
}
