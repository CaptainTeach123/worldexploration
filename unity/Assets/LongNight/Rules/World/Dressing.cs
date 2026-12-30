#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace LongNight.Rules
{
    /// <summary>
    /// What the plague left in the world: statues, coffins, carts, shrines and graves that the Unity version lays
    /// over the world of the browser game. Only solid things are listed here. Paving, flowers and stains are drawn
    /// from the files in World and never stop anybody.
    /// </summary>
    public static partial class Dressing
    {
        private static Placement[]? s_added;

        public static IReadOnlyList<Placement> Added => s_added ??= List().ToArray();
        /// <summary>Ids of objects of the browser game that make room: rows of houses that stood inside others, flower boxes and washing.</summary>
        public static IReadOnlyList<string> Removed => s_removed;
    }
}
