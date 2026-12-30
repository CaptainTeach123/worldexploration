#nullable enable
using System;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace LongNight.World
{
    /// <summary>Quality levels of the game. Each has an HDRP asset of its own, made by "Long Night > Build Everything".</summary>
    public static class NightQuality
    {
        public enum Level { Low, Medium, High, RayTraced }

        /// <summary>Names of the levels in Unity's quality settings, in order.</summary>
        public static readonly string[] Names = { "Low", "Medium", "High", "Ray traced" };

        /// <summary>Sent after the level changed.</summary>
        public static event Action? Changed;

        public static Level Current => (Level)Mathf.Clamp(QualitySettings.GetQualityLevel(), 0, Names.Length - 1);

        /// <summary>
        /// Lamps of the streets that throw shadows at the same time, six pictures each. The atlas of shadows holds 64
        /// pictures at every level, and the lantern of the player, a camp fire and a second fire need 18 of them. With more
        /// than fit, HDRP would shrink all shadows together, and they would shimmer whenever one came or went.
        /// </summary>
        internal static int LampsWithShadows => Current switch { Level.Low => 3, Level.Medium => 5, _ => 7 };

        /// <summary>
        /// Points of the drawn picture along each side of one cell of fog, and slices over the 58 metres that the camera sees.
        /// At 1440p with DLSS Quality, High has 214 by 120 by 56 cells: 1.4 million. Mist is soft, and gains nothing from more.
        /// </summary>
        internal static (float Points, int Slices) FogGrain => Current switch { Level.Low => (12, 36), Level.Medium => (10, 44), _ => (8, 56) };

        /// <summary>True when the card, the driver and the running level can trace rays.</summary>
        public static bool TracesRays => Current == Level.RayTraced && SystemInfo.supportsRayTracing;

        public static void Set(Level level)
        {
            if (level == Level.RayTraced && !SystemInfo.supportsRayTracing) level = Level.High;
            if (level == Current) return;
            QualitySettings.SetQualityLevel((int)level, true);
            Changed?.Invoke();
        }

        /// <summary>Ray tracing has to be allowed by the camera as well.</summary>
        internal static void Prepare(Camera camera)
        {
            if (!camera.TryGetComponent(out HDAdditionalCameraData data)) return;
            const FrameSettingsField field = FrameSettingsField.RayTracing;
            bool on = TracesRays;
            if (on) data.customRenderingSettings = true;
            data.renderingPathCustomFrameSettingsOverrideMask.mask[(uint)field] = on;
            data.renderingPathCustomFrameSettings.SetEnabled(field, on);
        }
    }
}
