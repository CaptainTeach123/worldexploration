#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;

namespace LongNight.Interface
{
    public enum StrokeKind { Move, Line, Curve, Close }

    /// <summary>One step of a drawn line.</summary>
    public readonly struct Stroke
    {
        public readonly StrokeKind Kind;
        public readonly float X, Y, AX, AY, BX, BY;
        public Stroke(StrokeKind kind, float x = 0, float y = 0, float ax = 0, float ay = 0, float bx = 0, float by = 0) { Kind = kind; X = x; Y = y; AX = ax; AY = ay; BX = bx; BY = by; }
    }

    /// <summary>A shape on a sheet of 48 by 48, drawn as an engraver would: filled in one tone, or cut as lines.</summary>
    public sealed class Drawing
    {
        public const float Sheet = 48;

        public Drawing(IReadOnlyList<Stroke> strokes, bool filled, float weight) { Strokes = strokes; Filled = filled; Weight = weight; }

        public IReadOnlyList<Stroke> Strokes { get; }
        public bool Filled { get; }
        /// <summary>Width of the line when it is not filled.</summary>
        public float Weight { get; }

        /// <summary>
        /// Reads drawings written with the letters of SVG paths: M L H V C Q A-free, and Z, all absolute. Shapes are parted by
        /// a semicolon. One that begins with ! is filled, and one that begins with a number has lines of that width.
        /// </summary>
        public static Drawing[] Parse(string text)
        {
            string[] parts = text.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
            var all = new Drawing[parts.Length];
            for (int i = 0; i < parts.Length; i++) all[i] = One(parts[i].Trim());
            return all;
        }

        private static Drawing One(string text)
        {
            bool filled = text[0] == '!';
            float weight = 1.6f;
            int at = filled ? 1 : 0;
            if (!filled && !char.IsLetter(text[0])) { int end = text.IndexOf(' '); weight = Number(text.Substring(0, end)); at = end; }
            var strokes = new List<Stroke>();
            var numbers = new List<float>();
            char order = ' ';
            float x = 0, y = 0;
            void Finish()
            {
                switch (order)
                {
                    case ' ': return;
                    case 'M': for (int i = 0; i + 1 < numbers.Count; i += 2) strokes.Add(new Stroke(i == 0 ? StrokeKind.Move : StrokeKind.Line, x = numbers[i], y = numbers[i + 1])); break;
                    case 'L': for (int i = 0; i + 1 < numbers.Count; i += 2) strokes.Add(new Stroke(StrokeKind.Line, x = numbers[i], y = numbers[i + 1])); break;
                    case 'H': foreach (float n in numbers) strokes.Add(new Stroke(StrokeKind.Line, x = n, y)); break;
                    case 'V': foreach (float n in numbers) strokes.Add(new Stroke(StrokeKind.Line, x, y = n)); break;
                    case 'C': for (int i = 0; i + 5 < numbers.Count; i += 6) strokes.Add(new Stroke(StrokeKind.Curve, x = numbers[i + 4], y = numbers[i + 5], numbers[i], numbers[i + 1], numbers[i + 2], numbers[i + 3])); break;
                    case 'Q':
                        for (int i = 0; i + 3 < numbers.Count; i += 4)
                        {
                            float qx = numbers[i], qy = numbers[i + 1], ex = numbers[i + 2], ey = numbers[i + 3];
                            strokes.Add(new Stroke(StrokeKind.Curve, ex, ey, x + (qx - x) * 2 / 3, y + (qy - y) * 2 / 3, ex + (qx - ex) * 2 / 3, ey + (qy - ey) * 2 / 3));
                            x = ex; y = ey;
                        }
                        break;
                    case 'Z': strokes.Add(new Stroke(StrokeKind.Close)); break;
                    default: throw new FormatException($"A drawing uses the unknown letter {order}.");
                }
                numbers.Clear();
            }
            int start = -1;
            for (int i = at; i <= text.Length; i++)
            {
                char c = i < text.Length ? text[i] : ' ';
                if (char.IsLetter(c) || c == ' ' || c == ',') { if (start >= 0) { numbers.Add(Number(text.Substring(start, i - start))); start = -1; } if (char.IsLetter(c)) { Finish(); order = c; } }
                else if (start < 0) start = i;
            }
            Finish();
            return new Drawing(strokes, filled, weight);
        }

        private static float Number(string text) => float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
    }
}
