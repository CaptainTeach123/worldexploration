using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using LongNight.Editor.World.Files;
using LongNight.Rules;
using LongNight.World.Data;
using NUnit.Framework;

namespace LongNight.World.Tests
{
    /// <summary>Every exported file, read by the code that Unity uses.</summary>
    public sealed class FileTests
    {
        private static readonly Catalog Meshes = JsonFile.Read<Catalog>(Project.Asset("Art/Meshes/catalog.json"));
        private static readonly MaterialFile Materials = JsonFile.Read<MaterialFile>(Project.Asset("Art/materials.json"));
        private static readonly WorldFile World = JsonFile.Read<WorldFile>(Project.Asset("World/world.json"));
        private static readonly InstanceFile Instances = JsonFile.Read<InstanceFile>(Project.Asset("World/instances.json"));
        private static readonly PlacementFile Placements = JsonFile.Read<PlacementFile>(Project.Asset("World/placements.json"));

        private static TileGrid Grid()
        {
            TerrainShape t = World.terrain;
            return new TileGrid { originX = t.origin[0], originZ = t.origin[1], tile = t.tile, columns = t.columns, rows = t.rows, samples = t.heightSamples, heightBase = t.heightBase, heightSpan = t.heightSpan };
        }

        [Test]
        public void EveryMeshIsWhole()
        {
            foreach (CatalogMesh c in Meshes.meshes)
            {
                LnmFile m = LnmFile.Read(File.ReadAllBytes(Project.Asset("Art/Meshes/" + c.file)));
                Assert.That(m.lods, Has.Length.EqualTo(c.lods.Length), c.name);
                for (int l = 0; l < m.lods.Length; l++)
                {
                    LnmLevel level = m.lods[l];
                    Assert.That(level.vertices, Is.EqualTo(c.lods[l].vertices), c.name);
                    Assert.That(level.Indices, Has.Length.EqualTo(c.lods[l].triangles * 3), c.name);
                    Assert.That(level.parts.Sum(p => p.indexCount), Is.EqualTo(level.indices), c.name);
                    Assert.That(level.parts.All(p => Materials.materials.ContainsKey(p.material)), c.name);
                    foreach (LnmPart p in level.parts) for (int i = p.indexStart; i < p.indexStart + p.indexCount; i++) if (level.Indices[i] < p.vertexStart || level.Indices[i] >= p.vertexStart + p.vertexCount) Assert.Fail($"{c.name}: a triangle of {p.material} reaches into another part");
                    Assert.That(level.Positions.Concat(level.Normals).Concat(level.Tangents).Concat(level.Uvs).Concat(level.Colors).All(v => !float.IsNaN(v) && !float.IsInfinity(v)), c.name);
                    for (int i = 0; i < level.vertices; i++)
                    {
                        float x = level.Tangents[i * 4], y = level.Tangents[i * 4 + 1], z = level.Tangents[i * 4 + 2], along = x * level.Normals[i * 3] + y * level.Normals[i * 3 + 1] + z * level.Normals[i * 3 + 2];
                        if (Math.Abs(x * x + y * y + z * z - 1) > 1e-3 || Math.Abs(along) > 1e-3) Assert.Fail($"{c.name}: tangent {i}");
                    }
                }
            }
        }

        [Test]
        public void NoMeshIsForgotten()
        {
            var listed = new HashSet<string>(Meshes.meshes.Select(m => m.file));
            string root = Project.Asset("Art/Meshes");
            Assert.That(Directory.GetFiles(root, "*.lnm", SearchOption.AllDirectories).Select(f => Path.GetRelativePath(root, f).Replace('\\', '/')).Where(f => !listed.Contains(f)), Is.Empty);
        }

        [Test]
        public void EveryPictureExists()
        {
            IEnumerable<string?> all = Materials.materials.Values.SelectMany(m => new[] { m.picture, m.normal, m.mask })
                .Concat(Materials.terrain.layers.SelectMany(l => new string?[] { l.picture, l.normal, l.mask })).Append(Materials.noise).Append(Materials.marks!.picture);
            Assert.That(all.Where(p => p != null && !File.Exists(Project.Asset("Art/" + p))), Is.Empty);
        }

