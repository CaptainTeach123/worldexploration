#nullable enable
using System.Collections.Generic;
using LongNight.Contracts;
using LongNight.Session;
using Unity.Collections;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace LongNight.Play
{
    /// <summary>
    /// Draws what is about to be struck as a part of the ground itself, with decals that lie over every stone and root.
    /// Whatever is inside the edge will be hit and nothing else.
    /// </summary>
    internal sealed class VeilView : ITelegraphView
    {
        /// <summary>Pictures are painted this often. The eye does not see more in a shadow that gathers.</summary>
        private const float PaintEvery = 1 / 30f;
        private const float FadeOut = 0.45f, High = 3.2f;
        private static readonly int BaseMap = Shader.PropertyToID("_BaseColorMap"), LightMap = Shader.PropertyToID("_EmissiveColorMap"), Smoothness = Shader.PropertyToID("_Smoothness");

        private readonly Dictionary<int, Mark> _marks = new Dictionary<int, Mark>();
        private readonly Dictionary<int, Stack<Mark>> _spare = new Dictionary<int, Stack<Mark>>();
        private readonly List<int> _over = new List<int>();
        private readonly Transform _parent;
        private readonly Material? _material;
        private NativeArray<byte> _noise;
        private int _turn;

        private sealed class Mark
        {
            public DecalProjector Decal = null!;
            public Material Material = null!;
            public Texture2D Cover = null!, Light = null!;
            public int Size;
            public Veil Veil;
            public VeilStyle Style;
            public bool Path, Leaving;
            public float Elapsed, Duration, Age, Gone, LastPaint;
            public Vector3 At;
        }

        public VeilView(Transform parent, Material? material)
        {
            _parent = parent; _material = material;
            _noise = new NativeArray<byte>(256 * 256, Allocator.Persistent);
            Paint.Noise(_noise, 17);
        }

        public void Dispose() { if (_noise.IsCreated) _noise.Dispose(); }

        /// <param name="s">Its style may end in "+path", for ground that something will run over.</param>
        public void Show(int id, in TelegraphShape s)
        {
            if (_material == null) return;
            Veil veil = Of(s);
            if (!_marks.TryGetValue(id, out Mark? m))
            {
                int size = Mathf.Clamp(Mathf.CeilToInt(veil.Reach * 2 * 22 / 64) * 64, 64, 256);
                _marks[id] = m = Take(size);
                m.Age = m.Gone = 0; m.LastPaint = -1; m.Leaving = false;
                m.Path = s.style.EndsWith("+path", System.StringComparison.Ordinal);
                m.Style = StyleOf(s.style);
                m.Material.SetFloat(Smoothness, m.Style == VeilStyle.Water ? 0.96f : m.Style == VeilStyle.Frost ? 0.62f : 0.25f);
                m.Decal.gameObject.SetActive(true);
            }
            m.Veil = veil; m.Elapsed = s.elapsed; m.Duration = s.duration; m.At = s.at;
            Transform t = m.Decal.transform;
            t.SetPositionAndRotation(s.at + Vector3.up * High, Quaternion.Euler(90, s.yaw, 0));
            float side = veil.Reach * 2;
            m.Decal.size = new Vector3(side, side, High * 2);
        }

        public void Clear(int id)
        {
            if (_marks.TryGetValue(id, out Mark? m)) m.Leaving = true;
        }

        public void ClearAll() { foreach (KeyValuePair<int, Mark> m in _marks) m.Value.Leaving = true; }

        /// <summary>Paints those whose turn it is. Call it once a frame, after everything was shown.</summary>
        public void Step(float dt)
        {
            _over.Clear();
            foreach (KeyValuePair<int, Mark> pair in _marks)
            {
                Mark m = pair.Value;
                m.Age += dt;
                if (m.Leaving && (m.Gone += dt) > FadeOut) { _over.Add(pair.Key); continue; }
                // They take turns, so that seven falling at once are not painted in one frame.
                if (m.LastPaint >= 0 && (m.Age - m.LastPaint < PaintEvery || (pair.Key + _turn) % 2 != 0) && !m.Leaving) continue;
                m.LastPaint = m.Age;
                Draw(m);
            }
            _turn++;
            foreach (int id in _over) { Mark m = _marks[id]; _marks.Remove(id); m.Decal.gameObject.SetActive(false); Spare(m.Size).Push(m); }
        }

        private void Draw(Mark m)
        {
            float landed = m.Elapsed - m.Duration;
            new VeilPainter
            {
                veil = m.Veil, style = m.Style, size = m.Size, reach = m.Veil.Reach, path = m.Path, time = Time.time, noise = _noise,
                progress = m.Duration <= 0 ? 1 : Mathf.Clamp01(m.Elapsed / m.Duration),
                flash = m.Path ? 0 : landed < 0 && !m.Leaving ? 0 : Mathf.Clamp01(1 - (m.Gone + Mathf.Max(0, landed)) / 0.16f),
                strength = Mathf.Clamp01(m.Age / 0.12f) * (m.Leaving ? 1 - m.Gone / FadeOut : 1),
                origin = new float2(m.At.x, m.At.z),
                cover = m.Cover.GetRawTextureData<Color32>(), light = m.Light.GetRawTextureData<Color32>(),
            }.Schedule(m.Size, 8).Complete();
            m.Cover.Apply(false); m.Light.Apply(false);
        }

        private Stack<Mark> Spare(int size)
        {
            if (!_spare.TryGetValue(size, out Stack<Mark>? s)) _spare[size] = s = new Stack<Mark>();
            return s;
        }

        private Mark Take(int size)
        {
            Stack<Mark> spare = Spare(size);
            if (spare.Count > 0) return spare.Pop();
            var go = new GameObject("Veil");
            go.transform.SetParent(_parent, false);
            var m = new Mark { Size = size, Decal = go.AddComponent<DecalProjector>(), Cover = Picture(size), Light = Picture(size), Material = new Material(_material!) };
            m.Material.SetTexture(BaseMap, m.Cover); m.Material.SetTexture(LightMap, m.Light);
            m.Decal.material = m.Material;
            m.Decal.pivot = Vector3.forward * High;
            m.Decal.drawDistance = 200; m.Decal.fadeScale = 1;
            m.Decal.startAngleFade = 180; m.Decal.endAngleFade = 180;
            m.Decal.affectsTransparency = false;
            return m;
        }

        private static Texture2D Picture(int size) => new Texture2D(size, size, TextureFormat.RGBA32, false, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Veil" };

        private static Veil Of(in TelegraphShape s)
        {
            switch (s.form)
            {
                case TelegraphForm.Ring: return new Veil { form = Veil.Form.Ring, radius = s.radius, inner = s.inner };
                case TelegraphForm.Cone: return new Veil { form = Veil.Form.Cone, radius = s.radius, halfAngle = s.halfAngle * Mathf.Deg2Rad };
                case TelegraphForm.Line: return new Veil { form = Veil.Form.Line, length = s.radius, halfWidth = s.width / 2 };
                default: return new Veil { form = Veil.Form.Circle, radius = s.radius };
            }
        }

        /// <summary>From a part of a blow, as the session gives it, to the shape that is drawn.</summary>
        public static TelegraphShape ToShape(in VeilPart p, string style, float height) => new TelegraphShape
        {
            form = p.Veil.form == Veil.Form.Ring ? TelegraphForm.Ring : p.Veil.form == Veil.Form.Cone ? TelegraphForm.Cone : p.Veil.form == Veil.Form.Line ? TelegraphForm.Line : TelegraphForm.Circle,
            at = Space.Point(p.X, height, p.Z), yaw = Space.Yaw(p.Yaw), radius = p.Veil.form == Veil.Form.Line ? p.Veil.length : p.Veil.radius, inner = p.Veil.inner,
            halfAngle = p.Veil.halfAngle * Mathf.Rad2Deg, width = p.Veil.halfWidth * 2, elapsed = (float)p.Elapsed, duration = (float)p.Duration, style = style,
        };

        private static VeilStyle StyleOf(string style)
        {
            if (style.StartsWith("frost", System.StringComparison.Ordinal)) return VeilStyle.Frost;
            if (style.StartsWith("candle", System.StringComparison.Ordinal)) return VeilStyle.Candle;
            if (style.StartsWith("water", System.StringComparison.Ordinal)) return VeilStyle.Water;
            if (style.StartsWith("leaves", System.StringComparison.Ordinal)) return VeilStyle.Leaves;
            return style.StartsWith("roots", System.StringComparison.Ordinal) ? VeilStyle.Roots : VeilStyle.Shadow;
        }
    }
}
