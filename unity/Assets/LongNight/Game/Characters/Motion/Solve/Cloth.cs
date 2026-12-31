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
            /// <summary>The next chain of the same ring.</summary>
            public int Next;
            /// <summary>The turn of its first bone when the cloth hangs as it was cut.</summary>
            public Quaternion Hang = Quaternion.Identity;
            /// <summary>Share of its speed that the cloth keeps in one step.</summary>
            public float Keep, KeepCoarse;
            /// <summary>For how long all that it can touch has lain still, and how fast its weights may go meanwhile.</summary>
            public float Quiet, Fastest = float.MaxValue;
        }

        private readonly Solver _s;
        private readonly Body? _body;
        private readonly Chain[] _chains;
        private readonly Vector3[] _at, _was, _before, _root;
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
            _at = new Vector3[n]; _was = new Vector3[n]; _before = new Vector3[n]; _rest = new Vector3[n]; _length = new float[n]; _root = new Vector3[all.Length]; _beside = new int[n]; _besideLength = new float[n];
            foreach (Chain c in _chains) for (int k = 0; k < c.Info.Joints.Length; k++)
            {
                // Bones of cloth stand upright at rest, so offsets are the same in every frame of the chain.
                Vector3 bone = k + 1 < c.Info.Joints.Length ? s.Offset(c.Info.Joints[k + 1]) : c.Info.Tip;
                _rest[c.First + k] = bone; _length[c.First + k] = Math.Max(0.01f, bone.Length()); c.Reach += _length[c.First + k]; _beside[c.First + k] = -1;
            }
            for (int i = 0; i < all.Length; i++) { Chain c = _chains[i]; c.Next = i; if (c.Info.Loop < 0) continue; c.Next = i + 1 < all.Length && all[i + 1].Group == c.Info.Group && all[i + 1].Loop == c.Info.Loop + 1 ? i + 1 : c.Info.Open ? i : i - c.Info.Loop; }
            var rings = new Dictionary<string, List<Chain>>();
            foreach (Chain c in _chains) if (c.Info.Loop >= 0) { if (!rings.TryGetValue(c.Info.Group, out List<Chain>? l)) rings[c.Info.Group] = l = new List<Chain>(); l.Add(c); }
            foreach (List<Chain> ring in rings.Values) for (int i = 0; i < ring.Count - (ring[0].Info.Open ? 1 : 0); i++)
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
            for (int n = 0; n < _chains.Length; n++) { Chain c = _chains[n]; c.Hang = Hang(c); _root[n] = _s.P[c.Root] + Vector3.Transform(_s.Offset(c.Info.Joints[0]), _s.R[c.Root]); }
            if (_body != null) Hush(dt);
            if (_body != null && steps > 0) LayRails();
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

        // The loops below are written out in single numbers. Unity's Mono neither inlines nor vectorises the operators of
        // System.Numerics, and cloth took three quarters of the time of everybody who wears a skirt.

        /// <summary>
        /// One limb as one chain meets it: its line, the way out of it for cloth of this chain, and the way round it.
        /// Neither the body nor the root of a chain moves while the cloth is worked out, so it is laid once a frame.
        /// </summary>
        private struct Rail { public float Ax, Ay, Az, Bx, By, Bz, Inv, Ux, Uy, Uz, Sx, Sy, Sz; public bool Blunt; }
        private Rail[] _rails = Array.Empty<Rail>(), _between = Array.Empty<Rail>(); private Vector3[] _out = Array.Empty<Vector3>(); private float[] _above = Array.Empty<float>();

        private static void Lay(in Capsule c, Vector3 outward, float above, out Rail r)
        {
            Vector3 ab = c.B - c.A; float long2 = Math.Max(1e-6f, ab.LengthSquared()); r = new Rail { Ax = c.A.X, Ay = c.A.Y, Az = c.A.Z, Bx = ab.X, By = ab.Y, Bz = ab.Z, Inv = 1 / long2 };
            // Over a raised limb outside means above.
            Vector3 axis = ab / (float)Math.Sqrt(long2), up = outward + new Vector3(0, above, 0); up -= axis * Vector3.Dot(up, axis); float l = up.Length(); if (l < 0.15f) { r.Blunt = true; return; }
            up /= l; Vector3 side = Vector3.Cross(axis, up); r.Ux = up.X; r.Uy = up.Y; r.Uz = up.Z; r.Sx = side.X; r.Sy = side.Y; r.Sz = side.Z;
        }

        private void LayRails()
        {
            const int Six = 6; if (_rails.Length == 0) { _rails = new Rail[_chains.Length * Six]; _between = new Rail[_rails.Length]; _out = new Vector3[_chains.Length]; _above = new float[_chains.Length]; }
            for (int n = 0; n < _chains.Length; n++) _out[n] = Outward(_chains[n], out _above[n]);
            for (int n = 0; n < _chains.Length; n++)
            {
                Chain c = _chains[n]; if (c.Info.Heavy <= 0 || c.Info.Loop < 0) continue; Vector3 both = _out[n] + _out[c.Next];
                for (int m = 0; m < c.Meets.Length && m < Six; m++) { int solid = _solids[c.Meets[m]]; if (solid >= Body.LeftArm) continue; Lay(_body!.Parts[solid], _out[n], _above[n], out _rails[n * Six + m]); Lay(_body.Parts[solid], both, _above[n], out _between[n * Six + m]); }
            }
        }

        /// <summary>
        /// The way for cloth onto the outer side of a limb. Cloth that the limb has passed through altogether is brought
        /// back as well: it belongs outside, however far inside it is. Returns whether there is any way to go.
        /// </summary>
        private static bool Over(in Rail r, float need, float px, float py, float pz, out float x, out float y, out float z)
        {
            float dx = px - r.Ax, dy = py - r.Ay, dz = pz - r.Az, t = (dx * r.Bx + dy * r.By + dz * r.Bz) * r.Inv; x = y = z = 0;
            if (r.Blunt || t <= 0 || t >= 1)
            {
                if (t < 0) t = 0; else if (t > 1) t = 1; dx -= r.Bx * t; dy -= r.By * t; dz -= r.Bz * t; float d2 = dx * dx + dy * dy + dz * dz; if (d2 >= need * need) return false;
                float d = (float)Math.Sqrt(d2); if (d < 1e-4f) return false; d = (need - d) / d; x = dx * d; y = dy * d; z = dz * d; return true;
            }
            float aside = dx * r.Sx + dy * r.Sy + dz * r.Sz; if (aside >= need || aside <= -need) return false;
            float high = dx * r.Ux + dy * r.Uy + dz * r.Uz, want = (float)Math.Sqrt(need * need - aside * aside); if (high >= want || high < -need * 2.2f) return false;
            want -= high; x = r.Ux * want; y = r.Uy * want; z = r.Uz * want; return true;
        }

        private static void Rotate(in Quaternion q, in Vector3 v, out float x, out float y, out float z)
        {
            float a = q.X, b = q.Y, c = q.Z, w = q.W, tx = 2 * (b * v.Z - c * v.Y), ty = 2 * (c * v.X - a * v.Z), tz = 2 * (a * v.Y - b * v.X); x = v.X + w * tx + b * tz - c * ty; y = v.Y + w * ty + c * tx - a * tz; z = v.Z + w * tz + a * ty - b * tx;
        }

        /// <summary>Turns a frame by the shortest way that takes one direction of a length to another of the same length.</summary>
        private static void Follow(ref Quaternion q, float ax, float ay, float az, float bx, float by, float bz)
        {
            float l = ax * ax + ay * ay + az * az, w = l + ax * bx + ay * by + az * bz; if (w < 1e-6f * l) { q = Quaternion.Normalize(Turn.Arc(new Vector3(ax, ay, az), new Vector3(bx, by, bz)) * q); return; }
            float x = ay * bz - az * by, y = az * bx - ax * bz, z = ax * by - ay * bx, X = q.X, Y = q.Y, Z = q.Z, W = q.W;
            float rx = w * X + x * W + y * Z - z * Y, ry = w * Y + y * W + z * X - x * Z, rz = w * Z + z * W + x * Y - y * X, rw = w * W - x * X - y * Y - z * Z, n = 1 / (float)Math.Sqrt(rx * rx + ry * ry + rz * rz + rw * rw); q.X = rx * n; q.Y = ry * n; q.Z = rz * n; q.W = rw * n;
        }

        private void Advance(Vector3 wind, Vector3 plane)
        {
            float step = _step, step2 = step * step; Array.Copy(_at, _before, _at.Length);
            for (int n = 0; n < _chains.Length; n++)
            {
                Chain c = _chains[n]; ChainInfo f = c.Info; Quaternion bent = c.Hang; Vector3 root = _root[n]; float fx = root.X, fy = root.Y, fz = root.Z, keep = Simple ? c.KeepCoarse : c.Keep, stiff = f.Stiff * 4 * step2, gx = 0, gy = 0, gz = 0;
                if (f.Heavy > 0) { gx = wind.X * step2; gy = (wind.Y - 9.8f * f.Heavy) * step2; gz = wind.Z * step2; }
                for (int k = 0; k < f.Joints.Length; k++)
                {
                    int i = c.First + k; float length = _length[i]; Rotate(bent, _rest[i], out float mx, out float my, out float mz); ref Vector3 at = ref _at[i]; ref Vector3 was = ref _was[i];
                    float nx = at.X, ny = at.Y, nz = at.Z, x = nx + (nx - was.X) * keep + (fx + mx - nx) * stiff + gx, y = ny + (ny - was.Y) * keep + (fy + my - ny) * stiff + gy, z = nz + (nz - was.Z) * keep + (fz + mz - nz) * stiff + gz;
                    // Cloth is cut to hang. It never folds further than this from the way it was made. These are the cosines of the angles.
                    float wx = x - fx, wy = y - fy, wz = z - fz, l = (float)Math.Sqrt(wx * wx + wy * wy + wz * wz); if (l > 1e-6f) { l = length / l; wx *= l; wy *= l; wz *= l; } else { wx = mx; wy = my; wz = mz; }
                    // A hat nods by a few degrees and stays on its head.
                    float straight = (wx * mx + wy * my + wz * mz) / (length * length), least = f.Heavy <= 0 ? 0.99595f : f.Loop < 0 ? 0.2675f : k == 0 ? 0.73169f : 0.82534f;
                    if (straight < least)
                    {
                        var made = new Vector3(mx, my, mz); float apart = (float)Math.Acos(Turn.Clamp(straight, -1)), most = (float)Math.Acos(least); Vector3 way = Vector3.Transform(made, Turn.Part(Turn.Arc(made, new Vector3(wx, wy, wz)), most / apart)); wx = way.X; wy = way.Y; wz = way.Z;
                        nx += (fx + wx - nx) * 0.5f; ny += (fy + wy - ny) * 0.5f; nz += (fz + wz - nz) * 0.5f;
                    }
                    was.X = nx; was.Y = ny; was.Z = nz; fx += wx; fy += wy; fz += wz; at.X = fx; at.Y = fy; at.Z = fz; if (k + 1 < f.Joints.Length) Follow(ref bent, mx, my, mz, wx, wy, wz);
                }
            }
            float floor = 0.012f * _s.Rig.Height;
            // Neighbours of a ring neither drift apart nor pass through each other.
            for (int i = 0; i < _at.Length; i++)
            {
                int b = _beside[i]; if (b < 0) continue; ref Vector3 p = ref _at[i]; ref Vector3 q = ref _at[b];
                float dx = q.X - p.X, dy = q.Y - p.Y, dz = q.Z - p.Z, l2 = dx * dx + dy * dy + dz * dz, near = _besideLength[i] * 0.45f, far = _besideLength[i] * 1.18f; if (l2 <= far * far && l2 >= near * near || l2 < 1e-8f) continue;
                float l = (float)Math.Sqrt(l2), k = (l - (l > far ? far : near)) / l * 0.35f; dx *= k; dy *= k; dz *= k; p.X += dx; p.Y += dy; p.Z += dz; q.X -= dx; q.Y -= dy; q.Z -= dz;
            }
            // Twice, since what one weight gives way moves the cloth beside it.
            if (_body != null) for (int again = Simple ? 1 : 0; again < 2; again++) for (int n = 0; n < _chains.Length; n++) if (_chains[n].Info.Heavy > 0) Rest(n);
            for (int n = 0; n < _chains.Length; n++)
            {
                Chain c = _chains[n]; if (c.Info.Heavy <= 0) continue; Vector3 root = _root[n]; float fx = root.X, fy = root.Y, fz = root.Z; int last = c.Info.Joints.Length - 1;
                for (int k = 0; k <= last; k++)
                {
                    int i = c.First + k; ref Vector3 p = ref _at[i]; float low = plane.Y + p.X * plane.X + p.Z * plane.Z + floor; if (k == last) low += c.Info.Below * Turn.Clamp((fy - p.Y) / _length[i]);
                    if (p.Y < low) { ref Vector3 was = ref _was[i]; was.X += (p.X - was.X) * 0.3f; was.Y += (low - was.Y) * 0.3f; was.Z += (p.Z - was.Z) * 0.3f; p.Y = low; }
                    Draw(ref p, ref fx, ref fy, ref fz, _length[i]);
                }
            }
            foreach (Chain c in _chains)
            {
                if (c.Fastest > 50) continue; float far = c.Fastest * step;
                for (int k = 0; k < c.Info.Joints.Length; k++) { int i = c.First + k; Vector3 from = _before[i], way = _at[i] - from; float l = way.Length(); if (l > far) _at[i] = from + way * (far / l); _was[i] = from; }
            }
        }

        private Vector3[] _lay = Array.Empty<Vector3>();
        /// <summary>
        /// Cloth between a body and the ground, or between two legs of somebody who kneels, is pushed by both and finds no place
        /// that suits all of them. While such a body moves nobody sees it. Once it lies still the cloth is let come to rest where it
        /// is. Whoever stands is left out, for there the wind has a say.
        /// </summary>
        private void Hush(float dt)
        {
            int solids = _solids.Length, all = solids * 2 + _chains.Length; bool first = _lay.Length == 0; if (first) _lay = new Vector3[all]; bool low = _s.P[0].Y < 0.72f * _s.Rig.HipHeight; float limit = 0.15f * _s.Rig.Height / 1.8f * Math.Max(dt, 1e-4f), l2 = limit * limit; int moving = 0;
            for (int s = 0; s < solids; s++) { ref readonly Capsule c = ref _body!.Parts[_solids[s]]; if ((c.A - _lay[s * 2]).LengthSquared() > l2 || (c.B - _lay[s * 2 + 1]).LengthSquared() > l2) moving |= 1 << s; _lay[s * 2] = c.A; _lay[s * 2 + 1] = c.B; }
            for (int n = 0; n < _chains.Length; n++)
            {
                Chain c = _chains[n]; bool still = low && !first && c.Info.Heavy > 0 && (_root[n] - _lay[solids * 2 + n]).LengthSquared() <= l2; _lay[solids * 2 + n] = _root[n]; foreach (int m in c.Meets) if ((moving & 1 << m) != 0) still = false;
                c.Quiet = still ? Math.Min(c.Quiet + dt, 2) : Math.Max(0, Math.Min(c.Quiet, 1.5f) - 6 * dt); c.Fastest = c.Quiet < 0.2f ? float.MaxValue : 5 * (float)Math.Exp(-5 * (c.Quiet - 0.2f));
            }
        }

        /// <summary>Puts a weight at its distance from the one above it, and goes on to it.</summary>
        private static void Draw(ref Vector3 p, ref float fx, ref float fy, ref float fz, float length)
        {
            float x = p.X - fx, y = p.Y - fy, z = p.Z - fz, l = (float)Math.Sqrt(x * x + y * y + z * z); if (l > 1e-6f) { l = length / l; fx += x * l; fy += y * l; fz += z * l; } else fy -= length; p.X = fx; p.Y = fy; p.Z = fz;
        }

        /// <summary>Lays one chain over the body: its ends, the middle of each bone, and the cloth half way to the next chain.</summary>
        private void Rest(int n)
        {
            Chain c = _chains[n]; ChainInfo f = c.Info; Vector3 root = _root[n], outward = _out[n]; float fx = root.X, fy = root.Y, fz = root.Z; int solids = _solids.Length;
            for (int k = 0; k < f.Joints.Length; k++)
            {
                int i = c.First + k; ref Vector3 p = ref _at[i]; ref Vector3 was = ref _was[i]; int b = _beside[i];
                for (int m = 0; m < c.Meets.Length; m++)
                {
                    int s = c.Meets[m], solid = _solids[s]; bool arm = solid >= Body.LeftArm;
                    if (f.Loop < 0 || arm)
                    {
                        // A cape gives way to an arm on whichever side the arm comes, but is never drawn under it.
                        Vector3 push = _body!.Parts[solid].Push(p, f.Loop >= 0 && arm ? f.Radius * 2 : f.Radius, outward); if (push == Vector3.Zero) continue; if (f.Loop >= 0) { float back = Vector3.Dot(push, outward); if (back < 0) push -= outward * (back * 2); }
                        p += push; was += push * 0.85f; continue;
                    }
                    int cut = (i * solids + s) * 3; ref Rail rail = ref _rails[n * 6 + m];
                    if (Over(rail, _room[cut], p.X, p.Y, p.Z, out float x, out float y, out float z)) Move(ref p, ref was, x, y, z);
                    if (Over(rail, _room[cut + 1], (fx + p.X) * 0.5f, (fy + p.Y) * 0.5f, (fz + p.Z) * 0.5f, out x, out y, out z)) Move(ref p, ref was, x * 1.4f, y * 1.4f, z * 1.4f);
                    if (b < 0) continue; ref Vector3 q = ref _at[b];
                    if (Over(_between[n * 6 + m], _room[cut + 2], (p.X + q.X) * 0.5f, (p.Y + q.Y) * 0.5f, (p.Z + q.Z) * 0.5f, out x, out y, out z)) { Move(ref p, ref was, x, y, z); Move(ref q, ref _was[b], x, y, z); }
                }
                Draw(ref p, ref fx, ref fy, ref fz, _length[i]);
            }
        }
        private static void Move(ref Vector3 p, ref Vector3 was, float x, float y, float z) { p.X += x; p.Y += y; p.Z += z; was.X += x * 0.85f; was.Y += y * 0.85f; was.Z += z * 0.85f; }

        /// <summary>
        /// The way out of the body where a chain hangs, and how much more it goes up. Round somebody who stands it is level. Round
        /// somebody who lies it goes about the length of the body: cloth below the back belongs there, and must not be brought up
        /// through a leg to its upper side, from where its own cut draws it back in the next step.
        /// </summary>
        private Vector3 Outward(Chain c, out float above)
        {
            Vector3 o = Vector3.Transform(_s.Offset(c.Info.Joints[0]), _s.R[c.Root]), up = Vector3.Transform(Vector3.UnitY, _s.R[c.Root] * Quaternion.Conjugate(_s.Rig.Joints[c.Root].Rotation)); float lies = Turn.Smooth(0.75f, 0.35f, up.Y); above = 0.7f * (1 - lies);
            return Turn.Unit(Vector3.Lerp(Turn.Unit(new Vector3(o.X, 0, o.Z), Vector3.UnitZ), Turn.Unit(o - up * Vector3.Dot(o, up), Vector3.UnitZ), lies), Vector3.UnitZ);
        }

        private void Write()
        {
            foreach (Chain c in _chains)
            {
                Vector3 from = _s.P[c.Root] + Vector3.Transform(_s.Offset(c.Info.Joints[0]), _s.R[c.Root]); Quaternion q = Hang(c); float fx = from.X, fy = from.Y, fz = from.Z;
                for (int k = 0; k < c.Info.Joints.Length; k++)
                {
                    int i = c.First + k, j = c.Info.Joints[k]; Rotate(q, _rest[i], out float mx, out float my, out float mz); ref Vector3 at = ref _at[i]; float wx = at.X - fx, wy = at.Y - fy, wz = at.Z - fz, l = (float)Math.Sqrt(wx * wx + wy * wy + wz * wz);
                    if (l > 1e-6f) { l = _length[i] / l; Follow(ref q, mx, my, mz, wx * l, wy * l, wz * l); }
                    ref Vector3 p = ref _s.P[j]; p.X = fx; p.Y = fy; p.Z = fz; _s.R[j] = q; Rotate(q, _rest[i], out mx, out my, out mz); fx += mx; fy += my; fz += mz;
                }
            }
        }
    }
}
