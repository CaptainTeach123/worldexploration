#nullable enable
using System;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>Where something stands, in the space of the rules.</summary>
    public struct DrawnPose
    {
        public double X, Y, Z, Yaw;

        public DrawnPose(double x, double y, double z, double yaw) { X = x; Y = y; Z = z; Yaw = yaw; }

        public static DrawnPose Between(in DrawnPose a, in DrawnPose b, double t) => new DrawnPose(
            GameMath.Lerp(a.X, b.X, t), GameMath.Lerp(a.Y, b.Y, t), GameMath.Lerp(a.Z, b.Z, t), a.Yaw + GameMath.WrapAngle(b.Yaw - a.Yaw) * t);
    }

    /// <summary>The last places of one thing, so that it can be drawn between two of them.</summary>
    public sealed class PoseTrack
    {
        private const int Kept = 16;
        /// <summary>Further than this between two snapshots is a leap, not a walk.</summary>
        private const double Leap = 5;
        /// <summary>How long a motion is carried on when snapshots are late, in milliseconds.</summary>
        private const double MostGuess = 90;

        private readonly DrawnPose[] _poses = new DrawnPose[Kept];
        private readonly double[] _times = new double[Kept];
        private int _next, _count;

        public void Add(double timeMs, in DrawnPose pose)
        {
            if (_count > 0 && timeMs <= Time(0)) return;
            _poses[_next] = pose; _times[_next] = timeMs;
            _next = (_next + 1) % Kept;
            _count = Math.Min(_count + 1, Kept);
        }

        /// <summary>
        /// The same way as a curve. Places come fifteen times a second, and straight lines between them are a corner each time.
        /// It needs to know one place beyond the time that is asked for, so whoever is drawn so has to be drawn a little later.
        /// </summary>
        public DrawnPose Along(double timeMs)
        {
            for (int back = 2; back < _count - 1; back++)
            {
                double from = Time(back), to = Time(back - 1);
                if (timeMs >= to) break;
                if (timeMs < from) continue;
                ref readonly DrawnPose a = ref Get(back + 1), b = ref Get(back), c = ref Get(back - 1), d = ref Get(back - 2);
                if (IsLeap(a, b) || IsLeap(b, c) || IsLeap(c, d) || from - Time(back + 1) > 300 || to - from > 300 || Time(back - 2) - to > 300) break;
                double span = to - from, t = (timeMs - from) / span, u = span / (to - Time(back + 1)), v = span / (Time(back - 2) - from);
                double yb = GameMath.WrapAngle(b.Yaw - a.Yaw), yc = yb + GameMath.WrapAngle(c.Yaw - b.Yaw), yd = yc + GameMath.WrapAngle(d.Yaw - c.Yaw);
                return new DrawnPose(Curve(a.X, b.X, c.X, d.X, t, u, v), GameMath.Lerp(b.Y, c.Y, t), Curve(a.Z, b.Z, c.Z, d.Z, t, u, v), a.Yaw + Curve(0, yb, yc, yd, t, u, v));
            }
            return At(timeMs);
        }

        /// <summary>From b to c, leaving b along a to c and coming to c along b to d.</summary>
        private static double Curve(double a, double b, double c, double d, double t, double u, double v)
        {
            double m = (c - a) * u, n = (d - b) * v, s = t * t, r = s * t;
            return (2 * r - 3 * s + 1) * b + (r - 2 * s + t) * m + (3 * s - 2 * r) * c + (r - s) * n;
        }

        public DrawnPose At(double timeMs)
        {
            if (_count == 0) return default;
            if (_count == 1 || timeMs >= Time(0)) return Beyond(timeMs);
            for (int back = 1; back < _count; back++)
            {
                double from = Time(back);
                if (timeMs < from) continue;
                ref readonly DrawnPose a = ref Get(back), b = ref Get(back - 1);
                double t = (timeMs - from) / (Time(back - 1) - from);
                if (IsLeap(a, b)) return t < 1 ? a : b;
                return DrawnPose.Between(a, b, t);
            }
            return Get(_count - 1);
        }

        private DrawnPose Beyond(double timeMs)
        {
            ref readonly DrawnPose last = ref Get(0);
            if (_count < 2) return last;
            ref readonly DrawnPose before = ref Get(1);
            double step = Time(0) - Time(1), ahead = Math.Min(timeMs - Time(0), MostGuess);
            if (ahead <= 0 || step <= 0 || step > 300 || IsLeap(before, last)) return last;
            DrawnPose guess = DrawnPose.Between(before, last, 1 + ahead / step);
            guess.Y = last.Y; guess.Yaw = last.Yaw;
            return guess;
        }

        private static bool IsLeap(in DrawnPose a, in DrawnPose b) => GameMath.Distance(a.X, a.Z, b.X, b.Z) > Leap;
        private int Index(int back) => (_next - 1 - back + Kept * 2) % Kept;
        private double Time(int back) => _times[Index(back)];
        private ref readonly DrawnPose Get(int back) => ref _poses[Index(back)];
    }
}
