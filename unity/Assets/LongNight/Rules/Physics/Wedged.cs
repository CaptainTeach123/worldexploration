#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>A save can be older than the world. Whoever wakes between a house and a tower that was not there before is set down beside it.</summary>
    public static class Wedged
    {
        private const double Step = 0.05, Enough = 0.5;

        /// <summary>True when somebody at the place gets no further than half a metre in any direction.</summary>
        public static bool Is(IPhysics physics, double x, double y, double z)
        {
            for (int way = 0; way < 16; way++)
            {
                double a = way * Math.PI / 8, px = x, py = y, pz = z;
                for (int i = 0; i < 30; i++) physics.MoveCapsule(ref px, ref py, ref pz, StableMath.Sin(a) * Step, -0.02, StableMath.Cos(a) * Step);
                if ((px - x) * (px - x) + (pz - z) * (pz - z) > Enough * Enough) return false;
            }
            return true;
        }

        /// <summary>Moves a wedged place to the nearest one, within four metres, from which somebody can walk away. Any other stays as it is.</summary>
        public static void Free(IPhysics physics, ref double x, double y, ref double z)
        {
            if (!Is(physics, x, y, z)) return;
            for (double r = 0.25; r <= 4; r += 0.25)
            {
                for (int way = 0; way < 16; way++)
                {
                    double a = way * Math.PI / 8, px = x + StableMath.Sin(a) * r, pz = z + StableMath.Cos(a) * r;
                    if (physics.IsBlocked(px, pz, Moving.Radius + 0.05) || Math.Abs(physics.GroundHeight(px, pz) - y) > 1.5 || Is(physics, px, physics.GroundHeight(px, pz), pz)) continue;
                    x = px; z = pz;
                    return;
                }
            }
        }
    }
}
