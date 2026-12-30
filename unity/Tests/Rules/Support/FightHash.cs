using System;
using System.Collections.Generic;
using System.Linq;
using LongNight.Balance;

namespace LongNight.Rules.Tests
{
    /// <summary>
    /// A whole fight between bots and a beast as one number: every bit of everybody in it, of every mark and wait, and
    /// every word that was sent of it, in every tick. Two versions that give the same number played the same fight.
    /// </summary>
    internal static class FightHash
    {
        /// <param name="options">Everything but seed, cycle and pace, which this sets.</param>
        public static (uint Hash, int Ticks, int Hits, bool Won) Play(WorldMap map, GameServerOptions options, CreatureKind kind, CallingId[] team, Temper temper, int seed, int most = 18000)
        {
            var random = new Random(seed * 31 + 7);
            options.Seed = (uint)seed; options.AllowDevCommands = true; options.Cycle = new DayCycle(1, 0.5, 9000); options.Pace = Pace.Default;
            var s = new GameServer(map, options);
            List<Fighter> bots = team.Select((c, i) => new Fighter(s, $"B{i}", c, temper, random)).ToList();
            for (int i = 0; i < 4; i++) s.Tick();
            for (int i = 0; i < bots.Count; i++)
            {
                RoadPoint p = map.Terrain.Road.At(kind == CreatureKind.Hound ? 1700 : kind == CreatureKind.Marrow ? 2900 : kind == CreatureKind.Warden ? 3560 : kind == CreatureKind.Voice ? 4300 : 6100);
                bots[i].Dev("tp", p.X + i * 1.5 - 2, p.Z);
            }
            for (int i = 0; i < 60; i++) s.Tick();
            foreach (Fighter f in bots) f.Prepare(kind);
            bots[0].Dev($"summon {kind.Name()}", random.NextDouble() * 6.283, 24);
            Beast b = s.BeastOf(kind);
            var h = new StateHash();
            int n = 0, hits = 0;
            for (; n < most; n++)
            {
                s.Tick();
                Look(h, s, bots.SelectMany(f => f.Events));
                foreach (Fighter f in bots) { hits += f.Events.Count(e => e is HitEvent); f.Events.Clear(); f.Step(); }
                if (s.Slain.Contains(kind) || b.Asleep || bots.TrueForAll(f => f.IsDead || f.Self!.Health <= 0)) break;
            }
            return (h.Value, n, hits, s.Slain.Contains(kind));
        }

        public static void Look(StateHash h, GameServer s, IEnumerable<GameEvent> events)
        {
            h.Whole((int)StateHash.Of(s));
            foreach (Beast b in s.Beasts)
                h.Exact(b.X, b.Y, b.Z, b.Yaw, b.Health, b.FullHealth, b.Speed, b.Shaken, b.OpenUntil, b.RiposteUntil, b.BareUntil, b.Kept, b.Lonely, b.Shunned, b.Clock, b.Timer, b.Drive, b.AnimationStart)
                    .Text(b.Animation).Text(b.Asleep ? "asleep" : b.Hidden ? "hidden" : "awake").Whole(b.Target).Whole(b.RiposteBy).Whole(b.Manner);
            foreach (Telegraph t in s.Telegraphs) h.Exact(t.X, t.Z, t.Yaw, t.LandsAt).Whole(t.Id).Whole(t.By).Text(t.Move.Id).Whole(t.HasLanded ? 1 : 0).Whole(t.IsSet ? 1 : 0);
            foreach (ServerPlayer p in s.Players)
                h.Exact(p.Owed.Amount, p.Mending, p.Mana, p.ShadowTook, p.Soothing, p.Herb, p.SpellReadyAt, p.AuraReadyAt, p.Charm.Grace, p.Charm.PactUntil, p.Charm.CrownUntil, p.Charm.SeenUntil, p.DownSince)
                    .Whole(p.Charm.Thorns).Whole(p.TimesFallen).Whole((int)p.Body.Aura).Whole((int)p.Body.Boons).Whole(p.Struck.Count);
            h.Whole((int)((ICreatureWorld)s).Random.State).Whole((int)s.Random.State);
            var w = new JsonWriter();
            ServerMessageJson.Write(new EventsMessage(events.ToArray()), w);
            h.Text(w.ToString());
        }
    }
}
