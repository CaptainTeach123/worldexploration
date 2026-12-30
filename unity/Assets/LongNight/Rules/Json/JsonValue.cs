#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    public enum JsonKind { Null, True, False, Number, String, Array, Object }

    /// <summary>
    /// A value read from JSON. Asking for the wrong kind of thing gives nothing rather than an exception, because
    /// the text may come from anyone.
    /// </summary>
    public sealed class JsonValue
    {
        private static readonly IReadOnlyList<JsonValue> NoItems = Array.Empty<JsonValue>();
        private static readonly IReadOnlyDictionary<string, JsonValue> NoFields = new Dictionary<string, JsonValue>();
        // These use the two above, so they must come after them.
        internal static readonly JsonValue Null = new JsonValue(JsonKind.Null), True = new JsonValue(JsonKind.True), False = new JsonValue(JsonKind.False);

        private readonly double _number;
        private readonly string? _text;

        private JsonValue(JsonKind kind, double number = 0, string? text = null, IReadOnlyList<JsonValue>? items = null, IReadOnlyDictionary<string, JsonValue>? fields = null)
        {
            Kind = kind; _number = number; _text = text; Items = items ?? NoItems; Fields = fields ?? NoFields;
        }

        internal JsonValue(double number) : this(JsonKind.Number, number) { }
        internal JsonValue(string text) : this(JsonKind.String, text: text) { }
        internal JsonValue(List<JsonValue> items) : this(JsonKind.Array, items: items) { }
        internal JsonValue(Dictionary<string, JsonValue> fields) : this(JsonKind.Object, fields: fields) { }

        public JsonKind Kind { get; }
        /// <summary>Empty unless this is an array.</summary>
        public IReadOnlyList<JsonValue> Items { get; }
        /// <summary>Empty unless this is an object.</summary>
        public IReadOnlyDictionary<string, JsonValue> Fields { get; }

        /// <summary>A field of an object, or null when it is missing.</summary>
        public JsonValue? this[string name] => Fields.TryGetValue(name, out JsonValue? v) ? v : null;

        public string? AsText => _text;
        public double? AsNumber => Kind == JsonKind.Number ? _number : (double?)null;
        public bool? AsBool => Kind == JsonKind.True ? true : Kind == JsonKind.False ? false : (bool?)null;
        /// <summary>A whole number small enough to be exact in every language, or null.</summary>
        public long? AsWhole => Kind == JsonKind.Number && Math.Abs(_number) <= ClientMessageCheck.MostSequence && Math.Floor(_number) == _number ? (long)_number : (long?)null;

        /// <summary>Reads a whole text. Returns null when it is not JSON.</summary>
        public static JsonValue? Parse(string text) => new JsonReader(text).ReadAll();
    }
}
