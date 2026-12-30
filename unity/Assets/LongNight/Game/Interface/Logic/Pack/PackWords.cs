#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;

namespace LongNight.Interface
{
    /// <summary>What the page of the pack says about a thing. Every number is asked of the rules.</summary>
    public static class PackWords
    {
        /// <summary>The small line over the name.</summary>
        public static string Kind(PackThing t)
        {
            if (t.Weapon != null) return t.IsOn ? "In your hand" : "Arms";
            if (t.Trophy != null) return (t.IsOn ? "Worn" : "Trophy") + (t.Degree > 1 ? ", deepened" : "");
            string shelf = PackSheet.NameOf(PackSheet.ShelfOf(t.Item!.Value), PackOrder.Kind);
            return t.Belt >= 0 ? $"{shelf}, key {KeyName(t.Belt)}" : shelf;
        }

        /// <summary>What is written on the key of a place on the belt.</summary>
        public static string KeyName(int place) => Digits[place];
        private static readonly string[] Digits = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0" };

        public static string Tale(PackThing t) =>
            t.Gear?.Named != null ? t.Gear.History : t.Weapon is WeaponId w ? Weapons.Get(w).Blurb : t.Trophy is TrophyId id ? Trophies.Get(id).History : Items.Get(t.Item!.Value).Blurb;

        /// <summary>How many are carried and how many more there is room for.</summary>
        public static string Room(PackThing t)
        {
            if (t.Most == 0) return "";
            if (t.Count == 0) return t.Most == 1 ? "You have none left." : $"You have none left, and room for {t.Most}.";
            if (t.IsFull) return t.Most == 1 ? "Nobody carries a second." : $"You carry {t.Count}, and can carry no more.";
            return $"You carry {t.Count}, and have room for {t.Room} more.";
        }

        public static string Edge(int edge) => edge <= 0 ? "" : edge == 1 ? "Tempered once" : edge == 2 ? "Tempered twice" : "Tempered three times";

        /// <summary>What it does, exactly, in one sentence each.</summary>
        /// <param name="worn">The worn trophies, which can change what a thing does.</param>
        public static IReadOnlyList<string> Effects(PackThing t, CallingId who, Pace pace, IReadOnlyList<TrophyId>? worn = null)
        {
            var all = new List<string>();
            if (t.Weapon is WeaponId weapon) Of(Weapons.Get(weapon), t.Gear?.Harm ?? 1, Callings.Get(who), all);
            else if (t.Trophy is TrophyId id)
            {
                Trophy trophy = Trophies.Get(id);
                all.Add(Words.Effect(trophy, t.Degree));
                if (trophy.Call != null) all.Add($"Call on it with {{Rite}}. It answers again after {Time(trophy.Wait)}.");
                all.Add("Trophies are changed at rest: inside walls, or by a lit fire with nothing near.");
            }
            else Of(t.Item!.Value, who, pace, Uses.CampWood(worn ?? Array.Empty<TrophyId>()), all);
            return all;
        }

        private static void Of(Weapon w, double harm, Calling who, List<string> all)
        {
            harm *= who.Might;
            string costs = $"That costs {w.Light.Stamina * who.Effort:0} and {w.Heavy.Stamina * who.Effort:0} of your {who.Breath:0} breath.";
            all.Add(w.Ranged ? $"In your hands a quarrel does {w.Light.Damage * harm:0} harm, and {w.Heavy.Damage * harm:0} when you take your time. {costs}" : $"In your hands a quick stroke does {w.Light.Damage * harm:0} harm and a heavy one {w.Heavy.Damage * harm:0}. {costs}");
            all.Add(w.Ranged ? "Each shot needs a quarrel." : $"It reaches {w.Light.Reach:0.0} paces, and {w.Heavy.Reach:0.0} with a heavy stroke.");
        }

