#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>A square of the map. Trees, solids and ground for physics are made one chunk at a time.</summary>
    public readonly struct Chunk : IEquatable<Chunk>
    {
        /// <summary>Side of a chunk in metres.</summary>
        public const int Size = 64;

        public readonly int X, Z;

        public Chunk(int x, int z) { X = x; Z = z; }

        public static Chunk At(double x, double z) => new Chunk((int)Math.Floor(x / Size), (int)Math.Floor(z / Size));

        public bool Equals(Chunk other) => X == other.X && Z == other.Z;
        public override bool Equals(object? obj) => obj is Chunk other && Equals(other);
        public override int GetHashCode() => unchecked(X * 73856093 ^ Z * 19349663);
        public override string ToString() => $"{X},{Z}";
    }

    /// <summary>Remembers the most recent results of a pure function, and forgets the oldest when it is full.</summary>
    internal sealed class BoundedCache<TKey, TValue> where TKey : struct, IEquatable<TKey> where TValue : class
    {
        private readonly System.Collections.Generic.Dictionary<TKey, TValue> _values = new System.Collections.Generic.Dictionary<TKey, TValue>();
        private readonly System.Collections.Generic.Queue<TKey> _age = new System.Collections.Generic.Queue<TKey>();
        private readonly int _capacity;

        public BoundedCache(int capacity) => _capacity = capacity;

        public bool TryGet(TKey key, out TValue? value) => _values.TryGetValue(key, out value);

        public void Add(TKey key, TValue value)
        {
            _values.Add(key, value);
            _age.Enqueue(key);
            if (_age.Count > _capacity) _values.Remove(_age.Dequeue());
        }

        public void Clear() { _values.Clear(); _age.Clear(); }
    }
}
