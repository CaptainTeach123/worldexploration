#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>Seeded random numbers (mulberry32). The same seed gives the same sequence as the browser version.</summary>
    public sealed class Rng
    {
        private uint _state;

        public Rng(uint seed) => _state = seed;

        /// <summary>The whole state. It advances by a fixed amount for each number drawn.</summary>
        internal uint State => _state;

        /// <summary>The next number, from 0 up to but not including 1.</summary>
        public double Next()
        {
            unchecked
            {
                _state += 0x6d2b79f5u;
                uint a = _state;
                uint t = (a ^ (a >> 15)) * (1u | a);
                t = (t + (t ^ (t >> 7)) * (61u | t)) ^ t;
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }

        public double Range(double a, double b) => a + (b - a) * Next();

        /// <summary>A whole number from 0 up to but not including <paramref name="count"/>.</summary>
        public int Index(int count) => (int)Math.Floor(Next() * count);

        public T Pick<T>(IReadOnlyList<T> items) => items[Index(items.Count)];
    }
}
