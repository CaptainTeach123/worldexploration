#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;

namespace LongNight.Editor.World.Files
{
    // The JSON files of the exporter. Names of fields are those in the files. See World/FORMAT.md.

    public sealed class Catalog
    {
        public CatalogMesh[] meshes = Array.Empty<CatalogMesh>();
    }

    public sealed class CatalogMesh
    {
        public string name = "", group = "", file = "", kind = "";
        public CatalogLevel[] lods = Array.Empty<CatalogLevel>();
        public float[] size = Array.Empty<float>(), centre = Array.Empty<float>();
        public string[] materials = Array.Empty<string>();
        public float[][]? tints;
    }

    public sealed class CatalogLevel { public int vertices, triangles; public float until; }

    public sealed class MaterialFile
    {
        public string noise = "";
        public MarkPictures? marks, wallMarks;
        public Dictionary<string, MaterialEntry> materials = new Dictionary<string, MaterialEntry>();
        public TerrainEntry terrain = new TerrainEntry();
    }

    public sealed class MarkPictures { [JsonProperty("base")] public string picture = ""; public int across; public int[] wet = Array.Empty<int>(); }
    public sealed class TerrainEntry { public TerrainLayerEntry[] layers = Array.Empty<TerrainLayerEntry>(); }
    public sealed class TerrainLayerEntry { public string name = "", normal = "", mask = ""; [JsonProperty("base")] public string picture = ""; public float tile; }

    public sealed class MaterialEntry
    {
        public string kind = "";
        [JsonProperty("base")] public string? picture;
        public string? normal, mask;
        public float tile = 1, metallic, roughness = 1, normalStrength = 1, moss, porous, puddles, alphaCutoff = 0.4f, sway, cut, strength = 1, albedo = 1, emissiveStrength;
        public bool uvInMetres, vertexColour, castShadows = true, doubleSided, hideRepeat, lid;
        public float[]? tint, color, emissive, glow;
    }

    public sealed class PlacementFile { public PlacedObject[] placements = Array.Empty<PlacedObject>(); }

    public sealed class PlacedObject
    {
        public string mesh = "", kind = "", id = "";
        public float[] position = Array.Empty<float>();
        public float yaw, scale = 1;
        public string? label;
        /// <summary>The normal of the ground under a small thing that lies on a slope, as x and z where y is 1.</summary>
        public float[]? lean;
        public Dictionary<string, float>? shape;
    }

    public sealed class MarkFile { public PlacedMark[] marks = Array.Empty<PlacedMark>(); }
    public sealed class PlacedMark { public int picture; public float[] position = Array.Empty<float>(), size = Array.Empty<float>(); public float yaw; }

    public sealed class LightFile { public PlacedLight[] lights = Array.Empty<PlacedLight>(); public PlacedFlame[] flames = Array.Empty<PlacedFlame>(); }

    public sealed class PlacedLight
    {
        public string kind = "";
        public float[] position = Array.Empty<float>(), color = Array.Empty<float>();
        public float intensity, radius, flicker;
        public bool always;
    }

    public sealed class PlacedFlame { public float[] position = Array.Empty<float>(); public float size = 1; }

    public sealed class InstanceFile { public TreeEntry trees = new TreeEntry(); public PlantEntry undergrowth = new PlantEntry(); }
    public sealed class TreeEntry { public string file = ""; public int stride; public string[] meshes = Array.Empty<string>(); public TileCount[] tiles = Array.Empty<TileCount>(); }
    public sealed class PlantEntry { public string files = ""; public string[] meshes = Array.Empty<string>(); public TileCount[] tiles = Array.Empty<TileCount>(); }
    public sealed class TileCount { public string tile = ""; public int first, count; }

    public sealed class WorldFile
    {
        public TerrainShape terrain = new TerrainShape();
        public Spot city = new Spot(), abbey = new Spot(), spawn = new Spot(), bridge = new Spot();
        public GateEntry gate = new GateEntry();
        public RiverEntry river = new RiverEntry();
        public RoadEntry road = new RoadEntry();
    }

    public sealed class TerrainShape { public float tile, heightBase, heightSpan; public int columns, rows, heightSamples, groundTexels; public float[] origin = Array.Empty<float>(); }
    public sealed class Spot { public float[] centre = Array.Empty<float>(), position = Array.Empty<float>(); public float wallRadius, sanctuaryRadius, yaw, halfWidth, halfLength; }
    public sealed class GateEntry { public string mesh = ""; public float[] position = Array.Empty<float>(); public float yaw, raised, raiseSpeed, dropSpeed; }
    public sealed class RiverEntry { public float y, width; public float[][] points = Array.Empty<float[]>(); }
    /// <summary><c>tiles</c> names the tiles that have a Terrain/way_ picture, for the ruts.</summary>
    public sealed class RoadEntry { public float length, spacing; public float[][] points = Array.Empty<float[]>(); public string[] tiles = Array.Empty<string>(); }

    public static class JsonFile
    {
        /// <summary>Reads a file, and says which one is missing or broken.</summary>
        public static T Read<T>(string path) where T : class
        {
            if (!File.Exists(path)) throw new FileNotFoundException($"{path} is missing. Run tools/unity/export.sh, or restore it from the repository.", path);
            try { return JsonConvert.DeserializeObject<T>(File.ReadAllText(path)) ?? throw new InvalidDataException("the file is empty"); }
            catch (Exception e) when (!(e is FileNotFoundException)) { throw new InvalidDataException($"{path} cannot be read: {e.Message}", e); }
        }
    }
}
