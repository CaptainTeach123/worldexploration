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
    }
}
