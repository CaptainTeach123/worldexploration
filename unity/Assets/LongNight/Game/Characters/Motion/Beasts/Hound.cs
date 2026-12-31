#nullable enable
using System;
using System.Numerics;

namespace LongNight.Motion
{
    /// <summary>
    /// The hound on four legs. Paws are planted in the world and the legs reach for them, so nothing slides at any
    /// speed or on any slope, and the spine bends and straightens with each bound. Key poses lie over all of that.
    /// </summary>
    public sealed partial class Hound : IFigure
    {
        private sealed class Leg
        {
            public bool Fore; public int Side, Up, Mid, Foot, Paw; public float HomeX, HomeZ; public Vector3 Shin;
            public Vector2 At, From; public float Lift, Step = 1, Start; public bool Down = true;
        }

        /// <summary>The moment in the stride at which each paw lands: fore left, fore right, hind left, hind right. A walk has four beats, a trot pairs diagonals, and a gallop throws the hind legs under together.</summary>
        private static readonly float[] Walk = { 0.25f, 0.75f, 0, 0.5f }, Trot = { 0, 0.5f, 0.5f, 0 }, Gallop = { 0.52f, 0.66f, 0, 0.12f };
        private readonly Solver _s; private readonly Leg[] _legs; private readonly Hinge[] _hinges; private readonly Pose _pose; private readonly Inertia _inertia; private readonly float[] _v = new float[Key.Channels];
        private readonly int _pelvis, _spine, _chest, _neck, _head, _tail1, _tail2; private readonly float _height; private readonly Vector3[] _rest;
        private bool _born; private Vector3 _place, _flinch, _flinchSpeed; private float _yaw, _speed, _phase, _t, _low, _slope, _lean, _drop, _dropSpeed, _gazeTurn, _gazeBend, _healthBefore = 1; private string _key = ""; private readonly float _seed; 

        public Solver Bones => _s; public float Facing { get; private set; } public Cloth Cloth { get; }
        public Track? Blow { get; private set; }

        private readonly bool _isRibling;

        /// <param name="isRibling">Moves by <see cref="RiblingActs"/>: it does not breathe, and stops dead.</param>
        public Hound(Skeleton rig, int seed, bool isRibling = false)
        {
            _isRibling = isRibling; _under = Under;
            _s = new Solver(rig, rig.Joints.Length); _pose = new Pose(rig.Joints.Length); _inertia = new Inertia(rig.Joints.Length); Cloth = new Cloth(_s, null); _seed = Turn.Repeat(seed * 0.618034f); _t = _seed * 9; _phase = _seed;
            _pelvis = rig.Of("Pelvis"); _spine = rig.Of("Spine"); _chest = rig.Of("Chest"); _neck = rig.Of("Neck"); _head = rig.Of("Head"); _tail1 = rig.Of("Tail1"); _tail2 = rig.Of("Tail2"); _height = rig.Joints[_pelvis].Position.Y; _rest = new Vector3[rig.Joints.Length]; for (int i = 0; i < _rest.Length; i++) _rest[i] = rig.Joints[i].Position;
            Leg Fore(string s, int side) { int paw = rig.Of("ForePaw" + s); return new Leg { Fore = true, Side = side, Up = rig.Of("ForeUpper" + s), Mid = rig.Of("ForeLower" + s), Foot = paw, Paw = paw, HomeX = side * 0.12f, HomeZ = 0.3f }; }
            Leg Hind(string s, int side) { int foot = rig.Of("HindFoot" + s), paw = rig.Of("HindPaw" + s); return new Leg { Side = side, Up = rig.Of("HindThigh" + s), Mid = rig.Of("HindShin" + s), Foot = foot, Paw = paw, HomeX = side * 0.15f, HomeZ = -0.5f, Shin = rig.Joints[foot].Position - rig.Joints[paw].Position }; }
            _legs = new[] { Fore("L", -1), Fore("R", 1), Hind("L", -1), Hind("R", 1) }; _hinges = new Hinge[4]; for (int i = 0; i < 4; i++) _hinges[i] = new Hinge(_legs[i].Fore ? _chest : _pelvis, _legs[i].Up, _legs[i].Mid, _legs[i].Foot);
            if (rig.Name != "hound") Fit(rig);
        }

