#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>Decides which chunks should exist around some players. Chunks are kept a little longer than they are needed, so that they do not come and go at an edge.</summary>
    public sealed class ChunkStreamer
    {
        private readonly double _radius;
        private readonly Action<Chunk> _load, _unload;
        private readonly HashSet<Chunk> _loaded = new HashSet<Chunk>();
        private readonly HashSet<Chunk> _seen = new HashSet<Chunk>();
        private readonly List<(double Distance, Chunk Chunk)> _wanted = new List<(double, Chunk)>();
        private readonly List<Chunk> _far = new List<Chunk>();

        public ChunkStreamer(double radius, Action<Chunk> load, Action<Chunk> unload) { _radius = radius; _load = load; _unload = unload; }

        public bool IsLoaded(Chunk chunk) => _loaded.Contains(chunk);

        /// <summary>Loads the nearest chunks first, up to a budget. Returns how many are still waiting.</summary>
        public int Update(IReadOnlyList<GroundPoint> players, int budget = int.MaxValue)
        {
            const double size = Chunk.Size;
            double r = _radius / size;
            int n = (int)Math.Ceiling(r) + 1;
            _seen.Clear(); _wanted.Clear(); _far.Clear();
            for (int p = 0; p < players.Count; p++)
            {
                double px = players[p].X / size, pz = players[p].Z / size;
                Chunk middle = Chunk.At(players[p].X, players[p].Z);
                for (int i = -n; i <= n; i++)
                {
                    for (int j = -n; j <= n; j++)
                    {
                        var chunk = new Chunk(middle.X + i, middle.Z + j);
                        double d = StableMath.Hypot(chunk.X + 0.5 - px, chunk.Z + 0.5 - pz);
                        if (d <= r && !_loaded.Contains(chunk) && _seen.Add(chunk)) _wanted.Add((d, chunk));
                    }
                }
            }
            foreach (Chunk chunk in _loaded) if (!IsNear(chunk, players)) _far.Add(chunk);
            foreach (Chunk chunk in _far) { _loaded.Remove(chunk); _unload(chunk); }

            if (_wanted.Count > 1) _wanted.Sort((a, b) => a.Distance.CompareTo(b.Distance));
            int count = Math.Min(budget, _wanted.Count);
            for (int i = 0; i < count; i++) { _loaded.Add(_wanted[i].Chunk); _load(_wanted[i].Chunk); }
            return _wanted.Count - count;
        }

        private bool IsNear(Chunk chunk, IReadOnlyList<GroundPoint> players)
        {
            double x = (chunk.X + 0.5) * Chunk.Size, z = (chunk.Z + 0.5) * Chunk.Size;
            for (int i = 0; i < players.Count; i++) if (players[i].DistanceTo(x, z) < _radius + Chunk.Size * 0.9) return true;
            return false;
        }
    }
}
