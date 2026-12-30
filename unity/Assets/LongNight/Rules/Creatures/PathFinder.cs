#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// Finds a way around obstacles on a small grid centred on the walker (A*). Keeps its working memory between
    /// searches, so one instance must not be shared between threads.
    /// </summary>
    public sealed class PathFinder
    {
        /// <summary>The grid reaches this many cells to each side.</summary>
        private const int Reach = 40;
        private const int Width = Reach * 2 + 1;
        private const double Cell = 1.5;
        private const int MostNodes = 2600;

        private readonly float[] _cost = new float[Width * Width], _estimate = new float[Width * Width];
        private readonly int[] _from = new int[Width * Width];
        private readonly bool[] _closed = new bool[Width * Width];
        /// <summary>What is known of each cell in this search. Asking is dear, and each cell comes up from all sides.</summary>
        private readonly Footing[] _footing = new Footing[Width * Width];
        private readonly List<int> _heap = new List<int>();
        private int _goalX, _goalZ;

        private enum Footing : byte { Unknown, Open, Blocked }

        /// <summary>
        /// Fills <paramref name="path"/> with points from the start to the goal, or to the nearest place that can be
        /// reached. Leaves it empty when there is no way to get any closer.
        /// </summary>
        public void Find(double startX, double startZ, double goalX, double goalZ, Func<double, double, bool> isBlocked, List<GroundPoint> path)
        {
            path.Clear();
            double originX = startX - Reach * Cell, originZ = startZ - Reach * Cell;
            _goalX = ToCell((goalX - originX) / Cell); _goalZ = ToCell((goalZ - originZ) / Cell);
            for (int i = 0; i < _cost.Length; i++) { _cost[i] = float.PositiveInfinity; _closed[i] = false; _footing[i] = Footing.Unknown; }
            _heap.Clear();

            int start = Reach * Width + Reach, goal = _goalZ * Width + _goalX, best = start;
            double bestLeft = Left(start);
            _cost[start] = 0; _estimate[start] = (float)bestLeft;
            Push(start);
            for (int n = 0; _heap.Count > 0 && n < MostNodes; n++)
            {
                int i = Pop();
                if (_closed[i]) continue;
                _closed[i] = true;
                if (Left(i) < bestLeft) { bestLeft = Left(i); best = i; }
                if (i == goal) { best = i; break; }
                int x = i % Width, z = i / Width;
                for (int dx = -1; dx <= 1; dx++)
                {
                    for (int dz = -1; dz <= 1; dz++)
                    {
                        int nx = x + dx, nz = z + dz;
                        if ((dx == 0 && dz == 0) || nx < 0 || nz < 0 || nx >= Width || nz >= Width) continue;
                        int j = nz * Width + nx;
                        if (_closed[j] || IsBlocked(nx, nz)) continue;
                        bool diagonal = dx != 0 && dz != 0;
                        // Do not cut corners through obstacles.
                        if (diagonal && (IsBlocked(nx, z) || IsBlocked(x, nz))) continue;
                        double cost = _cost[i] + (diagonal ? 1.414 : 1);
                        if (!(cost < _cost[j])) continue;
                        _cost[j] = (float)cost; _from[j] = i; _estimate[j] = (float)(cost + Left(j));
                        Push(j);
                    }
                }
            }
            for (int i = best; i != start; i = _from[i]) path.Add(new GroundPoint(originX + i % Width * Cell, originZ + i / Width * Cell));
            path.Reverse();

            bool IsBlocked(int x, int z)
            {
                ref Footing known = ref _footing[z * Width + x];
                if (known == Footing.Unknown) known = isBlocked(originX + x * Cell, originZ + z * Cell) ? Footing.Blocked : Footing.Open;
                return known == Footing.Blocked;
            }
        }

        /// <summary>Least distance left from a cell to the goal.</summary>
        private double Left(int i)
        {
            int dx = Math.Abs(i % Width - _goalX), dz = Math.Abs(i / Width - _goalZ);
            return Math.Max(dx, dz) + 0.414 * Math.Min(dx, dz);
        }

        private static int ToCell(double v) => (int)Math.Max(0, Math.Min(Width - 1, GameMath.RoundHalfUp(v)));

        private void Push(int i)
        {
            _heap.Add(i);
            int child = _heap.Count - 1;
            while (child > 0)
            {
                int parent = (child - 1) >> 1;
                if (_estimate[_heap[parent]] <= _estimate[_heap[child]]) break;
                Swap(parent, child);
                child = parent;
            }
        }

        private int Pop()
        {
            int top = _heap[0], last = _heap[_heap.Count - 1];
            _heap.RemoveAt(_heap.Count - 1);
            if (_heap.Count == 0) return top;
            _heap[0] = last;
            for (int parent = 0; ;)
            {
                int child = parent * 2 + 1;
                if (child >= _heap.Count) break;
                if (child + 1 < _heap.Count && _estimate[_heap[child + 1]] < _estimate[_heap[child]]) child++;
                if (_estimate[_heap[parent]] <= _estimate[_heap[child]]) break;
                Swap(parent, child);
                parent = child;
            }
            return top;
        }

        private void Swap(int a, int b) { int t = _heap[a]; _heap[a] = _heap[b]; _heap[b] = t; }
    }
}
