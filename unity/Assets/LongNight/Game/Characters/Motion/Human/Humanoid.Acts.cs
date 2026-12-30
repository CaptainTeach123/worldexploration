#nullable enable
using System;
using System.Numerics;

namespace LongNight.Motion
{
    public sealed partial class Humanoid
    {
        private Single? _single; private float _singleTime, _dodge, _hop = -1, _ease = 0.3f;
        private float _stance, _leftFootTurn, _rightFootTurn, _raiseLeft, _raiseRight; private Vector2 _leftFoot, _rightFoot;
        private float _hot, _armed; private Track? _after; private float _afterTime;
        private Vector3 _flinch, _flinchSpeed, _hurtFrom = -Vector3.UnitZ; private float _healthBefore = 1;
        private float _pitch, _roll; private Vector3 _pull;

        /// <summary>Whether danger is near enough to stand on guard, and what a wound does to the body.</summary>
        private void Temper(in ActorFrame f, string act, float dt)
        {
            bool fights = Arsenal.IsBlow(f.Weapon, act) || act == "block" || act == "stagger" || act == "dodge";
            _hot = fights ? 6 : Math.Max(_hot - dt, f.Alert ? 1.5f : 0);
            _armed = Turn.Damp(_armed, _hot > 0 && f.Weapon != null && _style.Beast == null ? 1 : 0, 7, dt);
            _toldOfBlow = Math.Max(0, _toldOfBlow - dt);
            if (f.Health < _healthBefore - 0.004f && act != "dead" && _toldOfBlow <= 0) Hurt(Vector3.Zero, Turn.Clamp((_healthBefore - f.Health) * (_style.Beast == null ? 2.2f : 7)));
            _healthBefore = f.Health;
            // The body gives way like a stiff spring, and swings back once.
            int n = Math.Max(1, (int)Math.Ceiling(dt / 0.01f)); float q = dt / n, stiff = 190 / _style.Weight, drag = 15 / (float)Math.Sqrt(_style.Weight);
            for (int i = 0; i < n; i++) { _flinchSpeed += (-_flinch * stiff - _flinchSpeed * drag) * q; _flinch += _flinchSpeed * q; }
            _flinch = Turn.Limit(_flinch, 0.7f);
        }

        /// <summary>Seconds in which lost health was already explained by a blow, so that the body does not flinch twice.</summary>
        private float _toldOfBlow;

        public void Hurt(Vector3 from, float strength)
        {
            if (from != Vector3.Zero) _toldOfBlow = 0.35f;
            if (from == Vector3.Zero) from = Vector3.Transform(new Vector3((Chance() - 0.5f) * 1.4f, 0, 1), Turn.Yaw(_yaw)); else _hurtFrom = Vector3.Transform(from, Turn.Yaw(-_yaw));
            _flinchSpeed += Away(Vector3.Transform(from, Turn.Yaw(-_yaw))) * (1.6f + 5.5f * strength) / _style.Weight;
        }
        /// <summary>The bend of a body that is struck from a direction in its own space: away from the blow, with a twist.</summary>
        private Vector3 Away(Vector3 from) { from = Turn.Unit(new Vector3(from.X, 0, from.Z), Vector3.UnitZ); return new Vector3(-from.Z, -from.X * 0.8f + (_count % 2 == 0 ? 0.25f : -0.25f), from.X); }

