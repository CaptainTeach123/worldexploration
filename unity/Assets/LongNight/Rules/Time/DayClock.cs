#nullable enable
using System;

namespace LongNight.Rules
{
    public enum DayPhase { Day, Dusk, Night }

    /// <summary>
    /// The shared clock. <see cref="Time"/> runs from 0 to 1 over a cycle that begins at first light. Everything reads
    /// phases or daylight, never lengths of time, so that the cycle stays configurable.
    /// <para>The gate opens at first light, so the phase <see cref="DayPhase.Day"/> begins there. Dawn is its first part:
    /// see <see cref="IsDawn"/>.</para>
    /// </summary>
    public sealed class DayClock
    {
        public DayClock(DayCycle cycle)
        {
            Cycle = cycle;
            Sunrise = cycle.Dawn / cycle.Length;
            Dusk = cycle.Daylight / cycle.Length;
            Nightfall = (cycle.Daylight + cycle.Twilight) / cycle.Length;
        }

        public DayCycle Cycle { get; }
        public double Time { get; internal set; } = 0.06;
        public int Day { get; internal set; } = 1;
        /// <summary>When dawn ends and the sun stands clear of the hills, in 0..1.</summary>
        public double Sunrise { get; }
        /// <summary>When dusk begins, in 0..1.</summary>
        public double Dusk { get; }
        /// <summary>When night begins, in 0..1.</summary>
        public double Nightfall { get; }

        public DayPhase Phase => PhaseAt(Time, Dusk, Nightfall);
        /// <summary>Between first light and sunrise.</summary>
        public bool IsDawn => Time < Sunrise;
        /// <summary>Daylight in 0..1.</summary>
        public double Light => DaylightAt(Time, Sunrise, Dusk, Nightfall);
        /// <summary>Seconds since first light.</summary>
        public double Seconds => Time * Cycle.Length;

        internal void Advance(double dt)
        {
            Time += dt / Cycle.Length;
            while (Time >= 1) { Time -= 1; Day++; }
        }

        public static DayPhase PhaseAt(double time, double dusk, double nightfall) =>
            time < dusk ? DayPhase.Day : time < nightfall ? DayPhase.Dusk : DayPhase.Night;

        /// <summary>First light comes at the very end of the night, and grows until sunrise.</summary>
        public static double DaylightAt(double time, double sunrise, double dusk, double nightfall)
        {
            if (sunrise <= 0) return DaylightAt(time, dusk, nightfall);
            const double first = 0.35;
            double main = time < dusk ? first + (1 - first) * GameMath.SmoothStep(0, sunrise, time) : 1 - GameMath.SmoothStep(dusk, nightfall, time);
            return Math.Max(GameMath.SmoothStep(1 - sunrise * 0.6, 1, time) * first, main);
        }

        /// <summary>The same for a day without a dawn of its own, as in the browser version.</summary>
        public static double DaylightAt(double time, double dusk, double nightfall)
        {
            double w = (nightfall - dusk) * 0.5;
            double main = time < dusk ? 0.4 + 0.6 * GameMath.SmoothStep(0, w * 0.8, time) : 1 - GameMath.SmoothStep(dusk, nightfall, time);
            return Math.Max(GameMath.SmoothStep(1 - w * 0.55, 1, time) * 0.4, main);
        }

        /// <summary>Height of the sun as a sine: 1 at noon, 0 at the end of twilight and negative at night.</summary>
        public static double SunHeight(double time, double nightfall)
        {
            const double rise = 0.015;
            return time < nightfall
                ? StableMath.Sin(Math.PI * (time + rise) / (nightfall + rise))
                : -StableMath.Sin(Math.PI * (time - nightfall) / (1 - nightfall)) * 0.9;
        }
    }
}
