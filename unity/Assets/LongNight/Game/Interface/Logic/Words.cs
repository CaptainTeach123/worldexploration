#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;
using LongNight.Session;

namespace LongNight.Interface
{
    /// <summary>Every sentence that the interface makes by itself, in one place.</summary>
    public static class Words
    {
        /// <summary>What the key of interaction would do to this. Null when it would do nothing.</summary>
        public static string? Prompt(in EntityState e)
        {
            switch (e.Kind)
            {
                case EntityKind.Npc: return $"Speak with {e.Name}";
                case EntityKind.Clue: return $"Read: {Lore.GetClue(e.Name!).Title}";
                case EntityKind.Gather: return Names.Items.TryParse(e.Name, out ItemId item) ? $"Gather {Lower(Items.Get(item).Name)}" : "Gather";
                case EntityKind.Fire: return "Feed the fire";
                case EntityKind.Grave: return $"Read the grave of {e.Name}";
                case EntityKind.Sign: return Names.Creatures.TryParse(e.Name, out CreatureKind beast) ? $"Look at this: {Lower(Omens.Of(beast).Sign)}" : "Look closer";
                case EntityKind.Player: return e.Health <= 0 ? $"Help {e.Name} up" : null;
                default: return null;
            }
        }

        /// <summary>What a sign over a door says to whoever stands before it.</summary>
        public static string ShopDoor(ShopId shop, bool isOpen)
        {
            switch (shop)
            {
                case ShopId.Baker: return isOpen ? "The baker’s. Bread, roots and what the oven spares" : "The baker’s is barred until first light";
                case ShopId.Apothecary: return isOpen ? "Mother Tansy, apothecary. Bandages, salt and silver" : "The apothecary’s is barred until morning";
                case ShopId.Innkeep: return isOpen ? "The Drowned Lantern. Food, firewood and a seat" : "The tavern has barred its door from the inside";
                case ShopId.Smith: return isOpen ? "Harrow, smith. Spears, axes and what flies" : "The smith has gone home. The fire has not";
                case ShopId.Merchant: return isOpen ? "Reeve, general goods. The last before the gate" : "Reeve has locked up until morning";
                case ShopId.Pawnbroker: return isOpen ? "Quill, pledges bought and sold. Old arms, bells, silver" : "Quill sees nobody before the market has begun";
                case ShopId.Chandler: return isOpen ? "Tallow, chandler. Oil, wax and salt" : "The chandler’s is shut. One candle burns in the window";
                default: return "";
            }
        }

        /// <summary>A thing on a shelf and what it costs.</summary>
        /// <param name="price">As the trader named it today, or null when nobody has asked him yet.</param>
        /// <param name="isOwned">A weapon that the player has. Nobody sells him another.</param>
        public static string OnShelf(Goods goods, bool isHeard, int? price, bool isOwned)
        {
            if (isOwned) return $"{GoodsName(goods)}. You have one";
            string cost = $"{(price == null ? "about " : "")}{price ?? Prices.Buy(goods)} coin{(Prices.Lot(goods) > 1 ? $" for {Prices.Lot(goods)}" : "")}";
            return $"{(isHeard ? "Ask for " : "")}{GoodsName(goods)}, {cost}{(isHeard ? "" : ". Ask at the counter")}";
        }

        /// <summary>
        /// What a trader asks for something today, as far as the player knows. Only merchants argue, so everybody else reads the
        /// usual price. A merchant reads the last one that he was told, and null when that was on another day.
        /// </summary>
        public static int? PriceToday(Goods goods, CallingId calling, ShopEvent? told, bool isToday)
        {
            if (calling != CallingId.Merchant) return Prices.Buy(goods);
            if (told != null && isToday) foreach (StockLine line in told.Stock) if (line.Goods.Equals(goods)) return line.Price;
            return null;
        }

