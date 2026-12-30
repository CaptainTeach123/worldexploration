#nullable enable
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace LongNight.Play
{
    /// <summary>What the player's state does to the whole picture. All values from 0 to 1.</summary>
    internal struct PictureState
    {
        public float hurt, weak, dread, threat;
        public bool dead, pact, spared;
    }

    /// <summary>
    /// Pain, weakness and death as a change of the picture, in a volume of its own over that of the world. It never hides
    /// what is about to strike.
    /// </summary>
    internal sealed class Picture
    {
        private readonly GameObject _root;
        private readonly VolumeProfile _profile;
        private readonly Volume _volume;
        private readonly Vignette _vignette;
        private readonly ColorAdjustments _colour;
        private readonly ChromaticAberration _fringe;
        private float _grey, _dark;

        public Picture(Transform parent)
        {
            _root = new GameObject("Picture");
            _root.transform.SetParent(parent, false);
            _profile = ScriptableObject.CreateInstance<VolumeProfile>();
            _vignette = _profile.Add<Vignette>();
            _colour = _profile.Add<ColorAdjustments>();
            _fringe = _profile.Add<ChromaticAberration>();
            _vignette.color.Override(new Color(0.12f, 0.004f, 0.002f));
            _vignette.intensity.Override(0); _vignette.smoothness.Override(0.55f);
            _colour.saturation.Override(0); _colour.colorFilter.Override(Color.white);
            _fringe.intensity.Override(0);
            _volume = _root.AddComponent<Volume>();
            _volume.isGlobal = true; _volume.priority = 50; _volume.sharedProfile = _profile;
            _volume.enabled = false;
        }

        public void Step(in PictureState s, float dt)
        {
            _grey = Mathf.MoveTowards(_grey, s.dead ? 1 : s.weak * 0.55f, dt * (s.dead ? 0.6f : 1.4f));
            _dark = Mathf.MoveTowards(_dark, s.dead ? 1 : 0, dt * 0.35f);
            float beat = s.weak * (0.75f + 0.25f * Mathf.Sin(Time.time * Mathf.Lerp(4.5f, 8.5f, s.weak)));
            float edge = Mathf.Max(s.hurt * 0.42f, Mathf.Max(beat * 0.34f, Mathf.Max(_dark * 0.5f, s.pact ? 0.3f + 0.05f * Mathf.Sin(Time.time * 6) : 0)));
            bool on = edge > 0.004f || _grey > 0.004f || s.spared;
            if (_volume.enabled != on) _volume.enabled = on;
            if (!on) return;
            _vignette.intensity.value = edge;
            _colour.saturation.value = -85 * _grey;
            _colour.colorFilter.value = Color.Lerp(s.spared ? new Color(1, 0.94f, 0.82f) : Color.white, new Color(0.62f, 0.66f, 0.74f), _dark);
            _fringe.intensity.value = s.hurt * s.hurt * 0.35f;
        }

        public void Dispose()
        {
            if (_root != null) Object.Destroy(_root);
            Object.Destroy(_profile);
        }
    }
}
