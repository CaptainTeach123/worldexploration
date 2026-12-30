#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;
using LongNight.Session;

namespace LongNight.Interface
{
    /// <summary>One square piece of the map. The city is drawn in large pieces with every house, the country in small ones.</summary>
    public readonly struct ChartTile : IEquatable<ChartTile>
    {
        /// <summary>Metres along the side of a piece.</summary>
        public const double CitySide = 64, CountrySide = 320;
        private const int CityReach = 160;

        public readonly bool IsCity;
        public readonly int Column, Row;

        public ChartTile(bool isCity, int column, int row) { IsCity = isCity; Column = column; Row = row; }

        public double Side => IsCity ? CitySide : CountrySide;
        public double West => IsCity ? -CityReach + Column * CitySide : Discovery.West + 64 + Column * CountrySide;
        public double North => IsCity ? -CityReach + Row * CitySide : Discovery.North + Row * CountrySide;

        public static IEnumerable<ChartTile> City() { for (int j = 0; j < CityReach * 2 / (int)CitySide; j++) for (int i = 0; i < CityReach * 2 / (int)CitySide; i++) yield return new ChartTile(true, i, j); }
        /// <summary>From the crag of the abbey to the fields behind the city.</summary>
        public static IEnumerable<ChartTile> Country() { for (int j = 0; j < 17; j++) for (int i = 0; i < 4; i++) yield return new ChartTile(false, i, j); }

        public bool Equals(ChartTile o) => IsCity == o.IsCity && Column == o.Column && Row == o.Row;
        public override bool Equals(object? o) => o is ChartTile t && Equals(t);
        public override int GetHashCode() => (IsCity ? 10000 : 0) + Row * 100 + Column;
        public override string ToString() => $"{(IsCity ? "city" : "country")} {Column},{Row}";
    }

    /// <summary>
    /// Draws the map from the same placements that the world is built of: every wall, house, stall and grave stands where it
    /// stands in the game. Lamps are left out, because there are many and nobody looks for one.
    /// </summary>
    public sealed class ChartPainter
    {
        private static readonly Tint Ink = new Tint(43, 29, 20), Faint = new Tint(78, 56, 38), Brown = new Tint(104, 72, 44), Slate = new Tint(66, 60, 62), Water = new Tint(58, 78, 88), Pale = new Tint(226, 205, 162), Rust = new Tint(122, 48, 30), Moss = new Tint(82, 82, 48);
        /// <summary>Where the pieces of the city give way to those of the country.</summary>
        private const double CityEdge = 140;

        private readonly InkCanvas _c = new InkCanvas();
        private readonly WorldMap _map;
        private readonly GroundPoint[] _quad = new GroundPoint[4];
        private Lanes? _lanes;

        /// <param name="map">Not to be used by any other thread meanwhile.</param>
        public ChartPainter(WorldMap map) => _map = map;

        /// <summary>Draws one piece. False when there is nothing on it.</summary>
        /// <param name="into">Four bytes for each of <see cref="InkCanvas.Size"/> squared points.</param>
        public bool Paint(ChartTile tile, Discovery known, byte[] into, bool forLinear)
        {
            if (!tile.IsCity && !known.Touches(tile.West, tile.North, tile.West + tile.Side, tile.North + tile.Side)) return false;
            _c.Begin(tile.West, tile.North, tile.Side, tile.IsCity ? 0.8 : 0.6);
            if (tile.IsCity) City(); else Country(known);
            if (_c.IsBlank) return false;
            _c.Write(into, forLinear);
            return true;
        }

        private IEnumerable<Placement> Here(double spare)
        {
            foreach (Placement p in _map.Settlements) if (_c.Sees(p.X, p.Z, spare)) yield return p;
        }

        private ReadOnlySpan<GroundPoint> Box(Placement p, double x, double z, double halfX, double halfZ)
        {
            double k = p.Scale;
            _quad[0] = GroundPoint.FromLocal(p.X, p.Z, p.Yaw, (x - halfX) * k, (z - halfZ) * k); _quad[1] = GroundPoint.FromLocal(p.X, p.Z, p.Yaw, (x + halfX) * k, (z - halfZ) * k);
            _quad[2] = GroundPoint.FromLocal(p.X, p.Z, p.Yaw, (x + halfX) * k, (z + halfZ) * k); _quad[3] = GroundPoint.FromLocal(p.X, p.Z, p.Yaw, (x - halfX) * k, (z + halfZ) * k);
            return _quad;
        }

