#nullable enable
using System;
using System.Numerics;

namespace LongNight.Motion
{
    // A body that has a launcher in the place of its left forearm. That arm is heavy and holds nothing: it hangs, is tucked in on
    // the run, waits at the hip in a fight and rests on a knee. The lamp hangs at the belt, and the other hand does all the work.
    public sealed partial class Humanoid
    {
        private Vector3 _stump; private float _stumpLift, _press, _pressed, _knee; private bool _stumpBorn;

        /// <summary>What two hands would carry, one must. A crate goes on the shoulder, and of two buckets one stays behind.</summary>
        private static Load InOneHand(Load l) => l switch { Load.Arms => Load.Shoulder, Load.Left => Load.Right, Load.Hung => Load.Pair, _ => l };

        /// <summary>
        /// Puts the arm with the launcher where its weight lets it be, over everything that was meant for a hand. Blows with a
        /// rapier and all that is done with the hook have written it themselves.
        /// </summary>
        private void OneArm(in ActorFrame f, string act, float walk, float dt)
        {
            if (!_style.HasHook) return;
            bool lies = _single is { Free: true } || Single.IsFall(act), own = IsHooking(act) || Blow != null && _v[Key.LeftHold] < 0.5f;
            if (lies) { _stumpBorn = false; _wind = -1; _wasOut = false; Winds = Turn.Damp(Winds, 0, 40, dt); _laps = 0; return; }
            float run = Turn.Smooth(2.4f, 4.4f, _speed), beat = Turn.Sin(_phase * Turn.Tau + 0.9f) * walk, twice = Turn.Sin(_phase * Turn.Tau * 2 + 0.6f) * walk, fight = _armed * (1 - run) * (_hop >= 0 ? 0.5f : 1);
            Vector3 hangs = new Vector3(-0.060f, -0.288f, 0.040f + 0.034f * beat), tucked = new Vector3(0.015f, -0.165f + 0.012f * twice, 0.150f + 0.022f * beat), waits = new Vector3(-0.085f, -0.205f + 0.004f * Turn.Sin(_clock * 1.9f + _seed * 6), 0.075f + 0.012f * beat);
            if (BringsLauncher) { hangs += HangsMore + StoopsMore * Math.Max(Turn.Smooth(0.98f, 0.84f, _s.P[_hips].Y / _h), Turn.Smooth(0.98f, 0.86f, (_s.P[_la].Y - _s.P[_hips].Y) / (_rig.Joints[_la].Position.Y - _h))); tucked += TuckedMore; waits += WaitsMore; }
            Vector3 to = Vector3.Lerp(Vector3.Lerp(hangs, tucked, run), waits, fight); float lift = 0.15f + 0.15f * run + 0.1f * fight;
            if (Blow != null && !own) { to = new Vector3(-0.15f, -0.19f, -0.12f); lift = 0.3f; } // Thrown back against the weight of a sword or an axe.
            // Down on one knee, the launcher lies across the other.
            int knee = _s.P[_ll].Y > _s.P[_rl].Y ? _ll : _rl; bool kneels = _single is { Free: false } && _s.P[_hips].Y < 0.72f * _h; _knee = Turn.Damp(_knee, kneels ? 1 : 0, 9, dt);
            if (_knee > 0.01f) { Vector3 rest = (_s.P[knee] + new Vector3(0.01f, 0.075f, 0.02f) * _tall - _s.P[_la]) / _tall; to = Vector3.Lerp(to, Turn.Limit(rest, 0.30f), _knee); lift = Turn.Mix(lift, 0.35f, _knee); }
            Mend(act, dt); Shoulder(f, act, dt, ref to, ref lift); Reins(f, act, walk, dt, ref to, ref lift);
            if (own) { _stump = (_s.At(_lh, _palm) - _s.P[_la]) / _tall; _stumpBorn = true; return; }
            // Iron follows late. When it goes up or down past the hilt at his hip it goes round it.
            if (!_stumpBorn) { _stumpBorn = true; _stump = to; _stumpLift = lift; } if (BringsLauncher) to.X -= 1.2f * Math.Abs(to.Y - _stump.Y); _stump = Turn.Damp(_stump, to, _reins > 0.3f || Blow != null ? 34 : BringsLauncher ? 13 : 11, dt); _stumpLift = Turn.Damp(_stumpLift, lift, 9, dt);
            Hand(false, _s.P[_la] + _stump * _tall, _stumpLift, 1);
            // It pulls that shoulder down, and the back holds against it.
            float sag = 0.055f * (1 - _armed) * (1 - _knee); if (sag > 0.002f) { _s.Rotate(_low, Turn.Vector(new Vector3(0, 0, -sag * 0.5f))); _s.Rotate(_chest, Turn.Vector(new Vector3(0, 0, sag))); _s.Rotate(_head, Turn.Vector(new Vector3(0, 0, -sag * 0.6f))); }
        }

        /// <summary>
        /// A launcher of its own size is as thick as a thigh. It is carried over the hilt at his hip and further from it, and in a
        /// stoop, where hip and shoulder come near each other, before it. These numbers and those of <see cref="BesideIron"/> were
        /// looked for together: a hand's width more or less puts the pommel into the barrel at one pace or another.
        /// </summary>
        private static readonly Vector3 HangsMore = new Vector3(-0.07f, 0.048f, -0.052f), TuckedMore = new Vector3(-0.06f, 0.084f, 0.02f), WaitsMore = new Vector3(-0.06f, 0, -0.03f), StoopsMore = new Vector3(-0.05f, -0.03f, 0.095f);

