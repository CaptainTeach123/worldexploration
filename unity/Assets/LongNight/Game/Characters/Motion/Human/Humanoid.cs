#nullable enable
using System;
using System.Numerics;

namespace LongNight.Motion
{
    /// <summary>
    /// Moves one person, or one beast on two legs. The act and its time come from the server and are never waited
    /// for: whatever changes, the new motion plays at once and only the gap to the old one fades.
    /// <para>
    /// Each frame goes the same way: legs from the gait, the whole body from key poses or single clips, one place
    /// where every jump is smoothed, then feet on the ground, hands on their weapon, and cloth last of all.
    /// </para>
    /// </summary>
    public sealed partial class Humanoid : IFigure
    {
        /// <summary>One more than the bones: the weapon against the right hand is eased together with them.</summary>
        private readonly int _tool;
        private readonly Skeleton _rig; private readonly ClipSet _clips; private readonly Style _style; private readonly Solver _s;
        private readonly Body _body; private readonly Feet _feet; private readonly Inertia _inertia;
        private readonly Hinge[] _hinges; private readonly Fingers? _rightFingers, _leftFingers; private readonly ArmEase _rightEase, _leftEase; private readonly Pose _pose, _a, _b;
        private readonly float[] _upper, _legs;
        /// <summary>Height of a body whose shoulders stand at 0.80, in metres. Key poses are written for it.</summary>
        private readonly float _tall;
        private readonly float _h, _seed;
        private readonly int _hips, _low, _mid, _chest, _neck, _head, _ls, _la, _lf, _lh, _rs, _ra, _rf, _rh, _lu, _ll, _ru, _rl;
        private readonly Quaternion[] _rest;

        private bool _born; private Vector3 _place; private float _yaw, _clock, _speed, _dt;
        private string _act = ""; private MotionKey _key; private float _actTime; private int _count;
        private Vector3 _move; private float _turned;

        public Solver Bones => _s;
        public Cloth Cloth { get; }
        public Feet Feet => _feet;
        public Body Solids => _body;
        public float Facing { get; private set; }
        public Held Weapon, Lantern;
        public float Stature => _tall;
        /// <summary>What it never lets go of, or null.</summary>
        public string? Holds => _style.Holds;
        /// <summary>Name of the motion that plays, for tests and for looking at strips.</summary>
        public MotionKey Playing => _key;
        /// <summary>The blow that is under way, for sound and light.</summary>
        public Track? Blow { get; private set; }
        /// <summary>The spell or the change of aura that is under way. See <see cref="Arts"/>.</summary>
        public Track? Art => _art;

        public Humanoid(Skeleton rig, ClipSet clips, Style style, int seed)
        {
            _rig = rig; _clips = clips; _style = style; int n = clips.Joints.Length; _tool = n; _s = new Solver(rig, n);
            for (int i = 0; i < n; i++) if (rig.Joints[i].Name != clips.Joints[i]) throw new System.IO.InvalidDataException($"The skeleton of {rig.Name} has {rig.Joints[i].Name} where the clips have {clips.Joints[i]}. Run tools/unity/characters.py again.");
            _body = new Body(_s); _feet = new Feet(_s); _inertia = new Inertia(n + 1); _pose = new Pose(n + 1); _a = new Pose(n + 1); _b = new Pose(n + 1); Cloth = new Cloth(_s, _body);
            _upper = new float[n + 1]; _legs = new float[n + 1];
            for (int i = 0; i < n; i++) { string j = clips.Joints[i]; bool leg = j == "Hips" || j.EndsWith("Leg") || j.EndsWith("Foot") || j.EndsWith("ToeBase"); _upper[i] = leg ? 0 : 1; _legs[i] = leg ? 1 : 0; }
            _upper[n] = 1;
            _hips = rig.Of("Hips"); _low = rig.Of("Spine02"); _mid = rig.Of("Spine01"); _chest = rig.Of("Spine"); _neck = rig.Of("neck"); _head = rig.Of("Head");
            _ls = rig.Of("LeftShoulder"); _la = rig.Of("LeftArm"); _lf = rig.Of("LeftForeArm"); _lh = rig.Of("LeftHand"); _rs = rig.Of("RightShoulder"); _ra = rig.Of("RightArm"); _rf = rig.Of("RightForeArm"); _rh = rig.Of("RightHand");
            _lu = rig.Of("LeftUpLeg"); _ll = rig.Of("LeftLeg"); _ru = rig.Of("RightUpLeg"); _rl = rig.Of("RightLeg");
            _rightEase = new ArmEase(_chest, _ra, _rf, _rh); _leftEase = new ArmEase(_chest, _la, _lf, _lh);
            _hinges = new[] { new Hinge(_chest, _ra, _rf, _rh), new Hinge(_chest, _la, _lf, _lh), new Hinge(_hips, _lu, _ll, rig.Of("LeftFoot")), new Hinge(_hips, _ru, _rl, rig.Of("RightFoot")) };
            _rightFingers = Fingers.Of(rig, _s, "Right"); _leftFingers = Fingers.Of(rig, _s, "Left");
            _rest = new Quaternion[n]; for (int i = 0; i < n; i++) _rest[i] = rig.Joints[i].Rotation;
            _tall = rig.Joints[_ra].Position.Y / 0.80f; _h = rig.HipHeight; _seed = Turn.Repeat(seed * 0.618034f + 0.13f);
            _clock = _seed * 40; _phase = _seed; _glanceAt = _clock + 1 + _seed * 3; _random = (uint)(seed * 747796405 + 12345) | 1; _count = seed & 0xff;
            _palm = new Vector3(0, 0.047f, 0.016f) * _tall; Measure();
        }

