using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LongNight.Rules;

namespace LongNight.Balance
{
    /// <summary>
    /// Each calling alone in the middle of eight demons that neither tire nor flee, to see who is the strongest against many
    /// at once. The Professor uses her shadow and her knife. She is the weakest with weapons, and her shadow has no limit on how many it feeds on.
    ///   dotnet run -c Release -- ring [rounds] [demons]
    /// </summary>
    internal static class Ring
    {
        private const double Longest = 120;

        public static void Run(string[] args)
        {
            int rounds = args.Length > 1 ? int.Parse(args[1]) : 40, count = args.Length > 2 ? int.Parse(args[2]) : 8;
            Console.WriteLine($"{count} around one careful bot, {rounds} fights each: won, fallen, and seconds of the middle one of the fights won");
            foreach (string kind in new[] { "ribling", "murmur" })
                for (int step = 1; step <= Depth.Deepest; step++)
                    foreach (CallingId c in Names.Callings.All)
                    {
                        (bool Won, bool Fell, double Time)[] all = Fights(kind, count, step, c, rounds);
                        double[] won = all.Where(f => f.Won).Select(f => f.Time).OrderBy(t => t).ToArray();
                        Console.WriteLine($"{kind,-8} step {step}  {c.Name(),-10} {100 * won.Length / rounds,4}%  {100 * all.Count(f => f.Fell) / rounds,4}%  {(won.Length == 0 ? "-" : won[won.Length / 2].ToString("F1")),6}");
                    }
        }

        internal static (bool Won, bool Fell, double Time)[] Fights(string kind, int count, int step, CallingId calling, int rounds, bool onlyWeapons = false)
        {
            var all = new (bool, bool, double)[rounds];
            Parallel.For(0, rounds, new ParallelOptions { MaxDegreeOfParallelism = 6 }, i => all[i] = Fight(kind, count, step, calling, i + 1, onlyWeapons));
            return all;
        }

        private static (bool, bool, double) Fight(string kind, int count, int step, CallingId calling, int seed, bool onlyWeapons)
        {
            var s = new GameServer(new WorldMap(), new GameServerOptions { Seed = (uint)seed * 7919, AllowDevCommands = true });
            var bot = new NightBot(s, "A", calling, Temper.Careful, new Random(seed * 31 + 7)) { Stay = Stay.Stands, OnlyWeapons = onlyWeapons };
            for (int i = 0; i < 4; i++) s.Tick();
            bot.Dev("road", Night.PlaceOf(step)); bot.Dev("night"); s.Tick(); s.Director.FallSilent(); bot.Dev("peace"); s.Tick(); bot.Prepare();
            bot.Dev("demons " + kind, count, 5); s.Tick();
            s.Packs[s.Packs.Count - 1].IsRelentless = true;
            HashSet<int> mine = s.Fiends.Select(f => f.Id).ToHashSet(); double from = s.Now;
            while (s.Now - from < Longest)
            {
                s.Tick();
                // Nobody else joins in.
                foreach (Fiend f in s.Fiends) if (!mine.Contains(f.Id)) f.Vanish();
                if (bot.IsDead || !s.Players[0].IsUp) return (false, true, s.Now - from);
                if (!s.Fiends.Any(f => mine.Contains(f.Id))) return (true, false, s.Now - from);
                bot.Events.Clear(); bot.Step();
            }
            return (false, false, Longest);
        }
    }
}
