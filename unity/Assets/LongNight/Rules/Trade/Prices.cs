#nullable enable
using System;

namespace LongNight.Rules
{
    public static class Prices
    {
        /// <summary>Trade goods are worth this much more in the town that they do not come from.</summary>
        public const double Far = 1.9;
        /// <summary>The most that a trader has to spend, whoever is selling. <see cref="Pace.PursePerDay"/> says how fast it fills again.</summary>
        public const int DailyPurse = 160;
        /// <summary>Hides the tiny errors of fractions, so that 12.000000001 is still 12.</summary>
        private const double Hair = 1e-9;

        /// <summary>
        /// What one purchase costs. Better terms are rounded down and worse ones up. Most goods cost less than
        /// twenty coin, so ordinary rounding would hide a round that was won.
        /// </summary>
        public static int Buy(Goods goods, Deal? deal = null)
        {
            double terms = deal?.Terms ?? 0, cost = goods.Worth * (1 - terms);
            return Math.Max(1, (int)(terms > 0 ? Math.Floor(cost + Hair) : Math.Ceiling(cost - Hair)));
        }

        /// <summary>What a trader pays for one item. Zero means that they do not want it.</summary>
        public static int Sell(ItemId item, CallingId calling, ShopId shop, Deal? deal = null)
        {
            if (item == ItemId.Coin) return 0;
            double worth = Items.Get(item).Price * (IsFarFromHome(item, shop) ? Far : 1), share = Callings.Get(calling).SellShare;
            // A merchant is owed the odd half coin. Rounded down like the rest, bread and turnips would earn them no
            // bonus. Goods bought by the handful stay out of it, or a quiver would pay for itself.
            int usual = calling == CallingId.Merchant && Lot(item) == 1 ? (int)GameMath.RoundHalfUp(worth * share) : 0;
            return Math.Max(usual, (int)Math.Floor(worth * (share + Math.Max(0, deal?.Terms ?? 0)) + Hair));
        }

        /// <summary>How many one purchase gives.</summary>
        public static int Lot(Goods goods) => goods.Equals(ItemId.Bolt) ? 5 : 1;

        /// <summary>How many one gift hands over.</summary>
        public static int Handful(ItemId item) => item == ItemId.Coin ? 10 : Lot(item);

        private static bool IsFarFromHome(ItemId item, ShopId shop)
        {
            switch (item)
            {
                case ItemId.Spice:
                case ItemId.Wine: return shop == ShopId.Abbey;
                case ItemId.Relic: return shop != ShopId.Abbey;
                default: return false;
            }
        }
    }
}
