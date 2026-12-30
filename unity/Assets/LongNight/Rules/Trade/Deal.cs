#nullable enable
namespace LongNight.Rules
{
    /// <summary>Terms agreed with one trader for one day.</summary>
    public sealed class Deal
    {
        public Deal(int day, int won = 0, bool done = false, bool sour = false) { Day = day; Won = won; Done = done; Sour = sour; }

        public int Day { get; }
        /// <summary>Rounds won, from 0 to 3.</summary>
        public int Won { get; private set; }
        /// <summary>No more talking today.</summary>
        public bool Done { get; private set; }
        /// <summary>They took offence.</summary>
        public bool Sour { get; private set; }

        /// <summary>Taken off prices, and added to what is paid. Negative after an insult.</summary>
        internal double Terms => Sour ? -Haggling.SourPenalty : Won * Haggling.Step;

        internal void Win()
        {
            Won++;
            Done = Won >= Haggling.Rounds;
        }

        internal void Offend() { Done = Sour = true; Won = 0; }

        internal Deal Copy() => new Deal(Day, Won, Done, Sour);
    }

    /// <summary>Haggling is push-your-luck, once a day with each trader.</summary>
    public static class Haggling
    {
        private static readonly double[] Odds = { 0.85, 0.65, 0.42 };

        public static int Rounds => Odds.Length;
        /// <summary>Gained both ways for each round won.</summary>
        public const double Step = 0.05;
        /// <summary>Added to prices after an insult, for as many days as <see cref="Pace.SourDays"/> says.</summary>
        public const double SourPenalty = 0.15;

        /// <summary>Chance that the next push succeeds, after so many were won.</summary>
        public static double ChanceAfter(int won) => Odds[won];
    }
}
