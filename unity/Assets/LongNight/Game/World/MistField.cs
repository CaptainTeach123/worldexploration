#nullable enable
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace LongNight.World
{
    /// <summary>
    /// Sheets of mist that drift over the ground: a grid of low fog volumes around the player with one tiling noise.
    /// The grid moves in whole cells, so the noise itself stands still in the world.
    /// </summary>
    internal sealed class MistField
    {
        private const float Cell = 20, High = 4;
        private const int Side = 5;

        private readonly LocalVolumetricFog[] _volumes = new LocalVolumetricFog[Side * Side];
        private readonly LandSampler _land;
        private Vector2Int _middle = new Vector2Int(int.MinValue, 0);
        private float _strength = -1;

        public MistField(WorldLibrary library, LandSampler land, Transform parent)
        {
            _land = land;
            for (int i = 0; i < _volumes.Length; i++)
            {
                var o = new GameObject("Mist");
                o.transform.SetParent(parent, false);
                LocalVolumetricFog fog = o.AddComponent<LocalVolumetricFog>();
                fog.parameters = new LocalVolumetricFogArtistParameters(new Color(0.74f, 0.84f, 1f), 8, 0)
                {
                    size = new Vector3(Cell, High, Cell),
                    maskMode = LocalVolumetricFogMaskMode.Texture,
                    volumeMask = library.mist,
                    textureTiling = new Vector3(1, 0.5f, 1),
                    textureScrollingSpeed = new Vector3(0.022f, 0.004f, 0.013f),
                    blendingMode = LocalVolumetricFogBlendingMode.Additive,
                    falloffMode = LocalVolumetricFogFalloffMode.Linear,
                    positiveFade = new Vector3(0, 0.85f, 0),
                    negativeFade = Vector3.zero,
                    distanceFadeStart = 60,
                    distanceFadeEnd = 75,
                };
                _volumes[i] = fog;
            }
        }

        /// <summary>The lowest ground under a cell. Set by its middle, sheets on a slope would end above each other like steps.</summary>
        private float Lowest(float x, float z)
        {
            float low = _land.Height(x, z);
            for (int i = 0; i < 4; i++) low = Mathf.Min(low, _land.Height(x + (i % 2 - 0.5f) * Cell, z + (i / 2 - 0.5f) * Cell));
            return low;
        }

        public void Update(Vector3 focus, float strength)
        {
            var middle = new Vector2Int(Mathf.RoundToInt(focus.x / Cell), Mathf.RoundToInt(focus.z / Cell));
            if (middle != _middle)
            {
                _middle = middle;
                for (int i = 0; i < _volumes.Length; i++)
                {
                    float x = (middle.x + i % Side - Side / 2) * Cell, z = (middle.y + i / Side - Side / 2) * Cell;
                    _volumes[i].transform.position = new Vector3(x, Lowest(x, z) + High / 2 - 0.35f, z);
                }
            }
            if (Mathf.Abs(strength - _strength) < 0.01f) return;
            _strength = strength;
            foreach (LocalVolumetricFog fog in _volumes)
            {
                fog.enabled = strength > 0.02f;
                fog.parameters.meanFreePath = 9 / Mathf.Max(0.02f, strength);
            }
        }
    }
}
