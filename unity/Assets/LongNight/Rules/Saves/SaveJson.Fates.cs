#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    // Trophies, deaths, graves and the hunt.
    public static partial class SaveJson
    {
        private static void WriteFate(CharacterSave c, JsonWriter w)
        {
            w.Field("dawns", c.Dawns); w.Field("met", c.Encounters); w.Field("sheltered", c.WasSheltered);
            w.Name("packs").BeginObject();
            w.Field("met", c.PacksMet); w.Field("told", c.PackLessons); w.Field("waves", c.Waves); w.Field("wait", c.WaveWait);
            w.EndObject();
            w.Name("trophies").BeginObject();
            foreach (KeyValuePair<TrophyId, int> t in c.Charm.Owned) w.Field(t.Key.Name(), t.Value);
            w.EndObject();
            w.Name("worn").BeginArray();
            foreach (TrophyId id in c.Charm.Worn) w.Value(id.Name());
            w.EndArray();
            w.Name("waits").BeginObject();
            foreach (KeyValuePair<TrophyId, double> t in c.Charm.Waits) w.Field(t.Key.Name(), t.Value);
            w.EndObject();
            w.Field("crowned", c.Charm.CrownSpent); w.Field("grace", c.Charm.Grace); w.Field("trader", c.Charm.Trader);
            if (c.DownFor != null)
            {
                w.Name("down").BeginObject();
                w.Field("for", c.DownFor.Value); w.Optional("by", c.Foe?.Name()); w.Optional("blow", c.FoeBlow);
                w.EndObject();
            }
            if (c.Death != null) { w.Name("death"); Write(c.Death, w); }
        }

        private static void ReadFate(JsonValue v, CharacterSave c)
        {
            c.Dawns = Math.Max(0, Whole(v["dawns"], 0));
            c.WasSheltered = v["sheltered"]?.AsBool ?? false;
            if (v["packs"] is JsonValue packs && packs.Kind == JsonKind.Object) { c.PacksMet = Math.Max(0, Whole(packs["met"], 0)); c.PackLessons = Whole(packs["told"], 0); c.Waves = Math.Max(0, Whole(packs["waves"], 0)); c.WaveWait = Math.Max(0, Number(packs, "wait", 0)); }
            foreach (OwnedTrophy t in ReadTrophies(v["trophies"])) c.Charm.Owned[t.Id] = t.Degree;
            // Whoever holds a trophy has met something, also in a save from before this was counted.
            c.Encounters = Math.Max(c.Charm.Owned.Count, Whole(v["met"], 0));
            foreach (JsonValue id in v["worn"]?.Items ?? Array.Empty<JsonValue>()) if (Names.Trophies.TryParse(id.AsText, out TrophyId worn)) c.Charm.Worn.Add(worn);
            foreach (KeyValuePair<string, JsonValue> f in FieldsOf(v, "waits")) if (Names.Trophies.TryParse(f.Key, out TrophyId waiting)) c.Charm.Waits[waiting] = Math.Max(0, f.Value.AsNumber ?? 0);
            c.Charm.CrownSpent = v["crowned"]?.AsBool ?? false; c.Charm.Grace = GameMath.Clamp(Number(v, "grace", 0), 0, 100); c.Charm.Trader = v["trader"]?.AsText ?? "";
            if (v["down"] is JsonValue down && down.Kind == JsonKind.Object)
            {
                c.DownFor = Math.Max(0, Number(down, "for", 0)); c.Foe = Beast(down["by"]); c.FoeBlow = down["blow"]?.AsText;
            }
            if (v["death"] is JsonValue death) c.Death = ReadDeath(death);
        }

        internal static void Write(IReadOnlyList<OwnedTrophy> trophies, JsonWriter w)
        {
            w.BeginObject();
            foreach (OwnedTrophy t in trophies) w.Field(t.Id.Name(), t.Degree);
            w.EndObject();
        }

        internal static OwnedTrophy[] ReadTrophies(JsonValue? v)
        {
            var trophies = new List<OwnedTrophy>();
            foreach (KeyValuePair<string, JsonValue> f in (v ?? JsonValue.Null).Fields)
                if (Names.Trophies.TryParse(f.Key, out TrophyId id) && Whole(f.Value, 0) > 0) trophies.Add(new OwnedTrophy(id, Math.Min(Trophies.DeepestDegree, Whole(f.Value, 0))));
            return trophies.ToArray();
        }

        internal static void Write(DeathReport d, JsonWriter w)
        {
            w.BeginObject();
            w.Field("name", d.Name); w.Field("cls", d.Calling.Name()); w.Field("dawns", d.Dawns); w.Field("day", d.Day); w.Optional("by", d.Killer?.Name()); w.Optional("blow", d.Blow);
            w.Field("place", d.Place); w.Field("coin", d.Coin);
            w.Name("trophies"); Write(d.Trophies, w);
            w.EndObject();
        }

        internal static DeathReport ReadDeath(JsonValue v)
        {
            Names.Callings.TryParse(v["cls"]?.AsText, out CallingId calling);
            return new DeathReport
            {
                Name = v["name"]?.AsText ?? "Traveller", Calling = calling, Dawns = Math.Max(0, Whole(v["dawns"], 0)), Day = Math.Max(1, Whole(v["day"], 1)), Killer = Beast(v["by"]), Blow = v["blow"]?.AsText,
                Place = v["place"]?.AsText ?? "", Coin = Math.Max(0, Whole(v["coin"], 0)), Trophies = ReadTrophies(v["trophies"]),
            };
        }

        private static CreatureKind? Beast(JsonValue? v) => Names.Creatures.TryParse(v?.AsText, out CreatureKind kind) ? kind : (CreatureKind?)null;

        private static void WriteHunt(WorldSave s, JsonWriter w)
        {
            w.Name("graves").BeginArray();
            foreach (Grave g in s.Graves)
            {
                w.BeginObject();
                w.Field("x", g.X); w.Field("z", g.Z); w.Field("yaw", g.Yaw); w.Name("of"); Write(g.Of, w);
                w.EndObject();
            }
            w.EndArray();
            HuntSave? h = s.Hunt;
            if (h == null) return;
            w.Name("hunt").BeginObject();
            w.Field("tonight", h.Tonight); w.Field("done", h.IsDone); w.Field("outside", h.WasOutside); w.Field("hunted", h.HasHunted); w.Field("silent", h.SilentNights); w.Field("wait", h.Wait);
            w.Name("slain").BeginArray();
            foreach (CreatureKind k in h.Slain) w.Value(k.Name());
            w.EndArray();
            w.Name("wounds").BeginObject();
            foreach (KeyValuePair<CreatureKind, double> k in h.Wounds) w.Field(k.Key.Name(), k.Value);
            w.EndObject();
            w.Optional("beast", h.Beast?.Name()); w.Field("met", h.HasMet); w.Field("left", h.Left); w.Field("returns", h.Returns);
            w.EndObject();
        }

        private static void ReadHunt(JsonValue v, WorldSave s)
        {
            foreach (JsonValue g in v["graves"]?.Items ?? Array.Empty<JsonValue>())
                if (g["of"] is JsonValue of) s.Graves.Add(new Grave(ReadDeath(of), Number(g, "x", 0), Number(g, "z", 0), Number(g, "yaw", 0)));
            if (!(v["hunt"] is JsonValue h) || h.Kind != JsonKind.Object) return;
            var hunt = new HuntSave
            {
                Tonight = h["tonight"]?.AsBool ?? false, IsDone = h["done"]?.AsBool ?? true, WasOutside = h["outside"]?.AsBool ?? false, HasHunted = h["hunted"]?.AsBool ?? false, SilentNights = Whole(h["silent"], 1),
                Wait = Math.Max(0, Number(h, "wait", 0)), Beast = Beast(h["beast"]), HasMet = h["met"]?.AsBool ?? false, Left = Math.Max(0, Number(h, "left", 0)), Returns = Math.Max(0, Whole(h["returns"], 0)),
            };
            foreach (JsonValue k in h["slain"]?.Items ?? Array.Empty<JsonValue>()) if (Beast(k) is CreatureKind slain && !hunt.Slain.Contains(slain)) hunt.Slain.Add(slain);
            foreach (KeyValuePair<string, JsonValue> f in FieldsOf(h, "wounds")) if (Names.Creatures.TryParse(f.Key, out CreatureKind wounded)) hunt.Wounds[wounded] = f.Value.AsNumber ?? 1;
            s.Hunt = hunt;
        }
    }
}
