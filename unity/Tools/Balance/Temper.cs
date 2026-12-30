namespace LongNight.Balance
{
    /// <summary>What kind of player a bot is.</summary>
    internal sealed class Temper
    {
        /// <summary>Seconds until something seen can be acted on.</summary>
        public double Reaction = 0.28;
        /// <summary>Chance of misreading a blow that they have never seen, and one that they know.</summary>
        public double FirstSlip = 0.3, Slip = 0.12;
        /// <summary>Spread of their timing, in seconds. A dodge is safe for a quarter of a second.</summary>
        public double Timing = 0.06;
        /// <summary>Knows what is true in the journal, and has brought what it asks for.</summary>
        public bool Lore = true;
        /// <summary>Breath kept back for a dodge.</summary>
        public double Reserve = 30;
        /// <summary>Goes on striking although a blow is coming.</summary>
        public double Greed = 0.05;
        /// <summary>Health below which they see to a wound. At 55 somebody with 100 leaves the first heavy blow alone, and the next may be the last.</summary>
        public double DressesBelow = 55;
        /// <summary>Health below which they give up and try to get away. Zero never does.</summary>
        public double FleeBelow;
        /// <summary>They use up bandages until this many are left, and only then run.</summary>
        public int KeepsBandages = 1;

        /// <summary>Has read, prepared and watches, and meets this beast for the first time.</summary>
        public static readonly Temper Careful = new Temper();
        /// <summary>The same player some evenings later.</summary>
        public static readonly Temper Practised = new Temper { FirstSlip = 0.08, Slip = 0.06, Greed = 0.02, Timing = 0.045 };
        /// <summary>The same two, who see to a wound after the first heavy blow.</summary>
        public static readonly Temper Mindful = new Temper { DressesBelow = 70 };
        public static readonly Temper MindfulPractised = new Temper { FirstSlip = 0.08, Slip = 0.06, Greed = 0.02, Timing = 0.045, DressesBelow = 70 };
        public static readonly Temper Careless = new Temper { Reaction = 0.4, FirstSlip = 0.5, Slip = 0.4, Lore = false, Reserve = 8, Greed = 0.45, Timing = 0.1 };
        /// <summary>Somebody clumsy who has met one beast, has been told that running is allowed, and does so when it goes badly.</summary>
        public static readonly Temper Warned = new Temper { Reaction = 0.4, FirstSlip = 0.5, Slip = 0.4, Lore = false, Reserve = 8, Greed = 0.3, Timing = 0.1, FleeBelow = 60, KeepsBandages = 99 };
        /// <summary>The same who has also bought what the advice named.</summary>
        public static readonly Temper Advised = new Temper { Reaction = 0.4, FirstSlip = 0.45, Slip = 0.35, Reserve = 15, Greed = 0.2, Timing = 0.1, FleeBelow = 60, KeepsBandages = 99 };
        /// <summary>Fights as the careful do, and runs when it goes badly.</summary>
        public static readonly Temper Wary = new Temper { FleeBelow = 60 };
    }
}
