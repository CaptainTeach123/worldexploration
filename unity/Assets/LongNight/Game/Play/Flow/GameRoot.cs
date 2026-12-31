#nullable enable
using System;
using System.IO;
using System.Threading.Tasks;
using LongNight.Contracts;
using LongNight.Interface;
using LongNight.Rules;
using LongNight.Session;
using LongNight.Sound;
using LongNight.View;
using UnityEngine;

namespace LongNight.Play
{
    /// <summary>
    /// The game itself. It needs nothing but a scene with a world in it: it makes its own camera, interface, sound and
    /// characters, and finds the rest by the interfaces that they offer.
    /// </summary>
    public sealed class GameRoot : MonoBehaviour
    {
        private enum State { Title, Opening, Playing, Leaving }

        private Tools _t = null!;
        private TitleScene? _title;
        private Visit? _visit;
        private ServerLoop? _server;
        private bool _hasShortcuts;
        private FileSaves? _saves;
        private State _state;
        private string _world = Profile.Solo, _address = "";
        private CallingId _calling;
        private string? _notice;
        private bool _canPause;
        private float _reconnectAt;
        private int _tries;
        private double _clock = 1;
        private int _faults;
        private string? _trouble;

        /// <summary>
        /// A scene that has a world but no game gets one. Editor scenes for looking at a single thing have no world, and are
        /// left alone.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Appear()
        {
            if (FindFirstObjectByType<GameRoot>() == null && WorldExtras.Find<IWorldView>() != null) new GameObject("The Long Night").AddComponent<GameRoot>();
        }

        private static string Folder => Application.persistentDataPath;

        private void Awake()
        {
            Application.runInBackground = true;
            PlayAssets assets = PlayAssets.Load();
            var profile = new Profile(Path.Combine(Folder, "profile.json"));
            _t = new Tools { Assets = assets, Profile = profile, Root = transform, Input = new InputReader(profile) };
            _t.World = WorldExtras.Find<IWorldView>() ?? Bare();
            _t.Characters = WorldExtras.FindCharacters() ?? Plain();
            _t.Camera = MakeCamera();
            _t.Interface = InterfaceRoot.Create(transform, assets.panel);
            _t.Interface.KeyName = _t.Input.NameOf;
            _t.Sound = SoundBoard.Create(transform, assets.sounds);
            _t.Specks = new Specks(transform, assets);
            _t.Marks = _t.World as IDecalView ?? new MarkBoard(transform, assets);
            _t.Veils = new VeilView(transform, assets.Material("veil"));
            _t.Settings = new Settings(profile, _t.Sound, _t.Camera, _t.Input, _t.Interface);

            InterfaceRoot ui = _t.Interface;
            ui.Heard += cue => _t.Sound.Play(cue);
            ui.SettingsClosed += _t.Settings.Save;
            BeltPlaces belt = ui.Pages.Belt;
            belt.Read(profile["belt"]);
            belt.Changed += () => { profile["belt"] = belt.Write(); profile.Save(); };
            TitleView title = ui.Title;
            title.Name = profile["name"] ?? "";
            title.Address = profile["address"] ?? "";
            title.Chosen += c => { profile.Calling = c; _title?.Dress(c); };
            // Whoever picks a calling hears who that is.
            title.Picked += c => _t.Sound.Tell("story_" + c.Name());
            title.Go += Go;
            title.Settings += ui.OpenSettings;
            title.Quit += Quit;
            title.Describe(c => profile.Token(Profile.Solo, c) != null ? $"Your {Callings.Get(c).Name.ToLowerInvariant()} is still on the road, and goes on from there." : "");
            ShowTitle(null);
        }

        /// <summary>A mixer forgets what it was told before its first frame.</summary>
        private void Start() => _t.Settings.Apply();

        private IWorldView Bare()
        {
            Debug.LogWarning("[Long Night] This scene has no world, so a bare one of blocks stands in. Choose Long Night > Build Everything and open the scene that it makes.");
            return BareWorld.Create(transform);
        }

        private ICharacterFactory Plain()
        {
            Debug.LogWarning("[Long Night] No characters were found, so plain figures stand in for them. Choose Long Night > Build Everything.");
            return new PlainFigures(transform);
        }

