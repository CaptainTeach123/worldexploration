#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>Sent and saved by number, so new ones go to the end.</summary>
    public enum ShopId { Apothecary, Smith, Innkeep, Abbey, Baker, Merchant, Pawnbroker, Chandler }

    /// <summary>What each trader sells.</summary>
    public static class Shops
    {
        /// <summary>In the order of <see cref="ShopId"/>.</summary>
        private static readonly Goods[][] Common =
        {
            new Goods[] { ItemId.Bandage, ItemId.Salt, ItemId.Rowan, ItemId.Silver, ItemId.Oil },
            new Goods[] { WeaponId.Spear, WeaponId.Axe, WeaponId.Crossbow, ItemId.Bolt, ItemId.Tripwire, WeaponId.Rapier },
            new Goods[] { ItemId.Bread, ItemId.Turnip, ItemId.Pork, ItemId.Wood, ItemId.Oil, ItemId.Bell },
            new Goods[] { ItemId.Bread, ItemId.Bandage, ItemId.Oil, ItemId.Salt, ItemId.Wood },
            new Goods[] { ItemId.Bread, ItemId.Turnip, ItemId.Berries, ItemId.Mushroom },
            new Goods[] { ItemId.Wood, ItemId.Bandage, ItemId.Tripwire, ItemId.Bolt, ItemId.Oil, ItemId.Bread },
            new Goods[] { WeaponId.Knife, ItemId.Bolt, ItemId.Bell },
            new Goods[] { ItemId.Oil, ItemId.Wood, ItemId.Salt, ItemId.Bell },
        };

        /// <summary>Shown only to merchants, by traders who know one of their own.</summary>
        private static readonly Goods[][] Rare =
        {
            new Goods[] { ItemId.Spice, ItemId.Bell },
            new Goods[] { ItemId.Silver, ItemId.Oil },
            new Goods[] { ItemId.Wine, ItemId.Spice, ItemId.Bandage },
            new Goods[] { ItemId.Relic, ItemId.Silver, ItemId.Rowan, ItemId.Bolt },
            // Never a pilgrim badge inside the city: traders there pay almost twice its worth, so it would make coin out of nothing.
            new Goods[] { ItemId.Pork, ItemId.Spice },
            new Goods[] { ItemId.Rowan, ItemId.Wine },
            new Goods[] { ItemId.Silver, ItemId.Wine },
            new Goods[] { ItemId.Silver },
        };

        private static readonly Goods[][] Everything = JoinAll();
        private static readonly Goods[] Nothing = new Goods[0];

        /// <summary>The coin that a trader has to spend on what others bring, on a day after nobody has sold anything.</summary>
        public static int PurseOf(ShopId shop)
        {
            switch (shop)
            {
                case ShopId.Baker: return 40;
                case ShopId.Merchant: return 80;
                case ShopId.Chandler: return 60;
                default: return Prices.DailyPurse;
            }
        }

        /// <summary>
        /// Single pieces that a shop has on one day only, the same for everybody who asks: rare gear and old charms at the
        /// pawnbroker, once docs/night/design-loot.md gives them numbers. They belong on the places that World/shops.json
        /// counts as -1, and into <see cref="StockOf"/> of whoever trades there. Until then there are none, and the shelf is bare.
        /// </summary>
        public static IReadOnlyList<Goods> OddPieces(ShopId shop, int day) => Nothing;

        /// <summary>The common goods come first.</summary>
        public static IReadOnlyList<Goods> StockOf(ShopId shop, CallingId calling) => calling == CallingId.Merchant ? Everything[(int)shop] : Common[(int)shop];

        public static bool Sells(ShopId shop, CallingId calling, Goods goods) => Contains(calling == CallingId.Merchant ? Everything[(int)shop] : Common[(int)shop], goods);

        /// <summary>True for goods that only merchants are shown.</summary>
        public static bool IsRare(ShopId shop, Goods goods) => !Contains(Common[(int)shop], goods);

        private static bool Contains(Goods[] list, Goods goods)
        {
            foreach (Goods g in list) if (g.Equals(goods)) return true;
            return false;
        }

        private static Goods[][] JoinAll()
        {
            var all = new Goods[Common.Length][];
            for (int i = 0; i < all.Length; i++)
            {
                var joined = new List<Goods>(Common[i]);
                joined.AddRange(Rare[i]);
                all[i] = joined.ToArray();
            }
            return all;
        }
    }
}
