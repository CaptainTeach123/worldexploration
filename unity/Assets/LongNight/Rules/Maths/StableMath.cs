#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>
    /// Sine, cosine, arctangent, exponential and hypotenuse that give the same bits on every machine.
    /// <para>
    /// <see cref="Math"/> passes these to the C library, and those differ in the last bit between Windows,
    /// Linux and Mono. The server, each client and the recordings of the browser version all build the world
    /// for themselves, so the rules use these versions, which follow the method browsers use.
    /// </para>
    /// </summary>
    /// <remarks>
    /// Sine, cosine, arctangent and exponential are adapted from fdlibm:
    /// Copyright (C) 1993 by Sun Microsystems, Inc. All rights reserved.
    /// Developed at SunSoft, a Sun Microsystems, Inc. business.
    /// Permission to use, copy, modify, and distribute this software is freely granted, provided that this
    /// notice is preserved.
    /// </remarks>
    public static class StableMath
    {
        private const double PiLow = 1.2246467991473531772E-16;

        public static double Sin(double x)
        {
            int high = HighWord(x) & 0x7fffffff;
            if (high <= 0x3fe921fb) return KernelSin(x, 0, false);
            if (high >= 0x7ff00000) return double.NaN;
            int n = ReduceQuarter(x, out double y0, out double y1);
            switch (n & 3)
            {
                case 0: return KernelSin(y0, y1, true);
                case 1: return KernelCos(y0, y1);
                case 2: return -KernelSin(y0, y1, true);
                default: return -KernelCos(y0, y1);
            }
        }

        public static double Cos(double x)
        {
            int high = HighWord(x) & 0x7fffffff;
            if (high <= 0x3fe921fb) return KernelCos(x, 0);
            if (high >= 0x7ff00000) return double.NaN;
            int n = ReduceQuarter(x, out double y0, out double y1);
            switch (n & 3)
            {
                case 0: return KernelCos(y0, y1);
                case 1: return -KernelSin(y0, y1, true);
                case 2: return -KernelCos(y0, y1);
                default: return KernelSin(y0, y1, true);
            }
        }

        /// <summary>The angle of (x, y). For a heading, pass the x offset first and the z offset second.</summary>
        public static double Atan2(double y, double x)
        {
            if (double.IsNaN(x) || double.IsNaN(y)) return double.NaN;
            bool yNegative = BitConverter.DoubleToInt64Bits(y) < 0, xNegative = BitConverter.DoubleToInt64Bits(x) < 0;
            if (x == 1.0) return Atan(y);
            if (y == 0) return xNegative ? (yNegative ? -Math.PI : Math.PI) : y;
            if (x == 0) return yNegative ? -Math.PI / 2 : Math.PI / 2;
            if (double.IsInfinity(x))
            {
                double corner = double.IsInfinity(y) ? (xNegative ? 3 * Math.PI / 4 : Math.PI / 4) : (xNegative ? Math.PI : 0);
                return yNegative ? -corner : corner;
            }
            if (double.IsInfinity(y)) return yNegative ? -Math.PI / 2 : Math.PI / 2;

            int k = ((HighWord(y) & 0x7fffffff) - (HighWord(x) & 0x7fffffff)) >> 20;
            double z;
            if (k > 60) { z = Math.PI / 2 + 0.5 * PiLow; xNegative = false; }
            else if (xNegative && k < -60) z = 0;
            else z = Atan(Math.Abs(y / x));

            if (!xNegative) return yNegative ? -z : z;
            return yNegative ? (z - PiLow) - Math.PI : Math.PI - (z - PiLow);
        }

        public static double Exp(double x)
        {
            const double ln2High = 6.93147180369123816490e-01, ln2Low = 1.90821492927058770002e-10, invLn2 = 1.44269504088896338700;
            const double p1 = 1.66666666666666019037e-01, p2 = -2.77777777770155933842e-03, p3 = 6.61375632143793436117e-05,
                p4 = -1.65339022054652515390e-06, p5 = 4.13813679705723846039e-08;
            if (double.IsNaN(x)) return x;
            if (x > 7.09782712893383973096e+02) return double.PositiveInfinity;
            if (x < -7.45133219101941108420e+02) return 0;

            int high = HighWord(x) & 0x7fffffff, k = 0;
            double hi = 0, lo = 0;
            if (high > 0x3fd62e42)
            {
                if (high < 0x3ff0a2b2)
                {
                    if (x == 1.0) return Math.E;
                    k = x < 0 ? -1 : 1;
                    hi = x - k * ln2High; lo = k * ln2Low;
                }
                else
                {
                    k = (int)(invLn2 * x + (x < 0 ? -0.5 : 0.5));
                    hi = x - k * ln2High; lo = k * ln2Low;
                }
                x = hi - lo;
            }
            else if (high < 0x3e300000) return 1 + x;

            double t = x * x, c = x - t * (p1 + t * (p2 + t * (p3 + t * (p4 + t * p5))));
            if (k == 0) return 1 - ((x * c) / (c - 2.0) - x);
            double y = 1 - ((lo - (x * c) / (2.0 - c)) - hi);
            if (k >= -1021) return k == 1024 ? y * 2.0 * 8.98846567431158e307 : y * PowerOfTwo(k);
            return y * PowerOfTwo(k + 1000) * PowerOfTwo(-1000);
        }

        /// <summary>Length of (a, b), scaled and compensated in the way that browsers do it.</summary>
        public static double Hypot(double a, double b)
        {
            a = Math.Abs(a); b = Math.Abs(b);
            double max = a > b ? a : b;
            if (double.IsInfinity(a) || double.IsInfinity(b)) return double.PositiveInfinity;
            if (double.IsNaN(a) || double.IsNaN(b)) return double.NaN;
            if (max == 0) return 0;
            double n = a / max, first = n * n;
            n = b / max;
            // The first addition is exact, so only the second needs its lost digits, and they are never used.
            return Math.Sqrt(first + n * n) * max;
        }

        private static double Atan(double x)
        {
            int raw = HighWord(x), high = raw & 0x7fffffff;
            if (high >= 0x44100000) return raw > 0 ? 1.57079632679489655800e+00 + 6.12323399573676603587e-17 : -1.57079632679489655800e+00 - 6.12323399573676603587e-17;
            double baseHigh = 0, baseLow = 0;
            bool reduced = true;
            if (high < 0x3fdc0000)
            {
                if (high < 0x3e400000) return x;
                reduced = false;
            }
            else
            {
                x = Math.Abs(x);
                if (high < 0x3ff30000)
                {
                    if (high < 0x3fe60000) { baseHigh = 4.63647609000806093515e-01; baseLow = 2.26987774529616870924e-17; x = (2.0 * x - 1) / (2.0 + x); }
                    else { baseHigh = 7.85398163397448278999e-01; baseLow = 3.06161699786838301793e-17; x = (x - 1) / (x + 1); }
                }
                else if (high < 0x40038000) { baseHigh = 9.82793723247329054082e-01; baseLow = 1.39033110312309984516e-17; x = (x - 1.5) / (1 + 1.5 * x); }
                else { baseHigh = 1.57079632679489655800e+00; baseLow = 6.12323399573676603587e-17; x = -1.0 / x; }
            }
            double z = x * x, w = z * z;
            double s1 = z * (3.33333333333329318027e-01 + w * (1.42857142725034663711e-01 + w * (9.09088713343650656196e-02 + w * (6.66107313738753120669e-02 + w * (4.97687799461593236017e-02 + w * 1.62858201153657823623e-02)))));
            double s2 = w * (-1.99999999998764832476e-01 + w * (-1.11111104054623557880e-01 + w * (-7.69187620504482999495e-02 + w * (-5.83357013379057348645e-02 + w * -3.65315727442169155270e-02))));
            if (!reduced) return x - x * (s1 + s2);
            z = baseHigh - ((x * (s1 + s2) - baseLow) - x);
            return raw < 0 ? -z : z;
        }

        private static double KernelSin(double x, double tail, bool hasTail)
        {
            if ((HighWord(x) & 0x7fffffff) < 0x3e400000) return x;
            const double s1 = -1.66666666666666324348e-01, s2 = 8.33333333332248946124e-03, s3 = -1.98412698298579493134e-04,
                s4 = 2.75573137070700676789e-06, s5 = -2.50507602534068634195e-08, s6 = 1.58969099521155010221e-10;
            double z = x * x, v = z * x, r = s2 + z * (s3 + z * (s4 + z * (s5 + z * s6)));
            return hasTail ? x - ((z * (0.5 * tail - v * r) - tail) - v * s1) : x + v * (s1 + z * r);
        }

        private static double KernelCos(double x, double tail)
        {
            const double c1 = 4.16666666666666019037e-02, c2 = -1.38888888888741095749e-03, c3 = 2.48015872894767294178e-05,
                c4 = -2.75573143513906633035e-07, c5 = 2.08757232129817482790e-09, c6 = -1.13596475577881948265e-11;
            int high = HighWord(x) & 0x7fffffff;
            if (high < 0x3e400000) return 1;
            double z = x * x, r = z * (c1 + z * (c2 + z * (c3 + z * (c4 + z * (c5 + z * c6)))));
            if (high < 0x3fd33333) return 1 - (0.5 * z - (z * r - x * tail));
            double split = high > 0x3fe90000 ? 0.28125 : BitConverter.Int64BitsToDouble((long)(high - 0x00200000) << 32);
            return (1 - split) - ((0.5 * z - split) - (z * r - x * tail));
        }

        /// <summary>Removes whole quarter turns. The remainder is y0 + y1 and the return value counts the quarters.</summary>
        private static int ReduceQuarter(double x, out double y0, out double y1)
        {
            const double quarters = 6.36619772367581382433e-01;
            const double part1 = 1.57079632673412561417e+00, tail1 = 6.07710050650619224932e-11;
            const double part2 = 6.07710050630396597660e-11, tail2 = 2.02226624879595063154e-21;
            const double part3 = 2.02226624871116645580e-21, tail3 = 8.47842766036889956997e-32;
            // Nothing in the game turns this far. A client may still send such an angle, and it must stay harmless.
            if (Math.Abs(x) > 1e5) x %= 2 * Math.PI;

            double t = Math.Abs(x);
            int n = (int)(t * quarters + 0.5), exponent = (HighWord(x) & 0x7fffffff) >> 20;
            double r = t - n * part1, w = n * tail1;
            y0 = r - w;
            if (exponent - Exponent(y0) > 16)
            {
                t = r; w = n * part2; r = t - w; w = n * tail2 - ((t - r) - w);
                y0 = r - w;
                if (exponent - Exponent(y0) > 49)
                {
                    t = r; w = n * part3; r = t - w; w = n * tail3 - ((t - r) - w);
                    y0 = r - w;
                }
            }
            y1 = (r - y0) - w;
            if (x >= 0) return n;
            y0 = -y0; y1 = -y1;
            return -n;
        }

        private static int HighWord(double v) => (int)(BitConverter.DoubleToInt64Bits(v) >> 32);
        private static int Exponent(double v) => (HighWord(v) >> 20) & 0x7ff;
        private static double PowerOfTwo(int k) => BitConverter.Int64BitsToDouble((long)(k + 1023) << 52);
    }
}
