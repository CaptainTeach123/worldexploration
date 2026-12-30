#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// One of the six callings. Each changes what a traveller can do, not only how well. The server, the
    /// interface and the tests all read these numbers.
    /// </summary>
    public sealed class Calling
    {
        internal Calling(CallingId id, string name, string epithet, string[] story, string[] perks, WeaponId[] weapons, Inventory kit)
        {
            Id = id; Name = name; Epithet = epithet; Story = story; Perks = perks; Weapons = weapons; Kit = kit;
        }

        public CallingId Id { get; }
        public string Name { get; }
        public string Epithet { get; }
        /// <summary>Told on the title screen and kept in the journal.</summary>
        public IReadOnlyList<string> Story { get; }
        public IReadOnlyList<string> Perks { get; }
        public IReadOnlyList<WeaponId> Weapons { get; }
        public Inventory Kit { get; }

        /// <summary>Full health, and full breath.</summary>
        public double Health { get; internal set; } = 100;
        public double Breath { get; internal set; } = Stamina.Max;
        /// <summary>What there is to spend on spells. Zero for everybody who knows none.</summary>
        public double Mana { get; internal set; }

        /// <summary>Multiplies damage dealt.</summary>
        public double Might { get; internal set; } = 1;
        /// <summary>Multiplies damage taken.</summary>
        public double Hide { get; internal set; } = 1;
        /// <summary>Multiplies the damage that comes through a raised guard.</summary>
        public double Guard { get; internal set; } = 1;
        /// <summary>Seconds after raising a guard in which it turns a blow completely.</summary>
        public double ParryTime { get; internal set; } = 0.22;
        /// <summary>Multiplies how much of each thing fits in the pack.</summary>
        public double Pack { get; internal set; } = 1;
        /// <summary>Share of an item's worth that a shop pays.</summary>
        public double SellShare { get; internal set; } = 0.4;
        /// <summary>Multiplies the stamina that each stroke costs.</summary>
        public double Effort { get; internal set; } = 1;
        /// <summary>Multiplies the weight among other bodies, and how far small ones are thrown by a shoulder, a dodge or a heavy blow. See <see cref="Bodies"/>.</summary>
        public double Push { get; internal set; } = 1;
        /// <summary>Has one hand only, and a hook on a chain in place of the other. See <see cref="Grapple"/>.</summary>
        public bool HasHook { get; internal set; }

        /// <summary>Why they cannot use a weapon at all, or null when they can.</summary>
        public string? WhyNotBear(WeaponId weapon) => HasHook && Rules.Weapons.Get(weapon).TwoHanded ? "It wants two hands." : null;
    }
}
