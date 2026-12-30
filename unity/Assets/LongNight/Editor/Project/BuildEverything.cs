#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using Debug = UnityEngine.Debug;

namespace LongNight.Editor.Build
{
    /// <summary>
    /// Runs every <see cref="BuildStepAttribute"/> in order, a slice in each editor update, so that the editor stays
    /// alive, scripts may recompile in between, and a stopped build goes on where it was.
    /// </summary>
    [InitializeOnLoad]
    public static class BuildEverything
    {
        private const string Bar = "Building The Long Night";
        private static BuildState s_state = new BuildState();
        private static List<Step> s_steps = new List<Step>();
        private static Step? s_current;
        private static IEnumerator? s_work;
        private static readonly Stopwatch s_clock = new Stopwatch();

        private sealed class Step
        {
            public MethodInfo Method = null!;
            public BuildStepAttribute Info = null!;
            public string Key => $"{Method.DeclaringType!.FullName}.{Method.Name}";
        }

        static BuildEverything()
        {
            EditorApplication.delayCall += ContinueAfterLoad;
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        /// <summary>Playing while things are still being made would show half a world, and stop the build without a word.</summary>
        private static void OnPlayMode(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode && s_state.running)
            {
                EditorApplication.isPlaying = false;
                Debug.LogWarning("[Long Night] The game is still being built. Wait until the console says that everything is built, and press Play again.");
            }
            else if (change == PlayModeStateChange.EnteredEditMode) ContinueAfterLoad();
        }

        [MenuItem("Long Night/Build Everything", priority = 0)]
        public static void FromScratch()
        {
            s_state = BuildState.Load();
            s_state.Forget();
            Begin();
        }

        [MenuItem("Long Night/Continue the Build", priority = 1)]
        public static void Continue()
        {
            s_state = BuildState.Load();
            s_state.failed = "";
            s_state.skipped.Clear();
            Begin();
        }

        /// <summary>For the command line: -batchmode -quit -executeMethod LongNight.Editor.Build.BuildEverything.Batch</summary>
        public static void Batch()
        {
            s_state = BuildState.Load();
            s_state.failed = "";
            s_state.skipped.Clear();
            s_steps = Find();
            foreach (Step step in s_steps)
            {
                if (s_state.IsDone(step.Key, step.Info.Version)) continue;
                Debug.Log($"[Long Night] {step.Info.Title}");
                try { if (step.Method.Invoke(null, null) is IEnumerator work) while (work.MoveNext()) { } }
                catch (Exception e) when (step.Info.Optional) { Skip(step, Cause(e)); continue; }
                s_state.MarkDone(step.Key, step.Info.Version);
                s_state.Save();
            }
            AssetDatabase.SaveAssets();
            Summary();
        }

        private static void ContinueAfterLoad()
        {
            if (UnityEngine.Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode || s_work != null) return;
            s_state = BuildState.Load();
            if (s_state.failed.Length > 0) { Debug.LogWarning($"[Long Night] The build stopped at \"{s_state.failed}\". Choose Long Night > Continue the Build to try again."); return; }
            if (s_state.running || !s_state.Exists || Find().Any(s => !s_state.IsSettled(s.Key, s.Info.Version))) Begin();
        }

        /// <summary>The title of the first step that still has to run before a game can be made, or null.</summary>
        internal static string? FirstMissing()
        {
            BuildState state = BuildState.Load();
            return Find().FirstOrDefault(s => !state.IsSettled(s.Key, s.Info.Version))?.Info.Title;
        }

        private static void Begin()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("[Long Night] Leave play mode before building."); return; }
            // An untitled, changed scene would open a dialog in the middle of the build.
            if (!s_state.running && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            s_steps = Find();
            s_state.running = true;
            s_state.Save();
            Debug.Log($"[Long Night] Building: {s_steps.Count(s => !s_state.IsSettled(s.Key, s.Info.Version))} of {s_steps.Count} steps to do. The first time takes some minutes, most of it for shaders and textures.");
            EditorApplication.update -= Advance;
            EditorApplication.update += Advance;
        }

