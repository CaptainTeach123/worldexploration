#nullable enable
using System;
using System.Collections.Generic;

namespace LongNight.Rules
{
    // Shops and haggling.
    public sealed partial class GameServer
    {
        private static readonly string[] Conceding =
        {
            "Fine. A little off, since you ask so nicely.",
            "You will have the coat from my back. Go on, then.",
            "Enough. That is my last word, and you may tell no one you had it from me.",
        };

        /// <summary>Metres at which a trader still answers in the street. In his own shop he can be called from every shelf.</summary>
        private const double AcrossAStreet = 5;
        /// <summary>Seconds for which a trader stays at the counter for somebody who has opened his page or bought something.</summary>
        private const double Attends = 30;

        /// <summary>The trader that a player may deal with, or null when they are out of reach, indoors or not a trader.</summary>
        private Townsperson? TraderFor(ServerPlayer p, int id)
        {
            if (!p.IsUp || !_peopleById.TryGetValue(id, out Townsperson? n) || n.Info.Shop == null) return null;
            bool isFar = p.FarTrader == id && p.DistanceTo(p.FarFrom.X, p.FarFrom.Z) < 4 && Director.Awake == null && !IsPackPressing(p.Body.X, p.Body.Z, 60);
            // Some traders wander. A stall that has stopped answering must say so.
            if (!isFar && (n.Indoors || (p.DistanceTo(n.X, n.Z) > AcrossAStreet && !AreInOneShop(p, n)))) { Toast(p, $"{n.Info.Name} is too far away."); return null; }
            if (!isFar && !AreTogether(p, n)) { Toast(p, "Go in, and speak across the counter."); return null; }
            FillPurse(n);
            return n;
        }

        /// <summary>Nobody trades through a wall: both stand in the same shop, or both outside of every one.</summary>
        private bool AreTogether(ServerPlayer p, Townsperson n)
        {
            foreach (ShopRoom r in ShopRoom.In(Map))
                if (!r.IsWorkshop && r.Contains(p.Body.X, p.Body.Z) != r.Contains(n.X, n.Z)) return false;
            return true;
        }

        private bool AreInOneShop(ServerPlayer p, Townsperson n)
        {
            if (n.Info.Shop != null) foreach (ShopRoom r in ShopRoom.In(Map)) if (r.Shop == n.Info.Shop && r.Contains(p.Body.X, p.Body.Z) && r.Contains(n.X, n.Z)) return true;
            return false;
        }

        /// <summary>A trader earns a part of the purse back each morning. See <see cref="Pace.PursePerDay"/>.</summary>
        private void FillPurse(Townsperson n)
        {
            if (n.PurseDay == Clock.Day) return;
            // A trader whom nobody has sold to yet has a full purse.
            if (n.PurseDay > 0)
            {
                // A smaller purse fills more slowly, so that each is full again after the same number of days.
                int most = Shops.PurseOf(n.Info.Shop!.Value);
                n.Purse = (int)Math.Min(most, n.Purse + (long)(Clock.Day - n.PurseDay) * _pace.PursePerDay * most / Prices.DailyPurse);
            }
            n.PurseDay = Clock.Day;
        }

        /// <summary>Terms agreed today, or an insult that is not forgotten yet, or null.</summary>
        private Deal? DealWith(ServerPlayer p, Townsperson n) =>
            p.Deals.TryGetValue(n.Info.Id, out Deal? d) && Clock.Day - d.Day < (d.Sour ? _pace.SourDays : 1) ? d : null;

