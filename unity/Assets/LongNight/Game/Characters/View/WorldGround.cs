#nullable enable
using System;
using LongNight.Contracts;
using LongNight.Motion;
using UnityEngine;

namespace LongNight.Characters
{
    /// <summary>
    /// The ground under the feet, as the world view knows it. What is far above or below a body is another floor,
    /// such as the river under the bridge, and does not count.
    /// </summary>
    internal sealed class WorldGround : IGround
    {
        private const float Reach = 0.6f;
        private IWorldView? _world;
        private float _again;

        /// <summary>False while there is no world to stand on. Then the ground is taken to be level.</summary>
        public bool IsReady
        {
            get
            {
                if (_world is UnityEngine.Object o && o == null) _world = null;
                if (_world == null && Time.unscaledTime >= _again) { _again = Time.unscaledTime + 1; _world = Find(); }
                return _world != null && _world.Ready;
            }
        }

        public float Height(float x, float z, float near)
        {
            float y = _world!.Surface(new Vector3(x, near, z), out _);
            return Math.Abs(y - near) < Reach ? y : near;
        }

        private static IWorldView? Find()
        {
            foreach (MonoBehaviour m in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) if (m is IWorldView w) return w;
            return null;
        }
    }

    /// <summary>The same ground for somebody whose motion is worked out at another size.</summary>
    internal sealed class ScaledGround : IGround
    {
        private readonly IGround _ground; private readonly float _scale;
        public ScaledGround(IGround ground, float scale) { _ground = ground; _scale = scale; }
        public float Height(float x, float z, float near) => _ground.Height(x * _scale, z * _scale, near * _scale) / _scale;
    }
}
