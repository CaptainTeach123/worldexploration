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
        /// <summary>Health of somebody who was helped up.</summary>
        public const double RaisedHealth = 35;
    }

    /// <summary>Encounters with the named beasts.</summary>
    public static class Hunting
    {
        /// <summary>Nothing wakes nearer than this to anybody, and nothing much further than the second.</summary>
        public const double Clear = 55, Far = 78;
        /// <summary>Chance of a hunt on a night on the road after a night with one, after a silent one, and after two silent ones.</summary>
        internal static readonly double[] Odds = { 0.38, 0.62, 0.92 };
        /// <summary>Seconds from the first sign to the beast itself, at least and at most.</summary>
        public const double OmensLeast = 70, OmensMost = 130;
        public const int OmenCount = 4;
        /// <summary>Seconds before a beast that broke off comes back, and how often it does so in one night.</summary>
        public const double BackLeast = 45, BackMost = 90;
        public const int Returns = 2;
        /// <summary>Health for each hunter beyond the first, as a share of what one faces. Its blows never grow.</summary>
        public const double PerHunter = 1.0;
        /// <summary>Share of its health that a beast wins back by the next night, and each time it breaks off. This is the price of running.</summary>
        public const double Mends = 0.4, Breath = 0.12;
        /// <summary>Whoever stood within this many metres for this share of the fight has taken part in it.</summary>
        public const double Near = 45, Share = 0.4;
        /// <summary>Health at which a beast changes its manner, once and again, and how long the change takes.</summary>
        public const double SecondManner = 0.6, LastManner = 0.25, TurnTime = 2.8;
        /// <summary>Further away than this for a few seconds, and it has lost you.</summary>
        public const double LoseAt = 52, LoseAfter = 5;
        /// <summary>Something that will not cross a fire or a ring of salt waits this long before it goes home.</summary>
        public const double Patience = 75;
        /// <summary>Seconds for which somebody who dropped out of a fight is still in it.</summary>
        public const double Ghost = 30;

        public static double HealthFor(int hunters) => 1 + PerHunter * (GameMath.Clamp(hunters, 1, Simulation.MaxPlayers) - 1);
        public static int MannerAt(double health) => health <= LastManner ? 2 : health <= SecondManner ? 1 : 0;
    }

    /// <summary>The end of a character, and the arrival of the next.</summary>
    public static class Dying
    {
        /// <summary>Seconds of dying when nobody is left who could help. With a companion on their feet it is <see cref="Survival.BleedOut"/>.</summary>
        public const double Alone = 5;
        /// <summary>A newcomer joins a company on the road this many metres behind the last of them.</summary>
        public const double ArriveFrom = 60, ArriveTo = 120;
        /// <summary>Older graves sink into the ground when there are more than this.</summary>
        public const int MostGraves = 40;
    }
}
