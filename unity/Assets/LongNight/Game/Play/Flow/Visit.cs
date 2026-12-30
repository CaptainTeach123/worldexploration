#nullable enable
using System;
using System.Collections.Generic;
using LongNight.Contracts;
using LongNight.Interface;
using LongNight.Rules;
using LongNight.Session;
using LongNight.Sound;
using LongNight.View;
using UnityEngine;

namespace LongNight.Play
{
    /// <summary>Everything that a visit to a world shares with the rest of the game.</summary>
    internal sealed class Tools
    {
        public PlayAssets Assets = null!;
        public IWorldView World = null!;
        public ICharacterFactory Characters = null!;
        public IDecalView Marks = null!;
        public VeilView Veils = null!;
        public Specks Specks = null!;
        public SoundBoard Sound = null!;
        public InterfaceRoot Interface = null!;
        public OverheadCamera Camera = null!;
        public InputReader Input = null!;
        public Settings Settings = null!;
        public Profile Profile = null!;
        public Transform Root = null!;
    }

    /// <summary>One visit to a world, from the welcome until the player leaves it. Turns the session into picture, sound and words.</summary>
    internal sealed class Visit : IDisposable
    {
        private readonly Tools _t;
        private readonly ClientSession _session;
        private readonly Action<TownState, TownPlan>? _showTown;
        private TownState? _shownTown;
        private readonly Stage _stage;
        private readonly Heralds _heralds;
        private readonly Feedback _feedback;
        private readonly Lines _lines;
        private readonly Picture _picture;
        private readonly IntentMaker _intent = new IntentMaker();
        private readonly Danger _danger = new Danger();
        private readonly Surroundings _places;
        private readonly Queue<(TrophyId Id, int Degree)> _trophies = new Queue<(TrophyId, int)>();
        private readonly List<PartyMember> _near = new List<PartyMember>();
        private readonly Action _noMoreLightning;
        private readonly Action _leave, _quit;
        private readonly Func<Vector3, float> _groundAt;
        private Remote? _target;
        private double _now;
        private float _solemn, _lastDodge;
        private int _belt;
        private bool _wasDown, _aimed;
        private string _place = "";
        private float _nextPlace, _shelter;

        /// <param name="world">The name under which characters of this world are remembered.</param>
        public Visit(Tools tools, ClientSession session, Action leave, Action quit)
        {
            _t = tools; _session = session; _leave = leave; _quit = quit;
            _places = new Surroundings(session.Map);
            _stage = new Stage(tools.Root, tools.Assets, tools.World, tools.Characters, tools.Sound, tools.Camera, tools.Specks);
            _heralds = new Heralds(tools.Veils, _stage, tools.Marks, tools.Input);
            _feedback = new Feedback(_stage, tools.Camera, tools.Marks, tools.Input, tools.Sound);
            _lines = new Lines(_stage.Root, tools.Assets);
            _picture = new Picture(_stage.Root);
            _groundAt = p => tools.World.Surface(p, out _);
            _session.Controls = Controls;
            _session.Happened += Hear;
            _session.Left += _stage.Remove;
            tools.Sound.Occlusion = Hidden;
            _noMoreLightning = WorldExtras.OnLightning(tools.World, away => tools.Sound.PlayLayer(new Layer("thunder", Mathf.Clamp(1.1f - away / 2200, 0.35f, 1), 1, away / 343), _stage.Ear + Vector3.up * 30, 1));
            WorldExtras.SetPhases(tools.World, session.Cycle);
            _showTown = WorldExtras.TownOf(tools.World);
            ConnectPages();
            tools.Interface.Hud.Reset();
        }

        public ClientSession Session => _session;
        public string PlaceName => _places.Name(_session.View.X, _session.View.Z);

        private void ConnectPages()
        {
            PageContext p = _t.Interface.Pages;
            p.Snapshot = () => _session.Snapshot;
            p.Lessons = () => _session.Lessons;
            p.Ask = _session.Send;
            p.AtFire = IsAtFire;
            p.Near = Near;
        }

