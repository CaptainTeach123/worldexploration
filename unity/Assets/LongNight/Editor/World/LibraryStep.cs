#nullable enable
using System;
using System.Collections.Generic;
using System.Linq;
using LongNight.Editor.Build;
using LongNight.Editor.World.Files;
using LongNight.World;
using LongNight.World.Data;
using UnityEditor;
using UnityEngine;

namespace LongNight.Editor.World
{
    /// <summary>Gathers everything that is brought to the player while he walks into one asset, Built/World.asset.</summary>
    public static class LibraryStep
    {
        [BuildStep(130, "Library of the world", Version = 6)]
        public static void Run()
        {
            WorldFile world = JsonFile.Read<WorldFile>(Paths.World + "world.json");
            InstanceFile instances = JsonFile.Read<InstanceFile>(Paths.World + "instances.json");
            Catalog catalog = JsonFile.Read<Catalog>(Paths.Catalog);
            MaterialFile materials = JsonFile.Read<MaterialFile>(Paths.MaterialFile);
            Dictionary<string, CatalogMesh> meshes = catalog.meshes.ToDictionary(m => m.name);

            WorldLibrary library = AssetDatabase.LoadAssetAtPath<WorldLibrary>(Paths.Library);
            bool isNew = library == null;
            if (isNew) library = ScriptableObject.CreateInstance<WorldLibrary>();
            library!.grid = Grid(world.terrain);
            TileGrid grid = library.grid;

            library.heights = new TextAsset[grid.Count];
            library.ground = new Texture2D[grid.Count];
            library.ways = new Texture2D?[grid.Count];
            library.plants = new TextAsset?[grid.Count];
            var planted = new HashSet<string>(instances.undergrowth.tiles.Select(t => t.tile));
            for (int i = 0; i < grid.Count; i++)
            {
                string tile = $"{i % grid.columns}_{i / grid.columns:00}";
                library.heights[i] = Need<TextAsset>($"{Paths.World}Terrain/height_{tile}.bytes");
                library.ground[i] = Need<Texture2D>($"{Paths.World}Terrain/ground_{tile}.png");
                if (world.road.tiles.Contains(tile)) library.ways[i] = Need<Texture2D>($"{Paths.World}Terrain/way_{tile}.png");
                if (planted.Contains(tile)) library.plants[i] = Need<TextAsset>($"{Paths.World}{instances.undergrowth.files.Replace("{tile}", tile)}");
            }
            library.trees = Need<TextAsset>(Paths.World + instances.trees.file);
            library.treeRanges = instances.trees.tiles.Select(t => new TreeRange { first = t.first, count = t.count }).ToArray();
            library.treeKinds = instances.trees.meshes.Select(n => new TreeKind { tints = meshes[n].tints!.Select((_, i) => Need<GameObject>(PrefabStep.TreePath(meshes[n], i))).ToArray() }).ToArray();
            library.plantKinds = instances.undergrowth.meshes.Select(n => Plant(meshes[n], materials)).ToArray();

            library.groundMaterial = Made("ground"); library.markMaterial = Made("mark"); library.wetMarkMaterial = Made("mark_wet");
            library.rainMaterial = Made("rain"); library.snowMaterial = Made("snow"); library.splashMaterial = Made("splash"); library.flameMaterial = Made("fire");
            library.noise = Need<Texture2D>(Paths.Art + materials.noise);
            library.streets = Need<Texture2D>(Paths.World + "Terrain/streets.png");
            library.day = Need<TextAsset>(Paths.World + "day.json");
            library.mist = PictureStep.GetMist();
            library.marksAcross = materials.marks!.across;

            library.lamps = JsonFile.Read<LightFile>(Paths.World + "lights.json").lights.Select(l => new Lamp
            {
                position = Vector(l.position), color = new Color(l.color[0], l.color[1], l.color[2]).gamma, intensity = l.intensity, radius = l.radius, flicker = l.flicker, always = l.always,
            }).ToArray();
            library.interiors = JsonFile.Read<PlacementFile>(Paths.World + "placements.json").placements.Select(p => Inside(p, meshes[p.mesh])).Where(i => i.HasValue).Select(i => i!.Value).ToArray();

            library.cityCentre = Vector(world.spawn.position);
            library.cityRadius = world.city.wallRadius;
            library.abbeyCentre = Vector(world.abbey.centre);
            library.bridge = Vector(world.bridge.position);
            library.bridgeYaw = world.bridge.yaw;
            library.bridgeHalfWidth = world.bridge.halfWidth;
            library.bridgeHalfLength = world.bridge.halfLength;
            library.riverHeight = world.river.y;
            library.gateRaised = world.gate.raised;
            library.gateRaiseSpeed = world.gate.raiseSpeed;
            library.gateDropSpeed = world.gate.dropSpeed;

            if (isNew) AssetDatabase.CreateAsset(library, Paths.Library); else EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
        }

