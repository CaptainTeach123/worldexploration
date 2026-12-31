#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;

namespace LongNight.Session
{
    public enum GoalKind { Errand, WayOut, House, Place, Own }

    /// <summary>Somewhere that a traveller wants to go.</summary>
    public sealed class Goal
    {
        public Goal(GoalKind kind, string id, string name, GroundPoint at, string sign = "", GroundPoint? roof = null)
        {
            Kind = kind; Id = id; Name = name; At = at; Sign = sign; Roof = roof;
        }

        public GoalKind Kind { get; }
        public string Id { get; }
        public string Name { get; }
        public GroundPoint At { get; }
        /// <summary>The drawing that stands for it on the map, or nothing.</summary>
        public string Sign { get; }
        /// <summary>The middle of the house, where that is known. The goal itself is its door step.</summary>
        public GroundPoint? Roof { get; }
        /// <summary>Beyond the walls of the city, so that the gate has to be open.</summary>
        public bool IsOutside => GameMath.Distance(At.X, At.Z, 0, 0) > Gravehaven.WallRadius;
        /// <summary>The way to it from here leads through the gate.</summary>
        public bool NeedsGate(double x, double z) => Id == "gate" || IsOutside != GameMath.Distance(x, z, 0, 0) > Gravehaven.WallRadius;

        public override string ToString() => $"{Name} at {At}";
    }

    /// <summary>
    /// The places that have a name on the map. The rules know only some targets of the expedition, and the recordings hold
    /// them to that, so the rest is worked out here from what ends each stage: whom to speak with, or the gate to leave by.
    /// </summary>
    public sealed class Goals
    {
        /// <summary>Just beyond the arch, where the city ends.</summary>
        public static readonly GroundPoint Threshold = new GroundPoint(Gravehaven.GateX, Gravehaven.GateZ - 5);
        /// <summary>Within the arch, for whoever comes home.</summary>
        public static readonly GroundPoint Within = new GroundPoint(Gravehaven.GateX, Gravehaven.GateZ + 8);

        /// <summary>What is looked for keeps its secret until somebody has seen it.</summary>
        private static readonly Dictionary<string, string> Unseen = new Dictionary<string, string>(StringComparer.Ordinal) { ["wagon"] = "Signs of the caravan", ["caravan"] = "The rest of the caravan" };

        private readonly WorldMap _map;
        private readonly Dictionary<string, PersonInfo> _people = new Dictionary<string, PersonInfo>(StringComparer.Ordinal);
        private readonly List<Goal> _houses = new List<Goal>(), _places = new List<Goal>();

        public Goals(WorldMap map)
        {
            _map = map;
            foreach (PersonInfo p in People.In(map)) _people[p.Id] = p;
            WayOut = new Goal(GoalKind.WayOut, "gate", "The north gate", Threshold, "gate");
            House("apothecary", "Apothecary", "yarrow", ShopId.Apothecary);
            House("smith", "Harrow Smithy", "anvil", ShopId.Smith);
            House("innkeep", "The Drowned Lantern", "tankard", ShopId.Innkeep);
            House("baker", "Marthe’s bakery", "pretzel", ShopId.Baker);
            House("merchant", "Reeve, general goods", "sack", ShopId.Merchant);
            House("pawnbroker", "Quill, pledges", "scales", ShopId.Pawnbroker);
            House("chandler", "Tallow, chandler", "candle", ShopId.Chandler);
            House("warden_captain", "Guild of Wardens", "shield", null);
            House("priest", "Cathedral of the Lamp Unfailing", "lamp", null);
            foreach (Landmark l in map.Landmarks)
                if (l.Id != "gravehaven") _places.Add(new Goal(GoalKind.Place, l.Id, l.Name, PlaceOf(l), SignOf(l.Id)));

            void House(string keeper, string name, string sign, ShopId? shop)
            {
                // Whoever keeps a shop is in it, so the way leads to the door step and not to where he would stand in a world without rooms.
                ShopRoom? room = null;
                if (shop != null) foreach (ShopRoom r in ShopRoom.In(map)) if (r.Shop == shop) room = r;
                if (room == null && !_people.ContainsKey(keeper)) return;
                GroundPoint at = room != null ? room.Doorstep : new GroundPoint(_people[keeper].X, _people[keeper].Z);
                _houses.Add(new Goal(GoalKind.House, keeper, name, at, sign, room == null ? (GroundPoint?)null : new GroundPoint(room.House.X, room.House.Z)));
                Shops.Add(shop);
            }
        }

        public Goal WayOut { get; }
        /// <summary>Shops and great houses of the city, shops at their door step, the others where whoever keeps them stands.</summary>
        public IReadOnlyList<Goal> Houses => _houses;
        /// <summary>The shop of each of <see cref="Houses"/>, by whose number the town says whether it is open.</summary>
        public List<ShopId?> Shops { get; } = new List<ShopId?>();
        /// <summary>What lies along the road, in its order.</summary>
        public IReadOnlyList<Goal> Places => _places;

        /// <summary>Where the present stage leads, or null when it leads nowhere.</summary>
        /// <param name="target">The target that the server sent, for stages that this does not know.</param>
        public Goal? OfStage(int stage, string title, GroundPoint? target)
        {
            ExpeditionStage s = Expedition.Get(stage);
            string id = "stage" + stage;
            switch (s.Until.Kind)
            {
                case TriggerKind.Talk when _people.TryGetValue(s.Until.Subject, out PersonInfo? who):
                    return new Goal(GoalKind.Errand, s.Until.Subject, who.Name, new GroundPoint(who.X, who.Z), "seal");
                case TriggerKind.Leave when s.Until.Subject == "gravehaven":
                    return new Goal(GoalKind.Errand, "gate", WayOut.Name, Threshold, "gate");
            }
            Landmark? l = s.Landmark == null ? null : _map.FindLandmark(s.Landmark);
            if (l != null) return new Goal(GoalKind.Errand, id, Unseen.TryGetValue(l.Id, out string? words) ? words : l.Name, PlaceOf(l), "seal");
            return target is GroundPoint at ? new Goal(GoalKind.Errand, id, title, at, "seal") : null;
        }

        /// <summary>
        /// The captain keeps her post by day and sleeps for the second half of the night. The hours are those of
        /// <c>Residents</c>.
        /// </summary>
        public static bool IsAbed(Goal goal, double time, DayCycle cycle)
        {
            if (goal.Id != "warden_captain") return false;
            double s = time * cycle.Length;
            return s >= Hour.Night(0.45).In(cycle) || s < Hour.Dawn(0.15).In(cycle);
        }

        /// <summary>The middle of the abbey lies inside its church. Whoever goes there wants the end of the road.</summary>
        private GroundPoint PlaceOf(Landmark l)
        {
            if (l.Id != "abbey") return new GroundPoint(l.X, l.Z);
            RoadPoint end = _map.Terrain.Road.At(_map.Terrain.Road.Length);
            return new GroundPoint(end.X, end.Z);
        }

        private static string SignOf(string id)
        {
            if (id.StartsWith("camp", StringComparison.Ordinal)) return "fire";
            switch (id)
            {
                case "lastlight": return "lamp";
                case "cottage": return "cottage";
                case "wagon": case "caravan": return "wheel";
                case "bridge": return "bridge";
                case "stones": return "stones";
                case "chapel": case "abbey": return "church";
                default: return "seal";
            }
        }
    }
}
