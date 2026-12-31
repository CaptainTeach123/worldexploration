#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    public enum ShopId { Apothecary, Smith, Innkeep, Abbey }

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
        };

        /// <summary>Shown only to merchants, by traders who know one of their own.</summary>
        private static readonly Goods[][] Rare =
        {
            new Goods[] { ItemId.Spice, ItemId.Bell },
            new Goods[] { ItemId.Silver, ItemId.Oil },
            new Goods[] { ItemId.Wine, ItemId.Spice, ItemId.Bandage },
            new Goods[] { ItemId.Relic, ItemId.Silver, ItemId.Rowan, ItemId.Bolt },
        };

        private static readonly Goods[][] Everything = JoinAll();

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