        private InkCanvas Stroke(Placement p, double ax, double az, double bx, double bz, double width)
        {
            GroundPoint a = GroundPoint.FromLocal(p.X, p.Z, p.Yaw, ax * p.Scale, az * p.Scale), b = GroundPoint.FromLocal(p.X, p.Z, p.Yaw, bx * p.Scale, bz * p.Scale);
            return _c.Line(a.X, a.Z, b.X, b.Z, width);
        }

        // --- The city ---

        private void City()
        {
            var buildings = new List<Placement>();
            foreach (Placement p in Here(45)) if (p.Kind == "house" || p.Kind == "forge" || p.Kind == "church") buildings.Add(p);

            // Yards and gardens are shaded, so that streets and squares stay bright.
            _lanes ??= new Lanes(_map);
            _c.Everywhere((x, z) => GameMath.Distance(x, z, 0, 0) < Gravehaven.WallRadius ? 1 : 0).Lay(Brown, 0.24, 0.8);
            _c.Everywhere(_lanes.At).Lay(Pale, 0.66, 0.25);
            _c.Everywhere((x, z) => GameMath.Distance(x, z, 0, 0) < Gravehaven.WallRadius - 1 ? 1 : 0).Without(_lanes.At).Hatched(0.72, 8, 0.6).Lay(Faint, 0.36);

            Road(false);
            foreach (Placement p in Here(45)) Ground(p);
            foreach (Placement p in buildings) if (p.Kind == "church") Church(p); else House(p);
            foreach (Placement p in Here(45)) Furniture(p);
            Walls();
            _c.Fade((x, z) => 1 - GameMath.SmoothStep(CityEdge - 6, CityEdge, GameMath.Distance(x, z, 0, 0)));
        }

        /// <summary>
        /// The streets, found by walking them: what lies before the doors, and every way from the fountain to a door. So
        /// a street that is on the map can be walked, and one that was barred is not on it.
        /// </summary>
        private sealed class Lanes
        {
            private const int Width = 480;
            private const double Cell = 0.5, Edge = -120;
            private readonly float[] _open = new float[Width * Width];

            public Lanes(WorldMap map)
            {
                var ways = new Ways(map);
                var path = new List<GroundPoint>();
                // Neighbours share a way. One for every stretch of a street is enough.
                var led = new List<HouseDoor>();
                foreach (HouseDoor door in TownPlan.Of(map).Houses)
                {
                    if (led.Exists(d => IsSameStretch(d, door)) || !ways.TryFind(new GroundPoint(0, -9), door.Step, path)) continue;
                    led.Add(door);
                    Walk(path, 2.7);
                }
                foreach (GroundPoint end in new[] { new GroundPoint(Gravehaven.GateX, Gravehaven.GateZ), new GroundPoint(0, 40), new GroundPoint(-40, -75), new GroundPoint(40, -75) })
                    if (ways.TryFind(new GroundPoint(0, -9), end, path)) Walk(path, end.X == 0 ? 2.7 : 1.5);
                foreach (Placement p in map.Settlements)
                {
                    if (p.Kind != "house" || GameMath.Distance(p.X, p.Z, 0, 0) > Gravehaven.WallRadius) continue;
                    for (double x = -p.Sizes["w"] / 2; x <= p.Sizes["w"] / 2; x += 1) { GroundPoint q = GroundPoint.FromLocal(p.X, p.Z, p.Yaw, x, p.Sizes["d"] / 2 + 2.2); Stamp(q.X, q.Z, 2.4); }
                }
                Stamp(0, -4, 24.5);
                Blur(); Blur(); Blur();
            }

            private static bool IsSameStretch(HouseDoor a, HouseDoor b)
            {
                double dx = b.Step.X - a.Step.X, dz = b.Step.Z - a.Step.Z, before = dx * StableMath.Sin(a.Yaw) + dz * StableMath.Cos(a.Yaw);
                return Math.Abs(a.Yaw - b.Yaw) < 0.1 && Math.Abs(before) < 2.5 && StableMath.Hypot(dx, dz) < 42;
            }

