#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>Writes server messages as JSON. <see cref="ServerMessageReader"/> reads them.</summary>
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
                case DeadMessage m: w.Field("t", "dead"); w.Name("report"); SaveJson.Write(m.Report, w); break;
                case WaitMessage m: w.Field("t", "wait"); w.Field("why", m.Reason); break;
                case TownMessage m:
                    w.Field("t", "town"); w.Field("lamps", m.State.Lamps.ToText()); w.Field("doors", m.State.Doors.ToText()); w.Field("shutters", m.State.Shutters.ToText()); w.Field("windows", m.State.Windows.ToText());
                    w.Field("smoke", m.State.Smoke.ToText()); w.Field("stalls", m.State.Stalls.ToText()); w.Field("shops", m.State.Shops.ToText());
                    break;
                case PongMessage m: w.Field("t", "pong"); w.Field("c", m.Clock); break;
                default: throw new ArgumentException($"Unknown message: {message.GetType().Name}.", nameof(message));
            }
            w.EndObject();
        }

        private static void Write(WelcomeMessage m, JsonWriter w)
        {
            w.Field("t", "welcome"); w.Field("id", m.Id); w.Field("token", m.Token); w.Field("tick", m.Tick); w.Field("wild", (long)m.Wild);
            w.Name("cycle").BeginObject();
            w.Field("dawn", m.Cycle.Dawn); w.Field("daylight", m.Cycle.Daylight); w.Field("twilight", m.Cycle.Twilight); w.Field("night", m.Cycle.Night);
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
            w.Field("t", m.World.Time); w.Field("day", m.World.Day); w.Field("weather", m.World.Weather.Name()); w.Field("wet", m.World.Wetness); w.Field("gate", m.World.GateOpen); w.Field("hush", m.World.Hush);
            w.EndObject();
            w.Name("quest"); Write(m.Quest, w);
            w.Name("party").BeginArray();
            foreach (PartyMember p in m.Party) Write(p, w);
            w.EndArray();
            if (m.Telegraphs.Count > 0) { w.Name("tells"); Write(m.Telegraphs, w); }
        }

        internal static void Write(in QuestState q, JsonWriter w)
        {
            w.BeginObject();
            w.Field("stage", q.Stage); w.Field("title", q.Title); w.Field("text", q.Text); w.Optional("tx", q.Target?.X); w.Optional("tz", q.Target?.Z);
            w.EndObject();
        }

        private static void Write(in PartyMember p, JsonWriter w)
        {
            w.BeginObject();
            w.Field("id", p.Id); w.Field("name", p.Name); w.Field("cls", p.Calling.Name()); w.Field("hp", p.Health); w.Field("x", p.X); w.Field("z", p.Z); w.Field("down", p.Down);
            if (p.Closed) w.Field("closed", true);
            if (p.Chosen) w.Field("chosen", true);
            w.EndObject();
        }

        internal static void Write(IReadOnlyList<TelegraphState> blows, JsonWriter w)
        {
            w.BeginArray();
            foreach (TelegraphState t in blows) Write(t, w);
            w.EndArray();
        }

        private static void Write(in TelegraphState t, JsonWriter w)
        {
            w.BeginObject();
            w.Field("id", t.Id); w.Field("by", t.By); w.Field("m", t.Move.Id); w.Field("x", t.Mark.X); w.Field("z", t.Mark.Z); w.Field("yaw", t.Mark.Yaw); w.Field("at", t.LandsAtMs); w.Field("set", t.IsSet);
            if (t.Mark.Points.Count > 0) { w.Name("pts"); Write(t.Mark.Points, w); }
            w.EndObject();
        }

        private static void Write(IReadOnlyList<GroundPoint> points, JsonWriter w)
        {
            w.BeginArray();
            foreach (GroundPoint p in points) { w.BeginArray(); w.Value(p.X); w.Value(p.Z); w.EndArray(); }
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
            w.Field("oil", s.Oil); w.Field("lantern", s.LanternLit); w.Field("cls", b.Calling.Name()); w.Field("food", s.Food); w.Field("hungry", b.Hungry);
            w.Optional("cooking", s.Cooking); w.Field("weapon", b.Weapon.Name());
            w.Field("tempo", b.Tempo); w.Field("hemmed", b.Hemmed); w.Field("dim", s.IsDim); w.Field("full", s.MaxHealth); w.Field("xp", s.Experience);
            w.Field("boon", (int)b.Boons); w.Field("owed", s.Owed); w.Field("mend", s.Mending); w.Optional("ebb", s.TimeLeft);
            if (s.Aura != null) { w.Field("aura", s.Aura.Value.Name()); w.Field("mana", s.Mana); w.Field("spellWait", s.SpellWait); w.Field("auraWait", s.AuraWait); }
            else if (s.SpellWait > 0) w.Field("spellWait", s.SpellWait);
            if (b.Riposte > 0) w.Field("riposte", b.Riposte);
            if (b.HookOut > 0 || b.HookHolds != 0) { w.Field("hookX", b.HookX); w.Field("hookY", b.HookY); w.Field("hookZ", b.HookZ); w.Field("hookYaw", b.HookYaw); w.Field("hookOut", b.HookOut); w.Field("hookHolds", b.HookHolds); }
            if (s.Answered > 0) w.Field("answered", s.Answered);
            w.Field("spared", s.IsSpared); w.Field("lost", s.IsOverlooked); w.Field("pact", s.IsUnderPact); w.Field("rest", s.IsResting);
            WriteBelongings(s, w);
            w.EndObject();
        }

        /// <summary>The part of a player that seldom changes, as fields of an object that is open. <see cref="SnapshotPacker"/> sends it by itself.</summary>
        internal static void WriteBelongings(SelfState s, JsonWriter w)
        {
            w.Field("sated", s.Sated);
            w.Name("weapons"); SaveJson.Write(s.Weapons, w);
            w.Name("inv"); SaveJson.Write(s.Pack, w);
            w.Name("trophies"); SaveJson.Write(s.Trophies, w);
            w.Name("worn").BeginArray();
            foreach (TrophyId id in s.Worn) w.Value(id.Name());
            w.EndArray();
            w.Name("rites").BeginObject();
            foreach (RiteState r in s.Rites) w.Field(r.Id.Name(), r.Left);
            w.EndObject();
            if (s.Tracks != null) { w.Name("tracks"); Write(s.Tracks, w); }
        }

        private static void Write(in EntityState e, JsonWriter w)
        {
            w.BeginObject();
            w.Field("id", e.Id); w.Field("k", e.Kind.Name()); w.Field("x", e.X); w.Field("y", e.Y); w.Field("z", e.Z); w.Field("yaw", e.Yaw); w.Field("a", e.Animation); w.Field("at", e.AnimationTime);
            w.Optional("s", e.Speed); w.Optional("hp", e.Health); w.Optional("l", e.Light); w.Optional("n", e.Name);
            w.Optional("w", e.Weapon?.Name()); w.Optional("v", e.Look); w.Optional("p", e.Prop); w.Optional("c", e.Calling?.Name());
            w.Optional("m", e.Manner); w.Optional("look", e.Target); if (e.Bare) w.Field("bare", true); w.Optional("aura", e.Aura?.Name());
            if (e.Ails != Ail.None) w.Field("ails", (int)e.Ails);
            if (e.Gleam != 0) w.Field("gleam", e.Gleam);
            w.Optional("tempo", e.Tempo); w.Optional("reach", e.Reach);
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
                case SoundEvent e:
                    w.Field("e", "sound"); w.Field("s", e.Sound); w.Field("x", e.X); w.Field("y", e.Y); w.Field("z", e.Z); w.Field("v", e.Volume);
                    if (e.Pitch != 1) w.Field("p", e.Pitch);
                    w.Optional("cue", e.Cue);
                    break;
                case SayEvent e: w.Field("e", "say"); w.Field("id", e.Speaker); w.Field("name", e.Name); w.Field("text", e.Text); break;
                case ToastEvent e: w.Field("e", "toast"); w.Field("text", e.Text); w.Field("to", e.To); break;
                case LoreEvent e: w.Field("e", "lore"); w.Field("entry", e.Lesson.Entry.Name()); w.Field("line", e.Lesson.Line); w.Field("to", e.To); break;
                case ShopEvent e: Write(e, w); break;
                case PhaseEvent e: w.Field("e", "phase"); w.Field("phase", e.Phase.Name()); break;
                case DeathEvent e: w.Field("e", "death"); w.Field("id", e.Id); break;
                case BeastEvent e: w.Field("e", "beast"); w.Field("what", e.Deed.Name()); w.Field("k", e.Beast.Name()); w.Field("id", e.Id); w.Field("m", e.Manner); w.Field("x", e.X); w.Field("z", e.Z); break;
                case OmenEvent e: w.Field("e", "omen"); w.Field("k", e.Beast.Name()); w.Field("n", e.Number); w.Field("text", e.Words); w.Optional("x", e.Sign?.X); w.Optional("z", e.Sign?.Z); w.Field("to", e.To); break;
                case CounselEvent e: w.Field("e", "counsel"); w.Field("title", e.Title); w.Field("text", e.Text); w.Field("to", e.To); break;
                case CureEvent e: w.Field("e", "cure"); w.Field("k", e.Kind.Name()); w.Field("by", e.By); w.Field("id", e.Target); break;
                case TrophyEvent e: w.Field("e", "trophy"); w.Field("id", e.Id.Name()); w.Field("degree", e.Degree); w.Field("to", e.To); break;
                case PackEvent e: w.Field("e", "pack"); w.Field("what", e.Deed.Name()); w.Field("id", e.Pack); w.Field("to", e.Player); w.Field("n", e.Size); w.Field("x", e.X); w.Field("z", e.Z); break;
                case FellEvent e: w.Field("e", "fell"); w.Field("id", e.Id); w.Field("by", e.By); w.Field("k", e.Kind.Name()); w.Field("heavy", e.IsHeavy); w.Field("how", e.How.Name()); break;
                case TauntEvent e: w.Field("e", "taunt"); w.Field("what", e.Moment.Name()); w.Field("by", e.Speaker); w.Field("to", e.To); w.Field("x", e.X); w.Field("y", e.Y); w.Field("z", e.Z); break;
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
