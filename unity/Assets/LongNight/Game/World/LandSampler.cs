#nullable enable
using System;
using LongNight.World.Data;
using Unity.Collections;
using UnityEngine;

namespace LongNight.World
{
    /// <summary>Reads heights and ground weights at any point, straight from the imported files.</summary>
    public sealed class LandSampler
    {
        private readonly WorldLibrary _library;
        private readonly NativeArray<ushort>[] _heights;
        private readonly NativeArray<Color32>[] _ground;

        public LandSampler(WorldLibrary library)
        {
            _library = library;
            _heights = new NativeArray<ushort>[library.heights.Length];
            _ground = new NativeArray<Color32>[library.ground.Length];
        }

        /// <summary>Height at whole metres from the corner of the world.</summary>
        public float HeightAt(int i, int j)
        {
            TileGrid g = _library.grid;
            int tile = (int)g.tile, column = Mathf.Clamp(Mathf.FloorToInt((float)i / tile), 0, g.columns - 1), row = Mathf.Clamp(Mathf.FloorToInt((float)j / tile), 0, g.rows - 1);
            int x = Mathf.Clamp(i - column * tile, 0, tile), z = Mathf.Clamp(j - row * tile, 0, tile);
            return g.Height(Heights(g.Index(column, row))[z * g.samples + x]);
        }

        public float Height(float x, float z)
        {
            TileGrid g = _library.grid;
            float u = x - g.originX, v = z - g.originZ;
            int i = Mathf.FloorToInt(u), j = Mathf.FloorToInt(v);
            u -= i; v -= j;
            return Mathf.Lerp(Mathf.Lerp(HeightAt(i, j), HeightAt(i + 1, j), u), Mathf.Lerp(HeightAt(i, j + 1), HeightAt(i + 1, j + 1), u), v);
        }

        public Vector3 Normal(float x, float z) =>
            new Vector3(Height(x - 0.7f, z) - Height(x + 0.7f, z), 1.4f, Height(x, z - 0.7f) - Height(x, z + 0.7f)).normalized;

        /// <summary>Red is worn track, green is leaf litter, blue is paving, and alpha is the share of open sky.</summary>
        public Color32 Weights(float x, float z)
        {
            TileGrid g = _library.grid;
            if (!g.Contains(x, z)) return new Color32(0, 0, 0, 255);
            int index = g.Index(g.Column(x), g.Row(z)), size = _library.ground[index].width;
            if (!_ground[index].IsCreated) _ground[index] = _library.ground[index].GetPixelData<Color32>(0);
            int i = Mathf.Clamp((int)((x - g.Left(index)) / g.tile * size), 0, size - 1), j = Mathf.Clamp((int)((z - g.Near(index)) / g.tile * size), 0, size - 1);
            return _ground[index][j * size + i];
        }

        private NativeArray<ushort> Heights(int index)
        {
            if (!_heights[index].IsCreated) _heights[index] = _library.heights[index].GetData<ushort>();
            return _heights[index];
        }
    }
}
