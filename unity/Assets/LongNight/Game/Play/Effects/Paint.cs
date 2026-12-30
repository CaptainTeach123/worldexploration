#nullable enable
using System;
using Unity.Collections;
using UnityEngine;

namespace LongNight.Play
{
    /// <summary>Pictures for effects, worked out from numbers. The editor saves them as files when the project is built.</summary>
    public static class Paint
    {
        public static readonly string[] All = { "blood_drop", "blood_splat", "scorch", "spark", "soft", "smoke", "trail", "streak", "aim", "leaf", "flame", "salt", "claw" };

        /// <summary>How many pictures lie in a sheet, across and down. Particles walk through them as they age, which fades them without a shader of our own.</summary>
        public static int Sheet(string name) => name == "smoke" || name == "flame" || name == "soft" ? 4 : 1;

        public static Texture2D Make(string name)
        {
            int size = name == "smoke" || name == "flame" ? 512 : name == "blood_splat" || name == "scorch" ? 256 : 128;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true, false) { name = name, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[size * size];
            int sheet = Sheet(name), cell = size / sheet;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // The first picture of a sheet is at the top left.
                    int frame = (sheet - 1 - y / cell) * sheet + x / cell;
                    float u = (x % cell + 0.5f) / cell, v = (y % cell + 0.5f) / cell, age = sheet == 1 ? 0 : frame / (float)(sheet * sheet - 1);
                    pixels[y * size + x] = Dot(name, u, v, age);
                }
            t.SetPixels(pixels);
            t.Apply(true);
            return t;
        }

