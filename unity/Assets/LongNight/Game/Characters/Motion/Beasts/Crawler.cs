#nullable enable
using System;
using System.Numerics;

namespace LongNight.Motion
{
    /// <summary>
    /// Half a body that drags the rest of itself along on two long arms. Each hand is planted in the world and pulls the chest past itself, and
    /// back, ribs and tail follow over the ground where the chest has been. It has no blows yet: this is its walk, its rest and its lifted head.
    /// </summary>
    public sealed class Crawler : IFigure
    {
        private sealed class Arm { public int Side, Up, Mid, Hand, Tip; public Vector2 Home, At, From; public float Lift, Start, Step = 1; public bool Down = true; }

        /// <summary>The share of a stride for which a hand bears the body.</summary>
        private const float Duty = 0.6f;
        private readonly Solver _s; private readonly Arm[] _arms; private readonly int[] _back; private readonly int _neck, _head, _jaw; private readonly Vector3[] _rest; private readonly Vector2[] _trail; private readonly Hinge[] _hinges; private readonly float _seed, _wrist; private readonly Vector3 _tip;
        private bool _born; private Vector3 _place, _flinch, _flinchSpeed; private float _yaw, _speed, _phase, _t, _raise, _fall, _gazeTurn, _gazeBend, _slope, _healthBefore = 1, _told, _swing, _open;

        public Solver Bones => _s; public float Facing { get; private set; } public Cloth Cloth { get; }

        public Crawler(Skeleton rig, int seed)
        {
            _s = new Solver(rig, rig.Joints.Length); Cloth = new Cloth(_s, null); _seed = Turn.Repeat(seed * 0.618034f); _t = _seed * 9; _phase = _seed; _rest = new Vector3[rig.Joints.Length]; for (int i = 0; i < _rest.Length; i++) _rest[i] = rig.Joints[i].Position;
            _neck = rig.Of("Neck"); _head = rig.Of("Head"); _jaw = rig.Of("Jaw"); _back = new[] { rig.Of("Spine1"), rig.Of("Spine2"), rig.Of("Spine3"), rig.Of("Tail1"), rig.Of("Tail2"), rig.Of("Tail3"), rig.Of("Tail4"), rig.Of("Tail5"), rig.Of("Tail6") }; _trail = new Vector2[_back.Length + 1];
            // The end of the tail is not a joint. It is the point of its skin that lies furthest behind.
            foreach ((int joint, Vector3 at) in rig.Hull) if (joint == _back[_back.Length - 1] && at.Z < _tip.Z) _tip = at;
            Arm Of(string s, int side) { int hand = rig.Of(s + "Hand"); return new Arm { Side = side, Up = rig.Of(s + "Arm"), Mid = rig.Of(s + "ForeArm"), Hand = hand, Tip = rig.Of(s + "HandFingers"), Home = new Vector2(_rest[hand].X, _rest[rig.Of(s + "Arm")].Z + 0.10f) }; }
            _arms = new[] { Of("Left", -1), Of("Right", 1) }; _wrist = (_rest[_arms[0].Hand].Y + _rest[_arms[1].Hand].Y) / 2; _hinges = new Hinge[2]; for (int i = 0; i < 2; i++) _hinges[i] = new Hinge(0, _arms[i].Up, _arms[i].Mid, _arms[i].Hand);
        }

        public void Forget() { _born = false; foreach (Hinge h in _hinges) h.Forget(); }
        public void Hurt(Vector3 from, float strength) { if (from != Vector3.Zero) _told = 0.35f; Vector3 o = from == Vector3.Zero ? Vector3.UnitZ : Turn.Unit(Vector3.Transform(from, Turn.Yaw(-_yaw)), Vector3.UnitZ); _flinchSpeed += new Vector3(-o.Z * 0.6f, -o.X, o.X * 0.7f) * (1.5f + 5 * strength); }

