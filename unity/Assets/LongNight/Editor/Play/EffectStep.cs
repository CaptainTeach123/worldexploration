#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using LongNight.Editor.Build;
using LongNight.Play;
using LongNight.Sound;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;
using UnityEngine.UIElements;

namespace LongNight.Editor.Play
{
    /// <summary>Makes the pictures and materials of effects, and the list by which the game finds everything.</summary>
    public static class EffectStep
    {
        /// <summary>Small things that come and go with the simulation: folder of the prefabs, and how their names begin.</summary>
        private static readonly (string Folder, string[] Starts)[] Things =
        {
            ("Things", new[] { "" }),
            ("Props", new[] { "grave_", "stone_" }),
            ("Dressing", new[] { "vigil" }),
        };

        [BuildStep(540, "Materials of effects", Version = 3, Optional = true)]
        public static void Materials()
        {
            PlayAssets assets = PlayPaths.Open<PlayAssets>(PlayPaths.Assets);
            PlayPaths.Make(PlayPaths.Materials);
            PlayPaths.Make(PlayPaths.Pictures);
            // Those of the town are borrowed by a later step.
            assets.materials.RemoveAll(m => !m.name.StartsWith("town_", StringComparison.Ordinal));
            Decal(assets, "veil", null, 0.3f, true);
            Decal(assets, "mark_blood", "blood_splat", 0.82f, false);
            Decal(assets, "mark_scorch", "scorch", 0.12f, false);
            Decal(assets, "mark_salt", "salt", 0.2f, false);
            Decal(assets, "mark_frost", "salt", 0.7f, false);
            Decal(assets, "mark_claw", "claw", 0.15f, false);
            Unlit(assets, "blood", "blood_drop", new Color(1, 1, 1, 0.95f), false);
            Unlit(assets, "spark", "spark", new Color(5.5f, 3.4f, 1.5f, 1), true);
            Unlit(assets, "ember", "spark", new Color(4.2f, 1.5f, 0.35f, 1), true);
            Unlit(assets, "frost", "spark", new Color(0.8f, 1.2f, 1.8f, 1), true);
            Unlit(assets, "splash", "spark", new Color(0.42f, 0.52f, 0.56f, 0.7f), false);
            Unlit(assets, "dust", "smoke", new Color(0.19f, 0.175f, 0.16f, 0.34f), false);
            Unlit(assets, "breath", "smoke", new Color(0.42f, 0.46f, 0.52f, 0.2f), false);
            Unlit(assets, "leaf", "leaf", Color.white, false);
            Unlit(assets, "flame", "flame", new Color(3.2f, 3.2f, 3.2f, 1), true);
            Unlit(assets, "trail", "trail", new Color(0.75f, 0.8f, 0.9f, 0.5f), false);
            Unlit(assets, "streak", "streak", new Color(0.34f, 0.35f, 0.4f, 0.34f), false);
            Unlit(assets, "aim", "aim", new Color(0.85f, 0.75f, 0.55f, 0.42f), false);
            Lit(assets, "plain_stone", new Color(0.2f, 0.2f, 0.19f), 0.25f);
            Lit(assets, "plain_iron", new Color(0.13f, 0.13f, 0.14f), 0.55f);
            Lit(assets, "plain_wax", new Color(0.72f, 0.66f, 0.5f), 0.45f);
            Lit(assets, "plain_reed", new Color(0.16f, 0.19f, 0.09f), 0.2f);
            EditorUtility.SetDirty(assets);
            AssetDatabase.SaveAssets();
        }

