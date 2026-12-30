#nullable enable
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LongNight.Editor.Build
{
    /// <summary>Makes the game for Windows: from the menu, or from the command line by unity/build.ps1.</summary>
    public static class PlayerBuild
    {
        public const string Target = "Builds/Windows/The Long Night.exe";

        [MenuItem("Long Night/Make a Windows Game", priority = 11)]
        private static void FromMenu()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("[Long Night] Leave play mode first."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            try
            {
                Make(false);
                EditorUtility.RevealInFinder(Target);
            }
            catch (Exception e) when (e is InvalidOperationException) { Debug.LogError("[Long Night] " + e.Message); }
        }

        /// <summary>For the command line. With -development the game keeps its profiler and tells more in its log.</summary>
        public static void Batch() => Make(Environment.GetCommandLineArgs().Contains("-development"));

        private static void Make(bool development)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                throw new InvalidOperationException("This editor cannot build for Windows. In the Unity Hub, open Installs, press the wheel of this version, choose Add modules, and add \"Windows Build Support\".");
            if (BuildEverything.FirstMissing() is string step)
                throw new InvalidOperationException($"\"{step}\" has not been built yet. Choose Long Night > Continue the Build, wait until everything is built, and try again.");
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled && File.Exists(s.path)).Select(s => s.path).ToArray();
            if (scenes.Length == 0) throw new InvalidOperationException("There is no scene in the list of scenes. Choose Long Night > Build Everything.");
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64 && !EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                throw new InvalidOperationException("The project could not be switched to Windows. Look for errors above.");

            Directory.CreateDirectory(Path.GetDirectoryName(Target)!);
            Debug.Log("[Long Night] Making the game for Windows. The first time takes long, because every shader is compiled.");
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes, locationPathName = Target, target = BuildTarget.StandaloneWindows64, targetGroup = BuildTargetGroup.Standalone,
                options = development ? BuildOptions.Development : BuildOptions.None,
            });
            BuildSummary s = report.summary;
            if (s.result != BuildResult.Succeeded) throw new InvalidOperationException($"The game could not be made: {s.result}, {s.totalErrors} errors. They are listed above.");
            Debug.Log($"[Long Night] The game is made: {Path.GetFullPath(Target)} ({s.totalSize / 1048576} MB, {s.totalTime.TotalMinutes:0} minutes). The whole folder belongs to it.");
        }
    }
}
