#nullable enable
using System;
using UnityEngine;

namespace LongNight.Editor.World
{
    /// <summary>What the importer makes of a .lnm file: meshes, and the names of their materials. Prefabs are built from it.</summary>
    public sealed class LnmModel : ScriptableObject
    {
        [Serializable]
        public sealed class Level
        {
            /// <summary>Parts that throw a shadow, and relief on walls that does not.</summary>
            public Mesh? solid, flat;
            public string[] solidMaterials = Array.Empty<string>(), flatMaterials = Array.Empty<string>();
        }

        [Serializable]
        public struct Mark { public string name; public Vector3 position; }

        public Level[] levels = Array.Empty<Level>();
        public Mark[] marks = Array.Empty<Mark>();
    }
}
