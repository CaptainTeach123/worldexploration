#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// Finds a way on foot from anywhere to anywhere. Inside the walls it searches the open ground of the city, which is
    /// worked out once from the real solids. Beyond the gate it goes to the road, along it, and off it again.
    /// Making one takes a part of a second, and it keeps working memory, so it belongs to a thread of its own.
    /// </summary>
    public sealed class Ways
    {
        /// <summary>The city, its walls, and the first steps before the gate.</summary>
        private const double CityReach = 136;
        /// <summary>Where a way passes from the city to the road.</summary>
        private static readonly GroundPoint Outside = new GroundPoint(Gravehaven.GateX, Gravehaven.GateZ - 10);
        /// <summary>Beyond every tower.</summary>
        private const double RoundTheWalls = 134;
        private const double Body = 0.42;
        /// <summary>As far as the search for a way through a wood reaches, and how much ground is looked at for it.</summary>
        private const double Near = 52, ClearingReach = 66;

        private readonly WorldMap _map;
        private readonly SolidIndex _solids;
        private readonly TownGrid _city;
        /// <summary>The ground about the walker and that about the goal, kept while they serve.</summary>
        private Clearing? _here, _there;
        private readonly List<GroundPoint> _leg = new List<GroundPoint>();

        /// <param name="map">Not to be used by any other thread from now on.</param>
        public Ways(WorldMap map)
        {
            _map = map; _solids = new SolidIndex(map);
            _city = new TownGrid(_solids, 0, 0, CityReach, Gravehaven.SpawnX, Gravehaven.SpawnZ);
            _city.Strew(Litter.InTown);
        }

        /// <summary>Open ground round one place beyond the walls, in the same small cells as the city.</summary>
        private sealed class Clearing
        {
            public readonly TownGrid Grid;
            private readonly GroundPoint _middle;
            public Clearing(SolidIndex solids, GroundPoint middle) { _middle = middle; Grid = new TownGrid(solids, middle.X, middle.Z, ClearingReach, middle.X, middle.Z); }
            public bool Holds(GroundPoint p) => _middle.DistanceTo(p) < ClearingReach - 3;
        }

        private static bool IsInCity(double x, double z) => GameMath.Distance(x, z, 0, 0) < Gravehaven.WallRadius + 2;

        /// <summary>The nearest place to stand, a few steps away at most.</summary>
        public bool TryStand(GroundPoint want, out GroundPoint found, double within = 3.5)
        {
            found = want;
            if (IsInCity(want.X, want.Z)) return _city.TryNearest(want.X, want.Z, out found, within, 1);
            for (double r = 0; r <= within + 2; r += 0.75)
                for (int i = 0; i < (r == 0 ? 1 : 12); i++)
                {
                    double x = want.X + StableMath.Sin(i * GameMath.Tau / 12) * r, z = want.Z + StableMath.Cos(i * GameMath.Tau / 12) * r;
                    if (_solids.IsBlocked(x, z, Body) || !IsLand(x, z)) continue;
                    found = new GroundPoint(x, z);
                    return true;
                }
            return false;
        }

        /// <summary>The land goes on without end, and the map does not.</summary>
        private static bool IsLand(double x, double z) => Math.Abs(x) < 768 && z > -5000 && z < 256;

        /// <summary>
        /// Fills <paramref name="path"/> with the corners of a way, beginning with where it starts. It ends at the nearest
        /// place to the goal where somebody can stand. False when nobody can walk there.
        /// </summary>
        public bool TryFind(GroundPoint from, GroundPoint goal, List<GroundPoint> path)
        {
            path.Clear();
            if (!TryStand(goal, out GroundPoint to, 6)) return false;
            path.Add(from);
            bool starts = IsInCity(from.X, from.Z), ends = IsInCity(to.X, to.Z);
            if (starts) return ends ? Cross(from, to, path) : Cross(from, Outside, path) && Travel(Outside, to, path);
            return ends ? Travel(from, Outside, path) && Cross(Outside, to, path) : Travel(from, to, path);
        }

        private bool Cross(GroundPoint from, GroundPoint to, List<GroundPoint> path)
        {
            if (!_city.TryFind(from.X, from.Z, to, _leg)) return false;
            path.AddRange(_leg);
            return true;
        }

        /// <summary>Through open country, by the road if it is further than a stone's throw.</summary>
        private bool Travel(GroundPoint from, GroundPoint to, List<GroundPoint> path)
        {
            if (from.DistanceTo(to) < Near && Walk(from, to)) { path.AddRange(_leg); return true; }
            Road road = _map.Terrain.Road;
            double least = AlongAt(Outside), a = Math.Max(least, Nearest(from)), b = Math.Max(least, Nearest(to));
            RoadPoint on = road.At(a), off = road.At(b);
            Reach(from, new GroundPoint(on.X, on.Z), path);
            int step = b < a ? -1 : 1;
            for (double s = a + step * 4; (b - s) * step > 0; s += step * 4) { RoadPoint p = road.At(s); path.Add(new GroundPoint(p.X, p.Z)); }
            path.Add(new GroundPoint(off.X, off.Z));
            Reach(new GroundPoint(off.X, off.Z), to, path);
            return true;
        }

        /// <summary>Between the road and a place beside it. In the depth of the woods nobody knows a way, so there it is only a direction.</summary>
        private void Reach(GroundPoint from, GroundPoint to, List<GroundPoint> path)
        {
            if (from.DistanceTo(to) < 1.5) { path.Add(to); return; }
            if (from.DistanceTo(to) < Near && Walk(from, to)) { path.AddRange(_leg); return; }
            GoRound(from, to, path);
            path.Add(to);
        }

        /// <summary>Whoever stands behind the city is led round its walls and not through them.</summary>
        private static void GoRound(GroundPoint from, GroundPoint to, List<GroundPoint> path)
        {
            double dx = to.X - from.X, dz = to.Z - from.Z, t = GameMath.Clamp(-(from.X * dx + from.Z * dz) / Math.Max(1e-6, dx * dx + dz * dz));
            if (GameMath.Distance(from.X + dx * t, from.Z + dz * t, 0, 0) > Gravehaven.WallRadius + 6) return;
            double a = GameMath.Heading(from.X, from.Z), b = GameMath.Heading(to.X, to.Z), turn = GameMath.WrapAngle(b - a);
            int parts = Math.Max(1, (int)Math.Ceiling(Math.Abs(turn) / 0.12));
            for (int i = 1; i < parts; i++) { double at = a + turn * i / parts; path.Add(new GroundPoint(StableMath.Sin(at) * RoundTheWalls, StableMath.Cos(at) * RoundTheWalls)); }
        }

        /// <summary>Round trunks and stones and through doors, into <see cref="_leg"/>. False when there is no such way nearby.</summary>
        private bool Walk(GroundPoint from, GroundPoint to)
        {
            foreach (Clearing? known in new[] { _here, _there })
                if (known != null && known.Holds(from) && known.Holds(to) && known.Grid.TryFind(from.X, from.Z, to, _leg)) return true;
            if (!TryStand(from, out GroundPoint middle)) return false;
            _there = _here;
            _here = new Clearing(_solids, middle);
            if (_here.Grid.TryFind(from.X, from.Z, to, _leg)) return true;
            // A door may be so narrow that only a careful person fits through. Then the way ends before it, or begins there.
            _there = new Clearing(_solids, TryStand(to, out GroundPoint end) ? end : middle);
            return _there.Grid.TryFind(from.X, from.Z, to, _leg) || (_here.Grid.TryNearest(to.X, to.Z, out GroundPoint door, 9, 1) && _here.Grid.TryFind(from.X, from.Z, door, _leg));
        }

        /// <summary>The place on the road that is nearest, from however far away.</summary>
        private double Nearest(GroundPoint p)
        {
            if (_map.Terrain.Road.TryNearest(p.X, p.Z, out RoadHit hit)) return hit.Along;
            double best = double.PositiveInfinity, along = 0;
            foreach (ref readonly Road.Node n in _map.Terrain.Road.Nodes)
            {
                double d = GameMath.Distance(n.X, n.Z, p.X, p.Z);
                if (d < best) { best = d; along = n.Along; }
            }
            return along;
        }

        private double AlongAt(GroundPoint p) { _map.Terrain.Road.TryNearest(p.X, p.Z, out RoadHit hit); return hit.Along; }
    }
}
