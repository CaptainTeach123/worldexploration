#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Contracts;
using UnityEngine;

namespace LongNight.Sound
{
    /// <summary>Everything that is heard. See <see cref="LayerTable"/> for what each name plays.</summary>
    public sealed class SoundBoard : MonoBehaviour, ISoundBoard
    {
        private const int Shots = 48;
        /// <summary>A loop that nobody asks for any more fades out after this many seconds.</summary>
        private const float Patience = 0.4f;

        private readonly List<Voice> _shots = new List<Voice>();
        private readonly Dictionary<int, Voice> _loops = new Dictionary<int, Voice>();
        private readonly Stack<Voice> _spareLoops = new Stack<Voice>();
        private readonly List<int> _done = new List<int>();
        private readonly Dictionary<string, Takes> _takes = new Dictionary<string, Takes>(StringComparer.Ordinal);
        private readonly HashSet<string> _reported = new HashSet<string>(StringComparer.Ordinal);
        private readonly System.Random _random = new System.Random();
        private readonly Ambience _ambience = new Ambience();
        private Voice?[] _beds = Array.Empty<Voice?>();
        private readonly List<Layer> _step = new List<Layer>();
        private Scatter _scatter = null!;
        private SoundLibrary _library = null!;
        private CueTable _table = new CueTable();
        private Desk _desk = null!;
        private Orchestra _orchestra = null!;
        private AudioReverbZone _room = null!;
        private Echo _echo;
        private SoundMood _mood;
        private Transform _ear = null!;
        private float _nextMuffle, _speakingUntil, _warningUntil;
        private Cue _told = new Cue("narration", Bus.Voice, 0.9, 0, 0, 0);
        private Cue _line = new Cue("say_line", Bus.Voice, 1, 26, 0, 0);

        /// <summary>How much of a sound at a point is hidden from the listener, from 0 to 1. Set by the game.</summary>
        public Func<Vector3, float>? Occlusion { get; set; }
        /// <summary>A panel is open. Sounds of the world step back.</summary>
        public bool Menu { get; set; }

        /// <param name="library">Null is allowed. Everything is then silent, with one warning.</param>
        public static SoundBoard Create(Transform parent, SoundLibrary? library)
        {
            var go = new GameObject("Sound");
            go.transform.SetParent(parent, false);
            var board = go.AddComponent<SoundBoard>();
            board.Begin(library);
            return board;
        }

        private void Begin(SoundLibrary? library)
        {
            if (library == null)
            {
                Debug.LogWarning("[Long Night] There is no sound library yet, so the game is silent. Choose Long Night > Build Everything.");
                library = ScriptableObject.CreateInstance<SoundLibrary>();
                _silent = true;
            }
            _library = library;
            var text = Resources.Load<TextAsset>("LongNight/cues");
            if (text == null) Debug.LogError("[Long Night] Resources/LongNight/cues.txt is missing, so nothing can be heard.");
            else
            {
                try { _table = CueTable.Parse(text.text); }
                catch (System.IO.InvalidDataException e) { Debug.LogError("[Long Night] " + e.Message); }
            }
            if (_table.TryGet("say_line", out Cue line)) _line = line;
            if (_table.TryGet("narration", out Cue told)) _told = told;
            _scatter = new Scatter(_random);
            _desk = new Desk(library.mixer);
            _orchestra = new Orchestra(transform, library, _table, _desk, Missing);

            _ear = new GameObject("Listener").transform;
            _ear.SetParent(transform, false);
            foreach (AudioListener other in FindObjectsByType<AudioListener>(FindObjectsSortMode.None)) other.enabled = false;
            _ear.gameObject.AddComponent<AudioListener>();
            _ear.gameObject.AddComponent<MasterLimiter>();
            _room = _ear.gameObject.AddComponent<AudioReverbZone>();
            _room.minDistance = 900; _room.maxDistance = 1000;
            _room.reverbPreset = AudioReverbPreset.User;
            _echo = Echo.Of("road", false);
            for (int i = 0; i < Shots; i++) _shots.Add(new Voice(transform, "Voice"));
            _beds = new Voice?[Ambience.Beds.Length];
        }
        private bool _silent;

        public void SetVolume(string slider, float value) => _desk.SetVolume(slider, value);
        public static IReadOnlyList<string> Sliders => Desk.Sliders;

