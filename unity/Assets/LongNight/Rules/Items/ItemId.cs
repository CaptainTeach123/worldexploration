#nullable enable
namespace LongNight.Rules
{
    /// <summary>Everything that fits in a pack. The order is part of the protocol.</summary>
    public enum ItemId
    {
        Wood, Rowan, Salt, Oil, Bandage, Bread, Silver, Tripwire, Coin, Bolt, Bell,
        Yarrow, Mushroom, Berries, Turnip, Pork, Pottage, Stew, Broth, Spice, Wine, Relic,
    }

    public enum WeaponId { Sword, Spear, Axe, Crossbow, Knife }

    public enum CallingId { Soldier, Merchant, Farmer, Cook }

    public enum RecipeId { Pottage, Broth, Stew }
}