        private bool IsAtFire()
        {
            foreach (KeyValuePair<int, Remote> r in _session.Remotes)
                if (r.Value.State.Kind == EntityKind.Fire && r.Value.State.Light > 0 && GameMath.Distance(r.Value.Pose.X, r.Value.Pose.Z, _session.View.X, _session.View.Z) < 3.5) return true;
            return false;
        }

        private IReadOnlyList<PartyMember> Near()
        {
            _near.Clear();
            if (_session.Snapshot == null) return _near;
            foreach (PartyMember m in _session.Snapshot.Party)
                if (!m.Down && _session.Remotes.TryGetValue(m.Id, out Remote? r) && GameMath.Distance(r.Pose.X, r.Pose.Z, _session.View.X, _session.View.Z) < 4) _near.Add(m);
            return _near;
        }

        // --- What the player wants ---

        private Intent Controls() => _intent.Step(IsBusy());

        /// <summary>Whether a new act would be refused right now, so that it is worth keeping for a moment.</summary>
        private bool IsBusy()
        {
            Body? b = _session.Body;
            if (b == null || b.Action == ActionId.Move || b.Action == ActionId.Block) return false;
            Attack? a = Weapons.Get(b.Weapon).AttackFor(b.Action);
            return !(b.Action == ActionId.Light1 && a != null && b.ActionTime > a.Windup + a.Active + a.Recover * 0.45);
        }

        private void ReadInput(float dt)
        {
            InputReader input = _t.Input;
            InterfaceRoot ui = _t.Interface;
            if (ui.Moments.IsTrophyOpen && (input.Pressed(PlayAction.Pause))) ui.Moments.Take();
            else if (ui.IsPageOpen)
            {
                if (!input.IsRebinding && (input.Pressed(PlayAction.Pause) || input.Pressed(PlayAction.Journal))) ui.Close();
                else if (input.Pressed(PlayAction.TurnLeft)) ui.TurnPage(-1);
                else if (input.Pressed(PlayAction.TurnRight)) ui.TurnPage(1);
            }
            else if (!ui.IsBusy)
            {
                if (input.Pressed(PlayAction.Pause)) ui.OpenPause(PlaceName, _leave, _quit);
                else if (input.Pressed(PlayAction.Journal)) ui.OpenJournal();
                else Act(input, dt);
            }
            if (ui.IsBusy) { _intent.Clear(); return; }

            GroundPoint? pointer = null;
            if (!input.Gamepad && _t.Camera.OnGround(input.Pointer, (float)_session.View.Y + 1, out Vector3 at)) pointer = Space.Ground(at);
            AimTarget? help = null;
            if (input.Gamepad && _t.Settings.Assists && _session.Body != null)
            {
                Remote? beast = Targets.NearestBeast(_session.Remotes, _session.View, Weapons.Get(_session.Body.Weapon).Ranged ? 24 : 8, out double d);
                if (beast != null) help = new AimTarget { X = beast.Pose.X, Z = beast.Pose.Z, Distance = d };
            }
            RawInput raw = input.Read(pointer);
            if (!_aimed && _session.Snapshot != null) { _aimed = true; _intent.Yaw = _session.Snapshot.Self.Body.Yaw; }
            _intent.Frame(raw, Space.ToRulesYaw(_t.Camera.Yaw), _session.View, help, dt);
        }

