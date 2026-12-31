#nullable enable
using System;
using LongNight.Contracts;
using LongNight.Day;
using LongNight.Rules;
using UnityEngine;

namespace LongNight.World
{
    /// <summary>
    /// The visible world. Buildings, props and stains stand in the scene "World". Land, trees, plants, lights, weather
    /// and light are brought to wherever the focus is.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class NightWorld : MonoBehaviour, IWorldView, IDecalView
    {
        [SerializeField] private WorldLibrary? library;
        [SerializeField] private Transform? gate;

        private LandSampler _land = null!;
        private GroundStreamer _ground = null!;
        private TreeStreamer _trees = null!;
        private PlantField _plants = null!;
        private Atmosphere _atmosphere = null!;
        private MistField _mist = null!;
        private LampField _lamps = null!;
        private Precipitation _precipitation = null!;
        private MarkField _marks = null!;
        private Cutaway _cutaway = null!;
        private Air _air, _airWanted;
        private Vector3 _focus;
        private DayCurve _curve = null!;
        private DayLook _look;
        private float _cycle = 0.9f, _wetness = 0.5f, _wetWanted = 0.5f, _indoor, _indoorWanted, _gateHeight, _wind = 0.4f, _night01 = 1;
        private bool _gateOpen = true, _focused, _started;
        private Camera? _camera;

        /// <summary>The world of the loaded scene, or null.</summary>
        public static NightWorld? Current { get; private set; }
        public bool Ready { get; private set; }
        public WorldLibrary? Library => library;
        /// <summary>The point that the camera looks at, on the ground.</summary>
        public Vector3 Focus => _focus;
        public float Cycle => _cycle;
        public DayCurve Curve => _curve;
        /// <summary>The light of the last frame, and how much of it is night, from 0 to 1.</summary>
        public ref readonly DayLook Look => ref _look;
        public float Night => _night01;
        /// <summary>The server has told how a house stands: where it is, windows, shutters, door, hearth.</summary>
        public event Action<Vector3, bool, bool, bool, bool>? HouseTold;
        /// <summary>A flash of lightning, with its distance in metres. Thunder follows it by a third of a second for each hundred metres.</summary>
        public event Action<float>? Lightning;

        /// <summary>The builder of the scene fills these in.</summary>
        public void Assign(WorldLibrary made, Transform portcullis) { library = made; gate = portcullis; }

        private void Awake()
        {
            if (library == null)
            {
                Debug.LogError("[Long Night] The world has no library. Choose Long Night > Build Everything, and open the scene that it makes.", this);
                enabled = false;
                return;
            }
            Current = this;
            DayCycle day = DayCycle.Default;
            _curve = new DayCurve(JsonUtility.FromJson<DayFile>(library.day.text), new DayPhases(0, day.Dawn / day.Length, day.Daylight / day.Length, (day.Daylight + day.Twilight) / day.Length));
            _focus = library.cityCentre;

            Transform near = Folder("Near the player");
            _land = new LandSampler(library);
            _ground = new GroundStreamer(library, _land, near);
            _trees = new TreeStreamer(library, near);
            _plants = new PlantField(library);
            _atmosphere = new Atmosphere(transform);
            _atmosphere.Lightning += away => Lightning?.Invoke(away);
            _mist = new MistField(library, _land, near);
            _lamps = new LampField(library, near);
            _precipitation = new Precipitation(library, _land, near);
            _marks = new MarkField(library, near);
            _cutaway = new Cutaway(library);
            _gateHeight = library.gateRaised;
            Shader.SetGlobalTexture(ShaderIds.Noise, library.noise);
            // The paving of the city lies round its middle.
            Shader.SetGlobalTexture(ShaderIds.Streets, library.streets != null ? library.streets : Texture2D.grayTexture);
            Shader.SetGlobalVector(ShaderIds.StreetsRect, new Vector4(-128, -128, 1 / 256f, library.streets != null ? 1 : 0));
            // Snow begins on the climb to the abbey and lies everywhere at its gate.
            Shader.SetGlobalVector(ShaderIds.Snow, new Vector4(library.abbeyCentre.z + 760, library.abbeyCentre.z + 140, 0, 0));
            NightQuality.Changed += ChangeQuality;
            _started = true;
        }

        private void ChangeQuality()
        {
            _atmosphere.SetRays(NightQuality.TracesRays);
            _atmosphere.SetFog(NightQuality.FogGrain);
            _lamps.Again();
            if (_camera != null) NightQuality.Prepare(_camera);
        }

        private Transform Folder(string title)
        {
            var o = new GameObject(title);
            o.transform.SetParent(transform, false);
            return o.transform;
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
            if (!_started) return;
            NightQuality.Changed -= ChangeQuality;
            _ground.Dispose();
            _atmosphere.Dispose();
        }

        /// <summary>When dusk and night begin, as shares of the cycle. Only needed when a server runs other lengths than the usual ones.</summary>
        public void SetPhases(double dusk, double nightfall)
        {
            // Dawn keeps its share of the daylight.
            var phases = new DayPhases(0, dusk * DayCycle.Default.Dawn / DayCycle.Default.Daylight, dusk, nightfall);
            if (_started && !_curve.Phases.Equals(phases)) _curve.Phases = phases;
        }

        /// <summary>
        /// What the server tells about the town: which lamps burn, which windows are lit, where a hearth smokes. Called
        /// whenever something in it has changed. Until then the town keeps the hours of World/day.json.
        /// </summary>
        public void SetTown(TownState state, TownPlan plan)
        {
            if (!_started) return;
            for (int i = 0; i < plan.Lamps.Count; i++) { Vector3 at = Point(plan.Lamps[i].Lamp); _lamps.Tell(at, state.Lamps[i]); LampTold?.Invoke(at, state.Lamps[i]); }
            for (int i = 0; i < plan.Houses.Count; i++) HouseTold?.Invoke(Point(plan.Houses[i].House), state.Windows[i], state.Shutters[i], state.Doors[i], state.Smoke[i]);
            _town = (state, plan);
            ShopsTold?.Invoke(state.Shops);
        }

        /// <summary>The same for a street lamp and whether it burns.</summary>
        public event Action<Vector3, bool>? LampTold;
        private (TownState State, TownPlan Plan)? _town;
        /// <summary>The last that was told, for whoever comes later.</summary>
        public void TellAgain() { if (_town is var (state, plan)) SetTown(state, plan); }

        /// <summary>The server has told which shops are open, by <see cref="ShopId"/>.</summary>
        public event Action<Marks>? ShopsTold;
        /// <summary>Traders show a merchant what they keep below the counter.</summary>
        public bool ShowsRare { get; private set; }
        public void SetBuyer(CallingId calling) => ShowsRare = calling == CallingId.Merchant;
        /// <summary>What a shop has on the shelf nearest to somebody, if he stands before one. Set by the shops.</summary>
        public Func<ShopId, Vector3, Goods?>? GoodsAt { get; set; }
        /// <summary>Something in the world makes a sound of its own: cue, strength, pitch and place.</summary>
        public event Action<string, float, float, Vector3>? Heard;
        public void Sound(string cue, float strength, float pitch, Vector3 at) => Heard?.Invoke(cue, strength, pitch, at);

        /// <summary>The small animals round the player, or null while there is no session.</summary>
        public WildLife? Wild { get; private set; }
        public void SetWild(WildLife? life) => Wild = life;

        private static Vector3 Point(Placement p) => new Vector3((float)UnitySpace.X(p.X), (float)p.Y, (float)p.Z);

        public void SetFocus(Vector3 p)
        {
            // A jump, such as entering the world, is filled at once behind a curtain instead of piece by piece.
            if (!_focused || (p - _focus).sqrMagnitude > 60 * 60) Ready = false;
            _focused = true;
            _focus = p;
        }

        public void SetTime(float cycle01, bool night, string weather, float wetness, bool gateOpen)
        {
            _cycle = Mathf.Repeat(cycle01, 1);
            _airWanted = Air.Of(weather);
            _wetWanted = wetness;
            _gateOpen = gateOpen;
        }

        public void SetIndoor(float k) => _indoorWanted = Mathf.Clamp01(k);

        public float Surface(Vector3 p, out string kind)
        {
            if (!_started) { kind = "mud"; return p.y; }
            float land = _land.Height(p.x, p.z);
            WorldLibrary w = library!;
            Vector3 onBridge = Quaternion.Euler(0, -w.bridgeYaw, 0) * (p - w.bridge);
            if (Mathf.Abs(onBridge.x) < w.bridgeHalfWidth && Mathf.Abs(onBridge.z) < w.bridgeHalfLength && p.y > w.bridge.y - 1.5f) { kind = "stone"; return w.bridge.y; }
            if (_cutaway.Inside(p, out Interior building)) { kind = building.floor; return land; }
            if (land < w.riverHeight - 0.15f && Mathf.Abs(p.z - w.bridge.z) < 260) { kind = "water"; return land; }
            if (p.z < w.abbeyCentre.z + 330) { kind = "snow"; return land; }
            Color32 g = _land.Weights(p.x, p.z);
            kind = g.b > 130 ? "cobble" : g.r > 120 ? "mud" : g.g > 120 ? "leaves" : "grass";
            return land;
        }

        public void Mark(string kind, Vector3 at, Vector3 along, float size, float seconds) { if (_started) _marks.Add(kind, at, along, size, seconds); }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (Ready)
            {
                _ground.Update(_focus, 1);
                _trees.Update(_focus, 24);
                _plants.Update(_focus, false);
            }
            else if (_focused)
            {
                _ground.Update(_focus, int.MaxValue);
                _trees.Update(_focus, int.MaxValue);
                _plants.Update(_focus, true);
                _air = _airWanted;
                _wetness = _wetWanted;
                Ready = true;
            }
            if (_camera == null || !_camera.isActiveAndEnabled) { _camera = Camera.main; if (_camera != null) NightQuality.Prepare(_camera); }
            _plants.Draw(_focus, _camera);
            float lifted = _cutaway.Update(_focus, _camera, dt);
            _indoor = Mathf.MoveTowards(_indoor, Mathf.Max(_indoorWanted, lifted), dt * 1.6f);
            _air.Drift(_airWanted, dt * 0.12f);
            _wetness = Mathf.MoveTowards(_wetness, _wetWanted, dt * 0.08f);
            _wind = Mathf.MoveTowards(_wind, 0.30f + _air.rain * 0.3f + _air.storm * 0.9f, dt * 0.1f);

            // The snapshots step twenty times a second. Between them the clock runs on by itself.
            _curve.Sample(Smooth(dt), out _look);
            _night01 = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(5.4f, 1.8f, _look.ev));
            float ground = _land.Height(_focus.x, _focus.z), snow = Mathf.InverseLerp(library!.abbeyCentre.z + 760, library.abbeyCentre.z + 140, _focus.z);
            _atmosphere.Update(_look, _air, _indoor, ground, _camera != null ? (_camera.transform.position - _focus).magnitude : 18, dt);
            _mist.Update(_focus, _atmosphere.Sheets);
            _lamps.Update(_focus, _curve, _shown, _wind, Time.time, dt);
            _precipitation.Update(_focus, _air.rain, snow, _wind, 1 - _indoor, dt);
            _marks.Update(dt);

