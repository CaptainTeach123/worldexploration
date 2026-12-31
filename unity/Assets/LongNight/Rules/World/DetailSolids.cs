#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// Solids of the detail that is too large to step over. tools/unity/detail/solids.ts holds the same numbers, and
    /// DressingTests compares the two. Smaller things of the detail pass never reach the rules.
    /// </summary>
    internal static class DetailSolids
    {
        /// <summary>Returns false when the kind is not one of these.</summary>
        public static bool Add(Placement p, List<Solid> into)
        {
            switch (p.Kind)
            {
                case "goods": Box(p, into, 0, 0.4, 0, 0.85, 0.4, 0.36); return true;
                case "coffinwork": Box(p, into, 0, 0.5, 0.1, 1, 0.5, 0.55); return true;
                case "barrow": Box(p, into, 0, 0.35, 0, 0.32, 0.35, 0.9); return true;
                case "chattel": Box(p, into, 0, 0.3, 0, 0.5, 0.3, 0.4); return true;
                case "mortar": Box(p, into, 0.1, 0.25, 0.15, 1, 0.25, 0.5); return true;
                case "hitch": Box(p, into, 0, 0.4, 0, 0.88, 0.4, 0.14); return true;
                case "scaffold": Box(p, into, 0, 1.2, 1.25, 1.85, 1.2, 0.12); return true;
                case "pier": Box(p, into, 0, 2.1, 0.5, 0.4, 2.1, 0.5); return true;
                case "gateway": Box(p, into, -3.6, 1.5, 0, 0.4, 1.5, 0.4); Box(p, into, 3.6, 1.5, 0, 0.4, 1.5, 0.4); return true;
                // Stairs against the fronts, and saints on the corners of streets: tools/unity/streets.
                case "stair": into.Add(Solid.Cylinder(p.X, p.Y + 4.2 * p.Scale, p.Z, 1.3 * p.Scale, 4.2 * p.Scale)); return true;
                case "corner": into.Add(Solid.Cylinder(p.X, p.Y + 1.9 * p.Scale, p.Z, 0.42 * p.Scale, 1.9 * p.Scale)); return true;
                // The post of a sign in the open: tools/unity/shops/kinds.ts.
                case "shoppost": into.Add(Solid.Cylinder(p.X, p.Y + 1.7 * p.Scale, p.Z, 0.15 * p.Scale, 1.7 * p.Scale)); return true;
                case "coldcamp": into.Add(Solid.Cylinder(p.X, p.Y + 0.2 * p.Scale, p.Z, 0.6 * p.Scale, 0.2 * p.Scale)); return true;
                case "meal": into.Add(Solid.Cylinder(p.X, p.Y + 0.35 * p.Scale, p.Z, 0.45 * p.Scale, 0.35 * p.Scale)); return true;
                default: return false;
            }
        }

        private static void Box(Placement p, List<Solid> into, double x, double y, double z, double halfX, double halfY, double halfZ) =>
            new LocalSolids(p, into).Box(x, y, z, halfX, halfY, halfZ);
    }
}