        private uint _random;
        private float Chance() { _random ^= _random << 13; _random ^= _random >> 17; _random ^= _random << 5; return (_random & 0xffffff) / (float)0x1000000; }

        public void Forget() { _born = false; _liesNow = Quaternion.Identity; _fresh = true; _key = default; _feet.Forget(); Cloth.Forget(); _inertia.Forget(); _rightEase.Forget(); _leftEase.Forget(); foreach (Hinge h in _hinges) h.Forget(); }

        public void Update(in ActorFrame told, float dt, IGround? ground)
        {
            if (dt <= 0) return;
            ActorFrame f = told; TakeUp(ref f); _dt = dt; string act = string.IsNullOrEmpty(f.Act) || f.Act == "talk" ? "move" : f.Act; if (_style.Falls && act == "thrown" && f.ActTime > 0.78f) act = "thrown_up";
            Vector3 step = f.Place - _place; float speed = Turn.Length(f.Velocity.X, f.Velocity.Z);
            // After a gap the body is simply somewhere else, and feet must not stretch across it.
            if (!_born || Turn.Length(step.X, step.Z) > 0.6f + speed * dt * 3) { Forget(); _born = true; step = Vector3.Zero; _speed = speed; _yaw = f.Yaw; _act = ""; _air = 0; }
            // At the end of a chain nobody runs. Whatever follows from a pace is that of a run, and not of something thrown.
            if (act == "haul" && speed > 6) { f.Velocity *= 6 / speed; speed = 6; }
            Vector3 velocity = f.Velocity; float covered = Turn.Length(step.X, step.Z) / dt;
            if (speed < 0.05f && covered > 0.3f) { velocity = step / dt; speed = covered; }
            _move = step; _turned = Turn.Wrap(f.Yaw - _yaw); _place = f.Place; _yaw = f.Yaw; if (!_style.Falls || act != "still" && act != "stare" && act != "tilt") _clock += dt; // A shade that stands does not breathe.
            float before = _speed; _speed = Turn.Damp(_speed, speed, 16, dt);
            float c = Turn.Cos(f.Yaw), s = Turn.Sin(f.Yaw); var own = new Vector2(velocity.X * c - velocity.Z * s, velocity.X * s + velocity.Z * c);

            Begin(act, f, own); Airborne(f, ground, dt);
            Temper(f, act, dt);
            float walk = Travel(f, act, own, dt);
            MotionKey key = Perform(f, act, walk, dt);
            Bear(f, walk, dt); Sign(f, walk, dt);
            Limp(walk); OneArm(f, act, walk, dt);
            Lean(velocity, before, own, dt);
            Look(f, own, dt);

            // Everything above may change from one frame to the next. Here it becomes one movement.
            for (int i = 0; i < _s.Core; i++) _pose.Q[i] = _s.Q[i];
            _pose.Hip = _s.P[_hips] / _h; _pose.Q[_tool] = _toolTurn;
            bool changed = !_key.IsNone && !key.Equals(_key); if (changed) _inertia.Start(_pose, _ease); _key = key;
            _rightEase.Read(_s, changed, _ease); _leftEase.Read(_s, changed, _ease);
            _inertia.Apply(_pose, dt); _s.Load(_pose); _toolTurn = _pose.Q[_tool]; _rightEase.Write(_s, dt); _leftEase.Write(_s, dt);

            Stand(f, ground, own, walk, dt);
            _body.Update();
            Hold(f, act, walk, dt); foreach (Hinge h in _hinges) h.Calm(_s, dt);
            Seat();
            Turnabout(f, act, dt); Cover();
            if (!f.Far) { _body.Update(); Cloth.Simple = f.Plain; Cloth.Update(f.Place, Turn.Yaw(Facing), dt, _air < 0.5f ? ground : null); } else for (int j = _s.Core; j < _s.P.Length; j++) _s.Follow(j);
            bool limp = Single.IsFall(act) && !_style.Falls; float claws = _style.Beast != null ? 0.12f : _art != null ? _artHands : Turn.Mix(0.3f, 0.52f, _shade); if (_style.Beast != null && Blow != null && f.ActTime < Blow.Warn) claws = 0;
            _rightFingers?.Update(_s, Weapon.Shown && !Weapon.Loose && _drawn > 0.5f || PropName.Length > 0 && Prop.Shown && _load != Load.Left || Other.Shown && _load == Load.Pair ? 0.95f : limp ? 0.35f : claws, dt); _leftFingers?.Update(_s, _light > 0.3f || _shownBoth > 0.5f || Prop.Shown && (_load == Load.Left || _load == Load.Arms || _load == Load.Cart) ? 0.95f : limp ? 0.35f : _art == null && _guard > 0.5f || Blow != null && _style.Beast == null ? 0.65f : claws, dt);
        }

