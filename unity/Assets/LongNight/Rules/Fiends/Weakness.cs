#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>
    /// How much a pack wants one traveller rather than another, from 0 to 1. Everything that it reads can be seen, and so
    /// can its choice: every head turns to the one whom it has chosen.
    /// </summary>
    internal static class Weakness
    {
        /// <param name="share">The share of the pack that stands behind their back.</param>
        /// <param name="isChosen">It has chosen them already, and is slow to change its mind.</param>
        public static double Of(Prey p, double share = 0, bool isChosen = false)
        {
            if (p.IsDecoy) return 1;
            double w = p.Party <= 1 ? 0.12 : 0.30 * GameMath.Clamp((p.Apart - 4) / 9);
            w += 0.20 * (1 - GameMath.Clamp(p.Health));
            if (!p.IsLit) w += 0.10;
            w += 0.08 * share;
            w += p.IsRaising ? 0.16 : p.IsBusy ? 0.10 : 0;
            if (p.Breath < 25) w += 0.10;
            if (p.IsHealer) w += 0.12;
            if (p.IsSlow) w += 0.05;
            w += 0.08 * p.Frail;
            if (p.Party > 1 && p.Apart < Turns.Beside) w -= 0.08;
            if (p.FireGap < 7) w -= 0.30;
            if (p.IsWarded) w -= 0.40;
            if (isChosen) w += 0.12;
            return GameMath.Clamp(w);
        }

        /// <summary>How little a body can bear, by its full health and what its mail turns: 0.18 for a soldier, 0.86 for a Professor.</summary>
        public static double FrailtyOf(double fullHealth, double hide) => GameMath.Clamp((130 - fullHealth / Math.Max(0.1, hide)) / 70);
    }
}
