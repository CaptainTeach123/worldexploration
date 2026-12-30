#nullable enable
using System.Collections.Generic;

namespace LongNight.Motion
{
    /// <summary>Makes the right kind of figure for a name.</summary>
    public static class Figures
    {
        public static IFigure Make(string kind, int seed, IReadOnlyDictionary<string, Skeleton> rigs, ClipSet[] clips) =>
            new Humanoid(rigs[kind], clips[0], Style.Of(kind, seed), seed);
    }
}
