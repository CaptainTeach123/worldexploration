#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Sound;
using UnityEngine;

namespace LongNight.Play
{
    /// <summary>
    /// What the running game needs and the editor has to make first: materials, prefabs of small things, and sounds. Made by
    /// "Long Night > Build Everything" and found by name, so that no scene has to refer to it.
    /// </summary>
    public sealed class PlayAssets : ScriptableObject
    {
        public const string ResourcePath = "LongNight/PlayAssets";

        [Serializable]
        public struct NamedMaterial { public string name; public Material material; }

        [Serializable]
        public struct NamedPrefab { public string name; public GameObject prefab; }

        public SoundLibrary? sounds;
        /// <summary>Made in the editor, because only there it is given the shaders and fonts that a finished game needs.</summary>
        public UnityEngine.UIElements.PanelSettings? panel;
        /// <summary>World/town.json: where the doors, windows and stalls are that move.</summary>
        public TextAsset? town;
        public List<NamedMaterial> materials = new List<NamedMaterial>();
        /// <summary>Small things by the names of the mesh catalogue, such as "fire" or "gather_wood_1".</summary>
        public List<NamedPrefab> things = new List<NamedPrefab>();

        private static PlayAssets? s_loaded;

        public static PlayAssets Load()
        {
            if (s_loaded != null) return s_loaded;
            s_loaded = Resources.Load<PlayAssets>(ResourcePath);
            if (s_loaded == null)
            {
                Debug.LogError("[Long Night] The game has not been built yet. Choose Long Night > Build Everything, wait until it is done and press Play again.");
                s_loaded = CreateInstance<PlayAssets>();
            }
            return s_loaded;
        }

        public Material? Material(string wanted)
        {
            foreach (NamedMaterial m in materials) if (m.name == wanted && m.material != null) return m.material;
            return null;
        }

        /// <summary>All prefabs with this name, or with this name and a number.</summary>
        public void Things(string wanted, List<GameObject> into)
        {
            into.Clear();
            foreach (NamedPrefab t in things)
            {
                if (t.prefab == null || !t.name.StartsWith(wanted, StringComparison.Ordinal)) continue;
                if (t.name.Length == wanted.Length || (t.name[wanted.Length] == '_' && t.name.Length > wanted.Length + 1 && char.IsDigit(t.name[wanted.Length + 1]))) into.Add(t.prefab);
            }
        }
    }
}
