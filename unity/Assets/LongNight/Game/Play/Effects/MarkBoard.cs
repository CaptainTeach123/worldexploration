#nullable enable
using LongNight.Contracts;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace LongNight.Play
{
    /// <summary>Lasting marks on the ground, for a world view that keeps none of its own. The oldest makes room for the newest.</summary>
    internal sealed class MarkBoard : IDecalView
    {
        private const int Most = 90;

        private readonly DecalProjector[] _decals = new DecalProjector[Most];
        private readonly float[] _until = new float[Most];
        private readonly Transform _parent;
        private readonly PlayAssets _assets;
        private int _next;

        public MarkBoard(Transform parent, PlayAssets assets) { _parent = parent; _assets = assets; }

        public void Mark(string kind, Vector3 at, Vector3 along, float size, float seconds)
        {
            Material? material = _assets.Material("mark_" + kind);
            if (material == null) return;
            int i = _next++ % Most;
            DecalProjector? d = _decals[i];
            if (d == null)
            {
                var go = new GameObject("Mark");
                go.transform.SetParent(_parent, false);
                _decals[i] = d = go.AddComponent<DecalProjector>();
                d.drawDistance = 60; d.fadeScale = 0.9f; d.startAngleFade = 60; d.endAngleFade = 100;
            }
            along.y = 0;
            float yaw = along.sqrMagnitude < 0.001f ? Random.Range(0, 360) : Quaternion.LookRotation(along).eulerAngles.y;
            d.transform.SetPositionAndRotation(at + Vector3.up * 0.8f, Quaternion.Euler(90, yaw, 0));
            d.material = material;
            d.size = new Vector3(size, size, 1.8f); d.pivot = Vector3.forward * 0.8f;
            d.fadeFactor = 1;
            d.enabled = true;
            _until[i] = Time.time + seconds;
        }

        public void Step()
        {
            for (int i = 0; i < Most; i++)
            {
                DecalProjector d = _decals[i];
                if (d == null || !d.enabled) continue;
                float left = _until[i] - Time.time;
                if (left > 6) continue;
                d.fadeFactor = Mathf.Clamp01(left / 6);
                if (left <= 0) d.enabled = false;
            }
        }
    }
}
