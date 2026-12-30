#nullable enable
using System.Collections.Generic;
using UnityEngine;

namespace LongNight.Characters
{
    /// <summary>
    /// The dark that climbs over the Professor when she turns her aura, on her body and on all that she holds. She wears copies of
    /// the materials for as long as any of it shows, and the common ones otherwise. A property block in its place would break the
    /// batches of HDRP. The look itself is in Shaders/NightSurface.hlsl.
    /// </summary>
    internal sealed class ShadowCoat
    {
        private static readonly int Shadow = Shader.PropertyToID("_Shadow"), At = Shader.PropertyToID("_ShadowAt"), EyeA = Shader.PropertyToID("_ShadowEyeA"), EyeB = Shader.PropertyToID("_ShadowEyeB");
        /// <summary>The copies by the material that each stands for.</summary>
        private readonly Dictionary<Material, Material> _own = new Dictionary<Material, Material>();
        private readonly List<Material> _all = new List<Material>();
        private readonly SkinnedMeshRenderer[] _skins; private readonly Material[][] _plain; private Material[][]? _dark;
        private float _share; private Vector4 _at, _eyeA, _eyeB;

        public ShadowCoat(SkinnedMeshRenderer[] skins) { _skins = skins; _plain = System.Array.ConvertAll(skins, r => r.sharedMaterials); }

        /// <summary>Whether she wears it. Things in her hands ask in every frame.</summary>
        public bool IsWorn { get; private set; }

        /// <param name="share">0 for herself, 1 for the shadow.</param>
        /// <param name="feet">Where she stands. The shadow climbs from there.</param>
        /// <param name="height">How high it has to climb, with raised arms.</param>
        /// <param name="eye">Radius of an eye, or 0 for a face that has none to show.</param>
        public void Put(float share, Vector3 feet, float height, Vector3 left, Vector3 right, float eye)
        {
            bool worn = share > 0.002f;
            if (worn != IsWorn)
            {
                IsWorn = worn; if (worn) _dark ??= System.Array.ConvertAll(_plain, Of);
                for (int i = 0; i < _skins.Length; i++) if (_skins[i] != null) _skins[i].sharedMaterials = worn ? _dark![i] : _plain[i];
            }
            if (!worn) return;
            _share = Mathf.Clamp01(share); _at = new Vector4(feet.x, feet.y, feet.z, height); _eyeA = new Vector4(left.x, left.y, left.z, eye); _eyeB = new Vector4(right.x, right.y, right.z, eye); for (int i = 0; i < _all.Count; i++) Tell(_all[i]);
        }

        /// <summary>The dark copies of some materials. A flame, whose shader knows no shadow, burns on.</summary>
        public Material[] Of(Material[] plain) => System.Array.ConvertAll(plain, Of);

        private Material Of(Material plain)
        {
            if (plain == null || !plain.HasProperty(Shadow)) return plain!;
            if (_own.TryGetValue(plain, out Material? known) && known != null) return known;
            var made = new Material(plain) { name = plain.name + " in shadow", hideFlags = HideFlags.DontSave }; _own[plain] = made; _all.Add(made); Tell(made); return made;
        }

        private void Tell(Material m) { m.SetFloat(Shadow, _share); m.SetVector(At, _at); m.SetVector(EyeA, _eyeA); m.SetVector(EyeB, _eyeB); }

        public void Dispose() { foreach (Material m in _all) if (m != null) Object.Destroy(m); _all.Clear(); _own.Clear(); _dark = null; }
    }
}
