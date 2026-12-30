#nullable enable
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LongNight.Editor.Play
{
    internal static class PlayPaths
    {
        public const string Sounds = "Assets/LongNight/Art/Sound", Prefabs = "Assets/LongNight/Built/Prefabs", Built = "Assets/LongNight/Built/Play", Town = "Assets/LongNight/World/town.json", Surfaces = "Assets/LongNight/Built/Materials";
        public const string Library = Built + "/Sounds.asset", Mixer = Built + "/Night.mixer", Assets = Built + "/Resources/LongNight/PlayAssets.asset", Panel = Built + "/Panel.asset", Theme = "Assets/LongNight/Game/Interface/Resources/LongNight/Interface/Night.tss", Materials = Built + "/Materials", Pictures = Built + "/Pictures";

        public static void Make(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();
        }

        /// <summary>The asset at a path, or a new one there. Changed in place when it exists, so that nothing loses its reference.</summary>
        public static T Open<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            Make(Path.GetDirectoryName(path)!.Replace('\\', '/'));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