        private static TileGrid Grid(TerrainShape t)
        {
            int stride = System.Runtime.InteropServices.Marshal.SizeOf<StandingTree>();
            if (stride != StandingTree.Stride) throw new InvalidOperationException($"A tree takes {stride} bytes here and {StandingTree.Stride} in the file.");
            return new TileGrid { originX = t.origin[0], originZ = t.origin[1], tile = t.tile, columns = t.columns, rows = t.rows, samples = t.heightSamples, heightBase = t.heightBase, heightSpan = t.heightSpan };
        }

        private static PlantKind Plant(CatalogMesh mesh, MaterialFile materials)
        {
            LnmModel model = PrefabStep.Model(mesh);
            LnmModel.Level near = model.levels[0], far = model.levels[model.levels.Length - 1];
            bool solid = near.solid != null;
            string[] names = solid ? near.solidMaterials : near.flatMaterials, farNames = solid ? far.solidMaterials : far.flatMaterials;
            float largest = Mathf.Max(mesh.size[0], Mathf.Max(mesh.size[1], mesh.size[2]));
            return new PlantKind
            {
                near = (solid ? near.solid : near.flat)!,
                // A lighter mesh with other parts could not share the materials.
                far = names.SequenceEqual(farNames) ? solid ? far.solid : far.flat : null,
                castShadows = solid && mesh.size[1] > 0.12f,
                nearUntil = 26, until = Mathf.Lerp(34, 46, Mathf.InverseLerp(0.4f, 1.4f, largest)),
                tints = (mesh.tints ?? new[] { new[] { 1f, 1f, 1f } }).Select(t => new PlantLook { parts = names.Select(n => MaterialStep.Get(materials, n, t) ?? throw new InvalidOperationException($"{mesh.name} needs the material {n}.")).ToArray() }).ToArray(),
            };
        }

        /// <summary>How far the roof of a house stands out over its walls, with a little to spare.</summary>
        private const float Eaves = 0.9f;

        /// <summary>Buildings that can be entered. Houses are solid.</summary>
        private static Interior? Inside(PlacedObject p, CatalogMesh mesh)
        {
            Dictionary<string, float> s = p.shape ?? new Dictionary<string, float>();
            float Size(string name) => s.TryGetValue(name, out float v) ? v : 0;
            var inside = new Interior { position = Vector(p.position), yaw = p.yaw };
            switch (p.kind)
            {
                case "church":
                    inside.middle = new Vector2(0, mesh.centre[2]);
                    inside.half = new Vector2(Size("naveW") / 2 + Size("aisleW") + 0.4f, mesh.size[2] / 2 - 1.4f);
                    inside.ceiling = 4.4f; inside.floor = "stone";
                    return inside;
                case "cottage": inside.half = new Vector2(Size("w") / 2, Size("d") / 2); inside.ceiling = 2.3f; inside.floor = "wood"; return inside;
                case "forge": inside.half = new Vector2(Size("w") / 2, Size("d") / 2); inside.ceiling = 2.8f; inside.floor = "stone"; return inside;
                // Written by tools/unity/shops/plan.ts in the space of the browser game, so x turns round.
                case "shoproom":
                    if (Size("x1") <= Size("x0")) return null;
                    inside.middle = new Vector2(-(Size("x0") + Size("x1")) / 2, (Size("z0") + Size("z1")) / 2);
                    inside.half = new Vector2((Size("x1") - Size("x0")) / 2, (Size("z1") - Size("z0")) / 2);
                    inside.ceiling = Size("h"); inside.floor = Size("wood") > 0 ? "wood" : "stone";
                    // The whole house: a hand's breadth beyond its party walls, as far as the eaves reach where no neighbour stands, and before its
                    // front whatever hangs there. What is "left" in the space of the browser game lies towards +x here.
                    float back = -Size("d") / 2 - Eaves, front = Size("d") / 2 + 2.3f, low = -Size("w") / 2 - (Size("right") > 0 ? Eaves : 0.02f), high = Size("w") / 2 + (Size("left") > 0 ? Eaves : 0.02f);
                    inside.shell = new Vector4((low + high) / 2, (back + front) / 2, (high - low) / 2, (front - back) / 2);
                    return inside;
                default: return null;
            }
        }

        private static Material Made(string name) => MaterialStep.Load(name) ?? throw new InvalidOperationException($"The material {name} is missing from {Paths.Materials}. Run Long Night > Build Everything again.");
        private static Vector3 Vector(float[] v) => new Vector3(v[0], v[1], v[2]);

        private static T Need<T>(string path) where T : UnityEngine.Object
        {
            T found = AssetDatabase.LoadAssetAtPath<T>(path);
            return found != null ? found : throw new InvalidOperationException($"{path} is missing or was imported as something other than {typeof(T).Name}. Restore it from the repository, or choose Reimport.");
        }
    }
}
