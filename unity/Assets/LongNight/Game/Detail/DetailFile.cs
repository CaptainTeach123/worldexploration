#nullable enable
using System;
using UnityEngine;

namespace LongNight.Detail
{
    // World/detail.json, made by tools/unity/detail/life.ts. Names of fields are those in the file.

    [Serializable]
    public sealed class DetailFile
    {
        public WallEntry[] walls = Array.Empty<WallEntry>();
        public LivingEntry[] living = Array.Empty<LivingEntry>();
        public RoomEntry[] rooms = Array.Empty<RoomEntry>();
        public HomeEntry[] homes = Array.Empty<HomeEntry>();
        public AcrossEntry[] across = Array.Empty<AcrossEntry>();

        public static Vector3 Point(float[] v) => new Vector3(v[0], v[1], v[2]);
    }

    /// <summary>A mark on a wall. The wall faces the way of <c>yaw</c>.</summary>
    [Serializable]
    public sealed class WallEntry { public int picture; public float[] position = Array.Empty<float>(), size = Array.Empty<float>(); public float yaw; }

    /// <summary>Something that moves by itself.</summary>
    [Serializable]
    public sealed class LivingEntry { public string kind = ""; public float[] position = Array.Empty<float>(); public float yaw, size = 1; }

    /// <summary>A chain or a line of washing that hangs across a street, and how long it is.</summary>
    [Serializable]
    public sealed class AcrossEntry { public float[] position = Array.Empty<float>(), size = Array.Empty<float>(); public float yaw; }

    /// <summary>The light of a room behind an open door.</summary>
    [Serializable]
    public sealed class RoomEntry { public float[] position = Array.Empty<float>(), color = Array.Empty<float>(); public float intensity, radius; }

    [Serializable]
    public sealed class HomeEntry
    {
        /// <summary>As the rules name the house.</summary>
        public string id = "";
        public float[] position = Array.Empty<float>(), size = Array.Empty<float>();
        public float yaw;
        /// <summary>What the sign says, or empty.</summary>
        public string label = "";
        /// <summary>The room behind a door that stands open, or empty.</summary>
        public string open = "";
    }
}