            private void Walk(List<GroundPoint> path, double radius)
            {
                for (int i = 1; i < path.Count; i++)
                {
                    int n = Math.Max(1, (int)(path[i - 1].DistanceTo(path[i]) / 0.8));
                    for (int k = 0; k <= n; k++) { double t = (double)k / n; Stamp(GameMath.Lerp(path[i - 1].X, path[i].X, t), GameMath.Lerp(path[i - 1].Z, path[i].Z, t), radius); }
                }
            }

            private void Stamp(double x, double z, double radius)
            {
                int r = (int)Math.Ceiling(radius / Cell), cx = (int)Math.Round((x - Edge) / Cell), cz = (int)Math.Round((z - Edge) / Cell);
                for (int j = Math.Max(0, cz - r); j <= Math.Min(Width - 1, cz + r); j++)
                    for (int i = Math.Max(0, cx - r); i <= Math.Min(Width - 1, cx + r); i++) if ((i - cx) * (i - cx) + (j - cz) * (j - cz) <= r * r) _open[j * Width + i] = 1;
            }

            private void Blur()
            {
                var from = (float[])_open.Clone();
                for (int j = 1; j < Width - 1; j++) for (int i = 1; i < Width - 1; i++) { int n = j * Width + i; _open[n] = (from[n] * 2 + from[n - 1] + from[n + 1] + from[n - Width] + from[n + Width]) / 6; }
            }

            public double At(double x, double z)
            {
                double u = (x - Edge) / Cell, v = (z - Edge) / Cell;
                int i = (int)Math.Floor(u), j = (int)Math.Floor(v);
                if (i < 0 || j < 0 || i >= Width - 1 || j >= Width - 1) return 0;
                double a = u - i, b = v - j;
                int n = j * Width + i;
                return (_open[n] * (1 - a) + _open[n + 1] * a) * (1 - b) + (_open[n + Width] * (1 - a) + _open[n + Width + 1] * a) * b;
            }
        }

        /// <summary>What lies flat, under everything else.</summary>
        private void Ground(Placement p)
        {
            switch (p.Kind)
            {
                case "plaza":
                    foreach (double r in new[] { 8.5, 15.5, 22.5 }) _c.Circle(p.X, p.Z, r, 0.8);
                    for (int i = 0; i < 24; i++)
                    {
                        double a = (i + 0.5) * GameMath.Tau / 24, s = StableMath.Sin(a), c = StableMath.Cos(a), from = i % 2 == 0 ? 8.5 : 15.5;
                        _c.Line(p.X + s * from, p.Z + c * from, p.X + s * 22.5, p.Z + c * 22.5, 0.6);
                    }
                    _c.Lay(Faint, 0.36);
                    break;
            }
        }

        private void House(Placement p)
        {
            double w = p.Sizes["w"] / 2 - 0.15, d = p.Sizes["d"] / 2;
            bool isNamed = p.Tag != null, isForge = p.Kind == "forge";
            // The ridge runs from the street to the yard, and the light comes from the north-west, as on every old plan.
            int dark = StableMath.Cos(p.Yaw) - StableMath.Sin(p.Yaw) > 0 ? 1 : -1;
            _c.Shape(Box(p, 0, 0, w, d)).Lay(Pale, 0.5);
            _c.Shape(Box(p, 0, 0, w, d)).Lay(isNamed ? Rust : Brown, isNamed ? 0.5 : 0.42, 0.7);
            _c.Shape(Box(p, dark * w / 2, 0, w / 2, d)).Lay(isNamed ? Rust : Slate, 0.4, 0.6);
            _c.Shape(Box(p, dark * w / 2, 0, w / 2, d)).Hatched(-p.Yaw, 3.6, 0.6).Lay(Ink, 0.5);
            Stroke(p, 0, -d, 0, d, 0.9).Lay(Ink, 0.75);
            _c.Path(Box(p, 0, 0, w, d), isNamed ? 2.2 : 1.45, true).Lay(Ink, 0.92);
            if (isForge) return;
            // The step before the door.
            Stroke(p, -0.7, d + 0.35, 0.7, d + 0.35, 1.5).Lay(Ink, 0.7);
        }

