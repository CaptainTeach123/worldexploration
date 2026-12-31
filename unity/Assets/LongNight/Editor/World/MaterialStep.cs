#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LongNight.Editor.Build;
using LongNight.Editor.World.Files;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace LongNight.Editor.World
{
    /// <summary>Makes a material for each entry of Art/materials.json, except those of people.</summary>
    public static class MaterialStep
    {
        /// <summary>
        /// How each surface is darkened and drained: strength, step between light and dark, colour that is left, and
        /// share of the roughness that is left. The pictures show clean stone and earth.
        /// </summary>
        private static readonly Dictionary<string, Vector4> Grades = new Dictionary<string, Vector4>
        {
            ["ashlar"] = new Vector4(0.62f, 0.36f, 0.34f, 0.84f), ["rubble"] = new Vector4(0.60f, 0.32f, 0.36f, 0.86f), ["flag"] = new Vector4(0.58f, 0.46f, 0.30f, 0.80f), ["cobble"] = new Vector4(0.56f, 0.46f, 0.30f, 0.78f),
            ["dressed"] = new Vector4(0.54f, 0.30f, 0.36f, 0.84f), ["block"] = new Vector4(0.56f, 0.30f, 0.36f, 0.84f), ["marble"] = new Vector4(0.56f, 0.24f, 0.34f, 0.80f), ["slate"] = new Vector4(0.60f, 0.30f, 0.34f, 0.74f),
            ["rock"] = new Vector4(0.64f, 0.30f, 0.40f, 0.84f), ["boulder"] = new Vector4(0.62f, 0.30f, 0.38f, 0.82f), ["plaster"] = new Vector4(0.50f, 0.30f, 0.46f, 0.96f), ["timber"] = new Vector4(0.58f, 0.22f, 0.55f, 0.88f),
            ["hewn"] = new Vector4(0.62f, 0.20f, 0.55f, 0.88f), ["board"] = new Vector4(0.62f, 0.20f, 0.55f, 0.88f), ["bark"] = new Vector4(0.60f, 0.26f, 0.50f, 0.90f), ["soil"] = new Vector4(0.55f, 0.24f, 0.55f, 0.88f),
            ["thatch"] = new Vector4(0.66f, 0.16f, 0.60f, 0.96f), ["cloth"] = new Vector4(0.80f, 0.10f, 0.72f, 1f), ["iron"] = new Vector4(0.80f, 0.20f, 0.70f, 0.82f), ["grille"] = new Vector4(0.74f, 0.20f, 0.60f, 0.78f), ["lid"] = new Vector4(0.95f, 0.10f, 0.35f, 0.80f), ["lidstone"] = new Vector4(1.10f, 0.12f, 0.40f, 0.90f), ["lidwood"] = new Vector4(0.62f, 0.22f, 0.50f, 0.90f),
        };

        private static readonly Vector4 FoliageGrade = new Vector4(0.62f, 0.16f, 0.58f, 0.90f);

        [BuildStep(110, "Materials", Version = 6)]
        public static IEnumerator Run()
        {
            Paths.Make(Paths.Materials);
            MaterialFile file = JsonFile.Read<MaterialFile>(Paths.MaterialFile);
            Catalog catalog = JsonFile.Read<Catalog>(Paths.Catalog);
            int done = 0;
            foreach (KeyValuePair<string, MaterialEntry> m in file.materials)
            {
                if (m.Value.kind != "character" && m.Value.kind != "beam" && !m.Key.StartsWith("hound", StringComparison.Ordinal)) Build(m.Key, m.Key, m.Value, Color.white);
                yield return 0.7f * ++done / file.materials.Count;
            }
            var made = new HashSet<string>();
            foreach (CatalogMesh mesh in catalog.meshes)
            {
                if (mesh.tints == null) continue;
                yield return 0.75f;
                foreach (float[] tint in mesh.tints)
                    foreach (string name in mesh.materials)
                        if (file.materials.TryGetValue(name, out MaterialEntry? entry)) { Color c = Tint(entry, tint); if (c != Color.white && made.Add(Key(name, c))) Build(Key(name, c), name, entry, c); }
            }
            yield return 0.8f;
            Ground(file.terrain);
            Marks(file.marks ?? throw new InvalidOperationException("Art/materials.json has no \"marks\". Run tools/unity/materials.ts."), file.wallMarks ?? throw new InvalidOperationException("Art/materials.json has no \"wallMarks\". Run tools/unity/materials.ts."));
            Particles();
            AssetDatabase.SaveAssets();
        }

        /// <summary>The material for a part of a mesh with a tint, or null when it was never made.</summary>
        public static Material? Get(MaterialFile file, string name, float[]? tint = null)
        {
            if (!file.materials.TryGetValue(name, out MaterialEntry? entry)) return null;
            Color c = tint == null ? Color.white : Tint(entry, tint);
            return Load(c == Color.white ? name : Key(name, c));
        }

        public static Material? Load(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{Paths.Materials}{name}.mat");

        /// <summary>Leaves take a tint as it is. Wood and stone take only its brightness.</summary>
        private static Color Tint(MaterialEntry entry, float[] t)
        {
            if (entry.kind == "foliage") return new Color(t[0], t[1], t[2]);
            float k = 0.4f + 0.2f * (t[0] + t[1] + t[2]);
            return Mathf.Abs(k - 1) < 0.01f ? Color.white : new Color(k, k, k);
        }

        private static string Key(string name, Color c) => $"{name}~{Mathf.RoundToInt(c.r * 100)}-{Mathf.RoundToInt(c.g * 100)}-{Mathf.RoundToInt(c.b * 100)}";

        private static void Build(string asset, string name, MaterialEntry e, Color tint)
        {
            Shader surface = Shader.Find(Paths.Surface);
            Save(asset, surface, m =>
            {
                Color colour = e.tint != null ? Linear(e.tint) : e.color != null ? Linear(e.color) : Color.white;
                if (e.kind == "glass") colour *= e.albedo;
                m.SetColor("_BaseColor", Stored(colour * tint));
                m.SetTexture("_BaseColorMap", Picture(e.picture));
                m.SetTexture("_NormalMap", Picture(e.normal));
                m.SetTexture("_MaskMap", Picture(e.mask));
                m.SetTextureScale("_BaseColorMap", Vector2.one * (e.uvInMetres ? 1 / e.tile : 1));
                m.SetFloat("_NormalScale", e.normalStrength);
                m.SetFloat("_Metallic", e.metallic);
                m.SetFloat("_MetallicRemapMin", 0);
                m.SetFloat("_MetallicRemapMax", e.metallic);
                m.SetFloat("_Smoothness", 1 - e.roughness);
                m.SetFloat("_SmoothnessRemapMin", 1 - e.roughness);
                m.SetFloat("_SmoothnessRemapMax", 1);
                m.SetFloat("_EnableGeometricSpecularAA", 1);

                bool foliage = e.kind == "foliage", building = e.kind == "surface" && !e.doubleSided;
                m.SetFloat("_AlphaCutoffEnable", foliage ? 1 : 0);
                m.SetFloat("_AlphaCutoff", e.alphaCutoff);
                m.SetFloat("_DoubleSidedEnable", foliage || building || e.doubleSided ? 1 : 0);
                // 2 leaves the normal alone, as leaves carry that of their crown. 0 turns it over for cloth, and for the inside of opened walls.
                m.SetFloat("_DoubleSidedNormalMode", foliage ? 2 : 0);
                m.SetFloat("_SupportDecals", foliage || e.lid ? 0 : 1);
            }, m =>
            {
                m.SetFloat("_VertexTint", e.vertexColour ? 1 : 0);
                m.SetFloat("_Hollow", e.kind == "surface" && !e.doubleSided ? 1 : 0);
                m.SetFloat("_Crown", Array.IndexOf(OfTrees, name) >= 0 ? 1 : 0);
                m.SetFloat("_Cut", e.cut);
                m.SetFloat("_Lid", e.lid ? 1 : 0);
                m.SetFloat("_Moss", e.moss);
                m.SetFloat("_Porous", e.kind == "foliage" ? 0.35f : e.porous);
                m.SetFloat("_Puddles", e.puddles);
                m.SetFloat("_HideRepeat", e.hideRepeat ? 0.8f : 0);
                m.SetFloat("_Sway", e.sway);
                m.SetVector("_Grade", e.kind == "foliage" ? FoliageGrade : Grades.TryGetValue(Alike(name), out Vector4 g) ? g : new Vector4(e.kind == "sculpt" ? 0.62f : 1, e.kind == "sculpt" ? 0.2f : 0, e.kind == "sculpt" ? 0.5f : 1, 1));
                Glow(m, name, e);
            });
        }

        /// <summary>What trees are made of. picture.py and ClipAudit/cutaway.py have the same list.</summary>
        private static readonly string[] OfTrees = { "bark", "leaf_oak", "leaf_bough", "leaf_pine", "leaf_beard", "leaf_twig" };

        /// <summary>Things that hang or wave are made of the same stuff as those that stand still.</summary>
        private static string Alike(string name) => name switch { "hang_iron" => "grille", "hang_board" => "board", "hang_cloth" => "cloth", "linen" => "cloth", _ => name };

        /// <summary>Things that shine by themselves, in nits. White paper by moonlight has about 5 at the exposure of the night.</summary>
        private static void Glow(Material m, string name, MaterialEntry e)
        {
            (float kind, Color colour) = name switch
            {
                "pane" => (1f, Linear(e.glow ?? new[] { 0.95f, 0.43f, 0.12f }) * 17),
                "stained" => (2f, new Color(1, 0.86f, 0.68f) * 60),
                "flame" => (3f, Linear(e.color ?? new[] { 1f, 0.55f, 0.2f }) * 95),
                "ember" => (4f, Linear(e.emissive ?? new[] { 1f, 0.22f, 0.04f }) * 260),
                "hang_flame" => (3f, Linear(e.color ?? new[] { 1f, 0.55f, 0.2f }) * 95),
                "stream" => (5f, Color.black),
                "wax" or "hang_wax" => (3f, new Color(0.9f, 0.42f, 0.14f) * 0.9f),
                _ => (0f, Color.black),
            };
            m.SetFloat("_Glow", kind);
            m.SetColor("_GlowColor", colour);
        }

        private static void Ground(TerrainEntry terrain)
        {
            if (terrain.layers.Length != 5) throw new InvalidOperationException($"The ground has {terrain.layers.Length} layers in Art/materials.json, and the shader takes 5.");
            Save("ground", Shader.Find(Paths.Ground), m =>
            {
                m.SetFloat("_EnableGeometricSpecularAA", 1);
                // A mask switches occlusion on in the shader. The layers bring their own.
                m.SetTexture("_MaskMap", Picture(terrain.layers[0].mask));
            }, m =>
            {
                for (int i = 0; i < 5; i++)
                {
                    m.SetTexture($"_LayerBase{i}", Picture(terrain.layers[i].picture));
                    m.SetTexture($"_LayerNormal{i}", Picture(terrain.layers[i].normal));
                    m.SetTexture($"_LayerMask{i}", Picture(terrain.layers[i].mask));
                }
                m.SetVector("_LayerTiles", new Vector4(terrain.layers[0].tile, terrain.layers[1].tile, terrain.layers[2].tile, terrain.layers[3].tile));
                m.SetFloat("_RockTile", terrain.layers[4].tile);
                m.SetFloat("_Whole", 1);
            });
            // Black water under the bridge.
            Save("river", Shader.Find(Paths.Surface), m => { m.SetColor("_BaseColor", Stored(new Color(0.010f, 0.013f, 0.016f))); m.SetFloat("_Smoothness", 0.93f); }, m => { m.SetFloat("_Glow", 5); m.SetFloat("_Whole", 1); });
        }

        private static void Marks(MarkPictures marks, MarkPictures walls)
        {
            Shader decal = Find("HDRP/Decal");
            void Make(string name, float smooth, Color tint, MarkPictures? from = null) => Save(name, decal, m =>
            {
                m.SetTexture("_BaseColorMap", Picture((from ?? marks).picture));
                m.SetColor("_BaseColor", tint);
                m.SetFloat("_AffectAlbedo", 1);
                m.SetFloat("_AffectNormal", 0);
                m.SetFloat("_AffectMetal", 0);
                m.SetFloat("_AffectAO", 0);
                m.SetFloat("_AffectSmoothness", 1);
                m.SetFloat("_Smoothness", smooth);
                m.SetFloat("_DecalBlend", 1);
                // The shape of the stain bounds its sheen as well. Otherwise the whole square of the picture shines.
                m.SetFloat("_MaskBlendSrc", 0);
            }, null);
            Make("mark", 0.22f, new Color(0.78f, 0.78f, 0.80f));
            Make("mark_wet", 0.93f, new Color(0.72f, 0.70f, 0.70f));
            Make("mark_wall", 0.28f, new Color(0.80f, 0.80f, 0.80f), walls);
        }

        private static void Particles()
        {
            Unlit("rain", PictureStep.Streak, new Color(0.62f, 0.72f, 0.86f, 0.30f), false, 0);
            Unlit("splash", PictureStep.Ring, new Color(0.70f, 0.80f, 0.94f, 0.34f), false, 0);
            Unlit("snow", PictureStep.Dot, new Color(0.86f, 0.90f, 0.96f, 0.80f), false, 0);
            Unlit("fire", PictureStep.Fire, new Color(0, 0, 0, 0.55f), true, 62);
        }

        private static void Unlit(string name, string picture, Color colour, bool adds, float nits) => Save(name, Find("HDRP/Unlit"), m =>
        {
            Texture2D? t = PictureStep.Get(picture);
            m.SetFloat("_SurfaceType", 1);
            m.SetFloat("_BlendMode", adds ? 1 : 0);
            m.SetFloat("_DoubleSidedEnable", 1);
            m.SetColor("_UnlitColor", colour);
            m.SetTexture("_UnlitColorMap", t);
            if (nits <= 0) return;
            m.SetColor("_EmissiveColor", new Color(1, 0.36f, 0.09f) * nits);
            m.SetTexture("_EmissiveColorMap", t);
        }, null);

        /// <summary>
        /// Lets HDRP itself set keywords, passes and stencils: the material passes through the shader that HDRP knows,
        /// and then moves to ours, which has the same properties and keywords.
        /// </summary>
        private static void Save(string name, Shader shader, Action<Material> known, Action<Material>? own)
        {
            if (shader == null) throw new InvalidOperationException($"The shader for the material {name} is missing. The step \"Shaders\" should have made it.");
            string path = $"{Paths.Materials}{name}.mat";
            Material m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool isNew = m == null, ours = shader.name.StartsWith("LongNight/", StringComparison.Ordinal);
            Shader first = ours ? Find("HDRP/Lit") : shader;
            if (isNew) m = new Material(first) { name = name }; else m!.shader = first;
            known(m);
            if (!HDMaterial.ValidateMaterial(m)) Debug.LogWarning($"[Long Night] HDRP did not recognise the shader of the material {name}.");
            if (ours) m.shader = shader;
            own?.Invoke(m);
            m.enableInstancing = true;
            if (isNew) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
        }

        private static Shader Find(string name) => Shader.Find(name) ?? throw new InvalidOperationException($"The shader {name} of HDRP was not found. Check in Window > Package Manager that High Definition RP is installed without errors.");

        private static Texture2D? Picture(string? path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            Texture2D t = AssetDatabase.LoadAssetAtPath<Texture2D>(Paths.Art + path);
            if (t == null) throw new InvalidOperationException($"The picture {Paths.Art + path} is missing. If the repository uses Git LFS or was copied by hand, check that all files arrived.");
            return t;
        }

        private static Color Linear(float[] c) => new Color(c[0], c[1], c[2]);

        /// <summary>Plain colours of a material are stored as on a screen. Brighter ones than white keep their size.</summary>
        private static Color Stored(Color linear)
        {
            Color c = linear.gamma;
            c.a = 1;
            return c;
        }
    }
}
