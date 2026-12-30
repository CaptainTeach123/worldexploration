#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>How much of a crowd somebody walks into, for the way in which they carry themselves. It decides nothing.</summary>
    public static class Jostle
    {
        /// <summary>Metres between two skins at which a body begins to brace itself.</summary>
        private const double Near = 0.5;

        /// <param name="vx">Metres per second along X, and <paramref name="vz"/> along Z.</param>
        /// <returns>0 when nobody small is in the way, and 1 for one body straight ahead or several on either side.</returns>
        public static float On(Dictionary<int, Remote> remotes, double x, double z, double vx, double vz)
        {
            double speed = StableMath.Hypot(vx, vz), sum = 0;
            if (speed < 0.5) return 0;
            foreach (KeyValuePair<int, Remote> pair in remotes)
            {
                Remote r = pair.Value;
                if (!(FiendNature.KindOf(r.State.Kind) is FiendKind kind) || !Throng.IsSolid(r.State)) continue;
                FiendNature n = FiendNature.Of(kind);
                double dx = r.Pose.X - x, dz = r.Pose.Z - z, d = Math.Max(0.01, StableMath.Hypot(dx, dz)), gap = d - n.Radius - Moving.Radius;
                if (gap > Near || n.Weight >= Bodies.Leader) continue;
                sum += Math.Max(0, (dx * vx + dz * vz) / (d * speed)) * GameMath.Clamp(1.25 * (1 - gap / Near));
            }
            return (float)Math.Min(1, sum);
        }
    }
}