        private static List<Step> Find()
        {
            var steps = new List<Step>();
            foreach (MethodInfo m in TypeCache.GetMethodsWithAttribute<BuildStepAttribute>())
            {
                if (!m.IsStatic || m.GetParameters().Length > 0) { Debug.LogError($"[Long Night] {m.DeclaringType}.{m.Name} is marked as a build step, but is not static or has parameters."); continue; }
                steps.Add(new Step { Method = m, Info = m.GetCustomAttribute<BuildStepAttribute>() });
            }
            return steps.OrderBy(s => s.Info.Order).ThenBy(s => s.Key, StringComparer.Ordinal).ToList();
        }

        private static void Advance()
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            try
            {
                if (s_work == null)
                {
                    s_current = s_steps.FirstOrDefault(s => !s_state.IsSettled(s.Key, s.Info.Version));
                    if (s_current == null) { Finish(); return; }
                    s_clock.Restart();
                    if (Cancelled(0)) return;
                    s_work = s_current.Method.Invoke(null, null) as IEnumerator;
                    if (s_work == null) { Complete(); return; }
                }
                float progress = 0;
                long until = s_clock.ElapsedMilliseconds + 200;
                do
                {
                    if (!s_work.MoveNext()) { Complete(); return; }
                    if (s_work.Current is float f) progress = f;
                }
                while (s_clock.ElapsedMilliseconds < until);
                Cancelled(progress);
            }
            catch (Exception e)
            {
                if (s_current is { Info: { Optional: true } } step) { Skip(step, Cause(e)); End(); }
                else Fail(Cause(e));
            }
        }

        private static Exception Cause(Exception e) => e is TargetInvocationException { InnerException: not null } t ? t.InnerException! : e;

        /// <summary>Goes on without something that the game has a plain stand-in for.</summary>
        private static void Skip(Step step, Exception e)
        {
            Debug.LogError($"[Long Night] \"{step.Info.Title}\" could not be made: {e.Message}\nThe game can be played without it. Put this right and choose Long Night > Continue the Build.");
            Debug.LogException(e);
            if (!s_state.skipped.Contains(step.Key)) s_state.skipped.Add(step.Key);
            s_state.Save();
        }

        /// <summary>Lets a step that stopped halfway close what it had open.</summary>
        private static void End()
        {
            (s_work as IDisposable)?.Dispose();
            s_work = null;
        }

        private static bool Cancelled(float progress)
        {
            int at = s_steps.IndexOf(s_current!);
            if (!EditorUtility.DisplayCancelableProgressBar(Bar, $"{at + 1} of {s_steps.Count}: {s_current!.Info.Title}", (at + progress) / s_steps.Count)) return false;
            Stop();
            Debug.LogWarning("[Long Night] The build was stopped. Choose Long Night > Continue the Build to go on.");
            return true;
        }

        private static void Complete()
        {
            Debug.Log($"[Long Night] Done: {s_current!.Info.Title} ({s_clock.Elapsed.TotalSeconds:0.0} s)");
            s_state.MarkDone(s_current.Key, s_current.Info.Version);
            s_state.Save();
            End();
        }

        private static void Fail(Exception e)
        {
            string title = s_current?.Info.Title ?? "the list of steps";
            s_state.failed = title;
            Stop();
            Debug.LogError($"[Long Night] The build failed at \"{title}\": {e.Message}\nPut this right and choose Long Night > Continue the Build. The steps before it are kept.");
            Debug.LogException(e);
        }

        private static void Finish()
        {
            Stop();
            AssetDatabase.SaveAssets();
            Summary();
        }

        private static void Summary()
        {
            if (s_state.skipped.Count == 0) Debug.Log("[Long Night] Everything is built. Press Play, or choose Long Night > Play from any other scene.");
            else Debug.LogWarning($"[Long Night] The game is built and can be played, but without: {string.Join(", ", s_steps.Where(s => s_state.skipped.Contains(s.Key)).Select(s => s.Info.Title))}. The errors above say why.");
        }

        private static void Stop()
        {
            EditorApplication.update -= Advance;
            EditorUtility.ClearProgressBar();
            End();
            s_state.running = false;
            s_state.Save();
        }
    }
}
