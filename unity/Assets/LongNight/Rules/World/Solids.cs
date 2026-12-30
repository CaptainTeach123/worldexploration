#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>Turns placed objects into solids.</summary>
    public static class Solids
    {
        /// <summary>Radius of a trunk at chest height, at scale 1. Zero can be walked through. Null when the kind is not a tree.</summary>
        public static double? TrunkRadius(string kind)
        {
            switch (kind)
            {
                case "oak": return 0.85;
                case "oldoak": return 1.7;
                case "pine": return 0.42;
                case "dead": return 0.45;
                case "sapling": return 0;
                default: return null;
            }
        }

        /// <summary>Adds the solids of one object. Many kinds, such as banners, have none.</summary>
        public static void Add(Placement p, List<Solid> into)
        {
            double k = p.Scale;
            double? trunk = TrunkRadius(p.Kind);
            if (trunk.HasValue)
            {
                if (trunk > 0) into.Add(Solid.Cylinder(p.X, p.Y + 3, p.Z, trunk.Value * k, 3.5));
                return;
            }
            var shape = new LocalSolids(p, into);
            switch (p.Kind)
            {
                case "lamp": Round(0.2, 2); break;
                case "well": Round(1.15, 0.5); break;
                case "monument": Round(2.6, 1.6); break;
                case "rock": Round(1.05, 0.8); break;
                case "brazier": Round(0.4, 0.6); break;
                case "torch": Round(0.12, 1); break;
                case "m_fountain": Round(2.7, 1.2); break;
                case "m_knight": Round(0.5, 1.5); break;

                case "wagon": Block(0.9, 1.1, 0.9, 1.9); break;
                case "stall": Block(0.5, 1.5, 0.5, 0.6); break;
                case "barrel": Block(0.5, 0.35, 0.5, 0.35); break;
                case "crates": Block(0.6, 0.7, 0.6, 0.6); break;
                case "tomb": Block(0.5, 0.5, 0.5, 1.0); break;
                case "cross": Block(1, 0.35, 1, 0.3); break;
                case "grave": Block(0.4, 0.36, 0.4, 0.14); break;
                case "bench": Block(0.25, 0.9, 0.25, 0.25); break;
                case "planter": Block(0.3, 0.5, 0.3, 0.28); break;
                case "woodpile": Block(0.55, 0.95, 0.55, 0.26); break;
                case "sacks": Block(0.4, 0.6, 0.4, 0.32); break;
                case "m_stallfood":
                case "m_stallcloth": Block(0.6, 1.6, 0.6, 0.8); break;
                case "m_horsecart": Block(0.9, 0.85, 0.9, 2.3); break;
                case "m_clutter": Block(0.5, 0.75, 0.5, 0.55); break;
                case "shrine": Block(1.5, 0.8, 1.5, 0.7); break;
                case "ruinwall": Block(1.4, 2.6, 1.4, 0.45); break;
                case "stone": Block(1.7, 0.75, 1.7, 0.45); break;
                case "log": Block(0.25, 1.4, 0.25, 0.28); break;

                // The dressing. tools/unity/dressing/solids.ts holds the same numbers.
                case "statue": Round(0.78, 1.5); break;
                case "censer": Round(0.5, 1.2); break;
                case "cage": Round(0.3, 1.4); break;
                case "wheelpole": Round(0.32, 1.7); break;
                case "cistern": Round(1.25, 0.6); break;
                case "urn": Round(0.5, 0.95); break;
                case "obelisk": Round(1.72, 1.2); break;
                case "gibbet": Round(0.55, 2.1); break;
                case "cairn": Round(1, 0.8); break;
                case "lychlamp": Round(0.3, 1.4); break;
                case "coffins": Block(0.5, 0.78, 0.5, 1.02); break;
                case "bier": Block(0.45, 0.42, 0.45, 1.05); break;
                case "notice": Block(1.1, 0.75, 1.1, 0.2); break;
                case "vigil": shape.Box(0, 0.25, -0.05, 0.48, 0.25, 0.24); break;
                case "kneeler": Block(0.2, 0.75, 0.2, 0.25); break;
                case "terrace": Block(p.Sizes["h"] / 2, p.Sizes["w"] / 2 + 0.06, p.Sizes["h"] / 2, p.Sizes["d"] / 2 + 0.06); break;
                case "bed": Block(0.15, p.Sizes["w"] / 2, 0.15, p.Sizes["d"] / 2); break;
                case "rail": Block(0.8, p.Sizes["len"] / 2, 0.8, 0.15); break;
                case "lowwall": Block(0.42, p.Sizes["len"] / 2, 0.42, 0.28); break;
                case "chainrow": Block(0.45, p.Sizes["len"] / 2 + 0.15, 0.45, 0.17); break;
                case "barricade": Block(0.65, p.Sizes["w"] / 2, 0.65, 0.6); break;
                case "deadcart":
                    shape.Box(0, 0.65, 0, 0.92, 0.65, 1.2);
                    shape.Box(0, 0.4, 1.8, 0.62, 0.4, 0.65);
                    break;
                case "carriage":
                    shape.Box(0, 1.2, -0.05, 0.92, 1.2, 1.6);
                    shape.Box(0, 0.35, 2.4, 0.45, 0.35, 0.9);
                    shape.Box(1.35, 0.3, -0.75, 0.6, 0.3, 0.6);
                    break;
                case "fallen":
                    shape.Box(0, 0.5, -1.25, 0.75, 0.5, 0.75);
                    shape.Box(0.35, 0.35, 0.75, 0.6, 0.35, 1.2);
                    break;
                case "yardgate":
                    shape.Box(-(p.Sizes["w"] / 2 + 0.3), 1.2, 0, 0.32, 1.2, 0.32);
                    shape.Box(p.Sizes["w"] / 2 + 0.3, 1.2, 0, 0.32, 1.2, 0.32);
                    break;
                case "crosses":
                    for (int i = 0; i < p.Sizes["n"]; i++) shape.Box((i - (p.Sizes["n"] - 1) / 2) * 1.05, 0.5, 0, 0.2, 0.5, 0.35);
                    break;

                case "church": ChurchSolids.Add(p, into); break;
                case "house": Block(5, p.Sizes["w"] / 2, 5, p.Sizes["d"] / 2); break;
                case "forge": Forge(shape, p.Sizes["w"] / 2, p.Sizes["d"] / 2); break;
                case "cottage": Cottage(shape, p.Sizes["w"] / 2, p.Sizes["d"] / 2); break;
                case "wall": Block(5, p.Sizes["len"] / 2, 5, 1.2); break;
                case "tower": into.Add(Solid.Cylinder(p.X, p.Y + 7, p.Z, p.Sizes["r"], 7)); break;
                case "gatehouse":
                    shape.Box(-6.2, 7, 0, 3.7, 7, 4);
                    shape.Box(6.2, 7, 0, 3.7, 7, 4);
                    break;
                case "archway":
                    shape.Box(-p.Sizes["w"] / 2, 2.5, 0, 0.5, 2.5, 0.6);
                    shape.Box(p.Sizes["w"] / 2, 2.5, 0, 0.5, 2.5, 0.6);
                    break;
                case "bridge":
                    shape.Box(0, -0.35, 0, 3.6, 0.35, 24);
                    shape.Box(-3.3, 0.5, 0, 0.3, 0.55, 24);
                    shape.Box(3.3, 0.5, 0, 0.3, 0.55, 24);
                    break;
                case "fence": Block(0.8, p.Sizes["len"] / 2, 0.8, 0.1); break;
                default: DetailSolids.Add(p, into); break;
            }

            void Round(double radius, double halfHeight) => into.Add(Solid.Cylinder(p.X, p.Y + halfHeight * k, p.Z, radius * k, halfHeight * k));
            void Block(double y, double halfX, double halfY, double halfZ) => shape.Box(0, y, 0, halfX, halfY, halfZ);
        }

        private static void Forge(LocalSolids shape, double w, double d)
        {
            shape.Box(0, 3, -d + 0.3, w, 3, 0.3);
            shape.Box(-w + 0.3, 3, -d / 2, 0.3, 3, d / 2);
            shape.Box(w - 0.3, 3, 0, 0.3, 3, d);
            shape.Box(-1.5, 0.6, -d + 1.8, 1.3, 0.6, 0.9);
            shape.Box(1.4, 0.45, 0.5, 0.4, 0.45, 0.3);
        }

        private static void Cottage(LocalSolids shape, double w, double d)
        {
            shape.Box(0, 1.5, -d, w, 1.5, 0.25);
            shape.Box(-w, 1.5, 0, 0.25, 1.5, d);
            shape.Box(w, 1.5, 0, 0.25, 1.5, d);
            // The front has a gap for the door.
            shape.Box(-(w + 0.7) / 2, 1.5, d, (w - 0.7) / 2, 1.5, 0.25);
            shape.Box((w + 0.7) / 2, 1.5, d, (w - 0.7) / 2, 1.5, 0.25);
        }
    }
}
