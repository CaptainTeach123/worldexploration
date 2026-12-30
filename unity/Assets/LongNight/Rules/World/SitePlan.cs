#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// The objects and lights of one area while it is being laid out. Each object takes one random number for its
    /// seed when it is placed, so the order of the plan matters: a change in the middle changes what follows.
    /// </summary>
    internal sealed class SitePlan
    {
        private readonly double _originX, _originZ;
        private readonly Func<double, double, double> _ground;

        public SitePlan(uint seed, double originX, double originZ, Func<double, double, double> ground)
        {
            Random = new Rng(seed); _originX = originX; _originZ = originZ; _ground = ground;
        }

        public Rng Random { get; }
        public List<Placement> Placements { get; } = new List<Placement>();
        public List<LightSpot> Lights { get; } = new List<LightSpot>();

        public void Put(string kind, double x, double z, double yaw = 0, Sizes? sizes = null, string? tag = null, double scale = 1)
        {
            double wx = _originX + x, wz = _originZ + z;
            Placements.Add(new Placement(kind, wx, _ground(wx, wz), wz, yaw, scale, (int)Math.Floor(Random.Next() * 1e9), sizes, tag));
        }

        public void Put(string kind, GroundPoint at, double yaw = 0, Sizes? sizes = null, double scale = 1) => Put(kind, at.X, at.Z, yaw, sizes, null, scale);

        /// <summary>A street lamp and its light.</summary>
        public void Lamp(double x, double z)
        {
            Put("lamp", x, z);
            Lights.Add(LightSpot.Lamp(_originX + x, _ground(_originX + x, _originZ + z) + 3.75, _originZ + z));
        }
    }
}
