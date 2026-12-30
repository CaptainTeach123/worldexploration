#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;

namespace LongNight.Motion
{
    /// <summary>
    /// Coats, capes, hair, sleeves and hats. Each bone of a chain ends in a weight that swings behind the body, is
    /// drawn back towards the cut of the cloth, and is kept out of the legs, the arms and the ground. Chains of one
    /// ring hold on to their neighbours. Steps are of a fixed length, so the cloth behaves alike at every frame rate.
    /// </summary>
    public sealed class Cloth
    {
        private const float Fine = 1 / 90f, Coarse = 1 / 45f;
        private const int MostSteps = 4;

        private sealed class Chain
        {
            public ChainInfo Info = null!;
            public int Root;
            public int First;
            public float Reach;
            /// <summary>Which of the solids it can touch at all.</summary>
            public int[] Meets = Array.Empty<int>();
            /// <summary>Share of its speed that the cloth keeps in one step.</summary>
            public float Keep, KeepCoarse;
        }

        private readonly Solver _s;
        private readonly Body? _body;
        private readonly Chain[] _chains;
        private readonly Vector3[] _at, _was, _root;
        private readonly Vector3[] _rest;
        private readonly float[] _length;
        /// <summary>The weight beside this one in the next chain of its ring, or -1, and how far away it belongs.</summary>
        private readonly int[] _beside; private readonly float[] _besideLength;
        private float _left, _step = Fine; private bool _fresh = true;
        private Vector3 _placeBefore; private Quaternion _faceBefore = Quaternion.Identity;
        private readonly int[] _solids;
        /// <summary>
        /// How near each weight, the middle of its bone and the middle of the cloth beside it may come to each leg. It
        /// is never more than they have at rest: a coat is cut to the leg, and must not be blown up by one that is
        /// drawn as a round bar.
        /// </summary>
        private readonly float[] _room = Array.Empty<float>();

        /// <summary>Direction and strength of the wind in the world, in metres per second squared.</summary>
        public Vector3 Wind;
        /// <summary>Fewer and longer steps, for somebody who is small on the screen.</summary>
        public bool Simple;
        private float _time;

        public Cloth(Solver s, Body? body)
        {
            _s = s; _body = body; ChainInfo[] all = s.Rig.Chains; _chains = new Chain[all.Length]; int n = 0;
            for (int i = 0; i < all.Length; i++) { _chains[i] = new Chain { Info = all[i], First = n, Root = s.Parent(all[i].Joints[0]), Keep = (float)Math.Exp(-all[i].Drag * Fine), KeepCoarse = (float)Math.Exp(-all[i].Drag * Coarse) }; n += all[i].Joints.Length; }
            _at = new Vector3[n]; _was = new Vector3[n]; _rest = new Vector3[n]; _length = new float[n]; _root = new Vector3[all.Length]; _beside = new int[n]; _besideLength = new float[n];
            foreach (Chain c in _chains) for (int k = 0; k < c.Info.Joints.Length; k++)
            {
                // Bones of cloth stand upright at rest, so offsets are the same in every frame of the chain.
                Vector3 bone = k + 1 < c.Info.Joints.Length ? s.Offset(c.Info.Joints[k + 1]) : c.Info.Tip;
                _rest[c.First + k] = bone; _length[c.First + k] = Math.Max(0.01f, bone.Length()); c.Reach += _length[c.First + k]; _beside[c.First + k] = -1;
            }
            var rings = new Dictionary<string, List<Chain>>();
            foreach (Chain c in _chains) if (c.Info.Loop >= 0) { if (!rings.TryGetValue(c.Info.Group, out List<Chain>? l)) rings[c.Info.Group] = l = new List<Chain>(); l.Add(c); }
            foreach (List<Chain> ring in rings.Values) for (int i = 0; i < ring.Count; i++)
            {
                Chain a = ring[i], b = ring[(i + 1) % ring.Count];
                for (int k = 0; k < a.Info.Joints.Length; k++) { _beside[a.First + k] = b.First + k; _besideLength[a.First + k] = Vector3.Distance(RestEnd(a, k), RestEnd(b, k)); }
            }
            _solids = new[] { Body.LeftThigh, Body.RightThigh, Body.LeftShin, Body.RightShin, Body.Belly, Body.Trunk, Body.LeftArm, Body.RightArm };
            if (body == null) return;
            // A coat meets the legs, a cape the arms, and a sleeve whatever the arm hangs beside.
            foreach (Chain c in _chains) c.Meets = c.Info.Loop < 0 ? new[] { 0, 1, 4, 5 } : c.Root == 0 ? s.Rig.Height > 2.2f ? new[] { 0, 1, 2, 3, 4, 5 } : new[] { 0, 1, 2, 3, 4 } : new[] { 5, 6, 7 };
            _room = new float[n * _solids.Length * 3];
            foreach (Chain c in _chains) for (int k = 0; k < c.Info.Joints.Length; k++)
            {
                int i = c.First + k; Vector3 p = RestEnd(c, k), from = _s.Rig.Joints[c.Info.Joints[k]].Position, half = p; if (_beside[i] >= 0) foreach (Chain o in _chains) if (_beside[i] >= o.First && _beside[i] < o.First + o.Info.Joints.Length) half = (p + RestEnd(o, _beside[i] - o.First)) / 2;
                for (int s0 = 0; s0 < _solids.Length; s0++) for (int w = 0; w < 3; w++) _room[(i * _solids.Length + s0) * 3 + w] = Room(body.Parts[_solids[s0]], w == 0 ? p : w == 1 ? (from + p) / 2 : half, c.Info.Radius, k);
            }
        }