        public void Forget() { _born = false; _inertia.Forget(); _key = ""; foreach (Hinge h in _hinges) h.Forget(); }
        private float _toldOfBlow;
        public void Hurt(Vector3 from, float strength) { if (from != Vector3.Zero) _toldOfBlow = 0.35f; Vector3 o = from == Vector3.Zero ? Vector3.UnitZ : Turn.Unit(Vector3.Transform(from, Turn.Yaw(-_yaw)), Vector3.UnitZ); _hurtFrom = o; _flinchSpeed += new Vector3(-o.Z * 0.6f, -o.X, o.X * 0.7f) * ((1.5f + 5 * strength) * (_isRibling ? _fits ? 1.3f : 1.7f : 1)); }

        public void Update(in ActorFrame f, float dt, IGround? ground)
        {
            if (dt <= 0) return; string act = string.IsNullOrEmpty(f.Act) ? "idle" : f.Act; if (_isRibling) act = Fallen(act, f.ActTime, dt); bool isStill = _isRibling && RiblingActs.IsStill(act), isDead = act.StartsWith("dead", StringComparison.Ordinal); if (!isStill) _t += dt; Vector3 move = f.Place - _place; float speed = Turn.Length(f.Velocity.X, f.Velocity.Z), turned = Turn.Wrap(f.Yaw - _yaw); bool cut = !_born || Turn.Length(move.X, move.Z) > 0.8f + speed * dt * 3;
            if (cut) { _born = true; move = Vector3.Zero; turned = 0; _speed = speed; _inertia.Forget(); _key = ""; _limp = _limpLeft = 0; }
            Vector3 way = f.Velocity; if (speed < 0.05f && Turn.Length(move.X, move.Z) / dt > 0.3f) { way = move / dt; speed = Turn.Length(way.X, way.Z); }
            _place = f.Place; _yaw = f.Yaw; Facing = f.Yaw; _speed = Turn.Damp(_speed, speed, speed > 9 ? 40 : 9, dt); float c = Turn.Cos(f.Yaw), s = Turn.Sin(f.Yaw), v = _speed;

            Track? track = (_isRibling ? RiblingActs.Of(act) : null) ?? HoundActs.Of(act); Blow = track; bool runs = act == "press" || act == "spent" || act == "hound_course" && track != null && f.ActTime > track.Warn && f.ActTime < track.Warn + track.Active; if (track != null) { track.Sample(f.ActTime, _v); if (_mirrors) Mirror(); Tremble(track, f.ActTime); if (!_isRibling) Pant(track, f.ActTime, isDead); } else Array.Clear(_v, 0, _v.Length);
            Vector3 body = At(Key.HipsAt), pelvis = At(Key.HipTurn), chest = At(Key.ChestTurn), head = At(Key.HeadTurn), neck = At(Key.RightAt), tail = At(Key.LeftAt);

            // So small a body gives way as a whole: ribs, hips and the nearer legs.
            if (_isRibling) { chest += _flinch * 0.8f; pelvis += new Vector3(_flinch.X * 0.3f, _flinch.Y * 0.4f, _flinch.Z * 0.5f); body += new Vector3(_flinch.Y * 0.22f, -0.12f * Math.Min(1, _flinch.Length()), _flinch.X * 0.3f); }

            // Gait: how long each paw stays down, and how far the body goes in one stride.
            float gallop = Turn.Smooth(4.4f, 6.2f, v), trot = Turn.Smooth(1.3f, 2.2f, v), go = Turn.Smooth(0.1f, 0.7f, v), stride = Math.Min(2.9f, 0.72f + 0.32f * v) + Math.Max(0, v - 9) * 0.12f, duty = Turn.Mix(Turn.Mix(0.66f, 0.5f, trot), 0.265f, gallop), half = Math.Min(duty * stride / 2, 0.42f); bool goes = v > 0.14f, leaps = track != null && (act == "hound_pounce" || act == "ribling_spring") && f.ActTime > track.Warn && f.ActTime < track.Warn + track.Active;
            _phase = Turn.Repeat(_phase + Math.Min(0.4f, Turn.Length(move.X, move.Z) / stride)); float ph = _phase * Turn.Tau, right = way.X * c - way.Z * s, ahead = way.X * s + way.Z * c, n = Math.Max(1e-3f, Turn.Length(right, ahead)), tx = goes ? right / n : 0, tz = goes ? ahead / n : 1;
            float stalk = _isRibling ? RiblingActs.Low(act) : act == "stare" ? 0.55f : act == "walk" || act == "idle" || act == "move" ? 0.4f * (1 - trot * 0.6f) : 0; _low = Turn.Damp(_low, track == null ? stalk : 0, _isRibling ? 9 : 4, dt); _ground = ground; _groundPlace = f.Place; _groundYaw = f.Yaw;
            float gf = Under(0, 0.4f), gb = Under(0, -0.4f); _slope = Turn.Damp(_slope, (float)Math.Atan2(gb - gf, 0.8f) * 0.85f, 10, dt); _lean = Turn.Damp(_lean, Turn.Clamp(-turned / dt * v * 0.014f, -0.24f, 0.24f), 6, dt); Flinch(f, dt);

            // Trunk. Between blows it breathes, circles low, and never holds quite still.
            float beat = Turn.Sin(ph * 2 + 0.6f), bound = Turn.Sin(ph + 0.9f), breath = Turn.Sin(_t * 1.7f), sway = Turn.Sin(ph) * go * (1 - gallop), flex = Turn.Sin(ph - 0.5f), still = 1 - go, L = _low; for (int i = 0; i < _pose.Q.Length; i++) _pose.Q[i] = Quaternion.Identity;
            float y = -L * (_isRibling && _fits ? 0.28f : 0.17f) + (1 - gallop) * beat * 0.015f * go * (0.4f + trot * 0.8f) + gallop * bound * 0.063f + breath * 0.010f; Vector3 hip = _rest[_pelvis] + new Vector3(Turn.Wander(_t * 0.5f, _seed) * 0.02f * still, y + gb * 0.9f, 0) + body; _pose.Hip = hip / _height; float ribs = 1 + tail.Z * 0.5f;
            // Under a third of its strength one of its hind legs no longer carries it.
            _lame = Turn.Damp(_lame, _isRibling && track == null && f.Health > 0 && f.Health < 0.34f ? 1 : 0, 5, dt); float drags = _lame * go * Math.Max(0, Turn.Sin(ph)); if (_lame > 0.001f) { pelvis += new Vector3(-0.16f, 0, 0.42f) * drags; chest += new Vector3(0.12f, 0, -0.14f) * drags; neck += new Vector3(0.35f, 0, 0) * drags; _pose.Hip -= new Vector3(0, 0.17f * drags, 0) / _height; }
            Set(_pelvis, _slope + gallop * flex * 0.26f - (_isRibling && _fits ? L * 0.20f : 0), -sway * 0.07f, _lean - sway * 0.03f); _pose.Q[_pelvis] = Turn.Euler(pelvis.X, pelvis.Y, pelvis.Z) * _pose.Q[_pelvis];
            Set(_spine, -gallop * Turn.Sin(ph) * 0.3f + chest.X * 0.5f + breath * 0.015f * ribs, sway * 0.07f + chest.Y * 0.5f, chest.Z * 0.5f); Set(_chest, -gallop * Turn.Sin(ph + 0.5f) * 0.2f + L * 0.06f + chest.X * 0.5f, sway * 0.07f + chest.Y * 0.5f, chest.Z * 0.5f);
            // The head stays level and low, and fixed on its prey.
            float level = -(_slope * 0.7f + gallop * (flex * 0.26f - Turn.Sin(ph) * 0.3f - Turn.Sin(ph + 0.5f) * 0.2f)) * 0.8f; Gaze(f, track != null, dt); float own = track == null ? 1 : 0;
            Set(_neck, level * 0.6f + own * (0.35f * L + 0.24f * go + gallop * 0.22f) + neck.X + breath * 0.02f + _gazeBend * 0.4f + _flinch.X, -0.12f - sway * 0.05f + neck.Y + _gazeTurn * 0.5f + _flinch.Y, neck.Z + _flinch.Z);
            Set(_head, level * 0.4f - own * (0.22f * L + 0.14f * go) + head.X + _gazeBend * 0.6f + _flinch.X * 0.4f, -0.42f * (1 - 0.5f * Turn.Clamp(Math.Abs(head.Y) + Math.Abs(neck.Y))) + head.Y + _gazeTurn * 0.5f, head.Z + own * Turn.Wander(_t * 0.7f, _seed + 2) * 0.12f * still);
            Set(_tail1, -0.1f + own * (gallop * (0.85f + bound * 0.15f) + L * 0.15f) + tail.X, Turn.Sin(_t * 1.3f) * 0.14f - sway * 0.12f + tail.Y, 0); Set(_tail2, own * gallop * 0.3f + tail.X * 0.35f, Turn.Sin(_t * 1.3f - 0.8f) * 0.22f - sway * 0.1f + tail.Y * 0.6f, 0);
            if (_fits) Straighten(track, f.ActTime, head.Y, neck.Y);
            string key = track != null ? act : "free"; if (key != _key || _begins) { if (_key.Length > 0) _inertia.Start(_pose, _wasDown ? Math.Max(0.4f, track?.Blow.Ease ?? 0.4f) : track?.Blow.Ease ?? 0.3f); _key = key; _begins = false; } _inertia.Apply(_pose, dt); _s.Load(_pose);

            Paws(f, dt, move, turned, goes && !leaps && (track == null || runs), leaps, cut, tx, tz, half, duty, trot, gallop, v, _isRibling ? _limp : isDead ? Turn.Smooth(0.7f, 1.8f, f.ActTime) : 0, _under);
        }

