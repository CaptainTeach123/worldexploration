#nullable enable
using System;
using System.IO;
using System.IO.Compression;

namespace LongNight.World.Data
{
    /// <summary>One plant, in Unity space.</summary>
    public struct Plant
    {
        public float x, y, z, yaw, scale, slopeX, slopeZ;
        public byte mesh, tint;
    }

    /// <summary>Reads World/Undergrowth/plants_*.bytes. Uses nothing of Unity, so that it can run on a worker.</summary>
    public static class PlantTile
    {
        private const int Stride = 14;

        public static Plant[] Read(byte[] file, in TileGrid grid, int index)
        {
            byte[] d = Inflate(file);
            if (d.Length % Stride != 0) throw new InvalidDataException($"A tile of plants has {d.Length} bytes, which is not a multiple of {Stride}");
            int n = d.Length / Stride;
            var plants = new Plant[n];
            float left = grid.Left(index), near = grid.Near(index), step = grid.tile / 65535f;
            for (int i = 0; i < n; i++)
            {
                plants[i] = new Plant
                {
                    x = left + Number(d, 0, i) * step,
                    y = grid.Height(Number(d, 2 * n, i)),
                    z = near + Number(d, 4 * n, i) * step,
                    yaw = Number(d, 6 * n, i) / 65535f * 360,
                    scale = Number(d, 8 * n, i) / 1000f,
                    slopeX = (sbyte)d[10 * n + i] / 100f,
                    slopeZ = (sbyte)d[11 * n + i] / 100f,
                    mesh = d[12 * n + i],
                    tint = d[13 * n + i],
                };
            }
            return plants;
        }

        private static ushort Number(byte[] d, int start, int i) => (ushort)(d[start + i * 2] | d[start + i * 2 + 1] << 8);

        private static byte[] Inflate(byte[] file)
        {
            using var from = new DeflateStream(new MemoryStream(file), CompressionMode.Decompress);
            using var to = new MemoryStream(file.Length * 3);
            from.CopyTo(to);
            return to.ToArray();
        }
    }
}
