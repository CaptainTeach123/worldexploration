#nullable enable
using System;
using System.Numerics;

namespace LongNight.Motion
{
    public struct Capsule
    {
        public Vector3 A, B;
        public float Radius;
        public Capsule(Vector3 a, Vector3 b, float radius) { A = a; B = b; Radius = radius; }

        /// <summary>The way out for a point with a radius of its own, or nothing when it is outside already.</summary>
        public Vector3 Push(Vector3 p, float radius, Vector3 otherwise)
        {
            Vector3 ab = B - A; float t = Turn.Clamp(Vector3.Dot(p - A, ab) / Math.Max(1e-6f, ab.LengthSquared()));
            Vector3 off = p - A - ab * t; float d = off.Length(), need = Radius + radius;
            return d >= need ? Vector3.Zero : (d > 1e-4f ? off / d : otherwise) * (need - d);
        }

        /// <summary>How deep a segment lies inside, 0 or less when it is clear.</summary>
        public float Depth(Vector3 p, Vector3 q, float radius, out float along)
        {
            Vector3 d1 = q - p, d2 = B - A, r = p - A;
            float a = Math.Max(1e-6f, d1.LengthSquared()), e = Math.Max(1e-6f, d2.LengthSquared()), f = Vector3.Dot(d2, r), c = Vector3.Dot(d1, r), b = Vector3.Dot(d1, d2), den = a * e - b * b;
            float s = den > 1e-7f ? Turn.Clamp((b * f - c * e) / den) : 0, t = (b * s + f) / e;
            if (t < 0) { t = 0; s = Turn.Clamp(-c / a); } else if (t > 1) { t = 1; s = Turn.Clamp((b - c) / a); }
            along = s;
            return Radius + radius - Vector3.Distance(p + d1 * s, A + d2 * t);
        }
    }

    /// <summary>
    /// The solid parts of a person, as they are posed now: trunk, head, thighs, shins and upper arms. Hands,
    /// weapons and cloth stay outside them.
    /// </summary>
    public sealed class Body
    {
        public const int Trunk = 0, Belly = 1, Head = 2, LeftThigh = 3, RightThigh = 4, LeftShin = 5, RightShin = 6, LeftArm = 7, RightArm = 8, Shoulders = 9, Count = 10;
        public readonly Capsule[] Parts = new Capsule[Count];
        private readonly Solver _s;
        private readonly int _hips, _chest, _neck, _head, _lu, _ll, _lf, _ru, _rl, _rf, _la, _lfa, _ra, _rfa;
        private readonly float _trunk, _belly, _skull, _arm;
        /// <summary>From the bone to the middle of the flesh, in the frame of the bone.</summary>
        private readonly Vector3[] _aside = new Vector3[4]; private readonly float[] _thick = new float[4];

        public Body(Solver s)
        {
            _s = s; Skeleton k = s.Rig; float h = k.Height;
            _hips = k.Of("Hips"); _chest = k.Of("Spine"); _neck = k.Of("neck"); _head = k.Of("Head");
            _lu = k.Of("LeftUpLeg"); _ll = k.Of("LeftLeg"); _lf = k.Of("LeftFoot"); _ru = k.Of("RightUpLeg"); _rl = k.Of("RightLeg"); _rf = k.Of("RightFoot");
            _la = k.Of("LeftArm"); _lfa = k.Of("LeftForeArm"); _ra = k.Of("RightArm"); _rfa = k.Of("RightForeArm");
            Slice hip = At(k, k.Joints[_hips].Position.Y), chest = At(k, k.Joints[_chest].Position.Y - 0.03f * h);
            _belly = Depth(hip, h); _trunk = Depth(chest, h); _skull = 0.062f * h; _arm = k.Limbs.Z;
            for (int i = 0; i < 4; i++) { Vector3 l = k.Legs[i]; Joint j = k.Joints[i == 0 ? _lu : i == 1 ? _ru : i == 2 ? _ll : _rl]; _aside[i] = Vector3.Transform(new Vector3(l.X, 0, l.Y), Quaternion.Conjugate(j.Rotation)); _thick[i] = l.Z; }
            Update();
        }

        private static float Depth(Slice s, float h) => Turn.Clamp((s.Front - s.Back) / 2, 0.055f * h, 0.085f * h);
        private static Slice At(Skeleton k, float y)
        {
            Slice[] s = k.Shape; if (s.Length == 0) return new Slice(y, 0.1f * k.Height, 0.07f * k.Height, -0.07f * k.Height);
            for (int i = 1; i < s.Length; i++) if (y <= s[i].Y) { float t = Turn.Clamp((y - s[i - 1].Y) / (s[i].Y - s[i - 1].Y)); return new Slice(y, Turn.Mix(s[i - 1].Side, s[i].Side, t), Turn.Mix(s[i - 1].Front, s[i].Front, t), Turn.Mix(s[i - 1].Back, s[i].Back, t)); }
            return s[s.Length - 1];
        }

        private Capsule Leg(int i, int from, int to) { Vector3 o = Vector3.Transform(_aside[i], _s.R[from]); return new Capsule(_s.P[from] + o, _s.P[to] + o, _thick[i]); }

        public void Update()
        {
            Vector3[] P = _s.P; Vector3 up = Turn.Unit(P[_neck] - P[_hips], Vector3.UnitY);
            Parts[Trunk] = new Capsule(P[_chest] - up * (0.10f * _s.Rig.Height), P[_neck] - up * _trunk * 0.6f, _trunk);
            Parts[Belly] = new Capsule((P[_lu] + P[_ru]) / 2, P[_chest] - up * (0.10f * _s.Rig.Height), _belly);
            Parts[Head] = new Capsule(P[_head], P[_head] + Vector3.Transform(_s.RestLocal(_head, _s.Rig.Joints[_head].Position + new Vector3(0, 0.05f, 0.012f) * _s.Rig.Height), _s.R[_head]), _skull);
            Parts[LeftThigh] = Leg(0, _lu, _ll); Parts[RightThigh] = Leg(1, _ru, _rl); Parts[LeftShin] = Leg(2, _ll, _lf); Parts[RightShin] = Leg(3, _rl, _rf);
            Parts[LeftArm] = new Capsule(P[_la], P[_lfa], _arm); Parts[RightArm] = new Capsule(P[_ra], P[_rfa], _arm);
            Parts[Shoulders] = new Capsule(P[_la], P[_ra], _arm);
        }
    }
}
