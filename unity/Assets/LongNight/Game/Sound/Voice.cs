#nullable enable
using UnityEngine;

namespace LongNight.Sound
{
    /// <summary>One sound source with its filter. Kept and used again.</summary>
    internal sealed class Voice
    {
        private static AnimationCurve? s_rolloff;

        public readonly AudioSource Source;
        private readonly AudioLowPassFilter _filter;
        private readonly Transform _place;

        /// <summary>The cue that it plays, or null.</summary>
        public Cue? Cue;
        public float Began, Level;
        /// <summary>The measured level of the recording.</summary>
        public float Gain = 1;
        /// <summary>For loops: the level that it moves towards, and when somebody last asked for it.</summary>
        public float Wanted, Asked;
        /// <summary>How much of it is lost whatever stands between, from 0 to 1.</summary>
        public float Veil;
        /// <summary>It fades, and is given back when nothing is left of it.</summary>
        public bool IsEnding;

        public Voice(Transform parent, string name)
        {
            var go = new GameObject(name);
            _place = go.transform;
            _place.SetParent(parent, false);
            Source = go.AddComponent<AudioSource>();
            Source.playOnAwake = false;
            Source.dopplerLevel = 0;
            Source.rolloffMode = AudioRolloffMode.Custom;
            Source.minDistance = 0.5f;
            Source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, Rolloff);
            _filter = go.AddComponent<AudioLowPassFilter>();
        }

        public bool IsFree => Cue == null;
        /// <summary>Long recordings are read in the background when they are first wanted, and are silent until then.</summary>
        public bool IsOver => !Source.isPlaying && Time.unscaledTime - Began > 0.1f && (Source.clip == null || Source.clip.loadState != AudioDataLoadState.Loading);

        public void Prepare(Cue cue, AudioClip clip, float gain, Desk desk, Vector3 at)
        {
            Cue = cue; Gain = gain; Veil = 0; IsEnding = false;
            Began = Time.unscaledTime;
            bool placed = cue.Reach > 0;
            Source.clip = clip;
            Source.loop = cue.Loop;
            Source.priority = cue.Priority;
            Source.outputAudioMixerGroup = desk.Group(cue.Bus);
            Source.spatialBlend = placed ? 1 : 0;
            Source.bypassReverbZones = !placed;
            Source.spread = 35;
            Source.ignoreListenerPause = cue.Bus == Bus.Interface || cue.Bus == Bus.Music;
            if (placed)
            {
                Source.maxDistance = (float)cue.Reach;
                _place.position = at;
            }
            _filter.enabled = placed;
        }

        public void Move(Vector3 at) => _place.position = at;
        public Vector3 Position => _place.position;
        public void Muffle(double cutoff) => _filter.cutoffFrequency = (float)cutoff;

        public void Release()
        {
            Source.Stop();
            Source.clip = null;
            Cue = null;
        }

        /// <summary>Loudness over the reach. The same curve serves every cue, because Unity stretches it to the longest distance.</summary>
        private static AnimationCurve Rolloff
        {
            get
            {
                if (s_rolloff != null) return s_rolloff;
                const int n = 24;
                var keys = new Keyframe[n + 1];
                for (int i = 0; i <= n; i++) { float k = (float)i / n; keys[i] = new Keyframe(k * k, (float)Hearing.Level(k * k, 1)); }
                s_rolloff = new AnimationCurve(keys);
                for (int i = 0; i <= n; i++) s_rolloff.SmoothTangents(i, 0);
                return s_rolloff;
            }
        }
    }
}
