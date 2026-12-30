#nullable enable
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using LongNight.World.Data;
using UnityEngine;
using UnityEngine.Rendering;

namespace LongNight.World
{
    /// <summary>
    /// Draws grass, flowers, ivy, stones and leaves as instances. Tiles are read on a worker. Unity culls such a list
    /// only as a whole, in every pass and for every face of every shadow. So the list of each frame holds only the cells
    /// that the camera can see: a quarter to a half of those that are near. Their shadows are drawn by calls of their own,
    /// with the lighter mesh and on a layer that only sun and moon ask for. Otherwise every lamp would draw them six times.
    /// </summary>
    public sealed class PlantField
    {
        private const float Cell = 8, Reach = 46;
        /// <summary>Metres outside the picture from which a plant may still throw its shadow into it.</summary>
        private const float Margin = 3;
        /// <summary>Beyond this a tuft throws no shadow. The picture ends at about 45 m, and its upper edge is in haze.</summary>
        private const float ShadeReach = 30;
        /// <summary>Rendering layer of the shadows of plants. See Atmosphere, which gives it to sun and moon.</summary>
        internal const uint ShadeLayer = 1u << 5;
        /// <summary>The most that one call of RenderMeshInstanced takes.</summary>
        private const int Batch = 1023;

        private sealed class Tile
        {
            /// <summary>For each cell, plants sorted by look.</summary>
            public readonly Dictionary<Vector2Int, Matrix4x4[]> Matrices = new Dictionary<Vector2Int, Matrix4x4[]>();
            public readonly Dictionary<Vector2Int, Run[]> Runs = new Dictionary<Vector2Int, Run[]>();
            public readonly Dictionary<Vector2Int, Bounds> Boxes = new Dictionary<Vector2Int, Bounds>();
        }

        private struct Run { public int Look, First, Count; }

        private sealed class Look
        {
            public Mesh Mesh = null!;
            public RenderParams[] Parts = Array.Empty<RenderParams>();
            /// <summary>The same for the shadow alone, or empty. The cells that need it come first in the list.</summary>
            public RenderParams[] Shade = Array.Empty<RenderParams>();
            public Mesh ShadeMesh = null!;
            public int Shaded;
            public Matrix4x4[] Matrices = new Matrix4x4[64];
            public int Count;
        }

        private readonly WorldLibrary _library;
        private readonly Dictionary<int, Task<Tile>> _tiles = new Dictionary<int, Task<Tile>>();
        /// <summary>Twice as many looks as there are plants and tints: near ones first, then far ones.</summary>
        private readonly Look[] _looks;
        private readonly int[] _firstLook;
        private readonly int _count;
        private readonly Plane[] _view = new Plane[6];
        private Bounds _drawn;

        public PlantField(WorldLibrary library)
        {
            _library = library;
            _firstLook = new int[library.plantKinds.Length];
            for (int i = 0; i < _firstLook.Length; i++) { _firstLook[i] = _count; _count += library.plantKinds[i].tints.Length; }
            _looks = new Look[_count * 2];
            int layer = Mathf.Max(0, LayerMask.NameToLayer("World"));
            for (int kind = 0; kind < library.plantKinds.Length; kind++)
            {
                PlantKind k = library.plantKinds[kind];
                for (int tint = 0; tint < k.tints.Length; tint++)
                {
                    for (int far = 0; far < 2; far++)
                    {
                        Material[] materials = k.tints[tint].parts;
                        var look = new Look { Mesh = far == 1 && k.far != null ? k.far : k.near, Parts = new RenderParams[materials.Length] };
                        look.ShadeMesh = k.far != null ? k.far : k.near;
                        if (k.castShadows) look.Shade = new RenderParams[materials.Length];
                        for (int p = 0; p < materials.Length; p++)
                        {
                            look.Parts[p] = new RenderParams(materials[p]) { layer = layer, receiveShadows = true, shadowCastingMode = ShadowCastingMode.Off, renderingLayerMask = RenderingLayerMask.defaultRenderingLayerMask };
                            if (k.castShadows) look.Shade[p] = new RenderParams(materials[p]) { layer = layer, shadowCastingMode = ShadowCastingMode.ShadowsOnly, renderingLayerMask = ShadeLayer };
                        }
                        _looks[_firstLook[kind] + tint + far * _count] = look;
                    }
                }
            }
        }

        /// <summary>Returns true when everything near is read. With <paramref name="wait"/> it does not return before that.</summary>
        public bool Update(Vector3 focus, bool wait) => Request(focus, wait);

