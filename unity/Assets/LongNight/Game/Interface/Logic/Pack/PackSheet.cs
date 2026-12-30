#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;

namespace LongNight.Interface
{
    /// <summary>Everything that somebody carries, sorted onto the shelves of the page.</summary>
    public sealed class PackSheet
    {
        /// <summary>Within a shelf, what is wanted in a hurry stands first.</summary>
        private static readonly ItemId[] Sorted =
        {
            ItemId.Bandage, ItemId.Oil, ItemId.Salt, ItemId.Rowan, ItemId.Silver, ItemId.Tripwire, ItemId.Bell,
            ItemId.Stew, ItemId.Broth, ItemId.Pottage, ItemId.Bread, ItemId.Yarrow, ItemId.Pork, ItemId.Turnip, ItemId.Mushroom, ItemId.Berries,
            ItemId.Coin, ItemId.Wood, ItemId.Bolt, ItemId.Spice, ItemId.Wine, ItemId.Relic,
        };

        private readonly List<PackThing>[] _shelves = new List<PackThing>[(int)Shelf.Trophies + 1];

        private PackSheet() { for (int i = 0; i < _shelves.Length; i++) _shelves[i] = new List<PackThing>(); }

        public IReadOnlyList<PackThing> this[Shelf shelf] => _shelves[(int)shelf];

        /// <param name="kept">The key of a thing that stays on the page when the last one is gone, so that a second press cannot use whatever moves up into its place.</param>
        public static PackSheet Of(SelfState self, BeltPlaces belt, PackOrder order = PackOrder.Kind, string? kept = null)
        {
            var sheet = new PackSheet();
            for (int i = 0; i < self.Weapons.Count; i++) sheet.Add(Arm(self.Weapons[i], self.Weapons[i] == self.Body.Weapon));
            // In the order of their slots.
            for (int i = 0; i < self.Worn.Count; i++) sheet.Add(Token(self.Worn[i], DegreeOf(self, self.Worn[i]), true));
            for (int i = 0; i < self.Trophies.Count; i++) if (!IsWorn(self, self.Trophies[i].Id)) sheet.Add(Token(self.Trophies[i].Id, self.Trophies[i].Degree, false));

            Calling calling = Callings.Get(self.Body.Calling);
            var goods = new List<PackThing>();
            foreach (KeyValuePair<ItemId, int> i in self.Pack)
                if (i.Value > 0 || KeyOf(i.Key) == kept)
                    goods.Add(new PackThing(KeyOf(i.Key), order == PackOrder.Kind ? ShelfOf(i.Key) : Shelf.Goods, i.Key.Name(), Items.Get(i.Key).Name) { Item = i.Key, Count = i.Value, Most = Items.Capacity(i.Key, calling), Belt = belt.KeyOf(i.Key) });
            // The pack lists things as they were found, so nothing has to be done for that order.
            if (order == PackOrder.Kind) goods.Sort((a, b) => RankOf(a.Item!.Value).CompareTo(RankOf(b.Item!.Value)));
            else if (order == PackOrder.Name) goods.Sort((a, b) => string.CompareOrdinal(a.Name, b.Name));
            foreach (PackThing t in goods) sheet.Add(t);
            return sheet;
        }

        private void Add(PackThing t) => _shelves[(int)t.Shelf].Add(t);

        public PackThing? Find(string? key)
        {
            foreach (List<PackThing> shelf in _shelves) foreach (PackThing t in shelf) if (t.Key == key) return t;
            return null;
        }

        /// <summary>What the page opens with when nothing was chosen before: the weapon in the hand.</summary>
        public PackThing? First()
        {
            foreach (PackThing t in this[Shelf.Arms]) if (t.IsOn) return t;
            foreach (List<PackThing> shelf in _shelves) if (shelf.Count > 0) return shelf[0];
            return null;
        }

        public PackThing? InHand() { foreach (PackThing t in this[Shelf.Arms]) if (t.IsOn) return t; return null; }

        public static string KeyOf(ItemId item) => "item-" + item.Name();

        private static PackThing Arm(WeaponId w, bool held) => new PackThing("arm-" + w.Name(), Shelf.Arms, w.Name(), Weapons.Get(w).Name) { Weapon = w, IsOn = held };
        private static PackThing Token(TrophyId id, int degree, bool worn) => new PackThing("trophy-" + id.Name(), worn ? Shelf.Worn : Shelf.Trophies, Trophies.Get(id).Beast.Name(), Trophies.Get(id).Name) { Trophy = id, Degree = degree, IsOn = worn };

        private static bool IsWorn(SelfState self, TrophyId id) { for (int i = 0; i < self.Worn.Count; i++) if (self.Worn[i] == id) return true; return false; }
        private static int DegreeOf(SelfState self, TrophyId id) { for (int i = 0; i < self.Trophies.Count; i++) if (self.Trophies[i].Id == id) return self.Trophies[i].Degree; return 1; }

        /// <summary>Anything newer than the first twenty-two is made by demons and wanted by a smith.</summary>
        public static Shelf ShelfOf(ItemId item)
        {
            if (item > ItemId.Relic) return Shelf.Smith;
            if (Items.Get(item).Food != null) return Shelf.Food;
            switch (item)
            {
                case ItemId.Coin: case ItemId.Wood: case ItemId.Bolt: case ItemId.Spice: case ItemId.Wine: case ItemId.Relic: return Shelf.Goods;
                default: return Shelf.Night;
            }
        }

        private static int RankOf(ItemId item) { int at = Array.IndexOf(Sorted, item); return at < 0 ? Sorted.Length + (int)item : at; }

        public static string NameOf(Shelf shelf, PackOrder order)
        {
            switch (shelf)
            {
                case Shelf.Arms: return "Arms";
                case Shelf.Worn: return "Trophies worn";
                case Shelf.Trophies: return "Trophies not worn";
                case Shelf.Night: return "Against the night";
                case Shelf.Food: return "Food and herbs";
                case Shelf.Goods: return order == PackOrder.Kind ? "Goods" : "Everything else";
                default: return "For the smith";
            }
        }

        public static string NameOf(PackOrder order) => order == PackOrder.Kind ? "Sorted by kind" : order == PackOrder.Name ? "Sorted by name" : "As it was found";
    }
}
