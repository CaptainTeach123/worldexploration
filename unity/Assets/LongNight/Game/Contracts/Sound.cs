#nullable enable
using UnityEngine;

namespace LongNight.Contracts
{
    /// <summary>Everything that ambience and music need to know about the moment.</summary>
    public struct SoundMood
    {
        public Vector3 listener;
        /// <summary>"city", "square", "road", "forest", "moor", "bridge", "church", "abbey"</summary>
        public string place;
        /// <summary>0 to 1 over a whole day and night.</summary>
        public float cycle;
        public bool night;
        public string weather;
        public float wetness;
        /// <summary>0 calm, 1 being hunted.</summary>
        public float danger;
        public string beast;
        /// <summary>0 without a fight, otherwise 1 to 3.</summary>
        public int bossPhase;
        /// <summary>1 silences the world, as before a beast arrives.</summary>
        public float hush;
        public float health;
        public float breath;
        public bool dead, victory, indoors, title;
    }

    public interface ISoundBoard
    {
        void Play(string cue, Vector3 at, float strength = 1);
        void Mood(in SoundMood m);
    }
}
