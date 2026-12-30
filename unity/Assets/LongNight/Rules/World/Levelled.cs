#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>
    /// Ground that was levelled before somebody built on it. The browser game sets two buildings on a slope, so that their
    /// floor lies up to 1.3 m off the land. tools/unity/dressing/level.ts holds the same numbers. The world of the
    /// recordings knows nothing of it.
    /// </summary>
    internal static class Levelled
    {
        private readonly struct Pad
        {
            public readonly double X, Z, Sin, Cos, Y, HalfX, HalfZ, Soft;
            public Pad(double x, double z, double yaw, double y, double halfX, double halfZ, double soft)
            {
                X = x; Z = z; Sin = StableMath.Sin(yaw); Cos = StableMath.Cos(yaw); Y = y; HalfX = halfX; HalfZ = halfZ; Soft = soft;
            }
        }

        private static readonly Pad[] s_pads =
        {
            // The hermit's cottage.
            new Pad(338.0341, -1055.8227, -2.0007, 27.2029, 7.5, 7, 4.5),
            // The ruined chapel.
            new Pad(33.807, -2899.3931, -0.2557, 41.0662, 6.4, 15.2, 5),
        };

        /// <summary>What the old game set on the slope goes up or down with the ground.</summary>
        public static double Shift(double x, double z, LandTerrain land)
        {
            foreach (Pad p in s_pads)
            {
                double reach = p.HalfX + p.HalfZ + p.Soft;
                if (Math.Abs(x - p.X) > reach || Math.Abs(z - p.Z) > reach) continue;
                double h = land.Height(x, z);
                return Height(x, z, h) - h;
            }
            return 0;
        }

        /// <summary>The height of the ground where the bare land has the height <paramref name="h"/>.</summary>
        public static double Height(double x, double z, double h)
        {
            foreach (Pad p in s_pads)
            {
                double dx = x - p.X, dz = z - p.Z, reach = p.HalfX + p.HalfZ + p.Soft;
                if (Math.Abs(dx) > reach || Math.Abs(dz) > reach) continue;
                double ox = Math.Max(0, Math.Abs(dx * p.Cos - dz * p.Sin) - p.HalfX), oz = Math.Max(0, Math.Abs(dx * p.Sin + dz * p.Cos) - p.HalfZ), d = Math.Sqrt(ox * ox + oz * oz);
                if (d >= p.Soft) continue;
                double t = d / p.Soft;
                h = p.Y + (h - p.Y) * (t * t * (3 - 2 * t));
            }
            return h;
        }
    }
}
