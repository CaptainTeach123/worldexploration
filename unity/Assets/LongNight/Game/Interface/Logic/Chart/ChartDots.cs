#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;
using LongNight.Session;

namespace LongNight.Interface
{
    /// <summary>
    /// The dots of the way that lie under the window, with some ground around it, so that they need not be laid again at
    /// every push of the sheet.
    /// </summary>
    public sealed class ChartDots
    {
        /// <summary>Points of the interface between two dots.</summary>
        public const double Gap = 13;
        /// <summary>A mesh of the interface holds no more. The nearest to the player come first.</summary>
        public const int Most = 1500;
        /// <summary>How much further than the window they are laid, and how far it may be pushed until they are laid again.</summary>
        private const double Spare = 1.5, Slack = 0.4;

        private readonly List<(GroundPoint At, int Number)> _all = new List<(GroundPoint, int)>();
        private double _x, _z, _left, _scale = -1, _reach;

        /// <summary>The number of a dot is counted from the goal and stays the same.</summary>
        public IReadOnlyList<(GroundPoint At, int Number)> All => _all;
        /// <summary>The scale for which they were laid.</summary>
        public double Scale => _scale;

        /// <summary>Metres from the middle of a window to its corner, or to its rim.</summary>
        public static double ReachOf(double width, double height, double scale, bool isRound) => (isRound ? width / 2 : Math.Sqrt(width * width + height * height) / 2) / scale;

        public bool AreStale(in ChartLens lens, double reach, double left) =>
            Math.Abs(left - _left) >= Gap / lens.Scale || Math.Abs(lens.Scale / _scale - 1) >= 0.12 || reach > _reach * 1.12 || GameMath.Distance(lens.X, lens.Z, _x, _z) > _reach * Slack;

        public void Lay(Route route, Discovery known, in ChartLens lens, double reach)
        {
            _all.Clear();
            _x = lens.X; _z = lens.Z; _scale = lens.Scale; _reach = reach; _left = route.Left;
            double gap = Gap / _scale, next = Math.Max(90, gap * 2);
            // Counted from the goal, so that the dots lie still while the player walks along them.
            for (int i = (int)Math.Floor(Math.Max(0, route.Left - gap * 0.9) / gap); i >= 1 && _all.Count < Most; i--)
            {
                GroundPoint p = route.At(i * gap);
                if (GameMath.Distance(p.X, p.Z, _x, _z) > reach * Spare) continue;
                // Where nobody has been, only the next stretch is shown. The course of the road is one of the secrets of the wood.
                if (route.Left - i * gap < next || known.Knows(p.X, p.Z)) _all.Add((p, i));
            }
        }
    }
}