        /// <summary>The distance that a point keeps from the middle of a limb, given where it is cut to hang.</summary>
        private static float Room(in Capsule c, Vector3 p, float radius, int row)
        {
            Vector3 ab = c.B - c.A; float t = Turn.Clamp(Vector3.Dot(p - c.A, ab) / Math.Max(1e-6f, ab.LengthSquared())), full = c.Radius + radius;
            return Turn.Clamp(Vector3.Distance(p, c.A + ab * t), full * 0.72f, full);
        }

        private Vector3 RestEnd(Chain c, int k) => _s.Rig.Joints[c.Info.Joints[k]].Position + _rest[c.First + k];

        public void Forget() => _fresh = true;

        /// <param name="place">Where the character stands in the world.</param>
        /// <param name="ground">Height of the ground above the origin of the character, or nothing where it is flat.</param>
        public void Update(Vector3 place, Quaternion face, float dt, IGround? ground = null)
        {
            if (_chains.Length == 0) return;
            // Weights live in the space of the character. When it moves, they lag behind by most of the way.
            Quaternion back = Quaternion.Conjugate(face), turn = back * _faceBefore; Vector3 slip = Vector3.Transform(_placeBefore - place, back);
            if (slip.LengthSquared() > 4 || dt > 0.25f) _fresh = true;
            _placeBefore = place; _faceBefore = face; _time += dt;
            if (_fresh) { Settle(); _fresh = false; _left = 0; Write(); return; }
            const float Carry = 0.5f; // Share of the way that the cloth takes part in at once. Without it a sprint would tear coats off.
            slip *= 1 - Carry; Quaternion half = Turn.Part(turn, 1 - Carry * 0.5f);
            for (int i = 0; i < _at.Length; i++) { _at[i] = Vector3.Transform(_at[i], half) + slip; _was[i] = Vector3.Transform(_was[i], half) + slip; }
            float step = Simple ? Coarse : Fine; _step = step; _left += dt; int steps = Math.Min(MostSteps, (int)(_left / step));
            if (steps == MostSteps) _left = 0; else _left -= steps * step;
            Vector3 wind = Vector3.Transform(Wind, back); Vector3 plane = Vector3.Zero;
            if (ground != null)
            {
                // The ground under a coat is taken as a plane.
                const float Far = 0.35f; Vector3 ahead = Vector3.Transform(new Vector3(0, 0, Far), face), side = Vector3.Transform(new Vector3(Far, 0, 0), face); float H(Vector3 o) => ground.Height(place.X + o.X, place.Z + o.Z, place.Y) - place.Y;
                float a = H(ahead), b = H(-ahead), c = H(side), d = H(-side); plane = new Vector3((c - d) / (2 * Far), (a + b + c + d) / 4, (a - b) / (2 * Far));
            }
            for (int i = 0; i < steps; i++) Advance(wind * (0.75f + 0.25f * Turn.Wander(_time * 2.3f, 1)), plane);
            Write();
        }

        private Quaternion Hang(Chain c) => Quaternion.Normalize(_s.R[c.Root] * _s.Q[c.Info.Joints[0]]);

