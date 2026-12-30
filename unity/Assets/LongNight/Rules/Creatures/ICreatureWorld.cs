#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>What a creature may know about a player. Refreshed on every tick, so do not keep one.</summary>
    public sealed class Prey
    {
        public int Id { get; internal set; }
        public string Name { get; internal set; } = "";
        public double X { get; internal set; }
        public double Z { get; internal set; }
        public double Yaw { get; internal set; }
        public double Speed { get; internal set; }
        /// <summary>Health as a share of full health.</summary>
        public double Health { get; internal set; }
        /// <summary>How brightly they are lit, by a lantern or a fire.</summary>
        public double Light { get; internal set; }
        public bool Crouched { get; internal set; }
        public bool Down { get; internal set; }
        /// <summary>Inside a sanctuary.</summary>
        public bool Safe { get; internal set; }
        /// <summary>Distance to the nearest companion on their feet, or infinity.</summary>
        public double Apart { get; internal set; }
        /// <summary>How many are in the company.</summary>
        public int Party { get; internal set; }

        /// <summary>True when a creature may go after them.</summary>
        internal bool IsOpen => !Safe && !Down;
    }

    /// <summary>How a creature's blow behaves.</summary>
    public readonly struct Blow
    {
        public readonly double Reach, Arc, Damage;
        /// <summary>Puts out a lantern.</summary>
        public readonly bool Snuffs;
        /// <summary>Goes through any guard.</summary>
        public readonly bool Unstoppable;

        internal Blow(double reach, double arc, double damage, bool snuffs = false, bool unstoppable = false) { Reach = reach; Arc = arc; Damage = damage; Snuffs = snuffs; Unstoppable = unstoppable; }
    }

    /// <summary>A camp fire that burns, and how far away it is.</summary>
    public readonly struct NearFire
    {
        public readonly double X, Z, Distance;

        internal NearFire(double x, double z, double distance) { X = x; Z = z; Distance = distance; }
    }

    /// <summary>Everything through which the behaviour of creatures touches the simulation.</summary>
    public interface ICreatureWorld
    {
        double Now { get; }
        DayPhase Phase { get; }
        /// <summary>Light outdoors.</summary>
        double Ambient { get; }
        Rng Random { get; }
        IReadOnlyList<Prey> Prey { get; }
        IReadOnlyList<NoiseMade> Noises { get; }
        IPhysics Physics { get; }
        PathFinder Paths { get; }
        /// <summary>Close to 0 on a quiet night and 1 on an ordinary one. Decided at nightfall.</summary>
        double Menace { get; }
        /// <summary>The nearest burning fire within a distance.</summary>
        NearFire? FireNear(double x, double z, double radius);
        /// <summary>True inside a ring of salt.</summary>
        bool IsWarded(double x, double z);
        bool IsSanctuary(double x, double z);
        /// <summary>Lands a blow on everyone in reach. False when somebody parried it.</summary>
        bool Strike(Beast beast, in Blow blow);
        void PlaySound(string sound, double x, double y, double z, double volume);
        void Say(Beast beast, string name, string text);
        /// <summary>Reports a serious attack, so that the next one is held back for a while.</summary>
        void ReportClimax();
        bool MayAttack { get; }
    }
}
