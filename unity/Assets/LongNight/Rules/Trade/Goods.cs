#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>Something on a stall: an item or a weapon.</summary>
    public readonly struct Goods : IEquatable<Goods>
    {
        private readonly int _id;

        private Goods(int id, bool isWeapon) { _id = id; IsWeapon = isWeapon; }

        public bool IsWeapon { get; }
        /// <summary>Only meaningful when <see cref="IsWeapon"/> is false.</summary>
        public ItemId Item => (ItemId)_id;
        /// <summary>Only meaningful when <see cref="IsWeapon"/> is true.</summary>
        public WeaponId Weapon => (WeaponId)_id;

        /// <summary>What it is worth before any terms.</summary>
        public int Worth => IsWeapon ? Weapons.Get(Weapon).Price : Items.Get(Item).Price;
        public string Name => IsWeapon ? Weapon.Name() : Item.Name();
        internal bool IsKnown => _id >= 0 && _id < (IsWeapon ? Names.Weapons.All.Count : Items.Count);

        public static implicit operator Goods(ItemId item) => new Goods((int)item, false);
        public static implicit operator Goods(WeaponId weapon) => new Goods((int)weapon, true);

        public static bool TryParse(string? name, out Goods goods)
        {
            if (Names.Items.TryParse(name, out ItemId item)) { goods = item; return true; }
            bool known = Names.Weapons.TryParse(name, out WeaponId weapon);
            goods = weapon;
            return known;
        }

        public bool Equals(Goods other) => _id == other._id && IsWeapon == other.IsWeapon;
        public override bool Equals(object? obj) => obj is Goods other && Equals(other);
        public override int GetHashCode() => IsWeapon ? ~_id : _id;
        public override string ToString() => Name;
    }
}
