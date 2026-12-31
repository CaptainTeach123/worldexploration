#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;
using LongNight.Session;
using LongNight.Sound;
using LongNight.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace LongNight.Play
{
    /// <summary>
    /// Doors, shutters and stalls that follow what the server tells. The meshes of houses and stalls are whole, so a door
    /// leaf before a dark room, boards before the panes and a cloth over the goods are hung in front of them, by the places
    /// in World/town.json (tools/unity/town-parts.py).
    /// </summary>
    internal sealed class TownParts : IDisposable
    {
        /// <summary>Seconds that a door and a pair of shutters take. People wait 0.55 s before a door that opens.</summary>
        private const float DoorTime = 0.5f, ShutterTime = 1.1f, CoverTime = 0.9f, Swing = 104;
        /// <summary>Metres from the player within which anything is drawn, and within which it moves instead of changing.</summary>
        private const float Reach = 85, Watched = 48;

        [Serializable] private sealed class File { public HouseEntry[] houses = Array.Empty<HouseEntry>(); public StallEntry[] stalls = Array.Empty<StallEntry>(); }
        [Serializable] private sealed class HouseEntry { public string id = ""; public float[] panes = Array.Empty<float>(); public float doorWidth, doorHeight, doorDepth; public bool isOpen; }
        [Serializable] private sealed class StallEntry { public string id = ""; public float x0, x1, z0, z1; public int across, deep; public float[] heights = Array.Empty<float>(); }

        private sealed class House
        {
            public HouseEntry Entry = null!;
            public int Number;
            public Vector3 Place;
            public Quaternion Turn;
            /// <summary>Middle of the door, to the right of the middle of the front.</summary>
            public float Along;
            public bool WantsDoor, WantsShut, IsNear;
            public float Door, Shut, DrawnShut = -1;
            public Transform? Leaf;
            public GameObject? Dark, Boards;
            public Mesh? BoardMesh;
        }

        private sealed class Stall { public GameObject Cover = null!; public Transform Place = null!; public bool WantsCover; public float Covered; }

        private readonly Transform _root;
        private readonly SoundBoard _sound;
        private readonly Material _board, _dark, _cloth;
        private readonly List<House> _houses = new List<House>();
        private readonly List<Stall> _stalls = new List<Stall>();
        private readonly List<Mesh> _made = new List<Mesh>();
        private readonly Shape _shape = new Shape();
        private readonly MeshBuffer _buffer = new MeshBuffer();
        private bool _isTold;

        private TownParts(Transform parent, SoundBoard sound, File file, TownPlan plan, Material board, Material dark, Material cloth)
        {
            _sound = sound; _board = board; _dark = dark; _cloth = cloth;
            _root = new GameObject("Doors, shutters and stalls").transform;
            _root.SetParent(parent, false);
            var houses = new Dictionary<string, HouseEntry>(StringComparer.Ordinal);
            foreach (HouseEntry h in file.houses) houses[h.id] = h;
            foreach (HouseDoor d in plan.Houses)
            {
                if (!houses.TryGetValue(d.House.Id, out HouseEntry? entry)) continue;
                _houses.Add(new House { Entry = entry, Number = d.Number, Place = PointOf(d.House), Turn = Quaternion.Euler(0, Space.Yaw(d.House.Yaw), 0), Along = -(float)d.Along });
            }
            var stalls = new Dictionary<string, StallEntry>(StringComparer.Ordinal);
            foreach (StallEntry s in file.stalls) stalls[s.id] = s;
            for (int i = 0; i < plan.Stalls.Count; i++)
            {
                Placement p = plan.Stalls[i].Stall;
                var stall = new Stall();
                _stalls.Add(stall);
                if (!stalls.TryGetValue(p.Id, out StallEntry? e) || e.heights.Length != e.across * e.deep || e.across < 2 || e.deep < 2) continue;
                TownShapes.Cover(_shape, e.x0, e.x1, e.z0, e.z1, e.across, e.deep, e.heights, i);
                stall.Cover = Hang("Cover", _buffer.Make(_shape, _made), _cloth, _root);
                stall.Place = stall.Cover.transform;
                stall.Place.SetPositionAndRotation(PointOf(p), Quaternion.Euler(0, Space.Yaw(p.Yaw), 0));
                stall.Cover.SetActive(false);
            }
        }

        /// <summary>Null when the world has no such parts, as in a bare one.</summary>
        public static TownParts? Create(Transform parent, PlayAssets assets, SoundBoard sound, WorldMap map)
        {
            Material? board = assets.Material("town_board"), dark = assets.Material("town_dark"), cloth = assets.Material("town_cloth");
            if (assets.town == null || board == null || dark == null || cloth == null || NightWorld.Current == null) return null;
            return new TownParts(parent, sound, JsonUtility.FromJson<File>(assets.town.text), TownPlan.Of(map), board, dark, cloth);
        }

        private static Vector3 PointOf(Placement p) => Space.Point(p.X, p.Y, p.Z);

        public void Tell(TownState state)
        {
            foreach (House h in _houses) { h.WantsDoor = state.Doors[h.Number] && !h.Entry.isOpen; h.WantsShut = !state.Shutters[h.Number]; }
            for (int i = 0; i < _stalls.Count; i++) _stalls[i].WantsCover = !state.Stalls[i];
            _isTold = true;
        }

        /// <summary>Doors that the crowd goes through. Nobody tells of those.</summary>
        public ICollection<int>? Also { get; set; }

        public void Step(Vector3 player, float dt)
        {
            if (!_isTold) return;
            foreach (House h in _houses)
            {
                float d = (h.Place - player).sqrMagnitude;
                bool near = d < Reach * Reach, watched = near && h.IsNear && d < Watched * Watched;
                if (!near) { if (h.IsNear) Hide(h); continue; }
                h.IsNear = true;
                StepShutters(h, watched, dt);
                StepDoor(h, watched, dt);
            }
            foreach (Stall s in _stalls) StepStall(s, (s.Place == null ? 0 : (s.Place.position - player).sqrMagnitude) < Watched * Watched, dt);
        }

        private void Hide(House h)
        {
            h.IsNear = false; h.Door = 0; h.Shut = 0; h.DrawnShut = -1;
            if (h.Leaf != null) { h.Leaf.gameObject.SetActive(false); h.Dark!.SetActive(false); }
            if (h.Boards != null) h.Boards.SetActive(false);
        }

        private void StepShutters(House h, bool watched, float dt)
        {
            if (h.Entry.panes.Length == 0) return;
            float to = h.WantsShut ? 1 : 0;
            bool moved = h.Shut != to;
            h.Shut = watched ? Mathf.MoveTowards(h.Shut, to, dt / ShutterTime) : to;
            if (h.Shut == h.DrawnShut) return;
            h.DrawnShut = h.Shut;
            TownShapes.Shutters(_shape, h.Entry.panes, Mathf.SmoothStep(0, 1, h.Shut), h.Number);
            if (h.Boards == null)
            {
                if (h.Shut <= 0) return;
                h.BoardMesh = _buffer.Make(_shape, _made);
                h.BoardMesh.MarkDynamic();
                h.Boards = Hang("Boards", h.BoardMesh, _board, _root);
                h.Boards.transform.SetPositionAndRotation(h.Place, h.Turn);
            }
            else if (h.Shut > 0) _buffer.Fill(h.BoardMesh!, _shape);
            h.Boards.SetActive(h.Shut > 0);
            if (watched && moved && h.Shut == 1) _sound.PlayLayer(new Layer("impact_wood", 0.22, 1.25), h.Place + h.Turn * new Vector3(h.Entry.panes[0], 1.6f, h.Entry.panes[4]), 1);
        }

        private void StepDoor(House h, bool watched, float dt)
        {
            bool wants = h.WantsDoor || (Also != null && !h.Entry.isOpen && Also.Contains(h.Number));
            float to = wants ? 1 : 0;
            if (h.Door == to && (h.Leaf == null || h.Leaf.gameObject.activeSelf == h.Door > 0)) return;
            bool wasShut = h.Door <= 0;
            h.Door = watched ? Mathf.MoveTowards(h.Door, to, dt / DoorTime) : to;
            if (h.Leaf == null) MakeDoor(h);
            h.Leaf!.gameObject.SetActive(h.Door > 0); h.Dark!.SetActive(h.Door > 0);
            // It falls shut faster than it was pushed open.
            float open = wants ? Mathf.SmoothStep(0, 1, h.Door) : h.Door * h.Door;
            h.Leaf.localRotation = Quaternion.Euler(0, open * Swing, 0);
            if (!watched) return;
            Vector3 at = h.Dark.transform.position + Vector3.up;
            if (wasShut && h.Door > 0) _sound.PlayLayer(new Layer("impact_wood", 0.1, 1.5), at, 1);
            else if (h.Door <= 0) _sound.PlayLayer(new Layer("impact_wood", 0.34, 0.72), at, 1);
        }

        private void MakeDoor(House h)
        {
            HouseEntry e = h.Entry;
            float w = e.doorWidth - 0.03f, height = e.doorHeight;
            // Straight in front of the door that belongs to the mesh, with its nails and its ring behind the dark.
            Vector3 middle = new Vector3(h.Along, 0.14f, e.doorDepth + 0.062f);
            TownShapes.Dark(_shape, w, height);
            h.Dark = Hang("Doorway", _buffer.Make(_shape, _made), _dark, _root);
            h.Dark.transform.SetPositionAndRotation(h.Place + h.Turn * middle, h.Turn);
            TownShapes.Leaf(_shape, w, height, h.Number);
            // From the street, +X is on the left. There the leaf hangs, and it swings out, because the wall behind it is whole.
            var hinge = new GameObject("Door").transform;
            hinge.SetParent(h.Dark.transform, false);
            hinge.localPosition = new Vector3(w / 2, 0, 0.03f);
            Hang("Leaf", _buffer.Make(_shape, _made), _board, hinge);
            h.Leaf = hinge;
        }

        private void StepStall(Stall s, bool watched, float dt)
        {
            if (s.Cover == null) return;
            float to = s.WantsCover ? 1 : 0;
            if (s.Covered == to) return;
            s.Covered = watched ? Mathf.MoveTowards(s.Covered, to, dt / CoverTime) : to;
            s.Cover.SetActive(s.Covered > 0);
            // It is drawn over the goods from the back, and lifted a little on its way.
            float k = Mathf.SmoothStep(0, 1, s.Covered);
            s.Place.localScale = new Vector3(1, 1 + (1 - k) * 0.12f, Mathf.Max(0.02f, k));
            if (watched && s.Covered == to) _sound.PlayLayer(new Layer("cloth_move", 1, 0.8), s.Place.position + Vector3.up, 1);
        }

        private static GameObject Hang(string name, Mesh mesh, Material material, Transform parent)
        {
            var o = new GameObject(name);
            o.transform.SetParent(parent, false);
            o.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = o.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.On;
            r.motionVectorGenerationMode = MotionVectorGenerationMode.Object;
            return o;
        }

        public void Dispose()
        {
            foreach (Mesh m in _made) UnityEngine.Object.Destroy(m);
            if (_root != null) UnityEngine.Object.Destroy(_root.gameObject);
        }

        /// <summary>Hands shapes to Unity without garbage after the first few.</summary>
        private sealed class MeshBuffer
        {
            private readonly List<Vector3> _points = new List<Vector3>(), _normals = new List<Vector3>();
            private readonly List<Vector2> _uvs = new List<Vector2>();
            private readonly List<Color> _tints = new List<Color>();

            public Mesh Make(Shape s, List<Mesh> made)
            {
                var m = new Mesh { name = "Town", hideFlags = HideFlags.DontSave };
                made.Add(m);
                Fill(m, s);
                return m;
            }

            public void Fill(Mesh m, Shape s)
            {
                _points.Clear(); _normals.Clear(); _uvs.Clear(); _tints.Clear();
                for (int i = 0; i < s.Points.Count; i++)
                {
                    System.Numerics.Vector3 p = s.Points[i], n = s.Normals[i], t = s.Tints[i];
                    _points.Add(new Vector3(p.X, p.Y, p.Z)); _normals.Add(new Vector3(n.X, n.Y, n.Z)); _uvs.Add(new Vector2(s.Uvs[i].X, s.Uvs[i].Y)); _tints.Add(new Color(t.X, t.Y, t.Z, 1));
                }
                m.Clear();
                m.SetVertices(_points); m.SetNormals(_normals); m.SetUVs(0, _uvs); m.SetColors(_tints); m.SetTriangles(s.Triangles, 0);
                m.RecalculateTangents();
                m.RecalculateBounds();
            }
        }
    }
}
