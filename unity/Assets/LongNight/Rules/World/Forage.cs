#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>Food and herbs along the way, which only farmers can find.</summary>
    public static class Forage
    {
        /// <summary>Always the same for the same map. It has its own random sequence, so that it moves nothing else.</summary>
        public static List<GatherSpot> Build(WorldMap map)
        {
            var random = new Rng(90210);
            var spots = new List<GatherSpot>();
            Road road = map.Terrain.Road;
            for (double s = 160; s < road.Length - 140; s += random.Range(26, 58))
            {
                double distance = random.Range(5, 17), side = random.Next() < 0.5 ? -1 : 1;
                Wayside p = road.Beside(s, distance * side);
                if (map.IsSanctuary(p.X, p.Z) || map.Terrain.RiverDistance(p.X, p.Z) < 14 || map.Terrain.Slope(p.X, p.Z) > 0.6) continue;
                bool wooded = map.Forest(p.X, p.Z) > 0.45;
                double roll = random.Next();
                ItemId item = wooded
                    ? roll < 0.5 ? ItemId.Mushroom : roll < 0.72 ? ItemId.Berries : ItemId.Yarrow
                    : roll < 0.36 ? ItemId.Yarrow : roll < 0.76 ? ItemId.Turnip : ItemId.Berries;
                spots.Add(new GatherSpot(p.X, p.Z, item, 1 + random.Index(2)));
            }
            return spots;
        }

        /// <summary>Moves a spot out of any trunk, rock or wall that it landed in, to the nearest open ground. The same spot always gives the same answer.</summary>
        public static GroundPoint OpenGround(IPhysics physics, double x, double z)
        {
            if (!physics.IsBlocked(x, z, 0.35)) return new GroundPoint(x, z);
            for (double r = 0.5; r <= 6; r += 0.5)
            {
                for (int i = 0; i < 12; i++)
                {
                    double a = i / 12.0 * Math.PI * 2, nx = x + StableMath.Sin(a) * r, nz = z + StableMath.Cos(a) * r;
                    if (!physics.IsBlocked(nx, nz, 0.35)) return new GroundPoint(nx, nz);
                }
            }
            return new GroundPoint(x, z);
        }
    }
}
