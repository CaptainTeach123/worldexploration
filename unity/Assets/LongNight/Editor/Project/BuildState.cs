#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace LongNight.Editor.Build
{
    /// <summary>Remembers which steps are done, in the Library folder, so that a build goes on where it stopped.</summary>
    [Serializable]
    public sealed class BuildState
    {
        private const string Location = "Library/LongNight.build.json";

        [Serializable]
        private sealed class Done { public string step = ""; public int version; }

        [SerializeField] private List<Done> done = new List<Done>();
        /// <summary>True from the start of a build until its end, across recompilation and restarts.</summary>
        public bool running;
        /// <summary>The step that failed last. The build does not start by itself again until someone asks for it.</summary>
        public string failed = "";
        /// <summary>Steps that failed and that the game can do without. They are tried again when someone asks for it.</summary>
        public List<string> skipped = new List<string>();

        public bool Exists { get; private set; }

        public static BuildState Load()
        {
            var state = new BuildState();
            if (!File.Exists(Location)) return state;
            try { JsonUtility.FromJsonOverwrite(File.ReadAllText(Location), state); state.Exists = true; }
            catch (Exception e) { Debug.LogWarning($"[Long Night] {Location} could not be read, so everything is built again. {e.Message}"); }
            return state;
        }

        public void Save()
        {
            Directory.CreateDirectory("Library");
            File.WriteAllText(Location, JsonUtility.ToJson(this, true));
            Exists = true;
        }

        public bool IsDone(string step, int version) => done.Exists(d => d.step == step && d.version == version);

        /// <summary>Done, or given up for now.</summary>
        public bool IsSettled(string step, int version) => IsDone(step, version) || skipped.Contains(step);

        public void MarkDone(string step, int version)
        {
            skipped.Remove(step);
            done.RemoveAll(d => d.step == step);
            done.Add(new Done { step = step, version = version });
        }

        public void Forget() { done.Clear(); skipped.Clear(); failed = ""; running = false; }
    }
}
