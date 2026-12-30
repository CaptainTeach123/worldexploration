#nullable enable
using System;

namespace LongNight.Sound
{
    /// <summary>What distance and walls leave of a sound.</summary>
    public static class Hearing
    {
        public const double OpenAir = 22000;

        /// <summary>Loudness from 1 close by to 0 at the reach. Close sounds stay close: half is gone at a fifth of the way.</summary>
        public static double Level(double distance, double reach)
        {
            if (reach <= 0) return 1;
            double k = distance / reach;
            if (k >= 1) return 0;
            double near = 1 / (1 + 5 * k), edge = 1 - k * k;
            return near * edge;
        }

        /// <summary>Where a low-pass filter cuts, in hertz. Air takes the edge off far sounds and walls take most of the rest.</summary>
        /// <param name="hidden">0 in plain sight, 1 behind a thick wall.</param>
        public static double Cutoff(double distance, double hidden)
        {
            double air = OpenAir * Math.Exp(-distance / 130);
            return Math.Max(420, air * Math.Pow(0.045, Clamp(hidden)));
        }

        /// <summary>What a wall leaves of the loudness.</summary>
        public static double Behind(double hidden) => 1 - 0.55 * Clamp(hidden);

        /// <summary>Seconds that sound needs to arrive. Only used for things far away, where the eye sees them first.</summary>
        public static double Delay(double distance) => distance < 60 ? 0 : distance / 343;

        private static double Clamp(double v) => v < 0 ? 0 : v > 1 ? 1 : v;
    }
}
