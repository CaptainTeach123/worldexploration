#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>One yes or no for each of a number of things, such as which lamps burn.</summary>
    public sealed class Marks
    {
        private readonly byte[] _nibbles;

        public Marks(int count) { Count = count; _nibbles = new byte[(count + 3) / 4]; }

        public int Count { get; }
        /// <summary>False for a number that is out of range, so that a client with another map comes to no harm.</summary>
        public bool this[int i] => i >= 0 && i < Count && (_nibbles[i >> 2] >> (i & 3) & 1) != 0;

        /// <summary>True when this changed something.</summary>
        internal bool Set(int i, bool on)
        {
            if (i < 0 || i >= Count || this[i] == on) return false;
            _nibbles[i >> 2] ^= (byte)(1 << (i & 3));
            return true;
        }

        /// <summary>The first thirty-two as bits of a number.</summary>
        internal int ToBits() { int bits = 0; for (int i = 0; i < Math.Min(32, Count); i++) if (this[i]) bits |= 1 << i; return bits; }
        internal void Clear() => Array.Clear(_nibbles, 0, _nibbles.Length);
        internal Marks Copy() { var m = new Marks(Count); Array.Copy(_nibbles, m._nibbles, _nibbles.Length); return m; }

        /// <summary>Four to a letter, the first four first.</summary>
        internal string ToText()
        {
            var c = new char[_nibbles.Length];
            for (int i = 0; i < c.Length; i++) c[i] = "0123456789abcdef"[_nibbles[i]];
            return new string(c);
        }

        internal static Marks FromText(string text)
        {
            var m = new Marks(text.Length * 4);
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                m._nibbles[i] = (byte)(c >= '0' && c <= '9' ? c - '0' : c >= 'a' && c <= 'f' ? c - 'a' + 10 : 0);
            }
            return m;
        }
    }

    /// <summary>
    /// How the town stands at this moment. Lamps, houses and stalls are numbered as in <see cref="TownPlan"/>, which
    /// every client can make from its own map. Sent whole, and only when something in it has changed.
    /// </summary>
    public sealed class TownState
    {
        internal TownState(int lamps, int houses, int stalls, int shops) : this(new Marks(lamps), new Marks(houses), new Marks(houses), new Marks(houses), new Marks(houses), new Marks(stalls), new Marks(shops)) { }

        internal TownState(Marks lamps, Marks doors, Marks shutters, Marks windows, Marks smoke, Marks stalls, Marks shops)
        {
            Lamps = lamps; Doors = doors; Shutters = shutters; Windows = windows; Smoke = smoke; Stalls = stalls; Shops = shops;
        }

        /// <summary>Street lamps that burn. A lamp that nobody could reach stays dark.</summary>
        public Marks Lamps { get; }
        /// <summary>House doors that stand open.</summary>
        public Marks Doors { get; }
        /// <summary>Houses whose shutters are open.</summary>
        public Marks Shutters { get; }
        /// <summary>Houses with light behind the panes.</summary>
        public Marks Windows { get; }
        /// <summary>Houses with a fire in the hearth.</summary>
        public Marks Smoke { get; }
        /// <summary>Market stalls with their goods laid out.</summary>
        public Marks Stalls { get; }
        /// <summary>Shops that are open, by <see cref="ShopId"/>.</summary>
        public Marks Shops { get; }

        internal TownState Copy() => new TownState(Lamps.Copy(), Doors.Copy(), Shutters.Copy(), Windows.Copy(), Smoke.Copy(), Stalls.Copy(), Shops.Copy());
    }
}
