#nullable enable
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace LongNight.Rules
{
    /// <summary>Reads JSON strictly. Every method returns null or false when the text is malformed.</summary>
    internal struct JsonReader
    {
        /// <summary>Deeper nesting is refused, so that a hostile text cannot use up the stack.</summary>
        private const int Deepest = 32;

        private readonly string _text;
        private int _at, _depth;

        public JsonReader(string text) { _text = text; _at = 0; _depth = 0; }

        public JsonValue? ReadAll()
        {
            JsonValue? value = ReadValue();
            SkipSpace();
            return _at == _text.Length ? value : null;
        }

        private JsonValue? ReadValue()
        {
            SkipSpace();
            if (_at >= _text.Length) return null;
            switch (_text[_at])
            {
                case '{': return ReadNested(isObject: true);
                case '[': return ReadNested(isObject: false);
                case '"': return ReadString() is string s ? new JsonValue(s) : null;
                case 't': return Skip("true") ? JsonValue.True : null;
                case 'f': return Skip("false") ? JsonValue.False : null;
                case 'n': return Skip("null") ? JsonValue.Null : null;
                default: return ReadNumber();
            }
        }

        private JsonValue? ReadNested(bool isObject)
        {
            if (++_depth > Deepest) return null;
            _at++;
            JsonValue? value = isObject ? ReadObject() : ReadArray();
            _depth--;
            return value;
        }

        private JsonValue? ReadObject()
        {
            var fields = new Dictionary<string, JsonValue>();
            if (SkipMark('}')) return new JsonValue(fields);
            do
            {
                SkipSpace();
                string? name = ReadString();
                if (name == null || !SkipMark(':')) return null;
                JsonValue? value = ReadValue();
                if (value == null) return null;
                fields[name] = value;
            }
            while (SkipMark(','));
            return SkipMark('}') ? new JsonValue(fields) : null;
        }

        private JsonValue? ReadArray()
        {
            var items = new List<JsonValue>();
            if (SkipMark(']')) return new JsonValue(items);
            do
            {
                JsonValue? value = ReadValue();
                if (value == null) return null;
                items.Add(value);
            }
            while (SkipMark(','));
            return SkipMark(']') ? new JsonValue(items) : null;
        }

        private string? ReadString()
        {
            if (_at >= _text.Length || _text[_at] != '"') return null;
            _at++;
            StringBuilder? text = null;
            int from = _at;
            while (_at < _text.Length)
            {
                char c = _text[_at++];
                if (c == '"') return text == null ? _text.Substring(from, _at - 1 - from) : text.Append(_text, from, _at - 1 - from).ToString();
                if (c < ' ') return null;
                if (c != '\\') continue;
                text = (text ?? new StringBuilder()).Append(_text, from, _at - 1 - from);
                if (!ReadEscape(out char escaped)) return null;
                text.Append(escaped);
                from = _at;
            }
            return null;
        }

        private bool ReadEscape(out char c)
        {
            c = '\0';
            if (_at >= _text.Length) return false;
            switch (_text[_at++])
            {
                case '"': c = '"'; return true;
                case '\\': c = '\\'; return true;
                case '/': c = '/'; return true;
                case 'b': c = '\b'; return true;
                case 'f': c = '\f'; return true;
                case 'n': c = '\n'; return true;
                case 'r': c = '\r'; return true;
                case 't': c = '\t'; return true;
                case 'u':
                    if (_at + 4 > _text.Length || !ushort.TryParse(_text.Substring(_at, 4), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out ushort code)) return false;
                    _at += 4;
                    c = (char)code;
                    return true;
                default: return false;
            }
        }

        private JsonValue? ReadNumber()
        {
            int from = _at;
            if (Peek() == '-') _at++;
            if (Peek() == '0') _at++;
            else if (!SkipDigits()) return null;
            if (Peek() == '.') { _at++; if (!SkipDigits()) return null; }
            if (Peek() == 'e' || Peek() == 'E')
            {
                _at++;
                if (Peek() == '+' || Peek() == '-') _at++;
                if (!SkipDigits()) return null;
            }
            // Some versions of .NET refuse a number that is too large and others make it infinite.
            bool fits = double.TryParse(_text.Substring(from, _at - from), NumberStyles.Float, CultureInfo.InvariantCulture, out double value);
            return new JsonValue(fits ? value : double.PositiveInfinity);
        }

        private char Peek() => _at < _text.Length ? _text[_at] : '\0';

        private bool SkipDigits()
        {
            int from = _at;
            while (Peek() >= '0' && Peek() <= '9') _at++;
            return _at > from;
        }

        private bool Skip(string word)
        {
            if (string.CompareOrdinal(_text, _at, word, 0, word.Length) != 0) return false;
            _at += word.Length;
            return true;
        }

        private bool SkipMark(char mark)
        {
            SkipSpace();
            if (Peek() != mark) return false;
            _at++;
            return true;
        }

        private void SkipSpace()
        {
            while (_at < _text.Length && (_text[_at] == ' ' || _text[_at] == '\t' || _text[_at] == '\n' || _text[_at] == '\r')) _at++;
        }
    }
}
