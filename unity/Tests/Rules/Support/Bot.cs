using System;
using System.Collections.Generic;
using System.Linq;

namespace LongNight.Rules.Tests
{
    /// <summary>A client for tests. It remembers everything it is told.</summary>
    internal sealed class Bot : IClientLink
    {
        private ClientConnection _connection = null!;
        private long _sequence;

        public int Id { get; private set; }
        public string Token { get; private set; } = "";
        public SnapshotMessage Snapshot { get; private set; } = null!;
        public string? Refused { get; private set; }
        public DeathReport? Death { get; private set; }
        public string? Waiting { get; private set; }
        public bool IsClosed { get; private set; }
        public List<GameEvent> Events { get; } = new List<GameEvent>();
        /// <summary>Every state of the town that was sent.</summary>
        public List<TownState> Towns { get; } = new List<TownState>();
        /// <summary>Told of every message, for tests that count them.</summary>
        public Action<ServerMessage>? Arrived { get; set; }
        public SelfState Self => Snapshot.Self;
        public IEnumerable<EntityState> Entities => Snapshot.Entities;
        public IEnumerable<string> Toasts => Events.OfType<ToastEvent>().Select(e => e.Text);
        public ShopEvent Shop => Events.OfType<ShopEvent>().Last();

        public static Bot Connect(GameServer server)
        {
            var bot = new Bot();
            bot._connection = server.Connect(bot);
            return bot;
        }

        public static Bot Join(GameServer server, string name, string? token = null, CallingId? calling = null)
        {
            Bot bot = Connect(server);
            bot.Send(new JoinMessage(Protocol.Version, name, token, calling));
            server.Tick(); server.Tick();
            return bot;
        }

        public void Send(ClientMessage? message) => _connection.Receive(message);
        public void Dev(string command, double a = 0, double b = 0) => Send(new DevMessage(command, a, b));
        /// <summary>One command, with an aim of its own.</summary>
        public void Aim(double yaw, Buttons buttons = Buttons.None, double x = 0, double z = 0) => Send(new InputMessage(new InputCommand(++_sequence, x, z, yaw, buttons)));
        public void Move(double x, double z, Buttons buttons = Buttons.None) => Send(new InputMessage(new InputCommand(++_sequence, x, z, GameMath.Heading(x, z), buttons)));
        public EntityState Find(Func<EntityState, bool> which) => Entities.First(which);
        public bool Sees(Func<EntityState, bool> which) => Entities.Any(which);

        public void Send(ServerMessage message)
        {
            Arrived?.Invoke(message);
            switch (message)
            {
                case WelcomeMessage m: Id = m.Id; Token = m.Token; _sequence = 0; break;
                case TownMessage m: Towns.Add(m.State); break;
                case SnapshotMessage m: Snapshot = m; break;
                case EventsMessage m: Events.AddRange(m.Events); break;
                case RefusedMessage m: Refused = m.Reason; break;
                case DeadMessage m: Death = m.Report; break;
                case WaitMessage m: Waiting = m.Reason; break;
            }
        }

        public void Close()
        {
            if (IsClosed) return;
            IsClosed = true;
            _connection.Closed();
        }
    }

    internal static class World
    {
        /// <summary>One map for all tests that were recorded in the browser game. NUnit runs them one after another.</summary>
        public static readonly WorldMap Map = WorldMap.Bare();

        public static readonly (double X, double Z) Inn = (-23.6, -14.5);
        public const string Bram = "Bram of the Drowned Lantern";

        /// <param name="isNew">With packs, spoils and growth. All that was measured before them keeps to the old night.</param>
        public static GameServer Server(DayCycle? cycle = null, uint seed = 1337, IPersistence? persistence = null, bool dev = true, bool hunts = true, bool isNew = false)
        {
            var options = new GameServerOptions { Cycle = cycle ?? DayCycle.Default, Pace = Pace.Default, Seed = seed, Persistence = persistence, AllowDevCommands = dev, Hunts = hunts };
            return new GameServer(Map, isNew ? options : options.OldNight());
        }

        /// <summary>Runs simulated seconds. The action happens before each tick.</summary>
        public static void Run(this GameServer server, double seconds, Action? each = null)
        {
            int ticks = (int)Math.Round(seconds * Simulation.TickRate);
            for (int i = 0; i < ticks; i++) { each?.Invoke(); server.Tick(); }
        }

        /// <summary>Speaks with somebody by name and returns their id.</summary>
        public static int Visit(this GameServer server, Bot bot, string name)
        {
            int id = bot.Find(e => e.Name == name).Id;
            bot.Send(new InteractMessage(id));
            server.Run(0.2);
            return id;
        }

        public static ServerPlayer Player(this GameServer server, Bot bot) => server.Players.First(p => p.Id == bot.Id);
    }

    /// <summary>Keeps saves in memory, as text, so that nothing is shared with the server.</summary>
    internal sealed class MemoryPersistence : IPersistence
    {
        private readonly bool _slow;
        private readonly Queue<Action> _waiting = new Queue<Action>();

        /// <param name="slow">Loading waits for <see cref="FinishLoading"/>.</param>
        public MemoryPersistence(bool slow = false) => _slow = slow;

        public Dictionary<string, string> Characters { get; } = new Dictionary<string, string>();
        public string? World { get; private set; }
        public WorldSave LoadWorld() => SaveJson.ReadWorld(World!)!;

        public System.Threading.Tasks.Task<CharacterSave?> LoadCharacterAsync(string token)
        {
            var source = new System.Threading.Tasks.TaskCompletionSource<CharacterSave?>();
            void Finish() => source.SetResult(Characters.TryGetValue(token, out string? text) ? SaveJson.ReadCharacter(text) : null);
            if (_slow) _waiting.Enqueue(Finish); else Finish();
            return source.Task;
        }

        public void FinishLoading() { while (_waiting.Count > 0) _waiting.Dequeue()(); }
        public void SaveCharacter(string token, CharacterSave character) => Characters[token] = SaveJson.Write(character);
        public void SaveWorld(WorldSave world) => World = SaveJson.Write(world);
    }
}
