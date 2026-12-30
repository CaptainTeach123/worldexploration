#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    public enum HitResult { Hit, Block, Parry, Immune }

    /// <summary>Something that happened once.</summary>
    public abstract class GameEvent { }

    public sealed class HitEvent : GameEvent
    {
        internal HitEvent(int target, int by, int damage, double x, double y, double z, HitResult result) { Target = target; By = by; Damage = damage; X = x; Y = y; Z = z; Result = result; }
        public int Target { get; }
        public int By { get; }
        public int Damage { get; }
        public double X { get; }
        public double Y { get; }
        public double Z { get; }
        public HitResult Result { get; }
    }

    public sealed class SoundEvent : GameEvent
    {
        internal SoundEvent(string sound, double x, double y, double z, double volume) { Sound = sound; X = x; Y = y; Z = z; Volume = volume; }
        /// <summary>Name of the recording.</summary>
        public string Sound { get; }
        public double X { get; }
        public double Y { get; }
        public double Z { get; }
        public double Volume { get; }
    }

    public sealed class SayEvent : GameEvent
    {
        internal SayEvent(int speaker, string name, string text) { Speaker = speaker; Name = name; Text = text; }
        public int Speaker { get; }
        /// <summary>The name shown, which is not always the truth.</summary>
        public string Name { get; }
        public string Text { get; }
    }

    /// <summary>A short note to one player.</summary>
    public sealed class ToastEvent : GameEvent
    {
        internal ToastEvent(string text, int to) { Text = text; To = to; }
        public string Text { get; }
        public int To { get; }
    }

    /// <summary>A line of folklore was learned.</summary>
    public sealed class LoreEvent : GameEvent
    {
        internal LoreEvent(Lesson lesson, int to) { Lesson = lesson; To = to; }
        public Lesson Lesson { get; }
        public int To { get; }
    }

    public readonly struct StockLine
    {
        public readonly Goods Goods;
        public readonly int Price;
        /// <summary>Shown only to merchants.</summary>
        public readonly bool Rare;

        internal StockLine(Goods goods, int price, bool rare) { Goods = goods; Price = price; Rare = rare; }
    }

    public readonly struct Offer
    {
        public readonly ItemId Item;
        public readonly int Price;

        internal Offer(ItemId item, int price) { Item = item; Price = price; }
    }

    /// <summary>What a trader sells, pays and can still spend.</summary>
    public sealed class ShopEvent : GameEvent
    {
        internal ShopEvent(int trader, int to, bool again, int purse, IReadOnlyList<StockLine> stock, IReadOnlyList<Offer> offers, Deal? haggle)
        {
            Trader = trader; To = to; Again = again; Purse = purse; Stock = stock; Offers = offers; Haggle = haggle;
        }

        public int Trader { get; }
        public int To { get; }
        /// <summary>True for an update to a shop that is already open.</summary>
        public bool Again { get; }
        public int Purse { get; }
        public IReadOnlyList<StockLine> Stock { get; }
        /// <summary>What this trader pays for each thing carried.</summary>
        public IReadOnlyList<Offer> Offers { get; }
        /// <summary>Terms so far. Null for anyone who cannot haggle.</summary>
        public Deal? Haggle { get; }
    }

    public sealed class PhaseEvent : GameEvent
    {
        internal PhaseEvent(DayPhase phase) => Phase = phase;
        public DayPhase Phase { get; }
    }

    public sealed class DeathEvent : GameEvent
    {
        internal DeathEvent(int id) => Id = id;
        public int Id { get; }
    }
}