        private static Color Dot(string name, float u, float v, float age)
        {
            float x = u * 2 - 1, y = v * 2 - 1, r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x);
            switch (name)
            {
                case "blood_drop": return new Color(0.16f, 0.008f, 0.006f, Edge(r, 0.75f, 0.12f));
                case "blood_splat":
                {
                    // Thrown along +V: a heavy pool near the bottom with fingers and drops flying off upwards.
                    float n = Fbm(u * 5, v * 5, 3), finger = Fbm(a * 2.3f, r * 1.2f, 21);
                    float pool = Edge(new Vector2(x * 1.25f, y + 0.35f).magnitude, 0.34f + finger * 0.42f, 0.06f), drops = 0;
                    for (int i = 0; i < 46; i++)
                    {
                        // Drops fly in a fan. The far ones are smaller and longer.
                        float away = Hash(i, 2), fan = (Hash(i, 1) - 0.5f) * 1.3f, py = -0.35f + away * 1.25f, px = fan * (0.25f + away * 0.9f), s = 0.022f + 0.06f * Hash(i, 3) * (1.15f - away);
                        float dx = x - px - fan * (y - py) * 0.6f, dy = y - py;
                        drops = Mathf.Max(drops, Edge(new Vector2(dx * 1.4f, dy / (1.2f + away * 1.6f)).magnitude, s, 0.02f));
                    }
                    float k = Mathf.Max(pool, drops) * Edge(r, 0.98f, 0.08f);
                    return new Color(0.09f + n * 0.05f, 0.004f, 0.004f, k * (0.8f + n * 0.2f));
                }
                case "scorch":
                {
                    float n = Fbm(u * 6, v * 6, 8);
                    return new Color(0.015f, 0.012f, 0.01f, Mathf.Clamp01((0.95f - r - n * 0.35f) * 2.2f) * (0.6f + n * 0.4f));
                }
                case "salt": { float n = Fbm(u * 14, v * 14, 4); return new Color(0.8f, 0.8f, 0.78f, Edge(r, 0.9f, 0.2f) * Rise(0.45f, 0.62f, n)); }
                case "claw":
                {
                    float k = 0;
                    for (int i = -1; i <= 1; i++) k = Mathf.Max(k, Edge(Mathf.Abs(x - i * 0.42f + y * y * 0.14f), 0.075f * (1 - y * y), 0.04f));
                    return new Color(0.02f, 0.014f, 0.01f, k * 0.9f);
                }
                case "spark": return new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - r), 1.4f));
                case "soft": return new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1 - r), 1.6f) * (1 - age) * Mathf.Clamp01(age * 10 + 0.25f));
                case "smoke":
                {
                    float n = Fbm(u * 3 + age * 1.5f, v * 3 - age * 2, 5);
                    float k = Mathf.Clamp01((0.92f - r) * 1.8f) * Rise(0.22f + age * 0.3f, 0.78f, n);
                    return new Color(1, 1, 1, k * (1 - age) * Mathf.Clamp01(age * 8 + 0.2f));
                }
                case "flame":
                {
                    float n = Fbm(u * 3, v * 2.4f - age * 4, 9) - 0.5f, sway = (Fbm(age * 5, v, 2) - 0.5f) * v * 0.7f;
                    float width = 0.52f * Mathf.Pow(Mathf.Clamp01(1 - v), 0.72f) * Rise(0, 0.16f, v);
                    float k = Mathf.Clamp01((width - Mathf.Abs(x + sway + n * v * 0.9f)) * 5), hot = Mathf.Clamp01(k * (1.2f - v));
                    float dying = Mathf.Clamp01(1.6f - age * 1.6f) * Mathf.Clamp01(age * 8 + 0.15f);
                    return new Color(1, Mathf.Lerp(0.16f, 0.62f, hot), Mathf.Lerp(0.02f, 0.2f, hot * hot), k * dying);
                }
                // Along U from the blade to the end of its trail, across V.
                case "trail": return new Color(1, 1, 1, Mathf.Pow(1 - u, 1.8f) * Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(y)), 0.6f) * (0.55f + 0.45f * Fbm(u * 2, v * 9, 6)));
                case "streak": return new Color(1, 1, 1, Mathf.Pow(1 - u, 1.4f) * Mathf.Pow(Mathf.Clamp01(1 - Mathf.Abs(y)), 1.5f) * Rise(0.25f, 0.8f, Fbm(u * 1.5f, v * 12, 11)));
                case "aim": return new Color(1, 1, 1, Edge(Mathf.Abs(y), 0.4f, 0.4f) * Rise(0, 0.12f, u) * Rise(1, 0.7f, u));
                case "leaf": { float w = 0.5f * Mathf.Sin(Mathf.Clamp01(v) * Mathf.PI); return new Color(0.24f, 0.12f, 0.04f, Edge(Mathf.Abs(x), w, 0.06f)); }
                default: return Color.white;
            }
        }

        /// <summary>0 below the first number and 1 above the second.</summary>
        private static float Rise(float from, float to, float v) { float t = Mathf.Clamp01((v - from) / (to - from)); return t * t * (3 - 2 * t); }
        private static float Edge(float d, float at, float soft) => Mathf.Clamp01((at - d) / soft + 0.5f);

        private static float Hash(int x, int y, int seed = 0)
        {
            uint h = unchecked((uint)(x * 374761393 + y * 668265263 + seed * 1274126177));
            h = unchecked((h ^ (h >> 13)) * 1274126177);
            return ((h ^ (h >> 16)) & 0xffff) / 65535f;
        }

        private static float Value(float x, float y, int seed, int wrap)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            int W(int n) => wrap == 0 ? n : (n % wrap + wrap) % wrap;
            return Mathf.Lerp(Mathf.Lerp(Hash(W(ix), W(iy), seed), Hash(W(ix + 1), W(iy), seed), fx), Mathf.Lerp(Hash(W(ix), W(iy + 1), seed), Hash(W(ix + 1), W(iy + 1), seed), fx), fy);
        }

        private static float Fbm(float x, float y, int seed) => Value(x, y, seed, 0) * 0.55f + Value(x * 2.1f, y * 2.1f, seed + 1, 0) * 0.3f + Value(x * 4.3f, y * 4.3f, seed + 2, 0) * 0.15f;

        /// <summary>Soft noise of 256 by 256 that repeats, spread evenly over the whole range.</summary>
        internal static void Noise(NativeArray<byte> into, int seed)
        {
            var v = new float[256 * 256];
            for (int y = 0; y < 256; y++)
                for (int x = 0; x < 256; x++)
                {
                    float n = Value(x / 16f, y / 16f, seed, 16) * 0.55f + Value(x / 8f, y / 8f, seed + 1, 32) * 0.28f + Value(x / 4f, y / 4f, seed + 2, 64) * 0.17f;
                    v[y * 256 + x] = n;
                }
            float low = Mathf.Min(v), high = Mathf.Max(v);
            for (int i = 0; i < v.Length; i++) into[i] = (byte)(255 * (v[i] - low) / Math.Max(1e-4f, high - low));
        }
    }
}
