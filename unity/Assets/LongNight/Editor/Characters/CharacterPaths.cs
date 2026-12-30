#nullable enable
using System.IO;
using UnityEditor;
using UnityEngine;

namespace LongNight.Editor.Characters
{
    internal static class CharacterPaths
    {
        public const string Art = "Assets/LongNight/Art/", Models = Art + "Characters/", Clips = Models + "Motion/", Pictures = Art + "Textures/Characters/", Gear = Art + "Meshes/Gear/", TownGear = Models + "Gear/";
        public const string Built = "Assets/LongNight/Built/Characters/", Materials = Built + "Materials/", Meshes = Built + "Gear/", Avatars = Built + "Avatars/", Prefabs = Built + "Prefabs/", Library = Built + "Resources/LongNight/CharacterLibrary.asset";
        public const string Rigs = Models + "rigs.json", Motion = Models + "motion.bytes", AvatarFile = Models + "avatars.json";

        public static void Make(string folder)
        {
            if (Directory.Exists(folder)) return;
            Directory.CreateDirectory(folder); AssetDatabase.Refresh();
        }

        /// <summary>Creates an asset, or changes the one that is there, so that nothing that refers to it breaks.</summary>
        public static T Keep<T>(T made, string path) where T : Object
        {
            var old = AssetDatabase.LoadAssetAtPath<T>(path); if (old == null) { AssetDatabase.CreateAsset(made, path); return made; }
            if (old == made) return old;
            string name = old.name; EditorUtility.CopySerialized(made, old); old.name = name; EditorUtility.SetDirty(old); Object.DestroyImmediate(made); return old;
        }

        public static T Need<T>(string path) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            return a != null ? a : throw new FileNotFoundException($"{path} is missing or could not be imported. Get the file again from the repository, or run tools/unity/export.sh.");
        }
    }
}
