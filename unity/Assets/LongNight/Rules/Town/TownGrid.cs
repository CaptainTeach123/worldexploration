#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// The open ground of a settlement in cells of half a metre, and the ways across it. Doors, walls, carts and
    /// graves are known once and never asked for again, so a way through the whole city costs well under a millisecond.
    /// Keeps its working memory between searches, so one instance must not be shared between threads.
    /// </summary>
    internal sealed class TownGrid
    {
        public const double Cell = 0.5;
        /// <summary>Room that a person has around their middle on every open cell, and the least that they ever have while they walk.</summary>
        public const double Room = 0.46;
        public const double Body = 0.32;
        /// <summary>Room along every straight piece of a way. It is wider than the body, so that rounding a corner a little early does no harm.</summary>
        private const double Margin = 0.41;
        private const int Roomy = 3;

        private readonly SolidIndex _solids;
        /// <summary>Workshops with an open side, for those who have no business in them. Null when everybody may go through.</summary>
        private readonly IReadOnlyList<ShopRoom>? _shunned;
        private readonly int _width;
        private readonly double _x0, _z0;
        /// <summary>How many cells away the nearest obstacle is, up to 7. Zero cannot be walked on.</summary>
        private readonly byte[] _room;
        /// <summary>Which of its four neighbours to the east and south a cell is joined to: one bit for each of <see cref="Joins"/>.</summary>
        private readonly byte[] _joined;
        /// <summary>Which cells can be reached from the first point given.</summary>
        private readonly bool[] _reached;

        /// <summary>Something small lies here that nobody would tread on if they could help it. It stops nobody.</summary>
        private readonly bool[] _littered;

        private readonly float[] _cost, _estimate;
        private readonly int[] _from, _seen, _closed, _marked;
        private readonly List<int> _heap = new List<int>();
        private readonly List<GroundPoint> _raw = new List<GroundPoint>(), _plain = new List<GroundPoint>();
        private int _search, _goalX, _goalZ, _mark;

        public TownGrid(SolidIndex solids, double x, double z, double radius, double fromX, double fromZ, IReadOnlyList<ShopRoom>? rooms = null, bool isForStrangers = false)
        {
            _solids = solids; _shunned = isForStrangers ? rooms : null;
            _width = (int)(radius * 2 / Cell) + 1; _x0 = x - radius; _z0 = z - radius;
            int n = _width * _width;
            _room = new byte[n]; _reached = new bool[n]; _littered = new bool[n]; _cost = new float[n]; _estimate = new float[n]; _from = new int[n]; _seen = new int[n]; _closed = new int[n]; _marked = new int[n];
            for (int j = 0; j < _width; j++)
            {
                for (int i = 0; i < _width; i++)
                {
                    double px = XOf(i), pz = ZOf(j);
                    if (GameMath.Distance(px, pz, x, z) < radius && !solids.IsBlocked(px, pz, Room) && !IsIndoors(rooms, px, pz, isForStrangers)) _room[j * _width + i] = 7;
                }
            }
            MeasureRoom();
            _joined = new byte[n];
            for (int c = 0; c < n; c++) for (int k = 0; k < 4; k++) if (CanJoin(c, k)) _joined[c] |= (byte)(1 << k);
            Flood(CellAt(fromX, fromZ));
        }

        /// <summary>Shops have ways of their own. Nobody else is sent to stand in one, or takes a turn through it. Those who have no business there do not cut through a workshop either.</summary>
        private static bool IsIndoors(IReadOnlyList<ShopRoom>? rooms, double x, double z, bool isForStrangers)
        {
            if (rooms != null) foreach (ShopRoom r in rooms) if ((isForStrangers || !r.IsWorkshop) && r.Contains(x, z)) return true;
            return false;
        }

        /// <summary>
        /// Marks what lies about on the ground, before any place is given out. It is too low to stop anybody and has no solid.
        /// But whoever lives here knows where the neighbour's candles stand.
        /// </summary>
        public void Strew(IReadOnlyList<float> things)
        {
            for (int k = 0; k + 2 < things.Count; k += 3)
            {
                double x = things[k], z = things[k + 1], r = things[k + 2] + 0.2;
                int reach = (int)Math.Ceiling(r / Cell);
                for (int dz = -reach; dz <= reach; dz++)
                    for (int dx = -reach; dx <= reach; dx++)
                    {
                        int c = CellAt(x + dx * Cell, z + dz * Cell);
                        if (c >= 0 && GameMath.Distance(XOf(c % _width), ZOf(c / _width), x, z) < r) _littered[c] = true;
                    }
            }
        }

        public bool IsLittered(double x, double z) { int c = CellAt(x, z); return c >= 0 && _littered[c]; }

        /// <summary>A straight walk that touches nothing, and treads on nothing either.</summary>
        public bool IsClean(GroundPoint a, GroundPoint b)
        {
            int n = Math.Max(1, (int)Math.Ceiling(a.DistanceTo(b.X, b.Z) / 0.25));
            for (int i = 1; i <= n; i++) { double t = (double)i / n; if (IsLittered(a.X + (b.X - a.X) * t, a.Z + (b.Z - a.Z) * t)) return false; }
            return IsClear(a, b);
        }

        private double XOf(int i) => _x0 + i * Cell;
        private double ZOf(int j) => _z0 + j * Cell;

        private int CellAt(double x, double z)
        {
            int i = (int)Math.Floor((x - _x0) / Cell + 0.5), j = (int)Math.Floor((z - _z0) / Cell + 0.5);
            return i < 0 || j < 0 || i >= _width || j >= _width ? -1 : j * _width + i;
        }

        /// <summary>Two sweeps give the distance to the nearest obstacle in cells.</summary>
        private void MeasureRoom()
        {
            int w = _width;
            for (int j = 0; j < w; j++) for (int i = 0; i < w; i++) Relax(j * w + i, i > 0 ? j * w + i - 1 : -1, j > 0 ? (j - 1) * w + i : -1);
            for (int j = w - 1; j >= 0; j--) for (int i = w - 1; i >= 0; i--) Relax(j * w + i, i < w - 1 ? j * w + i + 1 : -1, j < w - 1 ? (j + 1) * w + i : -1);

            void Relax(int c, int a, int b)
            {
                if (_room[c] == 0) return;
                int least = Math.Min(a < 0 ? 0 : _room[a], b < 0 ? 0 : _room[b]) + 1;
                if (least < _room[c]) _room[c] = (byte)least;
            }
        }

        /// <summary>East, south, south-east and south-west.</summary>
        private static readonly (int X, int Z)[] Joins = { (1, 0), (0, 1), (1, 1), (-1, 1) };

        /// <summary>Somebody can walk straight from one cell to the next. A thin corner may stand between two open cells.</summary>
        private bool CanJoin(int c, int k)
        {
            int x = c % _width, z = c / _width, nx = x + Joins[k].X, nz = z + Joins[k].Z;
            if (_room[c] == 0 || nx < 0 || nx >= _width || nz >= _width || _room[nz * _width + nx] == 0) return false;
            // Well away from everything there is nothing to ask.
            return _room[c] >= Roomy || IsClear(new GroundPoint(XOf(x), ZOf(z)), new GroundPoint(XOf(nx), ZOf(nz)));
        }

        /// <summary>Whether two neighbouring cells are joined, for a step of -1, 0 or 1 each way.</summary>
        private bool IsJoined(int c, int dx, int dz)
        {
            if (dz < 0 || (dz == 0 && dx < 0)) { c += dz * _width + dx; dx = -dx; dz = -dz; }
            int k = dz == 0 ? 0 : dx == 0 ? 1 : dx > 0 ? 2 : 3;
            return (_joined[c] & (1 << k)) != 0;
        }

        private void Flood(int from)
        {
            if (from < 0 || _room[from] == 0) throw new ArgumentException("The town cannot be reached from here.");
            var open = new Stack<int>();
            open.Push(from); _reached[from] = true;
            while (open.Count > 0)
            {
                int c = open.Pop();
                Visit(c, -1, 0); Visit(c, 1, 0); Visit(c, 0, -1); Visit(c, 0, 1);
            }

            void Visit(int from, int dx, int dz)
            {
                int c = from + dz * _width + dx;
                if (c < 0 || c >= _room.Length || _reached[c] || !IsJoined(from, dx, dz)) return;
                _reached[c] = true;
                open.Push(c);
            }
        }

        /// <summary>Somebody can stand here, and can walk here from anywhere else in town.</summary>
        public bool IsOpen(double x, double z, int room = 1)
        {
            int c = CellAt(x, z);
            return c >= 0 && _reached[c] && _room[c] >= room;
        }

        /// <summary>The nearest open ground within a few metres, for places that were named by eye.</summary>
        public bool TryNearest(double x, double z, out GroundPoint found, double within = 4, int room = 2, Func<double, double, bool>? isTaken = null)
        {
            for (double r = 0; r <= within; r += Cell)
            {
                int n = r == 0 ? 1 : (int)Math.Ceiling(GameMath.Tau * r / Cell);
                for (int i = 0; i < n; i++)
                {
                    double a = i * GameMath.Tau / n, px = x + StableMath.Sin(a) * r, pz = z + StableMath.Cos(a) * r;
                    if (!IsOpen(px, pz, room) || (isTaken != null && isTaken(px, pz))) continue;
                    found = new GroundPoint(px, pz);
                    return true;
                }
            }
            found = default;
            return false;
        }

        /// <summary>
        /// Fills <paramref name="path"/> with a walk that keeps clear of walls where there is room, keeps to the right
        /// of the street, and cuts no corner. False when there is no way.
        /// </summary>
        /// <param name="minds">Goes round ground that was marked with <see cref="Mark"/>, if possible.</param>
        public bool TryFind(double x, double z, GroundPoint goal, List<GroundPoint> path, bool minds = false)
        {
            path.Clear();
            int start = Open(x, z), end = Open(goal.X, goal.Z);
            if (start < 0 || end < 0) return false;
            if (!Search(start, end, minds)) return false;
            _raw.Clear();
            for (int c = end; c != start; c = _from[c]) _raw.Add(new GroundPoint(XOf(c % _width), ZOf(c / _width)));
            _raw.Add(new GroundPoint(x, z));
            _raw.Reverse();
            _raw[_raw.Count - 1] = goal;
            Straighten(path);
            return true;
        }

        /// <summary>Forgets where people stood, before they are marked again.</summary>
        public void ClearMarks() => _mark++;

        /// <summary>Somebody stands here at present.</summary>
        public void Mark(double x, double z)
        {
            int c = CellAt(x, z);
            if (c < 0) return;
            for (int dz = -1; dz <= 1; dz++) for (int dx = -1; dx <= 1; dx++) { int n = c + dz * _width + dx; if (n >= 0 && n < _marked.Length) _marked[n] = _mark; }
        }

        private int Open(double x, double z)
        {
            int c = CellAt(x, z);
            if (c >= 0 && _reached[c]) return c;
            // Never the far side of a lamp post or a railing.
            var here = new GroundPoint(x, z);
            if (TryNearest(x, z, out GroundPoint near, 1.5, 1, (px, pz) => !IsClear(here, new GroundPoint(px, pz)))) return CellAt(near.X, near.Z);
            return TryNearest(x, z, out near, 2.5, 1) ? CellAt(near.X, near.Z) : -1;
        }

        private bool Search(int start, int end, bool minds)
        {
            _search++;
            _heap.Clear();
            _goalX = end % _width; _goalZ = end / _width;
            _cost[start] = 0; _seen[start] = _search; _estimate[start] = Left(start);
            Push(start);
            while (_heap.Count > 0)
            {
                int c = Pop();
                if (_closed[c] == _search) continue;
                _closed[c] = _search;
                if (c == end) return true;
                int x = c % _width, z = c / _width;
                for (int dz = -1; dz <= 1; dz++)
                {
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = x + dx, nz = z + dz;
                        if ((dx == 0 && dz == 0) || nx < 0 || nz < 0 || nx >= _width || nz >= _width) continue;
                        int n = nz * _width + nx;
                        if (_closed[n] == _search || !IsJoined(c, dx, dz)) continue;
                        bool diagonal = dx != 0 && dz != 0;
                        float step = (diagonal ? 1.414f : 1) * (_room[n] >= Roomy ? 1 : _room[n] == 2 ? 1.35f : 1.9f);
                        if (_littered[n]) step += 4;
                        if (minds && _marked[n] == _mark) step += 9;
                        float cost = _cost[c] + step;
                        if (_seen[n] == _search && cost >= _cost[n]) continue;
                        _seen[n] = _search; _cost[n] = cost; _from[n] = c; _estimate[n] = cost + Left(n);
                        Push(n);
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// A little more than the least distance left. The way found may be a few steps longer than the shortest, which
        /// nobody can see, and the search looks at a fifth of the ground.
        /// </summary>
        private float Left(int c)
        {
            int dx = Math.Abs(c % _width - _goalX), dz = Math.Abs(c / _width - _goalZ);
            return (Math.Max(dx, dz) + 0.414f * Math.Min(dx, dz)) * 1.25f;
        }

        /// <summary>Drops every corner that is not needed, then moves what is left to the right where the street is wide.</summary>
        private void Straighten(List<GroundPoint> path)
        {
            _plain.Clear();
            int at = 0;
            while (at < _raw.Count - 1)
            {
                int next = Math.Min(_raw.Count - 1, at + 1);
                for (int k = Math.Min(_raw.Count - 1, at + 44); k > next; k -= 3)
                    if (IsClean(_raw[at], _raw[k])) { next = k; break; }
                GroundPoint a = _raw[at], b = _raw[next];
                double dx = b.X - a.X, dz = b.Z - a.Z, length = StableMath.Hypot(dx, dz);
                // Points along the way as well, so that the whole of a long street is walked on its right.
                int parts = Math.Max(1, (int)(length / 4));
                for (int i = 1; i <= parts; i++)
                {
                    double t = (double)i / parts, x = a.X + dx * t, z = a.Z + dz * t;
                    bool last = next == _raw.Count - 1 && i == parts;
                    if (!last && length > 1)
                    {
                        // Facing along (dx, dz), the right hand is at (-dz, dx).
                        double rx = x - dz / length * 0.8, rz = z + dx / length * 0.8;
                        if (IsOpen(rx, rz, Roomy)) { x = rx; z = rz; }
                    }
                    path.Add(new GroundPoint(x, z)); _plain.Add(new GroundPoint(a.X + dx * t, a.Z + dz * t));
                }
                at = next;
            }
            // The right of the street may lie behind a corner or a stall. There they keep to the middle.
            for (int i = path.Count - 1; i >= 0; i--) if (!IsClean(i > 0 ? path[i - 1] : _raw[0], path[i])) { path[i] = _plain[i]; if (i > 0) path[i - 1] = _plain[i - 1]; }
            for (int i = 0; i < path.Count; i++) if (!IsClean(i > 0 ? path[i - 1] : _raw[0], path[i])) { path[i] = _plain[i]; if (i > 0) path[i - 1] = _plain[i - 1]; }
        }

        /// <summary>A straight walk that touches nothing.</summary>
        public bool IsClear(GroundPoint a, GroundPoint b)
        {
            int n = (int)Math.Ceiling(a.DistanceTo(b.X, b.Z) / 0.25);
            for (int i = 1; i < Math.Max(2, n); i++) { double t = (double)i / Math.Max(2, n), x = a.X + (b.X - a.X) * t, z = a.Z + (b.Z - a.Z) * t; if (_solids.IsBlocked(x, z, Margin) || (_shunned != null && IsIndoors(_shunned, x, z, true))) return false; }
            return true;
        }

        private void Push(int c)
        {
            _heap.Add(c);
            for (int i = _heap.Count - 1; i > 0;)
            {
                int up = (i - 1) >> 1;
                if (_estimate[_heap[up]] <= _estimate[_heap[i]]) break;
                Swap(i, up);
                i = up;
            }
        }

        private int Pop()
        {
            int top = _heap[0], last = _heap.Count - 1;
            _heap[0] = _heap[last];
            _heap.RemoveAt(last);
            for (int i = 0; ;)
            {
                int k = i * 2 + 1;
                if (k >= _heap.Count) break;
                if (k + 1 < _heap.Count && _estimate[_heap[k + 1]] < _estimate[_heap[k]]) k++;
                if (_estimate[_heap[i]] <= _estimate[_heap[k]]) break;
                Swap(i, k);
                i = k;
            }
            return top;
        }

        private void Swap(int a, int b) { int t = _heap[a]; _heap[a] = _heap[b]; _heap[b] = t; }
    }
}
