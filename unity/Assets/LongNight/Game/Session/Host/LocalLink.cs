#nullable enable
using System.Collections.Concurrent;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>Joins a server in the same process. Messages are never changed after they are sent, so they are passed as they are.</summary>
    public sealed class LocalLink : IServerLink, IClientLink
    {
        private readonly ConcurrentQueue<ServerMessage> _arrived = new ConcurrentQueue<ServerMessage>();
        private readonly ServerThread _server;
        private ClientConnection? _connection;
        private volatile string? _ended;

        public LocalLink(ServerThread server)
        {
            _server = server;
            _server.Post(s => _connection = s.Connect(this));
        }

        public string? Ended => _ended ?? (_server.Fault == null ? null : "The world has stopped: " + _server.Fault.Message);

        public void Send(ClientMessage message) => _server.Post(_ => _connection!.Receive(message));
        public bool TryReceive(out ServerMessage message) => _arrived.TryDequeue(out message!);

        void IClientLink.Send(ServerMessage message) => _arrived.Enqueue(message);

        void IClientLink.Close()
        {
            if (_ended != null) return;
            _ended = "The server has closed the connection.";
            _connection?.Closed();
        }

        public void Dispose()
        {
            if (_ended != null) return;
            _ended = "You have left.";
            _server.Post(_ => _connection?.Closed());
        }
    }
}
