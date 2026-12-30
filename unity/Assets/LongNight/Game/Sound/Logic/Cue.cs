#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace LongNight.Sound
{
    /// <summary>Which volume slider and which mixer group a sound belongs to.</summary>
    public enum Bus { Steps, Combat, Beasts, Place, Beds, Voice, Interface, Music, Body }

    /// <summary>One sound with all its takes. How it is played lies here, what it sounds like lies in the files.</summary>
    public sealed class Cue
    {
        public Cue(string name, Bus bus, double level, double reach, double pitch = 0.06, double spread = 0.12, bool loop = false, int voices = 4, int priority = 128)
        {
            Name = name; Bus = bus; Level = level; Reach = reach; Pitch = pitch; Spread = spread; Loop = loop; Voices = voices; Priority = priority;
        }

        public string Name { get; }
        public Bus Bus { get; }
        /// <summary>What a beast sounds before a blow. Everything else makes room for it.</summary>
        public bool IsWarning => Name.EndsWith("_warn", StringComparison.Ordinal) || Name.EndsWith("_doom", StringComparison.Ordinal);
        /// <summary>Loudness, 1 being as it was measured. See <see cref="Levels"/>.</summary>
        public double Level { get; }
        /// <summary>Distance in metres at which nothing is left of it. Zero for a sound that has no place.</summary>
        public double Reach { get; }
        /// <summary>Most that pitch and level stray from the middle.</summary>
        public double Pitch { get; }
        public double Spread { get; }
        public bool Loop { get; }
        /// <summary>Most that sound at once. The oldest gives way.</summary>
        public int Voices { get; }
        /// <summary>0 is never dropped, 255 is dropped first.</summary>
        public int Priority { get; }
    }

    /// <summary>
    /// The cue table, one line for each cue: name | bus | level | reach | pitch | spread | voices | priority | loop.
    /// Kept as text, so that a sound designer can change it without opening the code.
    /// </summary>
    public sealed class CueTable
    {
        private readonly Dictionary<string, Cue> _cues = new Dictionary<string, Cue>(StringComparer.Ordinal);

        public IReadOnlyDictionary<string, Cue> Cues => _cues;

        public bool TryGet(string name, out Cue cue) => _cues.TryGetValue(name, out cue!);

        /// <exception cref="InvalidDataException">With the number of the faulty line.</exception>
        public static CueTable Parse(string text)
        {
            var table = new CueTable();
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                string[] p = line.Split('|');
                try
                {
                    if (p.Length != 9) throw new FormatException("nine columns are needed");
                    for (int k = 0; k < p.Length; k++) p[k] = p[k].Trim();
                    var cue = new Cue(p[0], (Bus)Enum.Parse(typeof(Bus), p[1], true), Number(p[2]), Number(p[3]), Number(p[4]), Number(p[5]), p[8] == "loop",
                        int.Parse(p[6], CultureInfo.InvariantCulture), int.Parse(p[7], CultureInfo.InvariantCulture));
                    if (!table._cues.TryAdd(cue.Name, cue)) throw new FormatException("this cue is listed twice");
                }
                catch (Exception e) when (e is FormatException || e is ArgumentException || e is OverflowException) { throw new InvalidDataException($"Cue table, line {i + 1}: {e.Message}"); }
            }
            return table;
        }

        private static double Number(string text) => double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
    }
}
