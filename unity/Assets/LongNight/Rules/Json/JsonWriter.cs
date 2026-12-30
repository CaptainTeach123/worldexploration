#nullable enable
using System.Globalization;
using System.Text;

namespace LongNight.Rules
{
    /// <summary>Writes JSON. Unity has no JSON library that a plain assembly can use.</summary>
    public sealed class JsonWriter
    {
        private readonly StringBuilder _text = new StringBuilder();
        private bool _needsComma;

        public override string ToString() => _text.ToString();

        /// <summary>Empties the writer so that it can be used again.</summary>
        public void Clear() { _text.Clear(); _needsComma = false; }

        public JsonWriter Name(string name)
        {
            Separate();
            Quote(name);
            _text.Append(':');
            return this;
        }

        public void BeginObject() => Open('{');
        public void EndObject() => Close('}');
        public void BeginArray() => Open('[');
        public void EndArray() => Close(']');

        public void Value(string value) { Separate(); Quote(value); _needsComma = true; }
        public void Value(bool value) => Raw(value ? "true" : "false");
        public void Value(long value) => Raw(value.ToString(CultureInfo.InvariantCulture));
        /// <summary>JSON cannot hold infinity or NaN, so they become null.</summary>
        public void Value(double value) => Raw(double.IsNaN(value) || double.IsInfinity(value) ? "null" : value.ToString("R", CultureInfo.InvariantCulture));

        // Named values, for objects.
        public void Field(string name, string value) => Name(name).Value(value);
        public void Field(string name, bool value) => Name(name).Value(value);
        public void Field(string name, long value) => Name(name).Value(value);
        public void Field(string name, double value) => Name(name).Value(value);

        // Fields that are left out when there is no value.
        public void Optional(string name, string? value) { if (value != null) Field(name, value); }
        public void Optional(string name, double? value) { if (value.HasValue) Field(name, value.Value); }

        private void Open(char bracket) { Separate(); _text.Append(bracket); _needsComma = false; }
        private void Close(char bracket) { _text.Append(bracket); _needsComma = true; }
        private void Raw(string text) { Separate(); _text.Append(text); _needsComma = true; }

        private void Separate()
        {
            if (_needsComma) _text.Append(',');
            _needsComma = false;
        }

        private void Quote(string value)
        {
            _text.Append('"');
            foreach (char c in value)
            {
                if (c == '"' || c == '\\') _text.Append('\\').Append(c);
                else if (c < ' ') _text.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                else _text.Append(c);
            }
            _text.Append('"');
        }
    }
}