        /// <param name="camera">Where it stands in this frame. Without one, everything near is drawn.</param>
        public void Draw(Vector3 focus, Camera? camera)
        {
            Gather(focus, camera);
            foreach (Look look in _looks)
            {
                for (int first = 0; first < look.Count; first += Batch)
                {
                    int count = Mathf.Min(Batch, look.Count - first);
                    for (int p = 0; p < look.Parts.Length; p++)
                    {
                        look.Parts[p].worldBounds = _drawn;
                        Graphics.RenderMeshInstanced(look.Parts[p], look.Mesh, Mathf.Min(p, look.Mesh.subMeshCount - 1), look.Matrices, count, first);
                    }
                }
                for (int first = 0; first < look.Shaded; first += Batch)
                {
                    int count = Mathf.Min(Batch, look.Shaded - first);
                    for (int p = 0; p < look.Shade.Length; p++)
                    {
                        look.Shade[p].worldBounds = _drawn;
                        Graphics.RenderMeshInstanced(look.Shade[p], look.ShadeMesh, Mathf.Min(p, look.ShadeMesh.subMeshCount - 1), look.Matrices, count, first);
                    }
                }
            }
        }

        private bool Request(Vector3 focus, bool wait)
        {
            TileGrid grid = _library.grid;
            const float ahead = Reach + 40;
            bool ready = true;
            for (int column = grid.Column(focus.x - ahead); column <= grid.Column(focus.x + ahead); column++)
            {
                for (int row = grid.Row(focus.z - ahead); row <= grid.Row(focus.z + ahead); row++)
                {
                    if (column < 0 || row < 0 || column >= grid.columns || row >= grid.rows) continue;
                    int index = grid.Index(column, row);
                    if (_tiles.TryGetValue(index, out Task<Tile>? known))
                    {
                        if (wait && !known.IsCompleted) known.Wait();
                        if (known.IsFaulted) Debug.LogException(known.Exception);
                        if (known.IsFaulted) _tiles[index] = Task.FromResult(new Tile());
                        ready &= known.IsCompleted;
                        continue;
                    }
                    TextAsset? file = _library.plants[index];
                    if (file == null) { _tiles[index] = Task.FromResult(new Tile()); continue; }
                    byte[] bytes = file.bytes;
                    Task<Tile> task = Task.Run(() => Read(bytes, grid, index));
                    _tiles[index] = task;
                    if (wait) task.Wait(); else ready = false;
                }
            }
            return ready;
        }

        /// <summary>Runs on a worker. Matrices are made by hand, because most of Unity's helpers belong to the main thread.</summary>
        private Tile Read(byte[] file, TileGrid grid, int index)
        {
            Plant[] plants = PlantTile.Read(file, grid, index);
            var cells = new Dictionary<Vector2Int, List<(int look, Matrix4x4 at)>>();
            foreach (Plant p in plants)
            {
                var key = new Vector2Int((int)Math.Floor(p.x / Cell), (int)Math.Floor(p.z / Cell));
                if (!cells.TryGetValue(key, out List<(int look, Matrix4x4 at)>? list)) cells[key] = list = new List<(int look, Matrix4x4 at)>();
                int tints = _library.plantKinds[p.mesh].tints.Length;
                list.Add((_firstLook[p.mesh] + Math.Min(p.tint, tints - 1), Stand(p)));
            }
            var tile = new Tile();
            foreach (KeyValuePair<Vector2Int, List<(int look, Matrix4x4 at)>> cell in cells)
            {
                cell.Value.Sort((a, b) => a.look.CompareTo(b.look));
                var matrices = new Matrix4x4[cell.Value.Count];
                var runs = new List<Run>();
                for (int i = 0; i < matrices.Length; i++)
                {
                    matrices[i] = cell.Value[i].at;
                    if (runs.Count > 0 && runs[runs.Count - 1].Look == cell.Value[i].look) { Run run = runs[runs.Count - 1]; run.Count++; runs[runs.Count - 1] = run; }
                    else runs.Add(new Run { Look = cell.Value[i].look, First = i, Count = 1 });
                }
                tile.Matrices[cell.Key] = matrices;
                tile.Runs[cell.Key] = runs.ToArray();
                tile.Boxes[cell.Key] = Box(matrices);
            }
            return tile;
        }

