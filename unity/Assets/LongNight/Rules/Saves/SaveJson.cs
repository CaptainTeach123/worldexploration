#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// Saves as JSON. Characters of the browser version can be read as well. Anything that is missing or unknown is
    /// left at its ordinary value. Trophies, hunts and graves are in SaveJson.Fates.cs.
    /// </summary>
    public static partial class SaveJson
    {
        // --- Characters ---

        public static string Write(CharacterSave c)
        {
            var w = new JsonWriter();
            w.BeginObject();
            w.Field("name", c.Name); w.Field("hp", c.Health); w.Field("weapon", c.Weapon.Name());
            w.Name("weapons"); Write(c.Weapons, w);
            w.Name("inv"); Write(c.Pack, w);
            w.Name("lore"); Write(c.Journal, w);
            w.Field("x", c.X); w.Field("y", c.Y); w.Field("z", c.Z); w.Field("oil", c.Oil); w.Optional("cls", c.Calling?.Name());
            w.Field("food", c.Food); w.Field("sated", c.Sated);
            if (c.Calling == CallingId.Professor) { w.Field("mana", c.Mana); w.Field("roamed", c.HasRoamed); }
            w.Name("deals").BeginObject();
            foreach (KeyValuePair<string, Deal> d in c.Deals)
            {
                w.Name(d.Key).BeginObject();
                w.Field("day", d.Value.Day); w.Field("won", d.Value.Won); w.Field("done", d.Value.Done); w.Field("sour", d.Value.Sour);
                w.EndObject();
            }
            w.EndObject();
            WriteFate(c, w);
            w.EndObject();
            return w.ToString();
        }

        /// <summary>Returns null when the text is not a saved character.</summary>
        public static CharacterSave? ReadCharacter(string json)
        {
            JsonValue? v = JsonValue.Parse(json);
            if (v?["name"]?.AsText == null) return null;
            var c = new CharacterSave { Name = v["name"]!.AsText! };
            c.Health = Number(v, "hp", c.Health); c.Oil = Number(v, "oil", c.Oil); c.Food = Number(v, "food", c.Food); c.Sated = Number(v, "sated", 0);
            c.Mana = GameMath.Clamp(Number(v, "mana", c.Mana), 0, Healing.ManaMax); c.HasRoamed = v["roamed"]?.AsBool ?? false;
            c.X = Number(v, "x", Gravehaven.SpawnX); c.Y = Number(v, "y", 0); c.Z = Number(v, "z", Gravehaven.SpawnZ);
            if (Names.Weapons.TryParse(v["weapon"]?.AsText, out WeaponId held)) c.Weapon = held;
            if (Names.Callings.TryParse(v["cls"]?.AsText, out CallingId calling)) c.Calling = calling;
            foreach (JsonValue weapon in v["weapons"]?.Items ?? Array.Empty<JsonValue>()) if (Names.Weapons.TryParse(weapon.AsText, out WeaponId w)) c.Weapons.Add(w);
            foreach (KeyValuePair<string, JsonValue> f in FieldsOf(v, "inv")) if (Names.Items.TryParse(f.Key, out ItemId item)) c.Pack[item] = Math.Max(0, Whole(f.Value, 0));
            Read(v["lore"], c.Journal);
            foreach (KeyValuePair<string, JsonValue> f in FieldsOf(v, "deals"))
                c.Deals[f.Key] = new Deal(Whole(f.Value["day"], 0), Math.Max(0, Math.Min(Haggling.Rounds, Whole(f.Value["won"], 0))), f.Value["done"]?.AsBool ?? false, f.Value["sour"]?.AsBool ?? false);
            ReadFate(v, c);
            return c;
        }

        // --- The world ---

        public static string Write(WorldSave s)
        {
            var w = new JsonWriter();
            w.BeginObject();
            w.Field("t", s.Time); w.Field("day", s.Day); w.Field("stage", s.Stage); w.Field("weather", s.Weather.Name());
            w.Name("purses").BeginObject();
            foreach (KeyValuePair<string, int> p in s.Purses) w.Field(p.Key, p.Value);
            w.EndObject();
            w.Name("taken").BeginArray();
            foreach (KeyValuePair<int, int> t in s.Taken) { w.BeginArray(); w.Value(t.Key); w.Value(t.Value); w.EndArray(); }
            w.EndArray();
            WriteHunt(s, w);
            w.EndObject();
            return w.ToString();
        }

        /// <summary>Returns null when the text is not a saved world.</summary>
        public static WorldSave? ReadWorld(string json)
        {
            JsonValue? v = JsonValue.Parse(json);
            if (v?["t"]?.AsNumber == null) return null;
            var s = new WorldSave { Time = GameMath.Clamp(Number(v, "t", 0), 0, 0.9999), Day = Math.Max(1, Whole(v["day"], 1)), Stage = Math.Max(0, Whole(v["stage"], 0)) };
            if (Names.Weathers.TryParse(v["weather"]?.AsText, out Weather weather)) s.Weather = weather;
            foreach (KeyValuePair<string, JsonValue> f in FieldsOf(v, "purses")) s.Purses[f.Key] = Whole(f.Value, 0);
            foreach (JsonValue t in v["taken"]?.Items ?? Array.Empty<JsonValue>()) if (t.Items.Count == 2) s.Taken.Add(new KeyValuePair<int, int>(Whole(t.Items[0], -1), Whole(t.Items[1], 0)));
            ReadHunt(v, s);
            return s;
        }

        // --- Parts that messages share ---

        internal static void Write(IReadOnlyList<WeaponId> weapons, JsonWriter w)
        {
            w.BeginArray();
            foreach (WeaponId weapon in weapons) w.Value(weapon.Name());
            w.EndArray();
        }

        internal static void Write(Inventory pack, JsonWriter w)
        {
            w.BeginObject();
            foreach (KeyValuePair<ItemId, int> held in pack) w.Field(held.Key.Name(), held.Value);
            w.EndObject();
        }

        /// <summary>The lines known of each entry. Entries that are quite unknown are left out.</summary>
        internal static void Write(Journal journal, JsonWriter w)
        {
            w.BeginObject();
            foreach (LoreId entry in Names.Lore.All)
            {
                bool begun = false;
                foreach (Lesson lesson in journal.Lessons)
                {
                    if (lesson.Entry != entry) continue;
                    if (!begun) w.Name(entry.Name()).BeginArray();
                    begun = true;
                    w.Value(lesson.Line);
                }
                if (begun) w.EndArray();
            }
            w.EndObject();
        }

        internal static void Read(JsonValue? v, Journal journal)
        {
            foreach (KeyValuePair<string, JsonValue> f in (v ?? JsonValue.Null).Fields)
                if (Names.Lore.TryParse(f.Key, out LoreId entry)) foreach (JsonValue line in f.Value.Items) journal.Learn(new Lesson(entry, Whole(line, 0)));
        }

        private static IEnumerable<KeyValuePair<string, JsonValue>> FieldsOf(JsonValue v, string name) => v[name]?.Fields ?? JsonValue.Null.Fields;
        private static double Number(JsonValue v, string name, double fallback) => v[name]?.AsNumber ?? fallback;
        private static int Whole(JsonValue? v, int fallback) => v?.AsWhole is long n ? (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, n)) : fallback;
    }
}