        /// <summary>Notices that a new act has begun.</summary>
        private void Begin(string act, in ActorFrame f, Vector2 own)
        {
            bool again = act == _act && f.ActTime + 0.12f < _actTime && (Arsenal.IsBlow(f.Weapon, act) || Arts.Of(act) != null || act == "stagger" || act == "dodge" || BeastActs.Has(_style.Beast ?? "", act));
            if (act == _act && !again) { _actTime = f.ActTime; return; }
            string was = _act; _act = act; _actTime = f.ActTime; _count++;
            string single = act;
            if (act == "dodge")
            {
                // Ahead or to the side it is a roll. Backwards it is a spring, with the eyes on the danger.
                _dodge = own.Length() > 0.5f ? (float)Math.Atan2(own.X, own.Y) : Turn.Pi;
                single = Math.Abs(_dodge) > 2.1f ? "spring" : "roll"; if (single == "spring") _hop = 0;
            }
            bool wasFlat = was == "drag" || Single.IsFall(was);
            bool rises = wasFlat && (act == "move" || act == "thrown_up" || _style.Falls && !Single.IsFall(act)); _shudder = _style.Falls && Single.IsDead(act) && wasFlat && _single != null ? 0 : -1; if (Single.IsFall(act) && !wasFlat) { _aloft = true; _fallen = _fallSpeed = 0; } Single? next = _style.Beast != null ? OfFiend(act, was, wasFlat) : rises ? _onBack ? Single.SitUp : Single.GetUp : Single.IsFall(act) ? wasFlat ? _single : Fallen() : act == "drag" ? Single.DragFrom(_onBack) : Single.Of(single, _count);
            if (next != null && next.Free && next != Single.Roll) _onBack = next.OnBack; if (wasFlat && !Single.IsFall(act) && act != "drag" && Arsenal.GripOf(f.Weapon)?.StowJoint != null) _drawn = 0; // Whoever has just been on the ground has put the weapon away, or it would swing through them on the way up.
            if (next != null) { if (next != _single) _singleTime = rises ? 0 : f.ActTime; _single = next; }
            else if (_single != null && !(_single.Tail && act == "move")) _single = null;
            if (act == "stagger") Stagger();
            if (Arts.Of(act) != null) _held = f.Weapon != null && _drawn > 0.5f;
            if (!Single.IsFall(act)) _dropped = false;
        }

        /// <summary>A shade falls as people do. The number behind a death says which of them it is, so that no two in a row are the same.</summary>
        private Single? OfFiend(string act, string was, bool wasFlat)
        {
            if (!_style.Falls) return null;
            // Whatever begins while it lies there, the sun as well, it has to get up first.
            if (was == "thrown_up" && !Single.IsFall(act) && _single != null) return _single;
            if (act == "thrown_up" || wasFlat && !Single.IsFall(act)) return Single.Quickly(_onBack ? Single.SitUp : Single.GetUp, 0.66f);
            if (act == "thrown") return Single.Quickly(Fallen(), 0.68f);
            if (!Single.IsDead(act)) return null;
            char last = act[act.Length - 1]; if (char.IsDigit(last)) _number = last - '0'; else _number = 1 + (_count & 0x7fffffff) % Single.ShadeDeaths;
            return wasFlat && _single != null ? _single : char.IsDigit(last) ? Single.DeathOfShade(_number) : Fallen();
        }

