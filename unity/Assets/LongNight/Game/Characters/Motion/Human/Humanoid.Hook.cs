#nullable enable
using System;
using System.Numerics;

namespace LongNight.Motion
{
    // What a Veteran does with his hook: shoots it, holds against whatever hangs on it, winds the chain in, and flies behind it.
    public sealed partial class Humanoid
    {
        private static readonly Track Shoots = new Track(HookBlows.Shot(), 0.3f, 0.05f, 0.15f), Hangs = new Track(HookBlows.Hauled(), 0.1f, 0.1f, 1.2f);
        /// <summary>Seconds for which he turns the crank, and how often it goes round in one.</summary>
        private const float WindTime = 1.15f, WindTurns = 2.4f;

        /// <summary>The launcher, from the elbow, with the hook along +Y and the drum at +Z. Only for whoever has one.</summary>
        public Held HookArm;
        /// <summary>Where the chain leaves the launcher.</summary>
        public Vector3 Muzzle => HookArm.Place + Vector3.Transform(_muzzle, HookArm.Turn);
        /// <summary>Middle of the crank.</summary>
        public Vector3 CrankAt => HookArm.Place + Vector3.Transform(_crank, HookArm.Turn);
        /// <summary>The launcher belongs to the body itself, so that only the grapnel is a thing of its own. It sits in the <see cref="Muzzle"/>.</summary>
        public bool BringsLauncher => _muzzleBone >= 0;
        /// <summary>One hand only, and nothing that the other would hold is held by it.</summary>
        public bool HasHook => _style.HasHook;
        /// <summary>How much he turns the crank at this moment, for sound and for tests.</summary>
        public float Winds { get; private set; }

        private float _reins, _taut, _laps, _wind = -1, _rolls, _flight, _caught = 9; private bool _wasOut, _wasTaut;

        private static bool IsHooking(string act) => act == "hook" || act == "haul";

        /// <summary>Raises the launcher and shoots, or flies along behind it. False for every other act.</summary>
        private bool Winch(in ActorFrame f, string act, float walk, float dt)
        {
            bool flies = _style.HasHook && act == "haul"; if (_flight > 0.4f && !flies) _caught = 0; _flight = Turn.Damp(_flight, flies ? 1 : 0, 12, dt); _caught += dt;
            if (!_style.HasHook || !IsHooking(act)) return false;
            Track t = act == "hook" ? Shoots : Hangs; t.Sample(f.ActTime, _v); float hips = 1 - _legsBusy * 0.8f; bool armed = f.Weapon != null && _drawn > 0.5f;
            if (flies) { _v[Key.HipsAt + 1] += 0.020f * Turn.Sin(f.ActTime * 9); _v[Key.ChestTurn + 2] += 0.05f * Turn.Sin(f.ActTime * 7); }
            _edge = -Vector3.UnitY; Strike(_v, 1, hips, 1, armed); _grips = 0; if (flies) Trail(f.ActTime);
            Footing(t, 0); _stance = Turn.Damp(_stance, 1 - walk, 20, dt); _ease = 0.12f;
            return true;
        }

        /// <summary>His legs at the end of a chain. Nobody can run so fast: they hang behind him, one knee bent more than the other, and swing a little.</summary>
        private void Trail(float t)
        {
            float k = Turn.Mix(0.35f, 1, Turn.Smooth(0, 0.20f, t)), sway = 0.07f * Turn.Sin(t * 8), late = 0.07f * Turn.Sin(t * 8 - 1.2f);
            Leg(_lu, _ll, _feet.Left.Ankle, 0.72f * k + sway, 1.02f * k + late, -0.05f); Leg(_ru, _rl, _feet.Right.Ankle, 0.40f * k - sway * 0.6f, 1.22f * k - late * 0.6f, 0.06f);
        }
        private void Leg(int thigh, int shin, int foot, float back, float bent, float side)
        {
            _s.Orient(thigh, Turn.Euler(back, 0, side) * _rest[thigh]); _s.Orient(shin, Turn.Euler(bent, 0, side) * _rest[shin]); _s.Orient(foot, Turn.Euler(bent + 0.45f, 0, side) * _rest[foot]);
        }

