#nullable enable
using System;
using System.Numerics;

namespace LongNight.Motion
{
    /// <summary>
    /// Angles, easing and rotations. Everything in this assembly is in Unity space: +X to the right, +Y up, +Z ahead.
    /// Positive turns: about X bends forward, about Y turns to the right, about Z tilts to the left.
    /// </summary>
    public static class Turn
    {
        public const float Pi = (float)Math.PI, Tau = 2 * Pi;

        public static float Clamp(float v, float low = 0, float high = 1) => v < low ? low : v > high ? high : v;
        public static float Mix(float a, float b, float k) => a + (b - a) * k;
        /// <summary>0 before <paramref name="a"/>, 1 after <paramref name="b"/>, and smooth between them.</summary>
        public static float Smooth(float a, float b, float v) { float t = Clamp((v - a) / (b - a)); return t * t * (3 - 2 * t); }
        /// <summary>Share of the way that a value covers in a step, for a pull of <paramref name="rate"/> per second.</summary>
        public static float Pull(float rate, float dt) => 1 - (float)Math.Exp(-rate * dt);
        public static float Damp(float a, float b, float rate, float dt) => a + (b - a) * Pull(rate, dt);
        public static Vector3 Damp(Vector3 a, Vector3 b, float rate, float dt) => a + (b - a) * Pull(rate, dt);
        public static float Sin(float a) => (float)Math.Sin(a);
        public static float Cos(float a) => (float)Math.Cos(a);
        public static float Wrap(float a) { a %= Tau; return a > Pi ? a - Tau : a < -Pi ? a + Tau : a; }
        public static float Repeat(float v) => v - (float)Math.Floor(v);
        public static float Length(float x, float z) => (float)Math.Sqrt(x * x + z * z);

        public static Vector3 Unit(Vector3 v, Vector3 otherwise) { float l = v.Length(); return l > 1e-6f ? v / l : otherwise; }
        public static Vector3 Limit(Vector3 v, float most) { float l = v.Length(); return l > most ? v * (most / l) : v; }

        /// <summary>Turn about +Y.</summary>
        public static Quaternion Yaw(float a) => new Quaternion(0, Sin(a / 2), 0, Cos(a / 2));
        /// <summary>A bend, a turn and a tilt, applied in the order turn, bend, tilt.</summary>
        public static Quaternion Euler(float x, float y, float z) => Yaw(y) * new Quaternion(Sin(x / 2), 0, 0, Cos(x / 2)) * new Quaternion(0, 0, Sin(z / 2), Cos(z / 2));

        /// <summary>The shortest turn from one direction to another.</summary>
        public static Quaternion Arc(Vector3 a, Vector3 b)
        {
            a = Unit(a, Vector3.UnitY); b = Unit(b, Vector3.UnitY);
            float d = Vector3.Dot(a, b);
            if (d < -0.9999f) { Vector3 side = Unit(Vector3.Cross(a, Math.Abs(a.X) < 0.7f ? Vector3.UnitX : Vector3.UnitZ), Vector3.UnitX); return new Quaternion(side, 0); }
            return Quaternion.Normalize(new Quaternion(Vector3.Cross(a, b), 1 + d));
        }

        /// <summary>The turn whose Y axis is <paramref name="y"/> and whose Z axis is as near as possible to <paramref name="z"/>.</summary>
        public static Quaternion Frame(Vector3 y, Vector3 z)
        {
            y = Unit(y, Vector3.UnitY); z -= y * Vector3.Dot(z, y);
            z = z.LengthSquared() > 1e-8f ? Vector3.Normalize(z) : Unit(Vector3.Cross(Math.Abs(y.X) < 0.7f ? Vector3.UnitX : Vector3.UnitZ, y), Vector3.UnitZ);
            Vector3 x = Vector3.Cross(y, z);
            float t = x.X + y.Y + z.Z;
            Quaternion q;
            if (t > 0) { float s = (float)Math.Sqrt(t + 1) * 2; q = new Quaternion((y.Z - z.Y) / s, (z.X - x.Z) / s, (x.Y - y.X) / s, s / 4); }
            else if (x.X > y.Y && x.X > z.Z) { float s = (float)Math.Sqrt(1 + x.X - y.Y - z.Z) * 2; q = new Quaternion(s / 4, (y.X + x.Y) / s, (z.X + x.Z) / s, (y.Z - z.Y) / s); }
            else if (y.Y > z.Z) { float s = (float)Math.Sqrt(1 + y.Y - x.X - z.Z) * 2; q = new Quaternion((y.X + x.Y) / s, s / 4, (z.Y + y.Z) / s, (z.X - x.Z) / s); }
            else { float s = (float)Math.Sqrt(1 + z.Z - x.X - y.Y) * 2; q = new Quaternion((z.X + x.Z) / s, (z.Y + y.Z) / s, s / 4, (x.Y - y.X) / s); }
            return Quaternion.Normalize(q);
        }

        /// <summary>Normalised blend by the short way.</summary>
        public static Quaternion Blend(Quaternion a, Quaternion b, float k) { Blend(ref a, b, k); return a; }

        /// <summary>The same in place. Clips are sampled and mixed with it, so it is written out in single numbers.</summary>
        public static void Blend(ref Quaternion a, in Quaternion b, float k)
        {
            float r = 1 - k, s = a.X * b.X + a.Y * b.Y + a.Z * b.Z + a.W * b.W < 0 ? -k : k, x = a.X * r + b.X * s, y = a.Y * r + b.Y * s, z = a.Z * r + b.Z * s, w = a.W * r + b.W * s, n = 1 / (float)Math.Sqrt(x * x + y * y + z * z + w * w);
            a.X = x * n; a.Y = y * n; a.Z = z * n; a.W = w * n;
        }

        /// <summary>A share of a turn.</summary>
        public static Quaternion Part(Quaternion q, float k) => Vector(Angle(q) * k);

        /// <summary>A turn as an axis times its angle, by the short way.</summary>
        public static Vector3 Angle(Quaternion q)
        {
            if (q.W < 0) q = Quaternion.Negate(q);
            var v = new Vector3(q.X, q.Y, q.Z); float s = v.Length();
            return s < 1e-6f ? v * 2 : v * (2 * (float)Math.Atan2(s, q.W) / s);
        }
        public static Quaternion Vector(Vector3 v)
        {
            float a = v.Length();
            if (a < 1e-6f) return Quaternion.Normalize(new Quaternion(v * 0.5f, 1));
            return new Quaternion(v * (Sin(a / 2) / a), Cos(a / 2));
        }

        /// <summary>Steady noise between -1 and 1 that never repeats in sight.</summary>
        public static float Wander(float t, float seed) => 0.55f * Sin(t + seed * 7.1f) + 0.3f * Sin(t * 1.83f + seed * 13.7f) + 0.15f * Sin(t * 3.31f + seed * 3.3f);
    }
}
