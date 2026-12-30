#nullable enable
using LongNight.Rules;

namespace LongNight.Interface
{
    /// <summary>
    /// What a weapon is like, in one to five dots for each of four things, so that two can be held side by side. The dots
    /// come from the same numbers that the server strikes with.
    /// </summary>
    public static class Arsenal
    {
        public const int Most = 5;
        public static readonly string[] Rows = { "Weight", "Speed", "Reach", "Guard" };

        /// <param name="harm">What the edge of the piece multiplies its harm by.</param>
        public static int[] Dots(Weapon w, double harm = 1)
        {
            double weight = w.Light.Damage * harm, ticks = w.Light.Length * Simulation.TickRate, reach = w.Light.Reach, through = w.BlockThrough;
            return new[]
            {
                weight <= 13 ? 1 : weight <= 18 ? 2 : weight <= 24 ? 3 : weight <= 31 ? 4 : 5,
                ticks >= 26 ? 1 : ticks >= 21 ? 2 : ticks >= 17 ? 3 : ticks >= 14 ? 4 : 5,
                reach <= 1.8 ? 1 : reach <= 2.2 ? 2 : reach <= 2.7 ? 3 : reach <= 3.5 ? 4 : 5,
                through >= 0.8 ? 1 : through >= 0.6 ? 2 : through >= 0.48 ? 3 : through >= 0.3 ? 4 : 5,
            };
        }
    }
}
