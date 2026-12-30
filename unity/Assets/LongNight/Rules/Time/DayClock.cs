#nullable enable
using System;

namespace LongNight.Rules
{
    public enum DayPhase { Day, Dusk, Night }

    /// <summary>
    /// The shared clock. <see cref="Time"/> runs from 0 to 1 over a cycle that begins at sunrise. Everything reads
    /// phases or daylight, never lengths of time, so that the cycle stays configurable.
    /// </summary>
    public sealed class DayClock
    {
        public DayClock(DayCycle cycle)
        {
            Cycle = cycle;
            Dusk = cycle.Daylight / cycle.Length;
            Nightfall = (cycle.Daylight + cycle.Twilight) / cycle.Length;
        }

        public DayCycle Cycle { get; }
        public double Time { get; internal set; } = 0.06;
        public int Day { get; internal set; } = 1;
        /// <summary>When dusk begins, in 0..1.</summary>
        public double Dusk { get; }
        /// <summary>When night begins, in 0..1.</summary>
        public double Nightfall { get; }

        public DayPhase Phase => PhaseAt(Time, Dusk, Nightfall);
        /// <summary>Daylight in 0..1.</summary>
        public double Light => DaylightAt(Time, Dusk, Nightfall);

        internal void Advance(double dt)
        {
            Time += dt / Cycle.Length;
            while (Time >= 1) { Time -= 1; Day++; }
        }

        public static DayPhase PhaseAt(double time, double dusk, double nightfall) =>
            time < dusk ? DayPhase.Day : time < nightfall ? DayPhase.Dusk : DayPhase.Night;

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
