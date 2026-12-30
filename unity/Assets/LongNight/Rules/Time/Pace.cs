#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>
    /// Every length of time that belongs to the day rather than to a fight, worked out from the day itself. Change
    /// the <see cref="DayCycle"/> and these follow. What belongs to a fight, such as a dodge, a warning or silver on
    /// an edge, does not depend on the length of a day and is not here. All values are in seconds unless they say otherwise.
    /// </summary>
    public sealed class Pace
    {
        private readonly double _wholeDay;

        private Pace(double wholeDay) => _wholeDay = wholeDay;

        /// <summary>A full lantern lasts one night and a little more.</summary>
        public double LanternLasts { get; private set; }
        /// <summary>A camp of <see cref="Survival.FireMostWood"/> pieces of wood lasts one night in dry weather.</summary>
        public double FirePerWood { get; private set; }
        /// <summary>A full belly lasts two days.</summary>
        public double BellyLasts { get; private set; }
        /// <summary>Whoever starves goes from full health to the least that hunger leaves in one day.</summary>
        public double StarvingLasts { get; private set; }
        /// <summary>A ring of salt holds for half a night: long enough for a beast to give up, too short to sleep in.</summary>
        public double WardLasts { get; private set; }
        /// <summary>A tripwire set at dusk still hangs at dawn.</summary>
        public double TripwireLasts { get; private set; }
        /// <summary>What a beast has left beside the road stays for one night.</summary>
        public double SignLasts { get; private set; }
        // --- Hunts. The odds of one are in Hunting. ---

        /// <summary>From dusk until the first sign, at least and at most. The beast itself then comes in the first third of the night.</summary>
        public double HuntWaitLeast { get; private set; }
        public double HuntWaitMost { get; private set; }
        /// <summary>From the first sign to the beast, at least and at most: a sixth of a night and up.</summary>
        public double OmensLeast { get; private set; }
        public double OmensMost { get; private set; }
        /// <summary>What minds a fire stays away from one for so long, and then comes to the edge of its light.</summary>
        public double FireHolds { get; private set; }
        /// <summary>From breaking off until it comes back.</summary>
        public double BackLeast { get; private set; }
        public double BackMost { get; private set; }
        /// <summary>No sign is given with less than this left until dawn, and nothing comes back with less than the second.</summary>
        public double HuntNeeds { get; private set; }
        public double ReturnNeeds { get; private set; }

        // --- The land and the town ---

        /// <summary>What was gathered has grown back at the same hour of the next day.</summary>
        public double GrowsBackAfter { get; private set; }
        /// <summary>Weather lasts at least and at most this long, so that it changes about five times a day.</summary>
        public double WeatherLeast { get; private set; }
        public double WeatherMost { get; private set; }
        /// <summary>The first change of a new world.</summary>
        public double WeatherFirst { get; private set; }
        /// <summary>How quickly the ground takes on water and gives it back, as a share for each second.</summary>
        public double SoakRate { get; private set; }
        public double DryRate { get; private set; }
        /// <summary>From one stroke of the bell to the next, so that about seven fall in a dusk.</summary>
        public double BellEvery { get; private set; }
        /// <summary>
        /// Coin that a trader earns back each morning. Days have become shorter and the purse has not, so it fills over
        /// three of them: waiting beside a shop pays no better than it did.
        /// </summary>
        public int PursePerDay { get; private set; }
        /// <summary>For how many days a trader remembers an insult. Agreed terms are for one day.</summary>
        public int SourDays { get; private set; }

        public double LanternBurn => Survival.LanternOilMax / LanternLasts;
        public double FireFuelMax => FirePerWood * Survival.FireMostWood;
        public double HungerDrain => Hunger.Max / BellyLasts;
        public double StarveRate => (100 - Hunger.StarveFloor) / StarvingLasts;

        /// <summary>Seconds for which a meal holds hunger off. See <see cref="Food.Days"/>.</summary>
        public double SatedFor(Food food) => food.Days * _wholeDay;

        /// <summary>No meal lasts longer. A save from a world with longer days may claim more.</summary>
        internal double LongestMeal => 2 * _wholeDay;

        public static Pace Of(DayCycle c) => new Pace(c.Length)
        {
            LanternLasts = c.Night * 1.2,
            FirePerWood = c.Night / Survival.FireMostWood,
            BellyLasts = c.Length * 2,
            StarvingLasts = c.Length,
            WardLasts = c.Night / 2,
            TripwireLasts = c.Twilight + c.Night,
            SignLasts = c.Night,
            HuntWaitLeast = c.Twilight * 0.1, HuntWaitMost = c.Twilight * 0.1 + c.Night / 4,
            OmensLeast = c.Night / 6, OmensMost = c.Night * 0.28,
            FireHolds = c.Night * 0.12,
            BackLeast = c.Night / 10, BackMost = c.Night / 5,
            HuntNeeds = c.Night * 0.4, ReturnNeeds = c.Night * 0.3,
            GrowsBackAfter = c.Length,
            WeatherLeast = c.Length * 0.12, WeatherMost = c.Length * 0.25, WeatherFirst = c.Length * 0.15,
            SoakRate = 36 / c.Length, DryRate = 9 / c.Length,
            // A great bell needs a few seconds to ring out, however short the dusk.
            BellEvery = GameMath.Clamp(c.Twilight / 7, 6, 14),
            PursePerDay = (Prices.DailyPurse + 2) / 3,
            SourDays = 2,
        };

        /// <summary>The pace of the game as it is played.</summary>
        public static readonly Pace Default = Of(DayCycle.Default);

        /// <summary>
        /// The fixed numbers of the browser version, which were made for a day of 45 minutes. Only its recordings use
        /// them. They are kept here, beside the relations that replaced them, so that one can be read against the other.
        /// </summary>
        internal static readonly Pace Browser = new Pace(8 * 60)
        {
            LanternLasts = 13 * 60, FirePerWood = 112, BellyLasts = 52 * 60, StarvingLasts = 75 / 0.12, WardLasts = 420, TripwireLasts = 900, SignLasts = 900, GrowsBackAfter = 1200,
            WeatherLeast = 150, WeatherMost = 420, WeatherFirst = 240, SoakRate = 0.03, DryRate = 0.006, BellEvery = 14, PursePerDay = Prices.DailyPurse, SourDays = 1,
        };
    }
}
