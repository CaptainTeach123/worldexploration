#nullable enable
using System;
using System.Numerics;

namespace LongNight.Motion
{
    public sealed partial class Humanoid
    {
        private float _phase, _going, _stride = 1, _heading, _hipsTurned, _poise = 1, _legsBusy;
        private bool _walking, _aside, _back; private float _slowing;
        private bool _leftOn = true, _rightOn = true;
        private float _guard, _low01;

        private static readonly Pace GuardAhead = new Pace("guardf", 1.3f), GuardBack = new Pace("guardb", 1.3f), Crouched = new Pace("crouch", 1.3f), Backwards = new Pace("guardb", 1.4f);

        /// <summary>
        /// Legs. The phase of a stride follows the ground that was covered and not the clock, so that a slow or
        /// uneven frame cannot part the feet from the body. Fills <see cref="_pose"/> and returns how much the body walks, 0 to 1.
        /// </summary>
        private float Travel(in ActorFrame f, string act, Vector2 own, float dt)
        {
            float speed = own.Length(), v = _speed, big = (float)Math.Sqrt(_h / 0.98f); bool guard = act == "block", crouch = (f.Crouching || act == "crouch") && !guard;
            bool strikes = Arsenal.IsBlow(f.Weapon, act), busy = _single is { Free: true } || _hop >= 0 || strikes; // The drive of a blow is a step, and never a run.
            bool runs = strikes && Arsenal.Of(f.Weapon!, act, _count).Runs(f.ActTime), fences = Fences(f, act, own, crouch, strikes); bool hauled = _style.HasHook && act == "haul"; if (fences || hauled) busy = true; _runs = Turn.Damp(_runs, runs ? 1 : 0, runs ? 24 : 12, dt);
            bool goes = runs && v > 1 || v > (_walking ? 0.16f : 0.26f) && !_style.Glide && !busy && !(speed < 1.1f && _slowing < -4);
            float w = 0; _leftOn = _rightOn = true; float heading = 0, stride = 1;
            if (v <= 0.02f) { _aside = _back = false; _mode = ""; }

            if (!_style.Glide && v > 0.02f)
            {
                float way = speed > 0.05f ? (float)Math.Atan2(own.X, own.Y) : _lastWay; _lastWay = way;
                bool across = Math.Abs(way) > (_aside ? 0.4f : 0.7f); _aside = across; _back = across && Math.Abs(way) > (_back ? 1.65f : 1.95f);
                heading = across || guard ? Turn.Wrap(way - (_back ? Turn.Pi : 0)) : way * 0.8f;
                if (v < 0.4f) heading *= v / 0.4f;
                Pace a, b; float k = 0; _mode = guard ? "guard" : crouch ? "low" : "";
                if (guard) a = b = _back ? GuardBack : GuardAhead;
                else if (crouch) a = b = Crouched;
                else if (_back) a = b = Backwards;
                else
                {
                    Pace[] all = _shade > 0.5f ? Style.Shadow : _style.Paces; if (_shade > 0.5f) _mode = "shade"; int i = 0; float at = v / big; while (i < all.Length - 2 && at > all[i + 1].Speed) i++;
                    a = all[i]; b = all[Math.Min(i + 1, all.Length - 1)]; k = Turn.Smooth(Turn.Mix(a.Speed, b.Speed, 0.25f), Turn.Mix(a.Speed, b.Speed, 0.8f), at);
                }
                Clip ca = _clips[a.Clip], cb = _clips[b.Clip]; Gait ga = ca.Gait, gb = cb.Gait;
                float cycle = Turn.Mix(ga.Speed * ca.Seconds * a.Stride, gb.Speed * cb.Seconds * b.Stride, k) * _h, native = Turn.Mix(ga.Speed, gb.Speed, k) * _h, scale = Turn.Mix(a.Stride, b.Stride, k);
                // Slower than the clip, both the length and the rate of the stride fall.
                stride = Turn.Clamp((float)Math.Sqrt(Turn.Clamp(v / native, 0.05f, 6) / scale), 0.42f, _style.Weight > 1.5f ? 1.6f : 1.3f) * scale;
                if (_aside) stride *= Turn.Mix(1, 0.72f, Math.Abs(Turn.Sin(heading)));
                float length = cycle / scale * stride;
                if (goes && !_walking && _going < 0.12f)
                {
                    // Lift the foot that trails, with the other one just short of the middle of its stand, where it already is.
                    Vector3 ahead = new Vector3(own.X, 0, own.Y);
                    _phase = _feet.Trailing(ahead) == _feet.Left ? (ga.RightOn + ga.RightOff) / 2 - 0.09f : Math.Max(0, ga.LeftOff / 2 - 0.09f);
                }
                _phase = Turn.Repeat(_phase + Math.Min(0.45f, Turn.Length(_move.X, _move.Z) / Math.Max(0.05f, length) * (1 - 0.8f * _air) * Hurry));
                ca.Sample(_phase * ca.Seconds, _a); if (k > 0.001f) { cb.Sample(_phase * cb.Seconds, _b); _a.Blend(_b, k); }
                float lo = Turn.Mix(ga.LeftOff, gb.LeftOff, k), rn = Turn.Mix(ga.RightOn, gb.RightOn, k), ro = Turn.Mix(ga.RightOff, gb.RightOff, k);
                _leftOn = _phase < lo; _rightOn = (_phase >= rn && _phase < ro) || _phase + 1 < ro;
                w = goes || (_slowing > -4 && !busy) ? Turn.Smooth(0.08f, 0.75f, v) : 0;
            }
            // A start or a stop takes a moment, even when the speed changes at once.
            _going = Turn.Clamp(w, _going - dt * (strikes ? 12 : 6.5f), _going + dt * 6.5f); w = _going; _walking = goes;
            _guard = Turn.Damp(_guard, guard ? 1 : 0, 14, dt); _low01 = Turn.Damp(_low01, crouch ? 1 : 0, 9, dt);

            string still = Still(f, act, crouch); if (w < 0.6f) _still = still;
            if (w < 1)
            {
                Clip c = _clips[_still]; c.Sample(_still == "crouch" ? c.Seconds * 0.28f : _clock * (0.85f + _seed * 0.3f), _pose);
                if (w > 0) _pose.Blend(_a, w);
            }
            else _pose.Copy(_a);
            _pose.Q[_tool] = _toolTurn;

            // The recordings of people at rest lean back from the hips. The hips belong over the feet, and the chest over the hips.
            bool upright = !_style.Glide && _style.Beast == null && _single == null && !crouch && _still != "ready";
            _poise = Turn.Damp(_poise, upright ? 1 : 0, 6, dt); float calm = 1 - w, rest = _poise * calm;
            _pose.Hip.Z -= 0.03f * rest; _pose.Hip.Y += 0.02f * rest; _pose.Twist(_low, 0.10f * rest, 0, 0); _pose.Twist(_head, -0.05f * rest, 0, 0);
            if (_style.Beast == null) { _pose.Hip.X += Turn.Sin(_clock * 0.42f + _seed * 9) * 0.018f * calm; _pose.Hip.Y -= (1 - Turn.Cos(_clock * 0.84f + _seed * 18)) * 0.003f * calm; }
            if (_air > 0.02f) Fly(f);

            _heading += Turn.Wrap(heading * w - _heading) * Turn.Pull(11, dt);
            // Hips face part of the way along the direction of travel, and the chest stays on its aim.
            _hipsTurned = Turn.Damp(_hipsTurned, _heading * 0.5f, 10, dt);
            _stride = Turn.Damp(_stride, 1 + (stride - 1) * w, 13, dt);
            _s.Load(_pose);
            if (Math.Abs(_hipsTurned) > 1e-3f)
            {
                Quaternion chest = _s.R[_chest], mid = _s.R[_mid]; _s.Rotate(_hips, Turn.Yaw(_hipsTurned));
                _s.Orient(_low, Turn.Blend(_s.R[_low], Turn.Yaw(-_hipsTurned * 0.35f) * _s.R[_low], 1)); _s.Orient(_mid, Turn.Blend(_s.R[_mid], mid, 0.8f)); _s.Orient(_chest, chest);
            }
            _legsBusy = Turn.Damp(_legsBusy, runs ? 0.8f : strikes || fences || hauled ? 0 : Turn.Smooth(0.7f, 1.9f, v), strikes || hauled ? 24 : 12, dt);
            return w;
        }
        /// <summary>How much the legs run under a blow. See <see cref="Blow.RunsFrom"/>.</summary>
        private float _runs, _sinks;
        private float _lastWay; private string _mode = "";
        private string _still = "stand";

