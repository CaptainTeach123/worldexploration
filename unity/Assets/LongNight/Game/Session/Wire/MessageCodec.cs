#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>
    /// Messages as bytes. Only play in company needs it: solo play hands the messages over as they are.
    /// What a client sends is still checked by the server afterwards.
    /// </summary>
    public static class MessageCodec
    {
        private static readonly Shape ToServer = Shape.Of(typeof(ClientMessage)), ToClient = Shape.Of(typeof(ServerMessage));

        /// <summary>The same on both ends when, and only when, both write every message alike.</summary>
        public static ulong Schema { get; } = Digest();

        public static void Write(ClientMessage message, WireWriter to) => ToServer.Write(message, to);
        public static void Write(ServerMessage message, WireWriter to) => ToClient.Write(message, to);

        public static ClientMessage ReadClient(ReadOnlySpan<byte> bytes)
        {
            var from = new WireReader(bytes);
            return (ClientMessage)Finish(ToServer.Read(ref from), from.Left);
        }

        public static ServerMessage ReadServer(ReadOnlySpan<byte> bytes)
        {
            var from = new WireReader(bytes);
            return (ServerMessage)Finish(ToClient.Read(ref from), from.Left);
        }

        private static object Finish(object? message, int left)
        {
            if (message == null || left != 0) throw new InvalidDataException("A message does not end where it should.");
            return message;
        }

        private static ulong Digest()
        {
            var words = new List<string>();
            var seen = new HashSet<Type>();
            ToServer.Describe(seen, words);
            ToClient.Describe(seen, words);
            ulong hash = 14695981039346656037;
            foreach (string word in words) foreach (char c in word) hash = unchecked((hash ^ c) * 1099511628211);
            return hash;
        }
    }
}
