#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Contracts;
using LongNight.Motion;
using UnityEngine;

namespace LongNight.Characters
{
    /// <summary>Makes people and beasts. The game finds it by its method <see cref="Load"/>.</summary>
    public sealed class CharacterFactory : ICharacterFactory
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
            string model = Models.Of(kind, look, out int number), trade = kind == "npc" ? Models.TradeOf(number) : "";
            if (!_models.TryGetValue(model, out CharacterLibrary.Model? m)) { Tell($"There is no model for {kind} {look}. Choose Long Night > Build Everything."); foreach (CharacterLibrary.Model any in _models.Values) { m = any; model = any.kind; break; } }
            GameObject body = UnityEngine.Object.Instantiate(m!.prefab!); body.name = $"{model} {seed}";
            var figure = Figures.Make(model, kind == "npc" ? number * 7 + seed : seed, _rigs, _clips); if (figure is Humanoid h) h.Trade = trade;
            if (m.dyes.Length > 0 && kind == "npc") foreach (SkinnedMeshRenderer r in body.GetComponentsInChildren<SkinnedMeshRenderer>(true)) r.sharedMaterial = m.dyes[number * 47 % 17 % m.dyes.Length];
            float scale = kind == "npc" ? Models.SizeOf(number) : 1; BoneBinding? bones = BoneBinding.Make(body, figure.Bones, out string problem); if (bones != null && scale < 1) bones.Bone(figure.Bones.Rig.Of("Head")).localScale = Vector3.one * 1.22f; // The head of a child is large for its body.
            if (bones == null) Tell($"{model} stands still, because {problem}. Select Assets/LongNight/Art/Characters/{model}.fbx, choose Reimport, and then Long Night > Build Everything.");
            return new CharacterView(body, figure, bones, _ground, this, kind == "npc" && (number == 5 || number == 6) ? "spear" : "", scale, kind == "npc", seed);
        }

        internal bool TryGear(string name, out CharacterLibrary.Gear gear) => _gear.TryGetValue(name, out gear!);
        internal int Layer => _library.layer;
        private Camera? _camera; private int _cameraFrame = -1;
        /// <summary>The camera, looked up once in a frame for everybody.</summary>
        internal Transform? Eye { get { if (_cameraFrame != Time.frameCount) { _cameraFrame = Time.frameCount; _camera = Camera.main; } return _camera != null ? _camera.transform : null; } }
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
            if (number == 1 || number == 5 || number == 6) return "guard";
            if (IsChild(number)) return number % 2 == 0 ? "townsman" : "townswoman";
            return number == 2 || number == 9 || (number >= 20 && (number % 5 == 1 || number % 5 == 3)) ? "townswoman" : "townsman";
        }

        /// <summary>Looks 60 to 65 are children. See LongNight.Rules.PersonInfo.</summary>
        public static bool IsChild(int look) => look >= 60 && look <= 65;
        /// <summary>Height against a grown person: from about five years to eleven.</summary>
        public static float SizeOf(int look) => IsChild(look) ? 0.62f + 0.025f * (look - 60) : 1;

        /// <summary>What a townsperson does with their hands when the rules name nothing. The numbers are those of LongNight.Rules.People.</summary>
        public static string TradeOf(int look) => look switch { 1 => "guard", 5 => "guard", 6 => "guard", 7 => "priest", _ => "" };
    }
}
