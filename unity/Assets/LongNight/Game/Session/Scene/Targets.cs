#nullable enable
using System.Collections.Generic;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>What the player could speak with, gather or strike at.</summary>
    public static class Targets
    {
        private const double Reach = 3.3;

        public static bool IsBeast(EntityKind kind) => kind == EntityKind.Hound || kind == EntityKind.Marrow || kind == EntityKind.Warden || kind == EntityKind.Voice || kind == EntityKind.Saint;

        /// <summary>A demon of a pack. It is no beast: it has no manner, no bar at the top of the screen and no music of its own.</summary>
        public static bool IsFiend(EntityKind kind) => FiendNature.KindOf(kind) != null;
        /// <summary>Whatever hunts and can be struck.</summary>
        public static bool IsFoe(EntityKind kind) => IsBeast(kind) || IsFiend(kind);

        public static CreatureKind CreatureOf(EntityKind beast)
        {
            switch (beast)
            {
                case EntityKind.Marrow: return CreatureKind.Marrow;
                case EntityKind.Warden: return CreatureKind.Warden;
                case EntityKind.Voice: return CreatureKind.Voice;
                case EntityKind.Saint: return CreatureKind.Saint;
                default: return CreatureKind.Hound;
            }
        }

        private static bool CanUse(in EntityState e)
        {
            switch (e.Kind)
            {
                case EntityKind.Npc: case EntityKind.Clue: case EntityKind.Gather: case EntityKind.Fire: case EntityKind.Grave: case EntityKind.Sign: return true;
                case EntityKind.Player: return e.Health <= 0;
                default: return false;
            }
        }

        /// <summary>The nearest thing to use. What lies ahead counts as a little nearer, and a fallen companion as much nearer.</summary>
        public static Remote? ToUse(Dictionary<int, Remote> remotes, in DrawnPose at, double aim)
        {
            Remote? best = null;
            double least = Reach, s = StableMath.Sin(aim), c = StableMath.Cos(aim);
            foreach (KeyValuePair<int, Remote> pair in remotes)
            {
                Remote r = pair.Value;
                if (!CanUse(r.State)) continue;
                double dx = r.Pose.X - at.X, dz = r.Pose.Z - at.Z, d = StableMath.Hypot(dx, dz);
                if (d > Reach) continue;
                if (dx * s + dz * c > 0) d -= 0.7;
                if (r.State.Kind == EntityKind.Player) d -= 1.5;
                // Graves and signs stand where other things lie.
                if (r.State.Kind == EntityKind.Grave) d += 0.5;
                if (d < least) { least = d; best = r; }
            }
            return best;
        }

        /// <summary>A companion counts as pointed at within so many metres of the mouse, or within so wide an angle of the stick.</summary>
        private const double ByPointer = 2.5, ByStick = 0.5;
        /// <summary>Somebody who is plainly meant but stands too far away is still found, so that the spell does not go to the caster in their place.</summary>
        private const double Farthest = Healing.SpellReach * 1.8;
        /// <summary>
        /// So near to the mouse, somebody is plainly meant even when they are whole. Their wound may have closed just before
        /// the press, and then it has to be refused, and not be spent on a scratch of her own.
        /// </summary>
        private const double Plainly = 1.2;

        /// <summary>
        /// The companion whom a Professor points at, or null when it is nobody and the spell is for herself. The wounded come
        /// first, then the fallen, since no spell lifts them, and then those who are whole. With the stick, which has only a
        /// direction, the whole are passed over.
        /// </summary>
        /// <param name="aim">A yaw of the rules, for the stick.</param>
        /// <param name="pointer">Where the mouse points on the ground, or null with a gamepad.</param>
        /// <param name="last">Whom she pointed at a moment ago. It takes a little more to turn away from them.</param>
        public static Remote? ToMend(Dictionary<int, Remote> remotes, in DrawnPose at, double aim, GroundPoint? pointer, int last)
        {
            Remote? best = null;
            double least = double.PositiveInfinity;
            foreach (KeyValuePair<int, Remote> pair in remotes)
            {
                Remote r = pair.Value;
                double health = r.State.Health ?? 1;
                bool isWhole = health >= 1;
                if (r.State.Kind != EntityKind.Player || (isWhole && pointer == null)) continue;
                double d = GameMath.Distance(r.Pose.X, r.Pose.Z, at.X, at.Z), off;
                if (pointer is GroundPoint p)
                {
                    off = p.DistanceTo(r.Pose.X, r.Pose.Z);
                    if (off > (isWhole && r.Id != last ? Plainly : ByPointer) || d > Farthest) continue;
                }
                else
                {
                    double angle = System.Math.Abs(GameMath.WrapAngle(GameMath.Heading(r.Pose.X - at.X, r.Pose.Z - at.Z) - aim));
                    if (angle > ByStick || d > Healing.SpellReach) continue;
                    off = angle * 4 + d * 0.02;
                }
                if (health <= 0) off += 10; else if (isWhole) off += 20;
                if (r.Id == last) off -= 0.4;
                if (off < least) { least = off; best = r; }
            }
            return best;
        }

        /// <summary>The nearest demon that can be seen, within a distance.</summary>
        public static Remote? NearestFiend(Dictionary<int, Remote> remotes, in DrawnPose at, double within, out double distance)
        {
            Remote? best = null;
            distance = double.PositiveInfinity;
            foreach (KeyValuePair<int, Remote> pair in remotes)
            {
                Remote r = pair.Value;
                if (!IsFiend(r.State.Kind) || r.State.Animation == "burn") continue;
                double d = GameMath.Distance(r.Pose.X, r.Pose.Z, at.X, at.Z);
                if (d < within && d < distance) { distance = d; best = r; }
            }
            return best;
        }

        /// <summary>The nearest beast within a distance.</summary>
        public static Remote? NearestBeast(Dictionary<int, Remote> remotes, in DrawnPose at, double within, out double distance)
        {
            Remote? best = null;
            distance = double.PositiveInfinity;
            foreach (KeyValuePair<int, Remote> pair in remotes)
            {
                Remote r = pair.Value;
                if (!IsBeast(r.State.Kind)) continue;
                double d = GameMath.Distance(r.Pose.X, r.Pose.Z, at.X, at.Z);
                if (d < within && d < distance) { distance = d; best = r; }
            }
            return best;
        }
    }
}
