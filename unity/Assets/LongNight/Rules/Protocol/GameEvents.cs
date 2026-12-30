#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    public enum HitResult
    {
        Hit, Block, Parry,
        /// <summary>It hardly felt that.</summary>
        Immune,
        /// <summary>The telling blow after a parry.</summary>
        Riposte,
        /// <summary>A blow that follows another by itself. It stops nobody and shakes nothing.</summary>
        Echo,
        /// <summary>It took no health but breath: the whisper of a Murmur.</summary>
        Winded,
    }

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
        internal SoundEvent(string sound, double x, double y, double z, double volume, double pitch = 1, string? cue = null) { Sound = sound; X = x; Y = y; Z = z; Volume = volume; Pitch = pitch; Cue = cue; }
        /// <summary>Name of the recording.</summary>
        public string Sound { get; }
        public double X { get; }
        public double Y { get; }
        public double Z { get; }
        public double Volume { get; }
        public double Pitch { get; }
        /// <summary>
        /// A name of its own, for sounds that share a recording: "hound_snap_tell", for instance. Play the recording with
        /// this name when there is one, at its natural pitch, and otherwise <see cref="Sound"/> at <see cref="Pitch"/>.
        /// </summary>
        public string? Cue { get; }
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

    /// <summary>Somebody has fallen, or a beast has died. The end of a character comes as a <see cref="DeadMessage"/>.</summary>
    public sealed class DeathEvent : GameEvent
    {
        internal DeathEvent(int id) => Id = id;
        public int Id { get; }
    }

    /// <summary>A beast shows itself, changes its manner, goes, or dies.</summary>
    public sealed class BeastEvent : GameEvent
    {
        internal BeastEvent(BeastDeed deed, CreatureKind beast, int id, int manner, double x, double z) { Deed = deed; Beast = beast; Id = id; Manner = manner; X = x; Z = z; }
        public BeastDeed Deed { get; }
        public CreatureKind Beast { get; }
        public int Id { get; }
        /// <summary>The manner that it has now.</summary>
        public int Manner { get; }
        public double X { get; }
        public double Z { get; }
    }

    /// <summary>What everybody near is told of a pack. The names are part of the protocol.</summary>
    public enum PackDeed
    {
        /// <summary>It has found somebody and goes round them.</summary>
        Stalk,
        /// <summary>It has made up its mind whom it wants.</summary>
        Chosen,
        /// <summary>The silence before the rush.</summary>
        Hush,
        Rush,
        /// <summary>It draws back, all at once.</summary>
        Break,
        /// <summary>It goes and does not come back.</summary>
        Gone,
        /// <summary>The sun has risen on it.</summary>
        Burn,
    }

    public sealed class PackEvent : GameEvent
    {
        internal PackEvent(PackDeed deed, int pack, int player, int size, double x, double z) { Deed = deed; Pack = pack; Player = player; Size = size; X = x; Z = z; }
        public PackDeed Deed { get; }
        /// <summary>Its number, so that two of them can be told apart.</summary>
        public int Pack { get; }
        /// <summary>The one whom it is about, or 0.</summary>
        public int Player { get; }
        /// <summary>How many there are.</summary>
        public int Size { get; }
        /// <summary>The middle of them.</summary>
        public double X { get; }
        public double Z { get; }
    }

    /// <summary>A demon has been slain. Whoever burns in the sun is only gone.</summary>
    public sealed class FellEvent : GameEvent
    {
        internal FellEvent(int id, int by, FiendKind kind, bool isHeavy, HarmKind how) { Id = id; By = by; Kind = kind; IsHeavy = isHeavy; How = how; }
        public int Id { get; }
        /// <summary>The player who did it, for the side from which it came.</summary>
        public int By { get; }
        public FiendKind Kind { get; }
        public bool IsHeavy { get; }
        public HarmKind How { get; }
    }

    /// <summary>A Murmur speaks. No words are sent: <see cref="Moment"/> says what it is about, and each client finds a line for whom it is meant.</summary>
    public sealed class TauntEvent : GameEvent
    {
        internal TauntEvent(TauntMoment moment, int speaker, int to, double x, double y, double z) { Moment = moment; Speaker = speaker; To = to; X = x; Y = y; Z = z; }
        public TauntMoment Moment { get; }
        public int Speaker { get; }
        /// <summary>The player who hears it close and clear. For everybody else it is a murmur.</summary>
        public int To { get; }
        public double X { get; }
        public double Y { get; }
        public double Z { get; }
    }

    /// <summary>Somebody notices that something is coming. The sounds come as events of their own.</summary>
    public sealed class OmenEvent : GameEvent
    {
        internal OmenEvent(CreatureKind beast, int number, string words, GroundPoint? sign, int to) { Beast = beast; Number = number; Words = words; Sign = sign; To = to; }
        public CreatureKind Beast { get; }
        /// <summary>From 0 up to <see cref="Hunting.OmenCount"/>, each closer than the last.</summary>
        public int Number { get; }
        public string Words { get; }
        /// <summary>Where something was left beside the road, if there was room for it.</summary>
        public GroundPoint? Sign { get; }
        public int To { get; }
    }

    /// <summary>Plain advice for somebody who has not met a beast before. See <see cref="Counsel"/> for the words in braces.</summary>
    public sealed class CounselEvent : GameEvent
    {
        internal CounselEvent(string title, string text, int to) { Title = title; Text = text; To = to; }
        public string Title { get; }
        public string Text { get; }
        public int To { get; }
    }

    public enum CureKind { Spell, Herb }

    /// <summary>A Professor's spell or herb has reached somebody and begins to heal them. By and target are the same when it is herself.</summary>
    public sealed class CureEvent : GameEvent
    {
        internal CureEvent(CureKind kind, int by, int target) { Kind = kind; By = by; Target = target; }
        public CureKind Kind { get; }
        public int By { get; }
        public int Target { get; }
    }

    /// <summary>A trophy comes into somebody's hands. Its name and history are in <see cref="Trophies"/>.</summary>
    public sealed class TrophyEvent : GameEvent
    {
        internal TrophyEvent(TrophyId id, int degree, int to) { Id = id; Degree = degree; To = to; }
        public TrophyId Id { get; }
        /// <summary>2 when it deepens one that they already had.</summary>
        public int Degree { get; }
        public int To { get; }
    }
}
