#nullable enable
using System;

namespace LongNight.Motion
{
    /// <summary>
    /// Names the motion that plays. Whenever any part of it changes, the gap between the old motion and the new one
    /// has to be eased. It is a value, so comparing two of them every frame leaves no garbage.
    /// </summary>
    public readonly struct MotionKey : IEquatable<MotionKey>
    {
        public readonly string Name, Legs, Hands;
        /// <summary>Tells one blow from the next of the same name.</summary>
        public readonly int Count;
        /// <summary>0 ahead, 1 across, 2 backwards.</summary>
        public readonly int Way;
        public MotionKey(string name, int count = 0, int way = 0, string legs = "", string hands = "") { Name = name; Count = count; Way = way; Legs = legs; Hands = hands; }

        public bool IsNone => Name == null;
        public bool Equals(MotionKey k) => Count == k.Count && Way == k.Way && Name == k.Name && Legs == k.Legs && Hands == k.Hands;
        public override bool Equals(object? o) => o is MotionKey k && Equals(k);
        public override int GetHashCode() => HashCode.Combine(Name, Legs, Hands, Count, Way);
        public override string ToString() => $"{Name} {Count} {Way} {Legs} {Hands}";
    }
}
