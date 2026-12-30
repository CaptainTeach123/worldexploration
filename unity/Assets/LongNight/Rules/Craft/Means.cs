#nullable enable
namespace LongNight.Rules
{
    /// <summary>
    /// The numbers of one traveller: those of the calling, grown by the level. What they have learned and what they hold
    /// in the hand will join as further arguments of <see cref="Of"/>. Never changed once made. Server and client work it
    /// out alike, so none of it is sent.
    /// </summary>
    public sealed class Means
    {
        /// <summary>What each level after the first adds: health, and a share of harm.</summary>
        public const double HealthEach = 2, MightEach = 0.02;

        private Means(Calling c, int level)
        {
            Level = level;
            Health = c.Health + HealthEach * (level - 1);
            // Times exactly one at the first level, so that recordings agree to the last bit.
            Might = c.Might * (1 + MightEach * (level - 1));
            Mana = c.Mana;
        }

        public static Means Of(CallingId calling, int level = 1) => new Means(Callings.Get(calling), level);

        public int Level { get; }
        /// <summary>Full health, and what multiplies harm dealt.</summary>
        public double Health { get; }
        public double Might { get; }
        public double Mana { get; }

        // The Professor.
        /// <summary>Whether her art heals anybody, herself included. See GameServer.Cure.</summary>
        public bool MayHeal => true;
        public double MendReach => Healing.AuraRadius;
        /// <summary>Health per second, and the same while something hunts nearby.</summary>
        public double MendRate => Healing.AuraRate;
        public double MendInDanger => Healing.AuraRateInDanger;
        public double HerbReach => Healing.HerbRadius;
        public double HerbHeals => Healing.HerbHeals;
        public double ShadowReach => Healing.AuraRadius;
        /// <summary>From how many the shadow takes at once. The nearest come first.</summary>
        public int ShadowMouths => 3;
        public double ShadowCost => Healing.ShadowCost;
        public double TurnWait => Healing.TurnWait;

        /// <summary>What the shadow takes in a second. A great beast bears far more than a demon, so there are two numbers.</summary>
        internal double ShadowHarm(FoeRank rank) => rank == FoeRank.Great ? Healing.ShadowHarm : Healing.ShadowHarmSmall;
    }
}
