#nullable enable
using System;
using LongNight.World.Data;
using UnityEngine;

namespace LongNight.World
{
    /// <summary>One plant mesh with a material for each of its tints. Tints are the outer number: [tint][part].</summary>
    [Serializable]
    public sealed class PlantKind
    {
        public Mesh near = null!;
        public Mesh? far;
        public PlantLook[] tints = Array.Empty<PlantLook>();
        public bool castShadows;
        /// <summary>Metres at which the lighter mesh takes over, and at which the plant is no longer drawn.</summary>
        public float nearUntil, until;
    }

    [Serializable]
    public sealed class PlantLook { public Material[] parts = Array.Empty<Material>(); }

    [Serializable]
    public sealed class TreeKind { public GameObject[] tints = Array.Empty<GameObject>(); }

    [Serializable]
    public struct TreeRange { public int first, count; }

    [Serializable]
    public struct Lamp
    {
        public Vector3 position;
        public Color color;
        /// <summary>Candela as in the browser game. <see cref="LampField"/> brings them to the brightness of this one.</summary>
        public float intensity, radius, flicker;
        public bool always;
    }

    /// <summary>A building that people can enter. Its roof is lifted while the player is inside.</summary>
    [Serializable]
    public struct Interior
    {
        public Vector3 position;
        /// <summary>Middle of the floor from <see cref="position"/>, in the space of the building.</summary>
        public Vector2 middle, half;
        public float yaw;
        /// <summary>Height above the floor at which everything is lifted.</summary>
        public float ceiling;
        public string floor;
        /// <summary>
        /// For the room of a shop, which is only a part of its house: middle and half size of all that is cut with it, along x and z.
        /// Zero for buildings that are one room.
        /// </summary>
        public Vector4 shell;
        public readonly bool IsShop => shell.z > 0;
    }

    /// <summary>Everything that the streaming world needs, made by "Long Night > Build Everything".</summary>
    public sealed class WorldLibrary : ScriptableObject
    {
        public TileGrid grid;
        public TextAsset[] heights = Array.Empty<TextAsset>();
        public Texture2D[] ground = Array.Empty<Texture2D>();
        /// <summary>How far the road is, for the tiles that it crosses.</summary>
        public Texture2D?[] ways = Array.Empty<Texture2D?>();
        public TextAsset?[] plants = Array.Empty<TextAsset?>();
        public TextAsset trees = null!;
        public TreeRange[] treeRanges = Array.Empty<TreeRange>();
        public TreeKind[] treeKinds = Array.Empty<TreeKind>();
        public PlantKind[] plantKinds = Array.Empty<PlantKind>();
        public Material groundMaterial = null!, markMaterial = null!, wetMarkMaterial = null!, rainMaterial = null!, snowMaterial = null!, flameMaterial = null!, splashMaterial = null!;
        public Texture2D noise = null!;
        /// <summary>Wear, water and shape of the paving in the city. See tools/unity/streets/ground.ts.</summary>
        public Texture2D? streets;
        /// <summary>World/day.json: how the day looks from hour to hour.</summary>
        public TextAsset day = null!;
        public Texture3D mist = null!;
        public Lamp[] lamps = Array.Empty<Lamp>();
        public Interior[] interiors = Array.Empty<Interior>();
        public Vector3 cityCentre, abbeyCentre, bridge;
        public float cityRadius, bridgeYaw, bridgeHalfWidth, bridgeHalfLength, riverHeight;
        public float gateRaised, gateRaiseSpeed, gateDropSpeed;
        /// <summary>Number of pictures along one side of the atlas of marks.</summary>
        public int marksAcross = 4;
    }
}
