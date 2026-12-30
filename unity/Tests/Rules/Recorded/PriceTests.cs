using System.Linq;
using System.Text.Json;
using NUnit.Framework;

namespace LongNight.Rules.Tests
{
    /// <summary>What every shop shows, asks and pays, for every calling and every deal. No tolerance.</summary>
    public sealed class PriceTests
    {
        private static readonly JsonElement Recorded = Fixture.Load("prices");
        private static readonly Deal?[] Deals = Recorded.GetProperty("deals").EnumerateArray()
            .Select(d => d.ValueKind == JsonValueKind.Null ? null : new Deal(d.I("day"), d.I("won"), d.GetProperty("done").GetBoolean(), d.GetProperty("sour").GetBoolean())).ToArray();

        [Test]
        public void StockIsTheSame()
        {
            // The rapier lies on the smith's table in the Unity version only.
            foreach (JsonElement e in Recorded.GetProperty("stock").EnumerateArray())
                Assert.That(Shops.StockOf(Shop(e), Calling(e)).Select(g => g.Name).Where(n => n != "rapier"), Is.EqualTo(e.GetProperty("goods").EnumerateArray().Select(g => g.GetString())));
        }

        [Test]
        public void PricesAreTheSame()
        {
            int count = 0;
            foreach (JsonElement e in Recorded.GetProperty("buy").EnumerateArray())
            {
                Assert.That(Goods.TryParse(e.S("goods"), out Goods goods));
                for (int i = 0; i < Deals.Length; i++, count++) Assert.That(Prices.Buy(goods, Deals[i]), Is.EqualTo(e.GetProperty("prices").I(i)), $"{goods}, deal {i}");
            }
            foreach (JsonElement e in Recorded.GetProperty("sell").EnumerateArray())
            {
                Assert.That(Names.Items.TryParse(e.S("item"), out ItemId item));
                for (int i = 0; i < Deals.Length; i++, count++) Assert.That(Prices.Sell(item, Calling(e), Shop(e), Deals[i]), Is.EqualTo(e.GetProperty("prices").I(i)), $"{e.GetRawText()}, deal {i}");
            }
            Assert.That(count, Is.EqualTo((27 + 22 * 4 * 4) * 6));
        }

        [Test]
        public void HagglingIsTheSame()
        {
            JsonElement h = Recorded.GetProperty("haggle"), odds = h.GetProperty("odds");
            Assert.That((Haggling.Rounds, Haggling.Step, Haggling.SourPenalty), Is.EqualTo((odds.GetArrayLength(), h.D("step"), h.D("sour"))));
            for (int i = 0; i < Haggling.Rounds; i++) Assert.That(Haggling.ChanceAfter(i), Is.EqualTo(odds.D(i)));
        }

        private static ShopId Shop(JsonElement e) => Names.Shops.TryParse(e.S("shop"), out ShopId shop) ? shop : throw new AssertionException(e.GetRawText());
        private static CallingId Calling(JsonElement e) => Names.Callings.TryParse(e.S("cls"), out CallingId calling) ? calling : throw new AssertionException(e.GetRawText());
    }
}