        private string Still(in ActorFrame f, string act, bool crouch)
        {
            if (crouch) return "crouch";
            if (_armed > 0.5f || act == "block" || _hop >= 0 || Arsenal.IsBlow(f.Weapon, act)) return "ready";
            if (f.Talking || f.Act == "talk") return (int)(_clock / 8.5f + _seed * 2) % 2 == 0 ? "talk" : "talk2";
            if (Trade.Length > 0) return _style.Stands[0]; // Whoever works stands squarely.
            return _style.Stands[(int)(_clock / (12 + _seed * 9) + _seed * 3) % _style.Stands.Length];
        }

        /// <summary>Knees up and arms out, for as long as there is no ground.</summary>
        private void Fly(in ActorFrame f)
        {
            float k = _air, fall = Turn.Smooth(1, -6, f.Velocity.Y);
            _pose.Twist(_lu, 0, 0, 0); _s.Load(_pose);
            _s.Rotate(_lu, Turn.Vector(new Vector3(-0.55f * k, 0, -0.08f * k))); _s.Rotate(_ll, Turn.Vector(new Vector3(0.75f * k, 0, 0))); _s.Rotate(_ru, Turn.Vector(new Vector3((0.1f - 0.4f * fall) * k, 0, 0.08f * k))); _s.Rotate(_rl, Turn.Vector(new Vector3(0.55f * k, 0, 0)));
            _s.Rotate(_la, Turn.Vector(new Vector3(0, 0, -(0.5f + 0.4f * fall) * k))); _s.Rotate(_ra, Turn.Vector(new Vector3(0, 0, (0.5f + 0.4f * fall) * k)));
            for (int i = 0; i < _s.Core; i++) _pose.Q[i] = _s.Q[i];
        }

