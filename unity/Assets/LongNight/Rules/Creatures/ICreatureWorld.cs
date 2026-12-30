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
        /// <summary>Holds a lit lantern.</summary>
        public bool HasLamp { get; internal set; }
        public bool Crouched { get; internal set; }
        public bool Down { get; internal set; }
        /// <summary>Inside a sanctuary.</summary>
        public bool Safe { get; internal set; }
        /// <summary>Distance to the nearest companion on their feet, or infinity.</summary>
        public double Apart { get; internal set; }
        /// <summary>How many are in the company.</summary>
        public int Party { get; internal set; }

        /// <summary>Not noticed at present, however near.</summary>
        public bool IsOverlooked { get; internal set; }
        /// <summary>Only sounds like a traveller, and is hunted before all others.</summary>
        public bool IsDecoy { get; internal set; }

        // For packs alone, and only looked up while there are any.

        /// <summary>Where they look. While they run it is where they run, and otherwise where they aim.</summary>
        public double Gaze { get; internal set; }
        public double VelocityX { get; internal set; }
        public double VelocityZ { get; internal set; }
        public double Breath { get; internal set; }
        public bool IsBusy { get; internal set; }
        public bool IsRaising { get; internal set; }
        /// <summary>Has a light of their own, or stands in that of somebody else.</summary>
        public bool IsLit { get; internal set; }
        /// <summary>Their light went out a moment ago, and not because they wanted it.</summary>
        public bool WentDark { get; internal set; }
        /// <summary>A Professor who heals, or anybody who has just healed another. The second alone is <see cref="HasHealed"/>.</summary>
        public bool IsHealer { get; internal set; }
        public bool HasHealed { get; internal set; }
        public bool IsShadow { get; internal set; }
        public bool IsSlow { get; internal set; }
        /// <summary>How little their body can bear, from 0 to 1.</summary>
        public double Frail { get; internal set; }
        /// <summary>Metres to the nearest burning fire, or infinity when there is none within ten.</summary>
        public double FireGap { get; internal set; } = double.PositiveInfinity;
        /// <summary>Inside a ring of salt.</summary>
        public bool IsWarded { get; internal set; }
        /// <summary>In the river, where only shades can follow. Not on the bridge.</summary>
        public bool IsInWater { get; internal set; }
        /// <summary>Height of their feet.</summary>
        public double Y { get; internal set; }
        /// <summary>Metres per second at which they and their nearest friend move apart.</summary>
        public double Parting { get; internal set; }
        public double StaggeredAt { get; internal set; } = -99;

        /// <summary>Whether a place lies within an angle of where they look.</summary>
        internal bool Sees(double x, double z, double angle = 1.2) => System.Math.Abs(GameMath.WrapAngle(GameMath.Heading(x - X, z - Z) - Gaze)) < angle;

        /// <summary>True when a creature may go after them.</summary>
        internal bool IsOpen => !Safe && !Down;
    }

    /// <summary>A camp fire that burns, and how far away it is.</summary>
    public readonly struct NearFire
    {
        public readonly double X, Z, Distance;

        internal NearFire(double x, double z, double distance) { X = x; Z = z; Distance = distance; }
    }

    /// <summary>A ring of salt.</summary>
    internal readonly struct Ward
    {
        public readonly int Id;
        public readonly double X, Z;

        public Ward(int id, double x, double z) { Id = id; X = x; Z = z; }
    }

    /// <summary>What everyone is told of a beast. The names are part of the protocol.</summary>
    public enum BeastDeed
    {
        /// <summary>It shows itself, and the fight begins.</summary>
        Meet,
        /// <summary>It changes its manner.</summary>
        Turn,
        /// <summary>It goes, and may come back.</summary>
        BreakOff,
        Slain,
    }

    /// <summary>Everything through which the behaviour of beasts touches the simulation.</summary>
    internal interface ICreatureWorld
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
        /// <summary>The nearest burning fire within a distance.</summary>
        NearFire? FireNear(double x, double z, double radius);
        /// <summary>The ring of salt around a point.</summary>
        Ward? WardNear(double x, double z);
        /// <summary>Uses up a ring of salt.</summary>
        void Spend(in Ward ward);
        /// <summary>Something here slows whatever hunts across it.</summary>
        bool IsMired(double x, double z);
        bool IsRiver(double x, double z);
        bool IsSanctuary(double x, double z);
        /// <summary>How far something as wide as this can go before it runs into a player, up to so many metres.</summary>
        double UntilBody(double x, double z, double yaw, double radius, double metres);
        /// <summary>Announces a blow. The world lands it by itself when its time comes.</summary>
        Telegraph Announce(IFoe foe, Move move, double x, double z, double yaw, GroundPoint[]? points);
        /// <summary>Takes back every blow of theirs that has not landed yet.</summary>
        void Hush(IFoe foe);
        /// <summary>A beast has lost its last health.</summary>
        void Fell(Beast beast);
        void Report(Beast beast, BeastDeed deed);
        void PlaySound(string sound, double x, double y, double z, double volume, double pitch = 1);
        void PlaySound(in SoundCue cue, double x, double y, double z, double pitch = 1);
        void Say(Beast beast, string name, string text);
    }
}
