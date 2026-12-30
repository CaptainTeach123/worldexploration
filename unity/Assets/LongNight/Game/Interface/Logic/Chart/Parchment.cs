#nullable enable
using System;
using LongNight.Rules;

namespace LongNight.Interface
{
    /// <summary>The empty sheet beneath the map: old, stained, burnt at the edges, and seen by candlelight.</summary>
    public static class Parchment
    {
        /// <summary>A sheet with torn edges.</summary>
        public static void Sheet(byte[] into, int width, int height)
        {
            for (int j = 0; j < height; j++)
            {
                for (int i = 0; i < width; i++) Point(into, (j * width + i) * 4, i, j, Inward(i, j, width, height), 150);
            }
        }

        /// <summary>
        /// The burnt edge of the same sheet and the darkness around it. It is laid over the ink, so that the map ends where
        /// the paper ends.
        /// </summary>
        public static void Frame(byte[] into, int width, int height)
        {
            for (int j = 0; j < height; j++)
            {
                for (int i = 0; i < width; i++)
                {
                    double inward = Inward(i, j, width, height), paper = GameMath.SmoothStep(-1.5, 7, inward);
                    int at = (j * width + i) * 4;
                    // The dark is that of the panel behind.
                    into[at] = Byte(GameMath.Lerp(8, 58, paper)); into[at + 1] = Byte(GameMath.Lerp(7, 38, paper)); into[at + 2] = Byte(GameMath.Lerp(6, 20, paper));
                    into[at + 3] = Byte(255 * (inward < 0 ? 1 : 0.96 * (1 - GameMath.SmoothStep(-2, 30, inward))));
                }
            }
        }

        /// <summary>Points to the nearest edge, which is not straight. Below zero beyond it.</summary>
        private static double Inward(int i, int j, int width, int height)
        {
            double edge = Math.Min(Math.Min(i, width - 1 - i), Math.Min(j, height - 1 - j));
            return edge - 5 - 13 * Noise.Fractal(i / 60.0, j / 60.0, 3, 11) - 5 * Noise.Value(i / 5.0, j / 5.0, 12);
        }

        /// <summary>A round piece for the corner of the screen, with a rim of ink.</summary>
        public static void Round(byte[] into, int size)
        {
            double middle = (size - 1) / 2.0;
            for (int j = 0; j < size; j++)
                for (int i = 0; i < size; i++)
                    Point(into, (j * size + i) * 4, i, j, middle - 2 - Math.Sqrt((i - middle) * (i - middle) + (j - middle) * (j - middle)), 130);
        }

        /// <param name="inward">Points from the edge. Below zero there is no paper.</param>
        /// <param name="shade">How far the darkness of the edge reaches.</param>
        private static void Point(byte[] into, int at, int i, int j, double inward, double shade)
        {
            double cloud = Noise.Fractal(i / 170.0, j / 170.0, 4, 21), fibre = Noise.Value(i / 2.1, j / 9.0, 22) * 0.5 + Noise.Value(i / 11.0, j / 1.7, 23) * 0.5, grain = Noise.Hash(i, j, 24);
            double light = 0.86 + 0.24 * cloud + (fibre - 0.5) * 0.075 + (grain - 0.5) * 0.035;
            // Rings that a cup or a drop of water left behind.
            double stain = Math.Abs(Noise.Fractal(i / 240.0 + 3, j / 240.0, 2, 25) - 0.5);
            light *= 1 - 0.07 * (1 - GameMath.SmoothStep(0, 0.018, stain));
            double dark = 1 - GameMath.SmoothStep(-6, shade, inward), burnt = 1 - GameMath.SmoothStep(0, 11, inward);
            light *= 1 - 0.42 * dark * dark - 0.42 * burnt;
            into[at] = Byte(188 * light); into[at + 1] = Byte((163 - 14 * dark) * light); into[at + 2] = Byte((120 - 26 * dark) * light);
            into[at + 3] = Byte(255 * GameMath.Clamp(inward + 0.5));
        }

        private static byte Byte(double v) => (byte)(v < 0 ? 0 : v > 255 ? 255 : v + 0.5);
    }
}
