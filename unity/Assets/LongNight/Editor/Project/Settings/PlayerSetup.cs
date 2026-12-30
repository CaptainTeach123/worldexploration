#nullable enable
using System;
using LongNight.Editor.Build;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering;

namespace LongNight.Editor.Project
{
    /// <summary>Settings of the player and the project that the rest relies on.</summary>
    public static class PlayerSetup
    {
        private static readonly (int layer, string name)[] Layers = { (8, "Ground"), (9, "World"), (10, "Characters"), (11, "Props") };

        [BuildStep(0, "Project settings", Version = 5)]
        public static void Run()
        {
            if (!Application.unityVersion.StartsWith("6000.3.", StringComparison.Ordinal))
                Debug.LogWarning($"[Long Night] This project was written for Unity 6000.3 LTS, and this is {Application.unityVersion}. It may still work, but the shaders follow HDRP 17.3.");
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
                Debug.LogWarning("[Long Night] This editor cannot build for Windows. Playing in the editor works. For a build, add \"Windows Build Support\" in the Unity Hub.");

            if (PlayerSettings.colorSpace != ColorSpace.Linear) PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D12, GraphicsDeviceType.Direct3D11 });
            PlayerSettings.gcIncremental = true;
            // A new project bends every body on the processor.
            PlayerSettings.meshDeformation = MeshDeformation.GPUBatched;
            PlayerSettings.enableFrameTimingStats = true;
            PlayerSettings.runInBackground = true;
            EditorSettings.serializationMode = SerializationMode.ForceText;
            NameLayers();
            KeepVariants();
            MoreVoices();
            UseTheNewInput();
        }

        /// <summary>
        /// Beds, three tiers of music, fires and a fight in the rain are more than the 32 sounds that Unity plays at once. And
        /// its usual buffer keeps a blow back by about a twentieth of a second. 256 samples is what the menu calls Best Latency.
        /// </summary>
        private static void MoreVoices()
        {
            SerializedObject? audio = ProjectFile.Open("AudioManager");
            if (audio == null) return;
            if (audio.FindProperty("m_RealVoiceCount") is SerializedProperty voices && voices.intValue < 72) voices.intValue = 72;
            foreach (string name in new[] { "m_DSPBufferSize", "m_RequestedDSPBufferSize" }) if (audio.FindProperty(name) is SerializedProperty buffer) buffer.intValue = 256;
            audio.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The GPU Resident Drawer draws through variants that a build would otherwise throw away.</summary>
        private static void KeepVariants()
        {
            if (EditorGraphicsSettings.batchRendererGroupShaderStrippingMode == BatchRendererGroupStrippingMode.KeepAll) return;
            SerializedObject? graphics = ProjectFile.Open("GraphicsSettings");
            SerializedProperty? mode = graphics?.FindProperty("m_BrgStripping");
            if (mode != null) { mode.intValue = (int)BatchRendererGroupStrippingMode.KeepAll; graphics!.ApplyModifiedPropertiesWithoutUndo(); }
            if (EditorGraphicsSettings.batchRendererGroupShaderStrippingMode != BatchRendererGroupStrippingMode.KeepAll)
                Debug.LogWarning("[Long Night] In Edit > Project Settings > Graphics, set \"BatchRendererGroup Variants\" to \"Keep All\". Without it, buildings and trees are missing from a build that uses the GPU Resident Drawer.");
        }

        private static void NameLayers()
        {
            SerializedObject? tags = ProjectFile.Open("TagManager");
            if (tags == null) { Debug.LogWarning("[Long Night] ProjectSettings/TagManager.asset could not be opened. Name layers 8 to 11 Ground, World, Characters and Props by hand."); return; }
            SerializedProperty layers = tags.FindProperty("layers");
            foreach ((int layer, string name) in Layers)
            {
                SerializedProperty at = layers.GetArrayElementAtIndex(layer);
                if (at.stringValue.Length > 0 && at.stringValue != name) Debug.LogWarning($"[Long Night] Layer {layer} was called {at.stringValue} and is now {name}.");
                at.stringValue = name;
            }
            tags.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void UseTheNewInput()
        {
            SerializedProperty? handler = ProjectFile.Open("ProjectSettings", "PlayerSettings")?.FindProperty("activeInputHandler");
            if (handler != null && handler.intValue == 0)
                Debug.LogError("[Long Night] Input is set to the old system. In Edit > Project Settings > Player > Other Settings, set Active Input Handling to \"Input System Package (New)\" and let the editor restart.");
        }
    }
}
