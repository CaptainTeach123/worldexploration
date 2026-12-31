using System;
using System.Collections.Generic;

namespace LongNight.Rules.Tests
{
    /// <summary>
    /// Physics simple enough to be exactly equal in both languages: a disc that follows the ground. The same as
    /// flatMove in tools/unity/record/runs.ts, and used only to replay those runs.
    /// </summary>
    internal sealed class FlatPhysics : IPhysics
    {
        private readonly SolidIndex _index;

        public FlatPhysics(WorldMap map) => _index = new SolidIndex(map);

        public bool MoveCapsule(ref double x, ref double y, ref double z, double dx, double dy, double dz)
        {
            double nx = x + dx, nz = z + dz;
            if (!IsBlocked(nx, nz, 0.34)) { x = nx; z = nz; }
            else if (!IsBlocked(nx, z, 0.34)) x = nx;
            else if (!IsBlocked(x, nz, 0.34)) z = nz;
            double ground = GroundHeight(x, z), ny = y + dy;
            if (dy <= 0 && ny - ground < 0.35) { y = ground; return true; }
            y = Math.Max(ground, ny);
            return false;
        }

        public double GroundHeight(double x, double z) => _index.GroundHeight(x, z);
        public bool IsBlocked(double x, double z, double radius) => _index.IsBlocked(x, z, radius);
        public bool IsWalled(double x, double z, double radius) => _index.IsWalled(x, z, radius);
        public double Raycast(double x, double y, double z, double dx, double dy, double dz, double max) => throw new NotSupportedException();
        public void Focus(IReadOnlyList<GroundPoint> players, int budget) { }
        public void SetGate(bool open) { }
        public void SetShops(int open) { }
    }
}
