#nullable enable
using System;
using System.Collections.Generic;
using Unity.Jobs;
using UnityEngine;

namespace LongNight.Characters
{
    /// <summary>
    /// Works out how everybody moves on all cores at once, after the game has said where they are. Each figure touches only itself, the shared clips, which
    /// nobody changes, and heights of the ground that were looked up before. So the motion system needs neither
    /// Burst nor anything else from Unity, and can still be run and tested without it.
    /// Whoever asks for a bone during Update gets that of the frame before. Trails of blades and lamps do, and it does not show.
    /// </summary>
    [DefaultExecutionOrder(-500)]
    internal sealed class MotionCrew : MonoBehaviour
    {
        /// <summary>For fewer than this, waking other cores costs more than it saves.</summary>
        private const int Worthwhile = 3;
        private static MotionCrew? _one;
        private static readonly List<CharacterView> Waiting = new List<CharacterView>(64);
        private static CharacterView[] _now = new CharacterView[64];

        private struct Work : IJobParallelFor { public void Execute(int i) => _now[i].Think(); }

        public static void Add(CharacterView v)
        {
            if (_one == null) { var o = new GameObject("Motion of characters") { hideFlags = HideFlags.DontSave }; DontDestroyOnLoad(o); _one = o.AddComponent<MotionCrew>(); Waiting.Clear(); }
            Waiting.Add(v);
        }

        private void LateUpdate()
        {
            int n = Waiting.Count; if (n == 0) return; if (_now.Length < n) _now = new CharacterView[n * 2]; for (int i = 0; i < n; i++) _now[i] = Waiting[i]; Waiting.Clear();
            if (n < Worthwhile) for (int i = 0; i < n; i++) _now[i].Think(); else new Work().Schedule(n, 1).Complete();
            for (int i = 0; i < n; i++) { _now[i].Put(); _now[i] = null!; }
        }
    }
}