            // The stones are never quite dry in this town, so that the moon always finds something to shine on.
            Shader.SetGlobalVector(ShaderIds.Weather, new Vector4(Mathf.Lerp(0.42f, 1, _wetness), _air.rain * (1 - snow), 0, _wind));
            Shader.SetGlobalVector(ShaderIds.Light, new Vector4(_night01, 1, Time.time, _atmosphere.FlashNow));
            MoveGate(dt);
        }

        private double _shown = -1;

        /// <summary>The time to show. It runs at the pace of the last changes and is drawn towards what the server said, so that shadows glide.</summary>
        private double Smooth(float dt)
        {
            double off = _shown < 0 ? 1 : _cycle - _shown;
            off -= Math.Round(off);
            if (_shown < 0 || Math.Abs(off) > 0.004) return _shown = _cycle;
            // Harder the further it is behind, because the hours go by six times as fast while a company rests by its fire.
            _shown = DayPhases.Wrap(_shown + dt / DayCycle.Default.Length + off * (1 - Math.Exp(-dt * (0.8 + Math.Abs(off) * 4000))));
            return _shown;
        }

        private void MoveGate(float dt)
        {
            if (gate == null) return;
            WorldLibrary w = library!;
            float to = _gateOpen ? w.gateRaised : 0, height = Mathf.MoveTowards(_gateHeight, to, dt * (_gateOpen ? w.gateRaiseSpeed : w.gateDropSpeed));
            if (Mathf.Approximately(height, _gateHeight) && Mathf.Approximately(gate.localPosition.y, height)) return;
            _gateHeight = height;
            Vector3 p = gate.localPosition;
            p.y = height;
            gate.localPosition = p;
        }
    }
}
