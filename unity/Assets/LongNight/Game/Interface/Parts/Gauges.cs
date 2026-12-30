#nullable enable
using UnityEngine;
using UnityEngine.UIElements;

namespace LongNight.Interface
{
    /// <summary>
    /// A level cut into the dark: what there is, what could still be won back, and what was lost a moment ago, which
    /// drains away behind the edge.
    /// </summary>
    internal sealed class Gauge : VisualElement
    {
        private readonly int _notches;
        private float _value = 1, _owed, _ghost = 1;
        private Color _tone, _deep;

        public Gauge(Color tone, float height, int notches = 0)
        {
            Tone(tone); _notches = notches;
            style.height = height; style.alignSelf = Align.Stretch;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void Tone(Color c) { if (_tone == c) return; _tone = c; _deep = new Color(c.r * 0.55f, c.g * 0.52f, c.b * 0.5f); MarkDirtyRepaint(); }

        /// <param name="owed">Above the value, and still to be won back by striking.</param>
        public void Set(float value, float owed, float dt)
        {
            value = Mathf.Clamp01(value); owed = Mathf.Clamp(owed, 0, 1 - value);
            float ghost = _ghost <= value ? value : Mathf.MoveTowards(_ghost, value, dt * 0.35f);
            if (Mathf.Abs(value - _value) < 0.0015f && Mathf.Abs(owed - _owed) < 0.0015f && Mathf.Abs(ghost - _ghost) < 0.0015f) return;
            _value = value; _owed = owed; _ghost = ghost;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            Rect r = contentRect;
            Painter2D p = context.painter2D;
            Bar(p, r, 0, 1, new Color(0.02f, 0.018f, 0.015f, 0.72f));
            if (_ghost > _value + _owed) Bar(p, r, _value, _ghost, new Color(0.75f, 0.66f, 0.5f, 0.5f));
            if (_owed > 0.002f) Bar(p, r, _value, _value + _owed, new Color(_tone.r, _tone.g, _tone.b, 0.42f));
            if (_value > 0.001f)
            {
                Bar(p, r, 0, _value, _deep);
                Bar(p, new Rect(r.x, r.y, r.width, r.height * 0.5f), 0, _value, _tone);
            }
            p.strokeColor = new Color(0.03f, 0.025f, 0.02f, 0.75f); p.lineWidth = 2;
            for (int i = 1; i < _notches; i++)
            {
                float x = r.xMin + r.width * i / _notches;
                p.BeginPath(); p.MoveTo(new Vector2(x, r.yMin)); p.LineTo(new Vector2(x, r.yMin + r.height * 0.45f)); p.Stroke();
            }
            p.strokeColor = new Color(Ui.Dim.r, Ui.Dim.g, Ui.Dim.b, 0.42f); p.lineWidth = 1.2f;
            p.BeginPath(); p.MoveTo(new Vector2(r.xMin, r.yMax + 2)); p.LineTo(new Vector2(r.xMax, r.yMax + 2)); p.Stroke();
        }

        private static void Bar(Painter2D p, Rect r, float from, float to, Color c)
        {
            float a = r.xMin + r.width * from, b = r.xMin + r.width * to;
            p.fillColor = c;
            p.BeginPath(); p.MoveTo(new Vector2(a, r.yMin)); p.LineTo(new Vector2(b, r.yMin)); p.LineTo(new Vector2(b, r.yMax)); p.LineTo(new Vector2(a, r.yMax)); p.ClosePath(); p.Fill();
        }
    }

    /// <summary>A small sign with a ring round it that empties, for the belly and the lamp.</summary>
    internal sealed class Ring : VisualElement
    {
        private readonly Drawing[] _sign;
        private float _value = -1;
        private Color _tone;
        private readonly Color _usual;