        /// <summary>Feet on the ground, or the body on it when it rolls or lies.</summary>
        private void Stand(in ActorFrame f, IGround? ground, Vector2 own, float walk, float dt)
        {
            // His feet leave the ground in the moment in which the chain snatches him, and come under him again when it lets go.
            bool hauled = _style.HasHook && f.Act == "haul"; _trail = Turn.Damp(_trail, hauled && f.ActTime > 0.03f ? 1 : 0, hauled ? 24 : 15, dt); if (_trail < 0.004f) _trail = 0;
            bool lies = _single is { Free: true }, free = lies || _hop is > 0.05f and < 0.56f || _air > 0.5f || _trail > 0.5f, runs = Blow != null && Blow.Runs(f.ActTime);
            _rising = Turn.Clamp(_rising + (lies ? 9 : -dt / 1.3f)); if (_rising > 0 && !lies && !_style.Glide) OffTheFloor(); // On the way up nothing goes through the floor either.
            _sure = Turn.Clamp(_sure + (lies ? -dt / 0.1f : dt / 0.18f)); bool strikes = Blow != null && _style.Beast == null;
            if (!_style.Glide && !f.Far && (_sure > 0 || !lies))
            {
                if (_sure == 0) _feet.Forget();
                float stance = _stance * (1 - _legsBusy * (strikes ? 0.35f : 1)), across = _aside ? Math.Abs(Turn.Sin(_heading)) * 0.7f : 0;
                var frame = new FootFrame
                {
                    Dt = dt, Place = f.Place, Velocity = f.Velocity, Yaw = f.Yaw, Moving = _walking && (runs || !(strikes && _legsBusy < 0.6f) && !(strikes && stance > 0.5f)), LeftOn = _leftOn, RightOn = _rightOn, Stride = _stride, Heading = _heading - _hipsTurned,
                    StepTime = (strikes ? 0.17f : _guard > 0.5f || _armed > 0.5f ? 0.24f : 0.32f) * (float)Math.Sqrt(_h / 0.98f), Stray = strikes ? 0.13f : _armed > 0.5f ? 0.12f : 0.10f, Hem = Math.Max(_style.Hem, across), Drag = strikes ? 0.6f : 0, Free = free,
                    LeftStance = _leftFoot, RightStance = _rightFoot, LeftTurn = _leftFootTurn, RightTurn = _rightFootTurn, Stance = stance, LeftRaise = _raiseLeft, RightRaise = _raiseRight, Ground = free ? null : ground, LeftStays = _leftStays, RightStays = _rightStays, Lead = _lead, Ahead = _fences ? 0.11f : 0,
                };
                float sink = _style.Beast != null ? 0.42f : strikes && f.Weapon == "rapier" ? 0.17f : strikes ? 0.3f : _armed > 0.5f || _guard > 0.5f ? 0.34f : 0.2f; _feet.Sink = _sinks = _sinks == 0 ? sink : Turn.Damp(_sinks, sink, 22, dt); _feet.Plan(frame); _feet.Put(dt, _sure * (1 - _trail));
            }
            else _feet.Forget();
            if (_style.Glide) { Hover(f, dt); return; }
            if (_style.Falls && !lies && (_act == "burn" || _rising > 0)) { float deep = Underside(); if (deep < 0) _s.Shift(new Vector3(0, -deep * (_act == "burn" ? 1 : Turn.Smooth(0, 0.25f, _rising)), 0)); }
            if (_sure >= 1) { if (_style.Falls && _rising > 0) { OpenHand(_lh, 0); OpenHand(_rh, 1); } return; }
            // A body that rolls or falls lies on the ground with whatever is lowest.
            float low = Math.Min(_feet.Sole(_feet.Left), _feet.Sole(_feet.Right));
            if (lies) foreach ((int j, float r) in Lowest()) low = Math.Min(low, _s.P[j].Y - r * _tall);
            // A tall hat or a high forehead touches the ground before the neck does.
            if (lies) { Joint head = _rig.Joints[_head]; low = Math.Min(low, _s.At(_head, _s.RestLocal(_head, new Vector3(head.Position.X, _rig.Height, head.Position.Z))).Y - 0.01f * _tall); }
            if (_style.Falls) low = Math.Min(low, Underside());
            // A shade that is knocked off its feet is in the air for a moment. It comes down as fast as something light falls, and not at once.
            if (low > 0 && _aloft && _style.Falls) { _fallSpeed += dt * 17 * _tall; _fallen += _fallSpeed * dt; if (_fallen < low) low = _fallen; else _aloft = false; }
            _s.Shift(new Vector3(0, -low * (1 - _sure), 0));
            if (_style.Falls) { OpenHand(_lh, 0); OpenHand(_rh, 1); }
        }

