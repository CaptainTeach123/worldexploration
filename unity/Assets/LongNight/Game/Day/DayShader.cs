#nullable enable
using UnityEngine;

namespace LongNight.Day
{
    /// <summary>Values for the whole scene that Shaders/NightDetail.hlsl and Shaders/SmallLife.shader read.</summary>
    public static class DayShader
    {
        /// <summary>Rime, dew, smoke from the hearths, motes in the light: each from 0 to 1.</summary>
        public static readonly int Day = Shader.PropertyToID("_LN_Day");
        /// <summary>Ground mist from 0 to 1, its height in metres, wind from 0 to 1, 1 while it is night.</summary>
        public static readonly int Mist = Shader.PropertyToID("_LN_Mist");
        /// <summary>Direction towards the sun or the moon. w is 0 while neither gives light.</summary>
        public static readonly int KeyDirection = Shader.PropertyToID("_LN_KeyDirection");
        /// <summary>Its light in lux.</summary>
        public static readonly int KeyLight = Shader.PropertyToID("_LN_KeyLight");
        /// <summary>The light of the sky from all sides, in lux.</summary>
        public static readonly int SkyLight = Shader.PropertyToID("_LN_SkyLight");
        /// <summary>One texel for each metre of the city: how brightly the windows of the house on it burn.</summary>
        public static readonly int Homes = Shader.PropertyToID("_LN_Homes");
        /// <summary>x and z of the corner of that picture, 1 / size in metres, 1 when it is there.</summary>
        public static readonly int HomesRect = Shader.PropertyToID("_LN_HomesRect");
    }
}
