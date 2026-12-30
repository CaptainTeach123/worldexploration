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
            float round = (float)Math.Atan2(Vector3.Dot(Vector3.Cross(before, now), aim), Vector3.Dot(before, now)), most = Quickest * Math.Min(1, 2.2f / s.Rig.Height) * dt; // The knee of a giant is no quicker through the air than that of a man.
            if (Math.Abs(round) <= most) { _bend = now; return; }
            _bend = Vector3.Transform(before, Turn.Vector(aim * (Math.Sign(round) * most))); s.Reach(_up, _mid, _end, s.P[_end], Vector3.Transform(_bend, frame), 0);
        }
    }

    /// <summary>Closes and opens the fingers of one hand. The fingers of a hand move as one, which is enough to hold a haft.</summary>
    public sealed class Fingers
    {
        private readonly int _fingers, _tips, _thumb; private readonly Quaternion _q0, _q1, _q2; private readonly float _inward; private float _shown;

        private Fingers(Skeleton k, Solver s, string side, int hand)
        {
            _fingers = k.Of(side + "HandFingers"); _tips = k.Of(side + "HandTips"); _thumb = k.Of(side + "HandThumb"); _q0 = s.Q[_fingers]; _q1 = s.Q[_tips]; _q2 = s.Q[_thumb];
            // The palm looks at the thigh when the arm hangs.
            Vector3 x = Vector3.Transform(Vector3.UnitX, k.Joints[hand].Rotation); _inward = Vector3.Dot(x, new Vector3(side == "Left" ? 1 : -1, -0.4f, 0)) > 0 ? 1 : -1;
        }
        public static Fingers? Of(Skeleton k, Solver s, string side) { foreach (Joint j in k.Joints) if (j.Name == side + "HandFingers") return new Fingers(k, s, side, k.Of(side + "Hand")); return null; }

        /// <param name="closed">0 for a flat hand, 0.25 for one at rest, 1 for a fist.</param>
        public void Update(Solver s, float closed, float dt)
        {
            _shown = Turn.Damp(_shown, closed, 18, dt); float a = _shown * -_inward;
            s.Q[_fingers] = _q0 * Turn.Vector(new Vector3(0, 0, a * 1.25f)); s.Q[_tips] = _q1 * Turn.Vector(new Vector3(0, 0, a * 1.45f)); s.Q[_thumb] = _q2 * Turn.Vector(new Vector3(_shown * -0.35f, 0, a * 0.75f)); s.Follow(_fingers); s.Follow(_tips); s.Follow(_thumb);
        }
    }
}
