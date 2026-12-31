#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// The complete static world. Land, landmarks and settlements are worked out once. Trees and solids are worked
    /// out for each chunk when it is first asked for, and always come out the same.
    /// Not safe for use by several threads at once: give each its own map.
    /// </summary>
    public sealed class WorldMap
    {
        private static readonly IReadOnlyList<Placement> Nothing = Array.Empty<Placement>();

        private readonly Dictionary<Chunk, List<Placement>> _settled = new Dictionary<Chunk, List<Placement>>();
        private readonly BoundedCache<Chunk, Placement[]> _wild = new BoundedCache<Chunk, Placement[]>(3000);
        private readonly BoundedCache<Chunk, Solid[]> _solids = new BoundedCache<Chunk, Solid[]>(2000);
        private readonly List<Placement> _settlements = new List<Placement>();
        /// <summary>Whether solids follow the drawn shapes of the Unity version.</summary>
        private readonly bool _isFitted;
        private readonly List<Landmark> _landmarks = new List<Landmark>();

        /// <summary>The world that is played: the bare world with the <see cref="Dressing"/> laid over it.</summary>
        public WorldMap() : this(Dressing.Added, Dressing.Removed, true)
        {
            Herbs = Forage.Herbs(this);
            // Whoever dallied on the first day is too far from the gate at dusk and has not come to the first trees.
            // Travellers have always left a little firewood at the last shrine, for exactly that hour.
            Landmark? shrine = FindLandmark("lastlight");
            if (shrine == null || !Terrain.Road.TryNearest(shrine.X, shrine.Z, out RoadHit at)) return;
            Wayside w = Terrain.Road.Beside(at.Along + 5, 4.2);
            Gather = new List<GatherSpot>(Gather) { new GatherSpot(w.X, w.Z, ItemId.Wood, Survival.FireStartWood) };
        }

        /// <summary>The world of the browser game, which the recordings were made in.</summary>
        public static WorldMap Bare() => new WorldMap(null, null);

        /// <param name="added">Objects added to the bare world.</param>
        /// <param name="removed">Ids of objects taken away from it. See <see cref="Placement.Id"/>.</param>
        public WorldMap(IEnumerable<Placement>? added, IEnumerable<string>? removed) : this(added, removed, false) { }

        private WorldMap(IEnumerable<Placement>? added, IEnumerable<string>? removed, bool isFitted)
        {
            _isFitted = isFitted;
            SitePlan city = Gravehaven.Build(LandTerrain.CityHeight), abbey = Abbey.Build(Terrain.Abbey, LandTerrain.AbbeyHeight);
            var wood = new Wychwood(Terrain);

            var gone = new HashSet<string>(removed ?? Array.Empty<string>());
            foreach (IEnumerable<Placement> list in new[] { city.Placements, abbey.Placements, wood.Plan.Placements, added ?? Nothing })
                foreach (Placement p in list) if (gone.Count == 0 || !gone.Contains(p.Id)) _settlements.Add(isFitted && list != added ? Raised(p) : p);
            foreach (Placement p in _settlements)
            {
                Chunk chunk = Chunk.At(p.X, p.Z);
                if (!_settled.TryGetValue(chunk, out List<Placement>? list)) _settled[chunk] = list = new List<Placement>();
                list.Add(p);
            }

            var lights = new List<LightSpot>(city.Lights);
            lights.AddRange(abbey.Lights);
            lights.AddRange(wood.Plan.Lights);
            if (isFitted) for (int i = 0; i < lights.Count; i++) lights[i] = lights[i].Raised(Levelled.Shift(lights[i].X, lights[i].Z, Terrain));
            Lights = lights;
            _landmarks.Add(new Landmark("gravehaven", "Gravehaven", 0, 0, Gravehaven.WallRadius, 0));
            _landmarks.AddRange(wood.Landmarks);
            _landmarks.Add(new Landmark("abbey", "Saint Veyr's Abbey", Terrain.Abbey.X, Terrain.Abbey.Z, 46, Terrain.Road.Length));
            Territories = wood.Territories;
            Clues = wood.Clues;
            Gather = wood.Gather;
        }

        /// <summary>What stood on a slope that was levelled goes up or down with the ground.</summary>
        private Placement Raised(Placement p)
        {
            double by = Levelled.Shift(p.X, p.Z, Terrain);
            return by == 0 ? p : new Placement(p.Kind, p.X, p.Y + by, p.Z, p.Yaw, p.Scale, p.Seed, p.Sizes, p.Tag);
        }

        /// <summary>Whether shops have rooms. In the bare world they are solid.</summary>
        internal bool HasRooms => _isFitted;

        public LandTerrain Terrain { get; } = new LandTerrain();
        /// <summary>Everything placed on purpose, as opposed to grown.</summary>
        public IReadOnlyList<Placement> Settlements => _settlements;
        public IReadOnlyList<LightSpot> Lights { get; }
        public IReadOnlyList<Landmark> Landmarks => _landmarks;
        public IReadOnlyList<Territory> Territories { get; }
        public IReadOnlyList<ClueSpot> Clues { get; }
        /// <summary>Wood and rowan that anyone can gather. See <see cref="Forage"/> for what only farmers see.</summary>
        public IReadOnlyList<GatherSpot> Gather { get; private set; }

        /// <summary>Healing herbs, which only a Professor notices. The browser version had none.</summary>
        public IReadOnlyList<GatherSpot> Herbs { get; } = Array.Empty<GatherSpot>();

        public double Height(double x, double z)
        {
            double land = Terrain.Height(x, z);
            return _isFitted ? Levelled.Height(x, z, land) : land;
        }

        public Region RegionAt(double x, double z)
        {
            if (StableMath.Hypot(x, z) < Gravehaven.WallRadius + 2) return Region.Gravehaven;
            if (Terrain.Abbey.DistanceTo(x, z) < 48) return Region.Abbey;
            if (z > -700) return Region.Outskirts;
            return z > -4150 ? Region.Wychwood : Region.Highlands;
        }

        /// <summary>Settlements hold working wards. Creatures never enter them.</summary>
        public bool IsSanctuary(double x, double z)
        {
            Region r = RegionAt(x, z);
            return r == Region.Gravehaven || r == Region.Abbey;
        }

        public bool IsInsideWalls(double x, double z) => StableMath.Hypot(x, z) < Gravehaven.WallRadius - 1;

        public Landmark? FindLandmark(string id)
        {
            foreach (Landmark l in _landmarks) if (l.Id == id) return l;
            return null;
        }

        /// <summary>How thick the trees are, from about 0 to 1.</summary>
        public double Forest(double x, double z)
        {
            double edge = GameMath.SmoothStep(-560, -900, z) * (1 - GameMath.SmoothStep(-4250, -4620, z) * 0.75);
            return edge * (0.45 + 0.75 * Noise.Value(x / 60, z / 60, 91)) + 0.05;
        }

        /// <summary>What was placed on purpose in a chunk.</summary>
        public IReadOnlyList<Placement> SettledIn(Chunk chunk) => _settled.TryGetValue(chunk, out List<Placement>? list) ? list : Nothing;

        /// <summary>Trees, rocks and undergrowth in a chunk.</summary>
        public IReadOnlyList<Placement> WildIn(Chunk chunk)
        {
            if (_wild.TryGet(chunk, out Placement[]? known)) return known!;
            Placement[] grown = Grow(chunk);
            _wild.Add(chunk, grown);
            return grown;
        }

        /// <summary>Everything solid in a chunk. A solid belongs to the chunk of its object and may reach into the next.</summary>
        public ReadOnlySpan<Solid> SolidsIn(Chunk chunk)
        {
            if (_solids.TryGet(chunk, out Solid[]? known)) return known;
            var list = new List<Solid>();
            foreach (Placement p in SettledIn(chunk)) if (_isFitted) Fitted.Add(p, list); else Solids.Add(p, list);
            foreach (Placement p in WildIn(chunk)) Solids.Add(p, list);
            Solid[] made = list.ToArray();
            _solids.Add(chunk, made);
            return made;
        }

        /// <summary>The closed portcullis. The gate comes and goes with the time of day, so it is not part of a chunk.</summary>
        public Solid Gate => Solid.Box(Gravehaven.GateX, LandTerrain.CityHeight + 4, Gravehaven.GateZ, 2.8, 4, 0.3, 0);

        private Placement[] Grow(Chunk chunk)
        {
            const double cell = 5.4;
            const int cells = (int)(Chunk.Size / cell);
            var grown = new List<Placement>();
            var random = new Rng((uint)(Noise.Hash(chunk.X, chunk.Z, 99) * 4294967296.0));
            for (int i = 0; i < cells; i++)
            {
                for (int j = 0; j < cells; j++)
                {
                    // Every number is drawn before anything is skipped, so that one tree never changes the next.
                    double x = chunk.X * Chunk.Size + (i + 0.15 + random.Next() * 0.7) * cell, z = chunk.Z * Chunk.Size + (j + 0.15 + random.Next() * 0.7) * cell;
                    double roll = random.Next(), sort = random.Next(), yaw = random.Next() * 6.283, scale = random.Range(0.78, 1.25);
                    int seed = (int)Math.Floor(random.Next() * 1e9);
                    if (roll > Forest(x, z) * 0.62 + 0.03 || !CanGrow(x, z)) continue;
                    string kind = KindAt(x, z, sort);
                    grown.Add(new Placement(kind, x, Terrain.Height(x, z) - 0.12, z, yaw, kind == "rock" ? scale * 1.1 : scale, seed));
                }
            }
            return grown.ToArray();
        }

        private bool CanGrow(double x, double z)
        {
            if (StableMath.Hypot(x, z) < 178 || Terrain.Abbey.DistanceTo(x, z) < 66) return false;
            if (Terrain.Road.TryNearest(x, z, out RoadHit road) && road.Distance < 6.2) return false;
            if (Terrain.RiverDistance(x, z) < 15) return false;
            foreach (Landmark p in _landmarks)
            {
                double keep = p.Radius * 0.8;
                if (p.Id != "bridge" && (p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z) < keep * keep) return false;
            }
            return !IsNearSettled(x, z, 3.6);
        }

        private string KindAt(double x, double z, double sort)
        {
            double high = GameMath.SmoothStep(-3300, -4500, z);
            if (Terrain.Slope(x, z) > 0.95 || sort > 0.93) return "rock";
            if (sort < 0.16) return "dead";
            if (sort < 0.16 + 0.2 + high * 0.55) return "pine";
            return sort < 0.8 ? "oak" : "sapling";
        }

        private bool IsNearSettled(double x, double z, double distance)
        {
            Chunk middle = Chunk.At(x, z);
            for (int i = -1; i <= 1; i++)
            {
                for (int j = -1; j <= 1; j++)
                {
                    IReadOnlyList<Placement> list = SettledIn(new Chunk(middle.X + i, middle.Z + j));
                    for (int k = 0; k < list.Count; k++)
                    {
                        Placement p = list[k];
                        double keep = distance + p.Sizes.Get("len", p.Sizes.Get("w", p.Kind == "oldoak" ? 5 : 0)) * 0.5;
                        if ((p.X - x) * (p.X - x) + (p.Z - z) * (p.Z - z) < keep * keep) return true;
                    }
                }
            }
            return false;
        }
    }
}
