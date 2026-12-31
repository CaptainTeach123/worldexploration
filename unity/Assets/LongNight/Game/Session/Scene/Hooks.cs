#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>Where a Veteran shoots, and how the chain hangs. Without the engine, so that it can be tested.</summary>
    public static class Hooks
    {
        /// <summary>A foe so near to the mouse is plainly meant. For the stick, which has only a direction: so wide an angle.</summary>
        private const double ByPointer = 1.5, ByStick = 0.4;

        /// <summary>
        /// The yaw along which he should shoot. When somebody is plainly meant, it goes to where they will be when it
        /// arrives. Otherwise it goes where he aims, and nowhere else.
        /// </summary>
        /// <param name="aim">A yaw of the rules.</param>
        /// <param name="pointer">Where the mouse points on the ground, or null with a gamepad.</param>
        /// <param name="helps">Whether a gamepad is helped to aim.</param>
        public static double Aim(Dictionary<int, Remote> remotes, in DrawnPose at, double aim, GroundPoint? pointer, bool helps)
        {
            Remote? best = null;
            double least = double.PositiveInfinity;
            foreach (KeyValuePair<int, Remote> pair in remotes)
            {
                Remote r = pair.Value;
                if (!Targets.IsFoe(r.State.Kind) || !Throng.IsSolid(r.State)) continue;
                double dx = r.Pose.X - at.X, dz = r.Pose.Z - at.Z, d = StableMath.Hypot(dx, dz), off;
                if (d > Hooking.Reach + 1 || d < 0.3) continue;
                if (pointer is GroundPoint p) { off = p.DistanceTo(r.Pose.X, r.Pose.Z); if (off > ByPointer) continue; }
                else
                {
                    if (!helps) continue;
                    double angle = Math.Abs(GameMath.WrapAngle(GameMath.Heading(dx, dz) - aim));
                    if (angle > ByStick) continue;
                    off = angle * 6 + d * 0.05;
                }
                if (off < least) { least = off; best = r; }
            }
            if (best == null) return aim;
            double far = GameMath.Distance(best.Pose.X, best.Pose.Z, at.X, at.Z), time = Hooking.Leaves + far / Hooking.Speed;
            // Nobody keeps going for ever as they go now.
            time = Math.Min(time, 0.5);
            return GameMath.Heading(best.Pose.X + best.VelocityX * time - at.X, best.Pose.Z + best.VelocityZ * time - at.Z);
        }

        /// <summary>Whom a hook that flies along a yaw would meet first if everybody stood still, or null.</summary>
        public static Remote? Meets(Dictionary<int, Remote> remotes, in DrawnPose at, double yaw, IPhysics physics)
        {
            double s = StableMath.Sin(yaw), c = StableMath.Cos(yaw), nearest = Hooking.Reach;
            Remote? first = null;
            foreach (KeyValuePair<int, Remote> pair in remotes)
            {
                Remote r = pair.Value;
                if (!Targets.IsFoe(r.State.Kind) || !Throng.IsSolid(r.State)) continue;
                double dx = r.Pose.X - at.X, dz = r.Pose.Z - at.Z, along = dx * s + dz * c, aside = dx * c - dz * s;
                double radius = FiendNature.KindOf(r.State.Kind) is FiendKind kind ? FiendNature.Of(kind).Radius : Species.Of(Targets.CreatureOf(r.State.Kind)).Radius, wide = radius + Hooking.Width;
                if (along <= 0 || Math.Abs(aside) >= wide) continue;
                double meets = Math.Max(0, along - Math.Sqrt(wide * wide - aside * aside));
                if (meets >= nearest || !Grapple.IsOpen(physics, at.X + s * meets, at.Y + 1.2, at.Z + c * meets, r.Pose.X, r.Pose.Z, radius)) continue;
                nearest = meets; first = r;
            }
            return first != null && physics.Raycast(at.X, at.Y + 1.2, at.Z, s, 0, c, nearest) >= nearest - 1e-6 ? first : null;
        }

        /// <summary>
        /// How far a chain hangs through in its middle, in metres. It is slack while the hook flies out and when it runs back,
        /// and straight as soon as something pulls at the other end.
        /// </summary>
        /// <param name="tension">0 for slack, 1 for taut.</param>
        public static double Sag(double length, double tension) => Math.Min(1.1, 0.10 * length) * (1 - GameMath.Clamp(tension));

        /// <summary>One point of the chain, from the arm at 0 to the hook at 1: how far below the straight line, and how far to the side it sways.</summary>
        public static (double Down, double Aside) Hangs(double part, double length, double tension, double time)
        {
            double bow = 4 * part * (1 - part), slack = 1 - GameMath.Clamp(tension);
            // A chain that is let out in a hurry runs in waves, and one that has just been pulled tight sings a little.
            double wave = Math.Sin(part * length * 1.9 - time * 26) * 0.07 * slack * Math.Min(1, length / 3) * bow, song = Math.Sin(part * Math.PI * 3) * Math.Sin(time * 90) * 0.02 * GameMath.Clamp(tension) * Math.Exp(-time * 6);
            return (Sag(length, tension) * bow + song, wave);
        }
    }
}
