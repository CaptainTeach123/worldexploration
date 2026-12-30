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

    /// <summary>
    /// The ground round one pair of feet: nine heights, looked up again only after a step to somewhere else. It costs
    /// less than asking the world for every foot and hem in every frame, and may be read from any core.
    /// </summary>
    internal sealed class GroundPatch : IGround
    {
        private const float Wide = 0.55f, Stale = 0.12f;
        private readonly float[] _h = new float[9]; private float _x, _y, _z;
        public bool IsKnown { get; private set; }

        public void Look(IGround? ground, System.Numerics.Vector3 at)
        {
            if (ground == null) { IsKnown = false; return; }
            if (IsKnown && Math.Abs(at.X - _x) < Stale && Math.Abs(at.Z - _z) < Stale && Math.Abs(at.Y - _y) < Stale) return;
            _x = at.X; _y = at.Y; _z = at.Z; IsKnown = true; for (int i = 0; i < 9; i++) _h[i] = ground.Height(_x + (i % 3 - 1) * Wide, _z + (i / 3 - 1) * Wide, _y);
        }

        public float Height(float x, float z, float near)
        {
            float u = Turn.Clamp((x - _x) / Wide + 1, 0, 1.9999f), v = Turn.Clamp((z - _z) / Wide + 1, 0, 1.9999f); int i = (int)u, j = (int)v, k = j * 3 + i; u -= i; v -= j;
            return Turn.Mix(Turn.Mix(_h[k], _h[k + 1], u), Turn.Mix(_h[k + 3], _h[k + 4], u), v);
        }
    }
}
