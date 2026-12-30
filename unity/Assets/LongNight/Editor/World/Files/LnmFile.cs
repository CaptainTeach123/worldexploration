#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Newtonsoft.Json;

namespace LongNight.Editor.World.Files
{
    public sealed class LnmPart
    {
        public string material = "";
        public int vertexStart, vertexCount, indexStart, indexCount;
        public float[] uvMin = Array.Empty<float>(), uvSize = Array.Empty<float>();
    }

    public sealed class LnmMark { public string name = ""; public float[] position = Array.Empty<float>(); }

    /// <summary>One level of detail. Arrays hold 3, 3, 4, 2 and 4 numbers for each vertex.</summary>
    public sealed class LnmLevel
    {
        public int vertices, indices;
        public LnmPart[] parts = Array.Empty<LnmPart>();
        [JsonIgnore] public float[] Positions = Array.Empty<float>(), Normals = Array.Empty<float>(), Tangents = Array.Empty<float>(), Uvs = Array.Empty<float>(), Colors = Array.Empty<float>();
        [JsonIgnore] public int[] Indices = Array.Empty<int>();
    }

    /// <summary>Reads a prototype by the rules of World/FORMAT.md. Uses nothing of Unity.</summary>
    public sealed class LnmFile
    {
        public string name = "";
        public float[] boundsMin = Array.Empty<float>(), boundsSize = Array.Empty<float>();
        public float colorMax;
        public LnmMark[] marks = Array.Empty<LnmMark>();
        public LnmLevel[] lods = Array.Empty<LnmLevel>();

        public static LnmFile Read(byte[] file)
        {
            if (file.Length < 8 || Encoding.ASCII.GetString(file, 0, 4) != "LNM1") throw new InvalidDataException("This is not a .lnm mesh");
            int size = BitConverter.ToInt32(file, 4), got = 0;
            var data = new byte[size];
            using (var stream = new DeflateStream(new MemoryStream(file, 8, file.Length - 8), CompressionMode.Decompress))
                for (int n; got < size && (n = stream.Read(data, got, size - got)) > 0;) got += n;
            if (got != size) throw new InvalidDataException($"The mesh ends after {got} of {size} bytes");

            int length = BitConverter.ToInt32(data, 0), at = 4 + length;
            LnmFile mesh = JsonConvert.DeserializeObject<LnmFile>(Encoding.UTF8.GetString(data, 4, length)) ?? throw new InvalidDataException("The mesh has no header");
            foreach (LnmLevel level in mesh.lods) at = mesh.ReadLevel(level, data, at);
            if (at != size) throw new InvalidDataException($"{mesh.name}: {size - at} bytes left over");
            return mesh;
        }

        private int ReadLevel(LnmLevel level, byte[] data, int at)
        {
            int n = level.vertices;
            uint[][] p = Many(3, n, 2), e = Many(2, n, 2), t = Many(2, n, 2), c = Many(4, n, 1);
            uint[] index = Numbers(data, ref at, level.indices, 4);
            uint[][] Many(int count, int numbers, int width)
            {
                var all = new uint[count][];
                for (int i = 0; i < count; i++) all[i] = Numbers(data, ref at, numbers, width);
                return all;
            }

            level.Positions = new float[n * 3];
            level.Normals = new float[n * 3];
            level.Uvs = new float[n * 2];
            level.Colors = new float[n * 4];
            for (int i = 0; i < n; i++)
            {
                for (int k = 0; k < 3; k++) level.Positions[i * 3 + k] = boundsMin[k] + p[k][i] / 65535f * boundsSize[k];
                float u = e[0][i] / 65535f * 2 - 1, v = e[1][i] / 65535f * 2 - 1, z = 1 - Math.Abs(u) - Math.Abs(v), over = Math.Max(-z, 0);
                float x = u + (u >= 0 ? -over : over), y = v + (v >= 0 ? -over : over), l = (float)Math.Sqrt(x * x + y * y + z * z);
                level.Normals[i * 3] = x / l;
                level.Normals[i * 3 + 1] = y / l;
                level.Normals[i * 3 + 2] = z / l;
                for (int k = 0; k < 3; k++) { float s = c[k][i] / 255f; level.Colors[i * 4 + k] = s * s * colorMax; }
                level.Colors[i * 4 + 3] = c[3][i] / 255f;
            }
            foreach (LnmPart part in level.parts)
                for (int i = part.vertexStart; i < part.vertexStart + part.vertexCount; i++)
                    for (int k = 0; k < 2; k++) level.Uvs[i * 2 + k] = part.uvMin[k] + t[k][i] / 65535f * part.uvSize[k];
            level.Indices = new int[index.Length];
            for (int i = 0; i < index.Length; i++)
            {
                if (index[i] >= n) throw new InvalidDataException($"{name}: a triangle asks for vertex {index[i]} of {n}");
                level.Indices[i] = (int)index[i];
            }
            level.Tangents = TangentsOf(level);
            return at;
        }

