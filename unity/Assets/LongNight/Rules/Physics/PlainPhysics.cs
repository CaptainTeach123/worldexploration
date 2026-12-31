#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// Physics in plain C#, from the map alone. Everything solid in the game stands upright, so a capsule only has
    /// to be pushed out of flat shapes and set down on what is below it.
    /// </summary>
    public sealed class PlainPhysics : IPhysics
    {
        private const double PrepareRadius = 110;

        private readonly SolidIndex _index;
        private readonly ChunkStreamer _streamer;
        private readonly ShopDoors _doors;
        private readonly CapsuleMover _mover;
        private readonly SolidRays _rays;

        public PlainPhysics(WorldMap map)
        {
            _index = new SolidIndex(map);
            Ground = new GroundLattice(map);
            _streamer = new ChunkStreamer(PrepareRadius, Ground.Load, Ground.Unload);
            _doors = new ShopDoors(map);
            _mover = new CapsuleMover(Ground, _index, map.Gate, _doors);
            _rays = new SolidRays(Ground, _index, map.Gate, _doors);
        }

        public GroundLattice Ground { get; }

        public bool MoveCapsule(ref double x, ref double y, ref double z, double dx, double dy, double dz) => _mover.Move(ref x, ref y, ref z, dx, dy, dz);
        public double GroundHeight(double x, double z) => _index.GroundHeight(x, z);
        public double Raycast(double x, double y, double z, double dx, double dy, double dz, double max) => _rays.Cast(x, y, z, dx, dy, dz, max);
        public bool IsBlocked(double x, double z, double radius) => _index.IsBlocked(x, z, radius) || _doors.IsBlocked(x, z, radius);
        public bool IsWalled(double x, double z, double radius) => _index.IsWalled(x, z, radius) || _doors.IsBlocked(x, z, radius);
        public void Focus(IReadOnlyList<GroundPoint> players, int budget = int.MaxValue) => _streamer.Update(players, budget);
        public void SetGate(bool open) { _mover.GateShut = !open; _rays.GateShut = !open; }
        public void SetShops(int open) => _doors.Open = open;
    }
}
