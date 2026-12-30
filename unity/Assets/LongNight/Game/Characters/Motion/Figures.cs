#nullable enable
using System.Collections.Generic;

namespace LongNight.Motion
{
    /// <summary>Makes the right kind of figure for a name.</summary>
    public static class Figures
    {
        public static IFigure Make(string kind, int seed, IReadOnlyDictionary<string, Skeleton> rigs, ClipSet[] clips)
        {
            Skeleton rig = rigs.TryGetValue(kind, out Skeleton? r) ? r : rigs["townsman"];
            if (kind == "ribling") return new Hound(rig, seed);
            if (kind == "crawler") return new Crawler(rig, seed);
            return kind == "hound" ? new Hound(rig, seed) : (IFigure)new Humanoid(rig, clips[0], Style.Of(rig.Name, seed), seed);
        }

        /// <summary>Forgets the lengths of all beasts' moves, after <see cref="BeastTimes.Source"/> was set.</summary>
        public static void Refresh() { BeastActs.Refresh(); HoundActs.Refresh(); }
    }
}
