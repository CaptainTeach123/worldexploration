#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>Client messages as JSON.</summary>
    public static class ClientMessageJson
    {
        /// <summary>
        /// Reads a message from a client. Returns null when anything is missing or of the wrong kind. Unknown fields
        /// are ignored. Pass the result to <see cref="ClientConnection.Receive"/> either way.
        /// </summary>
        public static ClientMessage? Read(string json)
        {
            JsonValue? v = JsonValue.Parse(json);
            ClientMessage? message = v == null ? null : Read(v);
            return ClientMessageCheck.IsValid(message) ? message : null;
        }

        private static ClientMessage? Read(JsonValue v)
        {
            switch (v["t"]?.AsText)
            {
                case "join": return ReadJoin(v);
                case "input": return ReadInput(v["cmds"]);
                case "interact": return Id(v["id"]) is int entity ? new InteractMessage(entity) : null;
                case "use": return Item(v, out ItemId used) ? new UseMessage(used) : null;
                case "buy": return Id(v["npc"]) is int seller && Goods.TryParse(v["item"]?.AsText, out Goods goods) ? new BuyMessage(seller, goods) : null;
                case "sell": return Id(v["npc"]) is int buyer && Item(v, out ItemId sold) ? new SellMessage(buyer, sold) : null;
                case "haggle": return Id(v["npc"]) is int trader ? new HaggleMessage(trader) : null;
                case "cook": return Names.Recipes.TryParse(v["recipe"]?.AsText, out RecipeId recipe) ? new CookMessage(recipe) : null;
                case "give": return Id(v["to"]) is int to && Item(v, out ItemId given) ? new GiveMessage(to, given) : null;
                case "cast": return Id(v["to"]) is int patient ? new CastMessage(patient) : null;
                case "aura": return Names.Auras.TryParse(v["to"]?.AsText, out AuraKind aura) ? new AuraMessage(aura) : null;
                case "hook": return v["yaw"]?.AsNumber is double yaw ? new HookMessage(yaw) : null;
                case "equip": return Names.Weapons.TryParse(v["weapon"]?.AsText, out WeaponId weapon) ? new EquipMessage(weapon) : null;
                case "wear": return ReadWear(v["worn"]);
                case "rite": return ReadRite(v["id"]);
                case "lantern": return new LanternMessage();
                case "camp": return new CampMessage();
                case "ping": return v["c"]?.AsNumber is double clock ? new PingMessage(clock) : null;
                case "dev": return v["cmd"]?.AsText is string command && OptionalNumber(v["a"], out double a) && OptionalNumber(v["b"], out double b) ? new DevMessage(command, a, b) : null;
                default: return null;
            }
        }

        private static ClientMessage? ReadJoin(JsonValue v)
        {
            JsonValue? token = v["token"], calling = v["cls"];
            CallingId chosen = default;
            bool valid = (token == null || token.Kind == JsonKind.String) && (calling == null || Names.Callings.TryParse(calling.AsText, out chosen));
            if (!valid || !(v["v"]?.AsWhole is long version) || !(v["name"]?.AsText is string name)) return null;
            // A version that does not fit is certainly not this one.
            return new JoinMessage(version == Protocol.Version ? Protocol.Version : -1, name, token?.AsText, calling == null ? (CallingId?)null : chosen);
        }

        private static ClientMessage? ReadWear(JsonValue? list)
        {
            if (list == null || list.Kind != JsonKind.Array || list.Items.Count > Trophies.MostWorn) return null;
            var worn = new TrophyId[list.Items.Count];
            for (int i = 0; i < worn.Length; i++) if (!Names.Trophies.TryParse(list.Items[i].AsText, out worn[i])) return null;
            return new WearMessage(worn);
        }

        private static ClientMessage? ReadRite(JsonValue? id)
        {
            if (id == null) return new RiteMessage();
            return Names.Trophies.TryParse(id.AsText, out TrophyId trophy) ? new RiteMessage(trophy) : null;
        }

        private static ClientMessage? ReadInput(JsonValue? list)
        {
            if (list == null || list.Items.Count > InputMessage.MostCommands) return null;
            var commands = new InputCommand[list.Items.Count];
            for (int i = 0; i < commands.Length; i++)
            {
                JsonValue c = list.Items[i];
                if (!(c["seq"]?.AsWhole is long sequence) || !(c["mx"]?.AsNumber is double mx) || !(c["mz"]?.AsNumber is double mz)
                    || !(c["yaw"]?.AsNumber is double yaw) || !(c["btn"]?.AsWhole is long buttons) || buttons < 0 || buttons > (int)Buttons.All) return null;
                commands[i] = new InputCommand(sequence, mx, mz, yaw, (Buttons)buttons);
            }
            return new InputMessage(commands);
        }

        /// <summary>Ids beyond any that the server gives out are allowed, and match nothing.</summary>
        private static int? Id(JsonValue? v) => v?.AsWhole is long id && id >= 0 ? (int)Math.Min(id, int.MaxValue) : (int?)null;

        private static bool Item(JsonValue v, out ItemId item) => Names.Items.TryParse(v["item"]?.AsText, out item);

        /// <summary>A missing number is zero.</summary>
        private static bool OptionalNumber(JsonValue? v, out double number)
        {
            number = v?.AsNumber ?? 0;
            return v == null || v.Kind == JsonKind.Number;
        }

        /// <summary>Writes a message for a server that is somewhere else.</summary>
        public static void Write(ClientMessage message, JsonWriter w)
        {
            w.BeginObject();
            switch (message)
            {
                case JoinMessage m: w.Field("t", "join"); w.Field("v", m.Version); w.Field("name", m.Name); w.Optional("token", m.Token); w.Optional("cls", m.Calling?.Name()); break;
                case InputMessage m:
                    w.Field("t", "input"); w.Name("cmds").BeginArray();
                    foreach (InputCommand c in m.Commands)
                    {
                        w.BeginObject();
                        w.Field("seq", c.Sequence); w.Field("mx", c.MoveX); w.Field("mz", c.MoveZ); w.Field("yaw", c.Yaw); w.Field("btn", (int)c.Buttons);
                        w.EndObject();
                    }
                    w.EndArray();
                    break;
                case InteractMessage m: w.Field("t", "interact"); w.Field("id", m.Entity); break;
                case UseMessage m: w.Field("t", "use"); w.Field("item", m.Item.Name()); break;
                case BuyMessage m: w.Field("t", "buy"); w.Field("npc", m.Trader); w.Field("item", m.Goods.Name); break;
                case SellMessage m: w.Field("t", "sell"); w.Field("npc", m.Trader); w.Field("item", m.Item.Name()); break;
                case HaggleMessage m: w.Field("t", "haggle"); w.Field("npc", m.Trader); break;
                case CookMessage m: w.Field("t", "cook"); w.Field("recipe", m.Recipe.Name()); break;
                case GiveMessage m: w.Field("t", "give"); w.Field("to", m.To); w.Field("item", m.Item.Name()); break;
                case CastMessage m: w.Field("t", "cast"); w.Field("to", m.Target); break;
                case AuraMessage m: w.Field("t", "aura"); w.Field("to", m.To.Name()); break;
                case HookMessage m: w.Field("t", "hook"); w.Field("yaw", m.Yaw); break;
                case EquipMessage m: w.Field("t", "equip"); w.Field("weapon", m.Weapon.Name()); break;
                case WearMessage m:
                    w.Field("t", "wear"); w.Name("worn").BeginArray();
                    foreach (TrophyId id in m.Worn) w.Value(id.Name());
                    w.EndArray();
                    break;
                case RiteMessage m: w.Field("t", "rite"); w.Optional("id", m.Trophy?.Name()); break;
                case LanternMessage _: w.Field("t", "lantern"); break;
                case CampMessage _: w.Field("t", "camp"); break;
                case PingMessage m: w.Field("t", "ping"); w.Field("c", m.Clock); break;
                case DevMessage m: w.Field("t", "dev"); w.Field("cmd", m.Command); w.Field("a", m.A); w.Field("b", m.B); break;
                default: throw new ArgumentException($"Unknown message: {message.GetType().Name}.", nameof(message));
            }
            w.EndObject();
        }
    }
}
