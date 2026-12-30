#nullable enable
using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace LongNight.Detail
{
    /// <summary>
    /// Damp, streaks, soot, cracks, crosses and chalk on the walls, as decals from one atlas and with one material. HDRP leaves
    /// out those beyond their distance, and draws the rest as instances.
    /// </summary>
    public static class WallMarks
    {
        private const float Depth = 0.5f, Seen = 42;

        /// <summary>Makes a few in each step, so that loading does not stall.</summary>
        public static IEnumerator Place(DetailFile file, Material material, int across, Transform parent)
        {
            for (int i = 0; i < file.walls.Length; i++)
            {
                WallEntry w = file.walls[i];
                Quaternion facing = Quaternion.Euler(0, w.yaw, 0);
                var o = new GameObject("Wall mark") { hideFlags = HideFlags.DontSave };
                o.transform.SetParent(parent, false);
                // A decal looks along its own +Z, into the wall. Half of its depth stands before the wall, so relief is covered too.
                o.transform.SetPositionAndRotation(DetailFile.Point(w.position) + facing * new Vector3(0, 0, Depth * 0.45f), facing * Quaternion.Euler(0, 180, 0));
                DecalProjector d = o.AddComponent<DecalProjector>();
                d.material = material;
                d.pivot = new Vector3(0, 0, Depth / 2);
                d.size = new Vector3(w.size[0], w.size[1], Depth);
                // The first picture of the atlas is at the upper left, and v runs upwards.
                d.uvScale = new Vector2(1f / across, 1f / across);
                d.uvBias = new Vector2((w.picture % across) / (float)across, 1 - (w.picture / across + 1) / (float)across);
                d.drawDistance = Seen;
                d.fadeScale = 0.8f;
                d.startAngleFade = 55;
                d.endAngleFade = 85;
                if (i % 24 == 23) yield return null;
            }
        }
    }
}
