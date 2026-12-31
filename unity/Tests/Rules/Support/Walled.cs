using System;
using System.Collections.Generic;

namespace LongNight.Rules.Tests
{
    /// <summary>The real ground with one more wall and one more pond on it, wherever a test wants them.</summary>
    internal sealed class Walled : IPhysics
    {
        private readonly IPhysics _real;
        public Walled(WorldMap map) => _real = new PlainPhysics(map);

        /// <summary>Two corners on the ground: the lesser and the greater. The wall is three metres high, and the pond only stops feet.</summary>
        public (double X0, double Z0, double X1, double Z1)? Wall, Pond;

        private static bool Meets((double X0, double Z0, double X1, double Z1)? box, double x, double z, double r) =>
            box is (double x0, double z0, double x1, double z1) && x > x0 - r && x < x1 + r && z > z0 - r && z < z1 + r;

        public bool IsBlocked(double x, double z, double radius) => _real.IsBlocked(x, z, radius) || Meets(Wall, x, z, radius) || Meets(Pond, x, z, radius);
        public bool IsWalled(double x, double z, double radius) => _real.IsWalled(x, z, radius) || Meets(Wall, x, z, radius);

        public bool MoveCapsule(ref double x, ref double y, ref double z, double dx, double dy, double dz)
        {
            double x0 = x, z0 = z;
            bool grounded = _real.MoveCapsule(ref x, ref y, ref z, dx, dy, dz);
            if (Meets(Wall, x, z, Moving.Radius)) { x = x0; z = z0; }
            return grounded;
        }

        public double Raycast(double x, double y, double z, double dx, double dy, double dz, double max)
        {
            double real = _real.Raycast(x, y, z, dx, dy, dz, max);
            for (double d = 0; d < real; d += 0.02) if (Meets(Wall, x + dx * d, z + dz * d, 0)) return d;
            return real;
        }

        public double GroundHeight(double x, double z) => _real.GroundHeight(x, z);
        public void Focus(IReadOnlyList<GroundPoint> players, int budget) => _real.Focus(players, budget);
        public void SetGate(bool open) => _real.SetGate(open);
        public void SetShops(int open) => _real.SetShops(open);
    }
}
