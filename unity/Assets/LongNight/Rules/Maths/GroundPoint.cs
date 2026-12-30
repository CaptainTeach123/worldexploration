#nullable enable
namespace LongNight.Rules
{
    /// <summary>A position on the map, in metres. North is -Z.</summary>
    public readonly struct GroundPoint
    {
        public readonly double X, Z;

        public GroundPoint(double x, double z) { X = x; Z = z; }

        public double DistanceTo(double x, double z) => GameMath.Distance(X, Z, x, z);
        public double DistanceTo(GroundPoint other) => GameMath.Distance(X, Z, other.X, other.Z);

        /// <summary>Moves a local offset into the world. Local +Z is the front of every object.</summary>
        public static GroundPoint FromLocal(double originX, double originZ, double yaw, double localX, double localZ)
        {
            double s = StableMath.Sin(yaw), c = StableMath.Cos(yaw);
            return new GroundPoint(originX + localX * c + localZ * s, originZ - localX * s + localZ * c);
        }

        public override string ToString() => $"({X:0.##}, {Z:0.##})";
    }
}
