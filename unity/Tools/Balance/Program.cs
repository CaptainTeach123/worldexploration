using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LongNight.Rules;

namespace LongNight.Balance
{
    /// <summary>
    /// Tables of fights between bots and beasts.
    ///   dotnet run -c Release -- [rounds] [names of beasts] [names of callings, for those who are alone] [alone] [two] [four] [careless] [practised] [escape] [first] [warned] [helped] [mindful]
    /// With "night" as the first word it plays whole nights among the packs instead: see <see cref="Night"/>, and with "swarm" what so many at once cost: <see cref="SwarmCost"/>, and with "ring" each calling in the middle of eight demons: <see cref="Ring"/>.
    /// Without names it plays all. Run it after any change to moves, beasts, weapons, callings or trophies.
    /// </summary>
    internal static class Program
    {
        private static void Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "swarm") { SwarmCost.Run(args); return; }
            if (args.Length > 0 && args[0] == "ring") { Ring.Run(args); return; }
            if (args.Length > 0 && (args[0] == "night" || args[0] == "trace")) { Night.Run(args); return; }
            int rounds = args.Select(a => int.TryParse(a, out int n) ? n : 0).Append(0).Max();
            if (rounds == 0) rounds = 60;
            List<CreatureKind> beasts = Names.Creatures.All.Where(k => args.Contains(k.Name())).ToList();
            if (beasts.Count == 0) beasts = Names.Creatures.All.ToList();
            string[] sets = { "alone", "two", "four", "careless", "practised", "escape", "first", "warned", "helped", "mindful" };
            bool Wants(string set) => args.Contains(set) || !args.Intersect(sets).Any();

