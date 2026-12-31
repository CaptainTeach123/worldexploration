#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Characters;
using LongNight.Detail;
using LongNight.Editor.World.Files;
using UnityEditor;
using UnityEngine;

namespace LongNight.Editor.World
{
    /// <summary>Gives the scene its shops: the table of their rooms, and the prefabs of what lies on their shelves and swings on their doors.</summary>
    public static class ShopStep
    {
        /// <summary>Weapons are sold as they are carried.</summary>
        private static readonly string[] Weapons = { "spear", "axe", "crossbow", "sword" };
        /// <summary>These are no things of the world, and are only known to those who carry them.</summary>
        private static readonly string[] Carried = { "rapier" };
        private const string People = Paths.Built + "Characters/Resources/LongNight/CharacterLibrary.asset";

        /// <summary>Called for the root of the scene that <see cref="SceneStep"/> builds.</summary>
        internal static void AddTo(GameObject root, Catalog catalog)
        {
            TextAsset table = AssetDatabase.LoadAssetAtPath<TextAsset>(Paths.World + "shops.json");
            if (table == null) throw new InvalidOperationException($"{Paths.World}shops.json is missing. Restore it from the repository, or run tools/unity/shops/rules.ts.");
            var things = new List<GameObject>();
            foreach (CatalogMesh mesh in catalog.meshes)
            {
                bool isWare = mesh.name.StartsWith("ware_", StringComparison.Ordinal), isPart = mesh.group == "Shops" && (mesh.name.StartsWith("shopleaf_", StringComparison.Ordinal) || mesh.name.StartsWith("shoplow_", StringComparison.Ordinal) || mesh.name.StartsWith("shophigh_", StringComparison.Ordinal) || mesh.name == "shopwheel" || mesh.name == "shopscales" || mesh.name == "shoplamp");
                if (!isWare && !isPart && Array.IndexOf(Weapons, mesh.name) < 0) continue;
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabStep.Path(mesh));
                things.Add(prefab != null ? prefab : throw new InvalidOperationException($"{PrefabStep.Path(mesh)} is missing. Run Long Night > Build Everything again."));
            }
            foreach (string name in Carried) if (FromPeople(name) is GameObject carried) things.Add(carried);
            root.AddComponent<ShopWorld>().Assign(table, things.ToArray());
        }

        /// <summary>A prefab of what somebody carries. Without the people there is none, and its place on the shelf stays empty.</summary>
        private static GameObject? FromPeople(string name)
        {
            CharacterLibrary.Gear? gear = AssetDatabase.LoadAssetAtPath<CharacterLibrary>(People)?.gear.Find(g => g.name == name);
            if (gear?.mesh == null) return null;
            Paths.Make(Paths.Prefabs + "Shops");
            var o = new GameObject(name);
            try
            {
                o.AddComponent<MeshFilter>().sharedMesh = gear.mesh;
                o.AddComponent<MeshRenderer>().sharedMaterials = gear.materials;
                return PrefabUtility.SaveAsPrefabAsset(o, $"{Paths.Prefabs}Shops/{name}.prefab");
            }
            finally { UnityEngine.Object.DestroyImmediate(o); }
        }
    }
}
