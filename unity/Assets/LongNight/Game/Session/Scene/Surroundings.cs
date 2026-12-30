#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>What kind of place somebody stands in, for sound, light and the words of the pause page.</summary>
    public sealed class Surroundings
    {
        private readonly WorldMap _map;
        private readonly List<Placement> _churches = new List<Placement>();
        private readonly GroundPoint _square;

        public Surroundings(WorldMap map)
        {
            _map = map;
            foreach (Placement p in map.Settlements)
            {
                if (p.Kind == "church" && p.Sizes.Get("ruin", 0) <= 0) _churches.Add(p);
                if (p.Kind == "plaza") _square = new GroundPoint(p.X, p.Z);
            }
        }

        /// <summary>One of the places that <c>SoundMood</c> lists.</summary>
        public string Place(double x, double z)
        {
            if (Shelter(x, z) > 0.5) return "church";
            Region region = _map.RegionAt(x, z);
            if (region == Region.Gravehaven) return _square.DistanceTo(x, z) < 21 ? "square" : "city";
            if (region == Region.Abbey) return "abbey";
            BridgeSite bridge = _map.Terrain.Bridge;
            if (GameMath.Distance(bridge.X, bridge.Z, x, z) < 34) return "bridge";
            if (region == Region.Highlands) return "moor";
            return _map.Forest(x, z) > 0.3 ? "forest" : region == Region.Outskirts ? "moor" : "road";
        }

        /// <summary>1 well inside a church with a roof, falling to 0 at its door.</summary>
        public double Shelter(double x, double z)
        {
            foreach (Placement c in _churches)
            {
                double dx = x - c.X, dz = z - c.Z;
                if (dx * dx + dz * dz > 90 * 90) continue;
                double s = Math.Sin(c.Yaw), k = Math.Cos(c.Yaw), across = dx * k - dz * s, along = dx * s + dz * k;
                double half = c.Sizes.Get("naveW", 11) / 2 + c.Sizes.Get("aisleW", 5), length = c.Sizes.Get("bays", 8) * c.Sizes.Get("bay", 6) + 8;
                if (Math.Abs(across) < half && along < 0 && along > -length) return GameMath.SmoothStep(0, 5, -along);
            }
            return 0;
        }

        /// <summary>The name of where somebody is, such as a page of the journal would give it.</summary>
        public string Name(double x, double z)
        {
            foreach (Landmark l in _map.Landmarks) if (GameMath.Distance(l.X, l.Z, x, z) < l.Radius + 12) return l.Name;
            switch (_map.RegionAt(x, z))
            {
                case Region.Outskirts: return "The Abbey Road, below Gravehaven";
                case Region.Wychwood: return "The Abbey Road, in the Wychwood";
                case Region.Highlands: return "The Abbey Road, on the heights";
                default: return "The Abbey Road";
            }
        }

        /// <summary>What lies underfoot when nobody has drawn the world yet.</summary>
        public string Surface(double x, double z)
        {
            if (_map.Terrain.Bridge.Covers(x, z)) return "stone";
            if (_map.IsSanctuary(x, z)) return z < -4500 ? "snow" : "stone";
            if (_map.Terrain.Road.TryNearest(x, z, out RoadHit road) && road.Distance < 2.6) return "earth";
            return z < -4500 ? "snow" : _map.Forest(x, z) > 0.3 ? "leaves" : "grass";
        }
    }
}
