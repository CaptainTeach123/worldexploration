#nullable enable
using UnityEngine;

namespace LongNight.World
{
    /// <summary>
    /// The light and the air of one moment. Lux and nits are chosen for the exposures below, not for a real night:
    /// a lamp should carry its street, and the moon should draw every edge.
    /// </summary>
    internal struct SkyLook
    {
        public Color key, skyTop, skyMiddle, skyBottom, fog;
        /// <summary>Lux of the key light, and nits by which the colours of the sky are multiplied.</summary>
        public float lux, sky;
        /// <summary>EV100 of the camera.</summary>
        public float exposure;
        /// <summary>Metres after which about a third of the light is left, at the ground.</summary>
        public float clearness;
        /// <summary>Strength of the sheets of mist near the ground, from 0 to 1.</summary>
        public float sheets;
        public float contrast, saturation;
        public Color filter;

        public static readonly SkyLook Night = new SkyLook
        {
            key = new Color(0.66f, 0.79f, 1f), lux = 5.4f, exposure = 2f,
            skyTop = new Color(0.10f, 0.16f, 0.30f), skyMiddle = new Color(0.16f, 0.24f, 0.40f), skyBottom = new Color(0.03f, 0.04f, 0.07f), sky = 1.1f,
            fog = new Color(0.62f, 0.74f, 0.95f), clearness = 95, sheets = 0.55f, contrast = 16, saturation = -14, filter = new Color(0.93f, 0.97f, 1f),
        };

        public static readonly SkyLook Dusk = new SkyLook
        {
            key = new Color(1f, 0.55f, 0.30f), lux = 13, exposure = 3.4f,
            skyTop = new Color(0.26f, 0.27f, 0.46f), skyMiddle = new Color(0.62f, 0.40f, 0.46f), skyBottom = new Color(0.10f, 0.08f, 0.10f), sky = 2.6f,
            fog = new Color(0.86f, 0.72f, 0.80f), clearness = 80, sheets = 0.45f, contrast = 12, saturation = -8, filter = new Color(1f, 0.97f, 0.97f),
        };

        public static readonly SkyLook Day = new SkyLook
        {
            key = new Color(1f, 0.93f, 0.84f), lux = 34, exposure = 5f,
            skyTop = new Color(0.52f, 0.60f, 0.72f), skyMiddle = new Color(0.72f, 0.75f, 0.78f), skyBottom = new Color(0.20f, 0.20f, 0.19f), sky = 9,
            fog = new Color(0.86f, 0.89f, 0.93f), clearness = 170, sheets = 0.12f, contrast = 8, saturation = -20, filter = new Color(0.97f, 0.99f, 1f),
        };

        public static SkyLook Mix(in SkyLook a, in SkyLook b, float t) => new SkyLook
        {
            key = Color.Lerp(a.key, b.key, t), skyTop = Color.Lerp(a.skyTop, b.skyTop, t), skyMiddle = Color.Lerp(a.skyMiddle, b.skyMiddle, t), skyBottom = Color.Lerp(a.skyBottom, b.skyBottom, t), fog = Color.Lerp(a.fog, b.fog, t),
            lux = Mathf.Lerp(a.lux, b.lux, t), sky = Mathf.Lerp(a.sky, b.sky, t), exposure = Mathf.Lerp(a.exposure, b.exposure, t),
            clearness = Mathf.Lerp(a.clearness, b.clearness, t), sheets = Mathf.Lerp(a.sheets, b.sheets, t),
            contrast = Mathf.Lerp(a.contrast, b.contrast, t), saturation = Mathf.Lerp(a.saturation, b.saturation, t), filter = Color.Lerp(a.filter, b.filter, t),
        };
    }
}