        public Ring(string icon, Color tone, float size)
        {
            _sign = Icons.Of(icon); _tone = _usual = tone;
            style.width = style.height = size; style.marginRight = 14; style.flexShrink = 0;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public void Set(float value, bool lit = true, bool warn = false, bool blessed = false)
        {
            value = Mathf.Clamp01(value);
            Color tone = warn ? Ui.Blood : blessed ? new Color(0.92f, 0.76f, 0.4f) : _usual;
            float opacity = lit ? 1 : 0.5f;
            if (style.opacity.value != opacity) style.opacity = opacity;
            if (Mathf.Abs(value - _value) < 0.004f && tone == _tone) return;
            _value = value; _tone = tone;
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            Rect r = contentRect;
            Painter2D p = context.painter2D;
            float radius = r.width * 0.5f - 3;
            p.fillColor = new Color(0.02f, 0.018f, 0.015f, 0.6f);
            p.BeginPath(); p.Arc(r.center, radius, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
            p.lineWidth = 2; p.strokeColor = new Color(Ui.Dim.r, Ui.Dim.g, Ui.Dim.b, 0.25f);
            p.BeginPath(); p.Arc(r.center, radius, Angle.Degrees(0), Angle.Degrees(360)); p.Stroke();
            if (_value > 0.004f)
            {
                p.lineWidth = 4.5f; p.strokeColor = _tone;
                p.BeginPath(); p.Arc(r.center, radius, Angle.Degrees(-90), Angle.Degrees(-90 + 360 * Mathf.Min(0.9999f, _value))); p.Stroke();
            }
            float inner = r.width * 0.52f;
            Engraver.Draw(p, _sign, new Rect(r.center.x - inner / 2, r.center.y - inner / 2, inner, inner), Ui.Bone);
        }
    }

    /// <summary>
    /// How much light is left. The most important instrument in the game: an arc from sunrise to sunrise, on which the sun
    /// travels by day and the moon by night.
    /// </summary>
    internal sealed class MoonDial : VisualElement
    {
        private float _time, _dusk = 0.555f, _night = 0.667f;

        public MoonDial() { style.width = 420; style.height = 108; pickingMode = PickingMode.Ignore; generateVisualContent += Draw; }

        public void Set(float time, float dusk, float night)
        {
            if (Mathf.Abs(time - _time) < 0.0004f && dusk == _dusk && night == _night) return;
            _time = time; _dusk = dusk; _night = night;
            MarkDirtyRepaint();
        }

        private Vector2 At(float t, float outward = 0)
        {
            float a = Mathf.PI * (1 - t);
            return new Vector2(contentRect.width / 2 + Mathf.Cos(a) * (190 + outward), 94 - Mathf.Sin(a) * (76 + outward));
        }

        private void Arc(Painter2D p, float from, float to, Color c, float width)
        {
            const int n = 28;
            p.strokeColor = c; p.lineWidth = width; p.lineCap = LineCap.Butt;
            p.BeginPath(); p.MoveTo(At(from));
            for (int i = 1; i <= n; i++) p.LineTo(At(Mathf.Lerp(from, to, (float)i / n)));
            p.Stroke();
        }

        private void Draw(MeshGenerationContext context)
        {
            Painter2D p = context.painter2D;
            Arc(p, 0, 1, new Color(0, 0, 0, 0.45f), 7);
            Arc(p, 0, _dusk, new Color(0.8f, 0.75f, 0.62f, 0.9f), 2.4f);
            Arc(p, _dusk, _night, new Color(0.82f, 0.48f, 0.24f), 2.4f);
            Arc(p, _night, 1, Ui.Night, 2.4f);
            // What has passed is only a memory.
            if (_time > 0.01f) Arc(p, 0, _time, new Color(0.04f, 0.035f, 0.03f, 0.6f), 2.6f);
            p.lineWidth = 1.6f; p.strokeColor = Ui.Dim;
            foreach (float t in new[] { 0.001f, _dusk, _night, 0.999f }) { p.BeginPath(); p.MoveTo(At(t, -6)); p.LineTo(At(t, 7)); p.Stroke(); }

            Vector2 c = At(_time);
            bool night = _time >= _night;
            p.fillColor = Ui.Ink; p.BeginPath(); p.Arc(c, 15, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
            p.fillColor = night ? new Color(0.78f, 0.84f, 0.92f) : _time >= _dusk ? Ui.Ember : new Color(0.95f, 0.88f, 0.72f);
            p.BeginPath(); p.Arc(c, 10.5f, Angle.Degrees(0), Angle.Degrees(360)); p.Fill();
            if (night) { p.fillColor = Ui.Ink; p.BeginPath(); p.Arc(c + new Vector2(5, -3), 9, Angle.Degrees(0), Angle.Degrees(360)); p.Fill(); return; }
            p.strokeColor = p.fillColor; p.lineWidth = 1.8f;
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4;
                var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                p.BeginPath(); p.MoveTo(c + d * 14); p.LineTo(c + d * 19); p.Stroke();
            }
        }
    }

    /// <summary>A shade that is dark at the left and clear at the right, behind the words of the title.</summary>
    internal sealed class SideShade : VisualElement
    {
        public SideShade() { pickingMode = PickingMode.Ignore; generateVisualContent += Draw; }

        private void Draw(MeshGenerationContext context)
        {
            const int n = 12;
            Rect r = contentRect;
            MeshWriteData mesh = context.Allocate((n + 1) * 2, n * 6);
            for (int i = 0; i <= n; i++)
            {
                float t = (float)i / n, a = 0.93f * (1 - t * t * (3 - 2 * t));
                var tint = new Color(0.023f, 0.02f, 0.019f, a);
                mesh.SetNextVertex(new Vertex { position = new Vector3(r.xMin + r.width * t, r.yMin, Vertex.nearZ), tint = tint });
                mesh.SetNextVertex(new Vertex { position = new Vector3(r.xMin + r.width * t, r.yMax, Vertex.nearZ), tint = tint });
            }
            for (int i = 0; i < n; i++)
            {
                ushort a = (ushort)(i * 2);
                mesh.SetNextIndex(a); mesh.SetNextIndex((ushort)(a + 2)); mesh.SetNextIndex((ushort)(a + 1));
                mesh.SetNextIndex((ushort)(a + 2)); mesh.SetNextIndex((ushort)(a + 3)); mesh.SetNextIndex((ushort)(a + 1));
            }
        }
    }
}