        public void Update(in ActorFrame f, float dt, IGround? ground)
        {
            if (dt <= 0) return; _t += dt; Vector3 move = f.Place - _place; float speed = Turn.Length(f.Velocity.X, f.Velocity.Z), turned = Turn.Wrap(f.Yaw - _yaw); bool cut = !_born || Turn.Length(move.X, move.Z) > 0.8f + speed * dt * 3; if (cut) { _born = true; move = Vector3.Zero; turned = 0; _speed = speed; }
            Vector3 way = f.Velocity; if (speed < 0.05f && Turn.Length(move.X, move.Z) / dt > 0.3f) { way = move / dt; speed = Turn.Length(way.X, way.Z); }
            _place = f.Place; _yaw = f.Yaw; Facing = f.Yaw; _speed = Turn.Damp(_speed, speed, 9, dt); float c = Turn.Cos(f.Yaw), s = Turn.Sin(f.Yaw), v = _speed; string act = f.Act ?? ""; bool dead = act == "dead", lifts = act == "stare" || act == "turn" || act == "bow";
            _raise = Turn.Damp(_raise, lifts ? 1 : 0, 5, dt); _fall = dead ? Turn.Smooth(0, 0.9f, f.ActTime) : Turn.Damp(_fall, 0, 6, dt); Flinch(f, dt); _ground = ground;
            _slope = Turn.Damp(_slope, (float)Math.Atan2(Ground(0, -0.3f) - Ground(0, 0.4f), 0.7f), 10, dt);

            // A stride is one pull of each arm. The chest surges when a hand has taken hold, and sinks between two pulls.
            float stride = Math.Min(1.25f, 0.62f + 0.22f * v), go = Turn.Smooth(0.08f, 0.5f, v) * (1 - _fall), quiet = 1 - go, half = Duty * stride / 2; _phase = Turn.Repeat(_phase + Math.Min(0.4f, Turn.Length(move.X, move.Z) / stride)); float ph = _phase * Turn.Tau, pull = Turn.Sin(ph * 2 - 0.9f), side = Turn.Sin(ph), breath = Turn.Sin(_t * 1.5f), sway = Turn.Wander(_t * 0.6f, _seed);
            float down = 0.055f * go + 0.075f * quiet * (1 - _raise), y = _rest[0].Y - down + 0.030f * _raise + go * pull * 0.028f + quiet * breath * 0.008f + Ground(0, _rest[0].Z), bend = 0.17f * go + 0.22f * quiet * (1 - _raise) - 0.13f * _raise + go * pull * 0.05f + _slope * 0.8f;
            _swing = Turn.Damp(_swing, side * 0.20f * go, 20, dt); Quaternion chest = Turn.Euler(bend + _flinch.X * 0.4f + _fall * 0.30f, _swing + sway * 0.10f * _raise + _flinch.Y * 0.4f, -side * 0.13f * go + _flinch.Z * 0.4f + _fall * 0.34f);
            for (int i = 0; i < _s.Q.Length; i++) _s.Q[i] = Quaternion.Identity; _s.P[0] = new Vector3(-side * 0.035f * go + sway * 0.03f * _raise, y - _fall * 0.16f, _rest[0].Z + go * pull * 0.045f); _s.Orient(0, chest);

            // The neck keeps the face on its prey, whatever the shoulders do. At rest it hangs, and it is never quite still.
            Gaze(f, dt); float hang = quiet * (1 - _raise) * 0.35f, jerk = (float)Math.Pow(Math.Max(0, Turn.Sin(_t * 0.83f + _seed * 20)), 24) * (1 - _fall);
            _s.Orient(_neck, Turn.Euler(0.30f * go + hang + _gazeBend * 0.4f - 0.12f * _raise + breath * 0.02f + _flinch.X * 0.6f + _fall * 0.95f, _gazeTurn * 0.45f + sway * 0.12f * quiet + _flinch.Y * 0.6f + _fall * 0.3f, _flinch.Z * 0.5f + jerk * 0.25f)); _s.Orient(_head, Turn.Euler(0.05f * go + hang * 0.4f + _gazeBend - 0.10f * _raise + _flinch.X + _fall * 0.55f, _gazeTurn + sway * 0.18f * quiet + _flinch.Y + _fall * 0.55f, jerk * 0.7f + Turn.Wander(_t * 0.5f, _seed + 3) * 0.16f * (quiet + _raise) + _fall * 0.6f));
            // The mouth of the model is open to a scream. It hangs a little less open, never shut like a beak, and opens when the head is lifted or it is struck.
            _open = Turn.Damp(_open, Turn.Clamp(_raise + _flinch.Length() * 3 + _fall * 0.7f), 9, dt); _s.Orient(_jaw, Quaternion.Normalize(_s.R[_head] * Turn.Euler(-0.30f * (1 - _open) + (0.05f * breath + 0.05f * go * pull) * (1 - _open), 0, 0)));
            float low = Lowest(); if (low < 0 || _fall > 0) _s.Shift(new Vector3(0, low < 0 ? -low : -low * _fall, 0));

            Drag(cut, move, turned, dt); Hands(cut, move, turned, way, c, s, v, half, dt); _ground = null;
        }

        private IGround? _ground;
        /// <summary>Height of the ground at a point beside the body, against the place on which it stands.</summary>
        private float Ground(float x, float z) => _ground == null ? 0 : Turn.Clamp(_ground.Height(_place.X + x * Turn.Cos(_yaw) + z * Turn.Sin(_yaw), _place.Z - x * Turn.Sin(_yaw) + z * Turn.Cos(_yaw), _place.Y) - _place.Y, -0.7f, 0.7f);