        private (int Joint, Vector3 At)[]? _under; private readonly Vector3[] _claw = new Vector3[2];
        /// <summary>The lowest point of the skin of a shade, without hands and rags. Its hips and its hem are wider than those of the people for whom the falls were recorded.</summary>
        private float Underside()
        {
            if (_under == null)
            {
                var all = new System.Collections.Generic.List<(int, Vector3)>(); int fingersL = _rig.Of("LeftHandTips"), fingersR = _rig.Of("RightHandTips");
                foreach ((int joint, Vector3 at) in _rig.Hull)
                {
                    if (joint < _s.Core && joint != _lh && joint != _rh) all.Add((joint, at));
                    // How far the claws reach from the wrist.
                    for (int i = 0; i < 2; i++) if (joint == (i == 0 ? fingersL : fingersR)) { int hand = i == 0 ? _lh : _rh; Vector3 tip = Vector3.Transform(_rig.Joints[joint].Position + Vector3.Transform(at, _rig.Joints[joint].Rotation) - _rig.Joints[hand].Position, Quaternion.Conjugate(_rig.Joints[hand].Rotation)); if (tip.Length() > _claw[i].Length()) _claw[i] = tip; }
                }
                _under = all.ToArray();
            }
            float low = 9; foreach ((int joint, Vector3 at) in _under) low = Math.Min(low, _s.At(joint, at).Y); return low > 8 ? 0 : low;
        }

