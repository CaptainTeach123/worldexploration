#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>Sizes of a church, worked out once so that what is drawn and what is solid come from the same numbers.</summary>
    public sealed class ChurchDimensions
    {
        public ChurchDimensions(Sizes sizes)
        {
            NaveWidth = sizes.Get("naveW", 11); AisleWidth = sizes.Get("aisleW", 5);
            Bays = (int)sizes.Get("bays", 8); BayLength = sizes.Get("bay", 6);
            AisleHeight = sizes.Get("aisleH", 9); NaveHeight = sizes.Get("naveH", 22); TowerHeight = sizes.Get("towerH", 44);
            Towers = (int)sizes.Get("towers", 2); IsRuin = sizes.Get("ruin", 0) > 0; DoorWidth = sizes.Get("door", 3.4);
        }

        public double NaveWidth { get; }
        public double AisleWidth { get; }
        public int Bays { get; }
        public double BayLength { get; }
        public double AisleHeight { get; }
        public double NaveHeight { get; }
        public double TowerHeight { get; }
        public int Towers { get; }
        public bool IsRuin { get; }
        public double DoorWidth { get; }
        public double WallThickness => 1.1;
        public double HalfWidth => NaveWidth / 2 + AisleWidth;
        public double Length => Bays * BayLength + 8;
        public double TowerWidth => AisleWidth + 2.2;
    }

    internal static class ChurchSolids
    {
        public static void Add(Placement placement, List<Solid> into)
        {
            var d = new ChurchDimensions(placement.Sizes);
            var shape = new LocalSolids(placement, into);
            int fallenBay = d.IsRuin ? 3 : -1;
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < d.Bays; i++)
                {
                    if (i == fallenBay && s == 1) continue;
                    shape.Wall(s * d.HalfWidth, -8 - (i + 0.5) * d.BayLength, d.WallThickness / 2, d.BayLength / 2, d.AisleHeight);
                }
                for (int i = 0; i <= d.Bays; i++)
                {
                    shape.Wall(s * (d.HalfWidth + 1.3), -8 - i * d.BayLength, 1.0, 0.55, d.AisleHeight);
                    if (d.AisleWidth > 0 && i > 0 && i < d.Bays) shape.Column(s * d.NaveWidth / 2, -8 - i * d.BayLength, 0.62, d.AisleHeight);
                }
                // The west front, on either side of the door.
                double inner = d.DoorWidth / 2, outer = d.HalfWidth + (d.Towers == 2 ? 1.1 : 0.4);
                shape.Wall(s * (inner + outer) / 2, -0.9, (outer - inner) / 2, 0.9, 12);
                if (d.Towers == 2) shape.Wall(s * (d.HalfWidth + 1.1 - d.TowerWidth / 2), -4.2, d.TowerWidth / 2, 4.0, 12);
                else shape.Wall(s * d.HalfWidth, -4.5, d.WallThickness / 2, 3.6, d.AisleHeight);
            }
            shape.Wall(0, -d.Length, d.HalfWidth, d.WallThickness / 2, d.AisleHeight);
            if (!d.IsRuin) shape.Wall(0, -d.Length + 5.5, 1.7, 0.7, 1.1);
        }
    }

    /// <summary>Adds solids given in the local directions of a placement.</summary>
    internal readonly struct LocalSolids
    {
        private readonly Placement _at;
        private readonly List<Solid> _into;

        public LocalSolids(Placement at, List<Solid> into) { _at = at; _into = into; }

        /// <summary>A box that stands on the ground and ignores scale.</summary>
        public void Wall(double x, double z, double halfX, double halfZ, double height)
        {
            GroundPoint p = GroundPoint.FromLocal(_at.X, _at.Z, _at.Yaw, x, z);
            _into.Add(Solid.Box(p.X, _at.Y + height / 2, p.Z, halfX, height / 2, halfZ, _at.Yaw));
        }

        /// <summary>A cylinder that stands on the ground and ignores scale.</summary>
        public void Column(double x, double z, double radius, double height)
        {
            GroundPoint p = GroundPoint.FromLocal(_at.X, _at.Z, _at.Yaw, x, z);
            _into.Add(Solid.Cylinder(p.X, _at.Y + height / 2, p.Z, radius, height / 2));
        }

        /// <summary>A box given by its centre and half sizes, at the scale of the placement.</summary>
        public void Box(double x, double y, double z, double halfX, double halfY, double halfZ)
        {
            double k = _at.Scale;
            GroundPoint p = GroundPoint.FromLocal(_at.X, _at.Z, _at.Yaw, x * k, z * k);
            _into.Add(Solid.Box(p.X, _at.Y + y * k, p.Z, halfX * k, halfY * k, halfZ * k, _at.Yaw));
        }
    }
}
