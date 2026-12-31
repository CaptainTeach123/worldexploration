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
    internal sealed partial class Visit : IDisposable
    {
        private readonly Tools _t;
        private readonly ClientSession _session;
        private readonly Action<TownState, TownPlan>? _showTown;
        private TownState? _shownTown;
        private TownParts? _town;
        private bool _hasTown;
        private readonly Stage _stage;
        private readonly Heralds _heralds;
        private readonly Feedback _feedback;
        private readonly Auras _auras;
        private readonly Chains _chains;
        private readonly Lines _lines;
        private readonly Picture _picture;
        private readonly IntentMaker _intent = new IntentMaker();
        private readonly Danger _danger = new Danger();
        private readonly PackSense _pack = new PackSense();
        private readonly TauntBook _taunts = new TauntBook(new System.Random());
        private readonly Action<WildLife?>? _showWild;
        private readonly Wilds _wilds;
        private readonly Streets _streets;
        private readonly CrowdStage _crowd;
        private readonly Surroundings _places;
        private readonly WayKeeper _ways;
        private readonly Queue<(TrophyId Id, int Degree)> _trophies = new Queue<(TrophyId, int)>();
        private readonly List<PartyMember> _near = new List<PartyMember>();
        private readonly Action _noMoreLightning, _noMoreSounds;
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
        public Visit(Tools tools, ClientSession session, string world, Action leave, Action quit)
        {
            _t = tools; _session = session; _leave = leave; _quit = quit;
            _places = new Surroundings(session.Map);
            _stage = new Stage(tools.Root, tools.Assets, tools.World, tools.Characters, tools.Sound, tools.Camera, tools.Specks);
            _heralds = new Heralds(tools.Veils, _stage, tools.Marks, tools.Input);
            _feedback = new Feedback(_stage, tools.Camera, tools.Marks, tools.Input, tools.Sound);
            _auras = new Auras(_stage, tools.Camera, tools.Input, tools.Assets.Material("veil"));
            _chains = new Chains(_stage, tools.Camera, tools.Input, tools.Assets);
            _lines = new Lines(_stage.Root, tools.Assets);
            _picture = new Picture(_stage.Root);
            _groundAt = p => tools.World.Surface(p, out _);
            _session.Controls = Controls;
            _session.IsUrgent = IsUrgent;
            _session.Happened += Hear;
            _session.Left += _stage.Remove;
            tools.Sound.Occlusion = Hidden;
            _noMoreLightning = WorldExtras.OnLightning(tools.World, away => tools.Sound.PlayLayer(new Layer("thunder", Mathf.Clamp(1.1f - away / 2200, 0.35f, 1), 1, away / 343), _stage.Ear + Vector3.up * 30, 1));
            _noMoreSounds = WorldExtras.OnSound(tools.World, (cue, strength, pitch, at) => tools.Sound.PlayLayer(new Layer(cue, strength, pitch), at, 1));
            WorldExtras.SetPhases(tools.World, session.Cycle);
            _showTown = WorldExtras.TownOf(tools.World);
            _showWild = WorldExtras.WildOf(tools.World);
            _wilds = new Wilds(session);
            _ways = new WayKeeper(tools, session, world);
            _streets = new Streets(session);
            _streets.Rings += Ring;
            _stage.Streets = _streets;
            _crowd = new CrowdStage(_stage, tools.Characters);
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
            p.Use = item => { if (_session.Snapshot != null) Use(item, _session.Snapshot.Self); };
            p.Pace = Pace.Of(_session.Cycle);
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

        // --- Every frame ---

        public void Step(double now, float dt, bool paused)
        {
            _now = now;
            ReadInput(dt);
            _session.Update(now, paused ? 0 : dt);
            SnapshotMessage? s = _session.Snapshot;
            if (s == null) return;
            _t.World.SetTime((float)s.World.Time, PhaseOf(s) == DayPhase.Night, s.World.Weather.Name(), (float)s.World.Wetness, s.World.GateOpen);
            if (_session.Town != null && _session.Town != _shownTown) 
            {
                _shownTown = _session.Town;
                _showTown?.Invoke(_shownTown, TownPlan.Of(_session.Map));
                if (!_hasTown) { _hasTown = true; _town = TownParts.Create(_stage.Root, _t.Assets, _t.Sound, _session.Map); }
                _town?.Tell(_shownTown);
                WorldExtras.Shops(_t.World, s.Self.Body.Calling);
            }
            bool up = s.Self.Health > 0 && _session.Body != null;
            Remote? beast = Targets.NearestBeast(_session.Remotes, _session.View, 90, out double distance);
            _danger.Step(distance, beast == null ? (CreatureKind?)null : Targets.CreatureOf(beast.State.Kind), beast?.State.Manner ?? 0, s.Telegraphs.Count > 0, s.World.Hush, dt);

            Remote? fiend = Targets.NearestFiend(_session.Remotes, _session.View, 60, out double fiendDistance);
            _pack.Step(fiendDistance, dt);
            _stage.SinceHush = _pack.SinceHush;

            Vector3 player = Space.Point(_session.View);
            _t.Specks.Ground((float)_session.View.Y);
            _streets.Step(paused ? 0 : dt);
            _stage.Step(_session, now, _intent.Yaw, distance < 28 || fiendDistance < 13, dt);
            _crowd.Step(_streets.Crowd, player + Vector3.up * 1.5f, dt);
            if (_town != null) _town.Also = _streets.Crowd?.Doors;
            _town?.Step(player, dt);
            _wilds.Step(paused ? 0 : dt);
            _showWild?.Invoke(_wilds.Life);
            HearStreets(s);
            _heralds.Step(_session, dt);
            _t.Veils.Step(dt);
            Strokes(player, up, dt);
            _feedback.Bloodiness = _t.Settings.Blood;
            _feedback.Step(_session, PhaseOf(s) == DayPhase.Night || _session.View.Y > 88, dt);

            StepCraft(up, dt);
            StepHook(up, dt);
            _target = up ? Targets.ToUse(_session.Remotes, _session.View, _intent.Yaw) : null;
            Look(player, beast, up, dt);
            StepWhisper(dt);
            ReadShortcuts(up);
            _ways.Step(s, up, _danger.Level > 0.35 || _pack.Press == PackPress.Pressed, dt);
            Mood(s, player, up, dt);
            ShowHud(s, beast, up, dt);
            ShowTrophy(up);
        }

        private DayPhase PhaseOf(SnapshotMessage s) { DayCycle c = _session.Cycle; return DayClock.PhaseAt(s.World.Time, c.Daylight / c.Length, (c.Daylight + c.Twilight) / c.Length); }

        // --- Endings ---

        /// <summary>The character is dead. The place stays in view, without them.</summary>
        public void Died()
        {
            _t.Interface.Close();
            _intent.Clear(); _aimed = false; _belt = 0;
            _danger.Reset(); _pack.Reset(); _feedback.Reset(); _trophies.Clear();
            _auras.Clear(); _chains.Clear(); _wish = null; _patient = null;
            _t.Veils.ClearAll();
        }

        /// <summary>Somebody new has been welcomed in place of the dead.</summary>
        public void Begin() { _stage.RemoveSelf(); _t.Interface.Hud.Reset(); _aimed = false; }

        public void Dispose()
        {
            _noMoreLightning();
            _ways.Dispose();
            _noMoreSounds();
            _session.Happened -= Hear;
            _session.Left -= _stage.Remove;
            _t.Sound.Occlusion = null;
            _t.Veils.ClearAll();
            _picture.Dispose();
            _auras.Dispose();
            _chains.Clear();
            _town?.Dispose();
            _crowd.Dispose();
            _stage.Dispose();
            _session.Dispose();
        }
    }
}
