#nullable enable
using System.IO;
using LongNight.Play;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LongNight.Editor.Play
{
    /// <summary>One press from the editor into the game, whatever scene is open.</summary>
    public static class PlayMenu
    {
        private const string Scene = "Assets/LongNight/Built/Scenes/World.unity";

        [MenuItem("Long Night/Play", priority = 10)]
        private static void Play()
        {
            if (EditorApplication.isPlaying) return;
            if (!File.Exists(Scene) || AssetDatabase.LoadAssetAtPath<PlayAssets>(PlayPaths.Assets) == null)
            {
                Debug.LogError("[Long Night] The game has not been built yet. Choose Long Night > Build Everything first.");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.OpenScene(Scene);
            EditorApplication.EnterPlaymode();
        }

        [MenuItem("Long Night/Open the Folder of Saves", priority = 40)]
        private static void Saves() { Directory.CreateDirectory(Application.persistentDataPath); EditorUtility.RevealInFinder(Application.persistentDataPath + "/"); }
    }
}
