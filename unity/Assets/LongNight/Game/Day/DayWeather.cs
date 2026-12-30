#nullable enable
using UnityEngine;

namespace LongNight.Day
{
    /// <summary>What the weather does to the light. Changes over many seconds, so that no cloud arrives as a switch.</summary>
    internal struct DayWeather
    {
        /// <summary>Share of the direct light that gets through, share of the sky's, how much nearer the fog comes, steps of exposure, colour taken away, wind.</summary>
        public float direct, sky, fog, exposure, grey, wind;

        public static DayWeather Of(string weather)
        {
            switch (weather)
            {
                case "clear": return new DayWeather { direct = 1, sky = 1, fog = 1, exposure = 0, grey = 0, wind = 0.25f };
                case "mist": return new DayWeather { direct = 0.42f, sky = 0.95f, fog = 2.5f, exposure = -0.15f, grey = 6, wind = 0.08f };
                case "rain": return new DayWeather { direct = 0.2f, sky = 0.72f, fog = 1.7f, exposure = -0.35f, grey = 9, wind = 0.55f };
                case "storm": return new DayWeather { direct = 0.08f, sky = 0.52f, fog = 2.1f, exposure = -0.45f, grey = 13, wind = 1 };
                default: return new DayWeather { direct = 0.55f, sky = 0.95f, fog = 1.2f, exposure = -0.1f, grey = 4, wind = 0.35f };
            }
        }

        public void Follow(in DayWeather to, float k)
        {
            direct = Mathf.Lerp(direct, to.direct, k); sky = Mathf.Lerp(sky, to.sky, k); fog = Mathf.Lerp(fog, to.fog, k);
            exposure = Mathf.Lerp(exposure, to.exposure, k); grey = Mathf.Lerp(grey, to.grey, k); wind = Mathf.Lerp(wind, to.wind, k);
        }
    }
}
