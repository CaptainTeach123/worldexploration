#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>One line of a Murmur, as this player hears it.</summary>
    public readonly struct TauntLine
    {
        /// <summary>Of the recording, if there is one.</summary>
        public readonly string Name;
        public readonly string Words;
        /// <summary>Said to this player, close and clear. To somebody else it is a murmur without words.</summary>
        public readonly bool IsMine;

        internal TauntLine(string name, string words, bool isMine) { Name = name; Words = words; IsMine = isMine; }
    }

    /// <summary>
    /// Finds what a Murmur says. The server only tells what it is about and to whom. No line is said twice in a night, and
    /// what is meant for a calling is said to nobody else. When everything about a matter has been said, the shades are silent.
    /// </summary>
    public sealed class TauntBook
    {
        private static readonly Dictionary<(TauntMoment, CallingId?), List<(string Name, string Words)>> Lines = Sort();
        private readonly HashSet<string> _said = new HashSet<string>(StringComparer.Ordinal);
        private readonly Random _random;

        public TauntBook(Random random) => _random = random;

        /// <summary>Chance that a calling hears a line of its own when there is one.</summary>
        private const double Own = 0.6;

        public static IReadOnlyList<(string Name, string Words)> All => TauntLines.All;

        /// <summary>All that can be said about something: to anybody, or only to one calling.</summary>
        public static IReadOnlyList<(string Name, string Words)> About(TauntMoment moment, CallingId? calling = null) => Lines.TryGetValue((moment, calling), out List<(string, string)>? l) ? l : Array.Empty<(string, string)>();

        /// <param name="calling">Of whom it is said to.</param>
        /// <returns>Null when there is nothing left to say.</returns>
        public TauntLine? Find(TauntMoment moment, CallingId calling, bool isMine)
        {
            bool own = _random.NextDouble() < Own;
            (string Name, string Words)? line = Pick(moment, own ? calling : (CallingId?)null) ?? Pick(moment, own ? (CallingId?)null : calling);
            if (line == null) return null;
            _said.Add(line.Value.Name);
            return new TauntLine(line.Value.Name, line.Value.Words, isMine);
        }

        private (string Name, string Words)? Pick(TauntMoment moment, CallingId? calling)
        {
            IReadOnlyList<(string Name, string Words)> all = About(moment, calling);
            int left = 0;
            for (int i = 0; i < all.Count; i++) if (!_said.Contains(all[i].Name)) left++;
            if (left == 0) return null;
            int n = _random.Next(left);
            for (int i = 0; i < all.Count; i++) if (!_said.Contains(all[i].Name) && n-- == 0) return all[i];
            return null;
        }

        /// <summary>Another night, in which everything may be said again.</summary>
        public void Forget() => _said.Clear();

        private static Dictionary<(TauntMoment, CallingId?), List<(string, string)>> Sort()
        {
            var sorted = new Dictionary<(TauntMoment, CallingId?), List<(string, string)>>();
            foreach ((string name, string words) in TauntLines.All)
            {
                string[] part = name.Split('_');
                Names.Taunts.TryParse(part[1], out TauntMoment moment);
                (TauntMoment, CallingId?) key = (moment, part.Length > 3 && Names.Callings.TryParse(part[2], out CallingId calling) ? calling : (CallingId?)null);
                if (!sorted.TryGetValue(key, out List<(string, string)>? list)) sorted[key] = list = new List<(string, string)>();
                list.Add((name, words));
            }
            return sorted;
        }
    }
}
