#nullable enable
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;

namespace LongNight.Rules
{
    /// <summary>
    /// Named sizes of a placed object, such as the width of a house. Kinds are open-ended, because the studio can
    /// add objects, so these are names rather than fields.
    /// </summary>
    public sealed class Sizes : IEnumerable<KeyValuePair<string, double>>
    {
        internal static readonly Sizes None = new Sizes();
        private readonly Dictionary<string, double> _values = new Dictionary<string, double>();

        public double this[string name] { get => _values[name]; set => _values[name] = value; }

        public double Get(string name, double fallback) => _values.TryGetValue(name, out double v) ? v : fallback;
        public bool Has(string name) => _values.ContainsKey(name);
        public int Count => _values.Count;

        public void Add(string name, double value) => _values.Add(name, value);
        public IEnumerator<KeyValuePair<string, double>> GetEnumerator() => _values.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>A placed object. The client turns its kind into something to look at, and the rules turn it into solids.</summary>
    public sealed class Placement
    {
        public Placement(string kind, double x, double y, double z, double yaw = 0, double scale = 1, int seed = 0, Sizes? sizes = null, string? tag = null)
        {
            Kind = kind; X = x; Y = y; Z = z; Yaw = yaw; Scale = scale; Seed = seed; Sizes = sizes ?? Sizes.None; Tag = tag;
        }

        public string Kind { get; }
        public double X { get; }
        public double Y { get; }
        public double Z { get; }
        public double Yaw { get; }
        public double Scale { get; }
        public int Seed { get; }
        public Sizes Sizes { get; }
        /// <summary>A label, such as the sign on a building.</summary>
        public string? Tag { get; }

        /// <summary>Names a placement in a scene file: its kind and its position to 10 cm.</summary>
        public string Id => $"{Kind}@{Tenths(X)},{Tenths(Z)}";

        /// <summary>One decimal place, built from whole numbers because .NET versions disagree about "-0.0".</summary>
        private static string Tenths(double v)
        {
            long tenths = (long)Math.Floor(Math.Abs(v) * 10 + 0.5);
            return string.Format(CultureInfo.InvariantCulture, "{0}{1}.{2}", v < 0 ? "-" : "", tenths / 10, tenths % 10);
        }
    }
}
