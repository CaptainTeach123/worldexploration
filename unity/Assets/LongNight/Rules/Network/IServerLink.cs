#nullable enable
using System;

namespace LongNight.Rules
{
    /// <summary>
    /// A client's way to its server, whether that runs in this process or on another PC. Use it from one thread.
    /// </summary>
    public interface IServerLink : IDisposable
    {
        void Send(ClientMessage message);
        /// <summary>Takes the next message that has arrived, or returns false.</summary>
        bool TryReceive(out ServerMessage message);
        /// <summary>False once nothing more can be sent. Messages that had arrived before can still be received.</summary>
        bool IsOpen { get; }
        /// <summary>Why it closed, in words for the player. Null while it is open or when it was closed on purpose.</summary>
        string? Problem { get; }
    }
}