        private OverheadCamera MakeCamera()
        {
            // Only one camera may draw, and the world looks for the one with this tag.
            foreach (Camera other in FindObjectsByType<Camera>(FindObjectsSortMode.None)) other.gameObject.SetActive(false);
            var go = new GameObject("Camera") { tag = "MainCamera" };
            go.transform.SetParent(transform, false);
            go.AddComponent<Camera>();
            return go.AddComponent<OverheadCamera>();
        }

        // --- The title ---

        private void ShowTitle(string? notice)
        {
            _state = State.Title;
            _title ??= new TitleScene(_t);
            _t.Interface.Hud.Show(false);
            _t.Interface.Moments.HideDeath();
            TitleView title = _t.Interface.Title;
            title.Choose(_t.Profile.Calling);
            title.Busy(false);
            title.Note(notice ?? Hint(), notice != null);
            title.Show(true);
            _t.Interface.FadeTo(0, 2.5f);
        }

        private string Hint()
        {
            InputReader i = _t.Input;
            string K(PlayAction a) => i.NameOf(a);
            if (i.Gamepad) return $"The left stick walks and the right one aims. {K(PlayAction.Light)} strikes, {K(PlayAction.Guard)} guards, {K(PlayAction.Dodge)} dodges, {K(PlayAction.Interact)} speaks and gathers.";
            return $"{K(PlayAction.Forward)} {K(PlayAction.Left)} {K(PlayAction.Back)} {K(PlayAction.Right)} walk, and you look where the mouse points. {K(PlayAction.Light)} strikes, {K(PlayAction.Guard)} guards, {K(PlayAction.Dodge)} dodges. {K(PlayAction.Lantern)} lights the lantern, {K(PlayAction.Camp)} makes a fire, {K(PlayAction.Interact)} speaks and gathers, {K(PlayAction.Journal)} opens the journal, {K(PlayAction.Pack)} your pack, {K(PlayAction.Map)} the map, and {K(PlayAction.WayOut)} shows the way out.";
        }

        private async void Go(Way way)
        {
            if (_state != State.Title) return;
            TitleView title = _t.Interface.Title;
            _state = State.Opening;
            title.Busy(true);
            _t.Sound.Tell(null);
            title.Note(way == Way.Join ? "Knocking…" : "Opening the gate…");
            Profile profile = _t.Profile;
            string name = title.Name.Length > 0 ? title.Name : "Traveller";
            profile["name"] = name; profile.Calling = _calling = title.Calling;
            if (way == Way.Join) profile["address"] = title.Address;
            try
            {
                profile.Save();
                await Enter(way, title.Address, name);
            }
            catch (Exception e)
            {
                if (!(e is IOException) && !(e is InvalidOperationException)) Debug.LogException(e);
                if (this == null) return;
                CloseWorld();
                ShowTitle(e.Message);
            }
        }

        private async Task Enter(Way way, string address, string name)
        {
            IServerLink link;
            if (way == Way.Join)
            {
                _world = address.ToLowerInvariant(); _address = address;
                link = await NetClient.ConnectAsync(address);
            }
            else
            {
                _world = Profile.Solo; _address = "";
                link = await Open(way == Way.Open);
            }
            _canPause = way == Way.Alone;
            // Building the map takes a moment, and each side needs its own.
            WorldMap map = await Task.Run(() => new WorldMap());
            if (this == null) { link.Dispose(); return; }
            var session = new ClientSession(link, map, new PlainPhysics(map));
            string? refused = null;
            bool welcomed = false;
            session.Joined += token => { welcomed = true; _t.Profile.Remember(_world, _calling, token); _t.Profile.Save(); };
            session.Refused += why => refused = why;
            session.Waiting += why => _t.Interface.Title.Note(why);
            session.Closed += why => refused ??= why;
            session.Join(name, _t.Profile.Token(_world, _calling), _calling);
            DeathReport? past = null;
            void DiedBefore(DeathReport r) => past = r;
            session.Died += DiedBefore;
            double patience = _clock + 30;
            while (!welcomed || session.Snapshot == null)
            {
                await Task.Yield();
                if (this == null) { session.Dispose(); return; }
                session.Update(_clock, 0);
                if (past != null)
                {
                    // This character died while the player was away. The next one has to be somebody new.
                    _t.Profile.Forget(_world, _calling); past = null;
                    session.Join(name, null, _calling);
                }
                if (refused != null) { session.Dispose(); throw new InvalidOperationException(refused); }
                if (_server?.Fault != null) { session.Dispose(); Debug.LogException(_server.Fault); throw new InvalidOperationException(_server.Problem ?? "The world has stopped."); }
                if (_clock > patience) { session.Dispose(); throw new InvalidOperationException("The server did not answer."); }
            }
            session.Died -= DiedBefore;
            _t.Interface.FadeTo(1, 0.9f);
            await Seconds(1);
            Begin(session);
        }

