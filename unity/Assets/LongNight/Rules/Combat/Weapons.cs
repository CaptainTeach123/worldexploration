#nullable enable
namespace LongNight.Rules
{
    public sealed class Weapon
    {
        internal Weapon(string name, int price, Attack light, Attack followUp, Attack heavy, double blockThrough, string blurb, bool ranged = false, bool twoHanded = false, Attack? riposte = null, double parryTime = 0)
        {
            TwoHanded = twoHanded; Riposte = riposte; ParryTime = parryTime;
            Name = name; Price = price; Light = light; FollowUp = followUp; Heavy = heavy; BlockThrough = blockThrough; Blurb = blurb; Ranged = ranged;
        }

        public string Name { get; }
        public int Price { get; }
        public Attack Light { get; }
        /// <summary>The second light attack of a chain.</summary>
        public Attack FollowUp { get; }
        public Attack Heavy { get; }
        /// <summary>Share of a blow that comes through its guard.</summary>
        public double BlockThrough { get; }
        public string Blurb { get; }
        public bool Ranged { get; }
        /// <summary>Nobody with one hand can use it.</summary>
        public bool TwoHanded { get; }
        /// <summary>What the next light stroke becomes for a moment after a parry: see <see cref="Fencing"/>. Null for a weapon that nobody fences with.</summary>
        public Attack? Riposte { get; }
        /// <summary>Seconds after raising a guard in which this blade turns a blow, for whoever would have less by their calling.</summary>
        public double ParryTime { get; }

        /// <summary>The attack that an action performs, or null when the action is not an attack.</summary>
        public Attack? AttackFor(ActionId action) =>
            action == ActionId.Light1 ? Light : action == ActionId.Light2 ? FollowUp : action == ActionId.Heavy ? Heavy : action == ActionId.Riposte ? Riposte : null;
    }

    public static class Weapons
    {
        /// <summary>In the order of <see cref="WeaponId"/>.</summary>
        private static readonly Weapon[] All =
        {
            //                                 windup active recover damage reach arc lunge stagger stamina
            new Weapon("Arming sword", 0,
                new Attack(0.2, 0.13, 0.26, 16, 2.3, 1.0, 1.5, 0.3, 15),
                new Attack(0.17, 0.13, 0.32, 18, 2.3, 1.1, 1.5, 0.35, 15),
                new Attack(0.52, 0.16, 0.5, 38, 2.6, 0.75, 2.2, 1, 32), 0.25, "Balanced. Its guard turns most blows."),
            new Weapon("Boar spear", 40,
                new Attack(0.24, 0.1, 0.3, 17, 3.4, 0.3, 1.0, 0.45, 14),
                new Attack(0.2, 0.1, 0.36, 19, 3.5, 0.3, 1.2, 0.45, 14),
                new Attack(0.6, 0.14, 0.55, 40, 4.0, 0.28, 3.4, 1.4, 34), 0.45, "Keeps the thing you fear at arm’s length.", twoHanded: true),
            new Weapon("Woodsman’s axe", 45,
                new Attack(0.32, 0.14, 0.36, 25, 2.1, 0.9, 1.3, 0.6, 20),
                new Attack(0.3, 0.14, 0.42, 27, 2.1, 0.9, 1.3, 0.6, 20),
                new Attack(0.72, 0.18, 0.62, 58, 2.3, 0.6, 1.8, 1.6, 40), 0.5, "Slow, and hated by all that grows."),
            new Weapon("Crossbow", 60,
                new Attack(0.35, 0.05, 1.1, 34, 45, 0.05, 0, 0.8, 12),
                new Attack(0.35, 0.05, 1.1, 34, 45, 0.05, 0, 0.8, 12),
                new Attack(0.7, 0.05, 1.2, 48, 55, 0.05, 0, 1.2, 20), 0.8, "One answer, then a long silence.", ranged: true, twoHanded: true),
            new Weapon("Long knife", 12,
                new Attack(0.13, 0.1, 0.19, 11, 1.8, 0.9, 1.3, 0.2, 9),
                new Attack(0.12, 0.1, 0.24, 13, 1.8, 0.9, 1.4, 0.25, 9),
                new Attack(0.38, 0.13, 0.4, 29, 2.0, 0.5, 2.6, 0.7, 24), 0.65, "Quick, and closer than you would like."),
            // Far, narrow and quick. Every thrust carries its owner ahead, and shakes nothing that is large.
            new Weapon("Rapier", 55,
                new Attack(0.17, 0.09, 0.24, 14, 2.8, 0.24, 2.4, 0.15, 12),
                new Attack(0.11, 0.09, 0.27, 13, 2.9, 0.24, 1.8, 0.15, 11),
                new Attack(0.44, 0.22, 0.5, 34, 3.0, 0.2, 4.2, 0.65, 28), 0.6, "Long, narrow, and all at the point. Turn a blow aside with it, and answer at once.",
                riposte: new Attack(0.04, 0.1, 0.26, 14 * Fencing.Riposte, 3.0, 0.3, 3.4, 0.4, 8), parryTime: Fencing.ParryTime),
        };

        public static Weapon Get(WeaponId weapon) => All[(int)weapon];
    }
}
