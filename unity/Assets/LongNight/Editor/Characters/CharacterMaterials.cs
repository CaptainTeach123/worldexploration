#nullable enable
using System.Collections;
using System.Collections.Generic;
using LongNight.Editor.Build;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace LongNight.Editor.Characters
{
    /// <summary>
    /// Materials of people and beasts. They use the weather shader of the world when it has been made, so that rain
    /// darkens a coat as it darkens a wall, and the Lit shader of HDRP otherwise. Both have the same properties.
    /// </summary>
    public static class CharacterMaterials
    {
        public const string Weave = CharacterPaths.Materials + "weave.png";
        public static readonly string[] Bodies = { "soldier", "merchant", "farmer", "cook", "professor", "veteran", "hunter", "townsman", "townswoman", "guard", "voice", "warden", "marrow", "saint" };

        /// <summary>A thing that comes from a body, as the grapnel does, is painted on the picture of that body.</summary>
        public static bool IsBody(string name) => System.Array.IndexOf(Bodies, name) >= 0;

        /// <summary>The small demons of the night, made by tools/unity/fiends.py. Each has a fourth picture, of what glows: eyes, and the cracks of the drowned one.</summary>
        public static readonly string[] Fiends = { "ribling", "murmur_shroud", "murmur_drowned", "crawler" };

        /// <summary>
        /// Two garments of each body: the linear colour by which the shader finds it, reach in stops, reach in hue, and how much brighter
        /// the cloth is on the whole. Townsfolk wear them in other dyes, see LongNight.Motion.Cast. The mask cannot serve for that: it
        /// takes the merchant's face for cloth and the townswoman's apron for skin.
        /// </summary>
        private static readonly Dictionary<string, (Vector4 A, Vector4 B, Vector4 Reach)> Keys = new Dictionary<string, (Vector4, Vector4, Vector4)>
        {
            ["townsman"] = (new Vector4(0.155f, 0.040f, 0.002f, 2.4f), new Vector4(0.028f, 0.015f, 0.009f, 1.7f), new Vector4(0.60f, 0.35f, 1.1f, 1.1f)),
            ["townswoman"] = (new Vector4(0.0140f, 0.0155f, 0.0050f, 2.0f), new Vector4(0.38f, 0.326f, 0.244f, 2.6f), new Vector4(0.50f, 0.32f, 1.3f, 1.1f)),
            ["farmer"] = (new Vector4(0.125f, 0.062f, 0.028f, 2.0f), new Vector4(0.070f, 0.050f, 0.035f, 2.0f), new Vector4(0.30f, 0.30f, 1.1f, 1.1f)),
            ["merchant"] = (new Vector4(0.0045f, 0.025f, 0.024f, 2.0f), new Vector4(0.0121f, 0.0087f, 0.0124f, 1.6f), new Vector4(0.60f, 0.40f, 1.1f, 1.24f)),
            ["cook"] = (new Vector4(0.0065f, 0.0075f, 0.0110f, 2.0f), new Vector4(0.050f, 0.018f, 0.006f, 2.2f), new Vector4(0.40f, 0.45f, 1.45f, 1.1f)),
            ["hunter"] = (new Vector4(0.028f, 0.032f, 0.042f, 2.0f), new Vector4(0.036f, 0.023f, 0.0135f, 2.0f), new Vector4(0.30f, 0.25f, 1.1f, 1.1f)),
            ["soldier"] = (new Vector4(0.0037f, 0.0043f, 0.0055f, 2.2f), new Vector4(0.040f, 0.036f, 0.031f, 1.6f), new Vector4(0.50f, 0.25f, 1.63f, 1.1f)),
            ["guard"] = (new Vector4(0.0558f, 0.0003f, 0.0017f, 3.0f), new Vector4(0, 0, 0, 1), new Vector4(0.60f, 0.30f, 1.18f, 1)),
        };
        /// <summary>Plain materials of the things that people hold: linear colour, metal and smoothness.</summary>
        public static readonly Dictionary<string, (Color Colour, float Metal, float Smooth)> Plain = new Dictionary<string, (Color, float, float)>
        {
            ["steel"] = (new Color(0.56f, 0.57f, 0.60f), 1, 0.68f), ["iron"] = (new Color(0.20f, 0.20f, 0.215f), 1, 0.42f), ["timber"] = (new Color(0.15f, 0.095f, 0.055f), 0, 0.28f), ["leather"] = (new Color(0.09f, 0.05f, 0.032f), 0, 0.36f),
            ["cloth"] = (new Color(0.30f, 0.27f, 0.22f), 0, 0.12f), ["horn"] = (new Color(0.36f, 0.31f, 0.24f), 0, 0.40f), ["wax"] = (new Color(0.62f, 0.52f, 0.36f), 0, 0.45f),
            ["straw"] = (new Color(0.27f, 0.185f, 0.08f), 0, 0.22f), ["page"] = (new Color(0.55f, 0.50f, 0.39f), 0, 0.18f), ["leaf"] = (new Color(0.055f, 0.085f, 0.035f), 0, 0.30f), ["water"] = (new Color(0.018f, 0.024f, 0.026f), 0, 0.94f),
        };

        [BuildStep(300, "Characters: materials", Version = 9, Optional = true)]
        public static IEnumerator Run()
        {
            CharacterPaths.Make(CharacterPaths.Materials); MakeWeave(); Shader shader = Shader.Find("LongNight/Surface"); if (shader == null) shader = Shader.Find("HDRP/Lit");
            if (shader == null) throw new System.InvalidOperationException("The shader HDRP/Lit was not found. Check in the Package Manager that High Definition RP is installed, and in Project Settings > Graphics that it is active.");
            int done = 0;
            foreach (string b in Bodies)
            {
                Body(shader, b, b + "_body", Color.white, b);
                yield return (float)++done / (Bodies.Length + 2);
            }
            foreach (string b in Fiends) if (System.IO.File.Exists(CharacterPaths.Pictures + b + "_body_base.jpg")) Body(shader, b, b + "_body", Color.white, "fiend");
            Body(shader, "hound", "hound_hide", Color.white, "hound"); Glow("hound_eyes", new Color(1, 0.618f, 0.218f), 90); Glow("glass", new Color(1, 0.55f, 0.2f), 60); Glow("flame", new Color(1, 0.55f, 0.2f), 260);
            foreach (KeyValuePair<string, (Color Colour, float Metal, float Smooth)> p in Plain)
            {
                var m = new Material(shader) { name = p.Key, enableInstancing = true }; Weather(m, 0.5f); m.SetColor("_BaseColor", Stored(p.Value.Colour)); m.SetFloat("_Metallic", p.Value.Metal); m.SetFloat("_Smoothness", p.Value.Smooth); m.SetFloat("_DoubleSidedEnable", 1); m.SetFloat("_DoubleSidedNormalMode", 0); if (m.HasProperty("_VertexTint")) m.SetFloat("_VertexTint", 1); Finish(m, "gear_" + p.Key);
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>A material keeps this colour as on a screen, and Unity makes it linear again.</summary>
        private static Color Stored(Color linear) { Color c = linear.gamma; c.a = 1; return c; }

        public static Material Of(string name) => CharacterPaths.Need<Material>(CharacterPaths.Materials + name + ".mat");

        private static void Body(Shader shader, string name, string pictures, Color dye, string kind)
        {
            var m = new Material(shader) { name = name }; string p = CharacterPaths.Pictures + pictures; bool cloth = kind != "warden" && kind != "hound"; Weather(m, kind == "warden" ? 0.35f : 0.6f);
            m.SetColor("_BaseColor", Stored(dye)); m.SetTexture("_BaseColorMap", CharacterPaths.Need<Texture2D>(p + "_base.jpg")); m.SetTexture("_NormalMap", CharacterPaths.Need<Texture2D>(p + "_normal.jpg")); m.SetFloat("_NormalScale", 1.15f); m.SetTexture("_MaskMap", CharacterPaths.Need<Texture2D>(p + "_mask.png"));
            m.SetFloat("_Metallic", 1); m.SetFloat("_MetallicRemapMin", 0); m.SetFloat("_MetallicRemapMax", 1); m.SetFloat("_SmoothnessRemapMin", 0); m.SetFloat("_SmoothnessRemapMax", 1); m.SetFloat("_AORemapMin", 0); m.SetFloat("_AORemapMax", 1);
            // Coats, hems and hair are single sheets, which must be seen and lit from both sides.
            m.SetFloat("_DoubleSidedEnable", 1); m.SetFloat("_DoubleSidedNormalMode", 0); m.SetFloat("_EnableGeometricSpecularAA", 1);
            // The town is drained of colour, and its people would stand in it like cut-outs. The pictures also differ much in brightness.
            if (m.HasProperty("_Grade")) m.SetVector("_Grade", new Vector4(kind == "townswoman" || kind == "saint" ? 0.75f : kind == "guard" || kind == "warden" ? 1.25f : 0.95f, 0.10f, 0.72f, 1));
            // The mask keeps the weave off the skin.
            if (cloth && m.HasProperty("_DetailMap")) { m.SetTexture("_DetailMap", CharacterPaths.Need<Texture2D>(Weave)); m.SetTextureScale("_DetailMap", new Vector2(34, 34)); m.SetFloat("_LinkDetailsWithBase", 0); m.SetFloat("_DetailAlbedoScale", 0.55f); m.SetFloat("_DetailNormalScale", 0.75f); m.SetFloat("_DetailSmoothnessScale", 0.6f); }
            // A cold light, as strong as that of the hound's eyes. The picture says where, and how faint.
            if (kind == "fiend") { m.SetTexture("_EmissiveColorMap", CharacterPaths.Need<Texture2D>(p + "_glow.png")); m.SetFloat("_UseEmissiveIntensity", 0); m.SetFloat("_AlbedoAffectEmissive", 0); m.SetColor("_EmissiveColor", new Color(0.62f, 0.82f, 1) * 90); }
            Finish(m, name);
        }

        /// <summary>Rain soaks in, and nobody is ever cut away by the roof that is. Stains and warnings on the ground do not climb up legs.</summary>
        private static void Weather(Material m, float porous) { if (m.HasProperty("_Porous")) m.SetFloat("_Porous", porous); if (m.HasProperty("_Whole")) m.SetFloat("_Whole", 1); if (m.HasProperty("_Body")) m.SetFloat("_Body", 1); }

        private static void Glow(string name, Color colour, float strength)
        {
            Shader s = Shader.Find("HDRP/Unlit"); if (s == null) throw new System.InvalidOperationException("The shader HDRP/Unlit was not found. Check that High Definition RP is installed.");
            var m = new Material(s) { name = name }; m.SetColor("_UnlitColor", colour); m.SetColor("_EmissiveColor", colour * strength); if (m.HasProperty("_EmissiveColorLDR")) m.SetColor("_EmissiveColorLDR", colour); Finish(m, name == "hound_eyes" ? name : "gear_" + name);
        }

        /// <summary>
        /// HDRP sets keywords and passes only for shaders that it knows by name. So the material goes through Lit, whose
        /// properties and keywords ours shares, and comes back. Without this it would lose its relief and its mask.
        /// </summary>
        private static void Finish(Material m, string file)
        {
            Shader wanted = m.shader; bool ours = wanted.name.StartsWith("LongNight/", System.StringComparison.Ordinal); float porous = ours ? m.GetFloat("_Porous") : 0; Vector4 grade = ours ? m.GetVector("_Grade") : Vector4.zero;
            if (ours) { m.shader = Shader.Find("HDRP/Lit"); m.SetFloat("_SupportDecals", 0); }
            if (!HDMaterial.ValidateMaterial(m)) Debug.LogWarning($"[Long Night] HDRP did not recognise the shader of the material {file}.");
            if (ours)
            {
                m.shader = wanted; Weather(m, porous); m.SetVector("_Grade", grade);
                if (Keys.TryGetValue(file, out (Vector4 A, Vector4 B, Vector4 Reach) k)) { m.SetVector("_DyeKeyA", k.A); m.SetVector("_DyeKeyB", k.B); m.SetVector("_DyeReach", k.Reach); }
            }
            CharacterPaths.Keep(m, CharacterPaths.Materials + file + ".mat");
        }

        /// <summary>A small twill, in the channels of an HDRP detail map: brightness, normal y, smoothness, normal x.</summary>
        private static void MakeWeave()
        {
            const int N = 256; var h = new float[N, N]; var t = new Texture2D(N, N, TextureFormat.RGBA32, false, true); var random = new System.Random(7); var warp = new float[32]; var weft = new float[32]; for (int i = 0; i < 32; i++) { warp[i] = (float)random.NextDouble(); weft[i] = (float)random.NextDouble(); }
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                int a = x / 8, b = y / 8; bool over = (a + b) % 4 < 2; float u = (x % 8 + 0.5f) / 8 - 0.5f, v = (y % 8 + 0.5f) / 8 - 0.5f, across = over ? u : v, along = over ? v : u;
                h[y, x] = Mathf.Sqrt(Mathf.Max(0, 1 - across * across * 3.6f)) * (1 - along * along * 0.5f) * 0.8f + 0.2f * (over ? warp[a] : weft[b]);
            }
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float dx = h[y, (x + 1) % N] - h[y, (x + N - 1) % N], dy = h[(y + 1) % N, x] - h[(y + N - 1) % N, x]; Vector3 n = new Vector3(-dx * 1.6f, -dy * 1.6f, 1).normalized; t.SetPixel(x, y, new Color(0.32f + 0.36f * h[y, x], n.y * 0.5f + 0.5f, 0.62f - 0.24f * h[y, x], n.x * 0.5f + 0.5f));
            }
            t.Apply(); byte[] png = t.EncodeToPNG(); Object.DestroyImmediate(t); if (System.IO.File.Exists(Weave) && System.Linq.Enumerable.SequenceEqual(System.IO.File.ReadAllBytes(Weave), png)) return; System.IO.File.WriteAllBytes(Weave, png); AssetDatabase.ImportAsset(Weave);
            var i2 = (TextureImporter)AssetImporter.GetAtPath(Weave); i2.sRGBTexture = false; i2.alphaIsTransparency = false; i2.mipmapEnabled = true; i2.textureCompression = TextureImporterCompression.CompressedHQ; i2.wrapMode = TextureWrapMode.Repeat; i2.SaveAndReimport();
        }
    }
}
