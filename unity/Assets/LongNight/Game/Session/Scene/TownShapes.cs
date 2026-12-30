#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;

namespace LongNight.Session
{
    /// <summary>Triangles that are made while the game runs. Metres, in the space of Unity.</summary>
    public sealed class Shape
    {
        public readonly List<Vector3> Points = new List<Vector3>(), Normals = new List<Vector3>();
        /// <summary>In metres, as the surfaces of the world expect them.</summary>
        public readonly List<Vector2> Uvs = new List<Vector2>();
        /// <summary>Multiplies the colour of the surface.</summary>
        public readonly List<Vector3> Tints = new List<Vector3>();
        public readonly List<int> Triangles = new List<int>();

        public void Clear() { Points.Clear(); Normals.Clear(); Uvs.Clear(); Tints.Clear(); Triangles.Clear(); }

        /// <summary>Four corners, clockwise as seen from the front.</summary>
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uv, Vector3 tint)
        {
            int n = Points.Count;
            Vector3 along = b - a, up = d - a, normal = Vector3.Normalize(Vector3.Cross(along, up));
            // The grain of wood runs along the longer side.
            float w = along.Length(), h = up.Length();
            Points.Add(a); Points.Add(b); Points.Add(c); Points.Add(d);
            Uvs.Add(uv); Uvs.Add(uv + new Vector2(w, 0)); Uvs.Add(uv + new Vector2(w, h)); Uvs.Add(uv + new Vector2(0, h));
            for (int i = 0; i < 4; i++) { Normals.Add(normal); Tints.Add(tint); }
            Triangles.Add(n); Triangles.Add(n + 1); Triangles.Add(n + 2); Triangles.Add(n); Triangles.Add(n + 2); Triangles.Add(n + 3);
        }

