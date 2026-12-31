#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LongNight.Editor.Build;
using LongNight.Editor.World.Files;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace LongNight.Editor.World
{
    /// <summary>Makes a prefab with levels of detail for every mesh. Trees get one for each tint. Plants are drawn without prefabs.</summary>
    public static class PrefabStep
    {
        /// <summary>The lens of the game's camera, half its angle.</summary>
        private const float HalfLens = 13;

        [BuildStep(120, "Prefabs of buildings, props and trees", Version = 6)]
        public static IEnumerator Run()
        {
            Catalog catalog = JsonFile.Read<Catalog>(Paths.Catalog);
            MaterialFile materials = JsonFile.Read<MaterialFile>(Paths.MaterialFile);
            foreach (string group in catalog.meshes.Select(m => m.group).Distinct()) Paths.Make(Paths.Prefabs + group);
            int done = 0;
            foreach (CatalogMesh mesh in catalog.meshes)
            {
                if (mesh.group != "Undergrowth")
                {
                    LnmModel model = Model(mesh);
                    if (mesh.group == "Trees")
                        for (int i = 0; i < mesh.tints!.Length; i++) Save(mesh, model, materials, mesh.tints[i], TreePath(mesh, i));
                    else Save(mesh, model, materials, null, Path(mesh));
                }
                yield return (float)++done / catalog.meshes.Length;
            }
        }

        public static string Path(CatalogMesh mesh) => $"{Paths.Prefabs}{mesh.group}/{mesh.name}.prefab";
        public static string TreePath(CatalogMesh mesh, int tint) => $"{Paths.Prefabs}{mesh.group}/{mesh.name}_{tint}.prefab";

        public static LnmModel Model(CatalogMesh mesh)
        {
            string path = $"{Paths.Art}Meshes/{mesh.file}";
            LnmModel model = AssetDatabase.LoadAssetAtPath<LnmModel>(path);
            if (model == null) throw new InvalidOperationException($"{path} was not imported. Select it and choose Reimport, and look for the reason in the console.");
            return model;
        }

        private static void Save(CatalogMesh mesh, LnmModel model, MaterialFile materials, float[]? tint, string path)
        {
            var root = new GameObject(mesh.name);
            try
            {
                bool tree = mesh.group == "Trees";
                int layer = Mathf.Max(0, LayerMask.NameToLayer(mesh.group == "Buildings" || tree ? "World" : "Props"));
                root.layer = layer;
                var levels = new List<LOD>();
                Vector3 size = new Vector3(mesh.size[0], mesh.size[1], mesh.size[2]);
                float largest = Mathf.Max(size.x, Mathf.Max(size.y, size.z)), last = 1;
                for (int i = 0; i < model.levels.Length; i++)
                {
                    LnmModel.Level level = model.levels[i];
                    var renderers = new List<Renderer>();
                    // A crown up close has thirty thousand triangles, and a shadow on the ground tells nobody. So the next level
                    // throws it. Its trunk is thinner than the one that is seen, and never darkens it.
                    LnmModel.Level? shade = tree && i == 0 && mesh.kind != "rock" && model.levels.Length > 1 && model.levels[1].solid != null ? model.levels[1] : null;
                    Add(level.solid, level.solidMaterials, shade == null ? ShadowCastingMode.On : ShadowCastingMode.Off, $"LOD{i}");
                    if (shade != null) Add(shade.solid, shade.solidMaterials, ShadowCastingMode.ShadowsOnly, $"LOD{i} shadow");
                    Add(level.flat, level.flatMaterials, ShadowCastingMode.Off, $"LOD{i} relief");
                    // The browser game changed trees early to spare weak cards. This one looks from above, at whole crowns.
                    float until = mesh.lods[i].until * (tree && i < model.levels.Length - 1 ? 1.7f : 1);
                    float height = Mathf.Min(largest / (2 * until * Mathf.Tan(HalfLens * Mathf.Deg2Rad)), last * 0.95f);
                    // Unity takes the width as a share of the step from the level before, counted in height on the screen. A fixed
                    // share kept small things half faded at every distance of the camera. This is the last tenth of the way.
                    float width = Mathf.Clamp((height / 0.9f - height) / Mathf.Max(last - height, 1e-4f), 0, 0.5f);
                    levels.Add(new LOD(last = height, renderers.ToArray()) { fadeTransitionWidth = width });

                    void Add(Mesh? part, string[] names, ShadowCastingMode shadows, string title)
                    {
                        if (part == null) return;
                        var o = new GameObject(title) { layer = layer };
                        o.transform.SetParent(root.transform, false);
                        o.AddComponent<MeshFilter>().sharedMesh = part;
                        MeshRenderer r = o.AddComponent<MeshRenderer>();
                        r.sharedMaterials = names.Select(n => MaterialStep.Get(materials, n, tint) ?? throw new InvalidOperationException($"{mesh.name} needs the material {n}, which is not in {Paths.Materials}. Run Long Night > Build Everything again.")).ToArray();
                        r.shadowCastingMode = shadows;
                        // What stands still is drawn once into the shadow maps of the lamps. The portcullis goes up and down.
                        r.staticShadowCaster = mesh.kind != "portcullis";
                        r.lightProbeUsage = LightProbeUsage.Off;
                        r.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                        r.motionVectorGenerationMode = MotionVectorGenerationMode.Camera;
                        renderers.Add(r);
                    }
                }
                LODGroup lods = root.AddComponent<LODGroup>();
                lods.fadeMode = LODFadeMode.CrossFade;
                lods.animateCrossFading = false;
                lods.SetLODs(levels.ToArray());
                lods.localReferencePoint = new Vector3(mesh.centre[0], mesh.centre[1], mesh.centre[2]);
                lods.size = largest;
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool saved);
                if (!saved) throw new InvalidOperationException($"{path} could not be written. Check that the folder is not read-only and that the disk has room.");
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }
    }
}
