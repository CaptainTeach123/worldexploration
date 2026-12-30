#nullable enable
using System;
using System.Numerics;

namespace LongNight.Motion
{
    /// <summary>The same motion in another body: the Ribling, which is longer and lower, holds its neck level, and has a jaw that opens.</summary>
    public sealed partial class Hound
    {
        private string _told = "", _plays = ""; private float _toldTime, _limp, _limpLeft, _splay, _curl; private bool _mirrors, _begins, _wasDown; private int _falls;

        /// <summary>
        /// Which movement answers an act, by whether it stands or lies there already and by the side from which it was struck.
        /// It is slain, thrown again and burnt where it lies, and nothing puts it on its feet for that first.
        /// </summary>
        private string Fallen(string act, float time, float dt)
        {
            if (act != _told || time + 0.12f < _toldTime)
            {
                _wasDown = _limp > 0.35f && (_plays == "thrown_down" || _told == "thrown" && _toldTime > 0.18f); _begins = _told.Length > 0 && act == _told; _told = act; _plays = act;
                if (_wasDown) _plays = RiblingActs.FromTheGround(act);
                // Away from the blow. From ahead and from behind it is one side as often as the other.
                else if (act == "thrown" || act.StartsWith("dead", StringComparison.Ordinal)) { float side = _toldOfBlow > 0 ? _hurtFrom.X : 0; _mirrors = Math.Abs(side) > 0.35f ? side < 0 : ((_falls++ + (int)(_seed * 97)) & 1) == 0; }
                else if (RiblingActs.Of(act) != null) _mirrors = false;
                _limpLeft = _limp - RiblingActs.Limp(_plays, time);
            }
            _toldTime = time;
            // Legs that have let go of the ground take hold of it again over a while, whatever begins.
            _limpLeft *= (float)Math.Exp(-dt * 9); if (Math.Abs(_limpLeft) < 0.004f) _limpLeft = 0;
            _limp = Turn.Clamp(RiblingActs.Limp(_plays, time) + _limpLeft); RiblingActs.Lies(_plays, time, out _splay, out _curl);
            return _plays;
        }
        private Vector3 _hurtFrom;

        /// <summary>The same pose in a mirror. The channels are named in <see cref="HoundActs"/>.</summary>
        private void Mirror()
        {
            _v[Key.HipsAt] = -_v[Key.HipsAt]; foreach (int at in Turned) { _v[at + 1] = -_v[at + 1]; _v[at + 2] = -_v[at + 2]; } _v[Key.LeftAt + 1] = -_v[Key.LeftAt + 1];
            (_v[Key.RaiseAt], _v[Key.RaiseAt + 1]) = (_v[Key.RaiseAt + 1], _v[Key.RaiseAt]); (_v[Key.ElbowAt], _v[Key.ElbowAt + 1]) = (_v[Key.ElbowAt + 1], _v[Key.ElbowAt]);
        }
        private static readonly int[] Turned = { Key.HipTurn, Key.ChestTurn, Key.HeadTurn, Key.RightAt };

        private bool _fits; private int _jaw = -1; private Vector3 _snout;

        /// <summary>The paws stand under this body's own shoulders and hips.</summary>
        private void Fit(Skeleton rig)
        {
            _fits = true; foreach (Joint j in rig.Joints) if (j.Name == "Jaw") _jaw = rig.Of("Jaw");
            float fore = (_rest[_legs[0].Up].Z + _rest[_legs[1].Up].Z) / 2, hind = (_rest[_legs[2].Up].Z + _rest[_legs[3].Up].Z) / 2;
            foreach (Leg l in _legs) { l.HomeZ = l.Fore ? fore + 0.03f : hind - 0.04f; l.HomeX = l.Side * (l.Fore ? 0.17f : 0.19f); }
            // The furthest point ahead of the head is its snout.
            foreach ((int joint, Vector3 at) in rig.Hull) if (joint == _head && at.Z > _snout.Z) _snout = at;
        }

