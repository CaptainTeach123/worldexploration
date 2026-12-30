#nullable enable
using LongNight.Rules;
using UnityEngine;

namespace LongNight.World
{
    /// <summary>Turns the time of the server into the light that the picture needs.</summary>
    internal struct SkyClock
    {
        /// <summary>0 to 1: how much of the key light belongs to the sun, and how much to the moon. Both are 0 at the moment they change places.</summary>
        public float sun, moon;
        /// <summary>0 by day and 1 at night.</summary>
        public float night;
        /// <summary>1 in the middle of dusk or dawn.</summary>
        public float dusk;
        public Quaternion sunTurn;

        /// <summary>The moon stands still. Its light comes towards the usual camera from one side, so that edges shine and shadows are long.</summary>
        public static readonly Quaternion MoonTurn = Quaternion.Euler(47, 172, 0);

        private const float Change = 0.07f;

        /// <param name="nightNow">What the server says. It decides when the length of the day was changed.</param>
        public static SkyClock At(float cycle, double dusk, double nightfall, bool nightNow)
        {
            float light = (float)DayClock.DaylightAt(cycle, dusk, nightfall);
            bool dark = DayClock.PhaseAt(cycle, dusk, nightfall) == DayPhase.Night;
            if (nightNow != dark) light = nightNow ? 0 : Mathf.Max(light, 0.4f);
            float high = Mathf.Max(0.13f, (float)DayClock.SunHeight(cycle, nightfall) * 0.82f);
            // Before sunrise the sun already waits where the day will find it.
            float course = cycle < nightfall ? cycle / (float)nightfall : 0;
            return new SkyClock
            {
                sun = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Change, 0.4f, light)),
                moon = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Change, 0, light)),
                night = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.42f, 0.02f, light)),
                dusk = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.92f, 0.5f, light)) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.0f, 0.3f, light)),
                sunTurn = Quaternion.Euler(Mathf.Asin(high) * Mathf.Rad2Deg, Mathf.Lerp(105, 236, course), 0),
            };
        }
    }
}
