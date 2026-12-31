#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>Something that a client asks for. Never trusted: see <see cref="ClientMessageCheck"/>.</summary>
    public abstract class ClientMessage { }

    public sealed class JoinMessage : ClientMessage
    {
        public JoinMessage(int version, string name, string? token = null, CallingId? calling = null) { Version = version; Name = name; Token = token; Calling = calling; }

        public int Version { get; }
        public string Name { get; }
        /// <summary>Given out by the server at the first visit. It proves who somebody is.</summary>
        public string? Token { get; }
        /// <summary>Only read when the character is new.</summary>
        public CallingId? Calling { get; }
    }

    public sealed class InputMessage : ClientMessage
    {
        public const int MostCommands = 12;

        public InputMessage(params InputCommand[] commands) => Commands = commands;

        public IReadOnlyList<InputCommand> Commands { get; }
    }

    /// <summary>Speak, gather, read, feed a fire or raise a companion, depending on what the entity is.</summary>
    public sealed class InteractMessage : ClientMessage
    {
        public InteractMessage(int entity) => Entity = entity;
        public int Entity { get; }
    }

    public sealed class UseMessage : ClientMessage
    {
        public UseMessage(ItemId item) => Item = item;
        public ItemId Item { get; }
    }

    public sealed class BuyMessage : ClientMessage
    {
        public BuyMessage(int trader, Goods goods) { Trader = trader; Goods = goods; }
        public int Trader { get; }
        public Goods Goods { get; }
    }

    public sealed class SellMessage : ClientMessage
    {
        public SellMessage(int trader, ItemId item) { Trader = trader; Item = item; }
        public int Trader { get; }
        public ItemId Item { get; }
    }

    public sealed class HaggleMessage : ClientMessage
    {
        public HaggleMessage(int trader) => Trader = trader;
        public int Trader { get; }
    }

    public sealed class CookMessage : ClientMessage
    {
        public CookMessage(RecipeId recipe) => Recipe = recipe;
        public RecipeId Recipe { get; }
    }

    public sealed class GiveMessage : ClientMessage
    {
        public GiveMessage(int to, ItemId item) { To = to; Item = item; }
        public int To { get; }
        public ItemId Item { get; }
    }

    /// <summary>A Professor's healing spell. The target is the id of a player, and her own means herself.</summary>
    public sealed class CastMessage : ClientMessage
    {
        public CastMessage(int target) => Target = target;
        public int Target { get; }
    }

    /// <summary>Which aura a Professor wants to have.</summary>
    public sealed class AuraMessage : ClientMessage
    {
        public AuraMessage(AuraKind to) => To = to;
        public AuraKind To { get; }
    }

    /// <summary>A Veteran shoots his hook along a yaw of the rules.</summary>
    public sealed class HookMessage : ClientMessage
    {
        public HookMessage(double yaw) => Yaw = yaw;
        public double Yaw { get; }
    }

    public sealed class EquipMessage : ClientMessage
    {
        public EquipMessage(WeaponId weapon) => Weapon = weapon;
        public WeaponId Weapon { get; }
    }

    /// <summary>Which trophies to wear. Only at rest, and only from what is owned.</summary>
    public sealed class WearMessage : ClientMessage
    {
        public WearMessage(params TrophyId[] worn) => Worn = worn;
        public IReadOnlyList<TrophyId> Worn { get; }
    }

    /// <summary>Calls on a worn trophy, or on the first that is ready when none is named.</summary>
    public sealed class RiteMessage : ClientMessage
    {
        public RiteMessage(TrophyId? trophy = null) => Trophy = trophy;
        public TrophyId? Trophy { get; }
    }

    /// <summary>Light the lantern or put it out.</summary>
    public sealed class LanternMessage : ClientMessage { }

    public sealed class CampMessage : ClientMessage { }

    public sealed class PingMessage : ClientMessage
    {
        public PingMessage(double clock) => Clock = clock;
        /// <summary>Sent back unchanged.</summary>
        public double Clock { get; }
    }

    /// <summary>A development command. Ignored unless the server allows them.</summary>
    public sealed class DevMessage : ClientMessage
    {
        public const int LongestCommand = 40;

        public DevMessage(string command, double a = 0, double b = 0) { Command = command; A = a; B = b; }
        public string Command { get; }
        public double A { get; }
        public double B { get; }
    }
}
