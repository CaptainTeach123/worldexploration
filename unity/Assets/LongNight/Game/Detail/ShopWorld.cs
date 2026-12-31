#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Rules;
using LongNight.World;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;

namespace LongNight.Detail
{
    /// <summary>
    /// What changes in the shops: their goods, which are taken from the tables of the rules, their doors and window flaps,
    /// which follow the hours that the server tells, and their light. Walls and furniture stand in the scene like everything
    /// else. Nothing of a shop exists until somebody comes near, and all of it is switched off when they have gone.
    /// </summary>
    [RequireComponent(typeof(NightWorld)), DefaultExecutionOrder(55)]
    public sealed class ShopWorld : MonoBehaviour
    {
        /// <summary>Metres from the middle of a room at which it is brought to life, and at which it is put away again.</summary>
        private const float Comes = 27, Goes = 32;
        /// <summary>Seconds that doors and flaps take, and how far the leaves swing into the room. The rules have a solid for each where it then stands (ShopRooms.cs).</summary>
        private const float Opens = 1.4f, Swing = 90;
        /// <summary>From the numbers of the file to candela at the exposure of the night, as for lamps. By day the eye is closed further, and a room has to be as many times brighter to look the same.</summary>
        private const float Brightness = 3.3f, NightExposure = 1.4f, ShareOfDay = 0.85f;

        [SerializeField] private TextAsset file = null!;
        [SerializeField] private GameObject[] things = Array.Empty<GameObject>();

        private sealed class Shop
        {
            public ShopEntry Entry = null!;
            public ShopId Id;
            public Vector3 Middle;
            public Quaternion Turn;
            public Transform? Root;
            public Transform? Left, Right, Low, High, Wheel;
            public readonly List<GameObject> Outside = new List<GameObject>(), Rare = new List<GameObject>();
            public Transform?[] Swings = Array.Empty<Transform?>();
            public Light[] Lights = Array.Empty<Light>();
            public bool IsOpen, IsNear;
            /// <summary>0 shut, 1 open. Below 0 before anything was told.</summary>
            public float Open = -1;
            public float NextSound;
        }

        private readonly Dictionary<string, GameObject> _things = new Dictionary<string, GameObject>(StringComparer.Ordinal);
        private Shop[] _shops = Array.Empty<Shop>();
        private NightWorld _world = null!;
        private bool _showsRare;

        /// <summary>For the builder of the scene.</summary>
        public void Assign(TextAsset table, GameObject[] prefabs) { file = table; things = prefabs; }

        private void Start()
        {
            _world = GetComponent<NightWorld>();
            if (_world.Library == null || file == null) { enabled = false; return; }
            foreach (GameObject t in things) if (t != null) _things[t.name] = t;
            ShopEntry[] entries = JsonUtility.FromJson<ShopFile>(file.text).shops;
            _shops = new Shop[entries.Length];
            for (int i = 0; i < entries.Length; i++)
            {
                if (!Enum.TryParse(entries[i].shop, out ShopId id)) Debug.LogWarning($"[Long Night] World/shops.json names a shop that the rules do not know: {entries[i].shop}.", this);
                _shops[i] = new Shop { Entry = entries[i], Id = id, Middle = DetailFile.Point(entries[i].middle), Turn = Quaternion.Euler(0, entries[i].yaw, 0) };
            }
            _world.ShopsTold += Told;
            _world.GoodsAt = GoodsAt;
            _world.TellAgain();
        }

        private void OnDestroy()
        {
            if (_world == null) return;
            _world.ShopsTold -= Told;
            _world.GoodsAt = null;
        }

        /// <summary>The goods on the shelf that somebody stands before: within an arm's length and a half, and the nearest of all.</summary>
        private Goods? GoodsAt(ShopId id, Vector3 at)
        {
            foreach (Shop s in _shops)
            {
                if (s.Id != id) continue;
                IReadOnlyList<Goods> goods = Shops.StockOf(id, _showsRare ? CallingId.Merchant : CallingId.Soldier);
                Goods? nearest = null;
                float least = 1.35f * 1.35f;
                foreach (ShopSlot q in s.Entry.slots)
                {
                    if (q.n < 0 || q.n >= goods.Count) continue;
                    float x = q.position[0] - at.x, z = q.position[2] - at.z, y = q.position[1] - at.y - 1.1f, d = x * x + z * z + y * y * 0.3f;
                    if (d < least) { least = d; nearest = goods[q.n]; }
                }
                return nearest;
            }
            return null;
        }

        private void Told(Marks open)
        {
            foreach (Shop s in _shops)
            {
                bool now = open[(int)s.Id];
                if (now != s.IsOpen && s.IsNear && !s.Entry.isOpen) _world.Sound("impact_wood", now ? 0.24f : 0.42f, now ? 1.15f : 0.7f, DetailFile.Point(s.Entry.door.step) + Vector3.up);
                s.IsOpen = now;
            }
        }

