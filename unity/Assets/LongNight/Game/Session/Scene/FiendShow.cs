#nullable enable
using System;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>What is to be seen of a demon beyond its pose: its eyes, when it is gone, and which of its deaths it dies.</summary>
    public static class FiendShow
    {
        /// <summary>Seconds after it began to go out at which nothing is left of a shade. The server gives the same.</summary>
        public const double GoneAfter = 0.14;
        /// <summary>For how long all eyes go out together, once, at the beginning of the silence before a rush.</summary>
        public const double AllShut = 0.3;
        private const double Blink = 0.15;

        /// <summary>
        /// Whether its eyes shine at a moment. Each pair goes out for an instant now and then, and never two at the same
        /// time as far as the eye can tell, except once.
        /// </summary>
        /// <param name="sinceHush">See <see cref="PackSense.SinceHush"/>.</param>
        public static bool EyesShine(int id, double now, double sinceHush)
        {
            if (sinceHush < AllShut) return false;
            double every = 3.1 + (id * 7 % 11) * 0.37, at = (now + id * 0.731) % every;
            return at >= Blink;
        }

        public static bool IsBodySeen(string act, double time) => act != "out" || time < GoneAfter;

        /// <summary>So many ways each has to die.</summary>
        public static int DeathsOf(FiendKind kind) => kind == FiendKind.Reeve ? 2 : 4;

        /// <summary>
        /// By what killed it, and never the same as the last of its kind.
        /// </summary>
        /// <param name="last">The number of the last one, or 0.</param>
        /// <param name="speed">How fast it was going.</param>
        /// <returns>The act, whose last figure is its number.</returns>
        public static string DeathOf(FiendKind kind, bool isHeavy, double speed, int last, int chance, out int number)
        {
            int n = DeathsOf(kind);
            if (kind == FiendKind.Ribling) number = isHeavy ? chance % 2 == 0 ? 2 : 4 : speed > 2.5 ? 1 : chance % 3 == 0 ? 1 : chance % 3 == 1 ? 3 : 4;
            else number = 1 + (chance & 0x7fffffff) % n;
            if (number == last) number = last % n + 1;
            return "dead_" + number;
        }
    }
}
