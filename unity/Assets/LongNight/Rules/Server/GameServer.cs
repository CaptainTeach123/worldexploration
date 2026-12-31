#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    /// <summary>
    /// The authoritative game. It runs in a dedicated server for company play and inside the game itself for solo
    /// play, and knows nothing of pictures, sockets or files. Everything a client asks for is checked here.
    /// <para>Call everything from one thread. The class is split by subject over the files named GameServer.*.cs.</para>
    /// </summary>
    public sealed partial class GameServer
    {
        private const double Dt = Simulation.Step;
        private const int SaveEvery = Simulation.TickRate * 30;

        private readonly IPersistence? _persistence;
        private readonly bool _devCommands, _gathersEvents;
        private readonly Rng _random;
        /// <summary>For packs and for spoils alone, so that neither changes the weather, the town or the hunts of the great beasts.</summary>
        private readonly Rng _packRandom, _spoilRandom;
        private readonly Pace _pace;
        private readonly WeatherSystem _weather;
        private readonly ITown _town;
        private readonly uint _wildSeed;
        /// <summary>What every client is told, for animals and for the crowd.</summary>
        internal uint WildSeed => _wildSeed;
        /// <summary>For tests.</summary>
        internal ITown TownOf => _town;
        private readonly List<ServerPlayer> _players = new List<ServerPlayer>();
        private readonly List<Beast> _beasts = new List<Beast>();
        private readonly List<Townsperson> _people = new List<Townsperson>();
        private readonly Dictionary<int, Townsperson> _peopleById = new Dictionary<int, Townsperson>();
        private readonly ThingList _things = new ThingList();
        /// <summary>Every place where something can be gathered, always in the same order. Saves refer to places by number.</summary>
        private readonly List<Thing> _gatherSpots = new List<Thing>();
        private readonly List<GroundPoint> _focus = new List<GroundPoint>();
        private int _lastId;
        private DayPhase _lastPhase = DayPhase.Day;
        /// <summary>When the bells toll next. Zero when they are silent.</summary>
        private double _bellAt;

        public GameServer(WorldMap map, GameServerOptions? options = null)
        {
            options ??= new GameServerOptions();
            Map = map;
            Clock = new DayClock(options.Cycle);
            _pace = options.Pace ?? Pace.Of(options.Cycle);
            _weather = new WeatherSystem(_pace);
            Physics = options.Physics?.Invoke(map) ?? new PlainPhysics(map);
            _random = new Rng(options.Seed);
            _devCommands = options.AllowDevCommands; _gathersEvents = options.GathersEvents;
            _persistence = options.Persistence;
            _huntRandom = new Rng(unchecked(options.Seed * 2654435761u + 97));
            _packRandom = new Rng(unchecked(options.Seed * 1566083941u + 6151));
            _spoilRandom = new Rng(unchecked(options.Seed * 1181783497u + 7741));
            HasPacks = options.Packs && options.Hunts; HasSpoils = options.Spoils; Grows = options.Grows;
            _charms = new Charms(this);
            Director = new Director(this, _huntRandom);
            PackDirector = new PackDirector(this, _packRandom); Turns = new Turns(this); Taunts = new Taunts(this);
            _hunts = options.Hunts;
            _wildSeed = unchecked(options.Seed * 747796405u + 2891336453u);

            // The order below decides every id and the first random numbers.
            foreach (Territory t in map.Territories) { var b = new Beast(NextId(), t, this); _beasts.Add(b); _foes.Add(b); }
            // The recordings of the browser version were made with everybody sent from everywhere.
            _townsfolkRadius = options.Town == null ? Simulation.TownsfolkRadius : Simulation.InterestRadius;
            _town = options.Town?.Invoke(this, _players, _random) ?? new TownFolk(this, _players, options.Seed);
            foreach (PersonInfo info in _town.Residents)
            {
                var person = new Townsperson(NextId(), info, map.Height(info.X, info.Z), _random.Next() * 6);
                _people.Add(person);
                _peopleById.Add(person.Id, person);
            }
            _town.Begin(_people);
            foreach (GatherSpot g in map.Gather) AddGatherSpot(g, _random.Next() * 6, null);
            foreach (GatherSpot g in Forage.Build(map)) AddGatherSpot(g, (g.X * 7 + g.Z) % 6.28, CallingId.Farmer);
            foreach (ClueSpot c in map.Clues) Place(EntityKind.Clue, c.X, c.Z).Clue = c.Id;
            // After everything else, so that older saves still mean the same places.
            foreach (GatherSpot g in map.Herbs) AddGatherSpot(g, (g.X * 7 + g.Z) % 6.28, CallingId.Professor).AtDawn = g.Count;
        }

        public WorldMap Map { get; }
        public IPhysics Physics { get; }
        public DayClock Clock { get; }
        /// <summary>Seconds since the server began.</summary>
        public double Now { get; private set; }
        public long TickCount { get; private set; }
        public Weather Weather => _weather.Current;
        public bool GateOpen { get; private set; } = true;
        /// <summary>Progress of the expedition.</summary>
        public int Stage { get; private set; }
        /// <summary>Players in the world, with those whose place is being held.</summary>
        public int PlayerCount => _players.Count;
        public int EntityCount => _players.Count + _beasts.Count + _people.Count + _things.Count;
        /// <summary>The five beasts, in the order of <see cref="CreatureKind"/>, whether they are awake or not.</summary>
        public IReadOnlyList<Beast> Beasts => _beasts;
        public IReadOnlyList<Grave> Graves => _graves;
        /// <summary>Beasts that will never return to this world.</summary>
        public IReadOnlyCollection<CreatureKind> Slain => Director.Slain;
        public IReadOnlyList<Townsperson> Townspeople => _people;

        /// <summary>What of the new night takes place. See <see cref="GameServerOptions"/>.</summary>
        internal bool HasPacks { get; }
        internal bool HasSpoils { get; }
        internal bool Grows { get; }

        internal List<ServerPlayer> Players => _players;
        internal ThingList Things => _things;
        internal Rng Random => _random;
        internal WeatherSystem WeatherSystem => _weather;
        /// <summary>How long everything lasts that belongs to the day.</summary>
        public Pace Pace => _pace;

        /// <summary>One step of <see cref="Simulation.Step"/> seconds.</summary>
        public void Tick()
        {
            FinishJoins();
            Now += Dt;
            TickCount++;
            StepRest();
            Clock.Advance(_dayDt);
            if (Clock.Phase != _lastPhase) { _lastPhase = Clock.Phase; BeginPhase(Clock.Phase); }
            _weather.Advance(_dayDt, _random);
            TollBells();
            if (TickCount % 10 == 0) FocusOnPlayers(6);
            ForgetOldNoises();
            StepPlayers();
            StepAuras();
            if (_hunts && TickCount % DirectorEvery == 0) Director.Step();
            LookAtPrey();
            StepBeasts();
            StepPacks();
            StepHooks();
            StepTelegraphs();
            LetNewcomersIn();
            StepTown();
            StepThings();
            _things.RemoveMarked();
            if (TickCount % Simulation.SnapshotEvery == 0) Broadcast(); else if (!_gathersEvents) TellEvents();
            if (TickCount % SaveEvery == 0) SaveAll();
        }

        private int NextId() => ++_lastId;

        private Thing AddGatherSpot(GatherSpot spot, double yaw, CallingId? onlyFor)
        {
            Thing t = Place(EntityKind.Gather, spot.X, spot.Z);
            t.Item = spot.Item; t.Amount = spot.Count; t.Yaw = yaw; t.OnlyFor = onlyFor;
            _gatherSpots.Add(t);
            return t;
        }

        /// <summary>Puts a new thing on the ground.</summary>
        private Thing Place(EntityKind kind, double x, double z) => Place(kind, x, Physics.GroundHeight(x, z), z);

        private Thing Place(EntityKind kind, double x, double y, double z)
        {
            var thing = new Thing(kind, x, y, z) { Id = NextId(), Since = Now };
            _things.Add(thing);
            return thing;
        }

        private void FocusOnPlayers(int budget = int.MaxValue)
        {
            _focus.Clear();
            foreach (ServerPlayer p in _players) _focus.Add(new GroundPoint(p.Body.X, p.Body.Z));
            Physics.Focus(_focus, budget);
        }

        // --- The day ---

        private void BeginPhase(DayPhase phase)
        {
            Tell(new PhaseEvent(phase));
            Director.BeginPhase(phase);
            if (HasPacks) { PackDirector.BeginPhase(phase); if (phase == DayPhase.Day) BurnPacks(); }
            switch (phase)
            {
                case DayPhase.Dusk: _bellAt = Now + 4; ClearMusters(); _charms.BeginDusk(); break;
                case DayPhase.Night: PlaySound("gate_call", 0, 30, -112, 1); SetGate(false); break;
                case DayPhase.Day:
                    SetGate(true);
                    foreach (Thing t in _gatherSpots) if (t.AtDawn > 0) t.Amount = t.AtDawn;
                    foreach (ServerPlayer p in _players) { p.TimesFallen = 0; if (p.IsUp && p.IsHere) p.Dawns++; }
                    ClearMusters();
                    break;
            }
        }

        private void SetGate(bool open)
        {
            if (open == GateOpen) return;
            GateOpen = open;
            Physics.SetGate(open);
            PlaySound("gate", 0, 27, -118, 1);
        }

        /// <summary>The cathedral tolls through dusk, and now and then stops early.</summary>
        private void TollBells()
        {
            if (_bellAt == 0 || Now <= _bellAt) return;
            PlaySound("bell", 0, 60, 34, 1);
            _bellAt = Clock.Phase == DayPhase.Dusk && _random.Next() < 0.94 ? Now + _pace.BellEvery : 0;
        }

        private void StepTown()
        {
            foreach (QueuedEvent e in _events)
                if (e.Event is SayEvent say && _peopleById.TryGetValue(say.Speaker, out Townsperson? speaker)) _town.Speak(speaker, say.Text.Length, Now);
            _town.Step(Dt, Now, TickCount, Clock);
            if (_town.State != null) Physics.SetShops(_town.State.Shops.ToBits());
        }

        /// <summary>Lamps, doors, shutters, windows, smoke and stalls. Null in a world without a town of its own.</summary>
        public TownState? Town => _town.State;

        /// <summary>Somebody calls out in the street. Only those close by are told. True when anybody was.</summary>
        internal bool CallOut(Townsperson n, string line, double reach)
        {
            bool heard = false;
            foreach (ServerPlayer p in _players)
            {
                if (!p.IsHere || p.DistanceTo(n.X, n.Z) > reach) continue;
                Tell(new SayEvent(n.Id, n.Info.Name, line), p);
                heard = true;
            }
            return heard;
        }

        // --- The expedition ---

        private void Advance(TriggerKind kind, string subject)
        {
            if (Stage >= Expedition.StageCount || !Expedition.Get(Stage).Until.Equals(new Trigger(kind, subject))) return;
            Stage++;
            int reward = Expedition.Get(Stage).Reward;
            if (reward == 0) return;
            foreach (ServerPlayer p in _players) { Gain(p, ItemId.Coin, reward); Toast(p, $"{reward} coin"); }
        }
    }
}
