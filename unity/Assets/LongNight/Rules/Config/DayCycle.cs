#nullable enable
namespace LongNight.Rules
{
    /// <summary>Lengths of the parts of a day, in real seconds. Read phases from <see cref="DayClock"/> rather than these.</summary>
    public readonly struct DayCycle
    {
        public readonly double Daylight, Twilight, Night;

        public DayCycle(double daylight, double twilight, double night) { Daylight = daylight; Twilight = twilight; Night = night; }

        public double Length => Daylight + Twilight + Night;

        public static readonly DayCycle Default = new DayCycle(25 * 60, 5 * 60, 15 * 60);
    }
}
