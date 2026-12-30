#nullable enable
namespace LongNight.Rules
{
    public sealed class Weapon
    {
        internal Weapon(string name, int price, Attack light, Attack followUp, Attack heavy, double blockThrough, string blurb, bool ranged = false)
        {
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

        /// <summary>The attack that an action performs, or null when the action is not an attack.</summary>
        public Attack? AttackFor(ActionId action) =>
            action == ActionId.Light1 ? Light : action == ActionId.Light2 ? FollowUp : action == ActionId.Heavy ? Heavy : null;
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
                new Attack(0.6, 0.14, 0.55, 40, 4.0, 0.28, 3.4, 1.4, 34), 0.45, "Keeps the thing you fear at arm’s length."),
            new Weapon("Woodsman’s axe", 45,
                new Attack(0.32, 0.14, 0.36, 25, 2.1, 0.9, 1.3, 0.6, 20),
                new Attack(0.3, 0.14, 0.42, 27, 2.1, 0.9, 1.3, 0.6, 20),
                new Attack(0.72, 0.18, 0.62, 58, 2.3, 0.6, 1.8, 1.6, 40), 0.5, "Slow, and hated by all that grows."),
            new Weapon("Crossbow", 60,
                new Attack(0.35, 0.05, 1.1, 34, 45, 0.05, 0, 0.8, 12),
                new Attack(0.35, 0.05, 1.1, 34, 45, 0.05, 0, 0.8, 12),
                new Attack(0.7, 0.05, 1.2, 48, 55, 0.05, 0, 1.2, 20), 0.8, "One answer, then a long silence.", ranged: true),
            new Weapon("Long knife", 12,
                new Attack(0.13, 0.1, 0.19, 11, 1.8, 0.9, 1.3, 0.2, 9),
                new Attack(0.12, 0.1, 0.24, 13, 1.8, 0.9, 1.4, 0.25, 9),
                new Attack(0.38, 0.13, 0.4, 29, 2.0, 0.5, 2.6, 0.7, 24), 0.65, "Quick, and closer than you would like."),
        };

        public static Weapon Get(WeaponId weapon) => All[(int)weapon];
    }
}
