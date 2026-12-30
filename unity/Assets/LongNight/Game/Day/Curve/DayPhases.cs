#nullable enable
using System;

namespace LongNight.Day
{
    /// <summary>Where each phase begins, as a share of the whole cycle. The cycle may begin anywhere: phases wrap round its end.</summary>
    public readonly struct DayPhases : IEquatable<DayPhases>
    {
        public readonly double Dawn, Day, Dusk, Night;

        public DayPhases(double dawn, double day, double dusk, double night) { Dawn = dawn; Day = day; Dusk = dusk; Night = night; }

        /// <summary>From lengths in any unit, with dawn at the start of the cycle.</summary>
        public static DayPhases FromLengths(double dawn, double day, double dusk, double night)
        {
            double all = dawn + day + dusk + night;
            return new DayPhases(0, dawn / all, (dawn + day) / all, (dawn + day + dusk) / all);
        }

        /// <summary>The time in the cycle at which a share of a phase has passed.</summary>
        public double When(string phase, double share)
        {
            double from, to;
            switch (phase)
            {
                case "dawn": from = Dawn; to = Day; break;
                case "day": from = Day; to = Dusk; break;
                case "dusk": from = Dusk; to = Night; break;
                case "night": from = Night; to = Dawn; break;
                default: throw new ArgumentException($"\"{phase}\" is not a phase of the day.", nameof(phase));
            }
            return Wrap(from + Wrap(to - from) * share);
        }

        public static double Wrap(double t) => t - Math.Floor(t);
        public bool Equals(DayPhases o) => Dawn == o.Dawn && Day == o.Day && Dusk == o.Dusk && Night == o.Night;
        public override bool Equals(object? o) => o is DayPhases p && Equals(p);
        public override int GetHashCode() => HashCode.Combine(Dawn, Day, Dusk, Night);
    }
}
