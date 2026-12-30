#nullable enable
using System.Collections.Generic;
using LongNight.Rules;
using UnityEngine;

namespace LongNight.Play
{
    /// <summary>A small thing in the world: a fire, a ring of salt, something to gather or to read.</summary>
    internal sealed class Prop
    {
        private static readonly List<GameObject> s_found = new List<GameObject>();
        private static readonly Color Fire = new Color(1, 0.47f, 0.15f), Candle = new Color(1, 0.62f, 0.28f), Cold = new Color(0.55f, 0.72f, 1);

        private readonly GameObject _body;
        private readonly Glow? _glow;
        private readonly EntityKind _kind;
        private readonly string _name;
        private readonly int _seed;
        private float _flames, _age;

        public Prop(in EntityState e, Vector3 at, Transform parent, PlayAssets assets)
        {
            _kind = e.Kind; _name = e.Name ?? ""; _seed = e.Id;
            _body = Find(e, parent, assets);
            _body.name = $"{e.Kind} {e.Id}";
            Quaternion turn = Quaternion.Euler(0, Space.Yaw(e.Yaw), 0);
            _body.transform.SetPositionAndRotation(at, turn);
            switch (e.Kind)
            {
                case EntityKind.Fire: _glow = new Glow(_body.transform, Fire, 21, true, 1.1f, still: true) { Position = at + Vector3.up * 0.8f }; break;
                case EntityKind.Clue: _glow = new Glow(_body.transform, Candle, 5.5f, false) { Position = at + Vector3.up * 0.62f }; break;
                case EntityKind.Echo: _glow = new Glow(_body.transform, Cold, 6, false) { Position = at + Vector3.up * 1.4f }; break;
                case EntityKind.Sign: if (_name == "saint" || _name == "voice") _glow = new Glow(_body.transform, Candle, 5, false) { Position = at + Vector3.up * 0.4f }; break;
            }
        }

        /// <summary>The prefab of the catalogue, or something simple in its place that can still be recognised.</summary>
        private static GameObject Find(in EntityState e, Transform parent, PlayAssets assets)
        {
            string wanted;
            switch (e.Kind)
            {
                case EntityKind.Gather: wanted = "gather_" + e.Name; break;
                case EntityKind.Clue: wanted = "clue"; break;
                case EntityKind.Grave: wanted = "grave"; break;
                case EntityKind.Sign: wanted = e.Name == "warden" ? "stone" : e.Name == "saint" ? "sign_candles" : "sign_" + e.Name; break;
                case EntityKind.Reeds: wanted = "reeds"; break;
                case EntityKind.Grove: wanted = "gather_rowan"; break;
                default: wanted = e.Kind.Name(); break;
            }
            assets.Things(wanted, s_found);
            if (s_found.Count > 0) return Object.Instantiate(s_found[(e.Id & 0x7fffffff) % s_found.Count], parent);
            return Improvise(e, parent, assets);
        }

        private static GameObject Improvise(in EntityState e, Transform parent, PlayAssets assets)
        {
            var root = new GameObject();
            root.transform.SetParent(parent, false);
            Material? stone = assets.Material("plain_stone"), wax = assets.Material("plain_wax"), reed = assets.Material("plain_reed");
            var random = new System.Random(e.Id);
            float R(float a, float b) => a + (float)random.NextDouble() * (b - a);
            switch (e.Kind)
            {
                case EntityKind.Grave: Block(root, stone, new Vector3(0, 0.45f, 0), new Vector3(0.6f, 0.95f, 0.14f), 0); Block(root, stone, new Vector3(0, 0.04f, 0.75f), new Vector3(0.75f, 0.12f, 1.4f), 0); break;
                case EntityKind.Reeds: for (int i = 0; i < 90; i++) { float a = R(0, 6.283f), r = Mathf.Sqrt(R(0, 1)) * 6, h = R(0.9f, 1.9f); Block(root, reed, new Vector3(Mathf.Sin(a) * r, h / 2, Mathf.Cos(a) * r), new Vector3(0.03f, h, 0.03f), R(0, 360), R(-9, 9)); } break;
                case EntityKind.Sign when e.Name == "warden": Block(root, stone, new Vector3(0, 0.9f, 0), new Vector3(0.7f, 2f, 0.5f), 12, 5); break;
                case EntityKind.Sign when e.Name == "saint" || e.Name == "voice": for (int i = 0; i < 7; i++) Block(root, wax, new Vector3((i - 3) * 0.22f, R(0.04f, 0.09f), R(-0.06f, 0.06f)), new Vector3(0.05f, R(0.08f, 0.18f), 0.05f), 0); break;
                default: break;
            }
            return root;
        }

