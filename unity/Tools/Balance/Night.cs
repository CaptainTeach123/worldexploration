using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using LongNight.Rules;

namespace LongNight.Balance
{
    /// <summary>What came of one night among the packs.</summary>
    internal sealed class NightResult
    {
        public int Falls, Dead, Players, Waves, Slain, Rose, Beaten, Burnt, Marks, Hits, HitsOnChosen, Unmarked, Taunts, MostAlive;
        public double Health, Bandages, Pressed, Apart, Lost, LostByLast, Milliseconds, Slowest, FirstPress = -1;
        public Dictionary<string, int> Blows = new Dictionary<string, int>();
        public string Seen = "";
    }

    /// <summary>
    /// Whole nights between bots and packs, with the real minds on the real land.
    ///   dotnet run -c Release -- night [rounds] [step 1 to 4] [careful|careless] [walk|camp|stand] [1|2|4] [names of callings, for each of them alone and in a company] [unshaded]
    ///   dotnet run -c Release -- trace [step] [seed] [players] [file]     every place of everybody as text, to draw a hunt from above
    /// </summary>
    internal static class Night
    {
        [ThreadStatic] private static WorldMap? _map;
        private static readonly CallingId[][] Teams =
        {
            Array.Empty<CallingId>(), new[] { CallingId.Soldier }, new[] { CallingId.Soldier, CallingId.Cook }, new[] { CallingId.Soldier, CallingId.Cook, CallingId.Farmer }, new[] { CallingId.Soldier, CallingId.Farmer, CallingId.Cook, CallingId.Professor },
        };

        /// <summary>Metres along the road in the middle of each step.</summary>
        internal static double PlaceOf(int step) => step == 1 ? 260 : step == 2 ? 1240 : step == 3 ? 2500 : 3500;

        public static NightResult Play(int step, IReadOnlyList<CallingId> team, Temper temper, int seed, Stay stay, double keeps = 3, double lags = 0, StreamWriter? trace = null, bool presses = true)
        {
            WorldMap map = _map ??= new WorldMap();
            var random = new Random(seed * 31 + 7);
            var s = new GameServer(map, new GameServerOptions { Seed = (uint)seed * 7919, AllowDevCommands = true });
            List<NightBot> bots = team.Select((c, i) => new NightBot(s, $"B{i}", c, temper, random) { Stay = stay, Keeps = keeps, Lags = i == team.Count - 1 ? lags : 0 }).ToList();
            for (int i = 0; i < 4; i++) s.Tick();
            for (int i = 0; i < bots.Count; i++)
            {
                RoadPoint p = map.Terrain.Road.At(PlaceOf(step) - (i == bots.Count - 1 ? lags : i * 1.6));
                bots[i].Dev("tp", p.X + (i % 2 - 0.5) * 2, p.Z);
            }
            bots[0].Dev("dusk"); s.Tick();
            foreach (NightBot b in bots) b.Prepare();
            // Great beasts have a table of their own.
            s.Director.FallSilent();
            var r = new NightResult { Players = bots.Count };
            s.PackEnded = e => { r.Rose += e.Size; r.Slain += e.Slain; if (e.How == PackEnding.Beaten) r.Beaten++; if (e.How == PackEnding.Burnt) r.Burnt++; };
            var marked = new HashSet<int>();
            var clock = new Stopwatch();
            int ticks = 0;
            double all = 0;
            var health = bots.Select(b => b.Self!.Health).ToArray();
            var push = new Dictionary<int, (double, double)>();
            for (; ; ticks++)
            {
                if (!presses) foreach (Pack k in s.Packs) k.MayPress = false;
                clock.Restart(); s.Tick(); double ms = clock.Elapsed.TotalMilliseconds;
                all += ms; if (ticks > 60) r.Slowest = Math.Max(r.Slowest, ms);
                r.MostAlive = Math.Max(r.MostAlive, s.FiendCount);
                foreach (Telegraph t in s.Telegraphs) if (marked.Add(t.By * 100000 + t.Id)) r.Marks++;
                bool isPressed = s.Packs.Exists(k => k.Mind.Current == PackMind.Press);
                if (isPressed) { r.Pressed += Simulation.Step; if (r.FirstPress < 0) r.FirstPress = s.Now; }
                for (int i = 0; i < bots.Count; i++)
                {
                    NightBot b = bots[i];
                    foreach (GameEvent e in b.Events)
                    {
                        if (e is DeathEvent d && d.Id == b.Id) r.Falls++;
                        if (e is TauntEvent q && q.To == b.Id) r.Taunts++;
                        if (!(e is HitEvent h) || h.Target != b.Id || h.Damage == 0) continue;
                        r.Hits++; r.Lost += h.Damage;
                        if (i == bots.Count - 1) r.LostByLast += h.Damage;
                        if (s.Packs.Exists(k => k.Chosen == b.Id)) r.HitsOnChosen++;
                        string blow = s.Players.Find(p => p.Id == b.Id)?.FoeBlow ?? "?";
                        r.Blows.TryGetValue(blow, out int before); r.Blows[blow] = before + 1;
                    }
                    b.Events.Clear();
                    b.Step();
                }
                foreach (ServerPlayer p in s.Players)
                {
                    if (!p.IsUp || bots.Count < 2) continue;
                    double nearest = s.Players.Where(q => q != p && q.IsUp).Select(q => q.DistanceTo(p.Body.X, p.Body.Z)).DefaultIfEmpty(0).Min();
                    if (isPressed && nearest > 6) r.Apart += Simulation.Step;
                }
                if (trace != null && ticks % 3 == 0) Write(trace, s);
                if (s.Clock.Phase == DayPhase.Day || bots.TrueForAll(b => b.IsDead)) break;
            }
            for (int i = 0; i < 150; i++) s.Tick();
            r.Milliseconds = all / Math.Max(1, ticks);
            r.Dead = bots.Count(b => b.IsDead);
            r.Health = bots.Where(b => !b.IsDead).Select(b => b.Self!.Health / b.Self.MaxHealth).DefaultIfEmpty(0).Average();
            r.Bandages = bots.Average(b => 4.0 - b.Bandages);
            r.Waves = s.Players.Select(p => p.Waves).DefaultIfEmpty(0).Max();
            r.Unmarked = s.FiendCount;
            return r;
        }

