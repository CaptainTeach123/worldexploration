#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>The landmarks between the city and the abbey. All are placed relative to the road, so that they stay reachable.</summary>
    internal sealed class Wychwood
    {
        private readonly LandTerrain _terrain;
        private readonly Rng _random;

        public Wychwood(LandTerrain terrain)
        {
            _terrain = terrain;
            Plan = new SitePlan(4242, 0, 0, terrain.Height);
            _random = Plan.Random;

            LastLight();
            Camp(1050, 17);
            Cottage();
            Wagon();
            Camp(2360, -16);
            Bridge();
            Camp(terrain.Bridge.Along + 170, 18);
            Stones();
            Chapel();
            Caravan();
            Camp(5450, 15);
            Ruins();
            Territories = MakeTerritories();
        }

        public SitePlan Plan { get; }
        public List<Landmark> Landmarks { get; } = new List<Landmark>();
        public List<ClueSpot> Clues { get; } = new List<ClueSpot>();
        public List<GatherSpot> Gather { get; } = new List<GatherSpot>();
        public List<Territory> Territories { get; }

        /// <summary>A shrine marks the last ground that the city's wards can reach.</summary>
        private void LastLight()
        {
            Wayside at = Mark("lastlight", "Last-Light Shrine", 430, 8, 7);
            Plan.Put("shrine", at.X, at.Z, at.Yaw);
            AddClue("shrine_rule", at.Local(0, 1.6));
            Plan.Lights.Add(new LightSpot(at.X + StableMath.Sin(at.Yaw) * 0.5, _terrain.Height(at.X, at.Z) + 1.7, at.Z + StableMath.Cos(at.Yaw) * 0.5, 1, 0.6, 0.25, 9, 9, LightKind.Candle));
            AddGather(new GroundPoint(at.X + 3, at.Z + 1), ItemId.Rowan, 2);
        }

        private void Cottage()
        {
            Wayside at = Mark("cottage", "Widow Aske's Cottage", 1480, 27, 15);
            Plan.Put("cottage", at.X, at.Z, at.Yaw, new Sizes { ["w"] = 7, ["d"] = 6 });
            Plan.Put("well", at.Local(6, 3));
            Plan.Put("crates", at.Local(-6, 2));
            GroundPoint grave = at.Local(5.5, -6);
            Plan.Put("grave", grave, at.Yaw);
            Plan.Put("grave", grave.X + 1.4, grave.Z, at.Yaw + 0.1);
            AddClue("aske_diary", at.Local(1, -1.4));
            AddGather(at.Local(-5, 6), ItemId.Rowan, 3);
        }

        private void Wagon()
        {
            Wayside at = Mark("wagon", "Broken Wagon", 2060, 5, 8);
            Plan.Put("wagon", at.X, at.Z, at.Yaw + 1.2, new Sizes { ["broken"] = 1 });
            Plan.Put("crates", at.Local(2.5, -1.5), 0.4);
            AddClue("wagon_ledger", at.Local(-1.9, 1.8));
            AddGather(at.Local(3, 2), ItemId.Wood, 3);
        }

        private void Bridge()
        {
            BridgeSite b = _terrain.Bridge;
            Plan.Placements.Add(new Placement("bridge", b.X, b.Y, b.Z, b.Yaw, 1, 5));
            Landmarks.Add(new Landmark("bridge", "Toll Bridge on the Marrow", b.X, b.Z, 26, b.Along));
            Wayside stone = _terrain.Road.Beside(b.Along - 30, 5.5);
            Plan.Put("cross", stone.X, stone.Z, stone.Yaw, scale: 1.3);
            AddClue("bridge_stone", new GroundPoint(stone.X + StableMath.Sin(stone.Yaw) * 1.1, stone.Z + StableMath.Cos(stone.Yaw) * 1.1));
        }

        private void Stones()
        {
            Wayside at = Mark("stones", "The Nine Reproaches", 3650, 38, 17);
            for (int i = 0; i < 9; i++)
            {
                double a = i / 9.0 * Math.PI * 2;
                Plan.Put("stone", at.Local(StableMath.Sin(a) * 10, StableMath.Cos(a) * 10), at.Yaw + a, scale: _random.Range(0.75, 1.3));
            }
            Plan.Put("oldoak", at.X, at.Z, 0.4, scale: 1.15);
            AddClue("stones_carving", at.Local(4.5, 7.4));
        }

        private void Chapel()
        {
            Wayside at = Mark("chapel", "Chapel of the Unanswered", 4180, 34, 30);
            Plan.Put("church", at.Local(0, 8), at.Yaw, new Sizes { ["naveW"] = 7, ["aisleW"] = 0.6, ["bays"] = 4, ["bay"] = 5, ["aisleH"] = 7, ["naveH"] = 7, ["towerH"] = 0, ["towers"] = 0, ["ruin"] = 1, ["door"] = 2.6 });
            for (int i = 0; i < 7; i++)
            {
                double x = _random.Range(8, 18), z = _random.Range(-16, 6);
                Plan.Put(i % 3 != 0 ? "grave" : "cross", at.Local(x, z), at.Yaw + _random.Range(-0.3, 0.3));
            }
            AddClue("chapel_record", at.Local(0, -14));
            AddGather(at.Local(-3, 0), ItemId.Wood, 3);
            AddGather(at.Local(-8, 8), ItemId.Rowan, 3);
        }

        private void Caravan()
        {
            Wayside at = Mark("caravan", "The Caravan Camp", 4880, 24, 16);
            Plan.Put("wagon", at.Local(-6, -2), at.Yaw + 0.7, new Sizes { ["broken"] = 1 });
            Plan.Put("wagon", at.Local(5, -5), at.Yaw + 2.2, new Sizes { ["broken"] = 1 });
            Plan.Put("wagon", at.Local(1, 6), at.Yaw + 1.4, new Sizes { ["broken"] = 1 });
            Plan.Put("tent", at.Local(-1, -7), at.Yaw, new Sizes { ["torn"] = 1 });
            Plan.Put("crates", at.Local(3.5, 1), 1);
            Plan.Put("log", at.Local(-3.5, 3), 1);
            AddClue("caravan_journal", at.Local(0, -0.6));
            AddGather(at.Local(4, 4), ItemId.Wood, 4);
        }

        /// <summary>An old campsite with wood nearby.</summary>
        private void Camp(double along, double offset)
        {
            Wayside at = Mark(FormattableString.Invariant($"camp{along}"), "Old campsite", along, offset, 9);
            for (int i = 0; i < 3; i++)
            {
                double a = 0.6 + i * 2.1;
                Plan.Put("log", at.Local(StableMath.Sin(a) * 3.4, StableMath.Cos(a) * 3.4), at.Yaw + a);
            }
            for (int i = 0; i < 4; i++)
            {
                double x = _random.Range(-9, 9), z = _random.Range(-10, 6);
                AddGather(at.Local(x, z), ItemId.Wood, 2);
            }
        }

        /// <summary>Ruins and old giants between the landmarks.</summary>
        private void Ruins()
        {
            for (double s = 760; s < 5700; s += _random.Range(70, 150))
            {
                if (Landmarks.Exists(p => Math.Abs(p.Along - s) < 45)) continue;
                double distance = _random.Range(9, 22), side = _random.Next() < 0.5 ? -1 : 1;
                Wayside at = _terrain.Road.Beside(s, distance * side);
                if (_terrain.RiverDistance(at.X, at.Z) < 26) continue;
                double roll = _random.Next();
                if (roll < 0.5)
                {
                    double yaw = _random.Next() * 6;
                    Plan.Put("oldoak", at.X, at.Z, yaw, scale: _random.Range(0.8, 1.2));
                }
                else if (roll < 0.8)
                {
                    Plan.Put("ruinwall", at.X, at.Z, at.Yaw + _random.Range(-0.5, 0.5));
                    Plan.Put("ruinwall", at.X + 2.4, at.Z - 3, at.Yaw + 1.5, scale: 0.8);
                }
                else Plan.Put("cross", at.X, at.Z, at.Yaw, scale: 1.2);
                if (_random.Next() < 0.55)
                {
                    double x = at.X + _random.Range(-3, 3), z = at.Z + _random.Range(-3, 3);
                    AddGather(new GroundPoint(x, z), _random.Next() < 0.75 ? ItemId.Wood : ItemId.Rowan, 2);
                }
            }
        }

        private List<Territory> MakeTerritories() => new List<Territory>
        {
            Ground("hound_edge", CreatureKind.Hound, 1500, 60, 520), Ground("hound_marrow", CreatureKind.Hound, 2950, -60, 460), Ground("hound_pass", CreatureKind.Hound, 5050, 60, 480),
            // A steady traveller meets nightfall between here and the crag, so the moor must be inhabited.
            Ground("hound_moor", CreatureKind.Hound, 5850, -50, 620), Ground("hound_crag", CreatureKind.Hound, 6500, 50, 420), Ground("voice_moor", CreatureKind.Voice, 6050, 60, 640),
            Ground("warden_stones", CreatureKind.Warden, 3650, 45, 210), Ground("warden_deep", CreatureKind.Warden, 2250, -70, 170),
            Ground("voice_cottage", CreatureKind.Voice, 1750, 60, 380), Ground("voice_chapel", CreatureKind.Voice, 4300, 70, 520),
        };

        private Territory Ground(string id, CreatureKind creature, double along, double offset, double radius)
        {
            Wayside at = _terrain.Road.Beside(along, offset);
            return new Territory(id, creature, at.X, at.Z, radius);
        }

        private Wayside Mark(string id, string name, double along, double offset, double radius)
        {
            Wayside at = _terrain.Road.Beside(along, offset);
            Landmarks.Add(new Landmark(id, name, at.X, at.Z, radius, along));
            return at;
        }

        private void AddClue(string id, GroundPoint at) => Clues.Add(new ClueSpot(id, at.X, at.Z));
        private void AddGather(GroundPoint at, ItemId item, int count) => Gather.Add(new GatherSpot(at.X, at.Z, item, count));
    }
}
