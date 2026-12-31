#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using LongNight.Editor.Build;
using LongNight.Rules;
using UnityEngine;

namespace LongNight.Editor.Characters
{
    /// <summary>
    /// Weapons and the lantern as meshes, read from the exported files. The crook of the Antlered Saint and the
    /// hammer of the smith have no file, and are turned here. Every grip lies at the origin, with the point along +Y.
    /// </summary>
    public static class GearStep
    {
        public static readonly string[] Exported = { "sword", "knife", "axe", "spear", "crossbow", "lantern" };

        /// <summary>Everything that can be held or worn: weapons, whatever tools/unity/gear.py has made, and what is turned here.</summary>
        public static List<string> All()
        {
            var all = new List<string>(Exported); if (Directory.Exists(CharacterPaths.TownGear)) foreach (string f in Directory.GetFiles(CharacterPaths.TownGear, "*.lnm")) all.Add(Path.GetFileNameWithoutExtension(f));
            all.Sort(StringComparer.Ordinal); all.Add("crook"); all.Add("hammer"); return all;
        }
        private static string FileOf(string name) => name == "crook" || name == "hammer" ? "" : (Array.IndexOf(Exported, name) >= 0 ? CharacterPaths.Gear : CharacterPaths.TownGear) + name + ".lnm";

        [BuildStep(310, "Characters: weapons, tools and lamps", Version = 5, Optional = true)]
        public static IEnumerator Run()
        {
            CharacterPaths.Make(CharacterPaths.Meshes); int done = 0; List<string> all = All();
            foreach (string name in all) { string file = FileOf(name); if (file.Length == 0) continue; Mesh m = Read(file, out _); m.name = name; CharacterPaths.Keep(m, CharacterPaths.Meshes + name + ".asset"); yield return (float)++done / all.Count; }
            CharacterPaths.Keep(Crook(), CharacterPaths.Meshes + "crook.asset"); CharacterPaths.Keep(Hammer(), CharacterPaths.Meshes + "hammer.asset");
        }

        /// <summary>Names of the materials of a thing, one for each part of its mesh.</summary>
        public static string[] Materials(string name)
        {
            if (name == "crook") return new[] { "timber", "horn", "iron", "wax" }; if (name == "hammer") return new[] { "timber", "iron" };
            Read(FileOf(name), out string[] all, false); for (int i = 0; i < all.Length; i++) if (!CharacterMaterials.Plain.ContainsKey(all[i]) && all[i] != "glass" && all[i] != "flame" && !CharacterMaterials.IsBody(all[i])) all[i] = all[i] == "pane" ? "glass" : "iron"; return all;
        }

        // --- The format of World/FORMAT.md ---------------------------------------------------------------------------

