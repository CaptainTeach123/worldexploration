#nullable enable
using System.Collections.Generic;

namespace LongNight.Motion
{
    /// <summary>Makes the right kind of figure for a name.</summary>
    public static class Figures
    {
        public static IFigure Make(string kind, int seed, IReadOnlyDictionary<string, Skeleton> rigs, ClipSet[] clips)
        {
            if (FiendForm.Is(kind)) return Fiend(kind, FiendForm.Of(kind).Body(seed, rigs.ContainsKey, out _), seed, rigs, clips);
            if (!rigs.ContainsKey(kind) && Style.StandInFor(kind) is string body && rigs.TryGetValue(body, out Skeleton? borrowed) && body != kind) return new Humanoid(borrowed, clips[0], Style.Of(kind, seed), seed);
            Skeleton rig = rigs.TryGetValue(kind, out Skeleton? r) ? r : rigs["townsman"];
            if (kind == "ribling") return new Hound(rig, seed);
            if (kind == "crawler") return new Crawler(rig, seed);
            return kind == "hound" ? new Hound(rig, seed) : (IFigure)new Humanoid(rig, clips[0], Style.Of(rig.Name, seed), seed);
        }

        /// <summary>A demon on whatever skeleton its body has.</summary>
        public static IFigure Fiend(string kind, string body, int seed, IReadOnlyDictionary<string, Skeleton> rigs, ClipSet[] clips) =>
            kind == "ribling" ? new Hound(rigs[body], seed, true) : (IFigure)new Humanoid(rigs[body], clips[0], Style.OfFiend(kind, body), seed);

        /// <summary>Forgets the lengths of all beasts' moves, after <see cref="BeastTimes.Source"/> was set.</summary>
        public static void Refresh() { BeastActs.Refresh(); HoundActs.Refresh(); RiblingActs.Refresh(); }
    }
}
