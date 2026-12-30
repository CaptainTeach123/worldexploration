#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using LongNight.Rules;

namespace LongNight.Sound
{
    /// <summary>
    /// How loud each recording has to be played, from sounds.json, which holds what a script has measured: a gain for each
    /// group and a trim for each file. Levels in cues.txt come on top, and 1 there means as measured.
    /// </summary>
    public sealed class Levels
    {
        /// <summary>For a recording that nobody has measured: about as loud as a blow.</summary>
        public const double Unmeasured = -12;

        private readonly Dictionary<string, double> _decibels = new Dictionary<string, double>(StringComparer.Ordinal);

        public IReadOnlyDictionary<string, double> Decibels => _decibels;

        /// <summary>
        /// What the game asks for to hear a recording, and which take it is: blow_tail_2 is the second take of blow_tail. The
        /// lines of the shades are no takes of each other. Each has its own words, and so it keeps its whole name.
        /// </summary>
        /// <param name="name">The file without its folder and extension.</param>
        public static (string Cue, int Take) CueOf(string name)
        {
            int at = name.LastIndexOf('_');
            if (at <= 0 || name.StartsWith("taunt_", StringComparison.Ordinal)) return (name, 0);
            return int.TryParse(name.Substring(at + 1), NumberStyles.None, CultureInfo.InvariantCulture, out int take) ? (name.Substring(0, at), take) : (name, 0);
        }

        /// <param name="json">The text of sounds.json.</param>
        /// <exception cref="InvalidDataException">It is not that.</exception>
        public static Levels Parse(string json)
        {
            JsonValue root = JsonValue.Parse(json) ?? throw new InvalidDataException("sounds.json cannot be read.");
            IReadOnlyDictionary<string, JsonValue> groups = root["mixer"]?["group_gain_db"]?.Fields ?? throw new InvalidDataException("sounds.json has no mixer.group_gain_db.");
            var levels = new Levels();
            foreach (JsonValue f in root["files"]?.Items ?? throw new InvalidDataException("sounds.json has no files."))
            {
                if (f["file"]?.AsText is not string file || f["group"]?.AsText is not string group || f["alternate"]?.AsBool == true) continue;
                if (!groups.TryGetValue(group, out JsonValue? gain) || gain.AsNumber == null) throw new InvalidDataException($"sounds.json has no gain for the group {group} of {file}.");
                levels._decibels[Path.GetFileNameWithoutExtension(file)] = gain.AsNumber.Value + (f["trim_db"]?.AsNumber ?? 0);
            }
            return levels;
        }

        /// <summary>What a source has to be multiplied by. Never more than 1, which is all that a source can do.</summary>
        /// <param name="name">The file without its folder and extension.</param>
        public double Of(string name) => Math.Min(1, Math.Pow(10, (_decibels.TryGetValue(name, out double db) ? db : Unmeasured) / 20));
    }
}
