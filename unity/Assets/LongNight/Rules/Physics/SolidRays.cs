#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>Casts rays against the ground and everything solid.</summary>
    internal sealed class SolidRays
    {
        /// <summary>Distance between looks at the index. Must stay below <see cref="SolidIndex.Margin"/>.</summary>
        private const double Look = 2;
        private const double GroundStep = 0.5;

        private readonly GroundLattice _ground;
        private readonly SolidIndex _index;
        private readonly Solid _gate;
        private readonly ShopDoors _doors;

        public SolidRays(GroundLattice ground, SolidIndex index, Solid gate, ShopDoors doors) { _ground = ground; _index = index; _gate = gate; _doors = doors; }

        public bool GateShut { get; set; }

        public double Cast(double x, double y, double z, double dx, double dy, double dz, double max)
        {
            double best = HitGround(x, y, z, dx, dy, dz, max);
            if (GateShut) best = Math.Min(best, Hit(_gate, x, y, z, dx, dy, dz));
            for (int i = 0; i < _doors.Count; i++)
            {
                if (!_doors.IsNear(i, x, z, dx, dz, best)) continue;
                if (_doors.IsShut(i)) { best = Math.Min(best, Hit(_doors[i], x, y, z, dx, dy, dz)); continue; }
                for (int side = 0; side < 2; side++) best = Math.Min(best, Hit(_doors.Leaf(i, side), x, y, z, dx, dy, dz));
            }
            double flat = Math.Sqrt(dx * dx + dz * dz), stride = flat < 1e-9 ? double.PositiveInfinity : Look / flat;
            SolidIndex.Cell? last = null;
            for (double t = 0; t <= best; t += stride)
            {
                SolidIndex.Cell cell = _index.Near(x + dx * t, z + dz * t);
                if (cell != last)
                {
                    foreach (ref readonly Solid s in cell.Walls.AsSpan()) best = Math.Min(best, Hit(s, x, y, z, dx, dy, dz));
                    foreach (ref readonly Solid s in cell.Floors.AsSpan()) best = Math.Min(best, Hit(s, x, y, z, dx, dy, dz));
                    last = cell;
                }
                if (double.IsInfinity(stride)) break;
            }
            return best;
        }

        private double HitGround(double x, double y, double z, double dx, double dy, double dz, double max)
        {
            if (y <= _ground.Height(x, z)) return 0;
            if (Math.Abs(dx) + Math.Abs(dz) < 1e-9) return dy < 0 ? Math.Min(max, (y - _ground.Height(x, z)) / -dy) : max;
            for (double from = 0; from < max; from += GroundStep)
            {
                double to = Math.Min(max, from + GroundStep);
                if (y + dy * to > _ground.Height(x + dx * to, z + dz * to)) continue;
                for (int i = 0; i < 24; i++)
                {
                    double middle = (from + to) / 2;
                    if (y + dy * middle > _ground.Height(x + dx * middle, z + dz * middle)) from = middle; else to = middle;
                }
                return to;
            }
            return max;
        }

        /// <summary>Distance to a solid, 0 when the ray starts inside it, or infinity.</summary>
        private static double Hit(in Solid s, double x, double y, double z, double dx, double dy, double dz)
        {
            double enter = 0, leave = double.PositiveInfinity;
            if (!Slab(y - s.Y, dy, s.HalfY, ref enter, ref leave)) return double.PositiveInfinity;
            double ox = x - s.X, oz = z - s.Z;
            if (s.Shape == SolidShape.Box)
            {
                s.ToLocal(ox, oz, out double lx, out double lz);
                s.ToLocal(dx, dz, out double ldx, out double ldz);
                return Slab(lx, ldx, s.HalfX, ref enter, ref leave) && Slab(lz, ldz, s.HalfZ, ref enter, ref leave) ? enter : double.PositiveInfinity;
            }
            double a = dx * dx + dz * dz, b = ox * dx + oz * dz, c = ox * ox + oz * oz - s.Radius * s.Radius;
            if (a < 1e-12) return c <= 0 ? enter : double.PositiveInfinity;
            double root = b * b - a * c;
            if (root < 0) return double.PositiveInfinity;
            root = Math.Sqrt(root);
            enter = Math.Max(enter, (-b - root) / a);
            leave = Math.Min(leave, (-b + root) / a);
            return enter <= leave ? enter : double.PositiveInfinity;
        }

        /// <summary>Narrows the part of a ray that lies between two parallel faces. False when nothing is left.</summary>
        private static bool Slab(double origin, double direction, double half, ref double enter, ref double leave)
        {
            if (Math.Abs(direction) < 1e-12) return Math.Abs(origin) <= half;
            double a = (-half - origin) / direction, b = (half - origin) / direction;
            enter = Math.Max(enter, Math.Min(a, b));
            leave = Math.Min(leave, Math.Max(a, b));
            return enter <= leave;
        }
    }
}
