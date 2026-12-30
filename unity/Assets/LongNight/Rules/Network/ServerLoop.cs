#nullable enable
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Sockets;
using System.Threading;

namespace LongNight.Rules
{
    public sealed class ServerLoopOptions
    {
        public GameServerOptions Game { get; set; } = new GameServerOptions();
        /// <summary>The world as it was saved. Null begins a new one.</summary>
        public WorldSave? World { get; set; }
        /// <summary>Lets other PCs in at this port. Null keeps the game to this one.</summary>
        public int? Port { get; set; }
    }

    /// <summary>
    /// Runs a whole game on a thread of its own: alone, as the host of a company, or as a dedicated server. The world is
    /// built there as well, so nothing waits for it. Players on this PC come in by <see cref="Join"/>.
    /// </summary>
    public sealed class ServerLoop : IDisposable
    {
        /// <summary>After a pause longer than this many ticks, time is let go rather than caught up with.</summary>
        private const int MostBehind = 6;

        private readonly ServerLoopOptions _options;
        private readonly Thread _thread;
        private readonly ConcurrentQueue<Action<GameServer>> _requests = new ConcurrentQueue<Action<GameServer>>();
        private readonly ManualResetEventSlim _ready = new ManualResetEventSlim();
        private volatile bool _isStopping, _isPaused;

        public ServerLoop(ServerLoopOptions options)
        {
            _options = options;
            _thread = new Thread(Run) { IsBackground = true, Name = "Long Night server" };
            _thread.Start();
        }

        /// <summary>The world has been built, and the port is open if there is one.</summary>
        public bool IsReady => _ready.IsSet;
        public bool IsRunning => !_isStopping;
        /// <summary>What went wrong, in words for the player. The loop has stopped, unless it was only the port.</summary>
        public string? Problem { get; private set; }
        /// <summary>The port that is open to others, or 0.</summary>
        public int Port { get; private set; }
        /// <summary>Milliseconds that the slowest tick of the last second took.</summary>
        public double SlowestTick { get; private set; }

        /// <summary>Waits until the world is ready. Do not call this from a thread that draws.</summary>
        public bool WaitUntilReady(TimeSpan patience) => _ready.Wait(patience);

        /// <summary>Stops the clock of a game with one player. Never use it when others are connected.</summary>
        public bool IsPaused { get => _isPaused; set => _isPaused = value; }

        /// <summary>A way in for a player on this PC. Messages may be sent at once: they wait until the world is ready.</summary>
        public IServerLink Join()
        {
            var link = new LocalLink(this);
            _requests.Enqueue(link.Open);
            return link;
        }

        /// <summary>Runs something on the server's own thread before the next tick.</summary>
        public void Ask(Action<GameServer> request) => _requests.Enqueue(request);

        /// <summary>Saves everything and stops. Waits for that.</summary>
        public void Dispose()
        {
            _isStopping = true;
            if (Thread.CurrentThread != _thread) _thread.Join(TimeSpan.FromSeconds(10));
        }

        private void Run()
        {
            NetHost? host = null;
            GameServer? server = null;
            try
            {
                server = new GameServer(new WorldMap(), _options.Game);
                if (_options.World != null) server.Restore(_options.World);
                host = OpenDoor(server);
                _ready.Set();
                Loop(server, host);
            }
            catch (Exception e)
            {
                // The game must not vanish without a word because its server has a fault.
                Problem = $"The game has stopped because of a fault: {e.Message}";
                Fault = e;
            }
            finally
            {
                _isStopping = true;
                _ready.Set();
                if (Fault == null) server?.SaveAll();
                host?.Dispose();
            }
        }

        /// <summary>The fault behind <see cref="Problem"/>, for the log.</summary>
        public Exception? Fault { get; private set; }

        private NetHost? OpenDoor(GameServer server)
        {
            if (_options.Port == null) return null;
            try
            {
                var host = new NetHost(server, _options.Port.Value);
                Port = host.Port;
                return host;
            }
            catch (SocketException e)
            {
                Problem = $"Others cannot join, because port {_options.Port} could not be opened: {e.Message}";
                return null;
            }
        }

        private void Loop(GameServer server, NetHost? host)
        {
            var clock = Stopwatch.StartNew();
            double next = 0, slowest = 0;
            while (!_isStopping)
            {
                while (_requests.TryDequeue(out Action<GameServer>? request)) request(server);
                double now = clock.Elapsed.TotalSeconds;
                if (now < next) { Thread.Sleep(Math.Max(1, (int)((next - now) * 1000) - 1)); continue; }
                host?.Pump();
                if (!_isPaused) server.Tick();
                slowest = Math.Max(slowest, clock.Elapsed.TotalSeconds - now);
                if (server.TickCount % Simulation.TickRate == 0) { SlowestTick = slowest * 1000; slowest = 0; }
                next = now - next > MostBehind * Simulation.Step ? now : next + Simulation.Step;
            }
        }

        /// <summary>A player in this process. Messages pass as they are, without being written down.</summary>
        private sealed class LocalLink : IServerLink, IClientLink
        {
            private readonly ServerLoop _loop;
            private readonly ConcurrentQueue<ServerMessage> _inbox = new ConcurrentQueue<ServerMessage>();
            private ClientConnection? _connection;
            private volatile bool _isClosed;

            public LocalLink(ServerLoop loop) => _loop = loop;

            public bool IsOpen => !_isClosed && _loop.IsRunning;
            public string? Problem => _loop.Fault != null ? _loop.Problem : null;

            /// <summary>On the server's thread, before any message.</summary>
            public void Open(GameServer server) => _connection = server.Connect(this);

            public void Send(ClientMessage message) { if (!_isClosed) _loop.Ask(_ => { if (!_isClosed) _connection!.Receive(message); }); }
            public bool TryReceive(out ServerMessage message) => _inbox.TryDequeue(out message!);
            void IClientLink.Send(ServerMessage message) => _inbox.Enqueue(message);
            /// <summary>The server has had enough of this client.</summary>
            void IClientLink.Close() { _isClosed = true; _connection!.Closed(); }
            public void Dispose() { if (_isClosed) return; _loop.Ask(_ => { if (_isClosed) return; _isClosed = true; _connection!.Closed(); }); }
        }
    }
}