        private void Act(InputReader input, float dt)
        {
            SelfState self = _session.Snapshot!.Self;
            if (input.Pressed(PlayAction.TurnLeft)) _t.Camera.Turn(1);
            if (input.Pressed(PlayAction.TurnRight)) _t.Camera.Turn(-1);
            if (input.Pressed(PlayAction.ZoomIn)) _t.Camera.Zoom(3);
            if (input.Pressed(PlayAction.ZoomOut)) _t.Camera.Zoom(-3);
            float scroll = input.Scroll;
            if (scroll != 0) _t.Camera.Zoom(Mathf.Clamp(scroll, -1, 1) * 1.6f);
            Vector2 stick = input.ViewStick;
            if (Mathf.Abs(stick.y) > 0.3f) _t.Camera.Zoom(stick.y * dt * 14);
            if (self.Health <= 0) return;

            if (input.Pressed(PlayAction.Interact) && _target != null) _session.Send(new InteractMessage(_target.Id));
            if (input.Pressed(PlayAction.Lantern)) { _session.Send(new LanternMessage()); _t.Sound.PlayLayer(new Layer("gear_rattle", 1.4, 1.2), _stage.Ear, 1); }
            if (input.Pressed(PlayAction.Camp)) _session.Send(new CampMessage());
            if (input.Pressed(PlayAction.Rite)) _session.Send(new RiteMessage());
            if (input.Pressed(PlayAction.Cook))
            {
                if (self.Body.Calling == CallingId.Cook) _t.Interface.OpenPot();
                else { _t.Interface.Hud.Note("You would only burn it. That is work for a cook."); _t.Sound.Play("refuse"); }
            }
            if (input.Pressed(PlayAction.Swap) && self.Weapons.Count > 1)
            {
                int at = 0;
                for (int i = 0; i < self.Weapons.Count; i++) if (self.Weapons[i] == self.Body.Weapon) at = i;
                _session.Send(new EquipMessage(self.Weapons[(at + 1) % self.Weapons.Count]));
                _t.Sound.PlayLayer(new Layer("gear_rattle", 1.6), _stage.Ear, 1);
            }
            if (self.Pack[Belt.Order[_belt]] <= 0) _belt = Belt.Next(self.Pack, _belt, 1);
            if (input.Pressed(PlayAction.BeltNext)) { _belt = Belt.Next(self.Pack, _belt, 1); _t.Sound.Play("ui_move"); }
            if (input.Pressed(PlayAction.BeltBack)) { _belt = Belt.Next(self.Pack, _belt, -1); _t.Sound.Play("ui_move"); }
            if (input.Pressed(PlayAction.BeltUse)) Use(_belt, self);
            for (int i = 0; i < Belt.Keys; i++) if (input.Pressed(PlayAction.Slot1 + i)) Use(i, self);
        }

        private void Use(int place, SelfState self)
        {
            ItemId item = Belt.Order[place];
            if (self.Pack[item] <= 0) { _t.Sound.Play("refuse"); return; }
            _session.Send(new UseMessage(item));
            string cue = Items.Get(item).Food != null ? "meal" : item == ItemId.Salt ? "salt_pour" : item == ItemId.Bandage ? "cloth_move" : "gather";
            _t.Sound.Play(cue, _stage.Ear + Vector3.down * 0.6f);
        }

        // --- What happens ---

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
                case ShopEvent s:
                    string name = _session.Remotes.TryGetValue(s.Trader, out Remote? r) ? r.State.Name ?? "Trade" : "Trade";
                    _t.Interface.Shop(name, s);
                    break;
                case PhaseEvent s: hud.Note(s.Phase == DayPhase.Dusk ? "The birds have stopped." : s.Phase == DayPhase.Day ? "Dawn." : "The gate is shut. Nothing holds beyond the lamps."); break;
                case OmenEvent s: if (s.To == _session.Id || s.To == 0) hud.Omen(s.Words); break;
                case BeastEvent s: Beast(s); break;
                case TrophyEvent s: if (s.To == _session.Id) _trophies.Enqueue((s.Id, s.Degree)); break;
                case DeathEvent s: Fell(s.Id); break;
            }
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