        /// <summary>Kept, because a pack asks for it many times in every frame and must leave no garbage.</summary>
        private readonly Func<float, float, float> _under;
        private float _lame;
        private IGround? _ground; private Vector3 _groundPlace; private float _groundYaw;
        private float Under(float x, float z) => _ground == null ? 0 : Turn.Clamp(_ground.Height(_groundPlace.X + x * Turn.Cos(_groundYaw) + z * Turn.Sin(_groundYaw), _groundPlace.Z - x * Turn.Sin(_groundYaw) + z * Turn.Cos(_groundYaw), _groundPlace.Y) - _groundPlace.Y, -0.7f, 0.7f);

        private Vector3 At(int i) => new Vector3(_v[i], _v[i + 1], _v[i + 2]);
        private void Set(int j, float x, float y, float z) => _pose.Q[j] = Turn.Euler(x, y, z);
        private void Tremble(Track t, float time) { float k = t.Blow.Strain * Turn.Smooth(0.4f, 0.95f, time / t.Warn) * (time < t.Warn ? 1 : 0) * 0.012f; _v[Key.HipsAt] += Turn.Sin(_t * 61) * k * 0.4f; _v[Key.ChestTurn + 2] += Turn.Sin(_t * 53) * k; _v[Key.HeadTurn] += Turn.Sin(_t * 57) * k * 2; }