        private void Settle()
        {
            foreach (Chain c in _chains)
            {
                Vector3 p = _s.P[c.Root] + Vector3.Transform(_s.Offset(c.Info.Joints[0]), _s.R[c.Root]); Quaternion q = Hang(c);
                for (int k = 0; k < c.Info.Joints.Length; k++) { p += Vector3.Transform(_rest[c.First + k], q); _at[c.First + k] = _was[c.First + k] = p; }
            }
        }

        private void Advance(Vector3 wind, Vector3 plane)
        {
            for (int n = 0; n < _chains.Length; n++)
            {
                Chain c = _chains[n]; ChainInfo f = c.Info; Quaternion q = Hang(c);
                Vector3 from = _root[n] = _s.P[c.Root] + Vector3.Transform(_s.Offset(f.Joints[0]), _s.R[c.Root]);
                float Step = _step, keep = Simple ? c.KeepCoarse : c.Keep; Vector3 pull = new Vector3(0, -9.8f * f.Heavy, 0) + wind * (f.Heavy > 0 ? 1 : 0); Quaternion bent = q;
                for (int k = 0; k < f.Joints.Length; k++)
                {
                    int i = c.First + k; Vector3 now = _at[i], cut = from + Vector3.Transform(_rest[i], bent);
                    Vector3 next = now + (now - _was[i]) * keep + ((cut - now) * f.Stiff * 4 + pull) * (Step * Step);
                    // Cloth is cut to hang. It never folds further than this from the way it was made.
                    Vector3 way = Turn.Unit(next - from, cut - from), made = Vector3.Transform(_rest[i], bent) / _length[i];
                    // A hat nods by a few degrees and stays on its head.
                    float most = f.Heavy <= 0 ? 0.09f : f.Loop >= 0 ? k == 0 ? 0.75f : 0.6f : 1.3f, straight = Vector3.Dot(way, made);
                    if (straight < (f.Heavy <= 0 ? 0.99595f : f.Loop < 0 ? 0.2675f : k == 0 ? 0.73169f : 0.82534f)) { // The cosines of these angles.
                        float apart = (float)Math.Acos(Turn.Clamp(straight, -1)); way = Vector3.Transform(made, Turn.Part(Turn.Arc(made, way), most / apart)); next = from + way * _length[i]; now = Vector3.Lerp(now, next, 0.5f); }
                    _was[i] = now; _at[i] = next = from + way * _length[i];
                    bent = Quaternion.Normalize(Turn.Arc(Vector3.Transform(_rest[i], bent), next - from) * bent); from = next;
                }
            }
            float floor = 0.012f * _s.Rig.Height;
            // Neighbours of a ring neither drift apart nor pass through each other.
            for (int i = 0; i < _at.Length; i++)
            {
                int b = _beside[i]; if (b < 0) continue;
                Vector3 d = _at[b] - _at[i]; float l = d.Length(), want = Turn.Clamp(l, _besideLength[i] * 0.45f, _besideLength[i] * 1.18f);
                if (l > 1e-4f && l != want) { d *= (l - want) / l * 0.35f; _at[i] += d; _at[b] -= d; }
            }
            // Twice, since what one weight gives way moves the cloth beside it.
            if (_body != null) for (int again = Simple ? 1 : 0; again < 2; again++) for (int n = 0; n < _chains.Length; n++) if (_chains[n].Info.Heavy > 0) Rest(n);
            for (int n = 0; n < _chains.Length; n++)
            {
                Chain c = _chains[n]; if (c.Info.Heavy <= 0) continue; Vector3 from = _root[n];
                for (int k = 0; k < c.Info.Joints.Length; k++)
                {
                    int i = c.First + k; Vector3 p = _at[i];
                    float low = plane.Y + p.X * plane.X + p.Z * plane.Z + floor + (k == c.Info.Joints.Length - 1 ? c.Info.Below * Turn.Clamp((from.Y - p.Y) / _length[i]) : 0);
                    if (p.Y < low) { p.Y = low; _was[i] += (p - _was[i]) * 0.3f; }
                    _at[i] = from + Turn.Unit(p - from, -Vector3.UnitY) * _length[i]; from = _at[i];
                }
            }
        }