        /// <summary>Low bytes of all numbers first, then the next bytes, each number as its distance from the one before.</summary>
        private static uint[] Numbers(byte[] d, ref int at, int n, int width)
        {
            var v = new uint[n];
            uint sum = 0, mask = width == 4 ? 0xFFFFFFFF : (1u << (8 * width)) - 1;
            for (int i = 0; i < n; i++)
            {
                uint x = 0;
                for (int b = 0; b < width; b++) x |= (uint)d[at + n * b + i] << (8 * b);
                v[i] = sum = unchecked(sum + x) & mask;
            }
            at += n * width;
            return v;
        }

        /// <summary>Directions of the picture's x along the surface, with the side of its y in the fourth number.</summary>
        private static float[] TangentsOf(LnmLevel m)
        {
            int n = m.vertices;
            var s = new double[n * 3];
            var t = new double[n * 3];
            for (int i = 0; i < m.Indices.Length; i += 3)
            {
                int a = m.Indices[i], b = m.Indices[i + 1], c = m.Indices[i + 2];
                double u1 = m.Uvs[b * 2] - m.Uvs[a * 2], v1 = m.Uvs[b * 2 + 1] - m.Uvs[a * 2 + 1], u2 = m.Uvs[c * 2] - m.Uvs[a * 2], v2 = m.Uvs[c * 2 + 1] - m.Uvs[a * 2 + 1], det = u1 * v2 - u2 * v1;
                if (Math.Abs(det) < 1e-12) continue;
                for (int k = 0; k < 3; k++)
                {
                    double p1 = m.Positions[b * 3 + k] - m.Positions[a * 3 + k], p2 = m.Positions[c * 3 + k] - m.Positions[a * 3 + k];
                    double ds = (v2 * p1 - v1 * p2) / det, dt = (u1 * p2 - u2 * p1) / det;
                    s[a * 3 + k] += ds; s[b * 3 + k] += ds; s[c * 3 + k] += ds;
                    t[a * 3 + k] += dt; t[b * 3 + k] += dt; t[c * 3 + k] += dt;
                }
            }
            var o = new float[n * 4];
            for (int i = 0; i < n; i++)
            {
                double nx = m.Normals[i * 3], ny = m.Normals[i * 3 + 1], nz = m.Normals[i * 3 + 2];
                double x = s[i * 3], y = s[i * 3 + 1], z = s[i * 3 + 2], d = x * nx + y * ny + z * nz;
                x -= nx * d; y -= ny * d; z -= nz * d;
                double l = Math.Sqrt(x * x + y * y + z * z);
                if (l < 1e-9)
                {
                    // Any direction along the surface will do.
                    if (Math.Abs(ny) < 0.9) { x = -nz; y = 0; z = nx; } else { x = 0; y = nz; z = -ny; }
                    l = Math.Sqrt(x * x + y * y + z * z);
                }
                x /= l; y /= l; z /= l;
                double side = (ny * z - nz * y) * t[i * 3] + (nz * x - nx * z) * t[i * 3 + 1] + (nx * y - ny * x) * t[i * 3 + 2];
                o[i * 4] = (float)x; o[i * 4 + 1] = (float)y; o[i * 4 + 2] = (float)z; o[i * 4 + 3] = side < 0 ? -1 : 1;
            }
            return o;
        }
    }
}