        /// <summary>Drawn as a plan, because everybody may go in.</summary>
        private void Church(Placement p)
        {
            var d = new ChurchDimensions(p.Sizes);
            double half = d.HalfWidth, end = d.Length, walls = d.WallThickness / 2 + 0.25, ink = _c.Scale > 4 ? 1 : 0.6;
            _c.Shape(Box(p, 0, -end / 2, half + 0.6, end / 2)).Lay(Pale, 0.55);
            _c.Shape(Box(p, 0, -end / 2, half + 0.6, end / 2)).Lay(Slate, 0.16, 0.7);
            // Vaults: a cross over each bay, and the round end behind the altar.
            if (!d.IsRuin && _c.Scale > 4)
            {
                double n = d.NaveWidth / 2;
                for (int i = 0; i < d.Bays; i++) { double a = -8 - i * d.BayLength, b = a - d.BayLength; Stroke(p, -n, a, n, b, 0.6); Stroke(p, n, a, -n, b, 0.6); }
                _c.Lay(Faint, 0.45);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < d.Bays; i++)
                    if (!(d.IsRuin && i == 3 && s == 1)) _c.Shape(Box(p, s * half, -8 - (i + 0.5) * d.BayLength, walls, d.BayLength / 2 + 0.1));
                for (int i = 0; i <= d.Bays; i++)
                {
                    _c.Shape(Box(p, s * (half + 1.3), -8 - i * d.BayLength, 1.0, 0.6));
                    if (d.AisleWidth > 2 && i > 0 && i < d.Bays) { GroundPoint q = GroundPoint.FromLocal(p.X, p.Z, p.Yaw, s * d.NaveWidth / 2, -8 - i * d.BayLength); _c.Disc(q.X, q.Z, 0.8); }
                }
                double inner = d.DoorWidth / 2, outer = half + (d.Towers == 2 ? 1.1 : 0.4);
                if (d.Towers == 2) _c.Shape(Box(p, s * (inner + outer) / 2 + s * 0.2, -4.1, (outer - inner) / 2 - 0.2, 4.1));
                else { _c.Shape(Box(p, s * (inner + outer) / 2, -0.9, (outer - inner) / 2, 0.9)); _c.Shape(Box(p, s * half, -4.5, walls, 3.6)); }
            }
            _c.Shape(Box(p, 0, -end, half + 0.4, walls));
            _c.Lay(Ink, 0.86, 0.25);
            if (d.IsRuin) return;
            // The altar and its cross.
            double z = -end + 5.5;
            Stroke(p, 0, z - 2.2, 0, z + 2.6, 2.2 * ink); Stroke(p, -1.5, z - 0.8, 1.5, z - 0.8, 2.2 * ink);
            _c.Lay(Rust, 0.95);
        }

