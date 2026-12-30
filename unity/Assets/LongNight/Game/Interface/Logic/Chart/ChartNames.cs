#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Interface
{
    /// <summary>Says which names on the map have room. One that would lie across another is left out until the map is enlarged.</summary>
    public sealed class ChartNames
    {
        private readonly List<(double Left, double Top, double Right, double Bottom)> _taken = new List<(double, double, double, double)>();

        public void Clear() => _taken.Clear();

        /// <summary>Those that matter most must ask first.</summary>
        /// <param name="middle">Of the words, in points. Only the distance to the others matters.</param>
        public bool TryPut(double middle, double top, double width, double height)
        {
            // Lines are higher than their letters, so names may come close from above and below.
            double left = middle - width / 2 - 5, right = middle + width / 2 + 5, over = top + height * 0.12, under = top + height * 0.88;
            foreach ((double l, double t, double r, double b) in _taken) if (left < r && right > l && over < b && under > t) return false;
            _taken.Add((left, over, right, under));
            return true;
        }

        /// <summary>The same for words that run aslant: they take the room of a row of small pieces, and not of the whole square around them.</summary>
        /// <param name="degrees">Clockwise from level.</param>
        public bool TryPutAslant(double middle, double level, double width, double height, double degrees)
        {
            double c = Math.Cos(degrees * Math.PI / 180), s = Math.Sin(degrees * Math.PI / 180), half = height * 0.45;
            int pieces = Math.Max(1, (int)Math.Ceiling(width / height));
            double step = width / pieces;
            for (int i = 0; i < pieces; i++)
            {
                double along = (i + 0.5) * step - width / 2, x = middle + along * c, y = level + along * s;
                foreach ((double l, double t, double r, double b) in _taken) if (x - half < r && x + half > l && y - half < b && y + half > t) return false;
            }
            for (int i = 0; i < pieces; i++) { double along = (i + 0.5) * step - width / 2, x = middle + along * c, y = level + along * s; _taken.Add((x - half, y - half, x + half, y + half)); }
            return true;
        }
    }
}
