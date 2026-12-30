#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;

namespace LongNight.Interface
{
    /// <summary>The parts of the pack, in the order of the page. What is worn stands beside the figure and not among the rest.</summary>
    public enum Shelf { Worn, Arms, Night, Food, Goods, Smith, Trophies }

    /// <summary>How the pack is laid out. Arms and trophies keep their own shelves in any order.</summary>
    public enum PackOrder { Kind, Name, Found }

    /// <summary>One quality of a piece of gear, as the page shows it.</summary>
    public sealed class GearQuality
    {
        public GearQuality(string icon, string name, string text) { Icon = icon; Name = name; Text = text; }
        public string Icon { get; }
        public string Name { get; }
        public string Text { get; }
    }

    /// <summary>
    /// What makes a weapon more than its kind. The rules know no such pieces yet (docs/night/design-loot.md), so nothing in
    /// the game makes one. The page shows whatever is set here and nothing for what is not.
    /// </summary>
    public sealed class GearLook
    {
        /// <summary>From 0 to 3, shown as notches.</summary>
        public int Edge { get; set; }
        /// <summary>Harm of a blow for each edge, for the comparison.</summary>
        public double Harm { get; set; } = 1;
        /// <summary>The name of a piece that has one, with its history. Null for any other.</summary>
        public string? Named { get; set; }
        public string History { get; set; } = "";
        public IReadOnlyList<GearQuality> Qualities { get; set; } = Array.Empty<GearQuality>();
    }

    /// <summary>One thing in the pack: goods, a weapon or a trophy. Exactly one of the three is set.</summary>
    public sealed class PackThing
    {
        public PackThing(string key, Shelf shelf, string icon, string name) { Key = key; Shelf = shelf; Icon = icon; Name = name; }

        /// <summary>The same for the same thing, however the pack changes. Also the name of its slot.</summary>
        public string Key { get; }
        public Shelf Shelf { get; }
        public string Icon { get; }
        public string Name { get; }
        public ItemId? Item { get; set; }
        public WeaponId? Weapon { get; set; }
        public TrophyId? Trophy { get; set; }
        public int Degree { get; set; }
        public int Count { get; set; } = 1;
        /// <summary>The most that this character can carry. Zero where that means nothing.</summary>
        public int Most { get; set; }
        /// <summary>The weapon in the hand, or a worn trophy.</summary>
        public bool IsOn { get; set; }
        /// <summary>Its number key less one, or -1.</summary>
        public int Belt { get; set; } = -1;
        public GearLook? Gear { get; set; }

        public int Room => Math.Max(0, Most - Count);
        public bool IsFull => Most > 0 && Count >= Most;
    }
}
