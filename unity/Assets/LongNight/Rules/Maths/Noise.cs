#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>Value noise built from an integer hash.</summary>
    public static class Noise
    {
        /// <summary>A repeatable number in 0..1 for a grid point. The multiplications are meant to overflow.</summary>
        public static double Hash(int x, int y, int seed = 0)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)seed * 2246822519u;
                h = (h ^ (h >> 13)) * 1274126177u;
                return (h ^ (h >> 16)) / 4294967296.0;
            }
        }

        /// <summary>Smooth noise in 0..1.</summary>
        public static double Value(double x, double y, int seed = 0)
        {
            double floorX = Math.Floor(x), floorY = Math.Floor(y);
            double u = Fade(x - floorX), v = Fade(y - floorY);
            int x0 = (int)floorX, y0 = (int)floorY;
            return GameMath.Lerp(
                GameMath.Lerp(Hash(x0, y0, seed), Hash(x0 + 1, y0, seed), u),
                GameMath.Lerp(Hash(x0, y0 + 1, seed), Hash(x0 + 1, y0 + 1, seed), u), v);
        }

        /// <summary>Several layers of noise, each twice as fine and half as strong as the last.</summary>
        public static double Fractal(double x, double y, int octaves, int seed = 0)
        {
            double sum = 0, strength = 0.5, total = 0;
            for (int i = 0; i < octaves; i++)
            {
                sum += strength * Value(x, y, seed + i * 17);
                total += strength;
                x *= 2; y *= 2; strength *= 0.5;
            }
            return sum / total;
        }

        private static double Fade(double t) => t * t * t * (t * (t * 6 - 15) + 10);
    }
}
