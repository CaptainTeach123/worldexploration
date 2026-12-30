#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// Counts of each item carried. Items are listed in the order in which they were first picked up, which is the
    /// order shown to the player. Listing with foreach does not allocate.
    /// </summary>
    public sealed class Inventory : IEnumerable<KeyValuePair<ItemId, int>>
    {
        private readonly int[] _counts = new int[Items.Count];
        private readonly List<ItemId> _order = new List<ItemId>();

        public Inventory() { }

        public Inventory(Inventory other)
        {
            Array.Copy(other._counts, _counts, _counts.Length);
            _order.AddRange(other._order);
        }

        /// <summary>Goes up with every change, so that a copy can be kept until it is out of date.</summary>
        internal int Version { get; private set; }

        public int this[ItemId item]
        {
            get => _counts[(int)item];
            internal set
            {
                _counts[(int)item] = value;
                Version++;
                if (!_order.Contains(item)) _order.Add(item);
            }
        }

        /// <summary>Lets an inventory be written as a list of pairs.</summary>
        internal void Add(ItemId item, int count) => this[item] = count;

        /// <summary>Removes some, or nothing at all when there are not enough.</summary>
        internal bool TryTake(ItemId item, int count)
        {
            int have = this[item];
            if (have < count) return false;
            this[item] = have - count;
            return true;
        }

        /// <summary>True when this holds everything on the list.</summary>
        public bool Covers(Inventory needs)
        {
            foreach (KeyValuePair<ItemId, int> need in needs) if (this[need.Key] < need.Value) return false;
            return true;
        }

        public Enumerator GetEnumerator() => new Enumerator(this);
        IEnumerator<KeyValuePair<ItemId, int>> IEnumerable<KeyValuePair<ItemId, int>>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public struct Enumerator : IEnumerator<KeyValuePair<ItemId, int>>
        {
            private readonly Inventory _inventory;
            private int _index;

            internal Enumerator(Inventory inventory) { _inventory = inventory; _index = -1; }

            public KeyValuePair<ItemId, int> Current
            {
                get { ItemId item = _inventory._order[_index]; return new KeyValuePair<ItemId, int>(item, _inventory[item]); }
            }
            object IEnumerator.Current => Current;
            public bool MoveNext() => ++_index < _inventory._order.Count;
            public void Reset() => _index = -1;
            public void Dispose() { }
        }
    }
}
