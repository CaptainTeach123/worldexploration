#nullable enable
using System.Collections.Generic;
using LongNight.Contracts;
using LongNight.Motion;
using UnityEngine;

namespace LongNight.Characters
{
    /// <summary>
    /// A stage for looking at characters without a game: pick one, pick a weapon, and let it walk, strike and fall.
    /// "Long Night > Characters > Gallery" opens a scene with it. It has no part in the game itself.
    /// </summary>
    public sealed class CharacterGallery : MonoBehaviour
    {
        private static readonly string[] Everybody = { "soldier", "merchant", "farmer", "cook", "professor", "veteran", "townsman", "townswoman", "guard", "child", "hound", "warden", "marrow", "saint", "voice" };
        private static readonly string[] Fiends = { "ribling", "murmur_shroud", "murmur_drowned", "crawler" };
        private static readonly string[] Weapons = { "", "sword", "axe", "knife", "spear", "crossbow", "rapier" }, Acts = { "light1", "light2", "heavy", "riposte", "hook", "block", "dodge", "stagger", "down", "dead" }, Hers = { "light1", "light2", "heavy", "block", "dodge", Arts.Cast, Arts.TurnShadow, Arts.TurnLight, "stagger", "kneel", "gather", "down", "dead" };
        private static readonly float[] Speeds = { 0, 1.3f, 1.7f, 3.4f, 5.7f };

        private CharacterFactory? _factory; private ICharacterView? _view;
        private string _who = "", _weapon = "sword", _act = "", _prop = ""; private float _time, _speed, _way, _pace = 1, _yaw = 30, _back = 7, _high = 42, _shadow; private bool _lantern, _alert = true, _repeats = true; private Vector3 _place; private Vector2 _scroll;

        private void Start() { _factory = CharacterFactory.Load(); if (_factory != null) Bring("soldier"); }
        private void OnDestroy() => _view?.Dispose();

        private void Bring(string who)
        {
            _view?.Dispose(); _who = who; _act = ""; _shadow = 0; _speed = 0; _place = transform.position; bool town = IsTown(who); _prop = "";
            _view = _factory!.Create(town ? "npc" : Style.Has(who) && Style.Of(who, 0).Beast == null ? "player" : who, who == "child" ? "62" : who == "guard" ? "5" : who == "townswoman" ? "21" : who == "townsman" ? "25" : who, 1); if (town) _weapon = "";
        }

        private static bool IsTown(string who) => who == "townsman" || who == "townswoman" || who == "guard" || who == "child";
        private bool IsScholar => _who == "professor";
        private bool IsBeast => _who == "hound" || System.Array.IndexOf(Fiends, _who) >= 0 || Style.Of(_who, 0).Beast != null;

        private void Update()
        {
            if (_view == null) return; float dt = Time.deltaTime * _pace; _time += dt; float length = Length(_act); if (_act.Length > 0 && _time > length + 0.5f) { if (_repeats) _time = 0; else _act = ""; }
            string act = _act.Length > 0 && _time <= length ? _act : ""; Vector3 v = act.Length == 0 || act == "block" ? Quaternion.Euler(0, _way, 0) * Vector3.forward * _speed : Vector3.zero; _place += v * dt;
            if (act == Arts.TurnShadow) _shadow = Mathf.Clamp01(_time / Arts.TurnSeconds); else if (act == Arts.TurnLight) _shadow = 1 - Mathf.Clamp01(_time / Arts.TurnSeconds);
            // It walks in place of leaving: the ground carries it back every few metres, and the grid shows whether a foot slides.
            if ((_place - transform.position).magnitude > 6) _place -= v.normalized * 12;
            _view.Show(new CharacterState { position = _place, yaw = _alert ? 0 : _way, velocity = v, act = act, actTime = _time, weapon = IsBeast ? "" : _weapon, prop = _prop.Length > 0 ? _prop : null, lantern = _lantern, alert = _alert, health = 1, shadow = _shadow, lookAt = _place + new Vector3(0, 1.6f, 5) }, dt);
            Camera? eye = Camera.main; if (eye == null) return; float size = IsBeast ? 1.9f : 1; Quaternion turn = Quaternion.Euler(_high, _yaw, 0); eye.transform.SetPositionAndRotation(_place + Vector3.up * 0.9f * size - turn * Vector3.forward * _back * size, turn);
        }