        private void OpenShop(ServerPlayer p, int trader, bool again = false)
        {
            Townsperson? n = TraderFor(p, trader);
            if (n == null) return;
            ShopId shop = n.Info.Shop!.Value;
            p.Charm.Trader = n.Info.Id;
            p.Dealing = n.Id; p.DealingUntil = Now + Attends;
            Deal? deal = DealWith(p, n);
            IReadOnlyList<Goods> goods = Shops.StockOf(shop, p.CallingId);
            var stock = new StockLine[goods.Count];
            for (int i = 0; i < stock.Length; i++) stock[i] = new StockLine(goods[i], Prices.Buy(goods[i], deal), Shops.IsRare(shop, goods[i]));
            var offers = new List<Offer>();
            foreach (KeyValuePair<ItemId, int> held in p.Pack)
            {
                int price = held.Value > 0 ? Prices.Sell(held.Key, p.CallingId, shop, deal) : 0;
                if (price > 0) offers.Add(new Offer(held.Key, price));
            }
            Deal? terms = p.CallingId == CallingId.Merchant ? deal?.Copy() ?? new Deal(Clock.Day) : null;
            Tell(new ShopEvent(trader, p.Id, again, n.Purse, stock, offers, terms), p);
        }

        /// <summary>Deals with the last trader spoken to, wherever they are. False when there was none.</summary>
        internal bool OpenShopFromAfar(ServerPlayer p)
        {
            Townsperson? n = _people.Find(q => q.Info.Id == p.Charm.Trader && q.Info.Shop != null);
            if (n == null) return false;
            p.FarTrader = n.Id; p.FarFrom = new GroundPoint(p.Body.X, p.Body.Z);
            OpenShop(p, n.Id);
            return true;
        }

        private void Buy(ServerPlayer p, int trader, Goods goods)
        {
            Townsperson? n = TraderFor(p, trader);
            if (n == null || !Shops.Sells(n.Info.Shop!.Value, p.CallingId, goods)) return;
            if (goods.IsWeapon && Array.IndexOf(p.Weapons, goods.Weapon) >= 0) { Toast(p, "You have no need of another."); return; }
            if (goods.IsWeapon && p.Calling.WhyNotBear(goods.Weapon) is string no) { Toast(p, no); return; }
            if (!goods.IsWeapon && Room(p, goods.Item) <= 0) { Toast(p, "You can carry no more of that."); return; }
            if (!p.Pack.TryTake(ItemId.Coin, Prices.Buy(goods, DealWith(p, n)))) { Toast(p, "Not enough coin."); return; }
            if (goods.IsWeapon) TakeUp(p, goods.Weapon); else Gain(p, goods.Item, Prices.Lot(goods));
            OpenShop(p, trader, again: true);
        }

        private void TakeUp(ServerPlayer p, WeaponId weapon)
        {
            var weapons = new WeaponId[p.Weapons.Length + 1];
            p.Weapons.CopyTo(weapons, 0);
            weapons[weapons.Length - 1] = weapon;
            p.Weapons = weapons;
            if (CanAct(p)) p.Body.Weapon = weapon;
            if (weapon == WeaponId.Crossbow) Gain(p, ItemId.Bolt, 8);
        }

        private void Sell(ServerPlayer p, int trader, ItemId item)
        {
            Townsperson? n = TraderFor(p, trader);
            if (n == null) return;
            int price = Prices.Sell(item, p.CallingId, n.Info.Shop!.Value, DealWith(p, n));
            if (price == 0 || p.Pack[item] < 1) return;
            if (price > n.Purse) { Toast(p, "They have no more coin to spend today."); return; }
            p.Pack.TryTake(item, 1);
            n.Purse -= price;
            Gain(p, ItemId.Coin, price);
            OpenShop(p, trader, again: true);
        }

        /// <summary>Each push improves the terms, and each is likelier than the last to give offence.</summary>
        private void Haggle(ServerPlayer p, int trader)
        {
            Townsperson? n = TraderFor(p, trader);
            if (n == null || p.CallingId != CallingId.Merchant) return;
            Deal deal = DealWith(p, n) ?? new Deal(Clock.Day);
            if (deal.Done) return;
            string answer;
            if (_random.Next() < Haggling.ChanceAfter(deal.Won)) { deal.Win(); answer = Conceding[deal.Won - 1]; }
            else { deal.Offend(); answer = "Do I look like a fool to you? The price has gone up."; }
            Tell(new SayEvent(trader, n.Info.Name, answer), n.X, n.Z);
            p.Deals[n.Info.Id] = deal;
            OpenShop(p, trader, again: true);
        }
    }
}
