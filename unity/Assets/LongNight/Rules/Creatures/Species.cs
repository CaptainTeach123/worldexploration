#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>Something between a beast and its prey that it will not cross.</summary>
    internal readonly struct Barrier
    {
        public readonly double X, Z, Radius;
        public Barrier(double x, double z, double radius) { X = x; Z = z; Radius = radius; }
    }

    /// <summary>The nature of one beast: its body, its habits, and what the journal says of it that is true.</summary>
    public abstract class Species
    {
        private static readonly Species[] Known = { new HollowHound(), new MarrowWidow(), new WychwoodWarden(), new BorrowedVoice(), new AntleredSaint() };

        private protected Species(CreatureKind kind, string name, double health, double radius, double height, Senses senses) { Kind = kind; Name = name; Health = health; Radius = radius; Height = height; Senses = senses; }

        public static Species Of(CreatureKind kind) => Known[(int)kind];

        public CreatureKind Kind { get; }
        public string Name { get; }
        /// <summary>Against one hunter.</summary>
        public double Health { get; }
        public double Radius { get; }
        public double Height { get; }
        public Senses Senses { get; }

        /// <summary>
        /// Health against so many hunters. It grows by more than one share for each, because a company opens it far more
        /// often, and least for those whose blows find everybody at once. Its blows never grow.
        /// </summary>
        public double HealthAgainst(int hunters) => hunters <= 1 ? Health : Health * Company[Math.Min(hunters, Simulation.MaxPlayers) - 2];

        // --- In a fight ---

        /// <summary>Health against two, three and four hunters, as a share of what one faces. Measured with Tools/Balance.</summary>
        internal double[] Company = { 2, 3, 4 };

        /// <summary>Speed close by and over open ground.</summary>
        internal double Walk, Run;
        /// <summary>The distance that it likes to keep, and how quickly it turns.</summary>
        internal double Keep, Spin;
        /// <summary>Seconds between one attack and the next, in each manner.</summary>
        internal double[] Pace = Array.Empty<double>();
        /// <summary>How much the weight of a blow shakes it.</summary>
        internal double Footing;
        /// <summary>Its cry when it changes, and when it is hurt.</summary>
        internal SoundCue Cry, HurtCry;
        /// <summary>Wakes without being seen, and shows itself later.</summary>
        internal virtual bool StartsUnseen => false;
        /// <summary>Seconds for which it waits outside a fire or a ring of salt before it goes.</summary>
        internal double Patience = 45;
        /// <summary>Seconds of running after which it lets somebody go who has stopped fighting. Whoever flees always gets away, if they live so long.</summary>
        internal double Chase = 24;
        /// <summary>Still strikes from outside whatever bars its way.</summary>
        internal virtual bool ReachesOverBarriers => false;
        /// <summary>What it does after a change of manner.</summary>
        internal virtual State<Beast> AfterTurn => Fight.Close;

        /// <summary>Multiplies the damage of a hit.</summary>
        public abstract double HurtBy(Beast beast, WeaponId weapon, bool silvered);

        /// <summary>Whether it goes on after this traveller, where they are now.</summary>
        internal virtual bool Follows(Beast b, Prey p) => true;
        internal virtual Barrier? Bars(Beast b, Prey p) => null;
        /// <summary>A move that it will not use at present.</summary>
        internal virtual bool Refuses(Beast b, Move m) => false;
        /// <summary>Multiplies how well it follows its target while it winds up.</summary>
        internal virtual double Aim(Beast b, Prey p) => 1;
        /// <summary>How much more it wants one traveller than another, in metres.</summary>
        internal virtual double Favours(Prey p) => 0;
        /// <summary>Every tick while it is awake.</summary>
        internal virtual void Live(Beast b, double dt) { }
        /// <summary>Answers something used near it. Returns what the user is told, or null when it does not care.</summary>
        internal virtual string? Answer(Beast b, ItemId item) => null;

        // --- Coming closer. Each does this in its own way. ---

        internal abstract void BeginStalk(Beast b);
        internal abstract State<Beast>? Stalk(Beast b, double dt);

        private protected static SoundCue Voice(string name, string like, double pitch) => new SoundCue(name, like, 1, pitch);
    }
}