        /// <summary>How far and which way a place lies, as a traveller would say it. North is -Z.</summary>
        public static string Way(GroundPoint to, double x, double z)
        {
            double d = to.DistanceTo(x, z);
            if (d < 40) return "It is close by.";
            string[] ways = { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" };
            int i = (int)Math.Round(Math.Atan2(to.X - x, z - to.Z) / (Math.PI / 4));
            return $"About {Math.Max(1, (int)Math.Round(d / 100)) * 100} paces away, to the {ways[(i % 8 + 8) % 8]}.";
        }

        public static string Lower(string name) => name.Length == 0 ? name : char.ToLowerInvariant(name[0]) + name.Substring(1);

        /// <summary>What the dial says of the light that is left.</summary>
        public static string Dial(double time, DayCycle cycle)
        {
            double dusk = cycle.Daylight / cycle.Length, night = (cycle.Daylight + cycle.Twilight) / cycle.Length;
            if (time < dusk) return $"{Left(dusk - time, cycle)} of daylight";
            return time < night ? $"Dark in {Left(night - time, cycle)}" : $"Dawn in {Left(1 - time, cycle)}";
        }

        private static string Left(double share, DayCycle cycle)
        {
            double minutes = share * cycle.Length / 60;
            return minutes >= 1.5 ? $"{Math.Round(minutes)} minutes" : "moments";
        }

        public static string Arms(WeaponId weapon, Inventory pack)
        {
            string bolts = Weapons.Get(weapon).Ranged ? $", {pack[ItemId.Bolt]} {(pack[ItemId.Bolt] == 1 ? "quarrel" : "quarrels")}" : "";
            return Weapons.Get(weapon).Name + bolts;
        }

        public static string State(SelfState self)
        {
            string sated = self.Sated > 0 ? $", and no hunger for {(int)Math.Ceiling(self.Sated / 60.0)} min" : "";
            return $"Health {(int)Math.Ceiling(Math.Min(100, self.Health))} of 100. Belly {(int)Math.Ceiling(self.Food)} of 100{sated}.";
        }

        public static string Mate(in PartyMember m, int paces) => $"{m.Name}, {Callings.Get(m.Calling).Name.ToLowerInvariant()}{(m.Down ? ", fallen" : "")}, {paces} paces";

        public static string Fallen(SelfState self, bool hasHelp)
        {
            if (!hasHelp) return "The night has you.";
            return self.TimeLeft is double t ? $"Hold on. They are coming. {(int)Math.Ceiling(t)}" : "Hold on. They are coming.";
        }

        // --- Trade ---

        private static readonly string[] Better = { "", "Slightly", "Clearly", "Much" };

        public static string Terms(Deal deal)
        {
            if (deal.Sour) return "They have taken offence. Prices are up, and stay up tomorrow.";
            string better = $"{Better[Math.Min(deal.Won, 3)]} better terms, buying and selling.";
            if (deal.Done) return better + " They will not move again today.";
            return deal.Won > 0 ? better + " Push again and you may lose it all." : "Better terms, if they like you. Worse, if they do not.";
        }

        public static string HaggleButton(Deal deal) => deal.Won > 0 ? "Push further" : "Haggle";

        public static string GoodsName(Goods goods) => goods.IsWeapon ? Weapons.Get(goods.Weapon).Name : Items.Get(goods.Item).Name;
        public static string GoodsBlurb(Goods goods) => goods.IsWeapon ? Weapons.Get(goods.Weapon).Blurb : Items.Get(goods.Item).Blurb;

        // --- The pot ---

        public static string Meal(Recipe recipe)
        {
            Food? food = Items.Get(recipe.Makes).Food;
            return food == null ? "" : $"Heals {food.Heal:0}. Holds off hunger for {Days(food.Days)}.";
        }

        /// <summary>A length of time that people would use. The day may last as long as it likes.</summary>
        private static string Days(double days)
        {
            if (days < 0.75) return "half a day";
            return days < 1.5 ? "a whole day" : days < 2.5 ? "two days" : $"{days:0} days";
        }

        /// <summary>Null when it can be cooked now.</summary>
        public static string? WhyNot(Recipe recipe, Inventory pack, bool atFire)
        {
            if (!atFire) return "Nothing cooks without a fire. Make a camp outside the walls, and stand close to it.";
            var missing = new List<string>();
            foreach (KeyValuePair<ItemId, int> need in recipe.Needs) if (pack[need.Key] < need.Value) missing.Add($"{need.Value - pack[need.Key]} more {Lower(Items.Get(need.Key).Name)}");
            return missing.Count == 0 ? null : "Needs " + string.Join(" and ", missing) + ".";
        }

        // --- Trophies ---

        public static string Effect(Trophy t, int degree) => degree >= Trophies.DeepestDegree ? $"{t.Effect} {t.Deeper}" : t.Effect;

        /// <summary>The worn trophies after one was pressed: taken off, put on, or put on in place of the oldest.</summary>
        public static TrophyId[] Wear(IReadOnlyList<TrophyId> worn, TrophyId pressed)
        {
            var next = new List<TrophyId>(worn);
            if (!next.Remove(pressed))
            {
                if (next.Count >= Trophies.MostWorn) next.RemoveAt(0);
                next.Add(pressed);
            }
            return next.ToArray();
        }

        /// <summary>Writes the player's own keys into advice from the rules, where the names of actions stand in braces.</summary>
        public static string WithKeys(string text, Func<PlayAction, string> keyName)
        {
            foreach (PlayAction action in (PlayAction[])Enum.GetValues(typeof(PlayAction)))
            {
                string mark = "{" + action + "}";
                if (text.Contains(mark)) text = text.Replace(mark, keyName(action));
            }
            return text;
        }

        /// <summary>How long a line stays, by its length.</summary>
        public static float ReadingTime(string text) => 2.6f + text.Length * 0.052f;
    }

    /// <summary>What the belt holds, and which of it has a key.</summary>
    public static class Belt
    {
        public const int Keys = 10;

        /// <summary>The first ten have number keys. The rest are used from the pack.</summary>
        public static readonly IReadOnlyList<ItemId> Order = new[]
        {
            ItemId.Bandage, ItemId.Bread, ItemId.Oil, ItemId.Rowan, ItemId.Salt, ItemId.Silver, ItemId.Tripwire, ItemId.Bell, ItemId.Stew, ItemId.Broth,
            ItemId.Pottage, ItemId.Yarrow, ItemId.Berries, ItemId.Mushroom, ItemId.Turnip, ItemId.Pork,
        };

        public static bool CanUse(ItemId item) => Contains(item);
        private static bool Contains(ItemId item) { foreach (ItemId i in Order) if (i == item) return true; return false; }

        /// <summary>The next thing on the belt that is carried. Returns the present one when there is no other.</summary>
        public static int Next(Inventory pack, int from, int step)
        {
            for (int i = 1; i <= Order.Count; i++)
            {
                int at = ((from + i * step) % Order.Count + Order.Count) % Order.Count;
                if (pack[Order[at]] > 0) return at;
            }
            return from;
        }
    }
}
