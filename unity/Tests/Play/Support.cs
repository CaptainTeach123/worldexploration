using System;
using System.Collections.Generic;
using System.IO;
using LongNight.Rules;
using LongNight.Session;

namespace LongNight.Play.Tests
{
    internal static class Worlds
    {
        public static GameServer Server(IPersistence persistence = null!, uint seed = 7) =>
            new GameServer(new WorldMap(), new GameServerOptions { Seed = seed, AllowDevCommands = true, Persistence = persistence });

        public static string Folder()
        {
            string f = Path.Combine(Path.GetTempPath(), "long-night-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(f);
            return f;
        }
    }

    /// <summary>A link to a server in the test itself, which holds every message back for some ticks.</summary>
    internal sealed class SlowLink : IServerLink, IClientLink
    {
        private readonly Queue<(long Due, ServerMessage Message)> _in = new Queue<(long, ServerMessage)>();
        private readonly Queue<(long Due, ClientMessage Message)> _out = new Queue<(long, ClientMessage)>();
        private readonly GameServer _server;
        private readonly ClientConnection _connection;
        private readonly int _delay;

        public SlowLink(GameServer server, int delayTicks) { _server = server; _delay = delayTicks; _connection = server.Connect(this); }

        public bool IsOpen { get; private set; } = true;
        public string? Problem => null;
        public void Send(ClientMessage message) => _out.Enqueue((_server.TickCount + _delay, message));

        public bool TryReceive(out ServerMessage message)
        {
            message = null!;
            if (_in.Count == 0 || _in.Peek().Due > _server.TickCount) return false;
            message = _in.Dequeue().Message;
            return true;
        }

        void IClientLink.Send(ServerMessage message) => _in.Enqueue((_server.TickCount + _delay, message));
        public void Close() { IsOpen = false; _connection.Closed(); }
        public void Dispose() => Close();

        public void Tick() { Deliver(); _server.Tick(); }

        /// <summary>For a server with several lines, of which only one may tick it.</summary>
        public void Deliver() { while (_out.Count > 0 && _out.Peek().Due <= _server.TickCount) _connection.Receive(_out.Dequeue().Message); }
    }
}
