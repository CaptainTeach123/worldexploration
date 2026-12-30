#nullable enable
namespace LongNight.Rules
{
    public enum AnimalKind { Crow, Rat, Deer, Moth, Frog, Bat, Pigeon, Dog, Cat, Hen }

    public enum AnimalAct
    {
        /// <summary>On the ground, or on a wall: looking about, pecking, grazing or breathing.</summary>
        Rest, Feed, Walk, Run, Hop, Fly,
        /// <summary>Head up, before it decides whether to flee.</summary>
        Alert,
    }

    /// <summary>One small life near the player, as it should be drawn at this moment. In the space of the rules.</summary>
    public struct Animal
    {
        /// <summary>Stays the same for as long as it lives. A place in the list may go to another animal later.</summary>
        public int Id;
        public AnimalKind Kind;
        public AnimalAct Act;
        /// <summary>Seconds since the act began.</summary>
        public double ActTime;
        public double X, Y, Z, Yaw;
        public double Speed;
        /// <summary>Its size, as a share of the usual one. It grows from zero for what is too small to come from anywhere, such as a moth.</summary>
        public double Size;
        /// <summary>False while it is under something, or under water.</summary>
        public bool IsVisible;

        internal int Group;
        internal double HomeX, HomeZ, HomeY, GoalX, GoalZ, Timer, Phase;
        internal bool IsLeaving;
        /// <summary>For a dog: the seconds for which it still follows the player, and whether it has done so already.</summary>
        internal double Follows;
        internal bool HasFollowed;
    }

    /// <summary>A sound that an animal made just now.</summary>
    public readonly struct AnimalCall
    {
        public readonly AnimalKind Kind;
        public readonly double X, Y, Z;
        internal AnimalCall(AnimalKind kind, double x, double y, double z) { Kind = kind; X = x; Y = y; Z = z; }
    }

    /// <summary>Everything that animals go by. Fill it once a frame. Nothing here is a secret of the server.</summary>
    public struct WildFacts
    {
        /// <summary>Where the camera looks, which is where the player is.</summary>
        public double X, Z;
        /// <summary>Speed of the player, and whether they keep low.</summary>
        public double Speed;
        public bool Crouched, Lantern;
        public double Seconds;
        public int Day;
        public DayCycle Cycle;
        public Weather Weather;
        /// <summary>From <see cref="WorldState.Hush"/>: how quiet everything has fallen because something is coming.</summary>
        public double Hush;
        /// <summary>A blow, a shout or a bell within the last moment.</summary>
        public bool Alarm;
        /// <summary>Which street lamps burn, or null when that is not known.</summary>
        public TownState? Town;
    }
}
