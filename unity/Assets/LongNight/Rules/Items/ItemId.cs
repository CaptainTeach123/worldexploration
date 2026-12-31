#nullable enable
namespace LongNight.Rules
{
    /// <summary>Everything that fits in a pack. The order is part of the protocol.</summary>
    public enum ItemId
    {
        Wood, Rowan, Salt, Oil, Bandage, Bread, Silver, Tripwire, Coin, Bolt, Bell,
        Yarrow, Mushroom, Berries, Turnip, Pork, Pottage, Stew, Broth, Spice, Wine, Relic,
        /// <summary>What demons leave behind. Nothing gives them yet.</summary>
        Sinew, Claw, Cinder, CoffinIron, GraveCharm,
    }

    public enum WeaponId { Sword, Spear, Axe, Crossbow, Knife, Rapier }

    public enum CallingId { Soldier, Merchant, Farmer, Cook, Professor, Veteran }

    /// <summary>What goes out from a Professor. The second is the dark side of the first. The third is for one who has given up healing and is not her shadow at present, and no message may ask for it.</summary>
    public enum AuraKind { Mending, Shadow, None }

    public enum RecipeId { Pottage, Broth, Stew }
}