        private int _number; private float _shudder = -1;

        /// <summary>
        /// Slain while it lies there already. It is not put on its feet to fall again: the life goes out of it in one of four ways,
        /// arched over its back, drawn together, turned to one side, or half raised and sinking down again.
        /// </summary>
        private void Shudder(float dt)
        {
            if (_shudder < 0) return; _shudder += dt; float t = _shudder, up = Turn.Smooth(0, 0.22f, t), jolt = up * (1 - Turn.Smooth(0.3f, 0.95f, t)), stays = Turn.Smooth(0.25f, 1.1f, t); int n = _number & 3; float k = _onBack ? 1 : -1;
            Vector3 back = n == 1 ? new Vector3(-0.75f * jolt - 0.10f * stays, 0, 0) : n == 2 ? new Vector3(0.25f * jolt + 0.55f * stays, 0, 0.15f * stays) : n == 3 ? new Vector3(-0.2f * jolt, 0.7f * jolt + 0.5f * stays, 0.2f * stays) : new Vector3(0.85f * k * jolt, 0.1f * stays, 0);
            _s.Rotate(_low, Turn.Vector(Vector3.Transform(back * 0.33f, _s.R[_hips]))); _s.Rotate(_mid, Turn.Vector(Vector3.Transform(back * 0.33f, _s.R[_hips]))); _s.Rotate(_chest, Turn.Vector(Vector3.Transform(back * 0.33f, _s.R[_hips]))); _s.Rotate(_head, Turn.Vector(Vector3.Transform(back * 0.6f, _s.R[_hips])));
            float legs = n == 2 ? 0.9f * stays : 0.45f * jolt; Vector3 side = Vector3.Transform(Vector3.UnitX, _s.R[_hips]); _s.Rotate(_lu, Turn.Vector(side * -legs)); _s.Rotate(_ll, Turn.Vector(side * legs * 1.3f)); _s.Rotate(_ru, Turn.Vector(side * -legs * 0.6f)); _s.Rotate(_rl, Turn.Vector(side * legs * 0.9f));
        }

        private bool _onBack;
        private Single Fallen() => Single.FallFrom(_hurtFrom, _hurtHard, _count);

        private float _air;
        private void Airborne(in ActorFrame f, IGround? ground, float dt)
        {
            float gap = ground == null ? 0 : f.Place.Y - ground.Height(f.Place.X, f.Place.Z, f.Place.Y);
            _air = Turn.Damp(_air, gap > 0.22f && Math.Abs(f.Velocity.Y) > 1 && !_style.Glide ? 1 : 0, 14, dt);
        }

        // --- Key poses -----------------------------------------------------------------------------------------------

        private readonly float[] _v = new float[Key.Channels], _w = new float[Key.Channels];
        private static Vector3 Three(float[] v, int at) => new Vector3(v[at], v[at + 1], v[at + 2]);

        /// <summary>
        /// Puts the body into a key pose. <paramref name="trunk"/> is its share of the back, head and arms, and
        /// <paramref name="hips"/> its share of the hips, which keep walking when the body does.
        /// </summary>
        private void Strike(float[] v, float trunk, float hips, float arms, bool weapon, bool rightArm = true, bool leftArm = true)
        {
            Vector3 hip = Three(v, Key.HipTurn), chest = Three(v, Key.ChestTurn), head = Three(v, Key.HeadTurn);
            if (hips > 0)
            {
                Vector3 want = _rig.Joints[_hips].Position + Three(v, Key.HipsAt) * _tall;
                _s.Shift((want - _s.P[_hips]) * hips);
                Quaternion thigh0 = _s.R[_lu], thigh1 = _s.R[_ru];
                _s.Orient(_hips, Turn.Blend(_s.R[_hips], Turn.Euler(hip.X, hip.Y, hip.Z) * _rest[_hips], hips));
                // Legs keep their own direction while the hips turn above them, or both knees would swing with every blow.
                _s.Orient(_lu, Turn.Blend(_s.R[_lu], thigh0, hips * 0.6f)); _s.Orient(_ru, Turn.Blend(_s.R[_ru], thigh1, hips * 0.6f));
            }
            if (trunk > 0)
            {
                Quaternion from = Turn.Euler(hip.X, hip.Y, hip.Z), to = Turn.Euler(chest.X, chest.Y, chest.Z);
                if (hips < 1) from = Turn.Blend(_s.R[_hips] * Quaternion.Conjugate(_rest[_hips]), from, hips);
                Spine(_low, Turn.Blend(from, to, 0.34f), trunk); Spine(_mid, Turn.Blend(from, to, 0.68f), trunk); Spine(_chest, to, trunk);
                Quaternion face = Turn.Euler(head.X, head.Y, head.Z); Spine(_neck, Turn.Blend(to, face, 0.5f), trunk); Spine(_head, face, trunk);
            }
            if (arms <= 0) return;
            Vector3 right = Three(v, Key.RightAt) * _tall, left = Three(v, Key.LeftAt) * _tall;
            if (weapon) Wield(right, Turn.Unit(Three(v, Key.AimAt), Vector3.UnitZ), v[Key.ElbowAt], arms); else if (rightArm) Hand(true, right, v[Key.ElbowAt], arms);
            if (!leftArm) return;
            float both = v[Key.LeftHold]; if (arms > 0.5f) _grips = both; if (both > 0.01f) _along = Turn.Mix(_along, v[Key.GripAt], arms);
            if (both < 1) Hand(false, left, v[Key.ElbowAt + 1], arms * (1 - both));
            _leftElbow = v[Key.ElbowAt + 1];
        }
        private void Spine(int j, Quaternion turn, float k) => _s.Orient(j, Turn.Blend(_s.R[j], turn * _rest[j], k));