        internal static void Write(StreamWriter w, GameServer s)
        {
            string N(double v) => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
            foreach (ServerPlayer p in s.Players) w.WriteLine($"{N(s.Now)} P {p.Id} {N(p.Body.X)} {N(p.Body.Z)} {N(p.Aim)} {p.Body.Action} {N(p.Share)}");
            foreach (Fiend f in s.Fiends) w.WriteLine($"{N(s.Now)} {(f.Nature.IsLeader ? "L" : f.Kind.ToString().Substring(0, 1))} {f.Id} {N(f.X)} {N(f.Z)} {N(f.Yaw)} {f.Animation} {N(f.Health / f.FullHealth)} {f.Pack.Id} {f.Order.Gait} {f.Pack.Chosen} {(f.Presses ? 1 : 0)}");
            foreach (Pack k in s.Packs) w.WriteLine($"{N(s.Now)} K {k.Id} {N(k.X)} {N(k.Z)} 0 {k.Mind.Current.Name} {N(k.Nerve)} {N(k.Courage)} {k.Temper} {N(k.Want)}");
        }

        public static void Run(string[] args)
        {
            if (args[0] == "trace")
            {
                int at = int.Parse(args[1]), seed = int.Parse(args[2]), players = int.Parse(args[3]);
                using var w = new StreamWriter(args[4]);
                Play(at, Teams[players], Temper.Careful, seed, args.Contains("stand") ? Stay.Stands : args.Contains("camp") ? Stay.Camps : Stay.Walks, trace: w);
                return;
            }
            int rounds = args.Skip(1).Select(a => int.TryParse(a, out int n) && n > 4 ? n : 0).Append(0).Max();
            if (rounds == 0) rounds = 60;
            int[] steps = args.Skip(1).Where(a => a.StartsWith("step")).Select(a => int.Parse(a.Substring(4))).DefaultIfEmpty(0).ToArray();
            if (steps[0] == 0) steps = new[] { 1, 2, 3, 4 };
            Stay stay = args.Contains("camp") ? Stay.Camps : args.Contains("stand") ? Stay.Stands : Stay.Walks;
            List<CallingId> named = Names.Callings.All.Where(c => args.Contains(c.Name())).ToList();
            if (named.Count > 0) { ByCalling(named, steps, rounds, stay, args); return; }
            int[] teams = args.Where(a => a.StartsWith("team")).Select(a => int.Parse(a.Substring(4))).DefaultIfEmpty(0).ToArray();
            if (teams[0] == 0) teams = new[] { 1, 2, 4 };
            foreach (string name in new[] { "careful", "careless" })
            {
                if (args.Contains(name == "careful" ? "careless" : "careful")) continue;
                Console.WriteLine($"\n{name}, {stay}, {rounds} nights each");
                Console.WriteLine("step  bots  all live  dead  falls  health  bandages  waves  slain/rose  in it (s)  first at  apart (s)  hits  on chosen  marks  taunts  most  ms    slowest");
                foreach (int step in steps)
                    foreach (int players in teams)
                        Row(step, players.ToString(), Many(rounds, seed => Play(step, Teams[players], name == "careful" ? Temper.Careful : Temper.Careless, seed, stay, name == "careful" ? 3 : 7)));
            }
            foreach (CallingId c in Names.Callings.All)
            {
                if (!args.Contains(c.Name())) continue;
                NightBot.UsesShadow = !args.Contains("unshaded");
                Console.WriteLine($"\n{c.Name()}, alone, careful");
                foreach (int step in steps) Row(step, c.Name().Substring(0, 4), Many(rounds, seed => Play(step, new[] { c }, Temper.Careful, seed, stay)));
            }
            if (args.Contains("apart"))
            {
                Console.WriteLine("\nfour together, and the last of them 15 m behind: health that the last one lost in a night, and falls");
                foreach (int step in steps)
                    foreach (double lags in new[] { 0.0, 15 })
                        Row(step, lags == 0 ? "close" : "15 m", Many(rounds, seed => Play(step, Teams[4], Temper.Careful, seed, stay, 3, lags)));
            }
            if (args.Contains("press"))
            {
                Console.WriteLine("\nwith and without pressing");
                foreach (int step in steps)
                    foreach (string who in new[] { "careful", "careless" })
                        foreach (bool presses in new[] { true, false })
                            Row(step, (who == "careful" ? "4" : "c4") + (presses ? "+" : "-"), Many(rounds, seed => Play(step, Teams[4], who == "careful" ? Temper.Careful : Temper.Careless, seed, stay, who == "careful" ? 3 : 7, presses: presses)));
            }
        }

