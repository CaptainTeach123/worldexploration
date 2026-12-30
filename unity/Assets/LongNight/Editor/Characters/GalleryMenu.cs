#nullable enable
using LongNight.Characters;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.HighDefinition;

namespace LongNight.Editor.Characters
{
    /// <summary>Opens an empty stage on which every character and every move can be looked at.</summary>
    internal static class GalleryMenu
    {
        [MenuItem("Long Night/Characters/Gallery", priority = 40)]
        private static void Open()
        {
            if (EditorApplication.isPlaying) { Debug.LogError("[Long Night] Leave play mode first."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var eye = new GameObject("Camera") { tag = "MainCamera" }; eye.AddComponent<Camera>().fieldOfView = 26; eye.AddComponent<HDAdditionalCameraData>();
            var sun = new GameObject("Light"); var l = sun.AddComponent<Light>(); l.type = LightType.Directional; sun.AddComponent<HDAdditionalLightData>(); l.lightUnit = UnityEngine.Rendering.LightUnit.Lux; l.intensity = 12000; l.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(48, 35, 0);
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane); floor.name = "Floor"; floor.transform.localScale = Vector3.one * 6;
            new GameObject("Gallery").AddComponent<CharacterGallery>(); Debug.Log("[Long Night] Press Play. Choose a character on the left and a move on the right.");
        }
    }
}
