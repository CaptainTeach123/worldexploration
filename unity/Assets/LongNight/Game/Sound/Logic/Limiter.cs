#nullable enable
using System;

namespace LongNight.Sound
{
    /// <summary>
    /// The last thing before the loudspeaker. It lets everything through as it is until a peak would go over the edge, and
    /// then turns the whole down a moment before the peak arrives. It runs on the thread of the audio system, so it never
    /// allocates and never waits.
    /// </summary>
    public sealed class Limiter
    {
        /// <summary>The most that a sample may be. Between two samples a wave may rise a little higher, hence the room of 1.5 dB.</summary>
        public const float Ceiling = 0.841f;
        private const double AheadSeconds = 0.0015, ReleaseSeconds = 0.12;

        private readonly float[] _held;
        private readonly float[] _peaks;
        private readonly int _channels, _ahead;
        private readonly float _release;
        private int _at;
        private float _gain = 1;

        public Limiter(int sampleRate, int channels)
        {
            _channels = Math.Max(1, channels);
            _ahead = Math.Max(1, (int)(sampleRate * AheadSeconds));
            _held = new float[_ahead * _channels];
            _peaks = new float[_ahead];
            _release = 1 - (float)Math.Exp(-1 / (sampleRate * ReleaseSeconds));
        }

        public int Channels => _channels;
        /// <summary>The least that everything was multiplied by since somebody asked. 1 when nothing was turned down.</summary>
        public float Least { get; private set; } = 1;
        public void Forget() => Least = 1;

        /// <param name="data">Samples of all channels in turn. Changed in place, and later by a millisecond and a half.</param>
        public void Process(float[] data)
        {
            int frames = data.Length / _channels;
            for (int i = 0; i < frames; i++)
            {
                float peak = 0;
                for (int c = 0; c < _channels; c++)
                {
                    float v = Math.Abs(data[i * _channels + c]);
                    // A sample that is no number would silence the game for good.
                    if (!(v < 1000)) data[i * _channels + c] = 0; else if (v > peak) peak = v;
                }
                _peaks[_at] = peak;
                float most = 0;
                for (int k = 0; k < _ahead; k++) if (_peaks[k] > most) most = _peaks[k];
                float wanted = most > Ceiling ? Ceiling / most : 1;
                // Down in a straight line that arrives before the peak does, and slowly up again.
                if (wanted < _gain) _gain = Math.Max(wanted, _gain - (1 - wanted) * 3 / _ahead); else _gain += (wanted - _gain) * _release;
                if (_gain < Least) Least = _gain;
                int next = (_at + 1) % _ahead;
                for (int c = 0; c < _channels; c++)
                {
                    float now = data[i * _channels + c], old = _held[_at * _channels + c] * _gain;
                    _held[_at * _channels + c] = now;
                    data[i * _channels + c] = old > Ceiling ? Ceiling : old < -Ceiling ? -Ceiling : old;
                }
                _at = next;
            }
        }
    }
}
