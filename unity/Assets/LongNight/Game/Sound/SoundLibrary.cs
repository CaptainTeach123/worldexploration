#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

namespace LongNight.Sound
{
    /// <summary>Every recording by the name of its cue. Made by "Long Night > Build Everything" from Art/Sound.</summary>
    public sealed class SoundLibrary : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public string cue = "";
            public AudioClip[] takes = Array.Empty<AudioClip>();
            /// <summary>What each take has to be multiplied by, as measured. See <see cref="Levels"/>.</summary>
            public float[] gains = Array.Empty<float>();
        }

        public List<Entry> entries = new List<Entry>();
        /// <summary>May be missing. The game then keeps its levels itself.</summary>
        public AudioMixer? mixer;

        private Dictionary<string, AudioClip[]>? _byName;

        private Dictionary<AudioClip, float>? _gains;

        /// <summary>The measured level of a recording.</summary>
        public float Gain(AudioClip clip)
        {
            if (_gains == null)
            {
                _gains = new Dictionary<AudioClip, float>();
                foreach (Entry e in entries) for (int i = 0; i < e.takes.Length && i < e.gains.Length; i++) if (e.takes[i] != null) _gains[e.takes[i]] = e.gains[i];
            }
            return _gains.TryGetValue(clip, out float gain) ? gain : 0.25f;
        }

        public AudioClip[] Takes(string cue)
        {
            if (_byName == null)
            {
                _byName = new Dictionary<string, AudioClip[]>(StringComparer.Ordinal);
                foreach (Entry e in entries) _byName[e.cue] = Array.FindAll(e.takes, t => t != null);
            }
            return _byName.TryGetValue(cue, out AudioClip[]? takes) ? takes : Array.Empty<AudioClip>();
        }
    }
}
