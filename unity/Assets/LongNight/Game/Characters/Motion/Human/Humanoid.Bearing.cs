#nullable enable
using System;
using System.Numerics;

namespace LongNight.Motion
{
    /// <summary>How somebody carries themselves, whatever they do meanwhile.</summary>
    public enum Carriage : byte
    {
        Easy,
        /// <summary>Hunched in the rain: shoulders up, chin down, arms close.</summary>
        Wet,
        /// <summary>Bent by age, and lame in one hip.</summary>
        Old,
        /// <summary>Behind a coffin: slow, with the head low and hanging arms.</summary>
        Grieving,
    }

    // What lies over everything else: age, rain, grief, and small signs such as a nod to somebody who goes by.
    public sealed partial class Humanoid
    {
        /// <summary>What covers the whole head, by the name of its mesh, or nothing.</summary>
        public string Wears = "";
        public Held Hat;

        private float _wet, _old, _grief, _signed;

        /// <summary>Bends the back over the walk or the work that was posed before.</summary>
        private void Bear(in ActorFrame f, float walk, float dt)
        {
            if (_style.Beast != null || _style.Paces.Length == 0) return;
            bool free = _single is { Free: true };
            _wet = Turn.Damp(_wet, !free && f.Carriage == Carriage.Wet ? 1 : 0, 3, dt); _old = Turn.Damp(_old, !free && f.Carriage == Carriage.Old ? 1 : 0, 3, dt); _grief = Turn.Damp(_grief, !free && f.Carriage == Carriage.Grieving ? 1 : 0, 3, dt);
            float some = _wet + _old + _grief; if (some < 0.005f) return;
            // Whoever is bent over some work already is not bent twice.
            float calm = _work != null && walk < 0.5f ? 0.35f : 1, back = (_wet * 0.20f + _old * 0.34f + _grief * 0.13f) * calm, chin = (_wet * 0.16f - _old * 0.20f + _grief * 0.34f) * calm;
            float beat = Turn.Sin(_phase * Turn.Tau) * walk, limp = _old * beat;
            if (_old > 0.01f) { _s.Shift(new Vector3(0.010f * limp, -0.016f * Math.Max(0, limp), 0) * _tall); _s.Rotate(_hips, Turn.Vector(new Vector3(0, 0, -0.075f * limp))); }
            _s.Rotate(_low, Turn.Vector(new Vector3(back * 0.35f, 0, 0.05f * limp))); _s.Rotate(_mid, Turn.Vector(new Vector3(back * 0.35f, 0, 0.03f * limp))); _s.Rotate(_chest, Turn.Vector(new Vector3(back * 0.30f, 0, 0)));
            _s.Rotate(_neck, Turn.Vector(new Vector3(chin * 0.5f, 0, 0))); _s.Rotate(_head, Turn.Vector(new Vector3(chin * 0.5f, 0, 0)));
            float up = (_wet * 0.24f + _old * 0.10f) * calm; if (up > 0.005f) { _s.Rotate(_ls, Turn.Vector(new Vector3(0, 0, -up))); _s.Rotate(_rs, Turn.Vector(new Vector3(0, 0, up))); }
            // In the rain empty hands go under the arms.
            float hug = _wet * calm * (_work == null && _load == Load.None && f.Weapon == null && !f.Lantern && !f.Talking ? 1 : 0); if (hug < 0.02f || _single != null) return;
            Quaternion chest = Upper(); Vector3 mid = _s.P[_chest];
            Hand(true, mid + Vector3.Transform(new Vector3(-0.045f, -0.085f, 0.130f) * _tall, chest), 0.25f, hug * 0.85f); Hand(false, mid + Vector3.Transform(new Vector3(0.045f, -0.060f, 0.155f) * _tall, chest), 0.25f, hug * 0.85f);
        }

        /// <summary>A small sign over whatever the body does. With full hands only the head takes part.</summary>
        private void Sign(in ActorFrame f, float walk, float dt)
        {
            Track? t = string.IsNullOrEmpty(f.Sign) || _style.Beast != null || _single != null || _armed > 0.2f ? null : Works.Of(f.Sign!, null);
            float want = t == null || f.SignTime < 0 || f.SignTime > t.Warn - 0.35f ? 0 : 1; _signed = Turn.Clamp(_signed + Turn.Clamp(want - _signed, -dt / 0.35f, dt / 0.35f)); if (t == null || _signed <= 0) return;
            float k = Turn.Smooth(0, 1, _signed); t.Sample(Turn.Clamp(f.SignTime, 0, t.Warn), _v); bool free = _load == Load.None && f.Weapon == null && _work == null && !f.Lantern;
            Vector3 head = Three(_v, Key.HeadTurn), chest = Three(_v, Key.ChestTurn);
            _s.Rotate(_chest, Turn.Vector(new Vector3(chest.X * 0.7f * k, 0, 0))); _s.Rotate(_neck, Turn.Vector(new Vector3((head.X - chest.X) * 0.45f * k, 0, head.Z * 0.4f * k))); _s.Rotate(_head, Turn.Vector(new Vector3((head.X - chest.X) * 0.45f * k, 0, head.Z * 0.4f * k)));
            if (free && _v[Key.RightAt + 1] > 0.56f) Hand(true, Three(_v, Key.RightAt) * _tall, _v[Key.ElbowAt], k * Turn.Smooth(0.56f, 0.66f, _v[Key.RightAt + 1]));
        }

        private void Cover() => Hat = Wears.Length == 0 ? default : new Held { Shown = true, Place = _s.P[_head], Turn = Quaternion.Normalize(_s.R[_head] * Quaternion.Conjugate(_rest[_head])) };
    }
}
