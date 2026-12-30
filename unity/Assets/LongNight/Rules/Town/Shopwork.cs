#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>What traders do with their hands behind their counters. Beside <see cref="Pastime"/>, and sent the same way.</summary>
    public static class Shopwork
    {
        public const string Knead = "knead", Oven = "oven", Stack = "stack", Weigh = "weigh", Write = "write", Drip = "drip", Tap = "tap", Stoke = "stoke", Dip = "dip", Stir = "stir", Bundle = "bundle",
            Browse = "browse", Pay = "pay", Seated = "seated";

        public static readonly IReadOnlyList<string> All = new[] { Knead, Oven, Stack, Weigh, Write, Drip, Tap, Stoke, Dip, Stir, Bundle, Browse, Pay, Seated };
    }

    /// <summary>Marks a timetable that <c>TownFolk.Traders.cs</c> plays: somebody who keeps a shop, or who goes from one to the next.</summary>
    internal sealed class ShopRole
    {
        /// <param name="room">Null for a customer.</param>
        public ShopRole(ShopRoom? room) => Room = room;
        public ShopRoom? Room { get; }
    }
}
