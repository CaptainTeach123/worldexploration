#nullable enable
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace LongNight.World
{
    /// <summary>Marks that a fight leaves on the ground. They take turns, so the oldest goes when all are in use.</summary>
    internal sealed class MarkField
    {
        private const int Most = 64;
        /// <summary>Numbers in the atlas. See tools/unity/dressing/decals.ts.</summary>
        private const int Pool = 0, Drag = 1, Spatter = 2, Claws = 11, Petals = 12, Wax = 13, Burnt = 14;

        private readonly DecalProjector[] _marks = new DecalProjector[Most];
        private readonly float[] _left = new float[Most], _full = new float[Most];
        private readonly WorldLibrary _library;
        private int _next;

        public MarkField(WorldLibrary library, Transform parent)
        {
            _library = library;
            for (int i = 0; i < Most; i++)
            {
                var o = new GameObject("Mark") { hideFlags = HideFlags.DontSave };
                o.transform.SetParent(parent, false);
                o.SetActive(false);
                DecalProjector mark = o.AddComponent<DecalProjector>();
                mark.drawDistance = 80;
                mark.material = library.markMaterial;
                mark.uvScale = Vector2.one / library.marksAcross;
                _marks[i] = mark;
            }
        }

        public void Add(string kind, Vector3 at, Vector3 along, float size, float seconds)
        {
            int i = _next++ % Most, picture = kind switch { "scorch" => Burnt, "claw" => Claws, "salt" => Wax, "frost" => Petals, _ => along.sqrMagnitude > 1.2f ? Drag : size > 1.3f ? Pool : Spatter };
            DecalProjector mark = _marks[i];
            float yaw = along.sqrMagnitude > 0.001f ? Mathf.Atan2(along.x, along.z) * Mathf.Rad2Deg : Random.Range(0f, 360f);
            mark.transform.SetPositionAndRotation(at, Quaternion.Euler(90, yaw, 0));
            mark.size = new Vector3(size, picture == Drag ? size * 2.4f : size, 1.6f);
            mark.uvBias = new Vector2(picture % _library.marksAcross, _library.marksAcross - 1 - picture / _library.marksAcross) / _library.marksAcross;
            mark.material = kind == "blood" ? _library.wetMarkMaterial : _library.markMaterial;
            mark.fadeFactor = 1;
            _left[i] = _full[i] = Mathf.Max(0.5f, seconds);
            mark.gameObject.SetActive(true);
        }

        public void Update(float dt)
        {
            for (int i = 0; i < Most; i++)
            {
                if (_left[i] <= 0) continue;
                _left[i] -= dt;
                if (_left[i] <= 0) { _marks[i].gameObject.SetActive(false); continue; }
                float fade = Mathf.Clamp01(_left[i] / Mathf.Min(6, _full[i] * 0.4f));
                if (Mathf.Abs(_marks[i].fadeFactor - fade) > 0.02f) _marks[i].fadeFactor = fade;
            }
        }
    }
}
