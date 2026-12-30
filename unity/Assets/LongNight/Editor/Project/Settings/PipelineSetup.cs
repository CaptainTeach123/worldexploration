#nullable enable
using System.Collections.Generic;
using System.IO;
using LongNight.Editor.Build;
using LongNight.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace LongNight.Editor.Project
{
    /// <summary>
    /// The HDRP assets, one for each quality level. "High" is meant for an RTX 3080 at 1440p with DLSS. "Ray traced"
    /// adds traced reflections and bounced light for those who prefer them to frames.
    /// </summary>
    public static class PipelineSetup
    {
        private const string Folder = "Assets/LongNight/Built/Settings";

        [BuildStep(10, "HDRP and quality levels", Version = 6)]
        public static void Run()
        {
            KeepTheWizardAway();
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            var assets = new HDRenderPipelineAsset[NightQuality.Names.Length];
            for (int i = 0; i < assets.Length; i++) assets[i] = Make((NightQuality.Level)i);
            GraphicsSettings.defaultRenderPipeline = assets[(int)NightQuality.Level.High];
            MakeLevels(assets);
            AssetDatabase.SaveAssets();
            if (!SystemInfo.supportsRayTracing) Debug.Log("[Long Night] This graphics card or its driver does not offer ray tracing, or the editor runs on Direct3D 11. The level \"Ray traced\" will look like \"High\".");
        }

        /// <summary>HDRP greets every new project with a window that offers to repair it. Here it would only undo what this step does.</summary>
        private static void KeepTheWizardAway()
        {
            System.Type? settings = System.Type.GetType("UnityEditor.Rendering.HighDefinition.HDUserSettings, Unity.RenderPipelines.HighDefinition.Editor");
            const System.Reflection.BindingFlags any = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            try
            {
                settings?.GetProperty("wizardIsStartPopup", any)?.SetValue(null, false);
                settings?.GetProperty("wizardPopupAlreadyShownOnce", any)?.SetValue(null, true);
            }
            catch (System.Exception e) { Debug.Log($"[Long Night] The HDRP Wizard may open by itself. Close it, nothing in it needs to be pressed. ({e.Message})"); }
        }

        private static HDRenderPipelineAsset Make(NightQuality.Level level)
        {
            string path = $"{Folder}/{NightQuality.Names[(int)level]}.asset";
            HDRenderPipelineAsset asset = AssetDatabase.LoadAssetAtPath<HDRenderPipelineAsset>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<HDRenderPipelineAsset>();
                AssetDatabase.CreateAsset(asset, path);
            }
            RenderPipelineSettings s = asset.currentPlatformRenderPipelineSettings;
            bool low = level == NightQuality.Level.Low, high = level >= NightQuality.Level.High, traced = level == NightQuality.Level.RayTraced;

            s.supportedLitShaderMode = RenderPipelineSettings.SupportedLitShaderMode.DeferredOnly;
            s.colorBufferFormat = RenderPipelineSettings.ColorBufferFormat.R11G11B10;
            // The shadows of plants stand on a layer that only sun and moon ask for. See Game/World/PlantField.cs.
            s.supportLightLayers = true;
            s.supportSSR = !low;
            s.supportSSAO = true;
            s.supportSSGI = traced;
            s.supportVolumetrics = true;
            s.supportVolumetricClouds = false;
            s.supportSubsurfaceScattering = true;
            s.supportDecals = true;
            // Bodies refuse every mark on the ground, also those that glow. See DrawLayers.
            s.supportDecalLayers = true;
            s.supportMotionVectors = true;
            s.supportWater = false;
            s.supportDistortion = true;
            s.supportShadowMask = false;
            s.supportRayTracing = traced;
            s.supportedRayTracingMode = RenderPipelineSettings.SupportedRayTracingMode.Both;
            s.lightProbeSystem = RenderPipelineSettings.LightProbeSystem.LegacyLightProbes;

            s.decalSettings.drawDistance = 90;
            // Without this, a decal may not make the ground wet.
            s.decalSettings.perChannelMask = true;

            // Seven lamps, the lantern and two fires have six faces each: 60 of the 64 squares of level 1. See NightQuality.LampsWithShadows. The sun and moon use two cascades over 75 m.
            s.hdShadowInitParams.maxShadowRequests = 96;
            s.hdShadowInitParams.punctualLightShadowAtlas.shadowAtlasResolution = high ? 4096 : 2048;
            s.hdShadowInitParams.areaLightShadowAtlas.shadowAtlasResolution = 512;
            // What stands still under the street lamps is kept here: seven lamps with six faces of 512 texels fill 42 of 64 squares.
            s.hdShadowInitParams.cachedPunctualLightShadowAtlas = high ? 4096 : 2048;
            s.hdShadowInitParams.cachedAreaLightShadowAtlas = 512;
            s.hdShadowInitParams.maxDirectionalShadowMapResolution = 4096;
            s.hdShadowInitParams.shadowResolutionDirectional = new IntScalableSetting(new[] { 1024, 2048, 2048, low ? 1024 : high ? 4096 : 2048 }, ScalableSettingSchemaId.With4Levels);
            s.hdShadowInitParams.shadowResolutionPunctual = new IntScalableSetting(new[] { 256, high ? 512 : 256, 1024, 2048 }, ScalableSettingSchemaId.With4Levels);
            s.hdShadowInitParams.directionalShadowFilteringQuality = low ? HDShadowFilteringQuality.Low : high ? HDShadowFilteringQuality.High : HDShadowFilteringQuality.Medium;
            s.hdShadowInitParams.punctualShadowFilteringQuality = low ? HDShadowFilteringQuality.Low : HDShadowFilteringQuality.Medium;

            s.lightLoopSettings.maxLocalVolumetricFogOnScreen = 64;
            s.lightLoopSettings.maxLocalVolumetricFogSize = LocalVolumetricFogResolution.Resolution64;
            s.lightLoopSettings.skyReflectionSize = SkyResolution.SkyResolution128;

            // The camera reads the first of the three, whatever the level is called.
            float detail = low ? 0.8f : 1;
            s.lodBias = new FloatScalableSetting(new[] { detail, detail, detail }, ScalableSettingSchemaId.With3Levels);

            // Buildings, props and trees are thousands of objects with few materials, which is what the drawer is for.
            s.gpuResidentDrawerSettings.mode = GPUResidentDrawerMode.InstancedDrawing;
            s.gpuResidentDrawerSettings.enableOcclusionCullingInCameras = true;
            s.gpuResidentDrawerSettings.useDepthPrepassForOccluders = true;

            ref GlobalDynamicResolutionSettings d = ref s.dynamicResolutionSettings;
            d.enabled = true;
            d.dynResType = DynamicResolutionType.Hardware;
            // DLSS where the card has it, otherwise the upscalers that run on anything.
            d.advancedUpscalersByPriority = new List<AdvancedUpscalers> { AdvancedUpscalers.DLSS, AdvancedUpscalers.STP };
            d.advancedUpscalerNames = new List<string> { AdvancedUpscalers.DLSS.ToString(), AdvancedUpscalers.STP.ToString() };
            d.DLSSUseOptimalSettings = true;
            d.DLSSPerfQualitySetting = (uint)(low ? 0 : 2);
            d.DLSSInjectionPoint = DynamicResolutionHandler.UpsamplerScheduleType.BeforePost;
            d.upsampleFilter = DynamicResUpscaleFilter.TAAU;
            d.useMipBias = true;
            // A forced resolution would overrule the one that DLSS asks for, and "Fastest" would be no faster than "Best quality".
            d.forceResolution = false;
            d.maxPercentage = low ? 50 : 67;
            d.minPercentage = 50;

            asset.currentPlatformRenderPipelineSettings = s;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static void MakeLevels(HDRenderPipelineAsset[] assets)
        {
            SerializedObject? quality = ProjectFile.Open("QualitySettings");
            if (quality == null) { Debug.LogError("[Long Night] The quality levels could not be made. In Edit > Project Settings > Quality, make the levels " + string.Join(", ", NightQuality.Names) + " and give each the asset of the same name from " + Folder + "."); return; }
            SerializedProperty levels = quality.FindProperty("m_QualitySettings");
            levels.arraySize = assets.Length;
            for (int i = 0; i < assets.Length; i++)
            {
                SerializedProperty level = levels.GetArrayElementAtIndex(i);
                Set(level, "name", p => p.stringValue = NightQuality.Names[i]);
                Set(level, "customRenderPipeline", p => p.objectReferenceValue = assets[i]);
                Set(level, "vSyncCount", p => p.intValue = 0);
                Set(level, "anisotropicTextures", p => p.intValue = 2);
                Set(level, "lodBias", p => p.floatValue = 1);
                Set(level, "maximumLODLevel", p => p.intValue = 0);
                // The name of this one has changed over the years.
                Set(level, "textureQuality", p => p.intValue = i == 0 ? 1 : 0);
                Set(level, "globalTextureMipmapLimit", p => p.intValue = i == 0 ? 1 : 0);
                Set(level, "skinWeights", p => p.intValue = 4);
                Set(level, "enableLODCrossFade", p => p.boolValue = true);
                Set(level, "softParticles", p => p.boolValue = true);
                Set(level, "asyncUploadTimeSlice", p => p.intValue = 4);
                Set(level, "asyncUploadBufferSize", p => p.intValue = 64);
            }
            Set(quality, "m_CurrentQuality", p => p.intValue = (int)NightQuality.Level.High);
            // A new project has six levels and starts a finished game on the last of them. With four, that would point nowhere.
            Set(quality, "m_PerPlatformDefaultQuality", p =>
            {
                for (int i = 0; p.isArray && i < p.arraySize; i++) Set(p.GetArrayElementAtIndex(i), "second", level => level.intValue = (int)NightQuality.Level.High);
            });
            quality.ApplyModifiedPropertiesWithoutUndo();
            QualitySettings.SetQualityLevel((int)NightQuality.Level.High, true);
        }

        private static void Set(SerializedProperty parent, string name, System.Action<SerializedProperty> set)
        {
            SerializedProperty? p = parent.FindPropertyRelative(name);
            if (p != null) set(p);
            else if (name == "customRenderPipeline") Debug.LogError($"[Long Night] The quality levels could not be connected with their HDRP assets. In Edit > Project Settings > Quality, choose the asset of the same name from {Folder} for each level.");
        }

        private static void Set(SerializedObject parent, string name, System.Action<SerializedProperty> set)
        {
            SerializedProperty? p = parent.FindProperty(name);
            if (p != null) set(p);
        }
    }
}
