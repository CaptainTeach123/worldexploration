#nullable enable
using System;
using LongNight.Day;
using Unity.Collections;
using UnityEngine;

namespace LongNight.Detail
{
    /// <summary>What the rules know about the light in a house.</summary>
    public interface IHomeLights
    {
        /// <summary>0 dark to 1 lit, or below 0 when they say nothing about this house.</summary>
        float Light(string home);
    }

    /// <summary>
    /// How brightly the windows of each house burn, as a picture of the city with one texel for each metre. The shader of the
    /// panes looks up the house behind it, so houses keep sharing their materials. Written again only when something changes.
    /// </summary>
    public sealed class TownWindows : IDisposable
    {
        private const int Size = 256;
        private const float Corner = -Size / 2f, Beat = 0.12f;

        private struct Home { public string Id; public float Order, Shown; public int First, Count; public bool Empty; }

        private readonly Texture2D _picture;
        private readonly Home[] _homes;
        private readonly int[] _texels;
        private readonly DayCurve _curve;
        private float _wait;

        public TownWindows(DetailFile file, DayCurve curve)
        {
            _curve = curve;
            _picture = new Texture2D(Size, Size, TextureFormat.R8, false, true) { name = "Homes", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            NativeArray<byte> dark = _picture.GetPixelData<byte>(0);
            for (int i = 0; i < dark.Length; i++) dark[i] = 0;
            _homes = new Home[file.homes.Length];
            var texels = new System.Collections.Generic.List<int>();
            for (int i = 0; i < _homes.Length; i++)
            {
                HomeEntry e = file.homes[i];
                var home = new Home { Id = e.id, First = texels.Count, Order = Order(e, i), Shown = -1, Empty = e.open == "stripped" };
                Quaternion back = Quaternion.Inverse(Quaternion.Euler(0, e.yaw, 0));
                Vector3 at = DetailFile.Point(e.position);
                float half = Mathf.Max(e.size[0], e.size[1]);
                for (int z = Mathf.FloorToInt(at.z - half - Corner); z <= at.z + half - Corner; z++)
                {
                    for (int x = Mathf.FloorToInt(at.x - half - Corner); x <= at.x + half - Corner; x++)
                    {
                        if (x < 0 || z < 0 || x >= Size || z >= Size) continue;
                        Vector3 q = back * new Vector3(x + 0.5f + Corner - at.x, 0, z + 0.5f + Corner - at.z);
                        // Upper floors lean out over the street, and their panes stand further forward.
                        if (Mathf.Abs(q.x) < e.size[0] / 2 && Mathf.Abs(q.z) < e.size[1] / 2 + 0.9f) texels.Add(z * Size + x);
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

        public void Show(float cycle, IHomeLights? rules, float dt)
        {
            _wait -= dt;
            if (_wait > 0) return;
            _wait = Beat;
            NativeArray<byte> picture = default;
            for (int i = 0; i < _homes.Length; i++)
            {
                ref Home h = ref _homes[i];
                float told = rules?.Light(h.Id) ?? -1, wanted = told >= 0 ? told : h.Empty ? 0 : _curve.Window(cycle, h.Order);
                // A told light changes at once, so it is taken up slowly here.
                float shown = h.Shown < 0 ? wanted : Mathf.MoveTowards(h.Shown, wanted, Beat / 1.6f);
                if (Mathf.Abs(shown - h.Shown) < 0.004f) continue;
                h.Shown = shown;
                if (!picture.IsCreated) picture = _picture.GetPixelData<byte>(0);
                byte v = (byte)Mathf.RoundToInt(shown * 255);
                for (int k = h.First; k < h.First + h.Count; k++) picture[_texels[k]] = v;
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
