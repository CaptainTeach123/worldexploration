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
        }

        public List<Entry> entries = new List<Entry>();
        /// <summary>May be missing. The game then keeps its levels itself.</summary>
        public AudioMixer? mixer;

        private Dictionary<string, AudioClip[]>? _byName;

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
