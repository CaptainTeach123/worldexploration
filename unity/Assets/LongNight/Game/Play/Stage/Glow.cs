#nullable enable
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace LongNight.Play
{
    /// <summary>A living flame that is carried or stands in the world. The world's own lamps are lit by the world.</summary>
    internal sealed class Glow
    {
        /// <summary>From the candela of the first version of the game to those of the world's exposure. A third more than the lamps of
        /// the streets have in LampField, because a lantern is often the only light in the woods: 106 candela at the hip.</summary>
        private const float Brightness = 4.4f;

        private readonly Light _light;
        private readonly HDAdditionalLightData _data;
        private readonly float _seed;
        private float _level;

        /// <param name="still">It never moves, so what stands around it is drawn into its shadows once. People are added in every frame.</param>
        public Glow(Transform parent, Color colour, float range, bool shadows, float volume = 0.8f, bool still = false)
        {
            var go = new GameObject("Glow");
            go.transform.SetParent(parent, false);
            _data = go.AddHDLight(LightType.Point);
            _light = go.GetComponent<Light>();
            _data.SetLightLayer((UnityEngine.Rendering.HighDefinition.RenderingLayerMask)DrawLayers.All, (UnityEngine.Rendering.HighDefinition.RenderingLayerMask)DrawLayers.All);
            if (still) { _data.shadowUpdateMode = ShadowUpdateMode.OnDemand; _data.alwaysDrawDynamicShadows = true; }
            _light.color = colour; _light.range = range; _light.intensity = 0;
            _data.shapeRadius = 0.05f; _data.shadowNearPlane = 0.2f; _data.volumetricDimmer = volume;
            _data.EnableShadows(shadows);
            // The size that the quality level gives, as for the lamps in the streets. LampsWithShadows counts on it.
            _data.SetShadowResolutionOverride(false); _data.SetShadowResolutionLevel(1);
            _seed = go.GetInstanceID() * 0.37f % 100;
            go.SetActive(false);
        }

        public Vector3 Position { get => _light.transform.position; set => _light.transform.position = value; }

        /// <param name="candela">How bright it should be in the end. It goes there without a jump.</param>
        public void Step(float candela, float flicker, float dt)
        {
            _level = Mathf.MoveTowards(_level, candela, dt * Mathf.Max(60, candela * 3));
            bool on = _level > 0.05f;
            if (_light.gameObject.activeSelf != on) _light.gameObject.SetActive(on);
            if (!on) return;
            float t = Time.time, breath = Mathf.PerlinNoise(t * 1.9f, _seed), shiver = Mathf.PerlinNoise(t * 9.5f, _seed + 5);
            _light.intensity = _level * Brightness * (1 - flicker * (0.7f * (1 - breath) + 0.6f * (1 - shiver)));
        }

        public Color Colour { set => _light.color = value; }
        public void Shadows(bool on) { if (on != (_light.shadows != LightShadows.None)) _data.EnableShadows(on); }
        public void Dispose() { if (_light != null) Object.Destroy(_light.gameObject); }
    }
}
