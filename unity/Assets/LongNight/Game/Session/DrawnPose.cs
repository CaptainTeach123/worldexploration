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
