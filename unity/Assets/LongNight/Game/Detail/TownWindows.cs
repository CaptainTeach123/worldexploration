#nullable enable
using System;
using LongNight.Day;
using Unity.Collections;
using UnityEngine;

namespace LongNight.Detail
{
    /// <summary>
    /// How brightly the windows of each house burn, as a picture of the city with one texel for each metre. The shader of the
    /// panes looks up the house behind it, so houses keep sharing their materials. Written again only when something changes.
    /// The second channel says how many metres a place lies inside of a house, from -1.5 to 1.5, for the cutaway. The third says
    /// which way the front of that house looks, in 256ths of a turn, and the last is its number in <see cref="SunkHouses"/> and one more.
    /// unity/Tools/ClipAudit/cut.py paints the same picture.
    /// </summary>
    public sealed class TownWindows : IDisposable
    {
        private const int Size = 256;
        private const float Corner = -Size / 2f, Beat = 0.12f, Reach = 1.5f, Seam = 0.35f;

        private struct Home { public Vector3 At; public float Order, Shown, Told; public int First, Count; public bool Empty; }

        private readonly Texture2D _picture;
        private readonly Home[] _homes;
        private readonly int[] _texels;
        private readonly DayCurve _curve;
        private float _wait;

        public TownWindows(DetailFile file, DayCurve curve)
        {
            _curve = curve;
            _picture = new Texture2D(Size, Size, TextureFormat.RGBA32, false, true) { name = "Homes", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            NativeArray<byte> dark = _picture.GetPixelData<byte>(0);
            var depth = new float[Size * Size];
            for (int i = 0; i < depth.Length; i++) depth[i] = -Reach;
            // Where no house stands there are churches, and their windows glow through every night.
            for (int i = 0; i < dark.Length; i++) dark[i] = (byte)(i % 4 == 0 ? 255 : 0);
            _homes = new Home[file.homes.Length];
            var texels = new System.Collections.Generic.List<int>();
            for (int i = 0; i < _homes.Length; i++)
            {
                HomeEntry e = file.homes[i];
                var home = new Home { At = DetailFile.Point(e.position), Told = -1, First = texels.Count, Order = Order(e, i), Shown = -1, Empty = e.open == "stripped" };
                Quaternion back = Quaternion.Inverse(Quaternion.Euler(0, e.yaw, 0));
                Vector3 at = home.At;
                byte turn = (byte)Mathf.RoundToInt(Mathf.Repeat(e.yaw / 360, 1) * 256);
                float half = Mathf.Max(e.size[0], e.size[1]) + Reach;
                for (int z = Mathf.FloorToInt(at.z - half - Corner); z <= at.z + half - Corner; z++)
                {
                    for (int x = Mathf.FloorToInt(at.x - half - Corner); x <= at.x + half - Corner; x++)
                    {
                        if (x < 0 || z < 0 || x >= Size || z >= Size) continue;
                        Vector3 q = back * new Vector3(x + 0.5f + Corner - at.x, 0, z + 0.5f + Corner - at.z);
                        // Upper floors lean out over the street, and their panes stand further forward.
                        if (Mathf.Abs(q.x) < e.size[0] / 2 && Mathf.Abs(q.z) < e.size[1] / 2 + 0.9f) texels.Add(z * Size + x);
                        int texel = z * Size + x, cover = texel * 4 + 1;
                        // Neighbours share their side walls, and no seam may show between them.
                        float inside = Mathf.Min(e.size[0] / 2 + Seam - Mathf.Abs(q.x), e.size[1] / 2 - Mathf.Abs(q.z));
                        if (inside <= depth[texel]) continue;
                        depth[texel] = inside;
                        dark[cover] = (byte)Mathf.RoundToInt((Mathf.Clamp(inside / (2 * Reach), -0.5f, 0.5f) + 0.5f) * 255);
                        dark[cover + 1] = turn;
                        dark[cover + 2] = (byte)(i < SunkHouses.Most ? i + 1 : 0);
                    }
                }
                home.Count = texels.Count - home.First;
                _homes[i] = home;
            }
            _texels = texels.ToArray();
            Shader.SetGlobalTexture(DayShader.Homes, _picture);
            Shader.SetGlobalVector(DayShader.HomesRect, new Vector4(Corner, Corner, 1f / Size, 1));
        }

        /// <summary>The sick and the taverns burn a light all night. Everybody else follows their own habit.</summary>
        private static float Order(HomeEntry e, int i) => e.open == "sickroom" || e.open == "taproom" || e.open == "chapel" ? 0.02f + 0.01f * (i % 5) : Mathf.Repeat(i * 0.618034f + 0.21f, 1);

        /// <summary>What the server says about a house, from 0 to 1. Until it speaks, houses keep the hours of World/day.json.</summary>
        public void Tell(Vector3 at, float light)
        {
            for (int i = 0; i < _homes.Length; i++)
                if (Mathf.Abs(_homes[i].At.x - at.x) < 0.6f && Mathf.Abs(_homes[i].At.z - at.z) < 0.6f) { _homes[i].Told = light; return; }
        }

        public void Show(float cycle, float dt)
        {
            _wait -= dt;
            if (_wait > 0) return;
            _wait = Beat;
            NativeArray<byte> picture = default;
            for (int i = 0; i < _homes.Length; i++)
            {
                ref Home h = ref _homes[i];
                float wanted = h.Told >= 0 ? h.Told : h.Empty ? 0 : _curve.Window(cycle, h.Order);
                // A told light changes at once, so it is taken up slowly here.
                float shown = h.Shown < 0 ? wanted : Mathf.MoveTowards(h.Shown, wanted, Beat / 1.6f);
                if (Mathf.Abs(shown - h.Shown) < 0.004f) continue;
                h.Shown = shown;
                if (!picture.IsCreated) picture = _picture.GetPixelData<byte>(0);
                byte v = (byte)Mathf.RoundToInt(shown * 255);
                for (int k = h.First; k < h.First + h.Count; k++) picture[_texels[k] * 4] = v;
            }
            if (picture.IsCreated) _picture.Apply(false, false);
        }

        public void Dispose()
        {
            Shader.SetGlobalVector(DayShader.HomesRect, Vector4.zero);
            UnityEngine.Object.Destroy(_picture);
        }
    }
}
