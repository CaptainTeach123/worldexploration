#nullable enable
using System;

namespace LongNight.World.Data
{
    /// <summary>How the world is cut into square tiles. See World/FORMAT.md. All values are in Unity space.</summary>
    [Serializable]
    public struct TileGrid
    {
        public float originX, originZ, tile;
        public int columns, rows, samples;
        public float heightBase, heightSpan;

        public int Count => columns * rows;
        public bool Contains(float x, float z) => x >= originX && z >= originZ && x < originX + columns * tile && z < originZ + rows * tile;
        public int Column(float x) => (int)Math.Floor((x - originX) / tile);
        public int Row(float z) => (int)Math.Floor((z - originZ) / tile);
        public int Index(int column, int row) => row * columns + column;
        public float Left(int index) => originX + index % columns * tile;
        public float Near(int index) => originZ + index / columns * tile;
        public float Height(ushort stored) => heightBase + stored / 65535f * heightSpan;
    }
}
