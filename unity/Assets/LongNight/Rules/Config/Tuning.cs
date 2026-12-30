#nullable enable
namespace LongNight.Rules
{
    /// <summary>How the simulation runs.</summary>
    public static class Simulation
    {
        /// <summary>Ticks per second. Prediction on the client uses the same step.</summary>
        public const int TickRate = 30;
        public const double Step = 1.0 / TickRate;
        /// <summary>A snapshot is sent every so many ticks.</summary>
        public const int SnapshotEvery = 2;
        /// <summary>Other people and creatures are drawn this far in the past.</summary>
        public const int InterpolationDelayMs = 140;
        /// <summary>Most commands used in one tick, so that a burst cannot become extra speed.</summary>
        public const int MaxInputsPerTick = 3;
        public const int InputBudgetMax = 12;
        public const double InterestRadius = 160;
        public const int MaxPlayers = 4;
    }

    /// <summary>Speeds in metres per second.</summary>
    public static class Moving
    {
        public const double Walk = 1.7;
        /// <summary>Normal travel. The length of the road is checked against this.</summary>
        public const double Travel = 3.4;
        public const double Sprint = 5.7;
        public const double Crouch = 1.3;
        public const double Block = 1.5;
        public const double Dodge = 8.2;
        public const double DodgeTime = 0.42;
        /// <summary>No blow lands between these times in a dodge.</summary>
        public const double DodgeSafeFrom = 0.05, DodgeSafeUntil = 0.28;
        public const double Acceleration = 14;
        public const double Gravity = 18;
        public const double Jump = 5.2;
        public const double Radius = 0.34;
        public const double Height = 1.78;
    }

    public static class Stamina
    {
        public const double Max = 100;
        public const double Regen = 24;
        public const double RegenDelay = 0.7;
        /// <summary>Running costs little, so that travel stays an adventure rather than a chore.</summary>
        public const double Sprint = 9;
        public const double Dodge = 22;
        public const double Jump = 10;
        public const double BlockHit = 24;
    }

    public static class Hunger
    {
        public const double Max = 100;
        /// <summary>Lost per second. A full belly takes a little longer than one day and night to empty.</summary>
        public const double Drain = 100.0 / (52 * 60);
        /// <summary>Running empties it faster.</summary>
        public const double Sprint = 1.6;
        public const double Farmer = 0.75;
        /// <summary>Below this, breath returns slowly and rest does not heal.</summary>
        public const double Weak = 20;
        public const double WeakRegen = 0.55;
        /// <summary>Health lost per second at zero, and where that stops. Hunger wears people down but never kills.</summary>
        public const double Starve = 0.12, StarveFloor = 25;
        public const double CookTime = 4;
    }

    public static class Survival
    {
        public const double LanternOilMax = 100;
        /// <summary>Oil per second. A full lantern lasts a little less than one night.</summary>
        public const double LanternBurn = 100.0 / (13 * 60);
        /// <summary>A full pack of wood lasts from dusk to dawn in dry weather, and not in rain.</summary>
        public const double FireFuelPerWood = 112;
        public const double FireFuelMax = 560;
        public const int FireStartWood = 3;
        public const double WardRadius = 5.5;
        public const double WardDuration = 420;
        public const double BleedOut = 60;
        public const double ReviveTime = 3.5;
    }
}