        /// <summary>
        /// While the hook is out he stands behind it. A slack chain runs through a loose arm. A taut one is held with the whole
        /// back: he sits down into it and digs in his heels. Then he winds it in, with the fist that holds the blade on the crank.
        /// </summary>
        private void Reins(in ActorFrame f, string act, float walk, float dt, ref Vector3 to, ref float lift)
        {
            bool calm = act == "move" && _single == null && Blow == null; if (_after != null) calm = false;
            if (_wasOut && !f.HookOut) _wind = -0.15f; _wasOut = f.HookOut; // The chain needs a moment to run home.
            if (f.HookTaut && !_wasTaut && act != "haul") _flinchSpeed += new Vector3(3.4f, 1.2f, 0); _wasTaut = f.HookTaut; // Its bite goes through the arm into the back.
            if (IsHooking(act)) { _reins = f.HookOut ? 1 : 0; _taut = 0; _wind = -1; _laps = Turn.Damp(_laps, 0, 40, dt); Winds = Turn.Damp(Winds, 0, 40, dt); return; } // The shot ends where the holding begins, and the change between the two is eased already.
            _reins = Turn.Damp(_reins, f.HookOut && calm ? 1 : 0, 15, dt); _taut = Turn.Damp(_taut, f.HookTaut && calm ? 1 : 0, 24, dt);
            if (_wind > -1) { _wind += dt; if (_wind >= WindTime || !calm && _wind > 0 || f.HookOut) _wind = -1; }
            float still = 1 - Turn.Smooth(0.5f, 2.6f, _speed); _laps = Turn.Damp(_laps, _wind >= 0 && _wind < WindTime - (BringsLauncher ? 0.05f : 0.18f) && calm ? 1 : 0, calm ? 13 : 40, dt); // The iron comes first, and the fist when it lies there.
            Winds = Turn.Damp(Winds, _wind >= (BringsLauncher ? 0.20f : 0) && _wind < WindTime - 0.18f && calm ? 1 : 0, calm ? 13 : 40, dt);
            if (_reins > 0.01f)
            {
                float k = _reins, pull = _taut * _reins, shake = Turn.Sin(_clock * 31) * (1 - _taut) * 0.004f;
                _s.Shift(new Vector3(0, -0.045f * pull * still, -0.070f * pull * still) * _tall); Quaternion thigh0 = _s.R[_lu], thigh1 = _s.R[_ru]; _s.Rotate(_hips, Turn.Vector(new Vector3(-0.06f * pull, 0.45f * k, 0))); _s.Orient(_lu, thigh0); _s.Orient(_ru, thigh1);
                _s.Rotate(_low, Turn.Vector(new Vector3(-0.17f * pull, 0.30f * k, 0))); _s.Rotate(_chest, Turn.Vector(new Vector3(-0.17f * pull, 0.35f * k, 0))); _s.Rotate(_neck, Turn.Vector(new Vector3(0.10f * pull, -0.45f * k, 0))); _s.Rotate(_head, Turn.Vector(new Vector3(0.08f * pull, -0.35f * k, 0)));
                Vector3 slack = new Vector3(0.02f + shake, -0.045f - shake, 0.275f), held = new Vector3(0.05f, -0.055f + 0.006f * Turn.Sin(_clock * 23) * pull, 0.32f); to = Vector3.Lerp(to, Vector3.Lerp(slack, held, _taut), k); lift = Turn.Mix(lift, 0.3f, k);
                // The blade is kept back and low meanwhile, and still looks ahead.
                if (f.Weapon != null && _armed > 0.02f) { _edge = -Vector3.UnitY; Wield(_s.P[_ra] + new Vector3(0.095f, -0.185f, 0.045f) * _tall, Turn.Unit(new Vector3(0.24f, -0.05f, 0.97f), Vector3.UnitZ), 0.3f, k * _armed); }
                if (still > 0) { _leftFoot = Vector2.Lerp(_leftFoot, new Vector2(-0.075f, -0.150f), pull); _leftFootTurn = Turn.Mix(_leftFootTurn, -0.5f, k); _rightFoot = Vector2.Lerp(_rightFoot, new Vector2(0.065f, 0.150f), pull); }
            }
            if (_laps > 0.01f || Winds > 0.01f)
            {
                float k = _laps; _rolls += dt * WindTurns * Turn.Tau * Winds; float side = Turn.Mix(0.5f, 1, still);
                // Across the body, with the crank towards the right hand.
                to = Vector3.Lerp(to, (BringsLauncher ? Lap : new Vector3(0.105f, -0.185f, 0.185f)) + new Vector3(0, 0.004f * Turn.Sin(_rolls), 0), k * side); lift = Turn.Mix(lift, BringsLauncher ? 1 : 0.25f, k); _s.Rotate(_chest, Turn.Vector(new Vector3(0.07f, 0.16f + 0.03f * Turn.Sin(_rolls), 0) * k)); _s.Rotate(_head, Turn.Vector(new Vector3(0.10f, -0.10f, 0) * k));
            }
        }

