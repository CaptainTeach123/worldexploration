#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>
    /// A house with a door that opens. Its number is its place in <see cref="TownPlan.Houses"/>, by which the
    /// server speaks of its shutters, its windows and its smoke.
    /// </summary>
    public sealed class HouseDoor
    {
        internal HouseDoor(int number, Placement house)
        {
            Number = number; House = house; Along = AlongFront(house); Yaw = house.Yaw;
            double front = house.Sizes["d"] / 2;
            Sill = GroundPoint.FromLocal(house.X, house.Z, house.Yaw, Along, front);
            Step = GroundPoint.FromLocal(house.X, house.Z, house.Yaw, Along, front + Outside);
            Hall = GroundPoint.FromLocal(house.X, house.Z, house.Yaw, Along, front - Inside);
        }

        /// <summary>
        /// Whoever comes out stands this far before the wall, and whoever goes in is gone this far behind it. The camera
        /// looks down so steeply that the lintel hides them there, even when the door stands open on a lit room.
        /// </summary>
        public const double Outside = 1.15, Inside = 2.4;

        public int Number { get; }
        public Placement House { get; }
        /// <summary>Metres from the middle of the front to the middle of the door, towards the local +X of the house.</summary>
        public double Along { get; }
        /// <summary>The way that the door faces.</summary>
        public double Yaw { get; }
        /// <summary>The threshold, the ground before it, and the place behind it where nobody can be seen any more.</summary>
        public GroundPoint Sill { get; }
        public GroundPoint Step { get; }
        public GroundPoint Hall { get; }
        /// <summary>Somebody can walk up to it. Every other house keeps its door shut.</summary>
        internal bool IsUsable { get; set; }

        /// <summary>
        /// Where the door is, from the same random numbers as the mesh: see buildHouse in apps/client/src/kit/house.ts.
        /// A test compares this with the exported meshes, so a change there cannot go unnoticed.
        /// </summary>
        internal static double AlongFront(Placement house)
        {
            double w = house.Sizes["w"];
            if (w <= 6.5) return -w / 2 + 1.5;
            var r = new Rng(unchecked((uint)house.Seed));
            // Tone, wash and roof; whether it is a shop, unless its sign says so; paint; four for the stone; its shade.
            int before = string.IsNullOrEmpty(house.Tag) ? 10 : 9;
            for (int i = 0; i < before; i++) r.Next();
            return r.Range(-1, 1) * (w / 2 - 2.3);
        }
    }
}
