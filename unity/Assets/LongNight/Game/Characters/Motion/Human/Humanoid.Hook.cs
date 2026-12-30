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
        /// <summary>One hand only, and nothing that the other would hold is held by it.</summary>
        public bool HasHook => _style.HasHook;
        /// <summary>How much he turns the crank at this moment, for sound and for tests.</summary>
        public float Winds { get; private set; }

        private float _reins, _taut, _wind = -1, _rolls, _flight, _caught = 9; private bool _wasOut, _wasTaut;

        private static bool IsHooking(string act) => act == "hook" || act == "haul";

        /// <summary>Raises the launcher and shoots, or flies along behind it. False for every other act.</summary>
        private bool Winch(in ActorFrame f, string act, float walk, float dt)
        {
            bool flies = _style.HasHook && act == "haul"; if (_flight > 0.4f && !flies) _caught = 0; _flight = Turn.Damp(_flight, flies ? 1 : 0, 12, dt); _caught += dt;
            if (!_style.HasHook || !IsHooking(act)) return false;
            Track t = act == "hook" ? Shoots : Hangs; t.Sample(f.ActTime, _v); float hips = 1 - _legsBusy * 0.8f; bool armed = f.Weapon != null && _drawn > 0.5f;
            if (flies) { _v[Key.HipsAt + 1] += 0.020f * Turn.Sin(f.ActTime * 9); _v[Key.ChestTurn + 2] += 0.05f * Turn.Sin(f.ActTime * 7); }
            _edge = -Vector3.UnitY; Strike(_v, 1, hips, 1, armed); _grips = 0;
            Footing(t, 0); _stance = Turn.Damp(_stance, 1 - walk, 20, dt); _ease = 0.12f;
            return true;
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
            if (IsHooking(act)) { _reins = f.HookOut ? 1 : 0; _taut = 0; _wind = -1; Winds = Turn.Damp(Winds, 0, 40, dt); return; } // The shot ends where the holding begins, and the change between the two is eased already.
            _reins = Turn.Damp(_reins, f.HookOut && calm ? 1 : 0, 15, dt); _taut = Turn.Damp(_taut, f.HookTaut && calm ? 1 : 0, 24, dt);
            if (_wind > -1) { _wind += dt; if (_wind >= WindTime || !calm && _wind > 0 || f.HookOut) _wind = -1; }
            float still = 1 - Turn.Smooth(0.5f, 2.6f, _speed); Winds = Turn.Damp(Winds, _wind >= 0 && _wind < WindTime - 0.18f && calm ? 1 : 0, calm ? 13 : 40, dt);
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
            if (Winds > 0.01f)
            {
                float k = Winds; _rolls += dt * WindTurns * Turn.Tau * k; float side = Turn.Mix(0.5f, 1, still);
                // Across the belly, with the crank towards the right hand.
                to = Vector3.Lerp(to, new Vector3(0.105f, -0.185f + 0.004f * Turn.Sin(_rolls), 0.185f), k * side); lift = Turn.Mix(lift, 0.25f, k); _s.Rotate(_chest, Turn.Vector(new Vector3(0.07f, 0.16f + 0.03f * Turn.Sin(_rolls), 0) * k)); _s.Rotate(_head, Turn.Vector(new Vector3(0.10f, -0.10f, 0) * k));
            }
        }

        /// <summary>Middle of the crank and the length of its arm, in metres from the elbow on a body of 1.86 m.</summary>
        private static readonly Vector3 Crank = new Vector3(0.095f, 0.118f, 0.032f); private const float CrankArm = 0.055f;

        /// <summary>The fist on the crank, once the launcher is where it stays.</summary>
        private void Wind()
        {
            float still = 1 - Turn.Smooth(0.5f, 1.6f, _speed), k = Winds * still; if (!_style.HasHook || k < 0.01f) return; float size = _tall / 1.86f;
            Vector3 at = HookArm.Place + Vector3.Transform((Crank + new Vector3(0.02f, Turn.Cos(_rolls) * CrankArm, Turn.Sin(_rolls) * CrankArm)) * size, HookArm.Turn);
            if (Weapon.Shown && _drawn > 0.6f) { _edge = -Vector3.UnitY; Wield(at + new Vector3(0.03f, 0.03f, 0) * size, Turn.Unit(new Vector3(0.22f, 0.42f, 0.88f), Vector3.UnitZ), 0.4f, k); } else Hand(true, at, 0.4f, k);
        }

        /// <summary>Where the launcher is, once the arm is where it stays.</summary>
        private void Harness(float dt)
        {
            HookArm.Shown = _style.HasHook; if (!HookArm.Shown) return;
            Vector3 elbow = _s.P[_lf], along = Turn.Unit(_s.P[_lh] - elbow, -Vector3.UnitY);
            // The drum lies on top when the arm points ahead, and outside and ahead when it hangs. At rest it looks ahead from the bone.
            Vector3 want = new Vector3(-0.6f, 0.8f, 0), top = Turn.Unit(want - along * Vector3.Dot(want, along), Vector3.UnitZ); Joint bone = _rig.Joints[_lf], end = _rig.Joints[_lh];
            Vector3 line = Turn.Unit(end.Position - bone.Position, -Vector3.UnitY), face = Turn.Unit(Vector3.UnitZ - line * line.Z, Vector3.UnitY), now = Vector3.Transform(face, _s.R[_lf] * Quaternion.Conjugate(bone.Rotation)); now = Turn.Unit(now - along * Vector3.Dot(now, along), top);
            float round = (float)Math.Atan2(Vector3.Dot(Vector3.Cross(now, top), along), Vector3.Dot(now, top)); _drum = _drumSeen ? _drum + Turn.Wrap(round - _drum) * Turn.Pull(18, dt) : round; _drumSeen = true;
            Quaternion keep = _s.R[_lh]; _s.Rotate(_lf, Turn.Vector(along * _drum)); _s.Orient(_lh, keep);
            HookArm.Place = elbow; HookArm.Turn = Turn.Frame(along, Vector3.Transform(now, Turn.Vector(along * _drum)));
        }
        private float _drum; private bool _drumSeen;
    }
}