        private void Lean(Vector3 velocity, float before, Vector2 own, float dt)
        {
            Vector3 push = (velocity - _pull) / Math.Max(dt, 1e-3f); _pull = velocity; push = Turn.Limit(Vector3.Transform(new Vector3(push.X, 0, push.Z), Turn.Yaw(-_yaw)), 16);
            _slowing = Turn.Damp(_slowing, (_speed - before) / dt, 8, dt); bool free = _single != null || Blow != null || _style.Beast != null;
            float bank = Turn.Clamp(_turned / dt, -5, 5) * _speed * 0.011f;
            _pitch = Turn.Damp(_pitch, free ? 0 : Turn.Clamp(push.Z * 0.014f + _slowing * 0.006f, -0.16f, 0.15f), 8, dt); _roll = Turn.Damp(_roll, free ? 0 : Turn.Clamp(-push.X * 0.012f - bank, -0.17f, 0.17f), 7, dt);
            if (_single is { Free: true }) return;
            // Weight goes into a turn, a start and a stop with the whole trunk, and the head stays level.
            Vector3 give = new Vector3(_pitch, 0, _roll) + new Vector3(_flinch.X, _flinch.Y, _flinch.Z);
            if (give.LengthSquared() < 1e-7f) return;
            _s.Rotate(_hips, Turn.Vector(new Vector3(_pitch * 0.25f + _flinch.X * 0.15f, 0, _roll * 0.45f + _flinch.Z * 0.15f)));
            _s.Rotate(_low, Turn.Vector(give * 0.3f)); _s.Rotate(_mid, Turn.Vector(give * 0.25f)); _s.Rotate(_chest, Turn.Vector(give * 0.3f)); _s.Rotate(_head, Turn.Vector(new Vector3(-give.X * 0.45f, give.Y * 0.3f, -give.Z * 0.6f)));
        }

        /// <summary>Lays the act over the walking body. Returns a name that changes whenever the motion does.</summary>
        private MotionKey Perform(in ActorFrame f, string act, float walk, float dt)
        {
            Blow = null; _grips = 0; float stance = 0; _raiseLeft = _raiseRight = 0;
            if (_hop >= 0) { _hop += dt / 0.5f; if (_hop >= 1) _hop = -1; }
            if (_style.Beast != null) return Beast(f, act, walk, dt, ref stance);

            if (Arsenal.IsBlow(f.Weapon, act))
            {
                Track t = Arsenal.Of(f.Weapon!, act, _count); Blow = t; _after = t; _afterTime = f.ActTime; _single = null; Play(t, f.ActTime, 1, f.Lantern);
                stance = 1; Footing(t, f.ActTime); _stance = Turn.Damp(_stance, stance, 30, dt); _ease = _key.Name == act ? 0.1f : t.Blow.Ease; return new MotionKey(act, _count, Way(walk));
            }
            // The body finishes a blow that the server has already ended, unless it has something else to do.
            if (_after != null && act == "move" && _afterTime < _after.Length + 0.28f && _speed < 2.2f) { _afterTime += dt; Track t = _after; float fade = 1 - Turn.Smooth(t.Length - 0.05f, t.Length + 0.28f, _afterTime); Ready(f, walk); Vector2 l = _leftFoot, r = _rightFoot; float lt = _leftFootTurn, rt = _rightFootTurn; Play(t, _afterTime, fade, f.Lantern); if (fade > 0.5f) Footing(t, t.Length); else { _leftFoot = l; _rightFoot = r; _leftFootTurn = lt; _rightFootTurn = rt; } _stance = Turn.Damp(_stance, 1 - walk, 20, dt); _ease = 0.2f; return new MotionKey("after", _count); }
            _after = null;

            if (_single != null)
            {
                Single o = _single; _singleTime = Single.Of(act) == o || (act == "dodge" && o == Single.Roll) ? Math.Max(_singleTime + dt * 0.5f, f.ActTime) : _singleTime + dt;
                if (!o.Hold && _singleTime >= o.Seconds) { _single = null; }
                else
                {
                    _clips[o.Clip].Sample(Turn.Mix(o.From, o.To, Turn.Clamp(_singleTime / o.Seconds)), _b); _b.Q[_tool] = _toolTurn;
                    if (!o.Free && _legsBusy > 0.01f) { Overlay(_b, 1 - 0.4f * _legsBusy, _legsBusy); } else { _s.Load(_b); }
                    _stance = Turn.Damp(_stance, 0, 14, dt); _ease = o.Ease; return new MotionKey(o.Clip, _count);
                }
            }
            if (act == "block") Guard(f, walk);
            else if (_armed > 0.02f && f.Weapon != null && _low01 < 0.98f) Ready(f, walk);
            if (_armed < 0.98f && _drawn > 0.5f && f.Weapon != null && Arsenal.GripOf(f.Weapon)?.StowJoint == null) Burden(walk, (1 - _armed) * (act == "block" ? 0 : 1));
            if (_hop >= 0) Spring();
            else if (_style.Paces.Length > 0 && _armed < 0.2f && f.Weapon == null && walk < 1 && f.Act != "talk" && !f.Talking) Pastime(f, walk);
            _stance = Turn.Damp(_stance, (act == "block" ? 1 : _armed) * (1 - walk) * (1 - _low01), 9, dt);
            _ease = act == "block" ? 0.14f : _key.Name == "after" || _key.Name == "light1" || _key.Name == "light2" || _key.Name == "heavy" ? 0.3f : _key.Name == "roll" ? 0.2f : 0.34f;
            // While walking the stance below does not show, so its changes do not count.
            if (walk < 0.6f) { _keyStill = _still; _keyHands = _pastime; }
            return new MotionKey(_hop >= 0 ? "spring" : _mode, 0, Way(walk), _keyStill, _keyHands);
        }
        private string _keyStill = "", _keyHands = "";
        /// <summary>Which of the clips for legs plays below. It changes with the direction of travel.</summary>
        private int Way(float walk) => _aside && walk > 0.02f ? _back ? 2 : 1 : 0;

