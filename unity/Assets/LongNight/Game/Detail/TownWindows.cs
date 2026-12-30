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
    /// The second channel says where houses stand, for the cutaway: full under a house, half where its eaves
    /// reach out. The last two say which way its front looks.
    /// </summary>
    public sealed class TownWindows : IDisposable
    {
        private const int Size = 256;
        private const float Corner = -Size / 2f, Beat = 0.12f, Eaves = 1.5f;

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
            // Where no house stands there are churches, and their windows glow through every night.
            for (int i = 0; i < dark.Length; i++) dark[i] = (byte)(i % 4 == 0 ? 255 : i % 4 == 1 ? 0 : 128);
            _homes = new Home[file.homes.Length];
            var texels = new System.Collections.Generic.List<int>();
            for (int i = 0; i < _homes.Length; i++)
            {
                HomeEntry e = file.homes[i];
                var home = new Home { At = DetailFile.Point(e.position), Told = -1, First = texels.Count, Order = Order(e, i), Shown = -1, Empty = e.open == "stripped" };
                Quaternion back = Quaternion.Inverse(Quaternion.Euler(0, e.yaw, 0));
                Vector3 at = home.At, front = Quaternion.Euler(0, e.yaw, 0) * Vector3.forward;
                float half = Mathf.Max(e.size[0], e.size[1]) + Eaves;
                for (int z = Mathf.FloorToInt(at.z - half - Corner); z <= at.z + half - Corner; z++)
                {
                    for (int x = Mathf.FloorToInt(at.x - half - Corner); x <= at.x + half - Corner; x++)
                    {
                        if (x < 0 || z < 0 || x >= Size || z >= Size) continue;
                        Vector3 q = back * new Vector3(x + 0.5f + Corner - at.x, 0, z + 0.5f + Corner - at.z);
                        // Upper floors lean out over the street, and their panes stand further forward.
                        if (Mathf.Abs(q.x) < e.size[0] / 2 && Mathf.Abs(q.z) < e.size[1] / 2 + 0.9f) texels.Add(z * Size + x);
                        int cover = (z * Size + x) * 4 + 1;
                        bool inside = Mathf.Abs(q.x) < e.size[0] / 2 - 0.3f && Mathf.Abs(q.z) < e.size[1] / 2 - 0.3f;
                        if (!inside && (dark[cover] != 0 || Mathf.Abs(q.x) > e.size[0] / 2 + Eaves || Mathf.Abs(q.z) > e.size[1] / 2 + Eaves)) continue;
                        dark[cover] = (byte)(inside ? 255 : 128);
                        dark[cover + 1] = (byte)Mathf.RoundToInt((front.x * 0.5f + 0.5f) * 255);
                        dark[cover + 2] = (byte)Mathf.RoundToInt((front.z * 0.5f + 0.5f) * 255);
                    }
                }
                home.Count = texels.Count - home.First;
                _homes[i] = home;
            }
            _texels = texels.ToArray();
            // Where a chain hangs across a street, the last two channels are full, which no front of a house can be.
            foreach (AcrossEntry e in file.across)
            {
                Vector3 middle = DetailFile.Point(e.position), along = Quaternion.Euler(0, e.yaw, 0) * Vector3.right;
                for (float k = -e.size[0] / 2; k <= e.size[0] / 2; k += 0.5f)
                {
                    for (int side = -1; side <= 1; side++)
                    {
                        Vector3 p = middle + along * k + new Vector3(along.z, 0, -along.x) * side * 0.7f;
                        int x = Mathf.FloorToInt(p.x - Corner), z = Mathf.FloorToInt(p.z - Corner), at = (z * Size + x) * 4;
                        if (x >= 0 && z >= 0 && x < Size && z < Size && dark[at + 1] == 0) dark[at + 2] = dark[at + 3] = 255;
                    }
                }
            }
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