        private static void Of(ItemId item, CallingId who, Pace pace, int campWood, List<string> all)
        {
            Food? food = Items.Get(item).Food;
            switch (item)
            {
                case ItemId.Wood:
                    all.Add((campWood == 1 ? $"With {Trophies.Get(TrophyId.WardenCook).Name} one piece makes" : $"{campWood} pieces make") + $" a camp, outside the walls. Each piece feeds a fire for {Time(pace.FirePerWood)} more, {Survival.FireMostWood} at the most.");
                    break;
                case ItemId.Bandage:
                    all.Add($"Gives back {Survival.BandageHeals:0} health.");
                    all.Add(InAFight);
                    break;
                case ItemId.Oil: all.Add($"Fills your lantern by {Survival.OilInFlask:0} of {Survival.LanternOilMax:0}, which burns for {Time(pace.LanternLasts * Survival.OilInFlask / Survival.LanternOilMax)}."); break;
                case ItemId.Salt: all.Add($"Lays a ring round you, {Survival.WardRadius:0.0} paces from the middle to the edge. It holds for {Time(pace.WardLasts)}."); break;
                case ItemId.Silver: all.Add($"Silvers your blows and your quarrels for {Time(Survival.SilverLasts)}, whatever is in your hand."); break;
                case ItemId.Tripwire: all.Add($"Hangs a wire a step before you. It rings when something walks into it, and stays for {Time(pace.TripwireLasts)}."); break;
                case ItemId.Bell: all.Add("Rings, and is not used up. Whatever hunts will hear it too."); break;
                case ItemId.Rowan: all.Add("Laid down before you, once. Some of what hunts here has to answer to it."); break;
                case ItemId.Bolt: all.Add("A crossbow uses one for each shot."); break;
                case ItemId.Coin: all.Add("Traders take it, and pay you with it."); break;
                case ItemId.Yarrow when who == CallingId.Professor:
                    all.Add($"One gives {Healing.HerbHeals:0} health in {Time(Healing.HerbTakes)} to you and everybody within {Healing.HerbRadius:0} paces.");
                    return;
            }
            if (food != null)
            {
                string gives = food.Heal > 0 ? $"Fills your belly by {food.Filling:0} and gives back {food.Heal:0} health." : $"Fills your belly by {food.Filling:0}.";
                all.Add(food.Breath ? gives + " Your breath returns at once." : gives);
                if (food.Days > 0) all.Add($"No hunger for {Time(pace.SatedFor(food))}.");
                if (food.Heal > 0) all.Add(food.Heal >= 30 ? InAFight : "With a beast near it comes slowly, and the next blow undoes the rest.");
            }
            // Coin has no worth but its own.
            if (Items.Get(item).Price > 0) all.Add(Worth(item, who));
        }

        /// <summary>What it is worth, and what the traders give this calling for one. Trade goods bring more in the town that they do not come from.</summary>
        public static string Worth(ItemId item, CallingId who)
        {
            // The three traders of the city pay alike.
            int city = Prices.Sell(item, who, ShopId.Innkeep), abbey = Prices.Sell(item, who, ShopId.Abbey);
            string haggled = who == CallingId.Merchant ? ", before you haggle" : "";
            string worth = $"Worth {Items.Get(item).Price} coin. ";
            if (city != abbey) return worth + $"In the city they pay you {city} for one, and at the abbey {abbey}{haggled}.";
            return worth + (city == 0 ? "Nobody pays you anything for a single one." : $"Traders pay you {city} for one{haggled}.");
        }

        private static readonly string InAFight = $"With a beast near it comes slowly, {Survival.MendRate:0} in a second, and the next blow undoes the rest.";

        /// <summary>A length of time as somebody would say it.</summary>
        public static string Time(double seconds)
        {
            if (seconds < 90) return $"{Math.Round(seconds):0} seconds";
            double minutes = Math.Round(seconds / 30) / 2;
            int whole = (int)minutes;
            return minutes > whole ? $"{whole} and a half minutes" : $"{whole} minutes";
        }

        /// <summary>What else is worth knowing about the body beside its gauges. Empty when there is nothing.</summary>
        public static string Condition(SelfState self)
        {
            string text = "";
            if (self.Food < Hunger.Weak) text = "Weak with hunger. Eat something.";
            else if (self.Sated > 0) text = $"No hunger for {Time(self.Sated)}.";
            if (self.Mending >= 1) text += (text.Length > 0 ? " " : "") + $"{Math.Ceiling(self.Mending):0} health is still to come.";
            if (self.Aura == AuraKind.Shadow) text += (text.Length > 0 ? " " : "") + "You are your own shadow.";
            return text;
        }

        /// <summary>The hint at the foot of the page. Names of actions stand in braces.</summary>
        public static string Help(bool gamepad) => gamepad
            ? "A goes to what can be done with it, {BeltUse} does the first of it at once. The shoulders turn to the journal."
            : "Arrows and Enter, or the mouse. {Interact} or a double click does the first thing at once. 1 to 0 put it on the belt. {Pack} closes.";
    }
}
