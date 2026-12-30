#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using LongNight.Editor.Build;
using LongNight.Sound;
using UnityEditor;
using UnityEngine;

namespace LongNight.Editor.Play
{
    /// <summary>Gathers the recordings of Art/Sound into the library, by the names of their files: cue_1, cue_2 and so on.</summary>
    public static class SoundStep
    {
        private static readonly Regex Take = new Regex(@"^(?<cue>.+?)_(?<take>\d+)$", RegexOptions.CultureInvariant);

        [BuildStep(520, "Sounds and mixing desk", Version = 3, Optional = true)]
        public static void Run()
        {
            SoundLibrary library = PlayPaths.Open<SoundLibrary>(PlayPaths.Library);
            library.entries = Gather(ReadLevels());
            library.mixer = MixerMaker.Make(PlayPaths.Mixer);
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssetIfDirty(library);
            Report(library);
        }

        private static Levels ReadLevels()
        {
            // Read from the disk: Unity does not know that it has to import this file before the step runs.
            string file = PlayPaths.Sounds + "/sounds.json";
            if (File.Exists(file)) return Levels.Parse(File.ReadAllText(file));
            Debug.LogWarning($"[Long Night] {file} is missing, so every sound is played equally loud.");
            return new Levels();
        }

        private static List<SoundLibrary.Entry> Gather(Levels levels)
        {
            var takes = new SortedDictionary<string, List<(int Number, AudioClip Clip)>>(StringComparer.Ordinal);
            if (AssetDatabase.IsValidFolder(PlayPaths.Sounds))
            {
                foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { PlayPaths.Sounds }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid), name = Path.GetFileNameWithoutExtension(path);
                    var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    if (clip == null) continue;
                    Match m = Take.Match(name);
                    string cue = m.Success ? m.Groups["cue"].Value : name;
                    if (!takes.TryGetValue(cue, out List<(int, AudioClip)>? list)) takes[cue] = list = new List<(int, AudioClip)>();
                    list.Add((m.Success ? int.Parse(m.Groups["take"].Value) : 0, clip));
                }
            }
            return takes.Select(t => new SoundLibrary.Entry { cue = t.Key, takes = t.Value.OrderBy(x => x.Number).Select(x => x.Clip).ToArray(), gains = t.Value.OrderBy(x => x.Number).Select(x => (float)levels.Of(x.Clip.name)).ToArray() }).ToList();
        }

        /// <summary>One line about what is missing, so that a gap is known before it is noticed in a fight.</summary>
        private static void Report(SoundLibrary library)
        {
            var text = Resources.Load<TextAsset>("LongNight/cues");
            if (text == null) throw new FileNotFoundException("Assets/LongNight/Game/Sound/Resources/LongNight/cues.txt was not imported. Reimport that folder.");
            var have = new HashSet<string>(library.entries.Select(e => e.cue));
            string[] missing = CueTable.Parse(text.text).Cues.Keys.Where(c => !have.Contains(c) && c != "say_line").ToArray();
            if (missing.Length > 0) Debug.LogWarning($"[Long Night] No recordings yet for: {string.Join(", ", missing)}. The game is silent there. Files go to {PlayPaths.Sounds} as <cue>_1.ogg, and then choose Long Night > Gather Sounds.");
            else Debug.Log($"[Long Night] {library.entries.Count} sounds are ready.");
        }

        [MenuItem("Long Night/Gather Sounds", priority = 20)]
        private static void Again() => Run();
    }
}