        private static Mesh Read(string path, out string[] materials, bool build = true)
        {
            if (!File.Exists(path)) throw new FileNotFoundException($"{path} is missing. Get the file again from the repository, or run tools/unity/export.sh.");
            byte[] file = File.ReadAllBytes(path); if (file.Length < 8 || Encoding.ASCII.GetString(file, 0, 4) != "LNM1") throw new InvalidDataException($"{path} is not a model of The Long Night.");
            using var flat = new MemoryStream(); using (var z = new DeflateStream(new MemoryStream(file, 8, file.Length - 8), CompressionMode.Decompress)) z.CopyTo(flat); byte[] d = flat.ToArray();
            int length = BitConverter.ToInt32(d, 0), at = 4 + length; JsonValue head = JsonValue.Parse(Encoding.UTF8.GetString(d, 4, length)) ?? throw new InvalidDataException($"The header of {path} is damaged."), lod = head["lods"]!.Items[0];
            float N(JsonValue? v) => (float)v!.AsNumber!.Value; Vector3 V3(JsonValue v) => new Vector3(N(v.Items[0]), N(v.Items[1]), N(v.Items[2])); int n = (int)N(lod["vertices"]), count = (int)N(lod["indices"]); IReadOnlyList<JsonValue> parts = lod["parts"]!.Items;
            materials = new string[parts.Count]; for (int i = 0; i < materials.Length; i++) materials[i] = parts[i]["material"]!.AsText!; if (!build) return null!;
            uint[][] q = new uint[7][]; for (int i = 0; i < 7; i++) q[i] = Planes(d, ref at, n, 2); uint[][] tint = new uint[4][]; for (int i = 0; i < 4; i++) tint[i] = Planes(d, ref at, n, 1); uint[] index = Planes(d, ref at, count, 4); float most = N(head["colorMax"]); Vector3 min = V3(head["boundsMin"]!), size = V3(head["boundsSize"]!); var p = new Vector3[n]; var nor = new Vector3[n]; var uv = new Vector2[n]; var colours = new Color[n];
            for (int i = 0; i < n; i++)
            {
                p[i] = min + Vector3.Scale(new Vector3(q[0][i], q[1][i], q[2][i]) / 65535f, size); float u = q[3][i] / 65535f * 2 - 1, v = q[4][i] / 65535f * 2 - 1, w = 1 - Mathf.Abs(u) - Mathf.Abs(v), t = Mathf.Max(-w, 0); nor[i] = new Vector3(u + (u >= 0 ? -t : t), v + (v >= 0 ? -t : t), w).normalized; float T(int k) { float c = tint[k][i] / 255f; return c * c * most; } colours[i] = new Color(T(0), T(1), T(2), 0);
            }
            foreach (JsonValue part in parts) { int first = (int)N(part["vertexStart"]), end = first + (int)N(part["vertexCount"]); JsonValue a = part["uvMin"]!, b = part["uvSize"]!; for (int i = first; i < end; i++) uv[i] = new Vector2(N(a.Items[0]) + q[5][i] / 65535f * N(b.Items[0]), N(a.Items[1]) + q[6][i] / 65535f * N(b.Items[1])); }
            var m = new Mesh { vertices = p, normals = nor, uv = uv, colors = colours, subMeshCount = parts.Count };
            for (int k = 0; k < parts.Count; k++) { int first = (int)N(parts[k]["indexStart"]), many = (int)N(parts[k]["indexCount"]); var tri = new int[many]; for (int i = 0; i < many; i++) tri[i] = (int)index[first + i]; m.SetTriangles(tri, k); }
            m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }

        private static uint[] Planes(byte[] d, ref int at, int n, int width)
        {
            var v = new uint[n]; uint sum = 0, mask = width == 4 ? 0xFFFFFFFF : (1u << (8 * width)) - 1;
            for (int i = 0; i < n; i++) { uint x = 0; for (int b = 0; b < width; b++) x |= (uint)d[at + n * b + i] << (8 * b); v[i] = sum = unchecked(sum + x) & mask; } at += n * width; return v;
        }

        // --- Turned here ---------------------------------------------------------------------------------------------

        private sealed class Lathe
        {
            public readonly List<Vector3> P = new List<Vector3>(), N = new List<Vector3>(); public readonly List<Vector2> U = new List<Vector2>(); public readonly List<List<int>> Parts = new List<List<int>>();
            public Lathe Part() { Parts.Add(new List<int>()); return this; }

            /// <summary>A round bar along a line, with a thickness at each point.</summary>
            public Lathe Bar(IReadOnlyList<Vector3> line, IReadOnlyList<float> thick, int sides = 9)
            {
                int first = P.Count; Vector3 across = Vector3.right; float run = 0;
                for (int i = 0; i < line.Count; i++)
                {
                    Vector3 way = (line[Math.Min(i + 1, line.Count - 1)] - line[Math.Max(i - 1, 0)]).normalized; across = Vector3.ProjectOnPlane(across, way).normalized; if (across.sqrMagnitude < 0.5f) across = Vector3.ProjectOnPlane(Vector3.forward, way).normalized; Vector3 other = Vector3.Cross(way, across); if (i > 0) run += Vector3.Distance(line[i], line[i - 1]);
                    for (int k = 0; k <= sides; k++) { float a = k * Mathf.PI * 2 / sides; Vector3 n = across * Mathf.Cos(a) + other * Mathf.Sin(a); P.Add(line[i] + n * thick[i]); N.Add(n); U.Add(new Vector2((float)k / sides, run * 4)); }
                }
                for (int i = 0; i < line.Count - 1; i++) for (int k = 0; k < sides; k++) { int a = first + i * (sides + 1) + k, b = a + sides + 1; Parts[Parts.Count - 1].AddRange(new[] { a, a + 1, b, a + 1, b + 1, b }); }
                return this;
            }

