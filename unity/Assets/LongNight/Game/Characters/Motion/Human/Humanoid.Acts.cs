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
        private Vector3 _flinch, _flinchSpeed, _hurtFrom = Vector3.UnitZ; private float _healthBefore = 1, _hurtHard = 0.6f, _hurtAgo = 9; private Reel _reel; private float _lame;
        /// <summary>How hard something beat upon the guard, and what is left of it.</summary>
        private float _brunt, _bruntSpeed;
        private float _pitch, _roll; private Vector3 _pull;

        /// <summary>Whether danger is near enough to stand on guard, and what a wound does to the body.</summary>
        private void Temper(in ActorFrame f, string act, float dt)
        {
            _shade = _style.Beast == null ? Turn.Damp(_shade, Turn.Clamp(f.Shade), 9, dt) : 0; if (_shade < 1e-3f) _shade = 0;
            bool fights = Arsenal.IsBlow(f.Weapon, act) || act == "block" || act == "stagger" || act == "dodge" || IsHooking(act);
            _hot = fights ? 6 : Math.Max(_hot - dt, f.Alert ? 1.5f : 0);
            _armed = Turn.Damp(_armed, _hot > 0 && f.Weapon != null && _style.Beast == null ? 1 : 0, 7, dt);
            _toldOfBlow = Math.Max(0, _toldOfBlow - dt); _hurtAgo += dt; _reel.Time += dt; if (_hurtAgo > 1.5f) { _hurtFrom = Vector3.UnitZ; _hurtHard = 0.6f; }
            if (f.Health < _healthBefore - 0.004f && !Single.IsDead(act) && _toldOfBlow <= 0) Hurt(Vector3.Zero, Turn.Clamp((_healthBefore - f.Health) * (_style.Beast == null ? 2.2f : 7)));
            _healthBefore = f.Health;
            // The body gives way like a stiff spring, and swings back once.
            int n = Math.Max(1, (int)Math.Ceiling(dt / 0.01f)); float q = dt / n, stiff = 190 / _style.Weight, drag = 15 / (float)Math.Sqrt(_style.Weight);
            for (int i = 0; i < n; i++) { _flinchSpeed += (-_flinch * stiff - _flinchSpeed * drag) * q; _flinch += _flinchSpeed * q; _bruntSpeed += (-_brunt * 260 - _bruntSpeed * 17) * q; _brunt += _bruntSpeed * q; }
            _flinch = Turn.Limit(_flinch, 0.7f);
        }

        /// <summary>Seconds in which lost health was already explained by a blow, so that the body does not flinch twice.</summary>
        private float _toldOfBlow;

        public void Hurt(Vector3 from, float strength)
        {
            bool told = from != Vector3.Zero; if (told) _toldOfBlow = 0.35f;
            Vector3 own = told ? Turn.Unit(Vector3.Transform(new Vector3(from.X, 0, from.Z), Turn.Yaw(-_yaw)), Vector3.UnitZ) : Vector3.Normalize(new Vector3((Chance() - 0.5f) * 1.4f, 0, 1));
            if (told) { _hurtFrom = own; _hurtHard = strength; _hurtAgo = 0; }
            if (_act == "block" && own.Z > 0) { _bruntSpeed += 5 + 9 * strength; return; }
            _flinchSpeed += Away(own) * (1.6f + 5.5f * strength) / _style.Weight;
            // A shade is light: its whole body gives way, and one foot goes out behind it. Whatever it was about to do goes on.
            if (told && _style.Falls && !Single.IsFall(_act) && _act != "stagger") _reel = new Reel { Strength = Turn.Clamp(0.4f + 0.4f * strength), Away = -own, Side = _count++ % 2 == 0 ? 1 : -1 };
            // The news of the blow and that of its effect may come in either order.
            if (_act == "stagger" && _actTime < 0.15f && told) Stagger();
            else if (Single.IsFall(_act) && _actTime < 0.15f && told && (_style.Beast == null || _style.Falls)) { _single = _act == "thrown" ? Single.Quickly(Fallen(), 0.68f) : Fallen(); _onBack = _single.OnBack; _count++; }
        }

        private void Stagger()
        {
            _flinchSpeed += Away(_hurtFrom) * 5; if (_style.Beast != null) { _flinchSpeed += Away(_hurtFrom) * 4; return; }
            _reel = new Reel { Time = _actTime, Strength = Turn.Clamp(0.65f + 0.45f * _hurtHard), Away = -_hurtFrom, Side = _count % 2 == 0 ? 1 : -1 };
        }

        /// <summary>The bend of a body that is struck from a direction in its own space: away from the blow, with a twist.</summary>
        private Vector3 Away(Vector3 from) { from = Turn.Unit(new Vector3(from.X, 0, from.Z), Vector3.UnitZ); return new Vector3(-from.Z, -from.X * 0.8f + (_count % 2 == 0 ? 0.25f : -0.25f), from.X); }

        private void Lean(Vector3 velocity, float before, Vector2 own, float dt)
        {
            Vector3 push = (velocity - _pull) / Math.Max(dt, 1e-3f); _pull = velocity; push = Turn.Limit(Vector3.Transform(new Vector3(push.X, 0, push.Z), Turn.Yaw(-_yaw)), 16);
            _slowing = Turn.Damp(_slowing, (_speed - before) / dt, 8, dt); bool free = _single != null || Blow != null || _style.Beast != null;
            float bank = Turn.Clamp(_turned / dt, -5, 5) * _speed * 0.011f;
            Swing(ref _pitch, ref _pitchSpeed, free ? 0 : Turn.Clamp(push.Z * 0.017f + _slowing * 0.008f, -0.22f, 0.19f), dt); Swing(ref _roll, ref _rollLean, free ? 0 : Turn.Clamp(-push.X * 0.014f - bank, -0.20f, 0.20f), dt);
            // Whoever has run or fought breathes hard, and it takes a while to pass.
            _effort = Turn.Clamp(_effort + dt * (Blow != null ? 0.45f : _speed > 4.2f ? 0.16f : _speed > 2.6f ? 0.03f : -0.09f)); _breath += dt * (1.5f + 3.6f * _effort); _inhale = Turn.Sin(_breath) * (0.010f + 0.034f * _effort) * (Blow != null ? 0.3f : 1);
            if (_single is { Free: true }) { Shudder(dt); return; }
            Recoil();
            // Weight goes into a turn, a start and a stop with the whole trunk, and the head stays level.
            if (_style.Beast == null) { _s.Rotate(_mid, Turn.Vector(new Vector3(-_inhale * 0.7f, 0, 0))); _s.Rotate(_chest, Turn.Vector(new Vector3(-_inhale * 0.5f, 0, 0))); _s.Rotate(_neck, Turn.Vector(new Vector3(_inhale * 0.9f, 0, 0))); _s.Rotate(_ls, Turn.Vector(new Vector3(0, 0, -_inhale * 1.3f))); _s.Rotate(_rs, Turn.Vector(new Vector3(0, 0, _inhale * 1.3f))); }
            // A shade under a third of its strength sinks over one leg at every other step.
            _lame = Turn.Damp(_lame, _style.Falls && Blow == null && _healthBefore > 0 && _healthBefore < 0.34f ? 1 : 0, 5, _dt); float drags = _lame * Turn.Smooth(0.2f, 1, _speed) * Math.Max(0, Turn.Sin(_clock * 6.5f));
            if (drags > 0.001f) { _s.Shift(new Vector3(0, -0.055f * drags * _tall, 0)); _s.Rotate(_hips, Turn.Vector(new Vector3(0.14f, 0, 0.30f) * drags)); }
            Vector3 give = new Vector3(_pitch, 0, _roll) + new Vector3(_flinch.X, _flinch.Y, _flinch.Z);
            if (give.LengthSquared() < 1e-7f) return;
            _s.Rotate(_hips, Turn.Vector(new Vector3(_pitch * 0.25f + _flinch.X * 0.15f, 0, _roll * 0.45f + _flinch.Z * 0.15f)));
            _s.Rotate(_low, Turn.Vector(give * 0.3f)); _s.Rotate(_mid, Turn.Vector(give * 0.25f)); _s.Rotate(_chest, Turn.Vector(give * 0.3f)); _s.Rotate(_head, Turn.Vector(new Vector3(-give.X * 0.45f, give.Y * 0.3f, -give.Z * 0.6f)));
        }

        private float _pitchSpeed, _rollLean, _effort, _breath, _inhale;
        /// <summary>A trunk that is set in motion goes a little too far, and comes back.</summary>
        private static void Swing(ref float at, ref float speed, float to, float dt)
        {
            int n = Math.Max(1, (int)Math.Ceiling(dt / 0.012f)); float q = dt / n; for (int i = 0; i < n; i++) { speed += ((to - at) * 118 - speed * 11.5f) * q; at += speed * q; }
        }

        private void Recoil()
        {
            Vector3 a0 = _reel.Away; float k = Reel.Curve(_reel.Time) * _reel.Strength; if (_reel.Strength <= 0 || _reel.Time >= Reel.Length) return;
            float late = Reel.Curve(_reel.Time - 0.05f) * _reel.Strength, head = Turn.Mix(-0.5f * k, (a0.Z > 0.5f ? -0.8f : 0.8f) * late, Turn.Smooth(0.03f, 0.14f, _reel.Time)), side = _reel.Side; Vector3 a = _reel.Away; var axis = new Vector3(a.Z, 0, -a.X);
            // Struck from behind, the hips are driven ahead and the back arches over them.
            float fold = a.Z > 0.5f ? -0.35f : a.Z < -0.3f ? 0.75f : 1; _s.Shift((a * 0.095f * k + new Vector3(0, -0.055f * Math.Abs(k), 0)) * _tall);
            _s.Rotate(_hips, Turn.Vector(axis * (0.20f * k) + new Vector3(0, side * 0.18f * k, 0))); _s.Rotate(_low, Turn.Vector(axis * (0.22f * k * fold) + new Vector3(0, side * 0.16f * k, 0))); _s.Rotate(_mid, Turn.Vector(axis * (0.20f * k * fold))); _s.Rotate(_chest, Turn.Vector(axis * (0.18f * k) + new Vector3(0, side * 0.22f * k, 0)));
            _s.Rotate(_neck, Turn.Vector(axis * (0.35f * head))); _s.Rotate(_head, Turn.Vector(axis * (0.45f * head) + new Vector3(0, -side * 0.3f * late, 0)));
            _s.Rotate(_la, Turn.Vector(new Vector3(-0.35f * late, 0, -0.75f * late * (side > 0 ? 1 : 0.55f)))); _s.Rotate(_ra, Turn.Vector(new Vector3(-0.25f * late, 0, 0.55f * late * (side > 0 ? 0.6f : 1)))); _s.Rotate(_lf, Turn.Vector(new Vector3(-0.3f * late, 0, 0)));
            // One foot goes out behind the weight.
            if (_reel.Time > 0.04f && _reel.Time < 0.5f) { var step = new Vector2(a.X, a.Z) * (0.17f * _reel.Strength); if (a.X * side >= 0 && Math.Abs(a.X) > 0.4f ? a.X < 0 : side > 0) _leftFoot += step; else _rightFoot += step; _stance = Math.Max(_stance, 0.9f * (1 - _legsBusy)); }
        }

        /// <summary>Lays the act over the walking body. Returns a name that changes whenever the motion does.</summary>
        private MotionKey Perform(in ActorFrame f, string act, float walk, float dt)
        {
            Blow = null; _art = null; _grips = 0; float stance = 0; _raiseLeft = _raiseRight = 0; _leftStays = _rightStays = false;
            if (_hop >= 0) { _hop += dt / 0.72f; if (_hop >= 1) _hop = -1; }
            if (_style.Beast != null && !(_style.Falls && _single != null)) return Beast(f, act, walk, dt, ref stance);

            if (Arsenal.IsBlow(f.Weapon, act))
            {
                Track t = Arsenal.Of(f.Weapon!, act, _count); Blow = t; _after = t; _afterTime = f.ActTime; _single = null; _reel.Strength = 0; Play(t, f.ActTime, 1, f.Lantern);
                stance = 1; Footing(t, f.ActTime); _stance = Turn.Damp(_stance, t.Runs(f.ActTime) ? 0 : stance, 30, dt); _ease = _key.Name == act ? 0.1f : t.Blow.Ease; return new MotionKey(act, _count, Way(walk));
            }
            // The body finishes a blow that the server has already ended, unless it has something else to do.
            if (_after != null && act == "move" && _afterTime < _after.Length + 0.42f && _speed < 2.2f) { _afterTime += dt; Track t = _after; float fade = 1 - Turn.Smooth(t.Length + 0.04f, t.Length + 0.42f, _afterTime); Ready(f, walk); Vector2 l = _leftFoot, r = _rightFoot; float lt = _leftFootTurn, rt = _rightFootTurn; Play(t, _afterTime, fade, f.Lantern); if (fade > 0.5f) Footing(t, t.Length); else { _leftFoot = l; _rightFoot = r; _leftFootTurn = lt; _rightFootTurn = rt; } _stance = Turn.Damp(_stance, 1 - walk, 20, dt); _ease = 0.2f; return new MotionKey("after", _count); }
            _after = null;
            if (Arts.Of(act) is { } art) { _single = null; _hop = -1; return Work(art, f, act, walk, dt); }

            if (_single != null)
            {
                Single o = _single; _singleTime = o.Hold || act == "gather" || (act == "dodge" && o == Single.Roll) ? Math.Max(_singleTime + dt * 0.5f, f.ActTime) : _singleTime + dt;
                if (!o.Hold && (_singleTime >= o.Seconds || act == "move" && _speed > 0.9f && o.IsIdle)) 
                {
                    _single = null; _ease = 0.34f; // Whoever walks on has done.
                    if (_style.Beast != null) { MotionKey next = Beast(f, act, walk, dt, ref stance); _ease = Math.Max(_ease, 0.4f); return next; }
                }
                else
                {
                    _clips[o.Clip].Sample(o.At(_singleTime), _b); _b.Q[_tool] = _toolTurn;
                    if (!o.Free && _legsBusy > 0.01f) { Overlay(_b, 1 - 0.4f * _legsBusy, _legsBusy); } else { _s.Load(_b); }
                    if (!o.Free && _style.Beast == null && Arsenal.GripOf(f.Weapon) is { StowJoint: null }) Burden(0, 1 - _legsBusy); // A spear or a pole is leant on, and the other hand does the work.
                    _stance = Turn.Damp(_stance, 0, 14, dt); _ease = _style.Falls && o.Free && _rising > 0.4f ? Math.Max(0.35f, o.Ease) : o.Ease; return new MotionKey(o.Clip, _count);
                }
            }
            Lurk(walk);
            if (Winch(f, act, walk, dt)) return new MotionKey(act, _count, Way(walk));
            if (act == "block") Guard(f, walk);
            else if (_armed > 0.02f && f.Weapon != null) Ready(f, walk);
            if (_armed < 0.98f && _drawn > 0.5f && f.Weapon != null && Arsenal.GripOf(f.Weapon)?.StowJoint == null) Burden(walk, (1 - _armed) * (act == "block" ? 0 : 1));
            if (_hop >= 0) Spring();
            else if (Labour(f, act, walk)) { }
            else if (_style.Paces.Length > 0 && _armed < 0.2f && _shade < 0.1f && f.Weapon == null && _load == Load.None && walk < 1 && f.Act != "talk" && !f.Talking) Pastime(f, walk);
            else if (walk < 0.02f) _pastime = "";
            _stance = Turn.Damp(_stance, Math.Max(_standsWide, (act == "block" ? 1 : Math.Max(_armed, _shade)) * (1 - walk) * (1 - _low01)), _caught < 0.6f ? 24 : 9, dt); _standsWide = 0; // Whoever has just come off the chain puts his feet down where they will stay.
            _ease = act == "block" ? 0.14f : _key.Name == "after" || _key.Name == "light1" || _key.Name == "light2" || _key.Name == "heavy" || _key.Name == "riposte" || IsHooking(_key.Name) ? 0.3f : _key.Name == "roll" ? 0.2f : 0.34f;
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
            Overlap(t, time); if (_style.Beast != null) Strange(_style.Beast, time - t.Hit); Tremble(t, time);
            float hips = k * (1 - _legsBusy * Turn.Mix(0.7f, 0.2f, _runs)), swing = 0.02f; _edge = Swing(t, time, swing);
            Strike(_v, k, hips, k, true);
            _raiseLeft = _v[Key.RaiseAt] * k; _raiseRight = _v[Key.RaiseAt + 1] * k;
        }

        /// <summary>
        /// The parts of a body do not move as one. Hips begin and the rest follows, and the head and an empty hand come
        /// last. The hand on the weapon stays on time, because the server counts it.
        /// </summary>
        private void Overlap(Track t, float time)
        {
            float lag = (_style.Beast == null ? 0.026f : 0.034f) * (float)Math.Sqrt(_tall / 1.8f) * Math.Min(1, t.Warn / 0.2f);
            t.Sample(time + lag * 1.2f, _w); t.Sample(time, _v); Array.Copy(_w, Key.HipsAt, _v, Key.HipsAt, 6);
            t.Sample(time - lag, _w); Array.Copy(_w, Key.HeadTurn, _v, Key.HeadTurn, 3); if (_v[Key.LeftHold] < 0.01f && _w[Key.LeftHold] < 0.01f) Array.Copy(_w, Key.LeftAt, _v, Key.LeftAt, 3);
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

        private void Footing(Track t, float time) { Vector3 l = t.Foot(time, true), r = t.Foot(time, false); _leftFoot = new Vector2(l.X, l.Y); _rightFoot = new Vector2(r.X, r.Y); _leftFootTurn = l.Z; _rightFootTurn = r.Z; _leftStays = t.Stays(time, true); _rightStays = t.Stays(time, false); }
        private bool _leftStays, _rightStays;

        /// <summary>A leap away from the danger: off both feet, folded round the blow that misses, and down into a deep crouch.</summary>
        private void Spring()
        {
            float u = _hop, push = Turn.Smooth(0, 0.06f, u) * Turn.Smooth(0.16f, 0.07f, u), air = Turn.Sin(Turn.Clamp((u - 0.05f) / 0.60f) * Turn.Pi), low = Turn.Smooth(0.52f, 0.68f, u) * (1 - Turn.Smooth(0.74f, 1, u));
            _s.Shift(new Vector3(0, 0.085f * air - 0.05f * push - 0.15f * low, -0.05f * air - 0.03f * low) * _tall);
            _s.Rotate(_hips, Turn.Vector(new Vector3(0.10f * air + 0.30f * low, 0, 0))); _s.Rotate(_low, Turn.Vector(new Vector3(0.24f * air + 0.24f * low, 0, 0))); _s.Rotate(_chest, Turn.Vector(new Vector3(0.24f * air + 0.16f * low, 0, 0))); _s.Rotate(_head, Turn.Vector(new Vector3(-0.42f * air - 0.5f * low, 0, 0)));
            _s.Rotate(_lu, Turn.Vector(new Vector3(-0.85f * air, 0, 0))); _s.Rotate(_ru, Turn.Vector(new Vector3(-0.50f * air, 0, 0))); _s.Rotate(_ll, Turn.Vector(new Vector3(0.40f * air, 0, 0))); _s.Rotate(_rl, Turn.Vector(new Vector3(0.75f * air, 0, 0)));
            _s.Rotate(_la, Turn.Vector(new Vector3(-0.35f * air, 0, -0.75f * air - 0.35f * low))); _s.Rotate(_ra, Turn.Vector(new Vector3(-0.15f * air, 0, 0.40f * air + 0.2f * low)));
            _leftFoot = new Vector2(-0.10f, 0.17f) * low; _rightFoot = new Vector2(0.11f, -0.17f) * low; _stance = Math.Max(_stance, low);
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
                Prowl(kind, walk, run); Strange(kind, -1); Strike(_v, act == "spent" ? 1 : 1 - 0.25f * walk, 1 - walk, 1 - 0.45f * walk * (kind == "warden" ? 1 : 0), _style.Holds != null);
                Footing(l, 0); _stance = Turn.Damp(_stance, (1 - walk) * (_style.Glide ? 0 : 1), 6, dt); _ease = 0.55f; return new MotionKey(t == null ? act == "rooted" ? "rooted" : "idle" : act);
            }
            Blow = t; Play(t!, f.ActTime, 1, false); Footing(t!, f.ActTime); _stance = Turn.Damp(_stance, 1, 9, dt); _ease = Math.Min(t!.Blow.Ease, t.Warn * 0.4f); return new MotionKey(act, _count);
        }

        /// <summary>
        /// What no key pose says, and different for each: the Warden shakes through and through when it lands, and then
        /// heaves for breath. The Widow never comes to rest, as if she hung in water. The Voice twitches, like something
        /// that is worn and does not fit. The Saint rocks, slowly, to a chant.
        /// </summary>
        /// <param name="after">Seconds since its blow has landed. Below nothing it has not.</param>
        private void Strange(string kind, float after)
        {
            float c = _clock, rest = Turn.Smooth(0.35f, 1.1f, after);
            switch (kind)
            {
                case "warden":
                    float shock = after > 0 && after < 1.2f ? (float)Math.Exp(-after * 5.5f) * Turn.Sin(after * 46) : 0, heave = Turn.Sin(c * 2.1f) * rest;
                    _v[Key.ChestTurn] += shock * 0.05f + heave * 0.045f; _v[Key.HipsAt + 1] += shock * 0.012f + heave * 0.007f; _v[Key.HeadTurn] -= shock * 0.10f + heave * 0.05f; _v[Key.RightAt + 1] += Math.Max(0, shock) * 0.02f; _v[Key.LeftAt + 1] += Math.Max(0, shock) * 0.016f; break;
                case "marrow":
                    _v[Key.HeadTurn + 2] += Turn.Sin(c * 0.7f) * 0.14f; _v[Key.ChestTurn + 2] += Turn.Sin(c * 0.7f - 0.6f) * 0.05f; _v[Key.HipsAt] += Turn.Sin(c * 0.7f - 1.2f) * 0.010f;
                    _v[Key.RightAt] += Turn.Sin(c * 1.1f) * 0.012f; _v[Key.RightAt + 1] += Turn.Sin(c * 0.83f + 1) * 0.020f; _v[Key.LeftAt] += Turn.Sin(c * 0.97f + 2) * 0.012f; _v[Key.LeftAt + 1] += Turn.Sin(c * 0.76f + 3) * 0.020f; break;
                case "voice":
                    // A start every now and then, at once and gone again within a fifth of a second.
                    float beat = c * 1.35f + _seed * 7, part = Turn.Repeat(beat), jerk = part < 0.085f ? Turn.Smooth(0, 0.085f, part) : (float)Math.Exp(-(part - 0.085f) * 7); uint n = (uint)(int)beat * 2654435761u; float a = ((n >> 8 & 0xff) / 255f - 0.5f) * jerk, b = ((n >> 16 & 0xff) / 255f - 0.5f) * jerk;
                    _v[Key.HeadTurn + 2] += a * 0.75f; _v[Key.HeadTurn + 1] += b * 0.55f; _v[Key.ChestTurn + 2] -= a * 0.14f; break;
                case "saint":
                    float chant = Turn.Sin(c * 0.95f), breath = Turn.Sin(c * 1.7f) * rest; _v[Key.HipsAt] += chant * 0.007f; _v[Key.ChestTurn + 2] += chant * 0.030f; _v[Key.HeadTurn + 2] += Turn.Sin(c * 0.95f - 0.7f) * 0.06f; _v[Key.ChestTurn] += breath * 0.030f; _v[Key.HeadTurn] -= breath * 0.04f; break;
            }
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
            if (_art != null) k = _act == Arts.Cast ? 0.3f : 0; else if (_shade > 0) k = 1 - 0.4f * _shade;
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
