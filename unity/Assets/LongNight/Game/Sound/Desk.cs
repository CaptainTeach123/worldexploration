#nullable enable
using System.Collections.Generic;
using LongNight.Contracts;
using UnityEngine;
using UnityEngine.Audio;

namespace LongNight.Sound
{
    /// <summary>
    /// The mixing desk: a group for each bus, the player's volumes, and the snapshots that make room for what matters.
    /// Without a mixer asset the same is done roughly in code. That music and ambience step back for speech and for the
    /// warning of a beast is done here in either case, because it must never fail.
    /// </summary>
    internal sealed class Desk
    {
        /// <summary>Exposed parameters of the mixer. Each is the outer group of one slider in the settings.</summary>
        public static readonly string[] Sliders = { "WorldVolume", "MusicVolume", "VoiceVolume", "InterfaceVolume" };

        private readonly AudioMixer? _mixer;
        private readonly Dictionary<Bus, AudioMixerGroup?> _groups = new Dictionary<Bus, AudioMixerGroup?>();
        private readonly float[] _volumes = { 1, 1, 1, 1 };
        /// <summary>Sliders that the mixer does not know, so that they have to be applied to each source.</summary>
        private readonly bool[] _byCode = new bool[4];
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
            _byCode[i] = _mixer == null || !_mixer.SetFloat(slider, value <= 0.001f ? -80 : 20 * Mathf.Log10(value));
        }

        /// <summary>What a source of this bus must be multiplied by itself. 1 when the mixer does it.</summary>
        public float Gain(Bus bus)
        {
            int slider = bus == Bus.Music ? 1 : bus == Bus.Voice ? 2 : bus == Bus.Interface ? 3 : 0;
            float volume = _groups[bus] == null || _byCode[slider] ? _volumes[slider] : 1;
            return bus == Bus.Music || bus == Bus.Beds ? volume * _duck : volume;
        }

        /// <param name="gives">Somebody speaks, or a beast announces a blow.</param>
        public void Step(in SoundMood m, bool menu, bool gives, float dt)
        {
            string wanted = menu ? "Menu" : m.dead ? "Fallen" : m.hush > 0.4f ? "Hush" : m.bossPhase > 0 ? "Fight" : "Walk";
            // Five decibels, in a tenth of a second down and in most of a second up again.
            float room = gives ? 0.56f : menu && _mixer == null ? 0.6f : 1;
            _duck = Mathf.MoveTowards(_duck, room, dt * (room < _duck ? 4.4f : 0.6f));
            if (wanted == _snapshot || _mixer == null) return;
            _snapshot = wanted;
            AudioMixerSnapshot? snapshot = _mixer.FindSnapshot(wanted);
            if (snapshot != null) snapshot.TransitionTo(wanted == "Fight" ? 0.4f : wanted == "Walk" ? 2.5f : 1.2f);
        }
    }
}
