#nullable enable
using System.Collections.Generic;
using LongNight.Contracts;
using UnityEngine;
using UnityEngine.Audio;

namespace LongNight.Sound
{
    /// <summary>
    /// The mixing desk: a group for each bus, the player's volumes, and the snapshots that make room for what matters.
    /// Without a mixer asset the same is done roughly in code.
    /// </summary>
    internal sealed class Desk
    {
        /// <summary>Exposed parameters of the mixer. Each is the outer group of one slider in the settings.</summary>
        public static readonly string[] Sliders = { "WorldVolume", "MusicVolume", "VoiceVolume", "InterfaceVolume" };

        private readonly AudioMixer? _mixer;
        private readonly Dictionary<Bus, AudioMixerGroup?> _groups = new Dictionary<Bus, AudioMixerGroup?>();
        private readonly float[] _volumes = { 1, 1, 1, 1 };
        private string _snapshot = "";
        private float _duck = 1;

        public Desk(AudioMixer? mixer)
        {
            _mixer = mixer;
            foreach (Bus bus in System.Enum.GetValues(typeof(Bus)))
            {
                _groups[bus] = null;
                if (mixer == null) continue;
                foreach (AudioMixerGroup g in mixer.FindMatchingGroups(bus.ToString())) if (g.name == bus.ToString()) _groups[bus] = g;
            }
        }

        public AudioMixerGroup? Group(Bus bus) => _groups[bus];

        public void SetVolume(string slider, float value)
        {
            int i = System.Array.IndexOf(Sliders, slider);
            if (i < 0) return;
            _volumes[i] = Mathf.Clamp01(value);
            if (_mixer != null) _mixer.SetFloat(slider, value <= 0.001f ? -80 : 20 * Mathf.Log10(value));
        }

        /// <summary>What a source of this bus must be multiplied by itself. 1 when the mixer does it.</summary>
        public float Gain(Bus bus)
        {
            if (_groups[bus] != null) return 1;
            switch (bus)
            {
                case Bus.Music: return _volumes[1] * _duck;
                case Bus.Voice: return _volumes[2];
                case Bus.Interface: return _volumes[3];
                case Bus.Beds: return _volumes[0] * _duck;
                default: return _volumes[0];
            }
        }

        public void Step(in SoundMood m, bool menu, bool speaking, float dt)
        {
            string wanted = menu ? "Menu" : m.dead ? "Fallen" : m.hush > 0.4f ? "Hush" : m.bossPhase > 0 ? "Fight" : "Walk";
            _duck = Mathf.MoveTowards(_duck, speaking ? 0.45f : menu ? 0.6f : 1, dt * 2);
            if (wanted == _snapshot || _mixer == null) return;
            _snapshot = wanted;
            AudioMixerSnapshot? snapshot = _mixer.FindSnapshot(wanted);
            if (snapshot != null) snapshot.TransitionTo(wanted == "Fight" ? 0.4f : wanted == "Walk" ? 2.5f : 1.2f);
        }
    }
}