        /// <summary>One calling after another, alone and in the place of the farmer in a company of four.</summary>
        private static void ByCalling(List<CallingId> named, int[] steps, int rounds, Stay stay, string[] args)
        {
            foreach (string name in new[] { "careful", "careless" })
            {
                if (args.Contains(name == "careful" ? "careless" : "careful")) continue;
                Temper temper = name == "careful" ? Temper.Careful : Temper.Careless; double keeps = name == "careful" ? 3 : 7;
                Console.WriteLine($"\n{name}, {stay}, {rounds} nights each: alone, and with a soldier, a cook and a professor\nstep  who   all live  dead  falls  health  bandages  waves  slain/rose  in it (s)  first at  apart (s)  hits  on chosen  marks  taunts  most  ms    slowest");
                foreach (int step in steps)
                {
                    foreach (CallingId c in named) Row(step, c.Name().Substring(0, 4), Many(rounds, seed => Play(step, new[] { c }, temper, seed, stay, keeps)));
                    foreach (CallingId c in named) Row(step, "+" + c.Name().Substring(0, 3), Many(rounds, seed => Play(step, new[] { CallingId.Soldier, c, CallingId.Cook, CallingId.Professor }, temper, seed, stay, keeps)));
                }
            }
        }

        private static List<NightResult> Many(int rounds, Func<int, NightResult> play)
        {
            var all = new NightResult[rounds];
            System.Threading.Tasks.Parallel.For(0, rounds, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2) }, i => all[i] = play(i + 1));
            return all.ToList();
        }

        private static void Row(int step, string bots, List<NightResult> r)
        {
            double A(Func<NightResult, double> of) => r.Average(of);
            Console.WriteLine($"{step,4}  {bots,4}  {A(x => x.Dead == 0 ? 100 : 0),7:F0}%  {A(x => x.Dead),4:F2}  {A(x => x.Falls),5:F2}  {A(x => x.Health) * 100,5:F0}%  {A(x => x.Bandages),8:F1}  {A(x => x.Waves),5:F1}  {A(x => x.Slain),5:F1}/{A(x => x.Rose),-4:F1}  {A(x => x.Pressed),9:F0}  {A(x => x.FirstPress),8:F0}  {A(x => x.Apart),9:F0}  {A(x => x.Hits),4:F1}  {A(x => x.Hits == 0 ? 0 : 100.0 * x.HitsOnChosen / x.Hits),8:F0}%  {A(x => x.Marks),5:F0}  {A(x => x.Taunts),6:F1}  {r.Max(x => x.MostAlive),4}  {A(x => x.Milliseconds),4:F2}  {A(x => x.Slowest),6:F1}   lost by last {A(x => x.LostByLast):F0} of {A(x => x.Lost):F0}, left {r.Max(x => x.Unmarked)}");
        }
    }
}
