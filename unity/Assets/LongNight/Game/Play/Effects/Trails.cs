#nullable enable
using UnityEngine;

namespace LongNight.Play
{
    /// <summary>
    /// The air behind a blade. A strip between two points of the weapon, for the few frames in which the blow can land. Made
    /// anew each frame from remembered points, since the trail of the engine only knows lines.
    /// </summary>
    internal sealed class BladeTrail
    {
        private const int Points = 14;
        private const float Lasting = 0.13f;

        private readonly Mesh _mesh = new Mesh { name = "Trail" };
        private readonly MeshRenderer _renderer;
        private readonly Vector3[] _low = new Vector3[Points], _high = new Vector3[Points], _vertices = new Vector3[Points * 2];
        private readonly Vector2[] _uv = new Vector2[Points * 2];
        private readonly float[] _born = new float[Points];
        private int _count;

        public BladeTrail(Transform parent, Material? material)
        {
            var go = new GameObject("Blade trail");
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _renderer = go.AddComponent<MeshRenderer>();
            _renderer.sharedMaterial = material;
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _renderer.enabled = false;
            _mesh.MarkDynamic();
            var triangles = new int[(Points - 1) * 6];
            for (int i = 0; i < Points - 1; i++) { int t = i * 6, v = i * 2; triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1; triangles[t + 3] = v + 2; triangles[t + 4] = v + 3; triangles[t + 5] = v + 1; }
            _mesh.vertices = _vertices; _mesh.uv = _uv; _mesh.triangles = triangles;
        }

        /// <param name="weapon">The weapon in the hand, with its point along +Y.</param>
        /// <param name="length">From the grip to the point.</param>
        public void Step(Transform? weapon, float length, bool cutting)
        {
            float now = Time.time;
            if (cutting && weapon != null)
            {
                int n = Mathf.Min(_count, Points - 1);
                for (int i = n; i > 0; i--) { _low[i] = _low[i - 1]; _high[i] = _high[i - 1]; _born[i] = _born[i - 1]; }
                _low[0] = weapon.TransformPoint(0, length * 0.38f, 0); _high[0] = weapon.TransformPoint(0, length * 0.98f, 0); _born[0] = now;
                _count = n + 1;
            }
            while (_count > 0 && now - _born[_count - 1] > Lasting) _count--;
            bool visible = _count > 2 && _renderer.sharedMaterial != null;
            if (_renderer.enabled != visible) _renderer.enabled = visible;
            if (!visible) return;
            for (int i = 0; i < Points; i++)
            {
                int k = Mathf.Min(i, _count - 1);
                _vertices[i * 2] = _low[k]; _vertices[i * 2 + 1] = _high[k];
                float u = Mathf.Clamp01((now - _born[k]) / Lasting);
                _uv[i * 2] = new Vector2(u, 0); _uv[i * 2 + 1] = new Vector2(u, 1);
            }
            _mesh.SetVertices(_vertices); _mesh.SetUVs(0, _uv);
            _mesh.RecalculateBounds();
        }

        public void Dispose() { if (_renderer != null) Object.Destroy(_renderer.gameObject); Object.Destroy(_mesh); }
    }

    /// <summary>The smear of cloth and dust that a dodge leaves, and the line along which a crossbow points.</summary>
    internal sealed class Lines
    {
        private readonly LineRenderer _aim;
        private readonly TrailRenderer _streak;
        private float _shown;

        public Lines(Transform parent, PlayAssets assets)
        {
            _aim = new GameObject("Aim").AddComponent<LineRenderer>();
            _aim.transform.SetParent(parent, false);
            _aim.sharedMaterial = assets.Material("aim");
            _aim.positionCount = 10; _aim.useWorldSpace = true; _aim.textureMode = LineTextureMode.Stretch;
            _aim.alignment = LineAlignment.TransformZ; _aim.transform.rotation = Quaternion.Euler(90, 0, 0);
            _aim.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; _aim.enabled = false;

            _streak = new GameObject("Streak").AddComponent<TrailRenderer>();
            _streak.transform.SetParent(parent, false);
            _streak.sharedMaterial = assets.Material("streak");
            _streak.time = 0.26f; _streak.minVertexDistance = 0.08f; _streak.startWidth = 1.15f; _streak.endWidth = 0.5f; _streak.textureMode = LineTextureMode.Stretch;
            _streak.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; _streak.emitting = false;
        }

        public void Dodge(Vector3 at, bool dodging)
        {
            if (dodging && !_streak.emitting) _streak.Clear();
            _streak.transform.position = at + Vector3.up * 0.85f;
            _streak.emitting = dodging && _streak.sharedMaterial != null;
        }

        /// <summary>Over the ground, from the player to what the bolt would meet.</summary>
        public void Aim(Vector3 from, Vector3 direction, float length, bool visible, System.Func<Vector3, float> ground, float dt)
        {
            _shown = Mathf.MoveTowards(_shown, visible ? 1 : 0, dt * 7);
            bool on = _shown > 0.01f && _aim.sharedMaterial != null;
            if (_aim.enabled != on) _aim.enabled = on;
            if (!on) return;
            _aim.widthMultiplier = 0.075f * _shown;
            for (int i = 0; i < 10; i++)
            {
                Vector3 p = from + direction * (0.8f + (length - 0.8f) * i / 9f);
                p.y = Mathf.Max(ground(p) + 0.07f, from.y - 3);
                _aim.SetPosition(i, p);
            }
        }
    }
}