            CallingId[][] single = Names.Callings.All.Where(c => args.Contains(c.Name()) || !args.Intersect(Names.Callings.All.Select(n => n.Name())).Any()).Select(c => new[] { c }).ToArray();
            CallingId[][] pairs = { new[] { CallingId.Soldier, CallingId.Cook }, new[] { CallingId.Merchant, CallingId.Farmer }, new[] { CallingId.Veteran, CallingId.Cook }, new[] { CallingId.Soldier, CallingId.Veteran } };
            CallingId[] old = { CallingId.Soldier, CallingId.Merchant, CallingId.Farmer, CallingId.Cook };
            // A Veteran in the place of each kind of fighter, and beside all of them but the merchant.
            CallingId[][] full = { old, new[] { CallingId.Veteran, CallingId.Merchant, CallingId.Farmer, CallingId.Cook }, new[] { CallingId.Soldier, CallingId.Veteran, CallingId.Farmer, CallingId.Cook } };
            // What a Professor is worth to others: one more in the company, or she in the place of somebody else.
            CallingId[][] helped =
            {
                new[] { CallingId.Soldier }, new[] { CallingId.Soldier, CallingId.Merchant }, new[] { CallingId.Soldier, CallingId.Professor },
                new[] { CallingId.Soldier, CallingId.Merchant, CallingId.Farmer }, old, new[] { CallingId.Soldier, CallingId.Merchant, CallingId.Farmer, CallingId.Professor },
            };
            if (Wants("alone")) Table("Careful, first attempt, alone", Temper.Careful, single, beasts, rounds);
            if (Wants("two")) Table("Careful, first attempt, two together", Temper.Careful, pairs, beasts, rounds);
            if (Wants("four")) Table("Careful, first attempt, four together", Temper.Careful, full, beasts, rounds);
            if (Wants("helped")) Table("Careful, first attempt, with and without a Professor", Temper.Careful, helped, beasts, rounds);
            if (Wants("practised")) Table("Practised, alone", Temper.Practised, single, beasts, rounds);
            if (Wants("mindful"))
            {
                Table("Careful, alone, and sees to a wound after the first heavy blow", Temper.Mindful, single, beasts, rounds);
                Table("Practised, alone, and sees to a wound after the first heavy blow", Temper.MindfulPractised, single, beasts, rounds);
            }
            if (Wants("careless")) Table("Careless, without the lore, alone", Temper.Careless, new[] { new[] { CallingId.Soldier }, new[] { CallingId.Cook } }, beasts, rounds);
            if (Wants("first"))
            {
                Table("The first beast that they ever meet, careless", Temper.Careless, single, beasts, rounds, true);
                Table("The first beast that they ever meet, careful", Temper.Careful, single, beasts, rounds, true);
            }
            if (Wants("warned"))
            {
                Table("A later beast, careless, runs when badly hurt", Temper.Warned, single, beasts, rounds);
                Table("A later beast, careless, brought what the advice named, runs when badly hurt", Temper.Advised, single, beasts, rounds);
            }
            if (Wants("escape")) Table("Careful, and runs when hurt with no bandage left, alone", Temper.Wary, single, beasts, rounds);
        }

        private static void Table(string title, Temper temper, CallingId[][] teams, List<CreatureKind> beasts, int rounds, bool isFirst = false)
        {
            Console.WriteLine($"\n{title} ({rounds} fights each)\n{"",-8}{"",-32}{"won",6}{"ran",6}{"away",6}{"s won",7}{"s all",7}{"left",6}{"dead",6}{"falls",7}{"lost hp",9}{"ripostes",10}  hits by move");
            var all = new List<Outcome>();
            foreach (CreatureKind k in beasts)
            {
                var ofBeast = new List<Outcome>();
                foreach (CallingId[] team in teams)
                {
                    var outcomes = new Outcome[rounds];
                    Parallel.For(0, rounds, i => outcomes[i] = Duel.Fight(k, team, temper, (i + 1) * 7919 + (int)k, isFirst: isFirst));
                    Print(k.Name(), string.Join("+", team.Select(c => c.Name())), outcomes);
                    ofBeast.AddRange(outcomes);
                }
                if (teams.Length > 1) Print(k.Name(), "all", ofBeast);
                all.AddRange(ofBeast);
            }
            if (beasts.Count < 2) return;
            // Every team against all beasts, because the chance in one line is large.
            for (int i = 0; i < teams.Length && teams.Length > 1; i++) { int at = i; Print("", string.Join("+", teams[i].Select(c => c.Name())), all.Where((_, n) => n / rounds % teams.Length == at).ToList()); }
            Print("", "every beast", all);
        }

        private static void Print(string beast, string team, IReadOnlyCollection<Outcome> all)
        {
            List<Outcome> won = all.Where(o => o.Won).ToList(), lost = all.Where(o => !o.Won).ToList();
            static double Mean(IEnumerable<double> v) => v.DefaultIfEmpty(0).Average();
            string hits = string.Join(", ", all.SelectMany(o => o.Hits).GroupBy(h => h.Key).OrderByDescending(g => g.Sum(h => h.Value)).Take(7).Select(g => $"{g.Key[(g.Key.IndexOf('_') + 1)..]} {g.Sum(h => h.Value) / (double)all.Count:F1}"));
            Console.WriteLine($"{beast,-8}{team,-32}{won.Count * 100.0 / all.Count,5:F0}%{all.Count(o => o.Ran) * 100.0 / all.Count,5:F0}%{all.Count(o => o.Escaped) * 100.0 / all.Count,5:F0}%{Mean(won.Select(o => o.Seconds)),7:F0}{Mean(all.Select(o => o.Seconds)),7:F0}{Mean(lost.Select(o => o.Left)) * 100,5:F0}%"
                + $"{Mean(all.Select(o => (double)o.Dead)),6:F1}{Mean(all.Select(o => (double)o.Falls)),7:F1}{Mean(all.Select(o => o.Taken)),9:F0}{Mean(all.Select(o => (double)o.Ripostes)),10:F1}  {hits}");
        }
    }
}