        /// <summary>Muzzle and middle of the crank from the elbow, and how far from it and how far out the fist goes round. These are the numbers of gear.py for a borrowed body of 1.86 m.</summary>
        private Vector3 _muzzle, _crank; private float _crankArm, _grip; private int _muzzleBone = -1, _crankBone = -1;

        /// <summary>A body with a launcher of its own says with two bones where muzzle and crank are. Both have the axes of <see cref="HookArm"/>.</summary>
        private void Measure()
        {
            float size = _tall / 1.86f; _muzzle = new Vector3(0, 0.32f, 0) * size; _crank = new Vector3(0.095f, 0.118f, 0.032f) * size; _crankArm = 0.055f * size; _grip = 0.02f * size;
            for (int i = 0; i < _rig.Joints.Length; i++) { if (_rig.Joints[i].Name == "LeftForeArmMuzzle") _muzzleBone = i; else if (_rig.Joints[i].Name == "LeftForeArmCrank") _crankBone = i; }
            if (_muzzleBone < 0 || _crankBone < 0) { _muzzleBone = _crankBone = -1; return; }
            Vector3 elbow = _rig.Joints[_lf].Position; Quaternion back = Quaternion.Conjugate(_rig.Joints[_muzzleBone].Rotation); _muzzle = Vector3.Transform(_rig.Joints[_muzzleBone].Position - elbow, back); _crank = Vector3.Transform(_rig.Joints[_crankBone].Position - elbow, back); _crankArm = 0.054f; _grip = 0.048f;
        }

        /// <summary>
        /// His own launcher is too thick to wind it beside the hip. It lies across the breast with the crank ahead, and the blade
        /// in the same fist runs beside the barrel, past the rim of the drum. On its way there and back the fist goes round below.
        /// </summary>
        private static readonly Vector3 Lap = new Vector3(0.126f, 0.03f, 0.186f), BladeBy = new Vector3(-0.05f, 0.98f, 0.204f), Under = new Vector3(-0.042f, -0.05f, -0.238f);
        private const float PastDrum = 0.064f;
        /// <summary>The fist on the crank, once the launcher is where it stays.</summary>
        private void Wind()
        {
            float still = 1 - (BringsLauncher ? Turn.Smooth(0.8f, 1.3f, _speed) : Turn.Smooth(0.5f, 1.6f, _speed)), k = Winds * still; if (!_style.HasHook || k < 0.01f) return;
            bool own = BringsLauncher && Weapon.Shown && _drawn > 0.6f; Vector3 at = CrankAt + Vector3.Transform(new Vector3(own ? PastDrum : _grip, Turn.Cos(_rolls) * _crankArm, Turn.Sin(_rolls) * _crankArm), HookArm.Turn);
            if (own) { Vector3 aim = Turn.Unit(Vector3.Transform(BladeBy, HookArm.Turn), Vector3.UnitZ); _edge = Vector3.Cross(Vector3.Transform(Vector3.UnitX, HookArm.Turn), aim); if (Vector3.Dot(_edge, Vector3.Transform(Vector3.UnitX, _s.R[_rh] * _toolTurn)) > 0) _edge = -_edge; Wield(at + Vector3.Transform(Under, HookArm.Turn) * (1 - k), aim, 0.34f, k); }
            else if (Weapon.Shown && _drawn > 0.6f) { _edge = -Vector3.UnitY; Wield(at + new Vector3(0.03f, 0.03f, 0) * (_tall / 1.86f), Turn.Unit(new Vector3(0.22f, 0.42f, 0.88f), Vector3.UnitZ), 0.4f, k); } else Hand(true, at, 0.4f, k);
        }

