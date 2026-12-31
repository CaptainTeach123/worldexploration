#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;
using UnityEngine.UIElements;

namespace LongNight.Interface
{
    /// <summary>A trader's goods, what they pay, and the argument about it.</summary>
    internal sealed class ShopPage : Page
    {
        private readonly PageContext _context;
        /// <summary>
        /// Goods shown since this shop opened. A row stays when the last one is sold, so that a second press cannot sell
        /// whatever moves up into its place.
        /// </summary>
        private readonly List<Offer> _offered = new List<Offer>();
        private ShopEvent _shop;
        private string _shown = "";
        private readonly Goods? _marked;

        public ShopPage(string trader, ShopEvent shop, PageContext context, Goods? marked = null) : base(trader) { _marked = marked; _shop = shop; _context = context; Remember(shop); }

        public int Trader => _shop.Trader;

        public void Update(ShopEvent shop) { _shop = shop; Remember(shop); _shown = ""; Refresh(); }

        private void Remember(ShopEvent shop)
        {
            foreach (Offer o in shop.Offers)
            {
                int at = _offered.FindIndex(q => q.Item == o.Item);
                if (at < 0) _offered.Add(o); else _offered[at] = o;
            }
        }

        public override void Refresh()
        {
            SelfState? self = _context.Snapshot()?.Self;
            if (self == null) return;
            string key = "";
            foreach (KeyValuePair<ItemId, int> i in self.Pack) key += i.Value + ",";
            key += self.Weapons.Count;
            if (key == _shown) return;
            _shown = key;
            Relist(() => Draw(self));
        }

        private void Draw(SelfState self)
        {
            Body.Clear();
            Body.Add(Ui.Text($"You have {self.Pack[ItemId.Coin]} coin.", "epithet"));
            if (_shop.Haggle is Deal deal)
            {
                Button push = Ui.Word(Words.HaggleButton(deal), () => _context.Ask(new HaggleMessage(_shop.Trader)));
                push.name = "haggle"; push.style.marginRight = 34;
                push.SetEnabled(!deal.Done);
                VisualElement row = Ui.Box("row", push, Ui.Text(Words.Terms(deal), "epithet"));
                row.style.alignItems = Align.Center;
                Body.Add(row);
            }
            VisualElement buy = Ui.Box("column", Ui.Text("Buy", "heading fell"));
            foreach (StockLine line in _shop.Stock)
            {
                Goods goods = line.Goods;
                bool have = goods.IsWeapon && Has(self, goods.Weapon);
                int lot = Prices.Lot(goods);
                string? not = HookWords.WhyNotBuy(goods, self.Body.Calling);
                Button b = Ui.Line(goods.Name, Words.GoodsName(goods) + (lot > 1 ? $", {lot}" : ""), Words.GoodsBlurb(goods), have ? "Yours" : not ?? $"{line.Price} coin",
                    () => { Ui.Sound("coin"); _context.Ask(new BuyMessage(_shop.Trader, goods)); }, (line.Rare ? "line-rare" : "") + (_marked is Goods seen && seen.Equals(goods) ? " line-marked" : ""));
                b.name = "buy-" + goods.Name;
                b.SetEnabled(!have && not == null);
                buy.Add(b);
            }
            VisualElement sell = Ui.Box("column", Ui.Text("Sell", "heading fell"), Ui.Text(_offered.Count == 0 ? "You carry nothing they want." : $"They have {_shop.Purse} coin to spend today.", "epithet"));
            foreach (Offer o in _offered)
            {
                ItemId item = o.Item;
                int have = self.Pack[item];
                Button b = Ui.Line(item.Name(), $"{Items.Get(item).Name}, {have}", Items.Get(item).Blurb, $"{o.Price} coin", () => { Ui.Sound("coin"); _context.Ask(new SellMessage(_shop.Trader, item)); });
                b.name = "sell-" + item;
                b.SetEnabled(have > 0);
                sell.Add(b);
            }
            Body.Add(Ui.Box("columns", buy, sell));
        }

        private static bool Has(SelfState self, WeaponId weapon) { foreach (WeaponId w in self.Weapons) if (w == weapon) return true; return false; }
    }

    /// <summary>What can be cooked with what is carried.</summary>
    internal sealed class PotPage : Page
    {
        private readonly PageContext _context;
        private readonly Action _close;
        private string _shown = "";

        public PotPage(PageContext context, Action close) : base("The pot") { _context = context; _close = close; }

        public override void Refresh()
        {
            SelfState? self = _context.Snapshot()?.Self;
            if (self == null) return;
            bool lit = _context.AtFire();
            string key = lit.ToString();
            foreach (KeyValuePair<ItemId, int> i in self.Pack) key += i.Value + ",";
            if (key == _shown) return;
            _shown = key;
            Relist(() =>
            {
                Body.Clear();
                Body.Add(Ui.Text(lit ? "Stay by the fire until it is done." : "Nothing cooks without a fire. Make a camp outside the walls, and stand close to it.", "epithet"));
                foreach (RecipeId id in Names.Recipes.All)
                {
                    RecipeId recipe = id;
                    Recipe r = Recipes.Get(id);
                    string? not = Words.WhyNot(r, self.Pack, lit);
                    Button b = Ui.Line(r.Makes.Name(), $"{Items.Get(r.Makes).Name}, {r.Bowls} bowls", $"{Items.Get(r.Makes).Blurb} {Words.Meal(r)}", "", () => { _context.Ask(new CookMessage(recipe)); _close(); });
                    b.name = "cook-" + id;
                    VisualElement needs = Ui.Box("row");
                    foreach (KeyValuePair<ItemId, int> n in r.Needs) { Label l = Ui.Text($"{Items.Get(n.Key).Name} {self.Pack[n.Key]} of {n.Value}", self.Pack[n.Key] >= n.Value ? "dim" : "blood"); l.style.marginRight = 26; needs.Add(l); }
                    b.Q(className: "line-text").Add(needs);
                    b.SetEnabled(not == null);
                    Body.Add(b);
                }
            });
        }
    }
}
