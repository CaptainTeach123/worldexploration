#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>What all creatures of a kind share.</summary>
    public sealed class Species
    {
        private readonly Func<Beast, WeaponId, bool, double> _hurt;

        private Species(CreatureKind kind, double health, double radius, double height, Senses senses, State<Beast> initial, Func<Beast, WeaponId, bool, double> hurt)
        {
            Kind = kind; Health = health; Radius = radius; Height = height; Senses = senses; Initial = initial; _hurt = hurt;
        }

        public CreatureKind Kind { get; }
        public double Health { get; }
        public double Radius { get; }
        public double Height { get; }
        public Senses Senses { get; }
        internal State<Beast> Initial { get; }

        /// <summary>Multiplies the damage of a hit. Silver, axes and bells each answer one creature.</summary>
        public double HurtBy(Beast beast, WeaponId weapon, bool silvered) => _hurt(beast, weapon, silvered);

        private static readonly Species HollowHound = new Species(CreatureKind.Hound, 95, 0.55, 1.2, new Senses(46, 4.2, 1.5, 0.4), HoundStates.Prowl, (b, weapon, silvered) => silvered ? 1.7 : 0.28);
        private static readonly Species WychwoodWarden = new Species(CreatureKind.Warden, 620, 1.3, 5.5, new Senses(34, 6.2, 0.8, 0.7), WardenStates.Rooted, (b, weapon, silvered) => weapon == WeaponId.Axe ? 1.3 : 0.35);
        private static readonly Species BorrowedVoice = new Species(CreatureKind.Voice, 80, 0.45, 2.3, new Senses(60, 6.2, 2.2, 0.6), VoiceStates.Drift, (b, weapon, silvered) => b.States.Current == VoiceStates.Bared ? 2 : 0.08);

        public static Species Of(CreatureKind kind) => kind == CreatureKind.Hound ? HollowHound : kind == CreatureKind.Warden ? WychwoodWarden : BorrowedVoice;
    }
}