        /// <summary>Starts the server of one's own world on its thread.</summary>
        private async Task<IServerLink> Open(bool toOthers)
        {
            _saves = new FileSaves(Path.Combine(Folder, "world"));
            FileSaves saves = _saves;
            WorldSave? world = await Task.Run(saves.LoadWorld);
            _server = new ServerLoop(new ServerLoopOptions
            {
                World = world, Port = toOthers ? NetHost.DefaultPort : (int?)null,
                Game = new GameServerOptions { Persistence = saves, Seed = (uint)Environment.TickCount, AllowDevCommands = _hasShortcuts = Application.isEditor && !toOthers },
            });
            IServerLink link = _server.Join();
            while (!_server.IsReady) await Task.Yield();
            if (_server.Fault != null) { Debug.LogException(_server.Fault); throw new InvalidOperationException(_server.Problem ?? "The world could not be opened."); }
            if (toOthers) _notice = _server.Port > 0 ? $"Your world is open. Friends join at {string.Join(" or ", NetHost.LocalAddresses())}, port {_server.Port}." : _server.Problem;
            return link;
        }

        private async Task Seconds(float seconds) { for (float end = Time.unscaledTime + seconds; Time.unscaledTime < end && this != null;) await Task.Yield(); }

        private async void Begin(ClientSession session)
        {
            if (this == null) { session.Dispose(); return; }
            InterfaceRoot ui = _t.Interface;
            ui.Title.Show(false);
            _title?.Dispose(); _title = null;
            _visit = new Visit(_t, session, _world, Leave, Quit) { HasShortcuts = _hasShortcuts };
            session.Died += Died;
            session.Closed += LostConnection;
            session.Joined += _ => { if (_visit != null && ui.Moments.IsDeathOpen) { _visit.Begin(); ui.Moments.HideDeath(); _t.Sound.Play("quest"); } };
            session.Waiting += ui.Moments.DeathNote;
            _state = State.Playing; _tries = 0; _reconnectAt = 0;
            ui.Hud.Show(true);
            Vector3 at = Space.Point(session.View);
            _t.Camera.Cut(at);
            _t.World.SetFocus(at);
            // The land round the player is brought in behind the black.
            for (float end = Time.unscaledTime + 20; !_t.World.Ready && Time.unscaledTime < end && this != null;) await Task.Yield();
            await Seconds(0.4f);
            if (this == null || _state != State.Playing) return;
            ui.FadeTo(0, 2.2f);
            if (_notice != null) { ui.Hud.Note(_notice); _notice = null; }
            if (session.Snapshot!.Quest.Stage == 0 && _t.Profile["told"] == null) { _t.Profile["told"] = "yes"; _t.Profile.Save(); _t.Sound.Play("narration"); }
        }

        // --- Playing ---

        private void Update()
        {
            float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime);
            _clock += Time.unscaledDeltaTime;
            _t.Input.Step();
            try
            {
                if (_state == State.Title || _state == State.Opening) { StepTitle(dt); return; }
                if (_visit == null) return;
                bool rests = _canPause && _t.Interface.WantsPause;
                if (_server != null) _server.IsPaused = rests;
                _visit.Step(_clock, dt, rests);
                _t.Sound.Menu = _t.Interface.IsPageOpen;
                if (_reconnectAt > 0 && Time.unscaledTime > _reconnectAt) Reconnect();
                ReportSaves();
                if (_server?.Fault != null && _state == State.Playing) { Debug.LogException(_server.Fault); string why = _server.Problem ?? "The world has stopped."; LeaveFor(why); }
                _faults = 0;
            }
            catch (Exception e)
            {
                // A fault while drawing must be seen, and must not fill the log.
                if (_faults++ == 0) Debug.LogException(e);
                if (_faults == 60) _t.Interface.Hud.Note("Something went wrong: " + e.Message + " Leave for the title and come back.");
            }
            Point();
        }

