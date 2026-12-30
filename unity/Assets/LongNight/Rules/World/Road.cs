#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>The nearest point of the road to somewhere.</summary>
    public readonly struct RoadHit
    {
        /// <summary>Distance to the road, and distance along it.</summary>
        public readonly double Distance, Along;
        public readonly double X, Z;

        internal RoadHit(double distance, double along, double x, double z) { Distance = distance; Along = along; X = x; Z = z; }
    }

    /// <summary>A place on the road and the direction of travel there.</summary>
    public readonly struct RoadPoint
    {
        public readonly double X, Z, DirectionX, DirectionZ;

        internal RoadPoint(double x, double z, double directionX, double directionZ) { X = x; Z = z; DirectionX = directionX; DirectionZ = directionZ; }
    }

    /// <summary>A place beside the road, with a yaw that faces it.</summary>
    public readonly struct Wayside
    {
        public readonly double X, Z, Yaw;

        internal Wayside(double x, double z, double yaw) { X = x; Z = z; Yaw = yaw; }

        /// <summary>A point given as an offset in this place's own directions.</summary>
        internal GroundPoint Local(double x, double z) => GroundPoint.FromLocal(X, Z, Yaw, x, z);
    }

    /// <summary>The Abbey Road, from the middle of the city through the north gate to the abbey. Measured in metres along its length.</summary>
    public sealed class Road
    {
        /// <summary>Nothing further from the road than this is found by <see cref="TryNearest"/>.</summary>
        public const double Reach = 72;
        private const double Cell = 48;
        private const double Spacing = 4;

        private static readonly double[,] Control =
        {
            { 0, -60 }, { 0, -118 }, { 0, -190 }, { -70, -330 }, { -230, -460 }, { -300, -640 }, { -190, -800 }, { 20, -880 }, { 230, -960 },
            { 330, -1130 }, { 240, -1300 }, { 40, -1370 }, { -170, -1440 }, { -290, -1600 }, { -210, -1780 }, { -30, -1870 }, { 40, -2010 },
            { 50, -2150 }, { 70, -2290 }, { 220, -2400 }, { 370, -2540 }, { 350, -2730 }, { 170, -2820 }, { -40, -2880 }, { -240, -2970 },
            { -330, -3150 }, { -230, -3320 }, { -20, -3390 }, { 190, -3470 }, { 300, -3640 }, { 210, -3820 }, { 10, -3900 }, { -160, -4010 },
            { -190, -4190 }, { -60, -4320 }, { 110, -4400 }, { 170, -4540 }, { 80, -4650 }, { 42, -4710 }, { 40, -4760 },
        };

        private readonly Node[] _nodes;
        private readonly Dictionary<long, List<int>> _grid = new Dictionary<long, List<int>>();

        internal Road()
        {
            _nodes = Trace();
            Length = _nodes[_nodes.Length - 1].Along;
            for (int i = 0; i < _nodes.Length - 1; i++) File(i);
        }

        public double Length { get; }

        /// <summary>The points of the road, for finding where it crosses something.</summary>
        internal ReadOnlySpan<Node> Nodes => _nodes;

        internal readonly struct Node
        {
            public readonly double X, Z, Along;
            public Node(double x, double z, double along) { X = x; Z = z; Along = along; }
        }

        /// <summary>Finds the nearest point of the road. False when it is further than <see cref="Reach"/>.</summary>
        public bool TryNearest(double x, double z, out RoadHit hit)
        {
            hit = default;
            if (!_grid.TryGetValue(CellKey((int)Math.Floor(x / Cell), (int)Math.Floor(z / Cell)), out List<int>? near)) return false;
            double best = double.PositiveInfinity, along = 0, bestX = 0, bestZ = 0;
            for (int k = 0; k < near.Count; k++)
            {
                Node a = _nodes[near[k]], b = _nodes[near[k] + 1];
                double dx = b.X - a.X, dz = b.Z - a.Z;
                double t = GameMath.Clamp(((x - a.X) * dx + (z - a.Z) * dz) / (dx * dx + dz * dz));
                double px = a.X + dx * t, pz = a.Z + dz * t, d = (x - px) * (x - px) + (z - pz) * (z - pz);
                if (d < best) { best = d; along = GameMath.Lerp(a.Along, b.Along, t); bestX = px; bestZ = pz; }
            }
            double distance = Math.Sqrt(best);
            if (!(distance <= Reach)) return false;
            hit = new RoadHit(distance, along, bestX, bestZ);
            return true;
        }

        public RoadPoint At(double along)
        {
            along = GameMath.Clamp(along, 0, Length);
            int lo = 0, hi = _nodes.Length - 1;
            while (hi - lo > 1)
            {
                int middle = (lo + hi) >> 1;
                if (_nodes[middle].Along <= along) lo = middle; else hi = middle;
            }
            Node a = _nodes[lo], b = _nodes[hi];
            double length = b.Along - a.Along;
            if (length == 0) length = 1;
            double t = (along - a.Along) / length;
            return new RoadPoint(GameMath.Lerp(a.X, b.X, t), GameMath.Lerp(a.Z, b.Z, t), (b.X - a.X) / length, (b.Z - a.Z) / length);
        }

        /// <summary>A place to one side of the road. A positive offset is to the right when travelling north.</summary>
        public Wayside Beside(double along, double offset)
        {
            RoadPoint p = At(along);
            double side = offset < 0 ? -1 : 1, distance = Math.Abs(offset);
            double nx = -p.DirectionZ * side, nz = p.DirectionX * side;
            return new Wayside(p.X + nx * distance, p.Z + nz * distance, GameMath.Heading(-nx, -nz));
        }

        /// <summary>A smooth curve through the control points.</summary>
        private static Node[] Trace()
        {
            var nodes = new List<Node>();
            int count = Control.GetLength(0);
            double along = 0;
            for (int i = 0; i < count - 1; i++)
            {
                int i0 = Math.Max(0, i - 1), i2 = i + 1, i3 = Math.Min(count - 1, i + 2);
                int n = Math.Max(2, (int)Math.Ceiling(StableMath.Hypot(Control[i2, 0] - Control[i, 0], Control[i2, 1] - Control[i, 1]) / Spacing));
                for (int k = i == 0 ? 0 : 1; k <= n; k++)
                {
                    double t = (double)k / n;
                    double x = Spline(Control[i0, 0], Control[i, 0], Control[i2, 0], Control[i3, 0], t);
                    double z = Spline(Control[i0, 1], Control[i, 1], Control[i2, 1], Control[i3, 1], t);
                    if (nodes.Count > 0) along += StableMath.Hypot(x - nodes[nodes.Count - 1].X, z - nodes[nodes.Count - 1].Z);
                    nodes.Add(new Node(x, z, along));
                }
            }
            return nodes.ToArray();
        }

        private static double Spline(double a, double b, double c, double d, double t)
        {
            double t2 = t * t, t3 = t2 * t;
            return 0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t2 + (3 * b - a - 3 * c + d) * t3);
        }

        /// <summary>Lists a segment in every grid cell that it might be nearest to.</summary>
        private void File(int segment)
        {
            Node a = _nodes[segment], b = _nodes[segment + 1];
            int x0 = (int)Math.Floor((Math.Min(a.X, b.X) - Reach) / Cell), x1 = (int)Math.Floor((Math.Max(a.X, b.X) + Reach) / Cell);
            int z0 = (int)Math.Floor((Math.Min(a.Z, b.Z) - Reach) / Cell), z1 = (int)Math.Floor((Math.Max(a.Z, b.Z) + Reach) / Cell);
            for (int x = x0; x <= x1; x++)
            {
                for (int z = z0; z <= z1; z++)
                {
                    long key = CellKey(x, z);
                    if (!_grid.TryGetValue(key, out List<int>? list)) _grid[key] = list = new List<int>();
                    list.Add(segment);
                }
            }
        }

        private static long CellKey(int x, int z) => ((long)x << 32) | (uint)z;
    }
}