        /// <summary>Head and chest never sink into the earth, and lie on it in death.</summary>
        private float Lowest() { float low = 9; foreach ((int joint, Vector3 at) in _s.Rig.Hull) { if (joint > _jaw) continue; float y = _s.At(joint, at).Y; if (y < low) low = y; } return low > 8 ? 0 : low; }

        /// <summary>Back and tail go where the body in front of them has been: each piece is drawn after the one before it, and none bends further than its bones allow.</summary>
        private void Drag(bool cut, Vector3 move, float turned, float dt)
        {
            float c = Turn.Cos(_yaw), s = Turn.Sin(_yaw), mx = move.X * c - move.Z * s, mz = move.X * s + move.Z * c, cd = Turn.Cos(turned), sd = Turn.Sin(turned); int n = _back.Length;
            for (int i = 0; i <= n; i++)
            {
                if (cut) { Vector3 r = i < n ? _rest[_back[i]] : _rest[_back[n - 1]] + _tip; _trail[i] = new Vector2(r.X, r.Z); continue; }
                float x = _trail[i].X - mx, z = _trail[i].Y - mz; _trail[i] = new Vector2(x * cd - z * sd, x * sd + z * cd);
            }
            _trail[0] = new Vector2(_s.P[_back[0]].X, _s.P[_back[0]].Z); Vector3 behind = Vector3.Transform(-Vector3.UnitZ, _s.R[0]); float before = (float)Math.Atan2(behind.X, behind.Z);
            for (int i = 0; i < n; i++)
            {
                int j = _back[i]; Vector3 bone = (i < n - 1 ? _rest[_back[i + 1]] : _rest[j] + _tip) - _rest[j], from = _s.P[j]; Vector2 d = _trail[i + 1] - new Vector2(from.X, from.Z); float most = i < 3 ? 0.24f : 0.60f, at = d.Length() > 1e-4f ? (float)Math.Atan2(d.X, d.Y) : before; at = before + Turn.Clamp(Turn.Wrap(at - before), -most, most);
                // Its height is that at rest, over the ground on which it lies now.
                float high = (i < n - 1 ? _rest[_back[i + 1]].Y : _rest[j].Y + _tip.Y), length = bone.Length(), near = Turn.Length(bone.X, bone.Z); var flat = new Vector2(from.X + Turn.Sin(at) * near, from.Z + Turn.Cos(at) * near); float drop = high + Ground(flat.X, flat.Y) - from.Y; drop = Turn.Clamp(drop, -0.96f * length, 0.96f * length); float reach = (float)Math.Sqrt(length * length - drop * drop);
                // A live tail is never still.
                float curl = i < 3 ? 0 : (Turn.Sin(_t * 1.9f - i * 0.8f + _seed * 6) * 0.05f + Turn.Wander(_t * 0.7f - i * 0.3f, _seed) * 0.05f) * (1 - _fall) * (i - 2) * 0.55f, seen = at + curl; var to = new Vector3(Turn.Sin(seen) * reach, drop, Turn.Cos(seen) * reach);
                // The basket of ribs goes with the roll of the shoulders for a part, and lies flat behind.
                Quaternion turn = Turn.Arc(new Vector3(0, 0, -1), new Vector3(Turn.Sin(at - (float)Math.Atan2(bone.X, bone.Z) + Turn.Pi), 0, Turn.Cos(at - (float)Math.Atan2(bone.X, bone.Z) + Turn.Pi))); Vector3 now = Vector3.Transform(bone, turn); _s.Orient(j, Quaternion.Normalize(Turn.Arc(now, to) * turn));
                _trail[i + 1] = new Vector2(from.X + Turn.Sin(at) * reach, from.Z + Turn.Cos(at) * reach); before = at;
            }
        }