        [BuildStep(560, "List of things for the game", Version = 2)]
        public static void List()
        {
            PlayAssets assets = PlayPaths.Open<PlayAssets>(PlayPaths.Assets);
            assets.sounds = AssetDatabase.LoadAssetAtPath<SoundLibrary>(PlayPaths.Library);
            assets.panel = PlayPaths.Open<PanelSettings>(PlayPaths.Panel);
            assets.panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(PlayPaths.Theme);
            if (assets.panel.themeStyleSheet == null) throw new FileNotFoundException($"{PlayPaths.Theme} was not imported. Reimport Assets/LongNight/Game/Interface.");
            EditorUtility.SetDirty(assets.panel);
            assets.town = AssetDatabase.LoadAssetAtPath<TextAsset>(PlayPaths.Town);
            assets.materials.RemoveAll(m => m.name.StartsWith("town_", StringComparison.Ordinal));
            foreach (string surface in new[] { "board", "dark", "cloth" })
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>($"{PlayPaths.Surfaces}/{surface}.mat");
                if (m != null) assets.materials.Add(new PlayAssets.NamedMaterial { name = "town_" + surface, material = m });
                else Debug.LogWarning($"[Long Night] The material {surface} is missing in {PlayPaths.Surfaces}, so doors, shutters and stalls of the town stand still.");
            }
            assets.things.Clear();
            foreach ((string folder, string[] starts) in Things)
            {
                string path = $"{PlayPaths.Prefabs}/{folder}";
                if (!AssetDatabase.IsValidFolder(path)) continue;
                foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { path }))
                {
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                    if (prefab != null && Array.Exists(starts, s => prefab.name.StartsWith(s, StringComparison.Ordinal))) assets.things.Add(new PlayAssets.NamedPrefab { name = prefab.name, prefab = prefab });
                }
            }
            assets.things.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            if (!assets.things.Exists(t => t.name == "fire")) Debug.LogWarning($"[Long Night] The prefabs of small things are missing in {PlayPaths.Prefabs}/Things, so fires and forage are shown as plain shapes. The step \"Prefabs of buildings, props and trees\" makes them.");
            EditorUtility.SetDirty(assets);
            AssetDatabase.SaveAssetIfDirty(assets);
        }

        // --- Pictures ---

        private static Texture2D Picture(string name)
        {
            string path = $"{PlayPaths.Pictures}/{name}.png";
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(path) == null)
            {
                Texture2D made = Paint.Make(name);
                File.WriteAllBytes(path, made.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(made);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.alphaIsTransparency = true; importer.sRGBTexture = true; importer.wrapMode = TextureWrapMode.Clamp;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                importer.SaveAndReimport();
            }
            Texture2D? picture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            return picture != null ? picture : throw new IOException($"{path} could not be imported.");
        }

        // --- Materials ---

        private static Material Open(PlayAssets assets, string name, string shaderName)
        {
            Shader shader = Shader.Find(shaderName);
            if (shader == null) throw new InvalidOperationException($"The shader {shaderName} was not found. The High Definition Render Pipeline has to be installed: open Window > Package Manager and look for errors there.");
            string path = $"{PlayPaths.Materials}/{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(shader); AssetDatabase.CreateAsset(m, path); }
            else if (m.shader != shader) m.shader = shader;
            assets.materials.Add(new PlayAssets.NamedMaterial { name = name, material = m });
            return m;
        }

        private static void Close(Material m) { HDMaterial.ValidateMaterial(m); EditorUtility.SetDirty(m); }

        /// <summary>A picture that is as bright as it says at any exposure, for things that are too small or too quick to be lit.</summary>
        private static void Unlit(PlayAssets assets, string name, string picture, Color colour, bool adds)
        {
            Material m = Open(assets, name, "HDRP/Unlit");
            m.SetTexture("_UnlitColorMap", Picture(picture));
            // Unity takes this colour for one on a screen and makes it linear, which would turn a brightness of 5 into 40.
            m.SetColor("_UnlitColor", adds ? Stored(colour) : colour);
            m.SetFloat("_SurfaceType", 1);
            m.SetFloat("_BlendMode", adds ? 1 : 0);
            m.SetFloat("_DoubleSidedEnable", 1);
            m.SetFloat("_TransparentCullMode", 0);
            m.SetFloat("_TransparentZWrite", 0);
            m.SetFloat("_EnableFogOnTransparent", adds ? 0 : 1);
            Close(m);
        }

        private static Color Stored(Color linear) { Color c = linear.gamma; c.a = linear.a; return c; }

        private static void Lit(PlayAssets assets, string name, Color colour, float smoothness)
        {
            Material m = Open(assets, name, "HDRP/Lit");
            m.SetColor("_BaseColor", colour);
            m.SetFloat("_Smoothness", smoothness);
            Close(m);
        }

        /// <param name="picture">Null for the marks of a coming blow, which are painted while the game runs.</param>
        private static void Decal(PlayAssets assets, string name, string? picture, float smoothness, bool shines)
        {
            Material m = Open(assets, name, "HDRP/Decal");
            // The veil needs some picture here, or the variants that read pictures would be left out of a build.
            Texture2D cover = Picture(picture ?? "soft");
            m.SetTexture("_BaseColorMap", cover);
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_DecalBlend", 1);
            m.SetFloat("_AffectAlbedo", 1); m.SetFloat("_AffectNormal", 0); m.SetFloat("_AffectMetal", 0); m.SetFloat("_AffectAO", 0); m.SetFloat("_AffectSmoothness", 1);
            m.SetFloat("_Smoothness", smoothness);
            // Wetness lies where the colour lies.
            m.SetFloat("_MaskBlendSrc", 0);
            m.SetFloat("_AffectEmission", shines ? 1 : 0);
            m.SetInt("_DrawOrder", shines ? 5 : 1);
            if (shines)
            {
                m.SetTexture("_EmissiveColorMap", cover);
                m.SetFloat("_UseEmissiveIntensity", 0);
                m.SetColor("_EmissiveColorHDR", Color.white); m.SetColor("_EmissiveColor", Color.white);
                // The light of a warning is as strong at noon as at midnight.
                m.SetFloat("_EmissiveExposureWeight", 0);
            }
            Close(m);
        }
    }
}
