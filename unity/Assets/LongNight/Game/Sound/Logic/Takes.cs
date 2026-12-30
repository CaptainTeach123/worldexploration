#nullable enable
using System;

namespace LongNight.Sound
{
    /// <summary>
    /// Chooses among the takes of a cue. Every take comes before any comes again, in a new order each time, and never
    /// the same one twice in a row.
    /// </summary>
    public sealed class Takes
    {
        private readonly int[] _order;
        private readonly Random _random;
        private int _next, _last = -1;

        public Takes(int count, Random random)
        {
            if (count < 1) throw new ArgumentOutOfRangeException(nameof(count));
            _random = random;
            _order = new int[count];
            for (int i = 0; i < count; i++) _order[i] = i;
            _next = count;
        }

        public int Next()
        {
            if (_next >= _order.Length) Shuffle();
            return _last = _order[_next++];
        }

        private void Shuffle()
        {
            for (int i = _order.Length - 1; i > 0; i--) Swap(i, _random.Next(i + 1));
            if (_order.Length > 1 && _order[0] == _last) Swap(0, 1 + _random.Next(_order.Length - 1));
            _next = 0;
        }

        private void Swap(int a, int b) { int t = _order[a]; _order[a] = _order[b]; _order[b] = t; }
    }
}
