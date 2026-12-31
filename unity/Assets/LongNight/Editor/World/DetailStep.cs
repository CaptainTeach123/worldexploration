#nullable enable
using System;
using System.Linq;
using LongNight.Detail;
using LongNight.Editor.Build;
using LongNight.Editor.World.Files;
using UnityEditor;
using UnityEngine;

namespace LongNight.Editor.World
{
    /// <summary>The material of small life, and the component that shows World/detail.json in the scene of the world.</summary>
    public static class DetailStep
    {
        private const string Life = Paths.Materials + "small_life.mat";

        [BuildStep(135, "Smoke, moths and animals", Version = 2)]
        public static void Run()
        {
            Shader shader = Shader.Find("LongNight/SmallLife");
            if (shader == null) throw new InvalidOperationException("The shader Assets/LongNight/Shaders/SmallLife.shader is missing or has errors. Select it to read them.");
            Material m = AssetDatabase.LoadAssetAtPath<Material>(Life);
            if (m == null) AssetDatabase.CreateAsset(m = new Material(shader) { name = "small_life" }, Life);
            m.shader = shader;
            EditorUtility.SetDirty(m);
        }

        /// <summary>Called for the root of the scene that <see cref="SceneStep"/> builds.</summary>
        internal static void AddTo(GameObject root)
        {
            Catalog catalog = JsonFile.Read<Catalog>(Paths.Catalog);
            Mesh Part(string name)
            {
                CatalogMesh mesh = catalog.meshes.FirstOrDefault(c => c.name == name) ?? throw new InvalidOperationException($"{name} is not in {Paths.Catalog}. Run tools/unity/meshes.ts detail.");
                LnmModel.Level level = PrefabStep.Model(mesh).levels[0];
                return (level.solid != null ? level.solid : level.flat) ?? throw new InvalidOperationException($"{name} has no mesh.");
            }
            Material cloth = Need<Material>(Paths.Materials + "cloth.mat");
            int across = JsonFile.Read<MaterialFile>(Paths.MaterialFile).wallMarks?.across ?? 4;
            root.AddComponent<DetailWorld>().Assign(Need<TextAsset>(Paths.World + "detail.json"), Need<Material>(Life), Need<Material>(Paths.Materials + "mark_wall.mat"), across, new CritterLook
            {
                crowSitting = Part("crow_sit"), crowFlying = Part("crow_fly"), crowWing = Part("crow_wing"), rat = Part("rat_body"), ratTail = Part("rat_tail"),
                deer = Part("deer_body"), deerHead = Part("deer_head"), deerLeg = Part("deer_leg"), frog = Part("frog"), material = cloth,
                pigeonSitting = Part("pigeon_sit"), pigeonFlying = Part("pigeon_fly"), pigeonWing = Part("pigeon_wing"), hen = Part("hen"), dogBody = Part("dog_body"), dogHead = Part("dog_head"), dogLeg = Part("dog_leg"), dogTail = Part("dog_tail"),
                catSitting = Part("cat_sit"), catRunning = Part("cat_run"), catLeg = Part("cat_leg"),
            });
            ShopStep.AddTo(root, catalog);
        }

        private static T Need<T>(string path) where T : UnityEngine.Object
        {
            T found = AssetDatabase.LoadAssetAtPath<T>(path);
            return found != null ? found : throw new InvalidOperationException($"{path} is missing. Run Long Night > Build Everything again.");
        }
    }
}