        /// <summary>After a blow it stands over its missed bite with heaving ribs.</summary>
        private void Pant(Track t, float time, bool dead) { float k = dead ? 0 : Turn.Smooth(0.15f, 0.6f, time - t.Hit), beat = Turn.Sin(_t * 11); _v[Key.ChestTurn] += beat * 0.035f * k; _v[Key.HipsAt + 1] += beat * 0.006f * k; _v[Key.RightAt] += Turn.Sin(_t * 11 - 0.9f) * 0.045f * k; _v[Key.LeftAt + 2] += k; }

        private void Flinch(in ActorFrame f, float dt)
        {
            _toldOfBlow = Math.Max(0, _toldOfBlow - dt); if (f.Health < _healthBefore - 0.003f && _toldOfBlow <= 0) Hurt(Vector3.Zero, Turn.Clamp((_healthBefore - f.Health) * 6)); _healthBefore = f.Health; int n = Math.Max(1, (int)Math.Ceiling(dt / 0.01f)); float q = dt / n;
            for (int i = 0; i < n; i++) { _flinchSpeed += (-_flinch * 170 - _flinchSpeed * 13) * q; _flinch += _flinchSpeed * q; } _flinch = Turn.Limit(_flinch, 0.8f);
        }

        private void Gaze(in ActorFrame f, bool busy, float dt)
        {
            float turn = 0, bend = 0; if (f.HasLookAt) { Vector3 to = f.LookAt - f.Place; float at = Turn.Wrap((float)Math.Atan2(to.X, to.Z) - f.Yaw); if (Math.Abs(at) < 2.4f) turn = Turn.Clamp(at, -1.3f, 1.3f); bend = Turn.Clamp(-(to.Y - 1) / Math.Max(1, Turn.Length(to.X, to.Z)), -0.4f, 0.4f); }
            float k = busy ? 0.25f : 1; _gazeTurn = Turn.Damp(_gazeTurn, turn * k, 6, dt); _gazeBend = Turn.Damp(_gazeBend, bend * k, 6, dt);
        }

