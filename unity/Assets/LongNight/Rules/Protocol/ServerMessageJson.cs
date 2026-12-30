#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>Writes server messages as JSON, in the format of the browser version.</summary>
    public static class ServerMessageJson
    {
        public static void Write(ServerMessage message, JsonWriter w)
        {
            w.BeginObject();
            switch (message)
            {
                case WelcomeMessage m: Write(m, w); break;
                case RefusedMessage m: w.Field("t", "refused"); w.Field("why", m.Reason); break;
                case SnapshotMessage m: Write(m, w); break;
                case EventsMessage m:
                    w.Field("t", "events"); w.Name("ev").BeginArray();
                    foreach (GameEvent e in m.Events) Write(e, w);
                    w.EndArray();
                    break;
                case PongMessage m: w.Field("t", "pong"); w.Field("c", m.Clock); break;
                default: throw new ArgumentException($"Unknown message: {message.GetType().Name}.", nameof(message));
            }
            w.EndObject();
        }

        private static void Write(WelcomeMessage m, JsonWriter w)
        {
            w.Field("t", "welcome"); w.Field("id", m.Id); w.Field("token", m.Token); w.Field("tick", m.Tick);
            w.Name("cycle").BeginObject();
            w.Field("daylight", m.Cycle.Daylight); w.Field("twilight", m.Cycle.Twilight); w.Field("night", m.Cycle.Night);
            w.EndObject();
            w.Name("lore");
            SaveJson.Write(m.Journal, w);
        }

        private static void Write(SnapshotMessage m, JsonWriter w)
        {
            w.Field("t", "snap"); w.Field("tick", m.Tick); w.Field("time", m.TimeMs);
            w.Name("self"); Write(m.Self, w);
            w.Name("ents").BeginArray();
            foreach (EntityState e in m.Entities) Write(e, w);
            w.EndArray();
            w.Name("world").BeginObject();
            w.Field("t", m.World.Time); w.Field("day", m.World.Day); w.Field("weather", m.World.Weather.Name()); w.Field("wet", m.World.Wetness); w.Field("gate", m.World.GateOpen);
            w.EndObject();
            w.Name("quest").BeginObject();
            w.Field("stage", m.Quest.Stage); w.Field("title", m.Quest.Title); w.Field("text", m.Quest.Text); w.Optional("tx", m.Quest.Target?.X); w.Optional("tz", m.Quest.Target?.Z);
            w.EndObject();
            w.Name("party").BeginArray();
            foreach (PartyMember p in m.Party)
            {
                w.BeginObject();
                w.Field("id", p.Id); w.Field("name", p.Name); w.Field("cls", p.Calling.Name()); w.Field("hp", p.Health); w.Field("x", p.X); w.Field("z", p.Z); w.Field("down", p.Down);
                w.EndObject();
            }
            w.EndArray();
        }

        private static void Write(SelfState s, JsonWriter w)
        {
            Body b = s.Body;
            w.BeginObject();
            w.Field("id", s.Id); w.Field("ack", s.Acknowledged);
            w.Field("x", b.X); w.Field("y", b.Y); w.Field("z", b.Z); w.Field("vx", b.VelocityX); w.Field("vy", b.VelocityY); w.Field("vz", b.VelocityZ);
            w.Field("hp", s.Health); w.Field("st", b.Stamina); w.Field("stDelay", b.StaminaDelay); w.Field("act", b.Action.Name()); w.Field("actT", b.ActionTime);
            w.Field("dirX", b.DodgeX); w.Field("dirZ", b.DodgeZ); w.Field("yaw", b.Yaw); w.Field("grounded", b.Grounded); w.Field("prevBtn", (int)b.Held);
            w.Field("oil", s.Oil); w.Field("lantern", s.LanternLit); w.Field("cls", b.Calling.Name()); w.Field("food", s.Food); w.Field("sated", s.Sated); w.Field("hungry", b.Hungry);
            w.Optional("cooking", s.Cooking); w.Field("weapon", b.Weapon.Name());
            w.Name("weapons"); SaveJson.Write(s.Weapons, w);
            w.Name("inv"); SaveJson.Write(s.Pack, w);
            w.EndObject();
        }

        private static void Write(in EntityState e, JsonWriter w)
        {
            w.BeginObject();
            w.Field("id", e.Id); w.Field("k", e.Kind.Name()); w.Field("x", e.X); w.Field("y", e.Y); w.Field("z", e.Z); w.Field("yaw", e.Yaw); w.Field("a", e.Animation); w.Field("at", e.AnimationTime);
            w.Optional("s", e.Speed); w.Optional("hp", e.Health); w.Optional("l", e.Light); w.Optional("n", e.Name);
            w.Optional("w", e.Weapon?.Name()); w.Optional("v", e.Look); w.Optional("c", e.Calling?.Name());
            w.EndObject();
        }

        private static void Write(GameEvent message, JsonWriter w)
        {
            w.BeginObject();
            switch (message)
            {
                case HitEvent e:
                    w.Field("e", "hit"); w.Field("id", e.Target); w.Field("by", e.By); w.Field("dmg", e.Damage); w.Field("x", e.X); w.Field("y", e.Y); w.Field("z", e.Z); w.Field("r", e.Result.Name());
                    break;
                case SoundEvent e: w.Field("e", "sound"); w.Field("s", e.Sound); w.Field("x", e.X); w.Field("y", e.Y); w.Field("z", e.Z); w.Field("v", e.Volume); break;
                case SayEvent e: w.Field("e", "say"); w.Field("id", e.Speaker); w.Field("name", e.Name); w.Field("text", e.Text); break;
                case ToastEvent e: w.Field("e", "toast"); w.Field("text", e.Text); w.Field("to", e.To); break;
                case LoreEvent e: w.Field("e", "lore"); w.Field("entry", e.Lesson.Entry.Name()); w.Field("line", e.Lesson.Line); w.Field("to", e.To); break;
                case ShopEvent e: Write(e, w); break;
                case PhaseEvent e: w.Field("e", "phase"); w.Field("phase", e.Phase.Name()); break;
                case DeathEvent e: w.Field("e", "death"); w.Field("id", e.Id); break;
                default: throw new ArgumentException($"Unknown event: {message.GetType().Name}.", nameof(message));
            }
            w.EndObject();
        }

        private static void Write(ShopEvent e, JsonWriter w)
        {
            w.Field("e", "shop"); w.Field("npc", e.Trader); w.Field("to", e.To); w.Field("again", e.Again); w.Field("purse", e.Purse);
            w.Name("stock").BeginArray();
            foreach (StockLine s in e.Stock)
            {
                w.BeginObject();
                w.Field("item", s.Goods.Name); w.Field("price", s.Price);
                if (s.Rare) w.Field("rare", true);
                w.EndObject();
            }
            w.EndArray();
            w.Name("sells").BeginArray();
            foreach (Offer o in e.Offers) { w.BeginObject(); w.Field("item", o.Item.Name()); w.Field("price", o.Price); w.EndObject(); }
            w.EndArray();
            if (e.Haggle == null) return;
            w.Name("haggle").BeginObject();
            w.Field("won", e.Haggle.Won); w.Field("done", e.Haggle.Done); w.Field("sour", e.Haggle.Sour);
            w.EndObject();
        }
    }
}