        /// <summary>Round all roots of a cell. No plant reaches further than the padding.</summary>
        private static Bounds Box(Matrix4x4[] plants)
        {
            Vector3 low = plants[0].GetColumn(3), high = low;
            foreach (Matrix4x4 m in plants) { Vector3 at = m.GetColumn(3); low = Vector3.Min(low, at); high = Vector3.Max(high, at); }
            var box = new Bounds();
            box.SetMinMax(low - new Vector3(2, 1, 2), high + new Vector3(2, 3, 2));
            return box;
        }

        /// <summary>Turned by yaw first, and then tilted from straight up to the normal of the ground.</summary>
        private static Matrix4x4 Stand(in Plant p)
        {
            double l = 1 / Math.Sqrt(p.slopeX * p.slopeX + 1 + p.slopeZ * p.slopeZ);
            float nx = (float)(p.slopeX * l), ny = (float)l, nz = (float)(p.slopeZ * l), k = 1 / (1 + ny);
            double yaw = p.yaw * Math.PI / 180;
            float s = (float)Math.Sin(yaw), c = (float)Math.Cos(yaw);
            float scale = p.scale;
            Vector4 Tilt(float x, float y, float z) => new Vector4(
                (x * (ny + nz * nz * k) + y * nx - z * nx * nz * k) * scale,
                (-x * nx + y * ny - z * nz) * scale,
                (-x * nx * nz * k + y * nz + z * (ny + nx * nx * k)) * scale, 0);
            return new Matrix4x4(Tilt(c, 0, -s), Tilt(0, 1, 0), Tilt(s, 0, c), new Vector4(p.x, p.y, p.z, 1));
        }

        private void Gather(Vector3 focus, Camera? camera)
        {
            foreach (Look look in _looks) { look.Count = 0; look.Shaded = 0; }
            _drawn = new Bounds(focus, Vector3.zero);
            if (camera != null)
            {
                GeometryUtility.CalculateFrustumPlanes(camera, _view);
                for (int i = 0; i < _view.Length; i++) _view[i].distance += Margin;
            }
            // First the cells that are near enough to throw a shadow, so that they stand together in the list.
            Collect(focus, camera != null, -Cell, ShadeReach);
            foreach (Look look in _looks) look.Shaded = look.Shade.Length > 0 ? look.Count : 0;
            Collect(focus, camera != null, ShadeReach, Reach);
        }

        /// <summary>Adds the plants of all cells between two distances.</summary>
        private void Collect(Vector3 focus, bool culls, float from, float to)
        {
            TileGrid grid = _library.grid;
            int reach = Mathf.CeilToInt(to / Cell), mx = Mathf.FloorToInt(focus.x / Cell), mz = Mathf.FloorToInt(focus.z / Cell);
            for (int i = -reach; i <= reach; i++)
            {
                for (int j = -reach; j <= reach; j++)
                {
                    var key = new Vector2Int(mx + i, mz + j);
                    float x = (key.x + 0.5f) * Cell, z = (key.y + 0.5f) * Cell, distance = Mathf.Sqrt((x - focus.x) * (x - focus.x) + (z - focus.z) * (z - focus.z)) - Cell * 0.71f;
                    if (distance <= from || distance > to || !grid.Contains(x, z)) continue;
                    if (!_tiles.TryGetValue(grid.Index(grid.Column(x), grid.Row(z)), out Task<Tile>? task) || !task.IsCompleted || task.IsFaulted || !task.Result.Runs.TryGetValue(key, out Run[]? runs)) continue;
                    Bounds box = task.Result.Boxes[key];
                    if (culls && !GeometryUtility.TestPlanesAABB(_view, box)) continue;
                    _drawn.Encapsulate(box);
                    Matrix4x4[] matrices = task.Result.Matrices[key];
                    foreach (Run run in runs)
                    {
                        PlantKind kind = KindOf(run.Look);
                        if (distance > kind.until) continue;
                        Look look = _looks[run.Look + (distance > kind.nearUntil ? _count : 0)];
                        if (look.Count + run.Count > look.Matrices.Length) Array.Resize(ref look.Matrices, Mathf.NextPowerOfTwo(look.Count + run.Count));
                        Array.Copy(matrices, run.First, look.Matrices, look.Count, run.Count);
                        look.Count += run.Count;
                    }
                }
            }
        }

        private PlantKind KindOf(int look)
        {
            int i = Array.BinarySearch(_firstLook, look);
            return _library.plantKinds[i >= 0 ? i : ~i - 1];
        }
    }
}
