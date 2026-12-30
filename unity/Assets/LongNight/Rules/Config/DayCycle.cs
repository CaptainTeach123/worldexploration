#nullable enable
namespace LongNight.Rules
{
    /// <summary>
    /// Lengths of the four parts of a day, in real seconds. A cycle begins at first light. Read phases from
    /// <see cref="DayClock"/> and lengths of time from <see cref="Pace"/> rather than these.
    /// </summary>
    public readonly struct DayCycle
    {
        /// <summary>From first light to dusk. Dawn is the first part of it: the gate opens at first light.</summary>
        public readonly double Daylight;
        public readonly double Twilight, Night;
        /// <summary>From first light until the sun stands clear of the hills.</summary>
        public readonly double Dawn;

        /// <summary>A day whose dawn is counted in its daylight, as in the browser version.</summary>
        public DayCycle(double daylight, double twilight, double night) : this(0, daylight, twilight, night) { }

        public DayCycle(double dawn, double day, double dusk, double night) { Dawn = dawn; Daylight = dawn + day; Twilight = dusk; Night = night; }

        /// <summary>From sunrise to dusk, without the dawn.</summary>
        public double Day => Daylight - Dawn;
        public double Length => Daylight + Twilight + Night;

        /// <summary>Twelve minutes: dawn 0:45, day 5:15, dusk 1:15 and night 4:45.</summary>
        public static readonly DayCycle Default = new DayCycle(45, 5 * 60 + 15, 75, 4 * 60 + 45);
    }
}