        private void Walls()
        {
            foreach (Placement p in Here(45))
            {
                switch (p.Kind)
                {
                    case "wall":
                        double l = p.Sizes["len"] / 2, thick = p.Sizes.Get("h", 9) < 6 ? 0.8 : 1.35;
                        _c.Shape(Box(p, 0, 0, l, thick)).Lay(Pale, 0.8);
                        _c.Shape(Box(p, 0, 0, l, thick)).Lay(Slate, 0.42, 0.5);
                        Stroke(p, -l, -thick, l, -thick, 1.7); Stroke(p, -l, thick, l, thick, 1.7);
                        _c.Lay(Ink, 0.95);
                        // Merlons along the outer edge.
                        for (double x = -l + 0.8; x < l; x += 1.9) Stroke(p, x, thick * 0.1, x, thick, 1.7);
                        _c.Lay(Ink, 0.85);
                        break;
                    case "gatehouse":
                        foreach (int s in new[] { -1, 1 })
                        {
                            _c.Shape(Box(p, s * 6.2, 0, 3.7, 4)).Lay(Pale, 0.8);
                            _c.Shape(Box(p, s * 6.2, 0, 3.7, 4)).Lay(Rust, 0.5, 0.4);
                            _c.Path(Box(p, s * 6.2, 0, 3.7, 4), 2.4, true);
                            _c.Path(Box(p, s * 6.2, 0, 2.3, 2.6), 1, true).Lay(Ink, 0.95);
                        }
                        // The vault over the road.
                        for (double z = -3.4; z < 4; z += 1.7) Stroke(p, -2.4, z, 2.4, z, 0.9);
                        _c.Lay(Ink, 0.55);
                        break;
                }
            }
            foreach (Placement p in Here(45))
            {
                if (p.Kind != "tower") continue;
                double r = p.Sizes["r"];
                _c.Disc(p.X, p.Z, r).Lay(Pale, 0.9);
                _c.Disc(p.X, p.Z, r).Lay(Slate, 0.45, 0.5);
                _c.Circle(p.X, p.Z, r, 2.2).Circle(p.X, p.Z, r * 0.62, 1).Lay(Ink, 0.95);
                for (int i = 0; i < 12; i++) { double a = i * GameMath.Tau / 12, s = StableMath.Sin(a), c = StableMath.Cos(a); _c.Line(p.X + s * r * 0.66, p.Z + c * r * 0.66, p.X + s * r, p.Z + c * r, 1); }
                _c.Lay(Ink, 0.7);
            }
        }

        // --- Smaller things, in the city and beyond ---

