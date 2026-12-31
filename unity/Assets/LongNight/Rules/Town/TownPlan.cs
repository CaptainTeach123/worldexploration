#nullable enable
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace LongNight.Rules
{
    /// <summary>A street lamp and where somebody stands to light it.</summary>
    public sealed class StreetLamp
    {
        internal StreetLamp(Placement lamp) => Lamp = lamp;
        public Placement Lamp { get; }
        internal GroundPoint Stand { get; set; }
    }

    /// <summary>A market stall, the place behind it, and the place before it.</summary>
    public sealed class MarketStall
    {
        internal MarketStall(Placement stall) => Stall = stall;
        public Placement Stall { get; }
        internal GroundPoint Behind { get; set; }
        internal GroundPoint Before { get; set; }
    }

    /// <summary>
    /// What Gravehaven offers to those who live there: lamps, doors, stalls, wells and open ground, found once on the
    /// map and numbered. Every client that has the same map has the same numbers. Lists are cheap to make. The open
    /// ground and the timetables take part of a second, and are only made where the town is simulated.
    /// </summary>
    public sealed class TownPlan
    {
        private static readonly ConditionalWeakTable<WorldMap, TownPlan> Known = new ConditionalWeakTable<WorldMap, TownPlan>();
        private readonly WorldMap _map;
        private readonly List<GroundPoint> _taken = new List<GroundPoint>();

        private TownPlan(WorldMap map)
        {
            _map = map;
            var lamps = new List<StreetLamp>();
            var houses = new List<HouseDoor>();
            var stalls = new List<MarketStall>();
            foreach (Placement p in map.Settlements)
            {
                if (GameMath.Distance(p.X, p.Z, 0, 0) > Gravehaven.WallRadius) continue;
                switch (p.Kind)
                {
                    case "house": houses.Add(new HouseDoor(houses.Count, p)); break;
                    case "lamp": lamps.Add(new StreetLamp(p)); break;
                    case "stall": case "m_stallfood": case "m_stallcloth": stalls.Add(new MarketStall(p)); break;
                }
            }
            Lamps = lamps; Houses = houses; Stalls = stalls;
        }

        internal WorldMap Map => _map;
        public IReadOnlyList<StreetLamp> Lamps { get; }
        public IReadOnlyList<HouseDoor> Houses { get; }
        public IReadOnlyList<MarketStall> Stalls { get; }
        internal TownGrid Grid { get; private set; } = null!;
        /// <summary>Everybody's day. Made once for each map, because it gives out the places to stand.</summary>
        internal IReadOnlyList<Timetable> Timetables { get; private set; } = Array.Empty<Timetable>();

        /// <summary>Finds the open ground, the places beside lamps, stalls and doors, and everybody's day. Only the first call does anything.</summary>
        internal TownPlan WithPeople()
        {
            lock (_taken)
            {
                if (Grid != null) return this;
                Grid = new TownGrid(new SolidIndex(_map), 0, 0, Gravehaven.WallRadius - 5, Gravehaven.SpawnX, Gravehaven.SpawnZ, ShopRoom.In(_map));
                Grid.Strew(Litter.InTown);
                foreach (HouseDoor d in Houses) d.IsUsable = Grid.IsOpen(d.Step.X, d.Step.Z) && Grid.IsClear(d.Step, GroundPoint.FromLocal(d.Step.X, d.Step.Z, d.Yaw, 0, 1.1));
                // From the side of the street, which is the side with room.
                foreach (StreetLamp l in Lamps) l.Stand = Grid.TryNearest(l.Lamp.X, l.Lamp.Z, out GroundPoint stand, 4, 2) || Grid.TryNearest(l.Lamp.X, l.Lamp.Z, out stand, 8, 1) ? stand : new GroundPoint(l.Lamp.X, l.Lamp.Z);
                foreach (MarketStall s in Stalls) { s.Behind = Beside(s.Stall, -1.45); s.Before = Beside(s.Stall, 1.6); }
                Timetables = new Residents(_map, this).Timetables;
                return this;
            }
        }

        /// <summary>The plan of a map, worked out at most once.</summary>
        public static TownPlan Of(WorldMap map)
        {
            lock (Known)
            {
                if (Known.TryGetValue(map, out TownPlan? plan)) return plan;
                Known.Add(map, plan = new TownPlan(map));
                return plan;
            }
        }

        private GroundPoint Beside(Placement p, double z)
        {
            GroundPoint want = GroundPoint.FromLocal(p.X, p.Z, p.Yaw, 0, z);
            return Reserve(want.X, want.Z, 1);
        }

        /// <summary>
        /// The nearest open ground to a place that was named by eye, at an arm's length from every other place that was
        /// given out, so that no two people are ever sent to stand in one another.
        /// </summary>
        internal GroundPoint Reserve(double x, double z, int room = 1, double apart = 1.15)
        {
            GroundPoint found = default;
            // More things may be placed in the city later. Then people make do with less room, or go a little further.
            bool isFound = Grid.TryNearest(x, z, out found, 5, room, (px, pz) => IsTaken(px, pz, apart) || Grid.IsLittered(px, pz)) || Grid.TryNearest(x, z, out found, 14, 1, (px, pz) => IsTaken(px, pz, apart * 0.75));
            if (!isFound) throw new InvalidOperationException($"There is no room to stand near {x:0.0}, {z:0.0}.");
            _taken.Add(found);
            return found;
        }

        /// <summary>A place to stand opposite somebody, at the distance at which people talk.</summary>
        internal GroundPoint ReserveNear(GroundPoint other, double least, double most)
        {
            for (double r = least; r <= most + 0.01; r += 0.14)
                for (int i = 0; i < 16; i++)
                {
                    double a = i * GameMath.Tau / 16 + 0.9;
                    var p = new GroundPoint(other.X + StableMath.Sin(a) * r, other.Z + StableMath.Cos(a) * r);
                    if (!Grid.IsOpen(p.X, p.Z) || Grid.IsLittered(p.X, p.Z) || IsTaken(p.X, p.Z, 1.1) || !Grid.IsClear(p, other)) continue;
                    _taken.Add(p);
                    return p;
                }
            return Reserve(other.X, other.Z, 1);
        }

        /// <summary>Somebody with a name stands here at some hour.</summary>
        internal bool IsGivenOut(double x, double z, double apart) => IsTaken(x, z, apart);

        private bool IsTaken(double x, double z, double apart)
        {
            foreach (GroundPoint t in _taken) if (t.DistanceTo(x, z) < apart) return true;
            return false;
        }
    }
}
