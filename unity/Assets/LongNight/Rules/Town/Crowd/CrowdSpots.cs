#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    internal enum Quarter { Main, Square, East, West, Lanes }

    internal enum SpotKind { Lean, Bench, Shrine, Stall, Fountain, Talk, Board, Doorstep, Chop, Carpenter, Brazier, Beggar, Pew, Steps, Grave, Window }

    /// <summary>A place where somebody without a name may stop for a while.</summary>
    internal sealed class CrowdSpot
    {
        public SpotKind Kind;
        public GroundPoint At;
        /// <summary>The way they face there.</summary>
        public double Yaw;
        public Quarter Quarter;
        /// <summary>The door that a doorstep belongs to, or -1.</summary>
        public int Door = -1;
        /// <summary>Under an arch, an awning, the eaves or a roof. This is where people stand in the rain.</summary>
        public bool IsSheltered;
        /// <summary>How many have room here.</summary>
        public int Most = 1;
        private readonly List<(double From, double To)> _taken = new List<(double, double)>();

        public bool IsFree(double from, double to) { foreach ((double a, double b) in _taken) if (from < b && to > a) return false; return true; }
        public void Take(double from, double to) => _taken.Add((from, to));
        public void Clear() => _taken.Clear();
    }

    /// <summary>
    /// Finds on the map where a crowd can lean, sit, pray, buy, talk and work. Everything is found from what stands there, so a new pier or
    /// a shop that moved needs no change here. Nobody is sent to where somebody with a name stands at any hour, nor before the front of a shop.
    /// </summary>
    internal sealed class CrowdSpots
    {
        private readonly TownPlan _plan;
        private readonly TownGrid _grid;
        private readonly SolidIndex _solids;
        private readonly WorldMap _map;
        private readonly List<GroundPoint> _given = new List<GroundPoint>();
        /// <summary>Fronts of shops, by a point on the middle of their wall. Whoever sells there has customers of their own.</summary>
        private static readonly (double X, double Z)[] Shops = { (-27, 11), (-27, -17), (26, -17), (5.4, -38.9), (5.4, -69.6), (-53, 1.1), (68.7, 1.1) };

        public CrowdSpots(WorldMap map, TownPlan plan, TownGrid grid, SolidIndex solids)
        {
            _map = map; _plan = plan; _grid = grid; _solids = solids;
            Fronts(); Things(); Stalls(); Talk(); Church(); Beggars();
        }

        public List<CrowdSpot> All { get; } = new List<CrowdSpot>();

        public static Quarter QuarterOf(double x, double z) =>
            Math.Abs(x) < 8 && z < -27 ? Quarter.Main : GameMath.Distance(x, z, 0, 0) < 33 ? Quarter.Square : z > -9 && z < 4 ? x > 0 ? Quarter.East : Quarter.West : Quarter.Lanes;

        public static bool IsShopFront(double x, double z) { foreach ((double sx, double sz) in Shops) if (GameMath.Distance(x, z, sx, sz) < (Math.Abs(sx) < 30 && Math.Abs(sx) > 20 ? 7.5 : 4.6)) return true; return false; }

        private bool TryGive(SpotKind kind, double x, double z, double yaw, double within, double apart, out CrowdSpot spot, int most = 1, int room = 1)
        {
            spot = null!;
            if (!_grid.TryNearest(x, z, out GroundPoint at, within, room, (px, pz) => _plan.IsGivenOut(px, pz, most > 1 ? 1.9 : 1.1) || IsNear(px, pz, apart) || _grid.IsLittered(px, pz) || IsShopFront(px, pz))) return false;
            spot = Give(kind, at, yaw, most);
            return true;
        }

        private CrowdSpot Give(SpotKind kind, GroundPoint at, double yaw, int most = 1)
        {
            var s = new CrowdSpot { Kind = kind, At = at, Yaw = GameMath.WrapAngle(yaw), Quarter = QuarterOf(at.X, at.Z), Most = most };
            s.IsSheltered = kind == SpotKind.Lean || kind == SpotKind.Window || kind == SpotKind.Doorstep || kind == SpotKind.Stall || kind == SpotKind.Pew || (Math.Abs(at.X) < 5.4 && at.Z > -68 && at.Z < -56) || (Math.Abs(at.X) < 6 && at.Z > 14 && at.Z < 24);
            _given.Add(at); All.Add(s);
            return s;
        }

        private bool IsNear(double x, double z, double apart) { foreach (GroundPoint g in _given) if (g.DistanceTo(x, z) < apart) return true; return false; }

        /// <summary>Along the walls of houses: to lean where the wall is free, to board up a window, and to scrub or sweep one's own step.</summary>
        private void Fronts()
        {
            foreach (HouseDoor d in _plan.Houses)
            {
                double w = d.House.Sizes["w"], depth = d.House.Sizes["d"];
                int found = 0;
                if (!IsShopFront(d.Sill.X, d.Sill.Z))
                {
                    for (double along = -w / 2 + 0.8; along < w / 2 - 0.7 && found < 2; along += 0.55)
                    {
                        if (Math.Abs(along - d.Along) < 1.35) continue;
                        // As close to the wall as a body gets. The wall itself has to be right behind them.
                        for (double off = 0.40; off < 0.85; off += 0.06)
                        {
                            GroundPoint p = GroundPoint.FromLocal(d.House.X, d.House.Z, d.Yaw, along, depth / 2 + off);
                            if (_solids.IsBlocked(p.X, p.Z, 0.36)) continue;
                            GroundPoint wall = GroundPoint.FromLocal(p.X, p.Z, d.Yaw, 0, -0.46);
                            if (!_solids.IsBlocked(wall.X, wall.Z, 0.08) || _plan.IsGivenOut(p.X, p.Z, 1.2) || IsNear(p.X, p.Z, 2.4) || _grid.IsLittered(p.X, p.Z) || !_grid.TryNearest(p.X, p.Z, out _, 0.5, 1)) break;
                            Give(found == 1 && d.Number % 3 == 0 ? SpotKind.Window : SpotKind.Lean, p, found == 1 && d.Number % 3 == 0 ? d.Yaw + Math.PI : d.Yaw);
                            found++; along += 2.2;
                            break;
                        }
                    }
                }
                if (!d.IsUsable || IsShopFront(d.Step.X, d.Step.Z)) continue;
                GroundPoint step = GroundPoint.FromLocal(d.Step.X, d.Step.Z, d.Yaw, 0.15, 0.15);
                CrowdSpot s = Give(SpotKind.Doorstep, step, d.Yaw + Math.PI); s.Door = d.Number;
            }
        }

        private void Things()
        {
            foreach (Placement p in _map.Settlements)
            {
                if (GameMath.Distance(p.X, p.Z, 0, 0) > Gravehaven.WallRadius - 8) continue;
                GroundPoint Before(double off, double side = 0) => GroundPoint.FromLocal(p.X, p.Z, p.Yaw, side, off);
                GroundPoint at;
                switch (p.Kind)
                {
                    case "bench":
                        at = Before(0.60);
                        if (!_solids.IsBlocked(at.X, at.Z, 0.24) && !_plan.IsGivenOut(at.X, at.Z, 1) && _grid.TryNearest(at.X, at.Z, out _, 0.9, 1)) Give(SpotKind.Bench, at, p.Yaw);
                        break;
                    case "vigil": at = Before(1.25); TryGive(SpotKind.Shrine, at.X, at.Z, p.Yaw + Math.PI, 1, 1.4, out _); break;
                    case "notice": at = Before(1.5, 0.6); TryGive(SpotKind.Board, at.X, at.Z, p.Yaw + Math.PI, 1.5, 1, out _); at = Before(1.6, -0.6); TryGive(SpotKind.Board, at.X, at.Z, p.Yaw + Math.PI, 1.5, 1, out _); break;
                    case "woodpile": at = Before(1.35); TryGive(SpotKind.Chop, at.X, at.Z, p.Yaw + Math.PI, 1, 1.4, out _); break;
                    case "coffinwork": at = Before(1.3); TryGive(SpotKind.Carpenter, at.X, at.Z, p.Yaw + Math.PI, 1.5, 1.4, out _); break;
                    case "brazier":
                        for (int i = 0; i < 4; i++) { double a = i * GameMath.Tau / 4 + 0.6; if (TryGive(SpotKind.Brazier, p.X + StableMath.Sin(a) * 1.15, p.Z + StableMath.Cos(a) * 1.15, 0, 0.7, 1, out CrowdSpot b)) b.Yaw = GameMath.Heading(p.X - b.At.X, p.Z - b.At.Z); }
                        break;
                    case "m_fountain":
                        for (int i = 0; i < 10; i++) { double a = i * GameMath.Tau / 10 + 0.3; if (TryGive(SpotKind.Fountain, p.X + StableMath.Sin(a) * 4.1, p.Z + StableMath.Cos(a) * 4.1, 0, 1.6, 1.5, out CrowdSpot f)) f.Yaw = GameMath.Heading(p.X - f.At.X, p.Z - f.At.Z) + (i % 3 == 0 ? Math.PI : 0); }
                        break;
                    case "grave": case "cross": at = Before(1.1); if (p.Seed % 3 == 0) TryGive(SpotKind.Grave, at.X, at.Z, p.Yaw + Math.PI, 0.8, 2, out _); break;
                }
            }
        }

        private void Stalls()
        {
            foreach (MarketStall s in _plan.Stalls)
                foreach (double side in new[] { -1.25, 1.25 })
                {
                    GroundPoint at = GroundPoint.FromLocal(s.Stall.X, s.Stall.Z, s.Stall.Yaw, side, 1.55);
                    if (TryGive(SpotKind.Stall, at.X, at.Z, s.Stall.Yaw + Math.PI, 1, 0.9, out CrowdSpot c)) c.Yaw = GameMath.Heading(s.Stall.X - c.At.X, s.Stall.Z - c.At.Z);
                }
        }

        /// <summary>Beside the way and never on it, where two or three can stand and talk.</summary>
        private void Talk()
        {
            void Knot(double x, double z, double yaw) => TryGive(SpotKind.Talk, x, z, yaw, 2, 3.2, out _, 3, 3);
            for (int i = 0; i < 15; i++) Knot(i % 2 == 0 ? 3.0 : -3.0, -110 + i * 5.4, i * 1.3);
            for (int i = 0; i < 11; i++) foreach (int side in new[] { -1, 1 }) Knot(side * (39 + i * 5.2), i % 2 == 0 ? -1.4 : -4.6, i * 0.9 + side);
            for (int i = 0; i < 16; i++) { double a = i * GameMath.Tau / 16 + 0.25, r = i % 2 == 0 ? 8.4 : 13.5; Knot(StableMath.Sin(a) * r, StableMath.Cos(a) * r - 2, a); }
            for (int i = 0; i < 12; i++) Knot(-36 + i * 6.5, i % 2 == 0 ? 96 : 92, i * 1.1);
            for (int i = 0; i < 4; i++) foreach (int side in new[] { -1, 1 }) Knot(side * 55.5, 36 + i * 13, i * 1.7);
            for (int i = 0; i < 4; i++) foreach (int side in new[] { -1, 1 }) Knot(side * (34 + i * 7), -30, i * 0.8);
        }

        private void Church()
        {
            for (int row = 0; row < 5; row++) foreach (double x in new[] { -4.4, -3.1, 3.1, 4.4 }) TryGive(SpotKind.Pew, x, 45 + row * 4.2, 0, 1.2, 1.1, out _);
            for (int i = 0; i < 8; i++) TryGive(SpotKind.Steps, (i % 2 == 0 ? -1 : 1) * (0.7 + i / 2 * 1.25), 14.2 - i % 4 * 0.9, 0, 1.2, 1.05, out _);
        }

        /// <summary>Three who sit in the same place all day: by the door of the cathedral, under the archway, and where the drinkers come out.</summary>
        private void Beggars()
        {
            foreach ((double x, double z, double yaw) in new[] { (-3.6, 18.2, Math.PI), (3.5, -59.4, -Math.PI / 2), (-20.6, -24.2, 0.6) }) TryGive(SpotKind.Beggar, x, z, yaw, 3, 1.5, out _);
        }
    }
}
