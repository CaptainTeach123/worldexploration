#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Contracts;
using LongNight.Motion;
using UnityEngine;

namespace LongNight.Characters
{
    /// <summary>Makes people and beasts. The game finds it by its method <see cref="Load"/>.</summary>
    public sealed class CharacterFactory : ICharacterFactory, IGearSource
    {
        private readonly CharacterLibrary _library;
        private readonly Dictionary<string, Skeleton> _rigs;
        private readonly ClipSet[] _clips;
        private readonly WorldGround _ground = new WorldGround();
        private readonly Dictionary<string, CharacterLibrary.Model> _models = new Dictionary<string, CharacterLibrary.Model>();
        private readonly Dictionary<string, CharacterLibrary.Gear> _gear = new Dictionary<string, CharacterLibrary.Gear>();
        private readonly HashSet<string> _told = new HashSet<string>();

        private CharacterFactory(CharacterLibrary library)
        {
            _library = library; _rigs = Skeleton.ReadAll(library.rigs!.text); _clips = ClipSet.ReadAll(library.motion!.bytes);
            foreach (CharacterLibrary.Model m in library.models) if (m.prefab != null) _models[m.kind] = m;
            foreach (CharacterLibrary.Gear g in library.gear) if (g.mesh != null) _gear[g.name] = g;
            MoveTimes.Connect();
        }

        /// <summary>Returns null, with a message that says what to do, when the characters have not been built yet.</summary>
        public static CharacterFactory? Load()
        {
            var library = Resources.Load<CharacterLibrary>(CharacterLibrary.Location);
            if (library == null || library.rigs == null || library.motion == null || library.models.Count == 0)
            {
                Debug.LogError("[Long Night] The characters have not been built. Choose Long Night > Build Everything, and wait until the console says that it is done.");
                return null;
            }
            try { return new CharacterFactory(library); }
            catch (Exception e) { Debug.LogError($"[Long Night] The characters cannot be read: {e.Message}"); return null; }
        }

        /// <param name="kind">"player", "npc", the name of a beast, or the name of a model.</param>
        /// <param name="look">The calling of a player, or the number of a townsperson's look.</param>
        public ICharacterView Create(string kind, string look, int seed)
        {
            bool town = kind == "npc"; string model = Models.Of(kind, look, out int number), trade = town ? Models.TradeOf(number) : ""; Cast cast = Cast.Of(number, seed);
            if (!_models.TryGetValue(model, out CharacterLibrary.Model? m)) { Tell($"There is no model for {kind} {look}. Choose Long Night > Build Everything."); foreach (CharacterLibrary.Model any in _models.Values) { m = any; model = any.kind; break; } }
            GameObject body = UnityEngine.Object.Instantiate(m!.prefab!); body.name = $"{model} {seed}";
            var figure = Figures.Make(model, kind == "npc" ? number * 7 + seed : seed, _rigs, _clips); if (figure is Humanoid h) { h.Trade = trade; h.Wears = town ? cast.Wears : ""; }
            // The second layer is that of the light which draws the edges of people. See Game/World/Atmosphere.cs.
            foreach (SkinnedMeshRenderer r in body.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { r.renderingLayerMask |= 1u << 1; if (town && model == cast.Body) r.sharedMaterial = Dyed(r.sharedMaterial, cast); }
            float scale = town ? cast.Stature : 1; BoneBinding? bones = BoneBinding.Make(body, figure.Bones, out string problem); if (bones != null && town) Build(bones, figure.Bones.Rig, cast);
            if (bones == null) Tell($"{model} stands still, because {problem}. Select Assets/LongNight/Art/Characters/{model}.fbx, choose Reimport, and then Long Night > Build Everything.");
            return new CharacterView(body, figure, bones, _ground, this, kind == "npc" && (number == 5 || number == 6) ? "spear" : "", scale, kind == "npc", seed, town && Cast.IsNameless(number));
        }

        public Transform? Make(string gear, Transform parent)
        {
            if (!TryGear(gear, out CharacterLibrary.Gear g)) { Tell($"There is no model for \"{gear}\". Choose Long Night > Build Everything."); return null; }
            var o = new GameObject(gear) { layer = Layer }; o.transform.SetParent(parent, false); o.AddComponent<MeshFilter>().sharedMesh = g.mesh;
            MeshRenderer r = o.AddComponent<MeshRenderer>(); r.sharedMaterials = g.materials; r.motionVectorGenerationMode = MotionVectorGenerationMode.Object; return o.transform;
        }

        private readonly Dictionary<(string, int, int), Material> _dyed = new Dictionary<(string, int, int), Material>();

        /// <summary>One material for each body in each pair of dyes. A property block in its place would break the batches of HDRP.</summary>
        private Material Dyed(Material plain, in Cast cast)
        {
            (string, int, int) key = (cast.Body, cast.First, cast.Second); if (_dyed.TryGetValue(key, out Material? known) && known != null) return known;
            var made = new Material(plain) { name = $"{plain.name} {cast.First:x6} {cast.Second:x6}", hideFlags = HideFlags.DontSave };
            if (made.HasProperty("_DyeA")) { if (cast.First >= 0) made.SetColor("_DyeA", Dye(cast.First, 1)); if (cast.Second >= 0) made.SetColor("_DyeB", Dye(cast.Second, cast.Body == "cook" ? 0.5f : 1)); }
            _dyed[key] = made; return made;
        }

        /// <summary>The table names colours as they look on fresh cloth. Nothing in this town is fresh.</summary>
        private static Color Dye(int rgb, float strength)
        {
            Color c = new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f).linear; float grey = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            c = (Color.Lerp(new Color(grey, grey, grey), c, 0.6f) * 0.6f).gamma; c.a = strength; return c;
        }

