#nullable enable
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace LongNight.Interface
{
    /// <summary>Shows one of <see cref="Icons"/>, drawn sharp at any size.</summary>
    internal sealed class Icon : VisualElement
    {
        private Drawing[] _drawing;
        private string _name;
        private Color _tone = Ui.Bone;

        public Icon(string name, float size)
        {
            _name = name; _drawing = Icons.Of(name);
            style.width = style.height = size;
            style.flexShrink = 0;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
        }

        public string Name { get => _name; set { if (_name == value) return; _name = value; _drawing = Icons.Of(value); MarkDirtyRepaint(); } }
        public Color Tone { get => _tone; set { if (_tone == value) return; _tone = value; MarkDirtyRepaint(); } }

        private void Draw(MeshGenerationContext context) => Engraver.Draw(context.painter2D, _drawing, contentRect, _tone);
    }

    internal static class Engraver
    {
        public static void Draw(Painter2D p, Drawing[] drawing, Rect into, Color tone)
        {
            float k = Mathf.Min(into.width, into.height) / Drawing.Sheet;
            if (k <= 0) return;
            Vector2 o = into.min + new Vector2(into.width - k * Drawing.Sheet, into.height - k * Drawing.Sheet) * 0.5f;
            p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round;
            foreach (Drawing d in drawing)
            {
                p.BeginPath();
                IReadOnlyList<Stroke> strokes = d.Strokes;
                for (int i = 0; i < strokes.Count; i++)
                {
                    Stroke s = strokes[i];
                    var to = new Vector2(o.x + s.X * k, o.y + s.Y * k);
                    switch (s.Kind)
                    {
                        case StrokeKind.Move: p.MoveTo(to); break;
                        case StrokeKind.Line: p.LineTo(to); break;
                        case StrokeKind.Curve: p.BezierCurveTo(new Vector2(o.x + s.AX * k, o.y + s.AY * k), new Vector2(o.x + s.BX * k, o.y + s.BY * k), to); break;
                        default: p.ClosePath(); break;
                    }
                }
                if (d.Filled) { p.fillColor = tone; p.Fill(); }
                else { p.strokeColor = tone; p.lineWidth = d.Weight * k; p.Stroke(); }
            }
        }
    }

    /// <summary>A thin line that swells to a lozenge in the middle, as on the title page of an old book.</summary>
    internal sealed class Rule : VisualElement
    {
        private readonly bool _centred;
        public Rule(bool centred = false) { _centred = centred; style.height = 22; style.alignSelf = Align.Stretch; pickingMode = PickingMode.Ignore; generateVisualContent += Draw; }

        private void Draw(MeshGenerationContext context)
        {
            Rect r = contentRect;
            Painter2D p = context.painter2D;
            float y = r.center.y, x = _centred ? r.center.x : r.xMin + 90;
            p.strokeColor = new Color(Ui.Dim.r, Ui.Dim.g, Ui.Dim.b, 0.5f); p.lineWidth = 1.4f;
            p.BeginPath(); p.MoveTo(new Vector2(r.xMin, y)); p.LineTo(new Vector2(x - 14, y)); p.Stroke();
            p.BeginPath(); p.MoveTo(new Vector2(x + 14, y)); p.LineTo(new Vector2(r.xMax, y)); p.Stroke();
            p.fillColor = Ui.Ember;
            p.BeginPath(); p.MoveTo(new Vector2(x - 8, y)); p.LineTo(new Vector2(x, y - 5)); p.LineTo(new Vector2(x + 8, y)); p.LineTo(new Vector2(x, y + 5)); p.ClosePath(); p.Fill();
        }
    }
}
