using System.Linq;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    // From tests/unit/classes.test.ts: trade, gifts and haggling.
    public sealed class TradeTests
    {
        [Test]
        public void NobodyProfitsByBuyingAndSellingInOnePlace()
        {
            Deal?[] deals = { null, new Deal(1), new Deal(1, 1), new Deal(1, 2), new Deal(1, 3), new Deal(1, 0, true, true) };
            ShopId[][] towns = { new[] { ShopId.Apothecary, ShopId.Smith, ShopId.Innkeep, ShopId.Baker, ShopId.Merchant, ShopId.Pawnbroker, ShopId.Chandler }, new[] { ShopId.Abbey } };
            // Even a merchant who has won every argument, buying from one stall and selling to the next.
            foreach (ShopId[] town in towns) foreach (ShopId from in town) foreach (ShopId to in town) foreach (Deal? d in deals) foreach (Deal? e in deals)
                foreach (Goods g in Shops.StockOf(from, CallingId.Merchant))
                    if (!g.IsWeapon) Assert.That(Prices.Sell(g.Item, CallingId.Merchant, to, e) * Prices.Lot(g), Is.LessThanOrEqualTo(Prices.Buy(g, d)), $"{g} {from}>{to}");
            foreach (ItemId i in Names.Items.All) foreach (CallingId c in Names.Callings.All)
                Assert.That(Prices.Sell(i, CallingId.Merchant, ShopId.Innkeep), Is.GreaterThanOrEqualTo(Prices.Sell(i, c, ShopId.Innkeep)));
            Assert.That(Haggling.ChanceAfter(0), Is.GreaterThan(Haggling.ChanceAfter(2)));
        }

        [Test]
        public void PaysTheMerchantMoreAndShowsThemMore()
        {
            GameServer s = World.Server();
            Bot m = Bot.Join(s, "M", null, CallingId.Merchant), f = Bot.Join(s, "F", null, CallingId.Farmer);
            foreach (Bot b in new[] { m, f }) { b.Dev("tp", World.Inn.X, World.Inn.Z); b.Dev("give stew", 3); }
            s.Run(0.6);
            int id = s.Visit(m, World.Bram);
            s.Visit(f, World.Bram);
            int Pays(Bot b) => b.Shop.Offers.First(o => o.Item == ItemId.Stew).Price;
            Assert.That(Pays(m), Is.GreaterThan(Pays(f)));
            Assert.That(m.Shop.Stock.Count, Is.GreaterThan(f.Shop.Stock.Count));
            Assert.That((m.Shop.Haggle != null, f.Shop.Haggle != null), Is.EqualTo((true, false)));
            int coin = m.Self.Pack[ItemId.Coin], pays = Pays(m), purse = m.Shop.Purse;
            m.Send(new SellMessage(id, ItemId.Stew)); s.Run(0.2);
            Assert.That((m.Self.Pack[ItemId.Coin], m.Self.Pack[ItemId.Stew], m.Shop.Purse), Is.EqualTo((coin + pays, 2, purse - pays)));
            f.Send(new BuyMessage(id, ItemId.Wine)); f.Send(new HaggleMessage(id)); f.Send(new SellMessage(id, ItemId.Silver)); s.Run(0.2);
            Assert.That((f.Self.Pack[ItemId.Wine], f.Self.Pack[ItemId.Coin]), Is.EqualTo((0, Callings.Get(CallingId.Farmer).Kit[ItemId.Coin])));
            Assert.That(Prices.Sell(ItemId.Wine, CallingId.Merchant, ShopId.Abbey), Is.GreaterThan(Prices.Buy(ItemId.Wine)));
        }

        [Test]
        public void HagglesAtTheRiskOfAnInsultOnceADay()
        {
            int won = 0, sour = 0;
            for (uint seed = 1; seed <= 14; seed++)
            {
                GameServer s = World.Server(seed: seed * 101);
                Bot m = Bot.Join(s, "M", null, CallingId.Merchant);
                m.Dev("tp", World.Inn.X, World.Inn.Z); s.Run(0.6);
                int id = s.Visit(m, World.Bram), before = Price();
                for (int k = 0; k < 5; k++) { m.Send(new HaggleMessage(id)); s.Run(0.1); }
                Deal h = m.Shop.Haggle!;
                Assert.That(h.Done);
                if (h.Sour) { sour++; Assert.That(Price(), Is.GreaterThan(before)); }
                else { won++; Assert.That(h.Won, Is.EqualTo(3)); Assert.That(Price(), Is.LessThan(before)); }
                int Price() => m.Shop.Stock.First(q => q.Goods.Equals(ItemId.Bell)).Price;
            }
            Assert.That((won > 0, sour > 0), Is.EqualTo((true, true)));
        }

        [Test]
        public void ShowsADifferenceForEveryRoundWon()
        {
            var won = new Deal(1, 1);
            foreach (ShopId shop in Names.Shops.All) foreach (Goods g in Shops.StockOf(shop, CallingId.Merchant))
            {
                if (!g.Equals(ItemId.Bolt)) Assert.That(Prices.Buy(g, won), Is.LessThan(Prices.Buy(g)), g.Name);
                if (Shops.IsRare(shop, g)) Assert.That(g.IsWeapon, Is.False, "goods that no merchant can buy");
            }
            foreach (ItemId i in new[] { ItemId.Bread, ItemId.Turnip, ItemId.Yarrow, ItemId.Rowan, ItemId.Stew, ItemId.Pork })
                Assert.That(Prices.Sell(i, CallingId.Merchant, ShopId.Innkeep), Is.GreaterThan(Prices.Sell(i, CallingId.Soldier, ShopId.Innkeep)), i.Name());
        }

        [Test]
        public void SaysSoWhenATraderIsOutOfReach()
        {
            GameServer s = World.Server();
            Bot m = Bot.Join(s, "M", null, CallingId.Merchant);
            m.Dev("tp", World.Inn.X, World.Inn.Z); s.Run(0.6);
            int id = s.Visit(m, World.Bram);
            m.Dev("tp", -10, -14.5); s.Run(0.2);
            m.Send(new BuyMessage(id, ItemId.Bread)); s.Run(0.2);
            Assert.That(m.Toasts, Has.Some.Contains("too far"));
        }

        [Test]
        public void TellsBothSidesOfAGiftAndNeverMakesOrLosesAnything()
        {
            GameServer s = World.Server();
            Bot a = Bot.Join(s, "A", null, CallingId.Cook), b = Bot.Join(s, "B", null, CallingId.Soldier);
            s.Run(0.2);
            int Sum(ItemId i) => a.Self.Pack[i] + b.Self.Pack[i];
            int coin = Sum(ItemId.Coin);
            a.Send(new GiveMessage(b.Id, ItemId.Coin)); s.Run(0.2);
            Assert.That(b.Self.Pack[ItemId.Coin], Is.EqualTo(Callings.Get(CallingId.Soldier).Kit[ItemId.Coin] + Prices.Handful(ItemId.Coin)));
            Assert.That(Sum(ItemId.Coin), Is.EqualTo(coin));
            Assert.That(a.Toasts, Has.Some.Contains("You hand B"));
            a.Dev("give stew", 2); b.Dev("give stew", 9); s.Run(0.1); a.Send(new GiveMessage(b.Id, ItemId.Stew)); s.Run(0.2);
            Assert.That(Sum(ItemId.Stew), Is.EqualTo(2 + Items.Get(ItemId.Stew).Max));
            Assert.That(a.Toasts, Has.Some.Contains("can carry no more"));
            b.Dev("tp", 40, -300); s.Run(0.2); a.Send(new GiveMessage(b.Id, ItemId.Turnip)); s.Run(0.2);
            Assert.That(a.Self.Pack[ItemId.Turnip], Is.EqualTo(Callings.Get(CallingId.Cook).Kit[ItemId.Turnip]));
            Assert.That(a.Toasts, Has.Some.Contains("too far"));
        }
    }
}
