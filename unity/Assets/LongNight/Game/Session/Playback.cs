#nullable enable
using System;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>
    /// The clock by which others are drawn. It runs evenly a little behind the server, and gains or loses a few per
    /// cent instead of jumping, so that late snapshots never make anybody freeze and leap.
    /// </summary>
    public sealed class Playback
    {
        private const int Remembered = 20;

        private readonly double _delay;
        private readonly double[] _late = new double[Remembered];
        private int _count;
        private double _time = double.NaN, _newest, _lastLocal;

        /// <param name="delayMs">How far in the past others are drawn.</param>
        public Playback(double delayMs) => _delay = delayMs;

        /// <summary>A snapshot of this server time came in at this local time. Milliseconds.</summary>
        public void Arrived(double serverMs, double localMs)
        {
            _late[_count++ % Remembered] = localMs - serverMs;
            _newest = serverMs;
        }

        /// <summary>The server time to draw at a local time.</summary>
        public double Advance(double localMs)
        {
            double passed = localMs - _lastLocal;
            _lastLocal = localMs;
            int n = Math.Min(_count, Remembered);
            if (n == 0) return 0;
            double least = double.MaxValue, most = double.MinValue;
            for (int i = 0; i < n; i++) { least = Math.Min(least, _late[i]); most = Math.Max(most, _late[i]); }
            double wanted = Math.Min(localMs - Math.Max(least + _delay, most + 75), _newest + 60), error = wanted - _time;
            if (!(Math.Abs(error) < 600)) _time = wanted;
            else _time += passed * (1 + GameMath.Clamp(error / 400, -0.25, 0.25));
            return _time;
        }
    }
}
