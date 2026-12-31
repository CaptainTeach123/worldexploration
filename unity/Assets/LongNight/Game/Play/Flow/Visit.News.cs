#nullable enable
using System;
using LongNight.Interface;
using LongNight.Rules;
using LongNight.Session;
using LongNight.Sound;
using UnityEngine;

namespace LongNight.Play
{
    // What the server tells.
    internal sealed partial class Visit
    {
        private void Hear(GameEvent e)
        {
            HudView hud = _t.Interface.Hud;
            switch (e)
            {
                case SoundEvent s: Sound(s); break;
                case SayEvent s: hud.Say(s.Name, s.Text); break;
                case ToastEvent s: hud.Note(s.Text); break;
                case LoreEvent s: if (s.To == _session.Id) { hud.Note("Your journal has a new line."); _t.Sound.Play("ui_page"); } break;
                case HitEvent s:
                    _feedback.Hit(s, _session);
                    if (s.Target == _session.Id && _t.Interface.IsPageOpen) _t.Interface.Close();
                    if (s.Result == HitResult.Immune && s.By == _session.Id) hud.Note("The blow finds almost nothing.");
                    break;
                case CureEvent s: _auras.Cure(s); break;
                case ShopEvent s:
                    _told[s.Trader] = (s, _session.Snapshot?.World.Day ?? 0);
                    string name = _session.Remotes.TryGetValue(s.Trader, out Remote? r) ? r.State.Name ?? "Trade" : "Trade";
                    _t.Interface.Shop(name, s, Time.time < _seenUntil ? _seenGoods : null);
                    break;
                case PhaseEvent s: if (s.Phase == DayPhase.Dusk) _taunts.Forget(); hud.Note(s.Phase == DayPhase.Dusk ? "The birds have stopped." : s.Phase == DayPhase.Day ? "Dawn." : "The gate is shut. Nothing holds beyond the lamps."); break;
                case OmenEvent s: if (s.To == _session.Id || s.To == 0) hud.Omen(s.Words); break;
                case BeastEvent s: Beast(s); break;
                case PackEvent s: Pack(s); break;
                case FellEvent s: _stage.Fell(s, _session); break;
                case TauntEvent s: Taunt(s); break;
                case CounselEvent s: if (s.To == _session.Id) hud.Counsel(s.Title, s.Text); break;
                case TrophyEvent s: if (s.To == _session.Id) _trophies.Enqueue((s.Id, s.Degree)); break;
                case DeathEvent s: Fell(s.Id); break;
            }
        }

        /// <summary>The bells of the day hang in the cathedral, and ring by the clock.</summary>
        private void Ring(TownDay.Ringing bell) => _t.Sound.PlayLayer(new Layer("bell_toll", bell.Loud, bell.Pitch), Space.Point(0, 60, 34), 1);

        /// <summary>What animals of the town say, wings that go up, and singing that is heard at the doors of the cathedral while there is mass.</summary>
        private void HearStreets(SnapshotMessage s)
        {
            if (_wilds.Life != null)
                foreach (AnimalCall c in _wilds.Life.Calls)
                {
                    string cue = c.Kind == AnimalKind.Dog ? "street_dog" : c.Kind == AnimalKind.Cat ? "street_cat" : c.Kind == AnimalKind.Pigeon ? "street_pigeons" : "";
                    if (cue.Length > 0 && _t.Sound.Has(cue)) _t.Sound.Play(cue, Space.Point(c.X, c.Y, c.Z));
                }
            double seconds = s.World.Time * _session.Cycle.Length;
            bool sings = seconds > TownDay.Mass.In(_session.Cycle) + 6 && seconds < TownDay.MassEnds.In(_session.Cycle);
            float far = (float)GameMath.Distance(_session.View.X, _session.View.Z, 0, 27);
            if (sings && far < 24 && _place != "church") _t.Sound.Loop(-12, "amb_church", Space.Point(0, 27, 27), 0.55f * Mathf.Clamp01(1 - far / 24));
        }

        private void Fell(int id)
        {
            Actor? a = _stage.Find(id, _session.Id);
            if (a == null) return;
            _t.Sound.Play("fall", a.Position + Vector3.up * 0.5f);
            if (id == _session.Id) { _t.Camera.Shake(0.6f); _t.Input.Rumble(0.9f, 0.2f, 0.5f); }
        }

        private void Beast(BeastEvent e)
        {
            _danger.Tell(e);
            Vector3 at = Space.Point(e.X, _session.View.Y, e.Z);
            Species s = Species.Of(e.Beast);
            switch (e.Deed)
            {
                case BeastDeed.Meet: _stage.Shake(at, 0.7f, 60); _t.Input.Rumble(0.8f, 0.1f, 0.6f); break;
                case BeastDeed.Turn: _t.Interface.Hud.Omen(e.Manner >= 2 ? $"{s.Name} has nothing left to lose" : $"{s.Name} is hurt, and the worse for it"); _stage.Shake(at, 0.55f, 50); break;
                case BeastDeed.BreakOff: _t.Interface.Hud.Omen($"{s.Name} is gone, for now"); break;
                case BeastDeed.Slain:
                    _stage.Slay(e.Id);
                    _t.Sound.Play("beast_slain", at + Vector3.up);
                    _t.Specks.Throw(Speck.Dust, at + Vector3.up, Vector3.up * 2, 2.2f, 60, 1.1f, 3, 1.4f);
                    _t.Interface.Hud.Omen($"{s.Name} is dead");
                    _solemn = 1;
                    break;
            }
        }

