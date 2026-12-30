#nullable enable
using UnityEngine;

namespace LongNight.World
{
    /// <summary>Lights the fire of a brazier when the scene begins.</summary>
    public sealed class BrazierFire : MonoBehaviour
    {
        public Material? material;
        public float height = 0.85f;

        private void Start()
        {
            if (material != null) Flame.Light(transform, Vector3.zero, height, material);
        }
    }
}
