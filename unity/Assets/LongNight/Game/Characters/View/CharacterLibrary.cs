#nullable enable
using System;
using System.Collections.Generic;
using UnityEngine;

namespace LongNight.Characters
{
    /// <summary>Everything that characters are made of. "Long Night > Build Everything" makes it, in a Resources folder.</summary>
    public sealed class CharacterLibrary : ScriptableObject
    {
        public const string Location = "LongNight/CharacterLibrary";

        [Serializable]
        public sealed class Model
        {
            /// <summary>The name of the skeleton in rigs.json.</summary>
            public string kind = "";
            public GameObject? prefab;
            /// <summary>The same clothes in other dyes. Townsfolk choose one by their look.</summary>
            public Material[] dyes = Array.Empty<Material>();
        }

        [Serializable]
        public sealed class Gear
        {
            public string name = "";
            public Mesh? mesh;
            public Material[] materials = Array.Empty<Material>();
        }

        public TextAsset? rigs, motion;
        public List<Model> models = new List<Model>();
        public List<Gear> gear = new List<Gear>();
        public int layer;
    }
}
