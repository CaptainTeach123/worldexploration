#nullable enable
using System.Collections.Generic;
using LongNight.Contracts;
using LongNight.Rules;
using LongNight.Session;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace LongNight.Play
{
    /// <summary>
    /// A bare world of ground and blocks, from the map of the rules, for a scene without the real one. It keeps the game
    /// playable when the world has not been built, and shows exactly what is solid.
    /// </summary>
    internal sealed class BareWorld : MonoBehaviour, IWorldView
    {
        private const int Cells = 64;
        private const float Spacing = 2.5f;

        private readonly List<GameObject> _blocks = new List<GameObject>();
        private WorldMap _map = null!;
        private Surroundings _places = null!;
        private Mesh _ground = null!;
        private Material _material = null!;
        private Light _light = null!;
        private Vector3 _middle = new Vector3(1e9f, 0, 0);
        private Vector3[] _vertices = null!;

        public bool Ready { get; private set; }

        public static BareWorld Create(Transform parent)
        {
            var go = new GameObject("Bare world");
            go.transform.SetParent(parent, false);
            var w = go.AddComponent<BareWorld>();
            w.Begin();
            return w;
        }

        private void Begin()
        {
            _map = new WorldMap(); _places = new Surroundings(_map);
            Material? usual = GraphicsSettings.currentRenderPipeline == null ? null : GraphicsSettings.currentRenderPipeline.defaultMaterial;
            _material = usual != null ? new Material(usual) : new Material(Shader.Find("Standard"));
            _material.color = new Color(0.32f, 0.31f, 0.29f);
            _ground = new Mesh { name = "Bare ground", indexFormat = IndexFormat.UInt32 };
            _vertices = new Vector3[(Cells + 1) * (Cells + 1)];
            var triangles = new int[Cells * Cells * 6];
            for (int z = 0, t = 0; z < Cells; z++)
                for (int x = 0; x < Cells; x++, t += 6)
                {
                    int a = z * (Cells + 1) + x, b = a + Cells + 1;
                    triangles[t] = a; triangles[t + 1] = b; triangles[t + 2] = a + 1; triangles[t + 3] = a + 1; triangles[t + 4] = b; triangles[t + 5] = b + 1;
                }
            _ground.vertices = _vertices; _ground.triangles = triangles;
            gameObject.AddComponent<MeshFilter>().sharedMesh = _ground;
            gameObject.AddComponent<MeshRenderer>().sharedMaterial = _material;
            var sun = new GameObject("Light");
            sun.transform.SetParent(transform, false);
            sun.transform.rotation = Quaternion.Euler(52, 30, 0);
            sun.AddHDLight(LightType.Directional);
            _light = sun.GetComponent<Light>();
        }

        public void SetFocus(Vector3 p)
        {
            if ((p - _middle).sqrMagnitude < 30 * 30) return;
            _middle = new Vector3(Mathf.Round(p.x / Spacing) * Spacing, 0, Mathf.Round(p.z / Spacing) * Spacing);
            for (int z = 0, i = 0; z <= Cells; z++)
                for (int x = 0; x <= Cells; x++, i++)
                {
                    float wx = _middle.x + (x - Cells / 2) * Spacing, wz = _middle.z + (z - Cells / 2) * Spacing;
                    _vertices[i] = new Vector3(wx, (float)_map.Height(UnitySpace.X(wx), wz), wz);
                }
            _ground.vertices = _vertices; _ground.RecalculateNormals(); _ground.RecalculateBounds();
            _middle = p;
            Build();
            Ready = true;
        }

        private void Build()
        {
            foreach (GameObject b in _blocks) Destroy(b);
            _blocks.Clear();
            GroundPoint at = Space.Ground(_middle);
            Chunk from = Chunk.At(at.X - 70, at.Z - 70), to = Chunk.At(at.X + 70, at.Z + 70);
            for (int cx = from.X; cx <= to.X; cx++)
                for (int cz = from.Z; cz <= to.Z; cz++)
                    foreach (Solid s in _map.SolidsIn(new Chunk(cx, cz)))
                    {
                        GameObject b = GameObject.CreatePrimitive((s.Shape == SolidShape.Cylinder) ? PrimitiveType.Cylinder : PrimitiveType.Cube);
                        Destroy(b.GetComponent<Collider>());
                        b.transform.SetParent(transform, false);
                        // Cut off at the height of a wall, so that the view from above stays open.
                        float bottom = (float)(s.Y - s.HalfY), top = Mathf.Min((float)(s.Y + s.HalfY), (float)_map.Height(s.X, s.Z) + 2.2f);
                        if (top <= bottom) top = bottom + 0.2f;
                        b.transform.SetPositionAndRotation(Space.Point(s.X, (bottom + top) / 2, s.Z), Quaternion.Euler(0, Space.Yaw(s.Yaw), 0));
                        b.transform.localScale = (s.Shape == SolidShape.Cylinder) ? new Vector3((float)s.HalfX * 2, (top - bottom) / 2, (float)s.HalfX * 2) : new Vector3((float)s.HalfX * 2, top - bottom, (float)s.HalfZ * 2);
                        b.GetComponent<MeshRenderer>().sharedMaterial = _material;
                        _blocks.Add(b);
                    }
        }

        public void SetTime(float cycle01, bool night, string weather, float wetness, bool gateOpen) => _light.intensity = night ? 1.2f : 8;
        public void SetIndoor(float k) { }

        public float Surface(Vector3 p, out string kind)
        {
            GroundPoint at = Space.Ground(p);
            kind = _places.Surface(at.X, at.Z);
            return (float)(_map.Terrain.Bridge.Covers(at.X, at.Z) ? _map.Terrain.Bridge.Y : _map.Height(at.X, at.Z));
        }
    }

    /// <summary>Plain figures, for a project whose characters have not been built.</summary>
    internal sealed class PlainFigures : ICharacterFactory
    {
        private readonly Transform _parent;
        public PlainFigures(Transform parent) => _parent = parent;

        public ICharacterView Create(string kind, string look, int seed) => new Figure(_parent, kind);

        private sealed class Figure : ICharacterView
        {
            private readonly GameObject _root;

            public Figure(Transform parent, string kind)
            {
                float height = kind == "warden" ? 5 : kind == "saint" ? 4 : kind == "marrow" ? 3 : kind == "hound" ? 1.3f : 1.8f;
                _root = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Object.Destroy(_root.GetComponent<Collider>());
                _root.name = kind;
                _root.transform.SetParent(parent, false);
                _root.transform.localScale = new Vector3(height * 0.32f, height / 2, height * 0.32f);
                Head = Point("Head", new Vector3(0, 0.85f, 0));
                Weapon = Point("Weapon", new Vector3(0.6f, 0.1f, 0.5f));
                GameObject nose = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Object.Destroy(nose.GetComponent<Collider>());
                nose.transform.SetParent(Head, false);
                nose.transform.localPosition = new Vector3(0, -0.1f, 0.6f); nose.transform.localScale = new Vector3(0.3f, 0.12f, 0.6f);
            }

            private Transform Point(string name, Vector3 at) { Transform t = new GameObject(name).transform; t.SetParent(_root.transform, false); t.localPosition = at; return t; }

            public Transform Head { get; }
            public Transform Weapon { get; }

            public void Show(in CharacterState s, float dt)
            {
                float lean = s.act == "down" || s.act == "slain" ? 88 : s.crouching ? 14 : 0;
                _root.transform.SetPositionAndRotation(s.position + Vector3.up * (lean > 80 ? 0.4f : _root.transform.localScale.y), Quaternion.Euler(lean, s.yaw, 0));
                bool strikes = s.act.StartsWith("light", System.StringComparison.Ordinal) || s.act == "heavy";
                Weapon.localRotation = Quaternion.Euler(strikes ? Mathf.Lerp(-60, 120, s.actTime / 0.6f) : 30, 0, 0);
            }

            public void Dispose() { if (_root != null) Object.Destroy(_root); }
        }
    }
}
