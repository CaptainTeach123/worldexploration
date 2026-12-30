#nullable enable
namespace LongNight.Rules
{
    /// <summary>In words: small one, leader, great beast.</summary>
    internal enum FoeRank { Small, Elite, Great }

    /// <summary>By what a foe loses health. The first four are blows, and the rest is harm without one.</summary>
    public enum HarmKind
    {
        Stroke, Echo, Leap, Bolt,
        Fire, Barb, Shadow, Spell, Thorn,
    }

    /// <summary>
    /// Whatever hunts and can be struck: the five beasts now, and the packs of the night when they come. Strokes,
    /// quarrels, marks and auras know their foes only by this.
    /// </summary>
    internal interface IFoe
    {
        int Id { get; }
        FoeRank Rank { get; }
        double X { get; }
        double Y { get; }
        double Z { get; }
        double Radius { get; }
        double Height { get; }
        /// <summary>Metres per second over the ground, whatever moves it.</summary>
        double VelocityX { get; }
        double VelocityZ { get; }
        /// <summary>See <see cref="Bodies"/>. Whoever is not solid is walked through: a shade that has gone out, or what burns.</summary>
        double Weight { get; }
        bool IsSolid { get; }
        /// <summary>It leans on whoever it touches. That moves them, and never harms.</summary>
        bool Presses { get; }
        double Health { get; }
        double FullHealth { get; }
        /// <summary>Awake, in sight, and not burning in the sun.</summary>
        bool CanBeStruck { get; }
        /// <summary>The player whom it is after, or 0.</summary>
        int Quarry { get; }
        /// <summary>Multiplies every blow that it takes.</summary>
        double Openness { get; }
        Muster Muster { get; }
        ref Ails Ails { get; }

        /// <summary>What its nature leaves of a blow.</summary>
        double HurtBy(WeaponId weapon, bool silvered);

        /// <summary>
        /// The only way to lose health, footing and courage, and to die. The harm is final. Call
        /// <see cref="GameServer.Land"/> or <see cref="GameServer.Drain"/>, which work it out and then come here.
        /// </summary>
        void Suffer(double harm, ServerPlayer by, double stagger, HarmKind how);

        /// <summary>Takes back a blow that is announced and has not landed, and the turn with it. True when there was one to take. Nobody does that to a great beast.</summary>
        bool Break(ServerPlayer? by);

        /// <summary>Pushed along a direction, as far as there is room.</summary>
        void Shove(double dx, double dz, double metres);
    }
}