        /// <summary>The hound carries its head aside. Here that is taken back, and the jaw is moved: it hangs in the warning, opens wide, and shuts in the blow.</summary>
        private void Straighten(Track? track, float time, float headTurn, float neckTurn)
        {
            _pose.Q[_neck] = Turn.Euler(0, 0.12f, 0) * _pose.Q[_neck]; _pose.Q[_head] = Turn.Euler(0, 0.42f * (1 - 0.5f * Turn.Clamp(Math.Abs(headTurn) + Math.Abs(neckTurn))), 0) * _pose.Q[_head];
            // Its neck lies level, where the hound's stands up. The same turns would fold the head back over the shoulder.
            if (track != null) { _pose.Q[_neck] = Turn.Blend(_pose.Q[_neck], Quaternion.Identity, 0.45f); _pose.Q[_head] = Turn.Blend(_pose.Q[_head], Quaternion.Identity, 0.40f); }
            if (_jaw < 0) return; float open = 0.03f + 0.03f * Turn.Sin(_t * 1.7f);
            if (track != null)
            {
                string act = track.Blow.Name; bool falls = act.StartsWith("dead", StringComparison.Ordinal); float wide = falls ? 0.30f : act == "reel" || act == "thrown" || act == "thrown_down" || act == "stumble" ? 0.45f : act == "hound_howl" || act == "burn" ? 0.62f : act == "press" ? 0.22f : 0.55f;
                if (act == "press") open += wide * (0.5f + 0.5f * Turn.Sin(_t * 3.1f)); // It gnaws at whatever it leans on.
                else if (act == "tilt") open += 0.16f * Turn.Smooth(0.2f, 0.9f, time);
                else if (falls || act == "burn" || act == "reel" || act == "thrown" || act == "thrown_down" || act == "stumble") open = wide * Turn.Smooth(0, 0.18f, time) * (falls || act == "burn" ? 1 : 1 - Turn.Smooth(0.5f, 1, time / Math.Max(0.1f, track.Warn + track.Active + track.Recover)));
                else if (track.Warn > 0.01f) { float shut = act == "hound_howl" || act == "hound_hollow" ? track.Warn + track.Active : track.Warn + track.Active * 0.3f; open += wide * Turn.Smooth(0.35f, 0.95f, time / track.Warn) * (1 - Turn.Smooth(shut, shut + 0.09f, time)); }
            }
            _pose.Q[_jaw] = Turn.Euler(open, 0, 0);
        }

        /// <summary>Its trunk is deeper than the hound's under a shorter leg. So it never sinks into the earth, and it lies on it when it is dead.</summary>
        private void Settle(float limp) { float low = Lowest(false); if (low < 8) _s.Shift(new Vector3(0, low < 0 ? -low : -low * limp, 0)); }

        private float Lowest(bool legs)
        {
            float low = 9; foreach ((int joint, Vector3 at) in _s.Rig.Hull) { if (!legs && joint > _head && joint != _jaw) continue; Quaternion q = _s.R[joint]; float y = _s.P[joint].Y + 2 * (q.X * q.Y + q.W * q.Z) * at.X + (1 - 2 * (q.X * q.X + q.Z * q.Z)) * at.Y + 2 * (q.Y * q.Z - q.W * q.X) * at.Z; if (y < low) low = y; }
            return low;
        }

        /// <summary>Its paws are long. They lie flat while they carry weight, and hang from the wrist when they are lifted.</summary>
        private void Level(float limp)
        {
            // An elbow that would be pressed into the earth when it falls goes round to the upper side.
            foreach (Leg l in _legs) { float k = Turn.Smooth(0.24f, 0.11f, _s.P[l.Mid].Y); if (k > 0) _s.Reach(l.Up, l.Mid, l.Foot, _s.P[l.Foot], Vector3.UnitY, 1 - k); }
            foreach (Leg l in _legs) { Quaternion flat = Turn.Euler(Turn.Clamp(l.Lift / 0.25f) * 0.9f, 0, 0); _s.Orient(l.Paw, limp > 0 ? Turn.Blend(flat, _s.R[l.Fore ? _chest : _pelvis], limp) : flat); }
            if (limp > 0) { float low = Lowest(true); if (low < 0) _s.Shift(new Vector3(0, -low * Math.Min(1, limp * 6), 0)); }
        }

        /// <summary>A muzzle that would go into the earth is lifted from the neck.</summary>
        private void Muzzle(Func<float, float, float> ground)
        {
            Vector3 tip = _s.At(_head, _snout), root = _s.P[_neck]; float over = tip.Y - 0.05f - ground(tip.X, tip.Z); if (over >= 0) return;
            Vector3 bone = tip - root; float length = Math.Max(0.1f, bone.Length()), y = Turn.Clamp((bone.Y - over) / length, -1), flat = (float)Math.Sqrt(Math.Max(0, 1 - y * y)); Vector3 away = Turn.Unit(new Vector3(bone.X, 0, bone.Z), Vector3.UnitZ); _s.Rotate(_neck, Turn.Arc(bone, away * flat + new Vector3(0, y, 0)));
        }
    }
}