        private static void Block(GameObject root, Material? material, Vector3 at, Vector3 size, float yaw, float lean = 0)
        {
            GameObject b = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(b.GetComponent<Collider>());
            b.transform.SetParent(root.transform, false);
            b.transform.localPosition = at; b.transform.localScale = size; b.transform.localRotation = Quaternion.Euler(lean, yaw, 0);
            if (material != null) b.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        public void Show(in EntityState e, Vector3 at, float yaw, Stage stage, float dt)
        {
            _age += dt;
            if (_kind == EntityKind.Bolt)
            {
                _body.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));
                return;
            }
            switch (_kind)
            {
                case EntityKind.Fire: Burn((float)(e.Light ?? 0), at, stage, dt); break;
                // Only a Professor sees what this leaf is worth, and only she is shown it.
                case EntityKind.Gather: if (_name == "yarrow" && stage.KnowsHerbs && Random.value < dt * 5) stage.Specks.Throw(Speck.Mote, at + Vector3.up * 0.25f, Vector3.up * 0.35f, 0.08f, 1, 0.045f, 1.9f, 0.35f); break;
                case EntityKind.Clue: _glow?.Step(4.5f, 0.2f, dt); break;
                case EntityKind.Echo: _glow?.Step(5, 0.5f, dt); if (Random.value < dt * 7) stage.Specks.Throw(Speck.Frost, at + Vector3.up, Vector3.up * 0.3f, 0.25f, 1, 0.05f, 1.4f, 0.7f); break;
                case EntityKind.Sign: _glow?.Step(4, 0.35f, dt); if (_name == "marrow" && Random.value < dt * 2) stage.Specks.Throw(Speck.Splash, at + Vector3.up * 0.5f, Vector3.down, 0.1f, 1, 0.02f, 0.5f, 0.3f); break;
                case EntityKind.Grove: if (Random.value < dt * 5) stage.Specks.Throw(Speck.Leaf, at + Vector3.up * 1.6f, Vector3.down * 0.3f, 0.4f, 1, 0.09f, 1.8f, 2.4f); break;
                case EntityKind.Reeds: if (_age < 1.2f) _body.transform.localScale = new Vector3(1, Mathf.SmoothStep(0.02f, 1, _age / 1.2f), 1); break;
                case EntityKind.Ward: if (_age < 0.6f && Random.value < dt * 60) { float a = Random.value * 6.283f; stage.Specks.Throw(Speck.Dust, at + new Vector3(Mathf.Sin(a), 0.03f, Mathf.Cos(a)) * 5.2f, Vector3.up * 0.2f, 0.1f, 1, 0.12f, 0.7f); } break;
            }
        }

        private void Burn(float fuel, Vector3 at, Stage stage, float dt)
        {
            // It keeps nearly its whole size until little is left.
            float k = Mathf.Clamp01(fuel * 2.4f);
            _glow!.Step(k <= 0 ? 0 : 9 + 19 * k, 0.3f, dt);
            if (k <= 0) { if (_age < 100000 && Random.value < dt * 1.5f) stage.Specks.Throw(Speck.Dust, at + Vector3.up * 0.2f, Vector3.up * 0.5f, 0.1f, 1, 0.3f, 2, 0.1f); return; }
            stage.Sound.Loop(_seed, "fire_loop", at + Vector3.up * 0.4f, 0.45f + 0.55f * k);
            for (_flames += dt * (16 + 20 * k); _flames > 1; _flames--)
                stage.Specks.Throw(Speck.Flame, at + Vector3.up * 0.14f, Vector3.up * (0.7f + 0.8f * k), 0.12f, 1, 0.42f + 0.34f * k, 0.55f, 0.2f);
            if (Random.value < dt * 6 * k) stage.Specks.Throw(Speck.Ember, at + Vector3.up * 0.5f, Vector3.up * 1.3f, 0.45f, 1, 0.03f, 1.8f, 0.2f);
            if (Random.value < dt * 3) stage.Specks.Throw(Speck.Dust, at + Vector3.up * 1.2f, Vector3.up * 0.9f, 0.15f, 1, 0.45f, 2.6f, 0.1f);
        }

        public void Dispose()
        {
            _glow?.Dispose();
            if (_body != null) Object.Destroy(_body);
        }
    }
}