        /// <summary>Mixes a pose into the bones as they stand, less in the legs when those are walking.</summary>
        private void Overlay(Pose p, float upper, float legs)
        {
            for (int i = 0; i < _s.Core; i++) _a.Q[i] = _s.Q[i]; _a.Hip = _s.P[_hips] / _h;
            _a.Blend(p, upper, _upper); _a.Blend(p, 1 - legs, _legs); _s.Load(_a);
        }

        private void Play(Track t, float time, float k, bool lantern)
        {
            t.Sample(time, _v); Tremble(t, time);
            float hips = k * (1 - _legsBusy * 0.7f), swing = 0.02f; _edge = Swing(t, time, swing);
            Strike(_v, k, hips, k, true);
            _raiseLeft = _v[Key.RaiseAt] * k; _raiseRight = _v[Key.RaiseAt + 1] * k;
        }

        /// <summary>Where the edge is going, or where it is about to go while the blow is still being raised.</summary>
        private Vector3 Swing(Track t, float time, float step)
        {
            float hit = t.Hit, at = Math.Min(time, hit); float ahead = Math.Min(hit, at + Math.Max(step, (hit - at) * 0.6f)), back = Math.Min(at, ahead - step);
            t.Sample(ahead, _w); Vector3 b = Three(_w, Key.AimAt) * 0.7f + Three(_w, Key.RightAt); t.Sample(back, _w); Vector3 a = Three(_w, Key.AimAt) * 0.7f + Three(_w, Key.RightAt);
            return Turn.Unit(b - a, -Vector3.UnitY);
        }

        /// <summary>Strength that is held back shows, a little more with every moment.</summary>
        private void Tremble(Track t, float time)
        {
            float k = t.Blow.Strain * Turn.Smooth(0.45f, 0.95f, time / Math.Max(0.1f, t.Warn)) * (time < t.Warn ? 1 : 0); if (k <= 0) return; float a = 0.0035f * k;
            _v[Key.RightAt] += Turn.Sin(_clock * 47) * a; _v[Key.RightAt + 1] += Turn.Sin(_clock * 53 + 1) * a; _v[Key.LeftAt] += Turn.Sin(_clock * 49 + 2) * a; _v[Key.LeftAt + 1] += Turn.Sin(_clock * 43 + 3) * a; _v[Key.ChestTurn] += Turn.Sin(_clock * 45) * a * 2.2f; _v[Key.HeadTurn + 2] += Turn.Sin(_clock * 51) * a * 4;
        }

        private void Footing(Track t, float time) { Vector3 l = t.Foot(time, true), r = t.Foot(time, false); _leftFoot = new Vector2(l.X, l.Y); _rightFoot = new Vector2(r.X, r.Y); _leftFootTurn = l.Z; _rightFootTurn = r.Z; }