        /// <summary>Broad or narrow shoulders, a belly, the size of the head. Every bone below undoes it, and the motion never touches a scale, so it stays.</summary>
        private static void Build(BoneBinding bones, Skeleton rig, in Cast cast)
        {
            void Grow(string bone, float k, string below) { bones.Bone(rig.Of(bone)).localScale *= k; bones.Bone(rig.Of(below)).localScale /= k; }
            if (cast.Shoulders != 1) { Grow("LeftShoulder", cast.Shoulders, "LeftArm"); Grow("RightShoulder", cast.Shoulders, "RightArm"); }
            if (cast.Belly != 1) Grow("Spine02", cast.Belly, "Spine01");
            bones.Bone(rig.Of("Head")).localScale *= cast.Head;
        }

        internal bool TryGear(string name, out CharacterLibrary.Gear gear) => _gear.TryGetValue(name, out gear!);
        internal int Layer => _library.layer;
        private Camera? _camera; private int _cameraFrame = -1;
        /// <summary>The camera, looked up once in a frame for everybody.</summary>
        internal Transform? Eye
        {
            get
            {
                if (_cameraFrame == Time.frameCount) return _camera != null ? _camera.transform : null;
                _cameraFrame = Time.frameCount; _camera = Camera.main; if (_camera == null) return null;
                // Where the middle of the picture meets the ground on which the player stands, as far as anybody can tell from here.
                Transform t = _camera.transform; Vector3 ahead = t.forward; float away = ahead.y < -0.1f ? Mathf.Min(40, t.position.y - _floor > 0 ? (t.position.y - _floor) / -ahead.y : 18) : 18;
                Middle = t.position + ahead * away; Reach = Mathf.Max(14, away * 0.75f + 1); return t;
            }
        }
        /// <summary>The middle of the picture on the ground, and how far from it a shadow can still fall into the picture.</summary>
        internal Vector3 Middle { get; private set; }
        internal float Reach { get; private set; }
        private float _floor;
        /// <summary>The height of the ground, told by whoever stands on it.</summary>
        internal void StandsAt(float height) => _floor = height;
        /// <summary>Says a thing once.</summary>
        internal void Tell(string what) { if (_told.Add(what)) Debug.LogError("[Long Night] " + what); }
    }

    /// <summary>Which model belongs to whom.</summary>
    public static class Models
    {
        public static string Of(string kind, string look, out int number)
        {
            int.TryParse(look, out number); number = Math.Abs(number);
            if (kind == "player") return Style.Has(look) ? look : "soldier";
            if (kind != "npc") return kind;
            return Cast.Of(number, 0).Body;
        }

        /// <summary>What a townsperson does with their hands when the rules name nothing. The numbers are those of LongNight.Rules.People.</summary>
        public static string TradeOf(int look) => look switch { 1 => "guard", 5 => "guard", 6 => "guard", 7 => "priest", _ => "" };
    }
}
