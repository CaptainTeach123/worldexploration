#nullable enable
using System.Collections.Generic;
using LongNight.World.Data;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace LongNight.World
{
    /// <summary>Draws the land near the player: one mesh for each block of 32 metres, with a vertex at every metre.</summary>
    public sealed class GroundStreamer
    {
        private const int Block = 32, Side = Block + 1;
        /// <summary>The camera sees about 45 m. The rest hides behind the edge of the picture.</summary>
        private const float Reach = 100, Forget = 140;

        private static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.Float32, 4),
        };

        private struct Vertex { public Vector3 position, normal; public Vector4 tangent; }
        private sealed class Piece { public GameObject Object = null!; public Mesh Mesh = null!; public MeshRenderer Renderer = null!; }

        private readonly WorldLibrary _library;
        private readonly LandSampler _land;
        private readonly Transform _parent;
        private readonly Dictionary<Vector2Int, Piece> _shown = new Dictionary<Vector2Int, Piece>();
        private readonly Stack<Piece> _spare = new Stack<Piece>();
        private readonly List<Vector2Int> _drop = new List<Vector2Int>();
        private readonly Material?[] _materials;
        private readonly ushort[] _indices = new ushort[Block * Block * 6];

        public GroundStreamer(WorldLibrary library, LandSampler land, Transform parent)
        {
            _library = library; _land = land; _parent = parent;
            _materials = new Material?[library.grid.Count];
            int at = 0;
            for (int j = 0; j < Block; j++)
            {
                for (int i = 0; i < Block; i++)
                {
                    int a = j * Side + i;
                    _indices[at++] = (ushort)a; _indices[at++] = (ushort)(a + Side); _indices[at++] = (ushort)(a + 1);
                    _indices[at++] = (ushort)(a + 1); _indices[at++] = (ushort)(a + Side); _indices[at++] = (ushort)(a + Side + 1);
                }
            }
        }

        /// <summary>Makes at most <paramref name="budget"/> blocks, nearest first. Returns true when none is missing.</summary>
        public bool Update(Vector3 focus, int budget)
        {
            _drop.Clear();
            foreach (KeyValuePair<Vector2Int, Piece> p in _shown) if (Distance(p.Key, focus) > Forget) _drop.Add(p.Key);
            foreach (Vector2Int key in _drop)
            {
                Piece piece = _shown[key];
                piece.Object.SetActive(false);
                _spare.Push(piece);
                _shown.Remove(key);
            }

            int reach = Mathf.CeilToInt(Reach / Block);
            var middle = new Vector2Int(Mathf.FloorToInt((focus.x - _library.grid.originX) / Block), Mathf.FloorToInt((focus.z - _library.grid.originZ) / Block));
            for (int ring = 0; ring <= reach; ring++)
            {
                for (int i = -ring; i <= ring; i++)
                {
                    for (int j = -ring; j <= ring; j++)
                    {
                        if (Mathf.Max(Mathf.Abs(i), Mathf.Abs(j)) != ring) continue;
                        var key = new Vector2Int(middle.x + i, middle.y + j);
                        if (_shown.ContainsKey(key) || !Exists(key) || Distance(key, focus) > Reach) continue;
                        if (budget-- <= 0) return false;
                        Show(key);
                    }
                }
            }
            return true;
        }

        public void Dispose()
        {
            foreach (Piece p in _shown.Values) Object.Destroy(p.Mesh);
            foreach (Piece p in _spare) Object.Destroy(p.Mesh);
            foreach (Material? m in _materials) if (m != null) Object.Destroy(m);
        }

        private bool Exists(Vector2Int key) => key.x >= 0 && key.y >= 0 && (key.x + 1) * Block <= _library.grid.columns * _library.grid.tile && (key.y + 1) * Block <= _library.grid.rows * _library.grid.tile;

        private float Distance(Vector2Int key, Vector3 focus)
        {
            float x = _library.grid.originX + (key.x + 0.5f) * Block - focus.x, z = _library.grid.originZ + (key.y + 0.5f) * Block - focus.z;
            return Mathf.Sqrt(x * x + z * z) - Block * 0.71f;
        }

        private void Show(Vector2Int key)
        {
            Piece piece = _spare.Count > 0 ? _spare.Pop() : New();
            TileGrid g = _library.grid;
            int left = key.x * Block, near = key.y * Block;
            var vertices = new NativeArray<Vertex>(Side * Side, Allocator.Temp, NativeArrayOptions.UninitializedMemory);
            float low = float.MaxValue, high = float.MinValue;
            for (int j = 0; j < Side; j++)
            {
                for (int i = 0; i < Side; i++)
                {
                    float y = _land.HeightAt(left + i, near + j);
                    low = Mathf.Min(low, y); high = Mathf.Max(high, y);
                    Vector3 normal = new Vector3(_land.HeightAt(left + i - 1, near + j) - _land.HeightAt(left + i + 1, near + j), 2, _land.HeightAt(left + i, near + j - 1) - _land.HeightAt(left + i, near + j + 1)).normalized;
                    Vector3 tangent = new Vector3(normal.y, -normal.x, 0).normalized;
                    vertices[j * Side + i] = new Vertex { position = new Vector3(i, y, j), normal = normal, tangent = new Vector4(tangent.x, tangent.y, tangent.z, -1) };
                }
            }
            piece.Mesh.SetVertexBufferData(vertices, 0, 0, vertices.Length, 0, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
            vertices.Dispose();
            piece.Mesh.bounds = new Bounds(new Vector3(Block / 2f, (low + high) / 2, Block / 2f), new Vector3(Block, high - low + 0.2f, Block));
            piece.Object.transform.localPosition = new Vector3(g.originX + left, 0, g.originZ + near);
            piece.Renderer.sharedMaterial = MaterialFor(g.Index(left / (int)g.tile, near / (int)g.tile));
            piece.Object.SetActive(true);
            _shown[key] = piece;
        }

        private Piece New()
        {
            var o = new GameObject("Ground") { layer = Mathf.Max(0, LayerMask.NameToLayer("Ground")) };
            o.transform.SetParent(_parent, false);
            var mesh = new Mesh { name = "Ground", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            mesh.SetVertexBufferParams(Side * Side, Layout);
            mesh.SetIndexBufferParams(_indices.Length, IndexFormat.UInt16);
            mesh.SetIndexBufferData(_indices, 0, 0, _indices.Length, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
            mesh.subMeshCount = 1;
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, _indices.Length), MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
            o.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer renderer = o.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.On;
            // Lamps keep what stands still in their shadow maps. See LampField.
            renderer.staticShadowCaster = true;
            return new Piece { Object = o, Mesh = mesh, Renderer = renderer };
        }

        private Material MaterialFor(int tile)
        {
            Material? m = _materials[tile];
            if (m != null) return m;
            TileGrid g = _library.grid;
            m = new Material(_library.groundMaterial) { hideFlags = HideFlags.DontSave };
            m.SetTexture(ShaderIds.GroundTile, _library.ground[tile]);
            // Without one the shader takes white, which means that no road is near.
            if (_library.ways[tile] != null) m.SetTexture(ShaderIds.GroundWay, _library.ways[tile]);
            m.SetVector(ShaderIds.GroundRect, new Vector4(g.Left(tile), g.Near(tile), g.tile, 0));
            return _materials[tile] = m;
        }
    }
}
