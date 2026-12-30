#nullable enable
using System;
using System.Numerics;

namespace LongNight.Motion
{
    public sealed partial class Humanoid
    {
        // The Professor's spell, the change of her aura, and her stance while she is the shadow of herself. The poses are in Arts.

        private Track? _art; private float _shade, _artHands = 0.3f;
        /// <summary>A weapon that was in the hand when the act began stays there, and one that was put away stays away.</summary>
        private bool _held;

        /// <summary>Radius of her eyes in metres, or 0 for whoever has none to show.</summary>
        public float EyeSize => _style.Eyes.W;
        /// <summary>Where an eye is now, in the space of the character.</summary>
        public Vector3 Eye(bool right) => _s.At(_head, _s.RestLocal(_head, new Vector3(right ? _style.Eyes.X : -_style.Eyes.X, _style.Eyes.Y, _style.Eyes.Z)));

        private MotionKey Work(Track t, in ActorFrame f, string act, float walk, float dt)
        {
            _art = t; float u = f.ActTime / t.Warn, still = 1 - walk; Overlap(t, f.ActTime);
            // What climbs up in her shakes her more and more, until it is out.
            float strain = t.Blow.Strain * (act == Arts.TurnShadow ? Turn.Smooth(0.12f, 0.42f, u) * Turn.Smooth(0.54f, 0.46f, u) + 0.35f * Turn.Smooth(0.62f, 0.68f, u) * Turn.Smooth(0.84f, 0.76f, u) : Turn.Smooth(0.15f, 0.35f, u) * Turn.Smooth(0.5f, 0.4f, u));
            if (strain > 0) Shake(strain * 0.0045f);
            _edge = -Vector3.UnitZ; Strike(_v, 1 - 0.25f * walk, 1 - _legsBusy * 0.7f, 1, _held);
            // Open hands take and give the light. The shadow closes them, spreads them, and leaves them hooked.
            _artHands = act == Arts.Cast ? 0.12f : act == Arts.TurnShadow ? u < 0.48f ? 0.85f : u < 0.80f ? 0.10f : 0.52f : u < 0.12f ? 0.52f : u > 0.60f && u < 0.85f ? 0.55f : 0.25f;
            Footing(t, f.ActTime); _stance = Turn.Damp(_stance, still, 24, dt); _ease = _key.Name == act ? 0.1f : t.Blow.Ease; return new MotionKey(act, _count, Way(walk));
        }

        private void Shake(float a)
        {
            _v[Key.RightAt] += Turn.Sin(_clock * 47) * a; _v[Key.RightAt + 1] += Turn.Sin(_clock * 53 + 1) * a; _v[Key.LeftAt] += Turn.Sin(_clock * 49 + 2) * a; _v[Key.LeftAt + 1] += Turn.Sin(_clock * 43 + 3) * a;
            _v[Key.ChestTurn] += Turn.Sin(_clock * 45) * a * 2.5f; _v[Key.ChestTurn + 2] += Turn.Sin(_clock * 37) * a * 2; _v[Key.HeadTurn + 2] += Turn.Sin(_clock * 51) * a * 5;
        }

        /// <summary>
        /// The shadow does not stand as she does: bent, low, with hooked hands that never rest, and with a start now and
        /// then, as if the wrong one moved the limbs. On the way she leans into each step and reaches ahead.
        /// </summary>
        private void Lurk(float walk)
        {
            float k = _shade * (1 - _low01) * (1 - _guard); if (k < 0.005f) return; float still = 1 - walk, run = Turn.Smooth(2.2f, 4.2f, _speed), beat = Turn.Sin(_phase * Turn.Tau + 0.4f), free = 1 - _armed;
            Track t = Arts.Stance; t.Sample(Turn.Repeat(_clock / t.Warn + _seed) * t.Warn, _v);
            float at = _clock * 0.55f + _seed * 5, part = Turn.Repeat(at), jerk = part < 0.05f ? Turn.Smooth(0, 0.05f, part) : (float)Math.Exp(-(part - 0.05f) * 13); uint n = (uint)(int)at * 2654435761u; float a = ((n >> 8 & 0xff) / 255f - 0.5f) * jerk, b = ((n >> 16 & 0xff) / 255f - 0.5f) * jerk;
            _v[Key.HeadTurn + 2] += a * 0.55f; _v[Key.HeadTurn + 1] += b * 0.45f; _v[Key.ChestTurn + 2] -= a * 0.10f;
            _v[Key.ChestTurn] += 0.05f * walk + 0.14f * run; _v[Key.ChestTurn + 1] += beat * 0.20f * walk; _v[Key.ChestTurn + 2] += beat * 0.10f * walk; _v[Key.HeadTurn] += 0.06f * walk;
            _v[Key.RightAt + 2] += (0.03f - beat * 0.07f) * walk; _v[Key.LeftAt + 2] += (0.03f + beat * 0.07f) * walk; _v[Key.RightAt + 1] += 0.03f * run * walk; _v[Key.LeftAt + 1] += 0.03f * run * walk;
            _leftFoot = new Vector2(-0.115f, 0.06f); _rightFoot = new Vector2(0.125f, -0.05f); _leftFootTurn = -0.25f; _rightFootTurn = 0.35f;
            if (walk > 0) _s.Shift(new Vector3(0, -0.034f * k * walk * _tall, 0));
            Strike(_v, k * (1 - 0.15f * walk), k * still, k * free * (1 - 0.2f * walk), false);
        }
    }
}