        /// <summary>Where the ears are, and which way the screen looks.</summary>
        public void Listen(Vector3 at, float yaw) => _ear.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0));

        // --- One-shots ---

        public void Play(string cue, Vector3 at, float strength = 1)
        {
            if (cue.StartsWith("say_", StringComparison.Ordinal)) { Say(cue, at, strength); return; }
            foreach (Layer layer in LayerTable.Of(cue)) PlayLayer(layer, at, strength);
        }

        public void PlayAll(Layer[] layers, Vector3 at, float strength = 1) { foreach (Layer layer in layers) PlayLayer(layer, at, strength); }

        /// <summary>A sound of the interface, which has no place.</summary>
        public void Play(string cue) => Play(cue, Vector3.zero);

        public void Step(in Footfall foot, Vector3 at)
        {
            Footsteps.Layers(foot, _step);
            for (int i = 0; i < _step.Count; i++) PlayLayer(_step[i], at, 1);
        }

        public void PlayLayer(in Layer layer, Vector3 at, float strength)
        {
            if (!_table.TryGet(layer.Cue, out Cue cue)) { Missing(layer.Cue); return; }
            if (cue.Bus == Bus.Voice) _speakingUntil = Time.unscaledTime + 2;
            StartVoice(cue, cue.Name, layer, at, strength);
        }

        /// <summary>A recorded line. A line without a recording is only read.</summary>
        private void Say(string name, Vector3 at, float strength)
        {
            Voice? v = StartVoice(_line, name, new Layer(name), at, strength);
            if (v != null) _speakingUntil = Time.unscaledTime + v.Source.clip.length;
        }

        private readonly Cue _taunt = new Cue("taunt", Bus.Voice, 0.95, 34, 0, 0);

        /// <summary>
        /// A shade speaks: a voice, and the same words again a little later and lower, as if somebody stood behind it, after a
        /// tail that begins before them. The room is that of the place, and it opens as it comes nearer. Returns the seconds
        /// that it takes, or 0 when there is no recording or somebody else is speaking.
        /// </summary>
        /// <param name="isClear">False for whoever is not meant. They hear that something is said, and not what.</param>
        public float Taunt(string name, Vector3 at, bool isClear)
        {
            if (_library.Takes(name).Length == 0 || Time.unscaledTime < _speakingUntil) return 0;
            float strength = isClear ? 1 : 0.4f;
            PlayLayer(new Layer("blow_tail", 0.3, 0.45), at, strength);
            Voice? first = StartVoice(_taunt, name, new Layer(name, 0.9, 0.97, 0.24), at, strength), second = StartVoice(_taunt, name, new Layer(name, 0.42, 0.9, 0.29), at + Vector3.up * 0.4f, strength);
            if (first != null) first.Veil = isClear ? 0 : 0.92f;
            if (second != null) second.Veil = isClear ? 0.35f : 0.95f;
            if (first == null) return 0;
            float lasts = first.Source.clip.length + 0.5f;
            _speakingUntil = Time.unscaledTime + lasts;
            return lasts;
        }

        /// <summary>Whatever a shade is saying is taken away softly, within a fifth of a second.</summary>
        public void EndTaunts()
        {
            foreach (Voice v in _shots) if (v.Cue == _taunt) { v.IsEnding = true; _speakingUntil = Mathf.Min(_speakingUntil, Time.unscaledTime + 0.2f); }
        }

        /// <summary>Not called Start, because Unity takes a method of that name for its own.</summary>
        private Voice? StartVoice(Cue cue, string files, in Layer layer, Vector3 at, float strength)
        {
            float distance = cue.Reach > 0 ? Vector3.Distance(at, _ear.position) : 0;
            if (cue.Reach > 0 && distance > cue.Reach) return null;
            AudioClip[] clips = _library.Takes(files);
            // Most lines have no recording and are only read. That is no fault.
            if (clips.Length == 0) { if (cue != _line) Missing(files); return null; }
            Voice? v = Choose(cue);
            if (v == null) return null;
            if (!_takes.TryGetValue(files, out Takes? takes)) _takes[files] = takes = new Takes(clips.Length, _random);
            AudioClip clip = clips[takes.Next()];
            v.Prepare(cue, clip, _library.Gain(clip), _desk, at);
            if (cue.Bus == Bus.Beasts && cue.IsWarning) _warningUntil = Time.unscaledTime + clip.length;
            v.Source.pitch = (float)(layer.Pitch * (1 + Stray(cue.Pitch)));
            v.Level = (float)(cue.Level * layer.Level * strength * (1 + Stray(cue.Spread)));
            Muffle(v, distance);
            float delay = (float)(layer.Delay + (cue.Reach > 200 ? Hearing.Delay(distance) : 0));
            if (delay > 0.002f) v.Source.PlayDelayed(delay); else v.Source.Play();
            return v;
        }

        /// <summary>A recording that is told rather than spoken by somebody. A new one takes the place of the last, and null ends it.</summary>
        public void Tell(string? name)
        {
            _telling = name; _tellingFades = true;
        }
        private string? _telling;
        private bool _tellingFades;
        private Voice? _teller;

        private void StepTeller(float dt)
        {
            if (_tellingFades)
            {
                // The last one is taken away softly before the next begins.
                if (_teller?.Cue != null && _teller.Source.isPlaying) { _teller.Level = Mathf.MoveTowards(_teller.Level, 0, dt * 4); if (_teller.Level > 0) { Muffle(_teller, 0); return; } }
                _teller?.Release();
                _tellingFades = false;
                if (_telling == null) return;
                AudioClip[] clips = _library.Takes(_telling);
                if (clips.Length == 0) { Missing(_telling); return; }
                _teller ??= new Voice(transform, "Teller");
                _teller.Prepare(_told, clips[0], _library.Gain(clips[0]), _desk, Vector3.zero);
                _teller.Level = (float)_told.Level;
                _teller.Source.Play();
            }
            if (_teller?.Cue == null) return;
            if (_teller.IsOver) { _teller.Release(); return; }
            _speakingUntil = Time.unscaledTime + 0.3f;
            Muffle(_teller, 0);
        }

        private double Stray(double most) => (_random.NextDouble() * 2 - 1) * most;

        /// <summary>A free source, or the oldest one of the same cue, or the least important of all.</summary>
        private Voice? Choose(Cue cue)
        {
            Voice? free = null, oldest = null, least = null;
            int same = 0;
            foreach (Voice v in _shots)
            {
                if (v.IsFree) { free ??= v; continue; }
                if (v.Cue == cue) { same++; if (oldest == null || v.Began < oldest.Began) oldest = v; }
                if (least == null || v.Cue!.Priority > least.Cue!.Priority) least = v;
            }
            if (same >= cue.Voices) { oldest!.Release(); return oldest; }
            if (free != null) return free;
            if (least!.Cue!.Priority <= cue.Priority) return null;
            least.Release();
            return least;
        }

        private void Muffle(Voice v, float distance)
        {
            if (v.Cue!.Reach <= 0) { v.Source.volume = Mathf.Clamp01(v.Level * v.Gain * _desk.Gain(v.Cue.Bus)); return; }
            float hidden = Mathf.Max(v.Veil, Occlusion == null || distance < 1 ? 0 : Occlusion(v.Position));
            v.Muffle(Hearing.Cutoff(distance, hidden));
            v.Source.volume = Mathf.Clamp01(v.Level * v.Gain * (float)Hearing.Behind(hidden) * _desk.Gain(v.Cue.Bus));
        }

        // --- Loops ---

        /// <summary>Keeps a loop sounding. Call it every frame, and it fades away when the calls stop.</summary>
        /// <param name="key">Any number that belongs to one source, such as the id of a fire.</param>
        public void Loop(int key, string cueName, Vector3 at, float level, float pitch = 1)
        {
            if (!_loops.TryGetValue(key, out Voice? v))
            {
                if (level <= 0 || !_table.TryGet(cueName, out Cue cue)) return;
                if (cue.Reach > 0 && Vector3.Distance(at, _ear.position) > cue.Reach) return;
                AudioClip[] clips = _library.Takes(cueName);
                if (clips.Length == 0) { Missing(cueName); return; }
                v = _spareLoops.Count > 0 ? _spareLoops.Pop() : new Voice(transform, "Loop");
                AudioClip clip = clips[Math.Abs(key) % clips.Length];
                v.Prepare(cue, clip, _library.Gain(clip), _desk, at);
                v.Level = 0; v.Source.volume = 0;
                v.Source.time = v.Source.clip.length * (float)_random.NextDouble() * 0.95f;
                v.Source.Play();
                _loops[key] = v;
            }
            v.Wanted = level; v.Asked = Time.unscaledTime;
            v.Source.pitch = pitch;
            v.Move(at);
        }

        private void StepLoops(float dt, bool muffle)
        {
            _done.Clear();
            foreach (KeyValuePair<int, Voice> pair in _loops)
            {
                Voice v = pair.Value;
                float wanted = Time.unscaledTime - v.Asked > Patience ? 0 : v.Wanted * (float)v.Cue!.Level;
                v.Level = Mathf.MoveTowards(v.Level, wanted, dt * 1.6f);
                if (v.Level <= 0 && wanted <= 0) { _done.Add(pair.Key); continue; }
                if (muffle || v.Cue!.Reach <= 0) Muffle(v, Vector3.Distance(v.Position, _ear.position));
            }
            foreach (int key in _done) { Voice v = _loops[key]; _loops.Remove(key); v.Release(); _spareLoops.Push(v); }
        }

        // --- The whole ---

        public void Mood(in SoundMood m) => _mood = m;

        private void Update()
        {
            if (_silent && _library.entries.Count == 0) return;
            float dt = Time.unscaledDeltaTime;
            var facts = new MoodFacts
            {
                Place = _mood.place ?? "road", Weather = _mood.weather ?? "clear", Night = _mood.night, Dead = _mood.dead, Victory = _mood.victory, Indoors = _mood.indoors,
                Title = _mood.title, Danger = _mood.danger, Hush = _mood.hush, Wetness = _mood.wetness, BossPhase = _mood.bossPhase,
            };
            bool muffle = Time.unscaledTime > _nextMuffle;
            if (muffle) _nextMuffle = Time.unscaledTime + 0.12f;
            foreach (Voice v in _shots)
            {
                if (v.IsFree) continue;
                if (v.IsEnding) { v.Level = Mathf.MoveTowards(v.Level, 0, dt * 5); if (v.Level <= 0) { v.Release(); continue; } Muffle(v, Vector3.Distance(v.Position, _ear.position)); }
                if (v.IsOver && !AudioListener.pause) v.Release();
                else if (muffle) Muffle(v, Vector3.Distance(v.Position, _ear.position));
            }
            _desk.Step(_mood, Menu, Time.unscaledTime < Mathf.Max(_speakingUntil, _warningUntil), dt);
            _orchestra.Step(facts, dt);
            StepBeds(facts, dt);
            StepBody();
            StepTeller(dt);
            StepLoops(dt, muffle);
            StepRoom(dt);
            if (!Menu && _scatter.Step(facts, dt, out Scatter.Shot shot)) Place(shot);
        }

        private void Place(in Scatter.Shot shot)
        {
            Vector3 at = _ear.position + new Vector3(Mathf.Sin((float)shot.Angle) * (float)shot.Distance, (float)shot.Height, Mathf.Cos((float)shot.Angle) * (float)shot.Distance);
            PlayLayer(new Layer(shot.Cue, shot.Level), at, 1);
        }

        private void StepBeds(in MoodFacts facts, float dt)
        {
            _ambience.Step(facts, dt);
            for (int i = 0; i < _beds.Length; i++)
            {
                float level = (float)_ambience.Levels[i];
                Voice? v = _beds[i];
                if (v == null)
                {
                    if (level <= 0.002f || !_table.TryGet(Ambience.Beds[i], out Cue cue)) continue;
                    AudioClip[] clips = _library.Takes(cue.Name);
                    if (clips.Length == 0) { Missing(cue.Name); continue; }
                    _beds[i] = v = new Voice(transform, cue.Name);
                    v.Prepare(cue, clips[0], _library.Gain(clips[0]), _desk, Vector3.zero);
                    v.Source.time = v.Source.clip.length * (float)_random.NextDouble() * 0.9f;
                    v.Source.Play();
                }
                v.Source.volume = level * (float)v.Cue!.Level * v.Gain * _desk.Gain(Bus.Beds);
                if (level <= 0.001f && v.Source.isPlaying) v.Source.Pause();
                else if (level > 0.002f && !v.Source.isPlaying) v.Source.UnPause();
            }
        }

        /// <summary>The player hears their own heart when little life is left, and their lungs when breath is short.</summary>
        private void StepBody()
        {
            if (_mood.title || _mood.dead) return;
            float weak = Mathf.Clamp01((0.4f - _mood.health) / 0.3f), spent = Mathf.Clamp01((0.35f - _mood.breath) / 0.3f);
            if (weak > 0) Loop(-1, "heartbeat", Vector3.zero, 0.35f + weak * 0.65f, 1 + weak * 0.35f);
            if (spent > 0) Loop(-2, "breath_tired", Vector3.zero, spent, 1 + spent * 0.08f);
        }

        private void StepRoom(float dt)
        {
            _echo = _echo.Towards(Echo.Of(_mood.place ?? "road", _mood.indoors), 1 - Math.Exp(-dt * 1.4));
            _room.room = (int)_echo.Room; _room.roomHF = (int)_echo.RoomHighs;
            _room.decayTime = (float)_echo.Decay; _room.decayHFRatio = (float)_echo.DecayHighs;
            _room.reflections = (int)_echo.Early; _room.reflectionsDelay = (float)_echo.EarlyDelay;
            _room.reverb = (int)_echo.Late; _room.reverbDelay = (float)_echo.LateDelay;
            _room.diffusion = (float)_echo.Diffusion; _room.density = (float)_echo.Density;
        }

        /// <summary>Whether anybody has made a recording for this.</summary>
        public bool Has(string cue) => _library.Takes(cue).Length > 0;

        /// <summary>Says once that a recording is missing, and never again.</summary>
        private void Missing(string cue)
        {
            if (_silent || !_reported.Add(cue)) return;
            Debug.LogWarning($"[Long Night] No recording for \"{cue}\". Put {cue}_1.ogg into Assets/LongNight/Art/Sound and choose Long Night > Build Everything.");
        }
    }
}
