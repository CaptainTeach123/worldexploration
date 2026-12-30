using System;
using System.Collections.Generic;
using System.Linq;
using LongNight.Rules;

namespace LongNight.Balance
{
    internal sealed class Outcome
    {
        public bool Won, Escaped, Ran;
        /// <summary>From the meeting to the end.</summary>
        public double Seconds;
        /// <summary>Health that the beast had left, as a share.</summary>
        public double Left;
        public int Dead, Falls, Ripostes;
        /// <summary>Health that the travellers lost, and that they won back.</summary>
        public double Taken;
        public readonly Dictionary<string, int> Hits = new Dictionary<string, int>();
    }

    internal static class Duel
    {
        [ThreadStatic] private static WorldMap? _map;

        /// <summary>A place on the road where each beast hunts.</summary>
        private static double PlaceOf(CreatureKind k) => k == CreatureKind.Hound ? 1700 : k == CreatureKind.Marrow ? 2900 : k == CreatureKind.Warden ? 3560 : k == CreatureKind.Voice ? 4300 : 6100;

        /// <summary>One night with one beast. The same seed gives the same night.</summary>
        public static Outcome Fight(CreatureKind kind, IReadOnlyList<CallingId> team, Temper temper, int seed, double limit = 900, bool isFirst = false)
        {
            WorldMap map = _map ??= new WorldMap();
            var random = new Random(seed * 31 + 7);
            var s = new GameServer(map, new GameServerOptions { Seed = (uint)seed, AllowDevCommands = true, Cycle = new DayCycle(1, 0.5, 9000), Pace = Pace.Default }.OldNight());
            List<Fighter> bots = team.Select((c, i) => new Fighter(s, $"B{i}", c, temper, random)).ToList();
            for (int i = 0; i < 4; i++) s.Tick();
            for (int i = 0; i < bots.Count; i++)
            {
                RoadPoint p = map.Terrain.Road.At(PlaceOf(kind) + i % 2 * 2.5);
                bots[i].Dev("tp", p.X + (i > 1 ? 1.5 : -0.5), p.Z);
            }
            for (int i = 0; i < 60; i++) s.Tick();
            foreach (Fighter f in bots) f.Prepare(kind);
            bots[0].Dev($"{(isFirst ? "meet" : "summon")} {kind.Name()}", random.NextDouble() * 6.283, 24);
            Beast b = s.BeastOf(kind);

            var outcome = new Outcome();
            double met = -1;
            string last = "";
            for (int n = 0; n < limit * Simulation.TickRate; n++)
            {
                s.Tick();
                if (met < 0 && b.HasMet) met = s.Now;
                if (Moves.TryGet(b.Animation, out Move move)) last = move.Id;
                foreach (Fighter f in bots) { Count(outcome, f, b, last); f.Step(); }
                outcome.Won = s.Slain.Contains(kind);
                outcome.Escaped = !outcome.Won && b.Asleep && met > 0 && bots.Exists(f => !f.IsDead && f.Self!.Health > 0);
                if (outcome.Won || outcome.Escaped || bots.TrueForAll(f => f.IsDead || f.Self!.Health <= 0)) break;
            }
            outcome.Seconds = s.Now - Math.Max(0, met);
            outcome.Left = outcome.Won ? 0 : b.Health / b.FullHealth;
            outcome.Ran = bots.Exists(f => f.HasFled);
            outcome.Dead = bots.Count(f => f.IsDead || f.Self!.Health <= 0);
            return outcome;
        }

        private static void Count(Outcome o, Fighter f, Beast b, string last)
        {
            foreach (GameEvent e in f.Events)
            {
                if (e is DeathEvent d && d.Id == f.Id) o.Falls++;
                if (!(e is HitEvent h)) continue;
                if (h.Result == HitResult.Riposte && h.By == f.Id) o.Ripostes++;
                if (h.Target != f.Id || h.By != b.Id || h.Damage == 0) continue;
                o.Taken += h.Damage;
                o.Hits.TryGetValue(last, out int before);
                o.Hits[last] = before + 1;
            }
            f.Events.Clear();
        }
    }
}