        /// <summary>A leap away from the danger, with both arms thrown forward.</summary>
        private void Spring()
        {
            float u = _hop, air = Turn.Sin(Turn.Clamp(u / 0.85f) * Turn.Pi), low = Turn.Smooth(0.72f, 0.88f, u) * (1 - Turn.Smooth(0.9f, 1, u));
            _s.Shift(new Vector3(0, (0.075f * air - 0.07f * low - 0.03f) * _tall, -0.03f * _tall));
            _s.Rotate(_low, Turn.Vector(new Vector3(0.22f * air + 0.25f * low, 0, 0))); _s.Rotate(_chest, Turn.Vector(new Vector3(0.12f * air + 0.1f * low, 0, 0))); _s.Rotate(_head, Turn.Vector(new Vector3(-0.25f * air, 0, 0)));
            _s.Rotate(_lu, Turn.Vector(new Vector3(-0.35f * air, 0, 0))); _s.Rotate(_ru, Turn.Vector(new Vector3(-0.15f * air, 0, 0))); _s.Rotate(_ll, Turn.Vector(new Vector3(0.45f * air, 0, 0))); _s.Rotate(_rl, Turn.Vector(new Vector3(0.5f * air, 0, 0)));
            Vector2 way = Vector2.Zero; _leftFoot = way; _rightFoot = way;
        }

        // --- Beasts --------------------------------------------------------------------------------------------------

        private MotionKey Beast(in ActorFrame f, string act, float walk, float dt, ref float stance)
        {
            string kind = _style.Beast!;
            Track idle = BeastActs.Of(kind, act == "rooted" ? "rooted" : "idle")!; Track? t = act == "idle" || act == "rooted" ? null : BeastActs.Of(kind, act);
            bool loop = t == null || BeastTimes.IsLoop(act);
            if (loop)
            {
                Track l = t ?? idle; float period = l.Warn * (1 - 0.35f * Turn.Clamp(1 - f.Health)); l.Sample(Turn.Repeat(_clock / period) * l.Warn, _v);
                float run = Turn.Smooth(2.2f, 4.5f, _speed);
                Prowl(kind, walk, run); Strike(_v, 1 - 0.25f * walk, 1 - walk, 1 - 0.45f * walk * (kind == "warden" ? 1 : 0), _style.Holds != null);
                Footing(l, 0); _stance = Turn.Damp(_stance, (1 - walk) * (_style.Glide ? 0 : 1), 6, dt); _ease = 0.55f; return new MotionKey(t == null ? act == "rooted" ? "rooted" : "idle" : act);
            }
            Blow = t; Play(t!, f.ActTime, 1, false); Footing(t!, f.ActTime); _stance = Turn.Damp(_stance, 1, 9, dt); _ease = Math.Min(t!.Blow.Ease, t.Warn * 0.4f); return new MotionKey(act, _count);
        }

        /// <summary>How a beast carries itself while it moves: lower and further forward the faster it comes.</summary>
        private void Prowl(string kind, float walk, float run)
        {
            float beat = Turn.Sin(_phase * Turn.Tau), slow = Turn.Sin(_clock * 1.3f); float g = Turn.Smooth(0.2f, 1.6f, _speed);
            switch (kind)
            {
                case "warden":
                    _v[Key.ChestTurn] += 0.12f * walk + 0.25f * run; _v[Key.ChestTurn + 1] += beat * 0.16f * walk; _v[Key.ChestTurn + 2] += beat * 0.06f * walk; _v[Key.RightAt + 2] += (0.10f - beat * 0.13f) * walk; _v[Key.LeftAt + 2] += (0.10f + beat * 0.13f) * walk; break;
                case "saint":
                    _v[Key.ChestTurn] += 0.05f * walk + 0.18f * run; _v[Key.HeadTurn + 2] += beat * 0.05f * walk; _v[Key.AimAt + 2] += 0.10f * walk + Turn.Sin(_phase * Turn.Tau + 0.8f) * 0.10f * walk; _v[Key.RightAt + 2] += Turn.Sin(_phase * Turn.Tau + 0.4f) * 0.035f * walk; break;
                case "marrow":
                    _v[Key.ChestTurn] += 0.22f * g + 0.25f * run; _v[Key.HeadTurn] -= 0.10f * g; _v[Key.ChestTurn + 2] += slow * 0.05f * g; _v[Key.RightAt] += 0.05f * g; _v[Key.LeftAt] -= 0.05f * g; _v[Key.RightAt + 2] += (0.05f + 0.12f * run) * g; _v[Key.LeftAt + 2] += (0.08f + 0.10f * run) * g; _v[Key.RightAt + 1] -= 0.04f * g; break;
                default:
                    _v[Key.ChestTurn] += 0.18f * g + 0.30f * run; _v[Key.HeadTurn] -= 0.05f * g; _v[Key.RightAt] += (0.04f + 0.10f * run) * g; _v[Key.LeftAt] -= (0.04f + 0.10f * run) * g; _v[Key.RightAt + 2] -= (0.06f + 0.20f * run) * g; _v[Key.LeftAt + 2] -= (0.05f + 0.20f * run) * g; _v[Key.RightAt + 1] += 0.12f * run * g; _v[Key.LeftAt + 1] += 0.12f * run * g; break;
            }
        }

