#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;

namespace LongNight.Interface
{
    /// <summary>
    /// The belt as this player has laid it out. Everything that can be used has a place, and the first ten have the number
    /// keys. The server knows nothing of it.
    /// </summary>
    public sealed class BeltPlaces
    {
        private readonly ItemId[] _order = new ItemId[Belt.Order.Count];

        public BeltPlaces() { for (int i = 0; i < _order.Length; i++) _order[i] = Belt.Order[i]; }

        public ItemId this[int place] => _order[place];
        public IReadOnlyList<ItemId> Order => _order;
        /// <summary>Goes up with every change.</summary>
        public int Version { get; private set; }
        /// <summary>The player has moved something.</summary>
        public event Action? Changed;

        /// <summary>Which of the ten keys a thing is on, counted from 0, or -1.</summary>
        public int KeyOf(ItemId item) { int at = Array.IndexOf(_order, item); return at < Belt.Keys ? at : -1; }

        /// <summary>Puts a thing on one of the ten keys. What was there goes to where the thing was, so that nothing is lost.</summary>
        public bool Put(ItemId item, int place)
        {
            int from = Array.IndexOf(_order, item);
            if (from < 0 || place < 0 || place >= Belt.Keys || from == place) return false;
            (_order[from], _order[place]) = (_order[place], item);
            Version++;
            Changed?.Invoke();
            return true;
        }

        public int Next(Inventory pack, int from, int step) => Belt.Next(pack, from, step, _order);

        public string Write() => string.Join(",", Array.ConvertAll(_order, i => i.Name()));

        /// <summary>Takes back what <see cref="Write"/> gave. Names that are unknown or given twice are left out, and what is missing follows in the usual order.</summary>
        public void Read(string? text)
        {
            if (string.IsNullOrEmpty(text)) return;
            var order = new List<ItemId>();
            foreach (string name in text!.Split(',')) if (Names.Items.TryParse(name, out ItemId i) && Belt.CanUse(i) && !order.Contains(i)) order.Add(i);
            foreach (ItemId i in Belt.Order) if (!order.Contains(i)) order.Add(i);
            order.CopyTo(_order);
            Version++;
        }
    }
}