        private float Length(string act)
        {
            if (Arsenal.IsBlow(_weapon, act)) return (float)Arsenal.AttackOf(_weapon, act).Length; if (IsBeast) { System.Numerics.Vector3 t = BeastTimes.Of(act); return t.X + t.Y + t.Z; }
            return act switch { "dodge" => 0.42f, "stagger" => 0.45f, "down" => 3, "dead" => 4, Arts.Cast => Arts.CastSeconds, Arts.TurnShadow => Arts.TurnSeconds, Arts.TurnLight => Arts.TurnSeconds, "kneel" => 3, "gather" => 5, _ => IsTown(_who) ? 9 : 2 };
        }

        private void OnGUI()
        {
            if (_factory == null) { GUI.Label(new Rect(20, 20, 700, 40), "The characters have not been built. Choose Long Night > Build Everything."); return; }
            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.Width(200), GUILayout.Height(Screen.height)); GUILayout.Label("Who"); foreach (string w in Everybody) if (GUILayout.Toggle(_who == w, w, "Button") && _who != w) Bring(w);
            foreach (string w in Fiends) if (GUILayout.Toggle(_who == w, w, "Button") && _who != w) Bring(w);
            if (!IsBeast) { GUILayout.Label("Weapon"); foreach (string w in Weapons) if (GUILayout.Toggle(_weapon == w, w == "" ? "none" : w, "Button")) _weapon = w; }
            if (IsTown(_who)) { GUILayout.Label("Carries"); if (GUILayout.Toggle(_prop == "", "nothing", "Button")) _prop = ""; foreach (string p in LongNight.Rules.TownProp.All) if (GUILayout.Toggle(_prop == p, p, "Button")) { _prop = p; _weapon = ""; _alert = false; } }
            GUILayout.Label("Speed"); foreach (float s in Speeds) if (GUILayout.Toggle(Mathf.Approximately(_speed, s), $"{s} m/s", "Button")) _speed = s; GUILayout.Label($"Direction {_way:0}"); _way = Mathf.Round(GUILayout.HorizontalSlider(_way, -180, 180) / 45) * 45;
            _alert = GUILayout.Toggle(_alert, "On guard, facing ahead"); _lantern = GUILayout.Toggle(_lantern, "Lantern"); _repeats = GUILayout.Toggle(_repeats, "Repeat"); GUILayout.EndScrollView();
            GUILayout.BeginArea(new Rect(Screen.width - 220, 0, 210, Screen.height)); GUILayout.Label("Act"); foreach (string a in Moves()) if (GUILayout.Button(a)) { _act = a; _time = 0; }
            if (IsScholar) { GUILayout.Label($"Shadow {_shadow:0.00}"); _shadow = GUILayout.HorizontalSlider(_shadow, 0, 1); }
            GUILayout.Label($"Time {_pace:0.00}"); _pace = GUILayout.HorizontalSlider(_pace, 0.05f, 1.5f); GUILayout.Label("View"); _yaw = GUILayout.HorizontalSlider(_yaw, -180, 180); _high = GUILayout.HorizontalSlider(_high, 5, 80); _back = GUILayout.HorizontalSlider(_back, 2, 14); GUILayout.EndArea();
        }

        private IEnumerable<string> Moves()
        {
            if (IsTown(_who)) return LongNight.Rules.Pastime.All;
            if (IsScholar) return Hers; if (!IsBeast) return Acts; var list = new List<string>(); foreach (string a in BeastTimes.Known) if (a.StartsWith((_who == "crawler" ? "crawler" : _who.Split('_')[0]) + "_")) list.Add(a); list.AddRange(new[] { "turn", "reel", "bow", "dead" }); return list;
        }
    }
}