        private void LateUpdate()
        {
            Vector3 player = _world.Focus;
            float dt = Time.deltaTime;
            if (_showsRare != _world.ShowsRare) { _showsRare = _world.ShowsRare; foreach (Shop s in _shops) foreach (GameObject g in s.Rare) g.SetActive(_showsRare); }
            foreach (Shop s in _shops)
            {
                Vector3 to = s.Middle - player;
                float away = Mathf.Sqrt(to.x * to.x + to.z * to.z);
                bool near = away < (s.IsNear ? Goes : Comes);
                if (near != s.IsNear)
                {
                    s.IsNear = near;
                    if (near && s.Root == null) Furnish(s);
                    s.Root!.gameObject.SetActive(near);
                    // Whoever comes from afar finds the door as it is, and does not see it move.
                    if (near) s.Open = -1;
                }
                if (!near) continue;
                MoveDoor(s, dt);
                if (s.Wheel != null) s.Wheel.localRotation *= Quaternion.Euler(0, dt * (s.IsOpen ? 9 : 0), 0);
                for (int i = 0; i < s.Swings.Length; i++)
                    if (s.Swings[i] is Transform hung) { float t = Time.time * 1.7f + i * 2.1f + (int)s.Id, lean = s.Entry.swings[i].lean; hung.localRotation = Quaternion.Euler(Mathf.Sin(t) * lean, 0, Mathf.Sin(t * 0.83f + 1) * lean); }
                Shine(s, away);
                Murmur(s, away);
            }
        }

        private void Furnish(Shop s)
        {
            ShopEntry e = s.Entry;
            Transform root = new GameObject(e.shop).transform;
            root.SetParent(transform, false);
            s.Root = root;
            // The common goods come first, and then the rare, as in the tables.
            IReadOnlyList<Goods> goods = Shops.StockOf(s.Id, CallingId.Merchant);
            foreach (ShopSlot slot in e.slots)
            {
                // Single pieces of a day will be laid out here: see Shops.OddPieces.
                if (slot.n < 0 || slot.n >= goods.Count) continue;
                Goods g = goods[slot.n];
                GameObject? thing = Put(root, WareOf(g), DetailFile.Point(slot.position), Quaternion.Euler(0, slot.yaw, 0) * (g.IsWeapon && !slot.hangs ? Quaternion.Euler(90, 0, 0) : Quaternion.identity), slot.scale);
                if (thing == null) continue;
                if (slot.outside) s.Outside.Add(thing);
                if (Shops.IsRare(s.Id, g)) { s.Rare.Add(thing); thing.SetActive(_showsRare); }
            }
            if (!e.isOpen)
            {
                s.Left = Hinge(root, $"shopleaf_{e.key}_l", e.door.left, s.Turn);
                s.Right = Hinge(root, $"shopleaf_{e.key}_r", e.door.right, s.Turn);
                if (e.flaps.hasWindow) { s.Low = Hinge(root, $"shoplow_{e.key}", e.flaps.low, s.Turn); s.High = Hinge(root, $"shophigh_{e.key}", e.flaps.high, s.Turn); }
            }
            if (s.Id == ShopId.Chandler) s.Wheel = Hinge(root, "shopwheel", new[] { s.Entry.position[0], s.Entry.position[1] + 1.95f, s.Entry.position[2] }, s.Turn, new Vector3(1.9f, 0, -0.55f));
            s.Swings = new Transform?[e.swings.Length];
            for (int i = 0; i < s.Swings.Length; i++) s.Swings[i] = Hinge(root, e.swings[i].part, e.swings[i].position, s.Turn);
            s.Lights = new Light[e.lights.Length];
            for (int i = 0; i < s.Lights.Length; i++) s.Lights[i] = Lamp(root, e.lights[i]);
        }

        /// <summary>The mesh of an item is one small arrangement of it. Weapons lie there as they are carried.</summary>
        private string WareOf(Goods g) => _things.ContainsKey("ware_" + g.Name) ? "ware_" + g.Name : g.Name;

        private GameObject? Put(Transform parent, string name, Vector3 at, Quaternion turn, float scale)
        {
            if (!_things.TryGetValue(name, out GameObject? prefab)) { Debug.LogWarning($"[Long Night] No mesh for {name} in a shop.", this); return null; }
            GameObject o = Instantiate(prefab, at, turn, parent);
            o.transform.localScale = Vector3.one * scale;
            // Whatever comes and goes must not be drawn into the shadows that lamps keep.
            foreach (MeshRenderer r in o.GetComponentsInChildren<MeshRenderer>(true)) { r.staticShadowCaster = false; r.motionVectorGenerationMode = MotionVectorGenerationMode.Object; }
            return o;
        }

