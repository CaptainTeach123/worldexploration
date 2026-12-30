#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>A way that was found, and how far somebody has come along it. Following it costs nothing worth measuring.</summary>
    public sealed class Route
    {
        private readonly GroundPoint[] _points;
        /// <summary>Metres from each point to the end.</summary>
        private readonly double[] _left;
        private int _at;
        private double _share;
        private readonly (int From, int To)[] _rough;

        /// <param name="rough">From <see cref="Ways.Rough"/>.</param>
        public Route(Goal goal, List<GroundPoint> points, IReadOnlyList<(int From, int To)>? rough = null)
        {
            _rough = new (int, int)[rough?.Count ?? 0];
            for (int i = 0; i < _rough.Length; i++) _rough[i] = rough![i];
            if (points.Count == 0) throw new ArgumentException("A way has at least one end.");
            Goal = goal; _points = points.ToArray(); _left = new double[_points.Length];
            for (int i = _points.Length - 2; i >= 0; i--) _left[i] = _left[i + 1] + _points[i].DistanceTo(_points[i + 1]);
        }

        public Goal Goal { get; }
        public IReadOnlyList<GroundPoint> Points => _points;
        public GroundPoint End => _points[_points.Length - 1];
        /// <summary>Metres still to go, on foot.</summary>
        public double Left => _at + 1 < _points.Length ? GameMath.Lerp(_left[_at], _left[_at + 1], _share) : 0;
        public double Length => _left[0];
        /// <summary>How far the walker has strayed from it.</summary>
        public double Off { get; private set; }

        /// <summary>Metres to the end of the stretch that is only a direction, or infinite where the walker is on a real way.</summary>
        public double RoughLeft
        {
            get
            {
                for (int i = 0; i < _rough.Length; i++) if (_at >= _rough[i].From && _at < _rough[i].To) return Left - _left[_rough[i].To];
                return double.PositiveInfinity;
            }
        }

        /// <summary>Tells it where the walker is. Only the stretch near the last place is looked at, so that a loop is not cut short.</summary>
        public void Follow(double x, double z)
        {
            double best = double.PositiveInfinity;
            int from = Math.Max(0, _at - 2), to = Math.Min(_points.Length - 1, _at + 12), at = _at;
            double share = _share;
            for (int i = from; i < to; i++)
            {
                GroundPoint a = _points[i], b = _points[i + 1];
                double dx = b.X - a.X, dz = b.Z - a.Z, length = dx * dx + dz * dz;
                double t = length < 1e-9 ? 0 : GameMath.Clamp(((x - a.X) * dx + (z - a.Z) * dz) / length);
                double d = GameMath.Distance(a.X + dx * t, a.Z + dz * t, x, z);
                if (d < best - 1e-6) { best = d; at = i; share = t; }
            }
            if (_points.Length == 1) best = _points[0].DistanceTo(x, z);
            _at = at; _share = share; Off = best;
        }

        /// <summary>The place on the way that lies so many metres further on.</summary>
        public GroundPoint Ahead(double metres) => At(Math.Max(0, Left - metres));

        /// <summary>The place that lies so many metres before the end.</summary>
        public GroundPoint At(double left)
        {
            if (left <= 0) return End;
            if (left >= _left[0]) return _points[0];
            int lo = 0, hi = _points.Length - 1;
            while (hi - lo > 1) { int middle = (lo + hi) >> 1; if (_left[middle] >= left) lo = middle; else hi = middle; }
            double span = _left[lo] - _left[hi], t = span <= 0 ? 0 : (_left[lo] - left) / span;
            return new GroundPoint(GameMath.Lerp(_points[lo].X, _points[hi].X, t), GameMath.Lerp(_points[lo].Z, _points[hi].Z, t));
        }
    }
}
