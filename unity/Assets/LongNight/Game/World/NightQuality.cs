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