        private void Hands(bool cut, Vector3 move, float turned, Vector3 way, float c, float s, float v, float half, float dt)
        {
            float mx = move.X * c - move.Z * s, mz = move.X * s + move.Z * c, cd = Turn.Cos(turned), sd = Turn.Sin(turned), right = way.X * c - way.Z * s, ahead = way.X * s + way.Z * c, n = Math.Max(1e-3f, Turn.Length(right, ahead)); bool goes = v > 0.12f && _fall <= 0, busy = false; float tx = goes ? right / n : 0, tz = goes ? ahead / n : 1; foreach (Arm a in _arms) if (a.Step < 1) busy = true;
            for (int i = 0; i < 2; i++)
            {
                Arm a = _arms[i]; float u = Turn.Repeat(_phase - i * 0.5f), lift = 0; Vector2 home = a.Home + new Vector2(a.Side * 0.05f, -0.04f) * _raise + new Vector2(a.Side * 0.10f, 0.12f - i * 0.22f) * _fall; if (cut) { a.At = home; a.Down = true; a.Step = 1; a.Lift = 0; }
                if (a.Down) { float px = a.At.X - mx, pz = a.At.Y - mz; a.At = new Vector2(px * cd - pz * sd, px * sd + pz * cd); }
                Vector2 stray = a.At - home;
                if (goes)
                {
                    // Drawn too far from where it may hold, by a sharp turn, it lets go and takes hold anew, whatever the stride says.
                    if (a.Step >= 1 && a.Down && stray.Length() > half + 0.20f) { a.Down = false; a.Step = 0; a.From = a.At; }
                    if (a.Step < 1) { a.Step = Math.Min(1, a.Step + dt / 0.2f); float k = a.Step, e = k * k * (3 - 2 * k); a.At = Vector2.Lerp(a.From, home + new Vector2(tx * half, tz * half) * 0.6f, e); lift = Turn.Sin(Turn.Pi * k) * 0.13f; if (k >= 1) a.Down = true; }
                    else if (u < Duty || a.Down && u > 0.88f) a.Down = true;
                    else
                    {
                        if (a.Down) { a.Down = false; a.From = a.At; a.Start = u; }
                        float k = Turn.Clamp((u - a.Start) / (1 - a.Start)), e = k * k * (3 - 2 * k); a.At = Vector2.Lerp(a.From, home + new Vector2(tx * half, tz * half), e); a.At.X += a.Side * Turn.Sin(Turn.Pi * k) * 0.06f; lift = Turn.Sin(Turn.Pi * Math.Min(1, k * 1.04f)) * 0.15f;
                    }
                }
                else
                {
                    if (!a.Down) { a.Down = true; a.Step = 0; a.From = a.At; } // It stops with a hand in the air, and lays it down.
                    if (a.Step >= 1 && !busy && stray.Length() > 0.10f) { a.Step = 0; a.From = a.At; busy = true; }
                    if (a.Step < 1) { a.Step = Math.Min(1, a.Step + dt / 0.28f); float k = a.Step, e = k * k * (3 - 2 * k); a.At = Vector2.Lerp(a.From, home, e); lift = Turn.Sin(Turn.Pi * k) * 0.09f; }
                }
                a.Lift = Turn.Damp(a.Lift, lift, 40, dt); float earth = Ground(a.At.X, a.At.Y); var to = new Vector3(a.At.X, _wrist - _fall * 0.05f + earth + a.Lift, a.At.Y);
                // Elbows stand out and up, higher than the back when it lies low. The hand lies on its claws, and hangs from the wrist while it is in the air.
                _s.Reach(a.Up, a.Mid, a.Hand, to, new Vector3(a.Side * (0.8f + 0.5f * _fall), 0.75f - 0.5f * _fall, -0.35f), 0.35f); float droop = Turn.Clamp(a.Lift / 0.15f); _s.Orient(a.Hand, Turn.Euler(droop * 0.75f + _fall * 0.25f, a.Side * (0.10f + 0.1f * _raise), 0)); _s.Orient(a.Tip, Quaternion.Normalize(_s.R[a.Hand] * Turn.Euler(droop * -0.25f, 0, 0)));
            }
            foreach (Hinge h in _hinges) h.Calm(_s, dt);
        }

        private void Flinch(in ActorFrame f, float dt)
        {
            _told = Math.Max(0, _told - dt); if (f.Health < _healthBefore - 0.003f && _told <= 0) Hurt(Vector3.Zero, Turn.Clamp((_healthBefore - f.Health) * 6)); _healthBefore = f.Health; int n = Math.Max(1, (int)Math.Ceiling(dt / 0.01f)); float q = dt / n;
            for (int i = 0; i < n; i++) { _flinchSpeed += (-_flinch * 170 - _flinchSpeed * 13) * q; _flinch += _flinchSpeed * q; } _flinch = Turn.Limit(_flinch, 0.8f);
        }

        private void Gaze(in ActorFrame f, float dt)
        {
            float turn = 0, bend = 0; if (f.HasLookAt && _fall <= 0) { Vector3 to = f.LookAt - f.Place; float at = Turn.Wrap((float)Math.Atan2(to.X, to.Z) - f.Yaw); if (Math.Abs(at) < 2.4f) turn = Turn.Clamp(at, -1.2f, 1.2f); bend = Turn.Clamp(-(to.Y - 0.7f) / Math.Max(1, Turn.Length(to.X, to.Z)), -0.4f, 0.4f); }
            _gazeTurn = Turn.Damp(_gazeTurn, turn, 6, dt); _gazeBend = Turn.Damp(_gazeBend, bend, 6, dt);
        }
    }
}
