#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>One body near a player, as solid as its weight. Metres and seconds.</summary>
    public struct Bulk
    {
        public int Id;
        public double X, Z, VelocityX, VelocityZ, Radius, Weight;
        /// <summary>It leans on whoever it touches. Otherwise it is only in the way.</summary>
        public bool Presses;

        /// <summary>Small enough to be walked aside, run down and leapt through.</summary>
        public bool IsSmall => Weight < Bodies.Leader;
    }

    /// <summary>
    /// How much each body weighs against another, and what a press can do. Whoever is lighter gives way more. No touch
    /// of any foe ever harms: only a blow does that was announced.
    /// </summary>
    public static class Bodies
    {
        public const double Ribling = 0.5, Murmur = 0.7, Leader = 3, Great = 8;
        public const double Standing = 1, Guarding = 2, Running = 1.6;

        /// <summary>Metres per second at which one, two, and three or more small bodies move somebody who stands. Nothing small ever moves them faster.</summary>
        public const double PressOne = 0.4, PressTwo = 0.8, PressMost = 1.3;
        /// <summary>What a raised guard leaves of a press.</summary>
        public const double PressGuarded = 0.5;
        /// <summary>The pace that is left to somebody who walks into one, two, and three or more of them.</summary>
        public const double PaceOne = 0.75, PaceTwo = 0.5, PaceLeast = 0.33;
        /// <summary>The most that a press takes of the pace of somebody who walks against it. So they always get somewhere.</summary>
        internal const double PressAgainst = 0.7;
        /// <summary>Breath for each second of shouldering through one body at a run: about two for each that is passed.</summary>
        internal const double ShoulderBreath = 11;
        /// <summary>Metres by which a run, and a dodge, throw a small one aside, and seconds for which it stumbles.</summary>
        internal const double ShoulderThrow = 0.8, DodgeThrow = 1.5, Stumble = 0.3;
        /// <summary>A small one that has lost this share of its full health in blows reels and leans no more, and so many metres is one thrown by a heavy stroke. The client foretells both.</summary>
        public const double FootingShare = 0.4, HeavyThrow = 1.5;
        /// <summary>Whoever has moved less than the last number of metres in so many seconds, although they wanted to, may dodge without breath and through everything but a great beast.</summary>
        public const double HemmedTime = 1.5, HemmedMove = 0.5;

        /// <summary>Whether two stand on the same ground, and not one on the bridge and the other in the river below it.</summary>
        public static bool AreLevel(double y, double other) => Math.Abs(y - other) < 2.5;

        /// <summary>From how near a body counts as touching, and how gently that begins, so that a centimetre decides nothing.</summary>
        internal const double Touch = 0.25;
        /// <summary>The fastest at which two bodies that share a place are moved apart: by something small, and by something large.</summary>
        internal const double EaseSmall = 1.3, EaseLarge = 4;

        /// <summary>
        /// Where a small one goes under whoever walks, runs or leaps into it, in one step. The server moves it so, and the
        /// client foretells it with the same numbers.
        /// </summary>
        /// <param name="moveX">Metres in this step.</param>
        /// <param name="throwX">Direction and metres of a throw, when a run or a dodge throws it. Otherwise 0.</param>
        /// <returns>Whether they touch at all.</returns>
        public static bool GiveWay(Body b, int id, double x, double z, double radius, double weight, out double moveX, out double moveZ, out double throwX, out double throwZ)
        {
            moveX = moveZ = throwX = throwZ = 0;
            double dx = x - b.X, dz = z - b.Z, wanted = radius + Moving.Radius, d2 = dx * dx + dz * dz, reach = wanted + 0.08;
            if (d2 >= reach * reach) return false;
            double d = Math.Sqrt(d2);
            if (d < 1e-6) { dx = StableMath.Sin(id); dz = StableMath.Cos(id); } else { dx /= d; dz /= d; }
            double own = WeightOf(b), into = b.VelocityX * dx + b.VelocityZ * dz;
            if (weight < Leader && into > 0.5)
            {
                // To the side on which it stands already, and not straight ahead of whoever comes.
                double sideX = dz, sideZ = -dx;
                if (b.VelocityX * sideX + b.VelocityZ * sideZ > 0) { sideX = -sideX; sideZ = -sideZ; }
                bool leaps = IsLeaping(b);
                if (leaps || IsRunning(b))
                {
                    double metres = (leaps ? DodgeThrow : ShoulderThrow) * Callings.Get(b.Calling).Push;
                    throwX = (dx * 0.6 + sideX * 0.8) * metres; throwZ = (dz * 0.6 + sideZ * 0.8) * metres;
                    return true;
                }
                moveX = (dx * into * 0.9 + sideX * into * 0.35) * Simulation.Step; moveZ = (dz * into * 0.9 + sideZ * into * 0.35) * Simulation.Step;
            }
            double over = Math.Min((wanted - d) * own / (own + weight), 6 * Simulation.Step);
            if (over > 0) { moveX += dx * over; moveZ += dz * over; }
            return true;
        }

        /// <summary>What somebody weighs at this moment.</summary>
        public static double WeightOf(Body b) => Stance(b) * Callings.Get(b.Calling).Push;

        /// <summary>Goes through small ones, whether by a leap or at the end of a chain.</summary>
        internal static bool IsLeaping(Body b) => b.Action == ActionId.Dodge || b.Action == ActionId.Haul;
        private static bool IsRunning(Body b) => b.Action == ActionId.Move && Stance(b) == Running;

        private static double Stance(Body b) =>
            b.Action == ActionId.Block ? Guarding : IsLeaping(b) || (b.Action == ActionId.Move && (b.Held & Buttons.Sprint) != 0 && b.Speed > Moving.Travel * 0.6) ? Running : Standing;
    }

    /// <summary>
    /// The foes around one player at the moment of one step, always in the order of their ids, so that server and client
    /// add up the same numbers in the same order. The server gives the true places, and the client what it expects them to
    /// be. An empty crowd changes nothing of a step, to the last bit.
    /// </summary>
    public sealed class Crowd
    {
        /// <summary>Whoever is further away cannot matter within a step.</summary>
        public const double Reach = 4;
        private const int Touching = 48;

        private Bulk[] _all;

        /// <param name="most">So many find room in it. The hook looks much further than bodies touch, and so needs more.</param>
        public Crowd(int most = Touching) => _all = new Bulk[most];

        public int Count { get; private set; }
        public ref Bulk this[int place] => ref _all[place];

        /// <summary>More were near than there is room for. Whoever fills it then takes only those who are nearer, so that nobody who touches is ever left out.</summary>
        public bool IsTooMuch { get; private set; }

        public void Clear() { Count = 0; IsTooMuch = false; }

        public void Add(in Bulk one)
        {
            if (Count == _all.Length) { IsTooMuch = true; return; }
            int at = Count++;
            for (; at > 0 && _all[at - 1].Id > one.Id; at--) _all[at] = _all[at - 1];
            _all[at] = one;
        }

        public void CopyFrom(Crowd other) { if (other.Count > _all.Length) _all = new Bulk[other._all.Length]; Count = other.Count; IsTooMuch = other.IsTooMuch; Array.Copy(other._all, _all, Count); }

        /// <summary>What the bodies around somebody do to one step.</summary>
        internal struct Pressure
        {
            /// <summary>How many small ones stand in the way, with parts of one for those that are hardly touched. A guard and a run feel fewer.</summary>
            public double InTheWay;
            /// <summary>Metres by which the body is moved in this step, whatever it does by itself.</summary>
            public double MoveX, MoveZ;
            public bool Touches;
        }

        /// <summary>1 where two circles meet, falling to 0 a little further out.</summary>
        internal static double Nearness(double gap) => gap <= 0 ? 1 : gap >= Bodies.Touch ? 0 : 1 - gap / Bodies.Touch;

        /// <summary>Works out how the crowd leans on a body that wants to go one way.</summary>
        /// <param name="wayX">Unit direction in which it wants to go, or 0.</param>
        /// <param name="pace">Metres per second at which it wants to. Infinity for a stroke, which holds nobody against a press.</param>
        internal Pressure On(Body b, double wayX, double wayZ, double pace)
        {
            var p = new Pressure();
            double weight = Bodies.WeightOf(b), dt = Simulation.Step;
            bool leaps = Bodies.IsLeaping(b), breaks = b.Action == ActionId.Dodge && b.Hemmed >= Bodies.HemmedTime;
            double pressing = 0, leanX = 0, leanZ = 0, easeX = 0, easeZ = 0, heavyX = 0, heavyZ = 0;
            for (int i = 0; i < Count; i++)
            {
                ref readonly Bulk f = ref _all[i];
                bool isGreat = f.Weight >= Bodies.Great;
                if ((leaps && f.IsSmall) || (breaks && !isGreat)) continue;
                double dx = b.X - f.X, dz = b.Z - f.Z, d = StableMath.Hypot(dx, dz), gap = d - f.Radius - Moving.Radius;
                if (gap >= Bodies.Touch) continue;
                p.Touches = true;
                // Exactly in one place: each goes its own way, the same on both sides.
                if (d < 1e-6) { dx = StableMath.Sin(f.Id); dz = StableMath.Cos(f.Id); } else { dx /= d; dz /= d; }
                double near = Nearness(gap), over = Math.Max(0, -gap) * (f.Weight / (f.Weight + weight));
                if (!f.IsSmall) { heavyX += dx * over; heavyZ += dz * over; continue; }
                p.InTheWay += near * GameMath.Clamp(-(dx * wayX + dz * wayZ) * 2);
                if (f.Presses) { pressing += near; leanX += dx * near; leanZ += dz * near; }
                easeX += dx * over; easeZ += dz * over;
            }
            if (!p.Touches) return p;
            p.InTheWay /= weight;

            double pushX = 0, pushZ = 0;
            if (pressing > 0)
            {
                double speed = pressing <= 1 ? Bodies.PressOne * pressing : pressing <= 2 ? Bodies.PressOne + (Bodies.PressTwo - Bodies.PressOne) * (pressing - 1) : Bodies.PressTwo + (Bodies.PressMost - Bodies.PressTwo) * Math.Min(1, pressing - 2);
                // Three who stand side by side push as one. Those who lean from opposite sides hold somebody where they are.
                double lean = StableMath.Hypot(leanX, leanZ), together = Math.Min(1, lean / pressing * 1.5);
                speed *= b.Action == ActionId.Block ? Bodies.PressGuarded / Callings.Get(b.Calling).Push : 1 / weight;
                if (lean > 1e-9) { pushX = leanX / lean * together * speed * dt; pushZ = leanZ / lean * together * speed * dt; }
            }
            pushX += easeX * 0.4; pushZ += easeZ * 0.4;
            Limit(ref pushX, ref pushZ, Bodies.EaseSmall * dt);
            double against = -(pushX * wayX + pushZ * wayZ), most = pace * dt * PaceIn(p.InTheWay) * Bodies.PressAgainst;
            if (against > most) { pushX += wayX * (against - most); pushZ += wayZ * (against - most); }
            heavyX *= 0.6; heavyZ *= 0.6;
            Limit(ref heavyX, ref heavyZ, Bodies.EaseLarge * dt);
            p.MoveX = pushX + heavyX; p.MoveZ = pushZ + heavyZ;
            return p;
        }

        private static void Limit(ref double x, ref double z, double most)
        {
            double length = StableMath.Hypot(x, z);
            if (length > most) { x *= most / length; z *= most / length; }
        }

        /// <summary>The share of their pace that is left to somebody with so many before them.</summary>
        internal static double PaceIn(double inTheWay)
        {
            if (inTheWay <= 0) return 1;
            if (inTheWay <= 1) return 1 - (1 - Bodies.PaceOne) * inTheWay;
            if (inTheWay <= 2) return Bodies.PaceOne - (Bodies.PaceOne - Bodies.PaceTwo) * (inTheWay - 1);
            return Bodies.PaceTwo - (Bodies.PaceTwo - Bodies.PaceLeast) * Math.Min(1, inTheWay - 2);
        }

        /// <summary>Takes away the part of a velocity that runs into something too large to be moved. What runs along it is left.</summary>
        internal void Halt(Body b)
        {
            for (int i = 0; i < Count; i++)
            {
                ref readonly Bulk f = ref _all[i];
                if (f.IsSmall || (b.Action == ActionId.Dodge && b.Hemmed >= Bodies.HemmedTime && f.Weight < Bodies.Great)) continue;
                double dx = f.X - b.X, dz = f.Z - b.Z, d = StableMath.Hypot(dx, dz), gap = d - f.Radius - Moving.Radius;
                if (d < 1e-6) continue;
                dx /= d; dz /= d;
                // As fast as would just reach it in this step, and no faster than it goes away by itself.
                double into = b.VelocityX * dx + b.VelocityZ * dz, most = Math.Max(0, gap) / Simulation.Step + Math.Max(0, f.VelocityX * dx + f.VelocityZ * dz);
                if (into <= most) continue;
                b.VelocityX -= dx * (into - most); b.VelocityZ -= dz * (into - most);
            }
        }
    }
}