        private void Furniture(Placement p)
        {
            bool near = _c.Scale > 4;
            double k = p.Scale;
            switch (p.Kind)
            {
                case "m_fountain":
                    _c.Disc(p.X, p.Z, 3).Lay(Pale, 0.7);
                    _c.Disc(p.X, p.Z, 2.7).Lay(Water, 0.6, 0.6);
                    _c.Circle(p.X, p.Z, 3, 2).Circle(p.X, p.Z, 1.9, 0.9).Circle(p.X, p.Z, 0.8, 1.6).Lay(Ink, 0.95);
                    break;
                case "well": case "cistern":
                    _c.Disc(p.X, p.Z, 1).Lay(Water, 0.5);
                    _c.Circle(p.X, p.Z, 1.25, near ? 1.7 : 1).Lay(Ink, 0.9);
                    break;
                case "monument": _c.Path(Box(p, 0, 0, 2, 2), near ? 1.5 : 1, true); _c.Path(Box(p, 0, 0, 1, 1), 1, true).Lay(Ink, 0.9); break;
                case "stall": case "m_stallfood": case "m_stallcloth":
                    _c.Shape(Box(p, 0, 0, 1.6, 0.95)).Lay(Pale, 0.7);
                    for (double x = -1.2; x < 1.6; x += 0.8) Stroke(p, x, -0.95, x, 0.95, 1.6);
                    _c.Lay(Rust, 0.7);
                    _c.Path(Box(p, 0, 0, 1.6, 0.95), 1.3, true).Lay(Ink, 0.9);
                    break;
                case "m_horsecart": case "wagon": case "deadcart": case "carriage":
                    _c.Path(Box(p, 0, 0, 0.9, 1.7), near ? 1.1 : 0.9, true); Stroke(p, -1.2, 0.8, -1.2, -0.2, near ? 1.8 : 1.2); Stroke(p, 1.2, 0.8, 1.2, -0.2, near ? 1.8 : 1.2);
                    _c.Lay(Ink, 0.75);
                    break;
                case "archway":
                    double w = p.Sizes["w"] / 2;
                    _c.Shape(Box(p, -w, 0, 0.7, 0.9)).Shape(Box(p, w, 0, 0.7, 0.9)).Lay(Ink, 0.9);
                    for (double x = -w + 1; x < w - 0.6; x += 1.5) { Stroke(p, x, -0.5, x + 0.8, -0.5, 1); Stroke(p, x, 0.5, x + 0.8, 0.5, 1); }
                    _c.Lay(Ink, 0.65);
                    break;
                case "grave": case "cross": case "crosses":
                    if (!near) break;
                    Stroke(p, 0, -0.75 / k, 0, 0.75 / k, 1.1); Stroke(p, -0.45 / k, -0.3 / k, 0.45 / k, -0.3 / k, 1.1);
                    _c.Lay(Ink, 0.72);
                    break;
                case "tomb": case "coffins": if (near) _c.Path(Box(p, 0, 0, 0.6, 1.1), 1.1, true).Lay(Ink, 0.75); break;
                case "statue": case "obelisk": case "m_knight": if (near) _c.Circle(p.X, p.Z, 0.55, 1.1).Disc(p.X, p.Z, 0.2).Lay(Ink, 0.65); break;
                case "shrine": if (near && GameMath.Distance(p.X, p.Z, 0, 0) < 150) _c.Path(Box(p, 0, 0, 0.8, 0.7), 1.1, true).Lay(Ink, 0.75); break;
                case "fence": case "rail": case "lowwall":
                    if (!near) break;
                    double f = p.Sizes["len"] / 2;
                    Stroke(p, -f, 0, f, 0, p.Kind == "lowwall" ? 1.7 : 0.9);
                    if (p.Kind == "fence") for (double x = -f; x <= f; x += 1.3) Stroke(p, x, -0.35, x, 0.35, 0.9);
                    _c.Lay(Ink, 0.65);
                    break;
                case "terrace": if (near) _c.Path(Box(p, 0, 0, p.Sizes["w"] / 2, p.Sizes["d"] / 2), 0.9, true).Lay(Ink, 0.5); break;
                case "bed": if (near) _c.Shape(Box(p, 0, 0, p.Sizes["w"] / 2, p.Sizes["d"] / 2)).Lay(Moss, 0.45, 0.8); break;
                case "barricade": if (near) { double b = p.Sizes["w"] / 2; Stroke(p, -b, -0.4, b, 0.4, 1.4); Stroke(p, -b, 0.4, b, -0.4, 1.4); _c.Lay(Ink, 0.7); } break;
                case "oak": Tree(p.X, p.Z, 3.6 * k, p.Seed); break;
                case "oldoak": Tree(p.X, p.Z, 5.2 * k, p.Seed); break;
                case "dead": Bare(p.X, p.Z, 2.6 * k, p.Seed); break;
                case "pine": Pine(p.X, p.Z, 2.8 * k, p.Seed); break;
                case "cottage":
                    _c.Shape(Box(p, 0, 0, p.Sizes["w"] / 2, p.Sizes["d"] / 2)).Lay(Brown, 0.5);
                    Stroke(p, -p.Sizes["w"] / 2, 0, p.Sizes["w"] / 2, 0, 0.8);
                    _c.Path(Box(p, 0, 0, p.Sizes["w"] / 2, p.Sizes["d"] / 2), 1.3, true).Lay(Ink, 0.9);
                    break;
                case "stone": _c.Shape(Box(p, 0, 0, 1.2, 0.8)).Lay(Ink, 0.85); break;
                case "ruinwall": Stroke(p, -2.6, 0, 2.6, 0, near ? 2 : 1.5).Lay(Ink, 0.75); break;
                case "tent": Stroke(p, -1.8, -1.8, 0, 1.8, 1.1); Stroke(p, 0, 1.8, 1.8, -1.8, 1.1); Stroke(p, 1.8, -1.8, -1.8, -1.8, 1.1); _c.Lay(Ink, 0.8); break;
                case "log": if (!near) Stroke(p, -1.7, 0, 1.7, 0, 1.2).Lay(Ink, 0.7); break;
            }
        }

        /// <summary>A crown seen from above. The map is turned as the view is turned, so nothing on it may stand upright.</summary>
        private void Tree(double x, double z, double r, int seed)
        {
            int bumps = 5 + (seed & 3);
            double turn = (seed >> 3 & 63) * 0.1, thick = _c.Scale > 4 ? 1.2 : 0.9;
            _c.Disc(x, z, r).Lay(Pale, 0.35);
            _c.Disc(x, z, r).Lay(Moss, 0.34, 0.9);
            _c.Disc(x + r * 0.3, z + r * 0.3, r * 0.62, 2).Lay(Slate, 0.28, 0.6);
            _c.Circle(x, z, r * 0.92, thick, 0.13, bumps, turn).Lay(Ink, 0.72);
            if (_c.Scale > 4) _c.Circle(x + r * 0.12, z + r * 0.12, r * 0.4, 0.8, 0.2, bumps - 1, turn + 1).Lay(Ink, 0.42);
        }

