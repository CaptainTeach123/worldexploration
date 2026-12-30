#nullable enable
using System;
using System.Numerics;

namespace LongNight.Motion
{
    /// <summary>
    /// The bones of one character, solved in the space of the character: metres, with the origin on the ground
    /// between the feet. Nothing here allocates while running.
    /// </summary>
    public sealed class Solver
    {
        public readonly Skeleton Rig;
        /// <summary>Joints that motion clips drive. Those behind them belong to cloth, and follow last.</summary>
        public readonly int Core;
        /// <summary>Local turns, and places and turns in the space of the character.</summary>
        public readonly Quaternion[] Q, R;
        public readonly Vector3[] P;
        private readonly Vector3[] _offset;
        private readonly int[] _parent, _end;

        public Solver(Skeleton rig, int core)
        {
            Rig = rig; Core = core; int n = rig.Joints.Length;
            Q = new Quaternion[n]; R = new Quaternion[n]; P = new Vector3[n]; _offset = new Vector3[n]; _parent = new int[n]; _end = new int[n];
            for (int i = 0; i < n; i++)
            {
                Joint j = rig.Joints[i]; _parent[i] = j.Parent; R[i] = j.Rotation; P[i] = j.Position;
                if (j.Parent < 0) { Q[i] = j.Rotation; _offset[i] = j.Position; continue; }
                Quaternion inverse = Quaternion.Conjugate(rig.Joints[j.Parent].Rotation);
                Q[i] = Quaternion.Normalize(inverse * j.Rotation); _offset[i] = Vector3.Transform(j.Position - rig.Joints[j.Parent].Position, inverse);
            }
            // Joints are stored parents first, so every limb of the core is one unbroken run.
            for (int i = core - 1; i >= 0; i--) { _end[i] = Math.Max(_end[i], i + 1); if (_parent[i] >= 0) _end[_parent[i]] = Math.Max(_end[_parent[i]], _end[i]); }
        }

        public int Parent(int j) => _parent[j];
        public Vector3 Offset(int j) => _offset[j];

        public void Load(Pose p)
        {
            for (int i = 0; i < Core; i++) Q[i] = p.Q[i];
            P[0] = p.Hip * Rig.HipHeight; R[0] = Q[0]; Solve(1, Core);
        }

        public void Shift(Vector3 by) { float x = by.X, y = by.Y, z = by.Z; for (int i = 0; i < Core; i++) { ref Vector3 p = ref P[i]; p.X += x; p.Y += y; p.Z += z; } }

        private void Solve(int from, int to)
        {
            // Written out in single numbers, because Mono neither inlines nor vectorises the operators, and this is the innermost loop of all.
            for (int j = from; j < to; j++)
            {
                int a = _parent[j]; ref Quaternion r = ref R[a]; ref Quaternion q = ref Q[j]; ref Vector3 o = ref _offset[j]; ref Vector3 at = ref P[a]; ref Vector3 p = ref P[j]; ref Quaternion own = ref R[j];
                float X = r.X, Y = r.Y, Z = r.Z, W = r.W, ox = o.X, oy = o.Y, oz = o.Z, tx = 2 * (Y * oz - Z * oy), ty = 2 * (Z * ox - X * oz), tz = 2 * (X * oy - Y * ox);
                p.X = at.X + ox + W * tx + Y * tz - Z * ty; p.Y = at.Y + oy + W * ty + Z * tx - X * tz; p.Z = at.Z + oz + W * tz + X * ty - Y * tx;
                float x = q.X, y = q.Y, z = q.Z, w = q.W, rx = W * x + X * w + Y * z - Z * y, ry = W * y + Y * w + Z * x - X * z, rz = W * z + Z * w + X * y - Y * x, rw = W * w - X * x - Y * y - Z * z, n = 1 / (float)Math.Sqrt(rx * rx + ry * ry + rz * rz + rw * rw); own.X = rx * n; own.Y = ry * n; own.Z = rz * n; own.W = rw * n;
            }
        }

