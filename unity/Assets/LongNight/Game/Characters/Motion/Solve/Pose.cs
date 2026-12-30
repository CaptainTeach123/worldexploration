#nullable enable
using System.Numerics;

namespace LongNight.Motion
{
    /// <summary>A turn for each joint against its parent, and the place of the hips in heights of the hips at rest.</summary>
    public sealed class Pose
    {
        public readonly Quaternion[] Q;
        public Vector3 Hip = Vector3.UnitY;
        public Pose(int joints) { Q = new Quaternion[joints]; for (int i = 0; i < joints; i++) Q[i] = Quaternion.Identity; }

        public void Copy(Pose p) { p.Q.CopyTo(Q, 0); Hip = p.Hip; }

        /// <param name="mask">Scales the weight of each joint.</param>
        public void Blend(Pose p, float k, float[]? mask = null)
        {
            if (k <= 0) return;
            for (int j = 0; j < Q.Length; j++) { float w = mask == null ? k : k * mask[j]; if (w > 0) Q[j] = Turn.Blend(Q[j], p.Q[j], w); }
            Hip = Vector3.Lerp(Hip, p.Hip, mask == null ? k : k * mask[0]);
        }

        /// <summary>Turns a joint within its own frame.</summary>
        public void Twist(int j, float x, float y, float z) => Q[j] = Quaternion.Normalize(Q[j] * Turn.Vector(new Vector3(x, y, z)));
    }

    /// <summary>
    /// Carries the difference between two motions, and the speed with which it was changing, and lets both die away.
    /// The new motion plays at once and stays on time, and nothing jumps in place or in speed.
    /// </summary>
    public sealed class Inertia
    {
        private readonly Vector3[] _gap, _rate;
        private Vector3 _hipGap, _hipRate;
        private readonly Quaternion[] _before;
        private Vector3 _hipBefore;
        private readonly Quaternion[] _last;
        private Vector3 _hipLast;
        private float _step, _t = 1, _length = 1;
        private int _seen;

        public Inertia(int joints) { _gap = new Vector3[joints]; _rate = new Vector3[joints]; _before = new Quaternion[joints]; _last = new Quaternion[joints]; }

        /// <summary>Starts a transition from what was shown last to what the new motion wants now.</summary>
        public void Start(Pose next, float seconds)
        {
            if (_seen < 1) return;
            float per = _seen > 1 && _step > 1e-5f ? 1 / _step : 0;
            for (int j = 0; j < _gap.Length; j++)
            {
                _gap[j] = Turn.Angle(_last[j] * Quaternion.Conjugate(next.Q[j]));
                _rate[j] = Turn.Limit(Turn.Angle(_last[j] * Quaternion.Conjugate(_before[j])) * per, 9);
            }
            _hipGap = _hipLast - next.Hip; _hipRate = Turn.Limit((_hipLast - _hipBefore) * per, 2);
            _t = 0; _length = seconds;
        }

        public void Apply(Pose p, float dt)
        {
            if (_t < _length)
            {
                _t += dt;
                float u = Turn.Clamp(_t / _length), fade = 1 - u * u * u * (u * (u * 6 - 15) + 10);
                // Speed that is left carries the body on for a moment, and is gone by a third of the way.
                float drift = _t * (1 - u) * (1 - u) * (1 - u) * (1 - u);
                for (int j = 0; j < _gap.Length; j++) p.Q[j] = Quaternion.Normalize(Turn.Vector(_gap[j] * fade + _rate[j] * drift * 0.6f) * p.Q[j]);
                p.Hip += _hipGap * fade + _hipRate * drift * 0.6f;
            }
            _last.CopyTo(_before, 0); _hipBefore = _hipLast; p.Q.CopyTo(_last, 0); _hipLast = p.Hip; _step = dt; if (_seen < 2) _seen++;
        }

        public void Forget() { _seen = 0; _t = _length; }
    }
}
