#nullable enable
using System.Threading.Tasks;

namespace LongNight.Rules
{
    /// <summary>The way back to one client. The server does not know whether it is a socket or the same process.</summary>
    public interface IClientLink
    {
        void Send(ServerMessage message);

        /// <summary>Ends the connection. <see cref="ClientConnection.Closed"/> must follow, at once or later.</summary>
        void Close();
    }

    /// <summary>
    /// The server's end of one connection. Call it only from the thread that ticks the server: a socket must hand
    /// its messages over.
    /// </summary>
    public sealed class ClientConnection
    {
        private readonly GameServer _server;

        internal ClientConnection(GameServer server, IClientLink link) { _server = server; Link = link; }

        /// <summary>Passes on a message. Give null for one that could not be read, so that it counts against the sender.</summary>
        public void Receive(ClientMessage? message) => _server.Receive(this, message);

        /// <summary>Tells the server that this client has gone. Their place is held for a while.</summary>
        public void Closed() => _server.Leave(this);

        internal IClientLink Link { get; }
        internal ServerPlayer? Player { get; set; }
        internal bool IsClosed { get; set; }
        /// <summary>Messages refused so far.</summary>
        internal int Strikes { get; set; }
        /// <summary>Who is waiting for their character to load. Null when nobody is.</summary>
        internal PendingJoin? Joining { get; set; }
    }

    internal sealed class PendingJoin
    {
        public PendingJoin(string name, string token, CallingId? calling, Task<CharacterSave?> loading) { Name = name; Token = token; Calling = calling; Loading = loading; }

        public string Name { get; }
        public string Token { get; }
        public CallingId? Calling { get; }
        public Task<CharacterSave?> Loading { get; }
    }
}