        /// <summary>Something that turns about its own origin.</summary>
        private Transform? Hinge(Transform root, string name, float[] at, Quaternion turn, Vector3 aside = default)
        {
            var frame = new GameObject(name).transform;
            frame.SetParent(root, false);
            frame.SetPositionAndRotation(DetailFile.Point(at) + turn * aside, turn);
            GameObject? o = Put(frame, name, frame.position, turn, 1);
            return o == null ? null : o.transform;
        }

        private static Light Lamp(Transform root, ShopLight from)
        {
            var o = new GameObject("Light") { hideFlags = HideFlags.DontSave };
            o.transform.SetParent(root, false);
            o.transform.position = DetailFile.Point(from.position);
            Light l = o.AddComponent<Light>();
            l.type = LightType.Point; l.lightUnit = LightUnit.Candela; l.shadows = LightShadows.None;
            l.color = new Color(from.color[0], from.color[1], from.color[2]); l.range = from.radius;
            HDAdditionalLightData d = o.AddComponent<HDAdditionalLightData>();
            d.affectsVolumetric = true; d.volumetricDimmer = 0.25f;
            // Whoever stands in the room is lit as well as the room. See DrawLayers.
            d.SetLightLayer((UnityEngine.Rendering.HighDefinition.RenderingLayerMask)DrawLayers.All, (UnityEngine.Rendering.HighDefinition.RenderingLayerMask)DrawLayers.All);
            return l;
        }

        private void MoveDoor(Shop s, float dt)
        {
            float to = s.IsOpen ? 1 : 0;
            if (s.Open == to) return;
            s.Open = s.Open < 0 ? to : Mathf.MoveTowards(s.Open, to, dt / Opens);
            // First the door, and then the window. Shut again in the other order.
            float door = Mathf.SmoothStep(0, 1, s.Open * 1.6f), window = Mathf.SmoothStep(0, 1, s.Open * 1.6f - 0.6f);
            if (s.Left != null) s.Left.localRotation = Quaternion.Euler(0, -Swing * door, 0);
            if (s.Right != null) s.Right.localRotation = Quaternion.Euler(0, Swing * door, 0);
            if (s.Low != null) s.Low.localRotation = Quaternion.Euler(-90 * (1 - window), 0, 0);
            if (s.High != null) s.High.localRotation = Quaternion.Euler(Mathf.Lerp(90, -90, window), 0, 0);
            foreach (GameObject g in s.Outside) { bool on = window > 0.97f; if (g.activeSelf != on && (!on || !s.Rare.Contains(g) || _showsRare)) g.SetActive(on); }
        }

        private void Shine(Shop s, float away)
        {
            float near = Mathf.Clamp01((Goes - away) / 5), day = Mathf.Pow(2, Mathf.Max(0, _world.Look.ev - NightExposure) * ShareOfDay);
            // Shut, a shop keeps the glow of its last embers.
            float lit = Mathf.Lerp(0.16f, 1, Mathf.Max(0, s.Open));
            for (int i = 0; i < s.Lights.Length; i++)
            {
                Light l = s.Lights[i];
                float waver = 0.9f + 0.2f * Mathf.PerlinNoise(Time.time * (i == 0 ? 4.3f : 1.7f), i * 5.1f + (int)s.Id * 2.3f);
                l.intensity = s.Entry.lights[i].intensity * Brightness * day * near * lit * waver;
                bool on = l.intensity > 0.05f;
                if (l.enabled != on) l.enabled = on;
            }
        }

        /// <summary>Each room has a small sound of its own, heard by whoever is in it.</summary>
        private void Murmur(Shop s, float away)
        {
            if (away > 6 || Time.time < s.NextSound) return;
            if (s.NextSound > 0)
            {
                Vector3 at = s.Middle + new Vector3(Mathf.Sin(Time.time * 3.1f), 1, Mathf.Cos(Time.time * 2.3f)) * 1.6f;
                switch (s.Id)
                {
                    // Something drips, a log settles, coins are counted twice.
                    case ShopId.Apothecary: _world.Sound("step_wet", 0.10f, 2.1f, at); break;
                    case ShopId.Chandler: _world.Sound("step_wet", 0.07f, 1.3f, at); break;
                    case ShopId.Pawnbroker: if (s.IsOpen) _world.Sound("coin", 0.12f, 0.9f, at); break;
                    case ShopId.Merchant: if (s.IsOpen) _world.Sound("cloth_move", 0.35f, 0.8f, at); break;
                    case ShopId.Smith: break;
                    default: _world.Sound("impact_wood", 0.05f, 0.62f, at); break;
                }
            }
            s.NextSound = Time.time + (s.Id == ShopId.Apothecary || s.Id == ShopId.Chandler ? 2.6f + 1.8f * Mathf.PerlinNoise(Time.time, 3) : UnityEngine.Random.Range(6f, 15f));
        }
    }
}