        /// <summary>
        /// Turns the launcher about its own length, once in a frame. The drum lies on top when the arm points ahead, and outside
        /// and ahead when it hangs. It goes there by itself and does not follow the roll of the forearm, which swings with every stride.
        /// </summary>
        private void Harness(float dt)
        {
            if (!_style.HasHook) { HookArm.Shown = false; return; }
            Vector3 along = Iron(), want = Outwards - along * Vector3.Dot(Outwards, along), top = Turn.Unit(want, Vector3.UnitZ);
            if (!_drumSeen) { _drumSeen = true; _drum = top; }
            else
            {
                _drum = Vector3.Transform(_drum, Turn.Arc(_iron, along)); _drum = Turn.Unit(_drum - along * Vector3.Dot(_drum, along), top);
                // An arm that points outwards itself leaves nothing to choose, so it is not in a hurry there.
                _drum = Vector3.Transform(_drum, Turn.Vector(along * (Round(_drum, top, along) * Turn.Pull(18 * Turn.Clamp(want.Length() * 2), dt))));
            }
            _iron = along; Quaternion keep = _s.R[_lh]; _s.Rotate(_lf, Turn.Vector(along * Round(Drum(along), _drum, along))); _s.Orient(_lh, keep); Seat();
        }

        /// <summary>Where the launcher is, on the arm as it is now. It turns nothing.</summary>
        private void Seat()
        {
            HookArm.Shown = _style.HasHook; if (!HookArm.Shown) return; Vector3 along = Iron(); HookArm.Place = _s.P[_lf]; HookArm.Turn = Turn.Frame(along, Drum(along));
            if (_crankBone >= 0) { _s.Q[_crankBone] = _s.RestLocal(_lf, _rig.Joints[_crankBone].Rotation) * Turn.Vector(new Vector3(_rolls, 0, 0)); _s.Follow(_crankBone); _s.Follow(_muzzleBone); } // It goes round with the fist.
        }

        private static readonly Vector3 Outwards = new Vector3(-0.6f, 0.8f, 0);
        private Vector3 Iron() => Turn.Unit(_s.P[_lh] - _s.P[_lf], -Vector3.UnitY);
        private static float Round(Vector3 from, Vector3 to, Vector3 about) => (float)Math.Atan2(Vector3.Dot(Vector3.Cross(from, to), about), Vector3.Dot(from, to));
        /// <summary>Where the drum looks on the bone of the forearm as it is turned now. At rest it looks ahead.</summary>
        private Vector3 Drum(Vector3 along)
        {
            Joint bone = _rig.Joints[_lf]; Vector3 line = Turn.Unit(_rig.Joints[_lh].Position - bone.Position, -Vector3.UnitY), face = Turn.Unit(Vector3.UnitZ - line * line.Z, Vector3.UnitY), now = Vector3.Transform(face, _s.R[_lf] * Quaternion.Conjugate(bone.Rotation));
            return Turn.Unit(now - along * Vector3.Dot(now, along), Vector3.UnitZ);
        }
        private Vector3 _drum, _iron; private bool _drumSeen;
    }
}
