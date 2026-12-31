#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// Everything the rules ask of physics. <see cref="PlainPhysics"/> answers without an engine, for tests, a
    /// dedicated server and prediction. An implementation on Unity's own physics can take its place, but the server
    /// and every client must use the same one, or prediction will disagree with the server.
    /// All positions are in the space of the rules. See <see cref="UnitySpace"/>.
    /// </summary>
    public interface IPhysics
    {
        /// <summary>
        /// Moves an upright capsule of <see cref="Moving.Radius"/> and <see cref="Moving.Height"/> whose feet are at
        /// (x, y, z), sliding along what it meets. Returns whether it ends on the ground.
        /// </summary>
        bool MoveCapsule(ref double x, ref double y, ref double z, double dx, double dy, double dz);

        /// <summary>Height of the ground or of the bridge.</summary>
        double GroundHeight(double x, double z);

        /// <summary>Distance to the first static thing along a unit direction, or <paramref name="max"/>.</summary>
        double Raycast(double x, double y, double z, double dx, double dy, double dz, double max);

        /// <summary>
        /// True when a disc of this radius touches a wall, a trunk or the river, seen from above. Ignores the gate.
        /// This is what creatures, townsfolk and quarrels use.
        /// </summary>
        bool IsBlocked(double x, double z, double radius);

        /// <summary>The same without the river, for whoever can wade.</summary>
        bool IsWalled(double x, double z, double radius);

        /// <summary>
        /// Prepares the ground around players. At most <paramref name="budget"/> chunks are made in one call, the nearest first.
        /// </summary>
        void Focus(IReadOnlyList<GroundPoint> players, int budget = int.MaxValue);

        void SetGate(bool open);

        /// <summary>
        /// Which shops are open, one bit for each <see cref="ShopId"/>. The door of a shut one stops whoever is outside, and lets
        /// out whoever is inside. Until this is called every door stands open.
        /// </summary>
        void SetShops(int open);
    }

    public static class PhysicsExtensions
    {
        /// <summary>Line of sight past trunks and walls, at a coarse step.</summary>
        public static bool HasClearLine(this IPhysics physics, double ax, double az, double bx, double bz)
        {
            int n = (int)System.Math.Ceiling(GameMath.Distance(bx, bz, ax, az) / 1.2);
            for (int i = 1; i < n; i++) if (physics.IsBlocked(ax + (bx - ax) * i / n, az + (bz - az) * i / n, 0)) return false;
            return true;
        }

        /// <summary>Whether nothing solid stands between two places, however thin and however near. Water is no wall.</summary>
        public static bool HasClearReach(this IPhysics physics, double ax, double az, double bx, double bz)
        {
            int n = (int)System.Math.Ceiling(GameMath.Distance(bx, bz, ax, az) / 0.15);
            for (int i = 1; i < n; i++) if (physics.IsWalled(ax + (bx - ax) * i / n, az + (bz - az) * i / n, 0)) return false;
            return true;
        }

        /// <summary>A straight way wide enough for a person.</summary>
        public static bool IsOpenWay(this IPhysics physics, double ax, double az, double bx, double bz)
        {
            int n = (int)System.Math.Ceiling(GameMath.Distance(ax, az, bx, bz) / 0.45);
            for (int i = 1; i <= n; i++) if (physics.IsBlocked(ax + (bx - ax) * i / n, az + (bz - az) * i / n, 0.42)) return false;
            return true;
        }
    }
}
