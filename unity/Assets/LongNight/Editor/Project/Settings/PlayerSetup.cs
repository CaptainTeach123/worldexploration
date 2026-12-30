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

        [BuildStep(0, "Project settings", Version = 2)]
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
            PlayerSettings.runInBackground = true;
            EditorSettings.serializationMode = SerializationMode.ForceText;
            NameLayers();
            KeepVariants();
            MoreVoices();
            UseTheNewInput();
        }

        /// <summary>Beds, three tiers of music, fires and a fight in the rain are more than the 32 sounds that Unity plays at once.</summary>
        private static void MoreVoices()
        {
            UnityEngine.Object[] found = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset");
            if (found.Length == 0) return;
            var audio = new SerializedObject(found[0]);
            SerializedProperty? voices = audio.FindProperty("m_RealVoiceCount");
            if (voices == null || voices.intValue >= 72) return;
            voices.intValue = 72;
            audio.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>The GPU Resident Drawer draws through variants that a build would otherwise throw away.</summary>
        private static void KeepVariants()
        {
            if (EditorGraphicsSettings.batchRendererGroupShaderStrippingMode == BatchRendererGroupStrippingMode.KeepAll) return;
            UnityEngine.Object[] found = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (found.Length > 0)
            {
                var graphics = new SerializedObject(found[0]);
                SerializedProperty? mode = graphics.FindProperty("m_BrgStripping");
                if (mode != null) { mode.intValue = (int)BatchRendererGroupStrippingMode.KeepAll; graphics.ApplyModifiedPropertiesWithoutUndo(); }
            }
            if (EditorGraphicsSettings.batchRendererGroupShaderStrippingMode != BatchRendererGroupStrippingMode.KeepAll)
                Debug.LogWarning("[Long Night] In Edit > Project Settings > Graphics, set \"BatchRendererGroup Variants\" to \"Keep All\". Without it, buildings and trees are missing from a build that uses the GPU Resident Drawer.");
        }

        private static void NameLayers()
        {
            UnityEngine.Object[] found = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (found.Length == 0) { Debug.LogWarning("[Long Night] ProjectSettings/TagManager.asset could not be opened. Name layers 8 to 11 Ground, World, Characters and Props by hand."); return; }
            var tags = new SerializedObject(found[0]);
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
            UnityEngine.Object[] found = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset");
            SerializedProperty? handler = found.Length > 0 ? new SerializedObject(found[0]).FindProperty("activeInputHandler") : null;
            if (handler != null && handler.intValue == 0)
                Debug.LogError("[Long Night] Input is set to the old system. In Edit > Project Settings > Player > Other Settings, set Active Input Handling to \"Input System Package (New)\" and let the editor restart.");
        }
    }
}
