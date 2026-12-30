#nullable enable
using UnityEngine;

namespace LongNight.Sound
{
    /// <summary>Puts the <see cref="Limiter"/> behind the ears, where everything has already been mixed.</summary>
    [RequireComponent(typeof(AudioListener))]
    internal sealed class MasterLimiter : MonoBehaviour
    {
        private Limiter? _limiter;
        private int _rate;

        private void Awake() => _rate = AudioSettings.outputSampleRate;
        private void OnEnable() => AudioSettings.OnAudioConfigurationChanged += Changed;
        private void OnDisable() => AudioSettings.OnAudioConfigurationChanged -= Changed;
        private void Changed(bool deviceWasChanged) { _rate = AudioSettings.outputSampleRate; _limiter = null; }

        /// <summary>Called on the thread of the audio system.</summary>
        private void OnAudioFilterRead(float[] data, int channels)
        {
            if (_rate <= 0) return;
            Limiter? l = _limiter;
            if (l == null || l.Channels != channels) _limiter = l = new Limiter(_rate, channels);
            l.Process(data);
        }
    }
}