        private void Pine(double x, double z, double r, int seed)
        {
            _c.Disc(x, z, r * 0.9).Lay(Moss, 0.3, 0.8);
            for (int i = 0; i < 6; i++) { double a = (seed & 15) * 0.1 + i * GameMath.Tau / 6; _c.Line(x, z, x + StableMath.Sin(a) * r, z + StableMath.Cos(a) * r, 0.9); }
            _c.Lay(Ink, 0.66);
        }

        private void Bare(double x, double z, double r, int seed)
        {
            for (int i = 0; i < 5; i++)
            {
                double a = (seed & 31) * 0.2 + i * GameMath.Tau / 5, l = r * (0.7 + 0.3 * ((seed >> i) & 1)), mx = x + StableMath.Sin(a) * l * 0.55, mz = z + StableMath.Cos(a) * l * 0.55;
                _c.Line(x, z, mx, mz, 1.1); _c.Line(mx, mz, x + StableMath.Sin(a + 0.35) * l, z + StableMath.Cos(a + 0.35) * l, 0.7); _c.Line(mx, mz, x + StableMath.Sin(a - 0.4) * l * 0.9, z + StableMath.Cos(a - 0.4) * l * 0.9, 0.7);
            }
            _c.Lay(Ink, 0.62);
        }

        // --- The country ---

        private void Country(Discovery known)
        {
            LandTerrain land = _map.Terrain;
            if (_c.North < LandTerrain.RiverZ + 100 && _c.North + _c.Side > LandTerrain.RiverZ - 100) River(land);
            Slopes(land, known);
            Road(true);
            Woods(known);
            foreach (Placement p in Here(45))
            {
                if (GameMath.Distance(p.X, p.Z, 0, 0) < CityEdge || !known.Knows(p.X, p.Z)) continue;
                if (p.Kind == "church") Church(p);
                else if (p.Kind == "house") House(p);
                else if (p.Kind == "bridge") Bridge(p);
                else Furniture(p);
            }
            Walls();
            // The edge of what is known is ragged, as if whoever drew it had only heard of the rest.
            _c.Fade((x, z) =>
            {
                double seen = known.Clearness(x, z) + (Noise.Fractal(x / 26, z / 26, 2, 77) - 0.5) * 0.55;
                return GameMath.SmoothStep(0.34, 0.66, seen) * GameMath.SmoothStep(CityEdge - 6, CityEdge, GameMath.Distance(x, z, 0, 0));
            });
        }

        private void River(LandTerrain land)
        {
            _c.Everywhere((x, z) => 1 - GameMath.SmoothStep(8.2, 9.8, land.RiverDistance(x, z))).Lay(Water, 0.42, 0.7);
            foreach ((double at, double strength) in new[] { (9.0, 0.9), (6.6, 0.42), (4.4, 0.28), (1.6, 0.2) })
                _c.Everywhere((x, z) => 1 - GameMath.SmoothStep(0.32, 0.95, Math.Abs(land.RiverDistance(x, z) - at) * (1 + 0.4 * Noise.Value(x / 9, z / 9, 55)))).Lay(Ink, strength);
        }

        private void Bridge(Placement p)
        {
            _c.Shape(Box(p, 0, 0, 3.6, 24)).Lay(Pale, 0.95);
            for (double z = -23; z <= 23; z += 3) Stroke(p, -3.2, z, 3.2, z, 0.7);
            _c.Lay(Ink, 0.5);
            Stroke(p, -3.6, -24, -3.6, 24, 1.8); Stroke(p, 3.6, -24, 3.6, 24, 1.8);
            foreach (int s in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) Stroke(p, s * 3.6, e * 24, s * 6, e * 27, 1.6);
            _c.Lay(Ink, 0.95);
        }