        /// <summary>Lays one chain over the body: its ends, the middle of each bone, and the cloth half way to the next chain.</summary>
        private void Rest(int n)
        {
            Chain c = _chains[n]; ChainInfo f = c.Info; Vector3 from = _root[n], outward = Outward(c);
            for (int k = 0; k < f.Joints.Length; k++)
            {
                int i = c.First + k; Vector3 p = _at[i];
                foreach (int s in c.Meets)
                {
                    int solid = _solids[s]; bool arm = solid >= Body.LeftArm;
                    // Sleeves do not mind the arm they hang on, and a coat does not mind arms at all.
                    if (arm && (f.Loop < 0 || c.Root == 0)) continue;
                    ref Capsule part = ref _body!.Parts[solid];
                    if (f.Loop < 0 || arm)
                    {
                        // A cape gives way to an arm on whichever side the arm comes, but is never drawn under it.
                        Vector3 push = part.Push(p, f.Loop >= 0 && arm ? f.Radius * 2 : f.Radius, outward); if (f.Loop >= 0 && Vector3.Dot(push, outward) < 0) push -= outward * (Vector3.Dot(push, outward) * 2);
                        Move(i, push); p = _at[i]; continue;
                    }
                    int cut = (i * _solids.Length + s) * 3; Move(i, Over(part, p, _room[cut], outward)); p = _at[i];
                    Move(i, Over(part, (from + p) / 2, _room[cut + 1], outward) * 1.4f); p = _at[i];
                    int b = _beside[i]; if (b < 0) continue;
                    Vector3 half = Over(part, (p + _at[b]) / 2, _room[cut + 2], outward + Outward(Next(n))); if (half == Vector3.Zero) continue;
                    Move(i, half); Move(b, half); p = _at[i];
                }
                _at[i] = from + Turn.Unit(p - from, -Vector3.UnitY) * _length[i]; from = _at[i];
            }
        }
        private void Move(int i, Vector3 push) { _at[i] += push; _was[i] += push * 0.85f; }
        private Chain Next(int n) { Chain c = _chains[n]; for (int i = n + 1; i < _chains.Length; i++) if (_chains[i].Info.Group == c.Info.Group) { if (_chains[i].Info.Loop == c.Info.Loop + 1) return _chains[i]; } else break; return _chains[n - c.Info.Loop]; }
        private Vector3 Outward(Chain c) { Vector3 o = Vector3.Transform(_s.Offset(c.Info.Joints[0]), _s.R[c.Root]); return Turn.Unit(new Vector3(o.X, 0, o.Z), Vector3.UnitZ); }

        /// <summary>
        /// The way for cloth onto the outer side of a limb. Cloth that the limb has passed through altogether is
        /// brought back as well: it belongs outside, however far inside it is. Over a raised limb outside means above.
        /// </summary>
        private static Vector3 Over(in Capsule c, Vector3 p, float need, Vector3 outward)
        {
            Vector3 ab = c.B - c.A; float long2 = Math.Max(1e-6f, ab.LengthSquared()), t = Vector3.Dot(p - c.A, ab) / long2;
            if (t <= 0 || t >= 1) return c.Push(p, need - c.Radius, outward);
            Vector3 axis = ab / (float)Math.Sqrt(long2), off = p - c.A - ab * t, up = outward + new Vector3(0, 0.7f, 0); up -= axis * Vector3.Dot(up, axis); float l = up.Length(); if (l < 0.15f) return c.Push(p, need - c.Radius, outward);
            up /= l; float high = Vector3.Dot(off, up), aside = Vector3.Dot(off, Vector3.Cross(axis, up)); if (Math.Abs(aside) >= need) return Vector3.Zero;
            float want = (float)Math.Sqrt(need * need - aside * aside); return high >= want || high < -need * 2.2f ? Vector3.Zero : up * (want - high);
        }

        private void Write()
        {
            foreach (Chain c in _chains)
            {
                Vector3 from = _s.P[c.Root] + Vector3.Transform(_s.Offset(c.Info.Joints[0]), _s.R[c.Root]); Quaternion q = Hang(c);
                for (int k = 0; k < c.Info.Joints.Length; k++)
                {
                    int i = c.First + k, j = c.Info.Joints[k];
                    q = Quaternion.Normalize(Turn.Arc(Vector3.Transform(_rest[i], q), _at[i] - from) * q);
                    _s.P[j] = from; _s.R[j] = q; from += Vector3.Transform(_rest[i], q);
                }
            }
        }
    }
}
