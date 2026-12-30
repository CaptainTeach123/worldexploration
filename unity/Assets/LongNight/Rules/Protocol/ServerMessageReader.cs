#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// Reads what <see cref="ServerMessageJson"/> wrote, for a client whose server is somewhere else. Returns null for
    /// anything that is not a message of this version. Unknown events are left out.
    /// </summary>
    public static class ServerMessageReader
    {
        public static ServerMessage? Read(string json)
        {
            JsonValue? v = JsonValue.Parse(json);
            if (v == null) return null;
            switch (v["t"]?.AsText)
            {
                case "welcome": return ReadWelcome(v);
                case "refused": return new RefusedMessage(Text(v, "why"));
                case "snap": return ReadSnapshot(v);
                case "events": return new EventsMessage(ReadEvents(v["ev"]));
                case "dead": return v["report"] is JsonValue report ? new DeadMessage(SaveJson.ReadDeath(report)) : null;
                case "wait": return new WaitMessage(Text(v, "why"));
                case "town":
                    Marks Read(string name) => Marks.FromText(Text(v, name));
                    return new TownMessage(new TownState(Read("lamps"), Read("doors"), Read("shutters"), Read("windows"), Read("smoke"), Read("stalls"), Read("shops")));
                case "pong": return new PongMessage(Number(v, "c"));
                default: return null;
            }
        }

        private static ServerMessage? ReadWelcome(JsonValue v)
        {
            if (v["cycle"] is not JsonValue cycle) return null;
            var journal = new Journal();
            SaveJson.Read(v["lore"], journal);
            return new WelcomeMessage(Whole(v, "id"), Text(v, "token"), new DayCycle(Number(cycle, "dawn"), Number(cycle, "daylight") - Number(cycle, "dawn"), Number(cycle, "twilight"), Number(cycle, "night")), journal, Long(v, "tick"), unchecked((uint)Long(v, "wild")));
        }

        // --- Snapshots ---

        private static ServerMessage? ReadSnapshot(JsonValue v)
        {
            if (v["self"] is not JsonValue self || v["world"] is not JsonValue w || v["quest"] is not JsonValue q) return null;
            Names.Weathers.TryParse(Text(w, "weather"), out Weather weather);
            return new SnapshotMessage(Long(v, "tick"), Long(v, "time"), ReadSelf(self), Each(v["ents"], ReadEntity),
                new WorldState(Number(w, "t"), Whole(w, "day"), weather, Number(w, "wet"), Flag(w, "gate"), Number(w, "hush")),
                ReadQuest(q),
                Each(v["party"], ReadMember), ReadTelegraphs(v["tells"]));
        }

        internal static QuestState ReadQuest(JsonValue q)
        {
            GroundPoint? target = q["tx"]?.AsNumber is double tx && q["tz"]?.AsNumber is double tz ? new GroundPoint(tx, tz) : (GroundPoint?)null;
            return new QuestState(Whole(q, "stage"), Text(q, "title"), Text(q, "text"), target);
        }

        private static SelfState ReadSelf(JsonValue v)
        {
            Names.Actions.TryParse(Text(v, "act"), out ActionId action);
            Names.Callings.TryParse(Text(v, "cls"), out CallingId calling);
            Names.Weapons.TryParse(Text(v, "weapon"), out WeaponId weapon);
            Names.Auras.TryParse(v["aura"]?.AsText, out AuraKind aura);
            var body = new Body
            {
                X = Number(v, "x"), Y = Number(v, "y"), Z = Number(v, "z"), VelocityX = Number(v, "vx"), VelocityY = Number(v, "vy"), VelocityZ = Number(v, "vz"),
                Stamina = Number(v, "st"), StaminaDelay = Number(v, "stDelay"), Action = action, ActionTime = Number(v, "actT"), DodgeX = Number(v, "dirX"), DodgeZ = Number(v, "dirZ"),
                Yaw = Number(v, "yaw"), Grounded = Flag(v, "grounded"), Held = (Buttons)Whole(v, "prevBtn"), Weapon = weapon, Calling = calling, Hungry = Flag(v, "hungry"), Boons = (Boons)Whole(v, "boon"), Aura = aura, Tempo = v["tempo"]?.AsNumber ?? 1, Hemmed = Number(v, "hemmed"),
                Riposte = Number(v, "riposte"), HookX = Number(v, "hookX"), HookY = Number(v, "hookY"), HookZ = Number(v, "hookZ"), HookYaw = Number(v, "hookYaw"), HookOut = Number(v, "hookOut"), HookHolds = Whole(v, "hookHolds"),
            };
            SelfState self = ReadBelongings(v, Whole(v, "id"), Long(v, "ack"), body);
            self.Health = Number(v, "hp"); self.Oil = Number(v, "oil"); self.LanternLit = Flag(v, "lantern"); self.Food = Number(v, "food"); self.Cooking = v["cooking"]?.AsNumber;
            self.Owed = Number(v, "owed"); self.Mending = Number(v, "mend"); self.TimeLeft = v["ebb"]?.AsNumber;
            self.Mana = Number(v, "mana"); self.SpellWait = Number(v, "spellWait"); self.AuraWait = Number(v, "auraWait"); self.Answered = Whole(v, "answered");
            self.IsSpared = Flag(v, "spared"); self.IsOverlooked = Flag(v, "lost"); self.IsUnderPact = Flag(v, "pact"); self.IsResting = Flag(v, "rest");
            self.MaxHealth = v["full"]?.AsNumber ?? self.MaxHealth; self.Experience = Whole(v, "xp");
            return self;
        }

        /// <summary>What <see cref="ServerMessageJson.WriteBelongings"/> wrote.</summary>
        internal static SelfState ReadBelongings(JsonValue v, int id, long acknowledged, Body body)
        {
            var weapons = new List<WeaponId>();
            foreach (JsonValue w in Items(v["weapons"])) if (Names.Weapons.TryParse(w.AsText, out WeaponId held)) weapons.Add(held);
            var pack = new Inventory();
            foreach (KeyValuePair<string, JsonValue> f in Fields(v["inv"])) if (Names.Items.TryParse(f.Key, out ItemId item)) pack[item] = Whole(f.Value);
            var rites = new List<RiteState>();
            foreach (KeyValuePair<string, JsonValue> f in Fields(v["rites"])) if (Names.Trophies.TryParse(f.Key, out TrophyId rite)) rites.Add(new RiteState(rite, Whole(f.Value)));
            var worn = new List<TrophyId>();
            foreach (JsonValue t in Items(v["worn"])) if (Names.Trophies.TryParse(t.AsText, out TrophyId trophy)) worn.Add(trophy);
            return new SelfState(id, acknowledged, body, weapons, pack)
            {
                Sated = Whole(v, "sated"), Trophies = SaveJson.ReadTrophies(v["trophies"]), Worn = worn, Rites = rites, Tracks = v["tracks"] is JsonValue tracks ? ReadPoints(tracks) : null,
            };
        }

        private static EntityState ReadEntity(JsonValue v)
        {
            Names.Entities.TryParse(Text(v, "k"), out EntityKind kind);
            return new EntityState
            {
                Id = Whole(v, "id"), Kind = kind, X = Number(v, "x"), Y = Number(v, "y"), Z = Number(v, "z"), Yaw = Number(v, "yaw"), Animation = Text(v, "a"), AnimationTime = Number(v, "at"),
                Speed = v["s"]?.AsNumber, Health = v["hp"]?.AsNumber, Light = v["l"]?.AsNumber, Name = v["n"]?.AsText,
                Weapon = Names.Weapons.TryParse(v["w"]?.AsText, out WeaponId weapon) ? weapon : (WeaponId?)null, Look = Maybe(v["v"]), Prop = v["p"]?.AsText,
                Calling = Names.Callings.TryParse(v["c"]?.AsText, out CallingId calling) ? calling : (CallingId?)null, Manner = Maybe(v["m"]), Target = Maybe(v["look"]), Bare = Flag(v, "bare"),
                Aura = Names.Auras.TryParse(v["aura"]?.AsText, out AuraKind aura) ? aura : (AuraKind?)null,
                Ails = (Ail)Whole(v, "ails"), Gleam = Whole(v, "gleam"), Tempo = v["tempo"]?.AsNumber, Reach = v["reach"]?.AsNumber,
            };
        }

        private static PartyMember ReadMember(JsonValue v)
        {
            Names.Callings.TryParse(Text(v, "cls"), out CallingId calling);
            return new PartyMember(Whole(v, "id"), Text(v, "name"), calling, Number(v, "hp"), Whole(v, "x"), Whole(v, "z"), Flag(v, "down"), Flag(v, "closed"), Flag(v, "chosen"));
        }

        internal static TelegraphState[] ReadTelegraphs(JsonValue? v)
        {
            var telegraphs = new List<TelegraphState>();
            foreach (JsonValue t in Items(v))
                if (Moves.TryGet(t["m"]?.AsText, out Move move))
                    telegraphs.Add(new TelegraphState(Whole(t, "id"), Whole(t, "by"), move, new Mark(Number(t, "x"), Number(t, "z"), Number(t, "yaw"), ReadPoints(t["pts"])), Long(t, "at"), Flag(t, "set")));
            return telegraphs.ToArray();
        }

        // --- Events ---

        private static List<GameEvent> ReadEvents(JsonValue? list)
        {
            var events = new List<GameEvent>();
            foreach (JsonValue v in Items(list)) if (ReadEvent(v) is GameEvent e) events.Add(e);
            return events;
        }

        private static GameEvent? ReadEvent(JsonValue v)
        {
            switch (v["e"]?.AsText)
            {
                case "hit":
                    Names.HitResults.TryParse(Text(v, "r"), out HitResult result);
                    return new HitEvent(Whole(v, "id"), Whole(v, "by"), Whole(v, "dmg"), Number(v, "x"), Number(v, "y"), Number(v, "z"), result);
                case "sound": return new SoundEvent(Text(v, "s"), Number(v, "x"), Number(v, "y"), Number(v, "z"), Number(v, "v"), v["p"]?.AsNumber ?? 1, v["cue"]?.AsText);
                case "say": return new SayEvent(Whole(v, "id"), Text(v, "name"), Text(v, "text"));
                case "toast": return new ToastEvent(Text(v, "text"), Whole(v, "to"));
                case "lore": return Names.Lore.TryParse(Text(v, "entry"), out LoreId entry) ? new LoreEvent(new Lesson(entry, Whole(v, "line")), Whole(v, "to")) : null;
                case "shop": return ReadShop(v);
                case "phase": return Names.Phases.TryParse(Text(v, "phase"), out DayPhase phase) ? new PhaseEvent(phase) : null;
                case "death": return new DeathEvent(Whole(v, "id"));
                case "beast":
                    if (!Names.Deeds.TryParse(Text(v, "what"), out BeastDeed deed) || !Names.Creatures.TryParse(Text(v, "k"), out CreatureKind beast)) return null;
                    return new BeastEvent(deed, beast, Whole(v, "id"), Whole(v, "m"), Number(v, "x"), Number(v, "z"));
                case "omen":
                    if (!Names.Creatures.TryParse(Text(v, "k"), out CreatureKind coming)) return null;
                    GroundPoint? sign = v["x"]?.AsNumber is double x && v["z"]?.AsNumber is double z ? new GroundPoint(x, z) : (GroundPoint?)null;
                    return new OmenEvent(coming, Whole(v, "n"), Text(v, "text"), sign, Whole(v, "to"));
                case "counsel": return new CounselEvent(Text(v, "title"), Text(v, "text"), Whole(v, "to"));
                case "cure": return Names.Cures.TryParse(Text(v, "k"), out CureKind cure) ? new CureEvent(cure, Whole(v, "by"), Whole(v, "id")) : null;
                case "trophy": return Names.Trophies.TryParse(Text(v, "id"), out TrophyId trophy) ? new TrophyEvent(trophy, Whole(v, "degree"), Whole(v, "to")) : null;
                case "pack": return Names.PackDeeds.TryParse(Text(v, "what"), out PackDeed what) ? new PackEvent(what, Whole(v, "id"), Whole(v, "to"), Whole(v, "n"), Number(v, "x"), Number(v, "z")) : null;
                case "fell": return Names.Fiends.TryParse(Text(v, "k"), out FiendKind fiend) && Names.Harms.TryParse(Text(v, "how"), out HarmKind how) ? new FellEvent(Whole(v, "id"), Whole(v, "by"), fiend, Flag(v, "heavy"), how) : null;
                case "taunt": return Names.Taunts.TryParse(Text(v, "what"), out TauntMoment moment) ? new TauntEvent(moment, Whole(v, "by"), Whole(v, "to"), Number(v, "x"), Number(v, "y"), Number(v, "z")) : null;
                default: return null;
            }
        }

        private static ShopEvent ReadShop(JsonValue v)
        {
            var stock = new List<StockLine>();
            foreach (JsonValue s in Items(v["stock"])) if (Goods.TryParse(s["item"]?.AsText, out Goods goods)) stock.Add(new StockLine(goods, Whole(s, "price"), Flag(s, "rare")));
            var offers = new List<Offer>();
            foreach (JsonValue s in Items(v["sells"])) if (Names.Items.TryParse(s["item"]?.AsText, out ItemId item)) offers.Add(new Offer(item, Whole(s, "price")));
            Deal? deal = v["haggle"] is JsonValue h ? new Deal(0, Math.Max(0, Math.Min(Haggling.Rounds, Whole(h, "won"))), Flag(h, "done"), Flag(h, "sour")) : null;
            return new ShopEvent(Whole(v, "npc"), Whole(v, "to"), Flag(v, "again"), Whole(v, "purse"), stock, offers, deal);
        }

        // --- Values. Whatever is missing is nothing. ---

        private static T[] Each<T>(JsonValue? list, Func<JsonValue, T> read)
        {
            IReadOnlyList<JsonValue> items = Items(list);
            var all = new T[items.Count];
            for (int i = 0; i < all.Length; i++) all[i] = read(items[i]);
            return all;
        }

        private static GroundPoint[] ReadPoints(JsonValue? list) => Each(list, p => p.Items.Count == 2 ? new GroundPoint(p.Items[0].AsNumber ?? 0, p.Items[1].AsNumber ?? 0) : default);

        private static IReadOnlyList<JsonValue> Items(JsonValue? v) => (v ?? JsonValue.Null).Items;
        private static IReadOnlyDictionary<string, JsonValue> Fields(JsonValue? v) => (v ?? JsonValue.Null).Fields;
        private static string Text(JsonValue v, string name) => v[name]?.AsText ?? "";
        private static double Number(JsonValue v, string name) => v[name]?.AsNumber ?? 0;
        private static bool Flag(JsonValue v, string name) => v[name]?.AsBool ?? false;
        private static long Long(JsonValue v, string name) => v[name]?.AsWhole ?? 0;
        private static int Whole(JsonValue v, string name) => v[name] is JsonValue n ? Whole(n) : 0;
        private static int Whole(JsonValue v) => (int)Math.Max(int.MinValue, Math.Min(int.MaxValue, v.AsWhole ?? 0));
        private static int? Maybe(JsonValue? v) => v == null ? (int?)null : Whole(v);
    }
}
