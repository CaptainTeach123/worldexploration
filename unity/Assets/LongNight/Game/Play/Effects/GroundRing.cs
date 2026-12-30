#nullable enable
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace LongNight.Play
{
    /// <summary>
    /// A picture that lies on the ground round somebody and slowly turns. It is painted once and afterwards costs no more
    /// than a stain. The material is that of the marks of a coming blow, but it is drawn beneath them.
    /// </summary>
    internal sealed class GroundRing
    {
        private const float High = 1.6f;
        private static readonly int BaseMap = Shader.PropertyToID("_BaseColorMap"), LightMap = Shader.PropertyToID("_EmissiveColorMap"), Light = Shader.PropertyToID("_EmissiveColor"),
            Smoothness = Shader.PropertyToID("_Smoothness"), DrawOrder = Shader.PropertyToID("_DrawOrder");

        private readonly DecalProjector? _decal;
        private readonly Material? _material;
        private float _level = -1, _bright = -1;

        /// <param name="material">Null when it has not been built. Then there is no ring.</param>
        public GroundRing(Transform parent, Material? material, RingPicture picture)
        {
            if (material == null) return;
            var go = new GameObject("Ring");
            go.transform.SetParent(parent, false);
            _material = new Material(material);
            _material.SetTexture(BaseMap, picture.Cover); _material.SetTexture(LightMap, picture.Light);
            _material.SetFloat(Smoothness, 0.2f); _material.SetInt(DrawOrder, 3);
            _decal = go.AddComponent<DecalProjector>();
            _decal.material = _material;
            _decal.size = new Vector3(picture.Reach * 2, picture.Reach * 2, High * 2); _decal.pivot = Vector3.forward * High;
            _decal.drawDistance = 90; _decal.fadeScale = 0.9f;
            _decal.startAngleFade = 180; _decal.endAngleFade = 180;
            _decal.affectsTransparency = false;
            go.SetActive(false);
        }

        /// <param name="level">How much of it is there, from 0 to 1.</param>
        /// <param name="bright">How strongly it shines.</param>
        public void Show(Vector3 at, float yaw, float level, float bright)
        {
            if (_decal == null) return;
            bool on = level > 0.01f;
            if (_decal.gameObject.activeSelf != on) _decal.gameObject.SetActive(on);
            if (!on) return;
            _decal.transform.SetPositionAndRotation(at + Vector3.up * High, Quaternion.Euler(90, yaw, 0));
            if (Mathf.Abs(level - _level) > 0.004f) { _level = level; _decal.fadeFactor = level; }
            if (Mathf.Abs(bright * level - _bright) > 0.004f) { _bright = bright * level; _material!.SetColor(Light, Color.white * _bright); }
        }

        public void Dispose()
        {
            if (_decal != null) Object.Destroy(_decal.gameObject);
            if (_material != null) Object.Destroy(_material);
        }
    }
}
