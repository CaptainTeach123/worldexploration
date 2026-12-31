#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;
using LongNight.Session;

namespace LongNight.Interface
{
    /// <summary>What the interface says of the hook and the blade of a Veteran.</summary>
    public static class HookWords
    {
        /// <summary>What he can do now: the hook, and for a moment after a parry the answer to it. The second has no text while there is none.</summary>
        /// <param name="riposte">Seconds for which the next thrust still answers.</param>
        /// <param name="hasQuarry">Somebody is where the hook would go.</param>
        public static void Crafts(SelfState self, double riposte, bool hasQuarry, Craft[] into)
        {
            bool isOut = self.Body.HookOut > 0 || self.Body.HookHolds != 0;
            into[0] = new Craft(PlayAction.Mend, isOut ? "The hook is out" : self.SpellWait > 0 ? $"The hook, in {Whole(self.SpellWait)}" : hasQuarry ? "Take hold" : "The hook", !isOut && self.SpellWait <= 0);
            into[1] = new Craft(PlayAction.Light, riposte > 0 && Weapons.Get(self.Body.Weapon).Riposte != null ? "Riposte" : "", true);
            into[2] = new Craft(PlayAction.Dodge, self.Body.Action == ActionId.Haul ? "Let go" : "", true);
        }

        /// <summary>A number that changes whenever <see cref="Crafts"/> would say something else.</summary>
        public static int Key(SelfState self, double riposte, bool hasQuarry) =>
            Whole(self.SpellWait) * 64 + (self.Body.HookOut > 0 || self.Body.HookHolds != 0 ? 1 : 0) + (riposte > 0 ? 2 : 0) + (hasQuarry ? 4 : 0) + (self.Body.Action == ActionId.Haul ? 8 : 0) + (self.Body.Weapon == WeaponId.Rapier ? 16 : 0);

        private static int Whole(double seconds) => (int)Math.Ceiling(seconds);

        /// <summary>How it is used, for the journal. The names of actions stand in braces.</summary>
        public static readonly IReadOnlyList<string> Lines = new[]
        {
            "{Mend} shoots the hook where you aim, as far as 12 paces. Small things come to your blade, and lie there for a moment. A leader comes two steps and has to turn round.",
            "What is too heavy to come fetches you instead, and quickly. {Dodge} lets go.",
            "{Guard} in the moment before a blow lands, and the rapier turns it aside. Then {Light} answers at once, and harder. A guard that is only held keeps little out.",
        };

        /// <summary>Why this cannot be bought, in place of its price, or null.</summary>
        public static string? WhyNotBuy(Goods goods, CallingId calling) => goods.IsWeapon ? Callings.Get(calling).WhyNotBear(goods.Weapon) : null;
    }
}