        /// <summary>
        /// Where an elbow belongs. It is known for an arm that reaches ahead and a little down, and is carried round
        /// from there to wherever the arm points: behind the arm when it hangs, and in front of the face when it is raised.
        /// </summary>
        private Vector3 Pole(bool right, float lift, Vector3 target)
        {
            float side = right ? 1 : -1; Vector3 ahead = Vector3.Normalize(new Vector3(side * (0.25f + 0.55f * lift), -0.45f + 0.55f * lift, 0.85f - 0.3f * lift)), elbow = new Vector3(side * Turn.Mix(0.45f, 1.1f, lift), Turn.Mix(-0.9f, -0.1f, lift), -0.35f);
            return Vector3.Transform(Turn.Unit(elbow - ahead * Vector3.Dot(elbow, ahead), -Vector3.UnitY), Turn.Arc(ahead, target - _s.P[right ? _ra : _la]));
        }

        /// <summary>Lets the shoulder go along with an arm that reaches far or high.</summary>
        private void Shrug(bool right, Vector3 target, float k)
        {
            int s = right ? _rs : _ls, a = right ? _ra : _la; Vector3 bone = _s.P[a] - _s.P[s], want = target - _s.P[s];
            float reach = Turn.Smooth(0.7f, 1.1f, want.Length() / (0.36f * _tall)); Vector3 turn = Turn.Angle(Turn.Arc(bone, want)); float angle = turn.Length(); turn = Turn.Limit(turn, 1.4f) * ((0.10f + 0.16f * reach) * k * Turn.Smooth(2.8f, 1.7f, angle));
            _s.Rotate(s, Turn.Vector(Turn.Limit(turn, 0.42f)));
        }

        /// <summary>A hand that passes its own shoulder goes round it, on the outside and in front.</summary>
        private Vector3 Outside(Vector3 palm, bool right)
        {
            Vector3 v = palm - _s.P[right ? _ra : _la]; float near = 0.15f * _tall, l = v.LengthSquared(); if (l >= near * near) return palm;
            return palm + Vector3.Normalize(new Vector3(right ? 0.6f : -0.6f, 0.1f, 1)) * (float)Math.Sqrt(near * near - l);
        }

        /// <summary>Brings an empty hand to a place.</summary>
        private void Hand(bool right, Vector3 palm, float lift, float k)
        {
            if (k <= 0) return;
            int up = right ? _ra : _la, mid = right ? _rf : _lf, end = right ? _rh : _lh; palm = Outside(palm, right); Shrug(right, palm, k); Vector3 pole = Pole(right, lift, palm), from = _s.P[end];
            for (int i = 0; i < 2; i++)
            {
                Vector3 wrist = palm - Vector3.Transform(_palm, _s.R[end]) * 0.8f; _s.Reach(up, mid, end, Vector3.Lerp(from, wrist, k), pole, 1 - k);
                // An empty hand carries on the line of the forearm, a little loose.
                Vector3 fore = Turn.Unit(_s.P[end] - _s.P[mid], -Vector3.UnitY), now = Vector3.Transform(Vector3.UnitY, _s.R[end]);
                _s.Orient(end, Turn.Blend(_s.R[end], Quaternion.Normalize(Turn.Arc(now, fore) * _s.R[end]), 0.75f * k));
            }
        }
    }
}
