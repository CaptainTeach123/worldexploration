#nullable enable
using System;

namespace LongNight.Rules
{
    public enum SolidShape { Box, Cylinder }

    /// <summary>An upright box or cylinder that nobody can walk through. The position is its centre.</summary>
    public readonly struct Solid
    {
        public readonly SolidShape Shape;
        public readonly double X, Y, Z;
        /// <summary>Half sizes. For a cylinder, <see cref="HalfX"/> and <see cref="HalfZ"/> are the radius.</summary>
        public readonly double HalfX, HalfY, HalfZ;
        public readonly double Yaw;
        private readonly double _sin, _cos;

        private Solid(SolidShape shape, double x, double y, double z, double halfX, double halfY, double halfZ, double yaw)
        {
            Shape = shape; X = x; Y = y; Z = z; HalfX = halfX; HalfY = halfY; HalfZ = halfZ; Yaw = yaw;
            _sin = StableMath.Sin(yaw); _cos = StableMath.Cos(yaw);
        }

        public static Solid Box(double x, double y, double z, double halfX, double halfY, double halfZ, double yaw) =>
            new Solid(SolidShape.Box, x, y, z, halfX, halfY, halfZ, yaw);

        public static Solid Cylinder(double x, double y, double z, double radius, double halfHeight) =>
            new Solid(SolidShape.Cylinder, x, y, z, radius, halfHeight, radius, 0);

        public double Radius => HalfX;
        public double Top => Y + HalfY;
        public double Bottom => Y - HalfY;
        /// <summary>Furthest that any part lies from the centre, seen from above.</summary>
        public double Extent => Shape == SolidShape.Cylinder ? Radius : StableMath.Hypot(HalfX, HalfZ);
        /// <summary>A long, thin deck, such as a bridge: something to walk on rather than into.</summary>
        public bool IsFloor => Shape == SolidShape.Box && HalfY < 0.4 && HalfZ > 10;

        /// <summary>World to local offsets, seen from above.</summary>
        internal void ToLocal(double dx, double dz, out double localX, out double localZ)
        {
            localX = dx * _cos - dz * _sin;
            localZ = dx * _sin + dz * _cos;
        }

        /// <summary>Local to world offsets, seen from above.</summary>
        internal void ToWorld(double localX, double localZ, out double dx, out double dz)
        {
            dx = localX * _cos + localZ * _sin;
            dz = -localX * _sin + localZ * _cos;
        }

        /// <summary>True when a disc of this radius touches the shape, seen from above. Box corners are not rounded.</summary>
        internal bool Overlaps(double x, double z, double radius)
        {
            double dx = x - X, dz = z - Z;
            if (Shape == SolidShape.Cylinder) return dx * dx + dz * dz < (Radius + radius) * (Radius + radius);
            ToLocal(dx, dz, out double lx, out double lz);
            return Math.Abs(lx) < HalfX + radius && Math.Abs(lz) < HalfZ + radius;
        }
    }
}
