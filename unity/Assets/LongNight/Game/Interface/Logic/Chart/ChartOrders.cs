#nullable enable
using System.Collections.Generic;
using LongNight.Session;

namespace LongNight.Interface
{
    /// <summary>
    /// Which pieces of the map still have to be painted. For each piece of the country it remembers how much of it was known
    /// when it was painted last, so that it is painted again for what a companion finds, however far away the player is.
    /// </summary>
    public sealed class ChartOrders
    {
        private readonly Discovery _known;
        private readonly List<ChartTile> _wanted = new List<ChartTile>(ChartTile.City()), _country = new List<ChartTile>(ChartTile.Country());
        private readonly int[] _painted;
        private int _seen;

        public ChartOrders(Discovery known)
        {
            _known = known; _painted = new int[_country.Count];
            Look();
        }

        public int Count => _wanted.Count;

        private static int CountOf(Discovery known, ChartTile t) => known.Count(t.West, t.North, t.West + t.Side, t.North + t.Side);

        private void Look()
        {
            _seen = _known.Version;
            for (int i = 0; i < _country.Count; i++) if (CountOf(_known, _country[i]) != _painted[i] && !_wanted.Contains(_country[i])) _wanted.Add(_country[i]);
        }

        /// <summary>The nearest piece to a place that has to be painted, with what is known at this moment.</summary>
        public bool TryTake(double x, double z, out ChartTile tile, out Discovery known)
        {
            if (_known.Version != _seen) Look();
            tile = default; known = _known;
            if (_wanted.Count == 0) return false;
            int best = 0;
            double least = double.PositiveInfinity;
            for (int i = 0; i < _wanted.Count; i++)
            {
                ChartTile t = _wanted[i];
                double dx = t.West + t.Side / 2 - x, dz = t.North + t.Side / 2 - z, d = dx * dx + dz * dz;
                if (d < least) { least = d; best = i; }
            }
            tile = _wanted[best];
            _wanted.RemoveAt(best);
            known = _known.Copy();
            int at = tile.IsCity ? -1 : _country.IndexOf(tile);
            if (at >= 0) _painted[at] = CountOf(known, tile);
            return true;
        }
    }
}
