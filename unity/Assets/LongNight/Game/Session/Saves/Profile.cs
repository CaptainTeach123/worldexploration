#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>What this PC remembers between visits: names, the way back to each character, and settings.</summary>
    public sealed class Profile
    {
        public const string Solo = "solo";

        private readonly string _file;
        private readonly SortedDictionary<string, string> _values = new SortedDictionary<string, string>(StringComparer.Ordinal);

        public Profile(string file)
        {
            _file = file;
            if (!File.Exists(file)) return;
            JsonValue? v = null;
            try { v = JsonValue.Parse(File.ReadAllText(file, Encoding.UTF8)); }
            catch (IOException) { }
            if (v == null) return;
            foreach (KeyValuePair<string, JsonValue> field in v.Fields) if (field.Value.AsText is string text) _values[field.Key] = text;
        }

        public string? this[string key]
        {
            get => _values.TryGetValue(key, out string? v) ? v : null;
            set { if (value == null) _values.Remove(key); else _values[key] = value; }
        }

        public double Number(string key, double otherwise) =>
            double.TryParse(this[key], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double v) ? v : otherwise;

        public void SetNumber(string key, double value) => this[key] = value.ToString("R", System.Globalization.CultureInfo.InvariantCulture);

        public CallingId Calling
        {
            get => Names.Callings.TryParse(this["calling"], out CallingId c) ? c : CallingId.Soldier;
            set => this["calling"] = value.Name();
        }

        /// <summary>The secret by which a world knows a character again. Each world keeps one character for each calling.</summary>
        public string? Token(string world, CallingId calling) => this[TokenKey(world, calling)];
        public void Remember(string world, CallingId calling, string token) => this[TokenKey(world, calling)] = token;
        /// <summary>That character is gone for good.</summary>
        public void Forget(string world, CallingId calling) => this[TokenKey(world, calling)] = null;

        private static string TokenKey(string world, CallingId calling) => $"token.{world}.{calling.Name()}";

        public void Save()
        {
            var w = new JsonWriter();
            w.BeginObject();
            foreach (KeyValuePair<string, string> v in _values) w.Field(v.Key, v.Value);
            w.EndObject();
            Directory.CreateDirectory(Path.GetDirectoryName(_file)!);
            string fresh = _file + ".new";
            File.WriteAllText(fresh, w.ToString(), new UTF8Encoding(false));
            if (File.Exists(_file)) File.Delete(_file);
            File.Move(fresh, _file);
        }
    }
}
