#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>Small deterministic helpers shared by the server and every client.</summary>
    public static class GameMath
    {
        public const double Tau = Math.PI * 2;

        public static double Clamp(double v, double lo = 0, double hi = 1) => v < lo ? lo : v > hi ? hi : v;

        public static double Lerp(double a, double b, double t) => a + (b - a) * t;

        /// <summary>Eases from 0 at <paramref name="a"/> to 1 at <paramref name="b"/>. The ends may be given in either order.</summary>
        public static double SmoothStep(double a, double b, double v)
        {
            double t = Clamp((v - a) / (b - a));
            return t * t * (3 - 2 * t);
        }

        /// <summary>Brings an angle into -π..π.</summary>
        public static double WrapAngle(double a)
        {
            a = (a + Math.PI) % Tau;
            return a < 0 ? a + Math.PI : a - Math.PI;
        }

        /// <summary>Turns <paramref name="a"/> towards <paramref name="b"/> the short way, at a rate that does not depend on the step.</summary>
        public static double DampAngle(double a, double b, double rate, double dt) => a + WrapAngle(b - a) * (1 - StableMath.Exp(-rate * dt));

        public static double Distance(double ax, double az, double bx, double bz) => StableMath.Hypot(ax - bx, az - bz);

        /// <summary>The yaw that looks along (dx, dz). Yaw 0 looks along +Z.</summary>
        public static double Heading(double dx, double dz) => StableMath.Atan2(dx, dz);

        /// <summary>Rounds halves up, as the browser version does. <see cref="Math.Round(double)"/> rounds them to even.</summary>
        public static double RoundHalfUp(double v)
        {
            double up = Math.Ceiling(v);
            return up - 0.5 > v ? up - 1 : up;
        }

        /// <summary>Rounds to a fraction, for values sent to clients.</summary>
        public static double RoundTo(double v, double parts = 100) => RoundHalfUp(v * parts) / parts;
    }
}
