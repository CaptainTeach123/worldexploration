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