        /// <summary>Gives a joint a turn in the space of the character, and carries its limb along.</summary>
        public void Orient(int j, Quaternion q)
        {
            R[j] = q; Q[j] = _parent[j] < 0 ? q : Quaternion.Normalize(Quaternion.Conjugate(R[_parent[j]]) * q);
            Solve(j + 1, _end[j]);
        }
        /// <summary>Turns a joint further, about axes of the character.</summary>
        public void Rotate(int j, Quaternion by) => Orient(j, Quaternion.Normalize(by * R[j]));
        /// <summary>Distance between two joints.</summary>
        public float Span(int a, int b) => Vector3.Distance(P[a], P[b]);

        /// <summary>
        /// Bends a limb of two bones until its end is at the target. The end keeps its turn.
        /// </summary>
        /// <param name="pole">Where the elbow or the knee should point. The motion decides as well, by <paramref name="own"/>.</param>
        /// <returns>The distance that is left over.</returns>
        public float Reach(int up, int mid, int end, Vector3 target, Vector3 pole, float own = 1)
        {
            Quaternion keep = R[end]; float a = Span(up, mid), b = Span(mid, end);
            Vector3 root = P[up], to = target - root; float far = to.Length();
            if (far < 1e-5f) return 0;
            Vector3 aim = to / far; float d = Turn.Clamp(far, Math.Max(Math.Abs(a - b) * 1.02f + 0.01f, (a + b) * 0.3f), (a + b) * 0.9985f);
            Vector3 bone = P[mid] - root, old = Turn.Unit(P[end] - root, aim);
            // The bend turns with the limb: it is taken from the motion and carried over to the new direction.
            Vector3 bend = Vector3.Transform(bone - old * Vector3.Dot(bone, old), Turn.Arc(old, aim)) * own;
            if (own >= 1) bend += pole * (0.12f * a);
            else
            {
                // The elbow goes round the arm to where it is wanted, and not straight across it, which would turn it over in one frame.
                Vector3 wanted = pole - aim * Vector3.Dot(pole, aim); bend = Turn.Unit(bend, wanted);
                float round = (float)Math.Atan2(Vector3.Dot(Vector3.Cross(bend, wanted), aim), Vector3.Dot(bend, wanted)); if (own > 0.5f) round *= Turn.Smooth(3.1f, 2, Math.Abs(round)); // A limb that keeps most of its own bend ignores a wish to turn it over.
                bend = Vector3.Transform(bend, Turn.Vector(aim * (round * (1 - own))));
            }
            bend -= aim * Vector3.Dot(bend, aim); bend = Turn.Unit(bend, Turn.Unit(Vector3.Cross(aim, Vector3.UnitX), Vector3.UnitY));
            float c = Turn.Clamp((a * a + d * d - b * b) / (2 * a * d), -1), s = (float)Math.Sqrt(1 - c * c);
            Rotate(up, Turn.Arc(bone, aim * c + bend * s));
            Rotate(mid, Turn.Arc(P[end] - P[mid], root + aim * d - P[mid]));
            Orient(end, keep);
            return Math.Abs(far - d);
        }

        /// <summary>A point given in the frame of a joint.</summary>
        public Vector3 At(int j, Vector3 local) => P[j] + Vector3.Transform(local, R[j]);
        /// <summary>A point of the body at rest, in the frame of a joint.</summary>
        public Vector3 RestLocal(int j, Vector3 p) => Vector3.Transform(p - Rig.Joints[j].Position, Quaternion.Conjugate(Rig.Joints[j].Rotation));
        /// <summary>A turn of the body at rest, in the frame of a joint.</summary>
        public Quaternion RestLocal(int j, Quaternion q) => Quaternion.Normalize(Quaternion.Conjugate(Rig.Joints[j].Rotation) * q);

        /// <summary>Lets every joint of the cloth follow its parent stiffly, as a starting point for <see cref="Cloth"/>.</summary>
        public void Follow(int j) { int a = _parent[j]; P[j] = P[a] + Vector3.Transform(_offset[j], R[a]); R[j] = Quaternion.Normalize(R[a] * Q[j]); }
    }
}