        // --- Eyes ----------------------------------------------------------------------------------------------------

        private float _glance, _glanceAt, _gazeTurn, _gazeBend;

        private void Look(in ActorFrame f, Vector2 own, float dt)
        {
            bool strikes = Blow != null, lies = _single is { Free: true };
            if (_clock > _glanceAt) { float r = Chance(); _glanceAt = _clock + 1.6f + Chance() * (_armed > 0.5f ? 2.5f : 5); _glance = r < 0.45f ? 0 : (Chance() - 0.5f) * (_armed > 0.5f ? 1.3f : 1.1f); }
            float turn = strikes ? 0 : _glance * (f.Talking ? 0.25f : _speed > 2.5f ? 0.35f : 1), bend = 0, k = 1;
            if (f.HasLookAt)
            {
                Vector3 to = f.LookAt - f.Place - new Vector3(0, _s.P[_head].Y, 0); float at = Turn.Wrap((float)Math.Atan2(to.X, to.Z) - f.Yaw), flat = Turn.Length(to.X, to.Z);
                // Nobody looks over a shoulder for long. What is behind is left alone.
                if (Math.Abs(at) < 2.3f && flat > 0.3f) { turn = Turn.Clamp(at, -1.15f, 1.15f) + (strikes ? 0 : _glance * 0.12f); bend = Turn.Clamp(-(float)Math.Atan2(to.Y, flat), -0.5f, 0.6f); }
            }
            if (strikes) k = _style.Beast == null ? 0.35f : Turn.Smooth(1, 0.3f, _actTime / Math.Max(0.1f, Blow!.Warn)) * 0.5f;
            if (lies || _style.Beast == "saint" && strikes) k = 0;
            _gazeTurn = Turn.Damp(_gazeTurn, turn * k, strikes ? 10 : 5, dt); _gazeBend = Turn.Damp(_gazeBend, bend * k, 5, dt);
            float y = _gazeTurn, x = _gazeBend; if (Math.Abs(x) + Math.Abs(y) < 1e-3f) return;
            _s.Rotate(_chest, Turn.Vector(new Vector3(x * 0.1f, y * 0.16f, 0))); _s.Rotate(_neck, Turn.Vector(new Vector3(x * 0.35f, y * 0.36f, 0))); _s.Rotate(_head, Turn.Vector(new Vector3(x * 0.55f, y * 0.48f, 0)));
        }

        /// <summary>A roll goes where the body goes, whichever way it faced before.</summary>
        private void Turnabout(in ActorFrame f, string act, float dt)
        {
            bool rolls = _single == Single.Roll; float left = Turn.Wrap((rolls && act == "dodge" ? _dodge : 0) - _rollTurn); _rollSpeed = Turn.Clamp(left * 22, Math.Max(-20, _rollSpeed - 260 * dt), Math.Min(20, _rollSpeed + 260 * dt)); _rollTurn = Turn.Wrap(_rollTurn + Turn.Clamp(_rollSpeed * dt, -Math.Abs(left), Math.Abs(left))); Facing = f.Yaw + _rollTurn;
        }
        private float _rollTurn, _rollSpeed;
    }
}