        private void Sound(SoundEvent e)
        {
            Vector3 at = Space.Point(e.X, e.Y, e.Z);
            if (e.Sound.StartsWith("say_", StringComparison.Ordinal)) { _t.Sound.Play(e.Sound, at, 1); return; }
            // The player's own strokes are played when they begin, without waiting for the server.
            if (e.Sound == "swing" && e.Cue == null && (at - _stage.Ear).sqrMagnitude < 1.2f * 1.2f) return;
            string beast = "";
            Remote? near = Targets.NearestBeast(_session.Remotes, new DrawnPose(e.X, e.Y, e.Z, 0), 5, out _);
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

        // --- Every frame ---

        public void Step(double now, float dt, bool paused)
        {
            _now = now;
            ReadInput(dt);
            _session.Update(now, paused ? 0 : dt);
            SnapshotMessage? s = _session.Snapshot;
            if (s == null) return;
            _t.World.SetTime((float)s.World.Time, PhaseOf(s) == DayPhase.Night, s.World.Weather.Name(), (float)s.World.Wetness, s.World.GateOpen);
            if (_session.Town != null && _session.Town != _shownTown) { _shownTown = _session.Town; _showTown?.Invoke(_shownTown, TownPlan.Of(_session.Map)); }
            bool up = s.Self.Health > 0 && _session.Body != null;
            Remote? beast = Targets.NearestBeast(_session.Remotes, _session.View, 90, out double distance);
            _danger.Step(distance, beast == null ? (CreatureKind?)null : KindOf(beast.State.Kind), beast?.State.Manner ?? 0, s.Telegraphs.Count > 0, s.World.Hush, dt);

            Vector3 player = Space.Point(_session.View);
            _t.Specks.Ground((float)_session.View.Y);
            _stage.Step(_session, now, _intent.Yaw, distance < 28, dt);
            _heralds.Step(_session, dt);
            _t.Veils.Step(dt);
            Strokes(player, up, dt);
            _feedback.Bloodiness = _t.Settings.Blood;
            _feedback.Step(_session, PhaseOf(s) == DayPhase.Night || _session.View.Y > 88, dt);

            _target = up ? Targets.ToUse(_session.Remotes, _session.View, _intent.Yaw) : null;
            Look(player, beast, up, dt);
            Mood(s, player, up, dt);
            ShowHud(s, beast, up, dt);
            ShowTrophy(up);
        }

        private DayPhase PhaseOf(SnapshotMessage s) { DayCycle c = _session.Cycle; return DayClock.PhaseAt(s.World.Time, c.Daylight / c.Length, (c.Daylight + c.Twilight) / c.Length); }

        private static CreatureKind KindOf(EntityKind k) => k == EntityKind.Marrow ? CreatureKind.Marrow : k == EntityKind.Warden ? CreatureKind.Warden : k == EntityKind.Voice ? CreatureKind.Voice : k == EntityKind.Saint ? CreatureKind.Saint : CreatureKind.Hound;

        private ActionId _lastAct;

        /// <summary>What the player's own body does is heard and seen at once, from the prediction.</summary>
        private void Strokes(Vector3 player, bool up, float dt)
        {
            Body? b = _session.Body;
            ActionId act = b?.Action ?? ActionId.Move;
            bool begins = act != _lastAct || (act == ActionId.Dodge && b!.ActionTime < _lastDodge);
            _lastAct = act;
            _lastDodge = act == ActionId.Dodge ? (float)b!.ActionTime : 0;
            bool ranged = b != null && Weapons.Get(b.Weapon).Ranged;
            if (begins && up)
            {
                Vector3 at = player + Vector3.up * 1.2f;
                if (act == ActionId.Light1 || act == ActionId.Light2) _t.Sound.Play(ranged ? "gear_rattle" : "swing", at);
                else if (act == ActionId.Heavy) _t.Sound.Play(ranged ? "gear_rattle" : "swing_heavy", at);
                else if (act == ActionId.Dodge)
                {
                    _t.Sound.Play("dodge", at);
                    _t.Specks.Throw(Speck.Dust, player + Vector3.up * 0.1f, Vector3.up * 0.2f, 0.7f, 6, 0.4f, 0.8f, 0.3f);
                }
                _fired = false;
            }
            if (ranged && up && !_fired && Weapons.Get(b!.Weapon).AttackFor(act) is Attack a && b.ActionTime >= a.Windup)
            {
                _fired = true;
                if (_session.Snapshot!.Self.Pack[ItemId.Bolt] > 0) { _t.Sound.Play("crossbow", player + Vector3.up * 1.3f); _t.Camera.Kick(-Space.Heading(b.Yaw) * 0.18f); _t.Input.Rumble(0.3f, 0.6f, 0.1f); }
                else _t.Sound.Play("refuse");
            }
            _lines.Dodge(player, up && act == ActionId.Dodge);
            Vector3 heading = Space.Heading(_intent.Yaw);
            float reach = !ranged || !up ? 0 : (float)_session.Physics.Raycast(_session.View.X, _session.View.Y + 1.25, _session.View.Z, StableMath.Sin(_intent.Yaw), 0, StableMath.Cos(_intent.Yaw), 26);
            bool aims = ranged && up && !_t.Interface.IsBusy && (act == ActionId.Block || act == ActionId.Light1 || act == ActionId.Light2 || act == ActionId.Heavy || _danger.Level > 0.4);
            _lines.Aim(player, heading, Mathf.Max(1.5f, reach), aims, _groundAt, dt);
        }
        private bool _fired;

        private void Look(Vector3 player, Remote? beast, bool up, float dt)
        {
            float lead = 0;
            if (_t.Settings.LeadsAim && up && !_t.Interface.IsBusy)
            {
                if (_t.Input.Gamepad) lead = 0.6f;
                else { Vector2 p = _t.Input.Pointer; lead = Mathf.Clamp01(new Vector2(p.x / Mathf.Max(1, Screen.width) * 2 - 1, p.y / Mathf.Max(1, Screen.height) * 2 - 1).magnitude); }
            }
            _solemn = Mathf.MoveTowards(_solemn, _t.Interface.Moments.IsTrophyOpen || !up ? 1 : 0, dt * 0.35f);
            bool fight = _danger.Phase > 0 && beast != null;
            _t.Camera.Follow(new Shot { player = player, lead = Space.Heading(_intent.Yaw) * lead, beast = fight ? Space.Point(beast!.Pose) : (Vector3?)null, bossPhase = fight ? _danger.Phase : 0, solemn = Mathf.SmoothStep(0, 1, _solemn) }, dt);
            _t.World.SetFocus(player);
            _t.World.SetIndoor(_shelter);
            _t.Sound.Listen(player + Vector3.up * 1.6f, _t.Camera.Yaw);
        }

        private void Mood(SnapshotMessage s, Vector3 player, bool up, float dt)
        {
            if (Time.time > _nextPlace)
            {
                _nextPlace = Time.time + 0.25f;
                _place = _places.Place(_session.View.X, _session.View.Z);
                _shelter = (float)_places.Shelter(_session.View.X, _session.View.Z);
            }
            _t.Sound.Mood(new SoundMood
            {
                listener = player, place = _place, cycle = (float)s.World.Time, night = PhaseOf(s) == DayPhase.Night, weather = s.World.Weather.Name(), wetness = (float)s.World.Wetness,
                danger = (float)_danger.Level, beast = _danger.Beast?.Name() ?? "", bossPhase = _danger.Phase, hush = (float)_danger.Hush, health = up ? (float)(s.Self.Health / 100) : 1,
                breath = (float)((_session.Body?.Stamina ?? 100) / Stamina.Max), dead = !up, victory = _danger.Victory, indoors = _shelter > 0.5f,
            });
            _picture.Step(new PictureState
            {
                hurt = _feedback.Hurt, weak = up ? Mathf.Clamp01((0.35f - (float)s.Self.Health / 100) / 0.35f) : 0, dead = !up, pact = s.Self.IsUnderPact, spared = s.Self.IsSpared, dread = (float)_danger.Level, threat = _heralds.Threat,
            }, dt);
            if (up && _wasDown) _t.Sound.Play("parry", player + Vector3.up);
            _wasDown = !up;
        }

        private void ShowHud(SnapshotMessage s, Remote? beast, bool up, float dt)
        {
            HudView hud = _t.Interface.Hud;
            string? prompt = null;
            if (_target != null && !_t.Interface.IsBusy)
            {
                if (_target.Id != _promptFor || _target.State.Health != _promptHealth) { _promptFor = _target.Id; _promptHealth = _target.State.Health; _prompt = Words.Prompt(_target.State); }
                prompt = _prompt;
            }
            else _promptFor = -1;
            bool fight = _danger.Phase > 0 && beast != null && _danger.Beast != null;
            hud.Step(new HudFrame
            {
                snapshot = s, cycle = _session.Cycle, stamina = _session.Body?.Stamina ?? 0, prompt = up ? prompt : null, belt = _belt, gamepad = _t.Input.Gamepad, dt = dt,
                boss = fight ? Species.Of(_danger.Beast!.Value).Name : null, bossHealth = (float)(beast?.State.Health ?? 0), bossWord = beast != null && beast.State.Bare ? "Laid bare" : "",
            });
            if (_t.Settings.ShowsMeasure && Time.frameCount % 20 == 0) hud.Measure(Measure()); else if (!_t.Settings.ShowsMeasure) hud.Measure(null);
        }
        private int _promptFor = -1;
        private double? _promptHealth;
        private string? _prompt;
        private float _frameTime = 0.016f;

        private string Measure()
        {
            _frameTime = Mathf.Lerp(_frameTime, Time.smoothDeltaTime, 0.5f);
            Prediction? p = _session.Prediction;
            return $"{1 / Mathf.Max(0.0001f, _frameTime):0} pictures a second, {_frameTime * 1000:0.0} ms\nanswer in {_session.Ping:0} ms, {p?.Pending ?? 0} steps ahead\n{p?.Corrections ?? 0} corrections, last {(p?.Error ?? 0) * 100:0.0} cm\n{_session.Remotes.Count} things near\nat {_session.View.X:0}, {_session.View.Y:0}, {_session.View.Z:0}, {_place}";
        }

        /// <summary>The trophy comes when the dust has settled, and never during a fight.</summary>
        private void ShowTrophy(bool up)
        {
            if (_trophies.Count == 0 || !up || _t.Interface.IsBusy || _danger.Phase > 0 || (_trophyAt > 0 && Time.time < _trophyAt)) { if (_trophies.Count > 0 && _trophyAt <= 0) _trophyAt = Time.time + 5; return; }
            if (_trophyAt <= 0) { _trophyAt = Time.time + 5; return; }
            (TrophyId id, int degree) = _trophies.Dequeue();
            _trophyAt = 0;
            _t.Interface.Moments.ShowTrophy(id, degree, () => _t.Interface.Hud.Note("It is in your journal. Up to three are worn at once."));
        }
        private float _trophyAt;

        // --- Endings ---

        /// <summary>The character is dead. The place stays in view, without them.</summary>
        public void Died()
        {
            _t.Interface.Close();
            _intent.Clear(); _aimed = false; _belt = 0;
            _danger.Reset(); _feedback.Reset(); _trophies.Clear();
            _t.Veils.ClearAll();
        }

        /// <summary>Somebody new has been welcomed in place of the dead.</summary>
        public void Begin() { _stage.RemoveSelf(); _t.Interface.Hud.Reset(); _aimed = false; }

        public void Dispose()
        {
            _noMoreLightning();
            _session.Happened -= Hear;
            _session.Left -= _stage.Remove;
            _t.Sound.Occlusion = null;
            _t.Veils.ClearAll();
            _picture.Dispose();
            _stage.Dispose();
            _session.Dispose();
        }
    }
}
