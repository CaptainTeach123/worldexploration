#nullable enable
using System;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>The way from a client to its server. Used from one thread.</summary>
    public interface IServerLink : IDisposable
    {
        void Send(ClientMessage message);
        /// <summary>Takes the next message, or returns false when there is none now.</summary>
        bool TryReceive(out ServerMessage message);
        /// <summary>Null while the connection stands. Otherwise why it ended, in words for the player.</summary>
        string? Ended { get; }
    }
}