        private void Paws(in ActorFrame f, float dt, Vector3 move, float turned, bool goes, bool leaps, bool cut, float tx, float tz, float half, float duty, float trot, float gallop, float v, float limp, Func<float, float, float> ground)
        {
            float c = Turn.Cos(f.Yaw), s = Turn.Sin(f.Yaw), mx = move.X * c - move.Z * s, mz = move.X * s + move.Z * c, cd = Turn.Cos(turned), sd = Turn.Sin(turned), need = 0; bool busy = false; foreach (Leg l in _legs) if (l.Step < 1) busy = true;
            for (int i = 0; i < 4; i++)
            {
                Leg l = _legs[i]; float off = Turn.Mix(Turn.Mix(Walk[i], Trot[i], trot), Gallop[i], gallop), u = Turn.Repeat(_phase - off), lift = 0; var home = new Vector2(l.HomeX, l.HomeZ); float reach = l.Fore ? _v[i == 0 ? Key.ElbowAt : Key.ElbowAt + 1] : 0, raise = l.Fore ? _v[i == 0 ? Key.RaiseAt : Key.RaiseAt + 1] : 0;
                if (cut) { l.At = home; l.Down = true; l.Step = 1; l.Lift = 0; }
                // The world slides past underneath as the body moves.
                if (l.Down) { float px = l.At.X - mx, pz = l.At.Y - mz; l.At = new Vector2(px * cd - pz * sd, px * sd + pz * cd); }
                Vector2 stray = l.At - home;
                if (leaps || raise > 0.02f)
                {
                    // In the air forelegs reach ahead, and hind legs trail.
                    l.Down = false; l.Step = 1; var want = l.Fore ? new Vector2(l.HomeX, l.HomeZ + 0.10f + reach) : new Vector2(l.HomeX, l.HomeZ - (leaps ? 0.38f : 0)); l.At = Vector2.Lerp(l.At, want, Turn.Pull(leaps ? 12 : 16, dt)); lift = l.Fore ? raise : leaps ? 0.30f : 0; l.From = l.At;
                }
                else if (goes)
                {
                    if (l.Step < 1) { l.Step = 1; l.Down = true; }
                    if (u < duty || l.Down && u > 0.88f) { if (!l.Down) l.Down = true; if (stray.Length() > half + 0.28f) { l.Down = false; l.From = l.At; l.Start = duty; } }
                    else
                    {
                        if (l.Down) { l.Down = false; l.From = l.At; l.Start = u; } // It may leave the ground late, and then has less time for its way. When it is too late, it waits for the next stride.
                        float k = Turn.Clamp((u - l.Start) / (1 - l.Start)), e = k * k * (3 - 2 * k); var next = new Vector2(l.HomeX * (1 - gallop * 0.25f) + tx * half, l.HomeZ + tz * half * (1 + 0.1f * gallop)); l.At = Vector2.Lerp(l.From, next, e); lift = Turn.Sin(Turn.Pi * Math.Min(1, k * 1.04f)) * (0.09f + 0.05f * trot + 0.13f * gallop) * Math.Min(1, 0.35f + v * 0.4f);
                    }
                }
                else
                {
                    if (!l.Down) { l.Down = true; l.Step = 0; l.From = l.At; }
                    // Standing: one paw at a time finds its place again.
                    if (l.Step >= 1 && !busy && stray.Length() > 0.13f) { l.Step = 0; l.From = l.At; busy = true; }
                    if (l.Step < 1) { l.Step = Math.Min(1, l.Step + dt / 0.2f); float k = l.Step, e = k * k * (3 - 2 * k); l.At = Vector2.Lerp(l.From, home, e); lift = Turn.Sin(Turn.Pi * k) * 0.07f; }
                }
                l.Lift = Turn.Damp(l.Lift, lift, 40, dt); float len = (l.Fore ? _s.Span(l.Up, l.Mid) + _s.Span(l.Mid, l.Paw) : _s.Span(l.Up, l.Mid) + _s.Span(l.Mid, l.Foot) + l.Shin.Length() * 0.94f) * 0.985f, dx = l.At.X - _s.P[l.Up].X, dz = l.At.Y - _s.P[l.Up].Z; if (l.Lift < 0.02f) need = Math.Max(need, _s.P[l.Up].Y - 0.026f - ground(l.At.X, l.At.Y) - (float)Math.Sqrt(Math.Max(0.04f, len * len - dx * dx - dz * dz)));
            }
            need = Turn.Clamp(need, 0, 0.32f) * (1 - limp); int n = Math.Max(1, (int)Math.Ceiling(dt / 0.006f)); float q = dt / n, w = need > _drop ? 50 : 16; for (int i = 0; i < n; i++) { _dropSpeed += ((need - _drop) * w * w - _dropSpeed * 2 * w) * q; _drop += _dropSpeed * q; } _s.Shift(new Vector3(0, -_drop, 0));
            if (_isRibling && Blow != null && Lowest() is float deep && deep < 0) _s.Shift(new Vector3(0, -deep, 0));
            if (limp > 0) _s.Shift(new Vector3(0, -Lowest() * limp, 0)); // The carcass lies on its flank, and the legs lie wherever that leaves them.
            if (_fits && Blow != null) Settle(limp);
            foreach (Leg l in _legs)
            {
                var to = new Vector3(l.At.X, 0.026f + ground(l.At.X, l.At.Y) + l.Lift, l.At.Y); if (limp > 0) to = Vector3.Lerp(to, Slack(l), limp); Vector3 root = _s.P[l.Up];
                if (_fits && limp > 0) to.Y = Turn.Mix(to.Y, Math.Max(0.07f, to.Y * Turn.Mix(0.25f, 0.9f, _curl)), limp); // Dead legs lie down. Those of one on its back stay up, and are drawn in.
                if (l.Fore) { _s.Reach(l.Up, l.Mid, l.Paw, to, new Vector3(0, 0, -1)); continue; }
                // The hock leans with the leg, and folds while the paw is in the air.
                float lean = Turn.Clamp((to.Z - root.Z - 0.06f) / 0.55f, -1), high = Turn.Clamp(l.Lift / 0.22f), a = (0.1f - lean * 0.5f + high * 0.75f + _low * 0.3f) * (1 - limp); Quaternion hock = Turn.Euler(a, 0, 0); if (limp > 0) hock = Turn.Blend(hock, _s.R[_pelvis], limp);
                _s.Orient(l.Foot, hock); _s.Reach(l.Up, l.Mid, l.Foot, to + Vector3.Transform(l.Shin, hock), new Vector3(0, 0, 1)); _s.Orient(l.Foot, hock);
            }
            if (_fits) Level(limp);
            foreach (Hinge h in _hinges) h.Calm(_s, dt);
            if (_fits && (limp > 0 || _isRibling && Blow != null && Blow.Blow.Name.StartsWith("dead", StringComparison.Ordinal))) { float deepest = Lowest(true); if (deepest < 0) _s.Shift(new Vector3(0, -deepest * (limp > 0 && _limpLeft != 0 ? Math.Min(1, limp * 2) : 1), 0)); } // The hinges may have turned a knee down again.
            Trail(_tail1, _s.P[_tail2] - _s.P[_tail1], 0.06f, ground); Trail(_tail2, Vector3.Transform(new Vector3(0.03f, -0.52f, -0.10f), _s.R[_tail2]), 0.03f, ground);
            if (_fits) Muzzle(ground);
        }
        /// <summary>A tail that would go through the ground is laid along it.</summary>
        private void Trail(int joint, Vector3 bone, float above, Func<float, float, float> ground)
        {
            Vector3 from = _s.P[joint], end = from + bone; float low = ground(end.X, end.Z) + above; if (end.Y >= low) return; float length = bone.Length(), y = Turn.Clamp((low - from.Y) / length, -1), flat = (float)Math.Sqrt(1 - y * y); Vector3 away = Turn.Unit(new Vector3(bone.X, 0, bone.Z - 0.05f), -Vector3.UnitZ);
            _s.Rotate(joint, Turn.Arc(bone, away * flat + new Vector3(0, y, 0)));
        }

