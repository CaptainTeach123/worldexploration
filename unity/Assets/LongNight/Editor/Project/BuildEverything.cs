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

        static BuildEverything() => EditorApplication.delayCall += ContinueAfterLoad;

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
            Begin();
        }

        /// <summary>For the command line: -batchmode -quit -executeMethod LongNight.Editor.Build.BuildEverything.Batch</summary>
        public static void Batch()
        {
            s_state = BuildState.Load();
            s_state.failed = "";
            s_steps = Find();
            foreach (Step step in s_steps)
            {
                if (s_state.IsDone(step.Key, step.Info.Version)) continue;
                Debug.Log($"[Long Night] {step.Info.Title}");
                if (step.Method.Invoke(null, null) is IEnumerator work) while (work.MoveNext()) { }
                s_state.MarkDone(step.Key, step.Info.Version);
                s_state.Save();
            }
            AssetDatabase.SaveAssets();
        }

        private static void ContinueAfterLoad()
        {
            if (UnityEngine.Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode) return;
            s_state = BuildState.Load();
            if (s_state.failed.Length > 0) { Debug.LogWarning($"[Long Night] The build stopped at \"{s_state.failed}\". Choose Long Night > Continue the Build to try again."); return; }
            if (s_state.running || !s_state.Exists || Find().Any(s => !s_state.IsDone(s.Key, s.Info.Version))) Begin();
        }

        private static void Begin()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("[Long Night] Leave play mode before building."); return; }
            // An untitled, changed scene would open a dialog in the middle of the build.
            if (!s_state.running && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            s_steps = Find();
            s_state.running = true;
            s_state.Save();
            Debug.Log($"[Long Night] Building: {s_steps.Count(s => !s_state.IsDone(s.Key, s.Info.Version))} of {s_steps.Count} steps to do. The first time takes some minutes, most of it for shaders and textures.");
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
                    s_current = s_steps.FirstOrDefault(s => !s_state.IsDone(s.Key, s.Info.Version));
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
            catch (Exception e) { Fail(e is TargetInvocationException { InnerException: not null } t ? t.InnerException! : e); }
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
            s_work = null;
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
            Debug.Log("[Long Night] Everything is built. Open Assets/LongNight/Built/Scenes/Night.unity and press Play.");
        }

        private static void Stop()
        {
            EditorApplication.update -= Advance;
            EditorUtility.ClearProgressBar();
            s_work = null;
            s_state.running = false;
            s_state.Save();
        }
    }
}