        private float _mends;
        /// <summary>On one knee by a friend or by a pot, the one hand has to do it all: it presses and binds, or it stirs.</summary>
        private void Mend(string act, float dt)
        {
            bool stirs = act == "cook"; _mends = Turn.Damp(_mends, (stirs || act == "revive") && _knee > 0.6f ? 1 : 0, 6, dt); if (_mends < 0.01f) return;
            float t = _clock * (stirs ? 2.6f : 5.2f), press = Turn.Sin(t), slow = Turn.Sin(_clock * 1.3f); Vector3 at = _s.P[_ra] + (stirs ? new Vector3(-0.055f + 0.035f * Turn.Cos(t), -0.215f + 0.006f * slow, 0.205f + 0.035f * press) : new Vector3(-0.045f + 0.045f * slow, -0.255f - 0.022f * press, 0.170f + 0.012f * press)) * _tall;
            float lean = stirs ? 0.05f : 0.10f + 0.035f * press; _s.Rotate(_mid, Turn.Vector(new Vector3(lean, 0, 0) * _mends)); Hand(true, at, 0.2f, _mends);
        }

        /// <summary>
        /// Through a crowd he goes with the iron ahead: the left shoulder turned in, the launcher across the breast like the edge
        /// of a shield, the chin down behind it and the blade kept back. Every body that he meets jolts him.
        /// </summary>
        private void Shoulder(in ActorFrame f, string act, float dt, ref Vector3 to, ref float lift)
        {
            bool may = act == "move" && _single == null && _speed > 0.6f; float want = may ? Turn.Clamp(f.Press) : 0;
            if (want > _pressed + 0.18f && _speed > 1.5f) { _flinchSpeed += new Vector3(-1.1f, -1.3f, 0.7f) * Turn.Smooth(1, 5, _speed); _pressed = want; } else _pressed = Math.Min(_pressed, want);
            _press = Turn.Damp(_press, want, want > _press ? 14 : 6, dt); float k = _press; if (k < 0.01f) return;
            _s.Shift(new Vector3(0, -0.045f, 0.015f) * (k * _tall)); Quaternion thigh0 = _s.R[_lu], thigh1 = _s.R[_ru]; _s.Rotate(_hips, Turn.Vector(new Vector3(0.16f, 0.25f, 0) * k)); _s.Orient(_lu, thigh0); _s.Orient(_ru, thigh1);
            _s.Rotate(_low, Turn.Vector(new Vector3(0.16f, 0.28f, 0) * k)); _s.Rotate(_chest, Turn.Vector(new Vector3(0.14f, 0.42f, 0.10f) * k)); _s.Rotate(_neck, Turn.Vector(new Vector3(0.06f, -0.45f, 0) * k)); _s.Rotate(_head, Turn.Vector(new Vector3(-0.10f, -0.42f, 0.12f) * k));
            to = Vector3.Lerp(to, new Vector3(0.185f, -0.055f, 0.165f), k); lift = Turn.Mix(lift, 0.95f, k);
            if (f.Weapon != null && _armed > 0.3f) { _edge = -Vector3.UnitY; Wield(_s.P[_ra] + new Vector3(0.105f, -0.225f, -0.03f) * _tall, Turn.Unit(new Vector3(0.42f, -0.30f, 0.86f), Vector3.UnitZ), 0.3f, k * _armed); }
        }

        // --- His walk ------------------------------------------------------------------------------------------------

        /// <summary>
        /// Upright and heavy, and stiff in the left knee. He does not like to stand on that leg: the trunk leans over it, the hips
        /// drop as it takes the weight, and the other foot is put down soon.
        /// </summary>
        private void Limp(float walk)
        {
            if (!_style.Limps || walk < 0.02f || Blow != null || _flight > 0.3f || _single is { Free: true }) return; float run = Turn.Smooth(2.2f, 4.6f, _speed), k = walk * (1 - 0.5f * run), over = Turn.Sin(Turn.Clamp(_phase / LeftStands) * Turn.Pi), lands = Turn.Smooth(0, 0.10f, _phase) * Turn.Smooth(0.34f, 0.12f, _phase), other = _phase - 0.5f, thud = Turn.Smooth(0, 0.08f, other) * Turn.Smooth(0.28f, 0.10f, other);
            _s.Shift(new Vector3(-0.010f * over * k, (-0.018f * lands - 0.006f * thud) * k, 0) * _tall);
            _s.Rotate(_low, Turn.Vector(new Vector3(-0.05f * walk - 0.06f * run + 0.03f * lands * k, 0, 0.075f * over * k))); _s.Rotate(_chest, Turn.Vector(new Vector3(0.02f * lands * k, 0, 0.03f * over * k))); _s.Rotate(_head, Turn.Vector(new Vector3(0.02f * walk, 0, -0.08f * over * k)));
        }
        private const float LeftStands = 0.56f;
        /// <summary>The stride is quicker over the bad leg and slower over the good one.</summary>
        private float Hurry => !_style.Limps ? 1 : 1 + 0.13f * (_phase < LeftStands ? 1 : -1.1f) * (1 - 0.6f * Turn.Smooth(2.2f, 4.6f, _speed));

        // --- The lamp ------------------------------------------------------------------------------------------------

        private Vector3 _beltAt; private bool _belted;
        /// <summary>The ring at the belt, on the side that has no scabbard and a little ahead, where it lights the way.</summary>
        private Vector3 BeltRing()
        {
            if (!_belted) { _belted = true; float y = 0.605f * _tall; Slice s = Outline(y); _beltAt = _s.RestLocal(_hips, BringsLauncher ? new Vector3(0.108f * _tall, y, 0.112f * _tall) : new Vector3(0.80f * s.Side + 0.022f * _tall, y, 0.62f * s.Front + 0.022f * _tall)); } // His own belt has a pouch there, and the ring is on the front of it.
            return _s.At(_hips, _beltAt);
        }
    }
}