        /// <summary>Boxes round the parts of the trunk: from the joint to the lowest and to the highest corner at rest.</summary>
        private static readonly (Vector3 Low, Vector3 High)[] Flesh = { (new Vector3(-0.15f, -0.13f, -0.09f), new Vector3(0.13f, 0.19f, 0.32f)), (new Vector3(-0.21f, -0.27f, -0.10f), new Vector3(0.14f, 0.17f, 0.40f)), (new Vector3(-0.05f, -0.17f, -0.07f), new Vector3(0.20f, 0.14f, 0.28f)) };
        private float Lowest()
        {
            if (_fits) { float own = Lowest(false); if (own < 8) return own; }
            float low = 9; for (int i = 0; i < 3; i++) { int j = i == 0 ? _pelvis : i == 1 ? _chest : _head; Vector3 up = Vector3.Transform(Vector3.UnitY, Quaternion.Conjugate(_s.R[j])), a = Flesh[i].Low * up, b = Flesh[i].High * up; low = Math.Min(low, _s.P[j].Y + (Math.Min(a.X, b.X) + Math.Min(a.Y, b.Y) + Math.Min(a.Z, b.Z)) * 0.82f); }
            return low;
        }

        /// <summary>Where a paw hangs when nothing holds the leg: as at rest against the trunk, a little drawn in, and never below the ground.</summary>
        private Vector3 Slack(Leg l) { int trunk = l.Fore ? _chest : _pelvis; Vector3 p = _s.At(trunk, (_rest[l.Paw] - _rest[trunk]) * new Vector3(1 + 1.1f * _splay, 0.86f - 0.36f * _curl - 0.30f * _splay, 1) + new Vector3(l.Side * 0.16f * _splay, 0, (l.Fore ? 0.12f : 0.18f) + (l.Fore ? 0.16f : -0.42f) * _splay)); p.Y = Math.Max(p.Y, 0.03f); return p; }
    }
}