        [Test]
        public void EveryPlacementHasItsMesh()
        {
            var names = new HashSet<string>(Meshes.meshes.Select(m => m.name));
            Assert.That(Placements.placements.Where(p => !names.Contains(p.mesh)).Select(p => p.mesh), Is.Empty);
            Assert.That(Instances.trees.meshes.Concat(Instances.undergrowth.meshes).Append(World.gate.mesh).Where(n => !names.Contains(n)), Is.Empty);
        }

        [Test]
        public void TheGroundIsThatOfTheRules()
        {
            TileGrid grid = Grid();
            var map = new WorldMap();
            double worst = 0;
            foreach (int tile in new[] { 7, 22, 37, 52, 57 })
            {
                ushort[] heights = MemoryMarshal.Cast<byte, ushort>(File.ReadAllBytes(Project.Asset($"World/Terrain/height_{tile % grid.columns}_{tile / grid.columns:00}.bytes"))).ToArray();
                Assert.That(heights, Has.Length.EqualTo(grid.samples * grid.samples));
                for (int j = 0; j < grid.samples; j += 37)
                    for (int i = 0; i < grid.samples; i += 41)
                        worst = Math.Max(worst, Math.Abs(grid.Height(heights[j * grid.samples + i]) - map.Height(UnitySpace.X(grid.Left(tile) + i), grid.Near(tile) + j)));
            }
            Assert.That(worst, Is.LessThan(0.004));
        }

        [Test]
        public void TreesStandOnTheGroundAndInTheirTile()
        {
            TileGrid grid = Grid();
            Assert.That(Marshal.SizeOf<StandingTree>(), Is.EqualTo(StandingTree.Stride));
            StandingTree[] trees = MemoryMarshal.Cast<byte, StandingTree>(File.ReadAllBytes(Project.Asset("World/" + Instances.trees.file))).ToArray();
            Assert.That(Instances.trees.tiles, Has.Length.EqualTo(grid.Count));
            Assert.That(Instances.trees.tiles.Sum(t => t.count), Is.EqualTo(trees.Length));
            for (int k = 0; k < grid.Count; k++)
            {
                TileCount t = Instances.trees.tiles[k];
                Assert.That(t.tile, Is.EqualTo($"{k % grid.columns}_{k / grid.columns:00}"));
                for (int i = t.first; i < t.first + t.count; i++)
                    if (grid.Index(grid.Column(trees[i].x), grid.Row(trees[i].z)) != k || trees[i].mesh >= Instances.trees.meshes.Length || trees[i].scale <= 0) Assert.Fail($"tree {i}");
            }
        }

        [Test]
        public void PlantsAreRead()
        {
            TileGrid grid = Grid();
            foreach (TileCount t in Instances.undergrowth.tiles)
            {
                string[] at = t.tile.Split('_');
                int index = grid.Index(int.Parse(at[0]), int.Parse(at[1]));
                Plant[] plants = PlantTile.Read(File.ReadAllBytes(Project.Asset("World/" + Instances.undergrowth.files.Replace("{tile}", t.tile))), grid, index);
                Assert.That(plants, Has.Length.EqualTo(t.count), t.tile);
                Assert.That(plants.All(p => p.mesh < Instances.undergrowth.meshes.Length && p.scale > 0.02f && p.scale < 6), t.tile);
            }
        }

        /// <summary>The picture and the rules hold the same solid objects at the same places.</summary>
        [Test]
        public void ThePictureShowsWhatTheRulesKnow()
        {
            var drawn = new HashSet<(string, int, int)>(Placements.placements.Select(p => (p.kind, (int)Math.Round(p.position[0] * 20), (int)Math.Round(p.position[2] * 20))));
            bool Drawn(Placement p)
            {
                int x = (int)Math.Round(UnitySpace.X(p.X) * 20), z = (int)Math.Round(p.Z * 20);
                for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) if (drawn.Contains((p.Kind, x + i, z + j))) return true;
                return false;
            }
            Assert.That(new WorldMap().Settlements.Where(p => Solids.TrunkRadius(p.Kind) == null && p.Kind != "rock" && !Drawn(p)).Select(p => p.Id), Is.Empty);
        }
    }
}
