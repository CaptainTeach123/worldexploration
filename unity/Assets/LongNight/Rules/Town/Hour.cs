#nullable enable
namespace LongNight.Rules
{
    public enum DayPart { Dawn, Day, Dusk, Night }

    /// <summary>
    /// A time of day as people know it: some way through the dawn, the day, the dusk or the night. It has no length of
    /// its own, so every timetable in town follows the <see cref="DayCycle"/>, whatever that is.
    /// </summary>
    public readonly struct Hour
    {
        public readonly DayPart Part;
        /// <summary>How much of that part has passed, from 0 to 1.</summary>
        public readonly double Share;

        public Hour(DayPart part, double share) { Part = part; Share = share; }

        public static Hour Dawn(double share) => new Hour(DayPart.Dawn, share);
        public static Hour Day(double share) => new Hour(DayPart.Day, share);
        public static Hour Dusk(double share) => new Hour(DayPart.Dusk, share);
        public static Hour Night(double share) => new Hour(DayPart.Night, share);

        /// <summary>Seconds after first light.</summary>
        public double In(DayCycle c)
        {
            switch (Part)
            {
                case DayPart.Dawn: return c.Dawn * Share;
                case DayPart.Day: return c.Dawn + c.Day * Share;
                case DayPart.Dusk: return c.Daylight + c.Twilight * Share;
                default: return c.Daylight + c.Twilight + c.Night * Share;
            }
        }

        public static Hour At(DayClock clock) => At(clock.Seconds, clock.Cycle);

        /// <param name="s">Seconds after first light.</param>
        public static Hour At(double s, DayCycle c)
        {
            if (s < c.Dawn) return Dawn(s / c.Dawn);
            if (s < c.Daylight) return Day((s - c.Dawn) / c.Day);
            if (s < c.Daylight + c.Twilight) return Dusk((s - c.Daylight) / c.Twilight);
            return Night((s - c.Daylight - c.Twilight) / c.Night);
        }

        public override string ToString() => $"{Part} {Share:0.##}";
    }
}