            public Lathe Box(Vector3 mid, Vector3 size)
            {
                foreach (Vector3 n in new[] { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back })
                {
                    Vector3 a = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.up, b = Vector3.Cross(n, a); int f = P.Count; foreach ((float s, float t) in new[] { (-1f, -1f), (1f, -1f), (1f, 1f), (-1f, 1f) }) { P.Add(mid + Vector3.Scale(n + a * s + b * t, size / 2)); N.Add(n); U.Add(new Vector2(s, t) * 0.5f); }
                    // Unity shows the side from which the corners run clockwise.
                    bool turned = Vector3.Dot(Vector3.Cross(P[f + 1] - P[f], P[f + 2] - P[f]), n) > 0; Parts[Parts.Count - 1].AddRange(turned ? new[] { f, f + 1, f + 2, f, f + 2, f + 3 } : new[] { f, f + 2, f + 1, f, f + 3, f + 2 });
                }
                return this;
            }

            public Mesh Make(string name) { var m = new Mesh { name = name }; m.SetVertices(P); m.SetNormals(N); m.SetUVs(0, U); m.subMeshCount = Parts.Count; for (int i = 0; i < Parts.Count; i++) m.SetTriangles(Parts[i], i); m.RecalculateTangents(); m.RecalculateBounds(); return m; }
        }

        /// <summary>A shepherd's crook grown rather than made: a knotted ash pole, a head of horn that closes on itself, iron bands and three stubs of candle.</summary>
        private static Mesh Crook()
        {
            var l = new Lathe().Part(); var line = new List<Vector3>(); var thick = new List<float>();
            for (int i = 0; i <= 22; i++) { float t = i / 22f, y = Mathf.Lerp(-1.22f, 0.80f, t); line.Add(new Vector3(Mathf.Sin(t * 9) * 0.010f, y, Mathf.Cos(t * 7) * 0.008f)); thick.Add(0.019f + (i % 5 == 2 ? 0.005f : 0) - 0.004f * t); } l.Bar(line, thick);
            l.Part(); line.Clear(); thick.Clear(); for (int i = 0; i <= 26; i++) { float t = i / 26f, a = Mathf.Lerp(-0.2f, 4.9f, t), r = Mathf.Lerp(0.15f, 0.055f, t); line.Add(new Vector3(0, 0.93f, 0) + new Vector3(0, Mathf.Sin(a) * r, 0.13f - Mathf.Cos(a) * r * 0.95f) + (t < 0.12f ? new Vector3(0, -0.10f * (1 - t / 0.12f), -0.02f * (1 - t / 0.12f)) : Vector3.zero)); thick.Add(Mathf.Lerp(0.022f, 0.006f, t)); } l.Bar(line, thick);
            l.Part(); foreach (float y in new[] { -1.21f, -0.30f, 0.30f, 0.78f }) l.Bar(new[] { new Vector3(0, y - 0.018f, 0), new Vector3(0, y, 0), new Vector3(0, y + 0.018f, 0) }, new[] { 0.026f, 0.029f, 0.026f });
            l.Part(); foreach ((float a, float h) in new[] { (0.7f, 0.05f), (1.5f, 0.075f), (2.3f, 0.04f) }) { var at = new Vector3(0, 0.93f + Mathf.Sin(a) * 0.145f, 0.13f - Mathf.Cos(a) * 0.135f); l.Bar(new[] { at, at + Vector3.up * h, at + Vector3.up * (h + 0.004f) }, new[] { 0.014f, 0.011f, 0.001f }, 7); }
            return l.Make("crook");
        }

        private static Mesh Hammer()
        {
            var l = new Lathe().Part().Bar(new[] { new Vector3(0, -0.11f, 0), new Vector3(0, 0, 0), new Vector3(0, 0.24f, 0) }, new[] { 0.016f, 0.014f, 0.013f }); l.Part().Box(new Vector3(0, 0.25f, 0), new Vector3(0.045f, 0.05f, 0.13f)); return l.Make("hammer");
        }
    }
}
