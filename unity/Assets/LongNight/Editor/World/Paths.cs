#nullable enable
using System.IO;
using UnityEditor;

namespace LongNight.Editor.World
{
    internal static class Paths
    {
        public const string Root = "Assets/LongNight/", Art = Root + "Art/", World = Root + "World/", Built = Root + "Built/";
        public const string Materials = Built + "Materials/", Prefabs = Built + "Prefabs/", Textures = Built + "Textures/", Library = Built + "World.asset", Scene = Built + "Scenes/World.unity";
        public const string MaterialFile = Art + "materials.json", Catalog = Art + "Meshes/catalog.json", Surface = "LongNight/Surface", Ground = "LongNight/Ground";

        public static void Make(string folder)
        {
            if (Directory.Exists(folder)) return;
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
        }
    }
}
