#nullable enable
using System;
using System.Numerics;

namespace LongNight.Motion
{
    /// <summary>
    /// Watches one elbow or knee. A limb that is nearly straight can turn its joint over between two frames when the
    /// motion changes. Here it swings round the limb instead, quickly but never at once.
    /// </summary>
    public sealed class Hinge
    {
        private const float Quickest = 20;
        private readonly int _frame, _up, _mid, _end;
        private Vector3 _aim, _bend; private bool _seen;

        /// <param name="frame">The joint against which the limb is watched: the chest or the hips.</param>
        public Hinge(int frame, int up, int mid, int end) { _frame = frame; _up = up; _mid = mid; _end = end; }
        public void Forget() => _seen = false;

        public void Calm(Solver s, float dt)
        {
            Quaternion frame = s.R[_frame], back = Quaternion.Conjugate(frame); Vector3 aim = Turn.Unit(Vector3.Transform(s.P[_end] - s.P[_up], back), Vector3.UnitZ), bend = Vector3.Transform(s.P[_mid] - s.P[_up], back); bend -= aim * Vector3.Dot(bend, aim);
            if (!_seen) { _seen = true; _aim = aim; _bend = Turn.Unit(bend, Vector3.UnitX); return; }
            Vector3 before = Vector3.Transform(_bend, Turn.Arc(_aim, aim)); before = Turn.Unit(before - aim * Vector3.Dot(before, aim), bend); Vector3 now = Turn.Unit(bend, before); _aim = aim;
            float round = (float)Math.Atan2(Vector3.Dot(Vector3.Cross(before, now), aim), Vector3.Dot(before, now)), most = Quickest * dt;
            if (Math.Abs(round) <= most) { _bend = now; return; }
            _bend = Vector3.Transform(before, Turn.Vector(aim * (Math.Sign(round) * most))); s.Reach(_up, _mid, _end, s.P[_end], Vector3.Transform(_bend, frame), 0);
        }
    }
}