        /// <summary>A board that stands upright: its lower left corner in front, its width, height at both edges, and depth to the back.</summary>
        public void Board(float x, float y, float z, float w, float leftTop, float rightTop, float depth, Vector2 uv, Vector3 tint, bool hasBack)
        {
            Vector3 a = new Vector3(x, y, z), b = new Vector3(x + w, y, z), c = new Vector3(x + w, y + rightTop, z), d = new Vector3(x, y + leftTop, z), back = new Vector3(0, 0, -depth), edge = tint * 0.7f;
            Quad(a, b, c, d, uv, tint);
            if (hasBack) Quad(b + back, a + back, d + back, c + back, uv, tint * 0.8f);
            Quad(a + back, a, d, d + back, uv, edge); Quad(b, b + back, c + back, c, uv, edge); Quad(d + back, d, c, c + back, uv, edge);
        }
    }

    /// <summary>What hangs before the houses and lies on the stalls, because their meshes are whole and cannot move.</summary>
    public static class TownShapes
    {
        /// <summary>Boards are this thick, stand this far before the panes, and leave this share of a window free above for the light inside.</summary>
        public const float Thick = 0.03f, Before = 0.125f, Free = 0.2f;

        private static float Some(ref uint seed, float a, float b) { seed ^= seed << 13; seed ^= seed >> 17; seed ^= seed << 5; return a + (seed & 0xffff) / 65535f * (b - a); }

        /// <summary>
        /// Boards that are pushed across the windows of a house from both sides. Each has a number of its own, so that no two
        /// houses close alike.
        /// </summary>
        /// <param name="panes">Five numbers for each window: middle, foot, width, height and depth of the glass.</param>
        /// <param name="shut">From 0, when there is nothing, to 1.</param>
        public static void Shutters(Shape into, float[] panes, float shut, int house)
        {
            into.Clear();
            if (shut <= 0) return;
            uint seed = (uint)(house * 747796405 + 2891336453u) | 1;
            Vector3 paint = new Vector3(Some(ref seed, 0.5f, 0.8f), Some(ref seed, 0.46f, 0.7f), Some(ref seed, 0.42f, 0.62f));
            for (int i = 0; i + 4 < panes.Length; i += 5)
            {
                float x = panes[i], y = panes[i + 1], w = panes[i + 2], h = panes[i + 3] * (1 - Free * Some(ref seed, 0.6f, 1.3f)), z = panes[i + 4] + Before;
                const int each = 3;
                for (int side = -1; side <= 1; side += 2)
                {
                    float half = w / 2 - 0.012f, reach = half * shut, board = half / each, sag = Some(ref seed, -0.012f, 0.012f);
                    for (int k = 0; k < each; k++)
                    {
                        // Counted from the jamb. A board that is not out yet hides behind the one before it.
                        float inner = Math.Min(reach, (k + 1) * board), outer = Math.Min(reach, k * board), tone = Some(ref seed, 0.78f, 1.12f), top = h + Some(ref seed, -0.03f, 0.02f);
                        Vector2 uv = new Vector2(Some(ref seed, 0, 5), Some(ref seed, 0, 5));
                        if (inner - outer < 0.004f) continue;
                        float at = side < 0 ? x - w / 2 + 0.006f + outer : x + w / 2 - 0.006f - inner;
                        into.Board(at + 0.003f, y + 0.012f + sag * k, z + (k % 2) * 0.006f, inner - outer - 0.006f, top, top, Thick, uv, paint * tone, false);
                    }
                    // Two ledges hold the boards together.
                    if (reach > 0.1f)
                        for (int l = 0; l < 2; l++)
                            into.Board(side < 0 ? x - w / 2 + 0.02f : x + w / 2 - 0.02f - (reach - 0.04f), y + h * (l == 0 ? 0.16f : 0.74f), z + Thick * 0.8f, reach - 0.04f, 0.085f, 0.085f, Thick * 0.8f, new Vector2(l, side), paint * 0.72f, false);
                }
            }
        }

        /// <summary>The height of a door's head at a distance from its middle: a low pointed arch, as in the houses.</summary>
        private static float Head(float x, float w, float h)
        {
            float spring = h - w * 0.88f, r = w * 1.02f, c = r - w / 2, k = r * r - (Math.Abs(x) + c) * (Math.Abs(x) + c);
            return Math.Max(0.2f, spring + 0.015f + (float)Math.Sqrt(Math.Max(0, k)) - 0.12f);
        }

        /// <summary>A planked leaf that hangs at x = 0 and reaches to the right as one looks at its front.</summary>
        public static void Leaf(Shape into, float w, float h, int door)
        {
            into.Clear();
            uint seed = (uint)(door * 1664525 + 1013904223) | 1;
            const int planks = 6;
            float each = w / planks;
            Vector3 paint = new Vector3(Some(ref seed, 0.55f, 0.75f), Some(ref seed, 0.5f, 0.68f), Some(ref seed, 0.42f, 0.6f)), iron = new Vector3(0.13f, 0.13f, 0.14f);
            // From the front, +X lies to the left. So the leaf reaches towards -X.
            for (int i = 0; i < planks; i++)
            {
                float right = -i * each, left = right - each, tone = Some(ref seed, 0.8f, 1.15f);
                into.Board(left + 0.004f, 0.012f + Some(ref seed, 0, 0.02f), 0.025f, each - 0.008f, Head(left + w / 2, w, h), Head(right + w / 2, w, h), 0.05f, new Vector2(Some(ref seed, 0, 5), Some(ref seed, 0, 5)), paint * tone, true);
            }
            foreach (float at in new[] { 0.16f, 0.62f })
            {
                into.Board(-w * 0.86f, h * at, 0.034f, w * 0.86f, 0.05f, 0.05f, 0.008f, Vector2.Zero, iron, false);
                into.Board(-w * 0.94f, h * at + 0.12f, -0.026f, w * 0.88f, 0.11f, 0.11f, 0.03f, Vector2.One, paint * 0.7f, true);
            }
            into.Board(-w + 0.1f, 0.98f, 0.05f, 0.09f, 0.16f, 0.16f, 0.02f, Vector2.Zero, iron, false);
        }

        /// <summary>The dark of the room behind an open door.</summary>
        public static void Dark(Shape into, float w, float h)
        {
            into.Clear();
            const int n = 8;
            for (int i = 0; i < n; i++)
            {
                float a = -w / 2 + w * i / n, b = -w / 2 + w * (i + 1) / n;
                into.Quad(new Vector3(a, 0, 0), new Vector3(b, 0, 0), new Vector3(b, Head(b, w, h), 0), new Vector3(a, Head(a, w, h), 0), Vector2.Zero, Vector3.One);
            }
        }

        /// <summary>A cloth over the goods of a stall that has closed. It lies on whatever is there and hangs down all round.</summary>
        public static void Cover(Shape into, float x0, float x1, float z0, float z1, int across, int deep, float[] heights, int stall)
        {
            into.Clear();
            uint seed = (uint)(stall * 28411 + 77) | 1;
            float hue = Some(ref seed, 0, 1);
            Vector3 dye = Vector3.Lerp(new Vector3(0.62f, 0.56f, 0.44f), new Vector3(0.42f, 0.44f, 0.4f), hue);
            const float skirt = 0.42f;
            int w = across + 4, d = deep + 4;
            // Two more rows on each side: just over the edge, and the hem.
            Vector3 At(int i, int j)
            {
                int ci = Math.Max(0, Math.Min(across - 1, i - 2)), cj = Math.Max(0, Math.Min(deep - 1, j - 2)), ox = i < 2 ? i - 2 : i > across + 1 ? i - across - 1 : 0, oz = j < 2 ? j - 2 : j > deep + 1 ? j - deep - 1 : 0;
                float x = x0 + (x1 - x0) * ci / (across - 1), z = z0 + (z1 - z0) * cj / (deep - 1), y = heights[cj * across + ci];
                int over = Math.Max(Math.Abs(ox), Math.Abs(oz));
                // The hem swings out in folds.
                float fold = over == 0 ? 0 : (float)Math.Sin((i * 1.9 + j * 2.3) + stall) * 0.035f * over;
                x += Math.Sign(ox) * (0.03f + 0.025f * over + fold); z += Math.Sign(oz) * (0.03f + 0.025f * over + fold);
                if (over == 1) y -= 0.05f; else if (over == 2) y -= skirt + (float)Math.Sin(i * 0.9 + j * 1.3 + stall * 2) * 0.05f;
                return new Vector3(x, y, z);
            }
            for (int j = 0; j < d; j++)
                for (int i = 0; i < w; i++)
                {
                    Vector3 p = At(i, j), px = At(Math.Min(w - 1, i + 1), j) - At(Math.Max(0, i - 1), j), pz = At(i, Math.Min(d - 1, j + 1)) - At(i, Math.Max(0, j - 1));
                    into.Points.Add(p); into.Normals.Add(Vector3.Normalize(Vector3.Cross(pz, px)));
                    into.Uvs.Add(new Vector2(p.X + (p.Y - 1) * 0.3f, p.Z + (1.2f - p.Y))); into.Tints.Add(dye * Some(ref seed, 0.93f, 1.05f));
                }
            for (int j = 0; j < d - 1; j++)
                for (int i = 0; i < w - 1; i++)
                {
                    int a = j * w + i;
                    into.Triangles.Add(a); into.Triangles.Add(a + w); into.Triangles.Add(a + w + 1); into.Triangles.Add(a); into.Triangles.Add(a + w + 1); into.Triangles.Add(a + 1);
                }
        }
    }
}
