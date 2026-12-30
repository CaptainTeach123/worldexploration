#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// The ground that players walk on: the terrain formula sampled every two metres and joined by triangles, as in
    /// the browser version's physics. A Unity terrain or mesh collider made from the same samples has the same shape.
    /// </summary>
    public sealed class GroundLattice
    {
        /// <summary>Squares along each side of a chunk.</summary>
        public const int Squares = 32;
        public const double Spacing = (double)Chunk.Size / Squares;

        private readonly WorldMap _map;
        private readonly Dictionary<Chunk, float[]> _heights = new Dictionary<Chunk, float[]>();
        private Chunk _lastChunk;
        private float[]? _last;

        public GroundLattice(WorldMap map) => _map = map;

        /// <summary>A flat piece of ground, given by its height at one point and its rise along each axis.</summary>
        internal readonly struct Facet
        {
            public readonly double Height, RiseX, RiseZ;
            public Facet(double height, double riseX, double riseZ) { Height = height; RiseX = riseX; RiseZ = riseZ; }
            /// <summary>Rise over run.</summary>
            public double Slope => Math.Sqrt(RiseX * RiseX + RiseZ * RiseZ);
        }

        internal void Load(Chunk chunk) { if (!_heights.ContainsKey(chunk)) _heights[chunk] = Sample(chunk); }

        internal void Unload(Chunk chunk)
        {
            _heights.Remove(chunk);
            if (_lastChunk.Equals(chunk)) _last = null;
        }

        public double Height(double x, double z) => At(x, z).Height;

        internal Facet At(double x, double z)
        {
            float[] h = HeightsOf(Chunk.At(x, z), out Chunk chunk);
            double u = (x - chunk.X * Chunk.Size) / Spacing, v = (z - chunk.Z * Chunk.Size) / Spacing;
            int i = Math.Min(Squares - 1, (int)u), j = Math.Min(Squares - 1, (int)v);
            u -= i; v -= j;
            double h00 = h[Index(i, j)], h10 = h[Index(i + 1, j)], h01 = h[Index(i, j + 1)], h11 = h[Index(i + 1, j + 1)];
            // Each square is cut from its +X corner to its +Z corner.
            if (u + v <= 1) return new Facet(h00 + (h10 - h00) * u + (h01 - h00) * v, (h10 - h00) / Spacing, (h01 - h00) / Spacing);
            return new Facet(h11 + (h01 - h11) * (1 - u) + (h10 - h11) * (1 - v), (h11 - h01) / Spacing, (h11 - h10) / Spacing);
        }

        private float[] HeightsOf(Chunk wanted, out Chunk chunk)
        {
            chunk = wanted;
            if (_last != null && _lastChunk.Equals(wanted)) return _last;
            // Usually prepared in advance. Made here when somebody arrives without warning.
            if (!_heights.TryGetValue(wanted, out float[]? heights)) _heights[wanted] = heights = Sample(wanted);
            _lastChunk = wanted;
            return _last = heights;
        }

        private float[] Sample(Chunk chunk)
        {
            var heights = new float[(Squares + 1) * (Squares + 1)];
            for (int i = 0; i <= Squares; i++)
                for (int j = 0; j <= Squares; j++)
                    heights[Index(i, j)] = (float)_map.Height(chunk.X * Chunk.Size + i * Spacing, chunk.Z * Chunk.Size + j * Spacing);
            return heights;
        }

        private static int Index(int i, int j) => i * (Squares + 1) + j;
    }
}
