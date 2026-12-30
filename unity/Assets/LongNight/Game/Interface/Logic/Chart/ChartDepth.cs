#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;

namespace LongNight.Interface
{
    /// <summary>
    /// How far the dark reaches: four tones of ink over the land, darker outwards, a broken line where one ends, and the
    /// names along the lines. Everybody has heard of it, so it is shown where the land itself is still blank. It is made of
    /// a few triangles and not painted into the pieces, which would then all have to exist from the beginning.
    /// </summary>
    public static class ChartDepth
    {
        /// <summary>A corner of a triangle, and how strongly the ink lies there, from 0 to 1.</summary>
        public readonly struct Corner
        {
            public readonly double X, Z;
            public readonly float Strength;
            public Corner(double x, double z, float strength) { X = x; Z = z; Strength = strength; }
        }

        /// <summary>One name. It stands on the outer side of the line where its step begins.</summary>
        public readonly struct Title
        {
            public readonly int Step;
            public readonly bool IsByAbbey;
            public Title(int step, bool isByAbbey) { Step = step; IsByAbbey = isByAbbey; }
            public string Text => Depth.NameOf(Step);
        }

        /// <summary>How dark each step lies on the sheet.</summary>
        public static readonly float[] Tones = { 0, 0.07f, 0.16f, 0.27f, 0.40f };
        private const float Line = 0.62f;
        /// <summary>Straight pieces in a circle, of which every third is left out of the line. Metres over which one tone runs into the next.</summary>
        private const int Pieces = 240;
        private const double Soft = 12;
        /// <summary>The dark goes on beyond the edge of the sheet, however small it is drawn.</summary>
        private const double West = -5600, East = 5600, North = -9800, South = 5000;
        /// <summary>Names stand beside the road: so many points, at least so many metres, and at most this share of the radius.</summary>
        private const double AsidePoints = 230, AsideLeast = 190, AsideShare = 0.62;
        /// <summary>First to the east, then to the west, and then further away.</summary>
        private static readonly double[] Sides = { 1, -1, 1.45, -1.45 };
        /// <summary>How many places there are for a name, if the first is taken.</summary>
        public static int Tries => Sides.Length;

        /// <summary>The first name keeps clear of walls and towers, by so many metres.</summary>
        private const double WallRoom = 8;

        /// <summary>Between the city and the abbey, where neither is nearer.</summary>
        private static readonly double Midway = (Depth.Abbey.Z + Depth.AbbeyRadius - Depth.CityRadius) / 2;

        /// <summary>The four steps, once by the city and once by the abbey.</summary>
        public static IEnumerable<Title> Titles() { for (int i = 1; i <= Depth.Deepest; i++) { yield return new Title(i, false); yield return new Title(i, true); } }

        private static double RadiusOf(int border, bool byAbbey) => border == 0 ? byAbbey ? Depth.AbbeyRadius : Depth.CityRadius : byAbbey ? Depth.Borders[border - 1].AbbeyRadius : Depth.Borders[border - 1].CityRadius;

        /// <summary>Adds the triangles. Each lies clockwise as it is seen with north up.</summary>
        /// <param name="scale">Points of the interface for each metre, for the width of the lines.</param>
        public static void Lay(double scale, List<Corner> corners, List<ushort> order)
        {
            corners.Clear(); order.Clear();
            foreach (bool byAbbey in new[] { false, true })
            {
                GroundPoint middle = byAbbey ? Depth.Abbey : Depth.City;
                Wash(middle, byAbbey, corners, order);
                for (int i = 1; i <= Depth.Borders.Count; i++) Stroke(middle, RadiusOf(i, byAbbey), scale, corners, order);
            }
        }

        private static void Wash(GroundPoint middle, bool byAbbey, List<Corner> corners, List<ushort> order)
        {
            int rows = 2 * Depth.Deepest + 1, first = corners.Count;
            for (int i = 0; i <= Pieces; i++)
            {
                double a = i * GameMath.Tau / Pieces, s = Math.Sin(a), c = Math.Cos(a);
                for (int border = 0; border < Depth.Deepest; border++)
                {
                    double r = RadiusOf(border, byAbbey);
                    Add(border == 0 ? r : r - Soft, Tones[border]); Add(r + Soft, Tones[border + 1]);
                }
                // Out to the edge of everything, and on the other side as far as the ground of the other one.
                double out_ = Math.Min(s > 0 ? (East - middle.X) / s : s < 0 ? (West - middle.X) / s : double.MaxValue, c > 0 ? ((byAbbey ? Midway : South) - middle.Z) / c : c < 0 ? ((byAbbey ? North : Midway) - middle.Z) / c : double.MaxValue);
                Add(out_, Tones[Depth.Deepest]);
                void Add(double r, float strength) => corners.Add(new Corner(middle.X + s * r, middle.Z + c * r, strength));
            }
            for (int i = 0; i < Pieces; i++) for (int k = 0; k < rows - 1; k++) Square(first + i * rows + k, rows, order);
        }

        /// <summary>A broken line whose edges are soft, drawn by a hand that is not quite steady.</summary>
        private static void Stroke(GroundPoint middle, double radius, double scale, List<Corner> corners, List<ushort> order)
        {
            double point = 1 / scale;
            for (int i = 0; i < Pieces; i++)
            {
                if (i % 3 == 2) continue;
                int first = corners.Count;
                for (int k = 0; k < 2; k++)
                {
                    double a = (i + k) * GameMath.Tau / Pieces, s = Math.Sin(a), c = Math.Cos(a), r = radius + (Noise.Value((i + k) * 0.7, radius, 401) - 0.5) * 3 * point;
                    foreach ((double off, float strength) in Edge) corners.Add(new Corner(middle.X + s * (r + off * point), middle.Z + c * (r + off * point), strength));
                }
                for (int k = 0; k < Edge.Length - 1; k++) Square(first + k, Edge.Length, order);
            }
        }
        private static readonly (double Off, float Strength)[] Edge = { (-2, 0), (-0.9, Line), (0.9, Line), (2, 0) };

        /// <summary>Between two neighbours on one spoke and the same two on the next.</summary>
        private static void Square(int at, int rows, List<ushort> order)
        {
            ushort a = (ushort)at, b = (ushort)(at + 1), c = (ushort)(at + rows), d = (ushort)(at + rows + 1);
            order.Add(a); order.Add(c); order.Add(b); order.Add(b); order.Add(c); order.Add(d);
        }

        /// <summary>Where the middle of a name lies at this size of the map, and how far it is turned to run along its line without standing on its head.</summary>
        public static GroundPoint PlaceOf(Title t, int attempt, double scale, double turn, out double degrees)
        {
            GroundPoint middle = t.IsByAbbey ? Depth.Abbey : Depth.City;
            double from = RadiusOf(t.Step - 1, t.IsByAbbey), room = t.Step < Depth.Deepest ? RadiusOf(t.Step, t.IsByAbbey) - from : double.MaxValue;
            // As far from the line as a line of writing is high, but never beyond the middle of its own step.
            double r = from + (t.Step == 1 ? WallRoom : 0) + Math.Min(room / 2, 25 / scale), east = Math.Min(Math.Max(AsideLeast, AsidePoints / scale), from * AsideShare) * Sides[attempt], a = Math.Asin(east / r);
            degrees = (a * 180 / Math.PI * (t.IsByAbbey ? -1 : 1) + turn) % 180;
            if (degrees > 90) degrees -= 180; else if (degrees <= -90) degrees += 180;
            return new GroundPoint(middle.X + east, middle.Z + (t.IsByAbbey ? 1 : -1) * Math.Cos(a) * r);
        }
    }
}
