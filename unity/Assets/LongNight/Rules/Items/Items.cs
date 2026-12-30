#nullable enable
using System;

namespace LongNight.Rules
{
    public static class Items
    {
        /// <summary>In the order of <see cref="ItemId"/>.</summary>
        private static readonly ItemInfo[] All =
        {
            new ItemInfo("Firewood", 2, 12, "Three pieces make a camp. More keep it alive."),
            new ItemInfo("Rowan sprig", 6, 9, "Hung at thresholds. The old wood remembers a promise made over it."),
            new ItemInfo("Blessed salt", 8, 6, "Poured in a ring. What has no footprints cannot cross it."),
            new ItemInfo("Lamp oil", 5, 4, "More than half a night of light."),
            new ItemInfo("Linen bandage", 7, 5, "Closes a wound, if you are left alone long enough."),
            new ItemInfo("Black bread", 3, 6, "Eaten walking.", new Food(24, 14, breath: true)),
            new ItemInfo("Silvered dust", 14, 3, "Worked along an edge. Hounds bleed from it."),
            new ItemInfo("Tripwire and bells", 6, 4, "Rings before anything else does."),
            new ItemInfo("Coin", 0, 999, "Good inside walls."),
            new ItemInfo("Quarrel", 1, 30, "Iron-headed."),
            new ItemInfo("Hand bell", 12, 1, "A true voice. It cannot be copied."),
            new ItemInfo("Yarrow", 4, 6, "Chewed and pressed to a cut. Better in a pot.", new Food(2, 12)),
            new ItemInfo("Penny bun", 4, 6, "The brown ones. Only the brown ones.", new Food(9, 0)),
            new ItemInfo("Brambles", 2, 8, "Sharp, and full of seeds.", new Food(8, 3)),
            new ItemInfo("Turnip", 3, 6, "Gone wild, and tougher for it.", new Food(11, 0)),
            new ItemInfo("Salt pork", 6, 4, "Hard as a boot until it meets a pot.", new Food(14, 0)),
            new ItemInfo("Pottage", 9, 4, "Roots and mushrooms, cooked until they agree.", new Food(55, 30, 1, true)),
            new ItemInfo("Hunter’s stew", 14, 4, "A bowl that makes the dark wait.", new Food(90, 60, 2, true)),
            new ItemInfo("Yarrow broth", 11, 4, "Bitter. Closes wounds from the inside.", new Food(30, 80, 0.5, true)),
            new ItemInfo("Southern pepper", 18, 4, "Cheap in the city. The abbey has not tasted it since spring."),
            new ItemInfo("Cask wine", 12, 4, "The brothers will say it is for the altar."),
            new ItemInfo("Pilgrim badge", 15, 6, "Stamped at Saint Veyr’s. In Gravehaven they pin them over the door."),
            new ItemInfo("Long sinew", 3, 20, "Longer than anything it could have come out of."),
            new ItemInfo("Black claw", 4, 20, "Hollow, and there is a little earth in it."),
            new ItemInfo("Waking cinder", 5, 12, "An ember from somebody’s lamp. It has been out for years and has not noticed."),
            new ItemInfo("Coffin iron", 9, 12, "Nails. They come out straight, because nobody drove them in twice."),
            new ItemInfo("Grave charm", 12, 9, "Buried with somebody to keep them quiet. Traders buy them and do not ask."),
        };

        /// <summary>How many kinds of item there are.</summary>
        public static int Count => All.Length;

        public static ItemInfo Get(ItemId item) => All[(int)item];

        /// <summary>How many of an item somebody can carry. A calling may have a larger pack, but not a second bell or a larger purse.</summary>
        public static int Capacity(ItemId item, Calling calling)
        {
            int max = Get(item).Max;
            return max == 1 || item == ItemId.Coin ? max : (int)Math.Floor(max * calling.Pack);
        }
    }
}
