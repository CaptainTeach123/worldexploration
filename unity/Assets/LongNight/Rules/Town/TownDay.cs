#nullable enable
namespace LongNight.Rules
{
    /// <summary>What a day is remembered for.</summary>
    public enum TownAffair { Market, Funeral, Penitents }

    /// <summary>
    /// The day that the whole town shares: when the bells ring, when something great happens, and when the street has to be empty.
    /// The server asks it for those who can be spoken to and each client for the crowd, so nobody has to send any of it.
    /// </summary>
    public static class TownDay
    {
        /// <summary>The seconds are those of the usual day of twelve minutes.</summary>
        public static readonly Hour Prime = Hour.Dawn(0.04), Mass = At(76), MassEnds = At(125), FuneralLeaves = At(120), Noon = At(200), PenitentsLeave = At(215), PenitentsPart = At(345), Packing = At(335), Curfew = Hour.Dusk(0), Empty = Hour.Night(0);

        private static Hour At(double seconds) => Hour.Day((seconds - DayCycle.Default.Dawn) / DayCycle.Default.Day);

        /// <summary>For so many seconds everybody stands still when the noon bell rings.</summary>
        public const double Stillness = 6.5;

        /// <summary>The first day has a funeral, the second a procession of penitents and the third a market, and so on.</summary>
        public static TownAffair AffairOf(int day) => (TownAffair)(((day % 3) + 3) % 3);

        public static bool IsStill(double seconds, DayCycle cycle) { double since = seconds - Noon.In(cycle); return since >= 0 && since < Stillness; }

        /// <summary>Seconds of the day without the time in which nobody moves.</summary>
        internal static double Moving(double seconds, DayCycle cycle)
        {
            double noon = Noon.In(cycle);
            return seconds < noon ? seconds : seconds < noon + Stillness ? noon : seconds - Stillness;
        }

        /// <summary>A bell that rings by the clock.</summary>
        public readonly struct Ringing
        {
            public readonly Hour From;
            public readonly int Strokes;
            public readonly double Every, Loud, Pitch;
            internal Ringing(Hour from, int strokes, double every, double loud, double pitch) { From = from; Strokes = strokes; Every = every; Loud = loud; Pitch = pitch; }
        }

        /// <summary>Curfew is not among them. The server rings it, with every stroke of the dusk, and may stop early.</summary>
        private static readonly Ringing[] Usual =
        {
            new Ringing(Prime, 2, 4, 0.55, 1.12), new Ringing(Mass, 5, 2.6, 0.6, 1.2), new Ringing(Noon, 3, 3.6, 0.9, 1),
        };
        /// <summary>One stroke every twelve seconds, for as long as the coffin is on its way.</summary>
        private static readonly Ringing Passing = new Ringing(FuneralLeaves, 11, 12, 0.5, 0.86);

        /// <summary>Whether a bell strikes in the time from one moment to the next.</summary>
        public static bool Strikes(int day, double from, double to, DayCycle cycle, out Ringing bell)
        {
            for (int i = 0; i <= Usual.Length; i++)
            {
                if (i == Usual.Length && AffairOf(day) != TownAffair.Funeral) break;
                bell = i < Usual.Length ? Usual[i] : Passing;
                double first = bell.From.In(cycle);
                for (int k = 0; k < bell.Strokes; k++) { double at = first + k * bell.Every; if (at > from && at <= to && !(i == Usual.Length && IsStill(at, cycle))) return true; }
            }
            bell = default;
            return false;
        }
    }
}
