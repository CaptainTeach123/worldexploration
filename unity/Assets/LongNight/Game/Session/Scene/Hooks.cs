#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>Where a Veteran shoots. How the chain hangs is in Hooks.Chain.cs. Without the engine, so that it can be tested.</summary>
    public static partial class Hooks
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

        private static readonly Crowd InLine = new Crowd(Hooking.Quarry);
        private static readonly Body Shoots = new Body();

        /// <summary>Whom a hook that flies along a yaw would meet first if everybody stood still, or null. It flies as the real one does, up and down with the ground.</summary>
        public static Remote? Meets(Dictionary<int, Remote> remotes, in DrawnPose at, double yaw, IPhysics physics)
        {
            double s = StableMath.Sin(yaw), c = StableMath.Cos(yaw);
            InLine.Clear();
            foreach (KeyValuePair<int, Remote> pair in remotes)
            {
                Remote r = pair.Value;
                if (!Targets.IsFoe(r.State.Kind) || !Throng.IsSolid(r.State)) continue;
                double dx = r.Pose.X - at.X, dz = r.Pose.Z - at.Z, along = dx * s + dz * c, aside = dx * c - dz * s;
                double radius = FiendNature.KindOf(r.State.Kind) is FiendKind kind ? FiendNature.Of(kind).Radius : Species.Of(Targets.CreatureOf(r.State.Kind)).Radius, wide = radius + Hooking.Width;
                if (along <= 0 || along - wide > Hooking.Reach || Math.Abs(aside) >= wide) continue;
                InLine.Add(new Bulk { Id = pair.Key, X = r.Pose.X, Z = r.Pose.Z, Radius = radius });
            }
            if (InLine.Count == 0) return null;
            Shoots.X = at.X; Shoots.Y = at.Y; Shoots.Z = at.Z;
            return remotes.TryGetValue(Grapple.Foretell(Shoots, yaw, physics, InLine), out Remote? first) ? first : null;
        }
    }
}