        private void Pack(PackEvent e)
        {
            bool was = _pack.Press != PackPress.None;
            _pack.Tell(e);
            Vector3 at = Space.Point(e.X, _session.View.Y, e.Z);
            switch (e.Deed)
            {
                case PackDeed.Stalk: if (!was) _t.Interface.Hud.Omen("Something keeps step with you."); break;
                case PackDeed.Hush:
                    // The server waits for the last word to end. Over a slow line, or a long recording, something of it may be left.
                    if (_pack.Hush > 0) { _whisperFor = 0; _t.Sound.EndTaunts(); }
                    break;
                case PackDeed.Rush:
                    // Everything that was silent, at once.
                    _stage.Shake(at, 0.35f, 30); _t.Input.Rumble(0.5f, 0.3f, 0.35f);
                    _t.Sound.PlayLayer(new Layer("hound_cry", 0.4, 1.8), at, 1); _t.Sound.PlayLayer(new Layer("voice_cry", 0.35, 1.5, 0.06), at, 1);
                    break;
                case PackDeed.Burn: _t.Sound.PlayLayer(new Layer("voice_cry", 0.3, 1.7), at, 1); break;
            }
        }

        private string? _whispered;
        private Vector3 _whisperFrom;
        private float _whisperFor;

        /// <summary>
        /// Whoever is meant hears and reads it. The others hear that something is said. Without a recording it is only read.
        /// </summary>
        private void Taunt(TauntEvent e)
        {
            CallingId calling = _session.Snapshot!.Self.Body.Calling;
            foreach (PartyMember m in _session.Snapshot.Party) if (m.Id == e.To) calling = m.Calling;
            if (!(_taunts.Find(e.Moment, calling, e.To == _session.Id) is TauntLine line)) return;
            Vector3 at = Space.Point(e.X, e.Y, e.Z);
            _t.Sound.Taunt(line.Name, at, line.IsMine);
            if (!line.IsMine || !_t.Settings.ShowsTaunts) return;
            _whispered = line.Words; _whisperFrom = at; _whisperFor = 3.4f;
        }

        /// <summary>The words stand on the side from which they come, and turn with the view.</summary>
        private void StepWhisper(float dt)
        {
            // Whom they have chosen hears somebody breathe behind them, and nobody else does. In the silence it stops too.
            if (_pack.Press == PackPress.Stalked && _pack.Hush < 0.5 && IsChosen(_session.Snapshot!))
            {
                float back = Space.Yaw(_session.View.Yaw) + 180;
                _t.Sound.Loop(-2999, "breath_tired", _stage.Ear + Quaternion.Euler(0, back, 0) * Vector3.forward * 1.3f, 0.16f, 0.72f);
            }
            _whisperFor -= dt;
            if (_whispered == null) return;
            if (_whisperFor <= 0) { _whispered = null; _t.Interface.Hud.Whisper(null, default); return; }
            Vector3 to = Quaternion.Euler(0, -_t.Camera.Yaw, 0) * (_whisperFrom - _stage.Ear);
            _t.Interface.Hud.Whisper(_whispered, Vector2.ClampMagnitude(new Vector2(to.x, to.z) / 9, 1));
        }

        private void Sound(SoundEvent e)
        {
            Vector3 at = Space.Point(e.X, e.Y, e.Z);
            if (e.Sound.StartsWith("say_", StringComparison.Ordinal)) { _t.Sound.Play(e.Sound, at, 1); return; }
            // The player's own strokes are played when they begin, without waiting for the server.
            if (e.Sound == "swing" && e.Cue == null && (at - _stage.Ear).sqrMagnitude < 1.2f * 1.2f) return;
            if (e.Cue == "hook_shot" && HasHook && (at - _stage.Ear).sqrMagnitude < 2.5f * 2.5f) return;
            string beast = "";
            Remote? near = Targets.NearestBeast(_session.Remotes, new DrawnPose(e.X, e.Y, e.Z, 0), 5, out _);
            near ??= Targets.NearestFiend(_session.Remotes, new DrawnPose(e.X, e.Y, e.Z, 0), 1.6, out _);
            if (near != null) beast = near.State.Kind.Name();
            double weight = 1;
            if (e.Cue != null)
            {
                int end = e.Cue.LastIndexOf('_');
                if (end > 0 && Moves.TryGet(e.Cue.Substring(0, end), out Move m)) weight = e.Cue.EndsWith("_tell", StringComparison.Ordinal) ? m.Windup : Mathf.Clamp01(((float)m.Damage - 30) / 40);
            }
            bool isTower = e.Sound == "bell" && e.Y > 60;
            Layer[] layers = Interpreter.Read(e.Sound == "bell" && !isTower && beast.Length == 0 ? "bell_near" : e.Sound, e.Cue, beast, weight);
            // Warnings are always given in full. Everything else is as loud as the server says.
            _t.Sound.PlayAll(layers, at, e.Cue != null && e.Cue.EndsWith("_tell", StringComparison.Ordinal) ? 1 : Mathf.Clamp((float)e.Volume, 0.2f, 1.25f));
        }

        /// <summary>How much of a sound is lost behind walls and trunks.</summary>
        private float Hidden(Vector3 at)
        {
            Vector3 ear = _stage.Ear, to = at - ear;
            float d = to.magnitude;
            if (d < 1.5f || d > 90) return d > 90 ? 0.4f : 0;
            to /= d;
            double free = _session.Physics.Raycast(UnitySpace.X(ear.x), ear.y, ear.z, UnitySpace.X(to.x), to.y, to.z, d);
            return free < d - 1 ? 0.75f : 0;
        }
    }
}