        /// <summary>The road is left bright between two lines, of which one is broken.</summary>
        private void Road(bool country)
        {
            Road road = _map.Terrain.Road;
            double from = -1;
            // Points every six metres, and only those that lie on this piece or beside it.
            for (double s = country ? 66 : 60; s < road.Length; s += 6)
            {
                RoadPoint a = road.At(s);
                if (!_c.Sees(a.X, a.Z, 14)) continue;
                if (from < 0) from = s;
                RoadPoint b = road.At(s + 6);
                _c.Line(a.X, a.Z, b.X, b.Z, 5.6 * _c.Scale, 0.1);
            }
            if (from < 0) return;
            _c.Lay(Pale, country ? 0.5 : 0.72);
            for (double s = from; s < road.Length; s += 6)
            {
                RoadPoint a = road.At(s);
                if (!_c.Sees(a.X, a.Z, 14)) continue;
                RoadPoint b = road.At(s + 6);
                const double half = 2.9;
                _c.Line(a.X - a.DirectionZ * half, a.Z + a.DirectionX * half, b.X - b.DirectionZ * half, b.Z + b.DirectionX * half, country ? 1.7 : 1.5);
                if ((int)(s / 6) % 3 != 0) _c.Line(a.X + a.DirectionZ * half, a.Z - a.DirectionX * half, b.X + b.DirectionZ * half, b.Z - b.DirectionX * half, country ? 1.3 : 1.2);
            }
            _c.Lay(Ink, 0.85);
        }

        /// <summary>Strokes that run downhill, thicker where it is steeper.</summary>
        private void Slopes(LandTerrain land, Discovery known)
        {
            const double step = 8;
            for (double gz = Math.Floor(_c.North / step) - 1; gz <= (_c.North + _c.Side) / step + 1; gz++)
            {
                for (double gx = Math.Floor(_c.West / step) - 1; gx <= (_c.West + _c.Side) / step + 1; gx++)
                {
                    double x = (gx + 0.2 + 0.6 * Noise.Hash((int)gx, (int)gz, 61)) * step, z = (gz + 0.2 + 0.6 * Noise.Hash((int)gx, (int)gz, 62)) * step;
                    if (!known.Knows(x, z) || land.RiverDistance(x, z) < 12 || (land.Road.TryNearest(x, z, out RoadHit r) && r.Distance < 6)) continue;
                    double dx = land.Height(x + 2, z) - land.Height(x - 2, z), dz = land.Height(x, z + 2) - land.Height(x, z - 2), slope = StableMath.Hypot(dx, dz) / 4;
                    if (slope < 0.36) continue;
                    double l = 2.4 + Math.Min(4.5, slope * 4), n = slope * 4;
                    _c.Line(x + dx / n * l / 2, z + dz / n * l / 2, x - dx / n * l / 2, z - dz / n * l / 2, 0.7 + Math.Min(1.1, slope * 0.7));
                }
            }
            _c.Lay(Faint, 0.6);
        }

        /// <summary>Real trees, but not all of them, and larger than they are. A wood on a map is a few trees.</summary>
        private void Woods(Discovery known)
        {
            Chunk a = Chunk.At(_c.West - 8, _c.North - 8), b = Chunk.At(_c.West + _c.Side + 8, _c.North + _c.Side + 8);
            for (int cz = a.Z; cz <= b.Z; cz++)
            {
                for (int cx = a.X; cx <= b.X; cx++)
                {
                    foreach (Placement p in _map.WildIn(new Chunk(cx, cz)))
                    {
                        if (p.Seed % 100 >= 34 || !_c.Sees(p.X, p.Z, 8) || !known.Knows(p.X, p.Z)) continue;
                        // Never over the road.
                        if (_map.Terrain.Road.TryNearest(p.X, p.Z, out RoadHit road) && road.Distance < 9) continue;
                        double k = p.Scale;
                        switch (p.Kind)
                        {
                            case "oak": Tree(p.X, p.Z, 4.6 * k, p.Seed / 100); break;
                            case "pine": Pine(p.X, p.Z, 4.3 * k, p.Seed / 100); break;
                            case "dead": Bare(p.X, p.Z, 4 * k, p.Seed / 100); break;
                            case "rock": _c.Line(p.X - 1.6, p.Z + 1, p.X, p.Z - 1.2, 1).Line(p.X, p.Z - 1.2, p.X + 1.7, p.Z + 0.9, 1).Lay(Ink, 0.6); break;
                        }
                    }
                }
            }
        }
    }
}
