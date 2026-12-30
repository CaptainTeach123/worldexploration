#nullable enable
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace LongNight.Rules
{
    /// <summary>A street lamp and where somebody stands to light it.</summary>
    public sealed class StreetLamp
    {
        internal StreetLamp(Placement lamp, GroundPoint stand) { Lamp = lamp; Stand = stand; }
        public Placement Lamp { get; }
        public GroundPoint Stand { get; }
    }

    /// <summary>A market stall, the place behind it, and the place before it.</summary>
    public sealed class MarketStall
    {
        internal MarketStall(Placement stall, GroundPoint behind, GroundPoint before) { Stall = stall; Behind = behind; Before = before; }
        public Placement Stall { get; }
        public GroundPoint Behind { get; }
        public GroundPoint Before { get; }
    }

    /// <summary>
    /// What Gravehaven offers to those who live there: lamps, doors, stalls, wells and open ground, found once on the
    /// map and numbered. Every client that has the same map has the same numbers.
    /// </summary>
    public sealed class TownPlan
    {
        private static readonly ConditionalWeakTable<WorldMap, TownPlan> Known = new ConditionalWeakTable<WorldMap, TownPlan>();
        private readonly List<GroundPoint> _taken = new List<GroundPoint>();

        private TownPlan(WorldMap map)
        {
            var solids = new SolidIndex(map);
            Grid = new TownGrid(solids, 0, 0, Gravehaven.WallRadius - 5, Gravehaven.SpawnX, Gravehaven.SpawnZ);
            var lamps = new List<StreetLamp>();
            var houses = new List<HouseDoor>();
            var stalls = new List<MarketStall>();
            foreach (Placement p in map.Settlements)
            {
                if (GameMath.Distance(p.X, p.Z, 0, 0) > Gravehaven.WallRadius) continue;
                switch (p.Kind)
                {
                    case "house":
                        var door = new HouseDoor(houses.Count, p);
                        door.IsUsable = Grid.IsOpen(door.Step.X, door.Step.Z) && Grid.IsClear(door.Step, GroundPoint.FromLocal(door.Step.X, door.Step.Z, door.Yaw, 0, 1.1));
                        houses.Add(door);
                        break;
                    case "lamp":
                        // From the side of the street, which is the side with room.
                        if (Grid.TryNearest(p.X, p.Z, out GroundPoint stand, 3, 2)) lamps.Add(new StreetLamp(p, stand));
                        break;
                    case "stall": case "m_stallfood": case "m_stallcloth":
                        stalls.Add(new MarketStall(p, Beside(p, -1.45), Beside(p, 1.6)));
                        break;
                }
            }
            Lamps = lamps; Houses = houses; Stalls = stalls;
        }

        public IReadOnlyList<StreetLamp> Lamps { get; }
        public IReadOnlyList<HouseDoor> Houses { get; }
        public IReadOnlyList<MarketStall> Stalls { get; }
        internal TownGrid Grid { get; }
        /// <summary>Everybody's day. Made once for each map, because it gives out the places to stand.</summary>
        internal IReadOnlyList<Timetable> Timetables { get; private set; } = Array.Empty<Timetable>();

        /// <summary>The plan of a map, worked out at most once.</summary>
        public static TownPlan Of(WorldMap map)
        {
            lock (Known)
            {
                if (Known.TryGetValue(map, out TownPlan? plan)) return plan;
                Known.Add(map, plan = new TownPlan(map));
                plan.Timetables = new Residents(map, plan).Timetables;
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
            if (!Grid.TryNearest(x, z, out GroundPoint found, 5, room, (px, pz) => IsTaken(px, pz, apart))) throw new InvalidOperationException($"There is no room to stand near {x:0.0}, {z:0.0}.");
            _taken.Add(found);
            return found;
        }

        private bool IsTaken(double x, double z, double apart)
        {
            foreach (GroundPoint t in _taken) if (t.DistanceTo(x, z) < apart) return true;
            return false;
        }
    }
}
