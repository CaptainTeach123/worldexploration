#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// Solids that follow the drawn shape of each object. The browser game has one box for all barrels, whether one stands
    /// there or three. In the Unity version nobody should walk through what he sees, or be stopped by what he does not see.
    /// Only the world that is played uses these. The world of the recordings keeps <see cref="Solids"/>.
    /// </summary>
    public static partial class Fitted
    {
        /// <summary>One upright solid that stands on the ground, before scale and turn.</summary>
        private readonly struct Part
        {
            public readonly bool IsRound;
            public readonly double X, Z, HalfX, HalfZ, Top;
            public Part(bool isRound, double x, double z, double halfX, double halfZ, double top) { IsRound = isRound; X = x; Z = z; HalfX = halfX; HalfZ = halfZ; Top = top; }
        }

        private readonly struct Fit
        {
            /// <summary>True when the parts are added to the usual solids, as pews are to a church.</summary>
            public readonly bool IsExtra;
            public readonly Part[] Parts;
            public Fit(bool isExtra, params Part[] parts) { IsExtra = isExtra; Parts = parts; }
        }

        private static Part Box(double x, double z, double halfX, double halfZ, double top) => new Part(false, x, z, halfX, halfZ, top);
        private static Part Round(double x, double z, double radius, double top) => new Part(true, x, z, radius, radius, top);

        /// <summary>What carries the bridge, below its deck. tools/unity/dressing/solids.ts holds the same numbers.</summary>
        private static void AddPiers(LocalSolids shape)
        {
            shape.Box(0, -3.6, -21, 3.6, 3.4, 1.7);
            shape.Box(0, -3.6, 21, 3.6, 3.4, 1.7);
            for (int side = -7; side <= 7; side += 14)
            {
                shape.Box(0, -3.6, side, 3.6, 3.4, 1.8);
                shape.Box(0, -3.6, side, 4.5, 3.4, 1.3);
            }
        }

        /// <summary>Adds the solids of one object, by its drawn shape where that is known.</summary>
        public static void Add(Placement p, List<Solid> into)
        {
            if (p.Kind == "bridge") { Solids.Add(p, into); AddPiers(new LocalSolids(p, into)); return; }
            if (ShopRoom.AddSolids(p, into, false)) return;
            if (!s_meshes.TryGetValue(p.Id, out string? mesh)) { Solids.Add(p, into); return; }
            Fit fit = s_fits[mesh];
            if (fit.IsExtra) Solids.Add(p, into);
            var shape = new LocalSolids(p, into);
            foreach (Part part in fit.Parts)
            {
                if (part.IsRound) into.Add(Solid.Cylinder(p.X, p.Y + part.Top / 2 * p.Scale, p.Z, part.HalfX * p.Scale, part.Top / 2 * p.Scale));
                else shape.Box(part.X, part.Top / 2, part.Z, part.HalfX, part.Top / 2, part.HalfZ);
            }
            ShopRoom.AddSolids(p, into, true);
        }
    }
}
