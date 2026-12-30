#nullable enable
using System;
using LongNight.Editor.Build;
using UnityEditor;
using UnityEngine;

namespace LongNight.Editor.World
{
    /// <summary>Small pictures that are nothing but mathematics: rain, flakes, fire, and the noise of the mist.</summary>
    public static class PictureStep
    {
        public const string Streak = "streak", Dot = "dot", Ring = "ring", Fire = "fire", Mist = "mist";

        [BuildStep(105, "Pictures for weather and fire", Version = 2)]
        public static void Run()
        {
            Paths.Make(Paths.Textures);
            Save(Picture(Streak, 16, 128, (u, v) => Soft(Math.Abs(u - 0.5f) * 2) * Mathf.Sin(v * Mathf.PI)));
            Save(Picture(Dot, 64, 64, (u, v) => Soft(Radius(u, v))));
            Save(Picture(Ring, 64, 64, (u, v) => { float r = Radius(u, v); return Mathf.Exp(-(r - 0.78f) * (r - 0.78f) * 90); }));
            Save(Picture(Fire, 64, 64, (u, v) => { float r = Radius(u, v * 0.86f + 0.07f + 0.10f * Mathf.Sin(u * 9)); return Mathf.Pow(Soft(r), 1.4f); }));
            Save(Clouds());
        }

        public static Texture2D Get(string name) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Paths.Textures}{name}.asset");
        public static Texture3D GetMist() => AssetDatabase.LoadAssetAtPath<Texture3D>($"{Paths.Textures}{Mist}.asset");

        private static float Radius(float u, float v) => new Vector2(u * 2 - 1, v * 2 - 1).magnitude;
        private static float Soft(float r) => Mathf.SmoothStep(1, 0, r);

        private static Texture2D Picture(string name, int width, int height, Func<float, float, float> alpha)
        {
            var t = new Texture2D(width, height, TextureFormat.RGBA32, true, false) { name = name, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[width * height];
            for (int j = 0; j < height; j++)
                for (int i = 0; i < width; i++) { byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(alpha((i + 0.5f) / width, (j + 0.5f) / height)) * 255); pixels[j * width + i] = new Color32(255, 255, 255, a); }
            t.SetPixels32(pixels);
            t.Apply(true, false);
            return t;
        }

        /// <summary>Wisps that repeat without a seam in every direction, denser near the ground, with bare air between them.</summary>
        private static Texture3D Clouds()
        {
            const int n = 64, high = 32;
            var t = new Texture3D(n, high, n, TextureFormat.RGBA32, false) { name = Mist, wrapMode = TextureWrapMode.Repeat };
            var pixels = new Color32[n * high * n];
            for (int z = 0; z < n; z++)
            {
                for (int y = 0; y < high; y++)
                {
                    for (int x = 0; x < n; x++)
                    {
                        float sum = 0, weight = 0.5f;
                        for (int octave = 0, cells = 4; octave < 4; octave++, cells *= 2) { sum += weight * Value(x / (float)n * cells, y / (float)high * Math.Max(1, cells / 2), z / (float)n * cells, cells, Math.Max(1, cells / 2), octave); weight *= 0.5f; }
                        byte a = (byte)Mathf.RoundToInt(Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.47f, 0.74f, sum)) * 255);
                        pixels[(z * high + y) * n + x] = new Color32(255, 255, 255, a);
                    }
                }
            }
            t.SetPixels32(pixels);
            t.Apply(false, false);
            return t;
        }

        private static float Value(float x, float y, float z, int wrap, int wrapY, int seed)
        {
            int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y), k = Mathf.FloorToInt(z);
            float u = Mathf.SmoothStep(0, 1, x - i), v = Mathf.SmoothStep(0, 1, y - j), w = Mathf.SmoothStep(0, 1, z - k);
            float At(int a, int b, int c) { unchecked { uint h = (uint)(((i + a) % wrap) * 73856093 ^ ((j + b) % wrapY) * 19349663 ^ ((k + c) % wrap) * 83492791 ^ seed * 961748927); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xFFFF) / 65535f; } }
            return Mathf.Lerp(
                Mathf.Lerp(Mathf.Lerp(At(0, 0, 0), At(1, 0, 0), u), Mathf.Lerp(At(0, 1, 0), At(1, 1, 0), u), v),
                Mathf.Lerp(Mathf.Lerp(At(0, 0, 1), At(1, 0, 1), u), Mathf.Lerp(At(0, 1, 1), At(1, 1, 1), u), v), w);
        }

        /// <summary>Keeps the asset and its id when it is there already, so that nothing loses its reference.</summary>
        private static void Save(Texture texture)
        {
            string path = $"{Paths.Textures}{texture.name}.asset";
            Texture? old = AssetDatabase.LoadAssetAtPath<Texture>(path);
            if (old == null) { AssetDatabase.CreateAsset(texture, path); return; }
            EditorUtility.CopySerialized(texture, old);
            EditorUtility.SetDirty(old);
        }
    }
}