        private void LateUpdate() { if (_t.Marks is MarkBoard board) board.Step(); }

        private void StepTitle(float dt)
        {
            _title?.Step(dt);
            // Marks of the world that was left still have to fade.
            _t.Veils.Step(dt);
            if (_t.Interface.IsPageOpen)
            {
                if (_t.Input.ClosesPage) _t.Interface.Close();
                else if (_t.Input.TurnsPage != 0) _t.Interface.TurnPage(_t.Input.TurnsPage);
            }
            Cursor.visible = !_t.Input.Gamepad;
            Cursor.lockState = CursorLockMode.None;
        }

        private void Point()
        {
            bool visible = !_t.Input.Gamepad;
            if (Cursor.visible != visible) Cursor.visible = visible;
            CursorLockMode wanted = _t.Interface.IsBusy || Application.isEditor ? CursorLockMode.None : CursorLockMode.Confined;
            if (Cursor.lockState != wanted) Cursor.lockState = wanted;
        }

        private void ReportSaves()
        {
            string? trouble = _saves?.Trouble;
            if (trouble == _trouble) return;
            _trouble = trouble;
            if (trouble != null) { _t.Interface.Hud.Note(trouble); Debug.LogWarning("[Long Night] " + trouble); }
        }

        private void Died(DeathReport report)
        {
            _visit!.Died();
            _t.Profile.Forget(_world, _calling);
            _t.Profile.Save();
            _t.Interface.Moments.ShowDeath(report, Return, Leave);
        }

        /// <summary>Comes back as somebody new, in the same world.</summary>
        private void Return(CallingId calling)
        {
            _calling = calling;
            _t.Profile.Calling = calling; _t.Profile.Save();
            _t.Interface.Moments.DeathNote("");
            // A living character of that calling in this world goes on from where they stand.
            _visit!.Session.Join(_t.Profile["name"] ?? "Traveller", _t.Profile.Token(_world, calling), calling);
        }

        // --- A lost connection ---

        private void LostConnection(string why)
        {
            if (_state != State.Playing || _address.Length == 0) return;
            _t.Interface.Hud.Note(why + " Trying again…");
            _tries = 0; _reconnectAt = Time.unscaledTime + 1;
        }

        private async void Reconnect()
        {
            _reconnectAt = 0;
            try
            {
                NetClient link = await NetClient.ConnectAsync(_address);
                if (this == null || _visit == null || _state != State.Playing) { link.Dispose(); return; }
                _visit.Session.Continue(link, _t.Profile["name"] ?? "Traveller", _t.Profile.Token(_world, _calling), _calling);
                _t.Interface.Hud.Note("You are back.");
            }
            catch (IOException)
            {
                if (this == null || _state != State.Playing) return;
                if (++_tries < 20) _reconnectAt = Time.unscaledTime + 1.5f;
                else LeaveFor("The host is gone.");
            }
        }

        // --- Leaving ---

        private void Leave() => LeaveFor(null);

        private async void LeaveFor(string? why)
        {
            if (_state != State.Playing) return;
            _state = State.Leaving;
            _t.Interface.Close();
            _t.Interface.FadeTo(1, 0.8f);
            await Seconds(0.9f);
            if (this == null) return;
            CloseWorld();
            ShowTitle(why);
        }

        private void CloseWorld()
        {
            _visit?.Dispose(); _visit = null;
            if (_t.Sound != null) _t.Sound.Menu = false;
            _server?.Dispose(); _server = null; _hasShortcuts = false;
            _saves?.Flush(); _saves = null;
        }

        private void Quit()
        {
            CloseWorld();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnDestroy()
        {
            if (_t == null) return;
            CloseWorld();
            _title?.Dispose();
            _t.Veils?.Dispose();
            // Not yet there when something went wrong at the very beginning.
            _t.Input?.Dispose();
            _t.Profile?.Save();
        }
    }
}