        /// <summary>A hand that lies on the ground lies flat on it, and its claws do not go in.</summary>
        private void OpenHand(int hand, int side)
        {
            if (_under == null) Underside(); Vector3 bone = Vector3.Transform(_claw[side], _s.R[hand]); Vector3 arm = _s.P[hand] - _s.P[side == 0 ? _lf : _rf]; float length = bone.Length(), over = _s.P[hand].Y + bone.Y - 0.035f; if (over >= 0 || length < 0.01f) return;
            float y = Turn.Clamp((bone.Y - over) / length, -1), flat = (float)Math.Sqrt(Math.Max(0, 1 - y * y)); Vector3 away = Turn.Unit(new Vector3(bone.X + arm.X * 0.4f, 0, bone.Z + arm.Z * 0.4f), Vector3.UnitZ); _s.Rotate(hand, Turn.Arc(bone, away * flat * length + new Vector3(0, y * length, 0)));
        }
        private float _sure = 1, _rising, _trail, _fallen, _fallSpeed; private bool _aloft;
        private void OffTheFloor()
        {
            float low = 0; foreach ((int j, float r) in Lowest()) low = Math.Min(low, _s.P[j].Y - r * _tall); if (_style.Falls) low = Math.Min(low, Underside()); if (low < 0) _s.Shift(new Vector3(0, -low * Turn.Smooth(0, 0.25f, _rising), 0));
        }

        private (int, float)[]? _lowest;
        private (int, float)[] Lowest() => _lowest ??= new[] { (_hips, 0.07f), (_chest, 0.07f), (_head, 0.03f), (_lh, 0.02f), (_rh, 0.02f), (_lf, 0.03f), (_rf, 0.03f), (_la, 0.05f), (_ra, 0.05f), (_ll, 0.04f), (_rl, 0.04f) };

        /// <summary>Does not walk. It hangs a hand's breadth above the ground with trailing legs.</summary>
        private void Hover(in ActorFrame f, float dt)
        {
            float k = Turn.Smooth(0.1f, 2.5f, _speed), sway = Turn.Sin(_clock * 0.9f), dead = Single.IsDead(_act) ? 1 : 0; _hang = Turn.Damp(_hang, 1 - dead, 2.2f, dt);
            float low = Math.Min(_feet.Sole(_feet.Left), _feet.Sole(_feet.Right));
            _s.Rotate(_lu, Turn.Vector(new Vector3((0.10f + 0.32f * k) * _hang, 0, 0))); _s.Rotate(_ru, Turn.Vector(new Vector3((0.18f + 0.45f * k + sway * 0.03f) * _hang, 0, 0))); _s.Rotate(_ll, Turn.Vector(new Vector3((0.12f + 0.3f * k + sway * 0.04f) * _hang, 0, 0))); _s.Rotate(_rl, Turn.Vector(new Vector3((0.22f + 0.45f * k) * _hang, 0, 0)));
            if (_hang < 0.98f)
            {
                // What held it up is gone. The legs were never used to carrying anything, and fold under the robe.
                float fold = 1 - _hang; for (int i = 0; i < 2; i++)
                {
                    int up = i == 0 ? _lu : _ru, mid = i == 0 ? _ll : _rl, end = i == 0 ? _feet.Left.Ankle : _feet.Right.Ankle; Vector3 to = new Vector3(_s.P[up].X * 1.25f, 0.045f * _tall, _s.P[up].Z - (0.10f + 0.16f * fold) * _tall); _s.Reach(up, mid, end, Vector3.Lerp(_s.P[end], to, fold), new Vector3(0, 0.2f, 1), 1 - fold); _s.Rotate(end, Turn.Vector(new Vector3(1.1f * fold, 0, 0)));
                }
                low = 0;
            }
            _s.Shift(new Vector3(0, (0.055f * _tall + Turn.Sin(_clock * 1.1f) * 0.008f * _tall) * _hang - Math.Min(0, low) * (1 - _hang), 0));
        }
        private float _hang = 1;
    }
}
