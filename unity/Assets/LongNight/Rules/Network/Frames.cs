#nullable enable
using System;
using System.IO;
using System.Text;

namespace LongNight.Rules
{
    /// <summary>
    /// Messages on a stream: the length in four bytes, lowest first, then that many bytes of JSON in UTF-8. Snapshots are
    /// packed instead: see <see cref="SnapshotWire"/>.
    /// </summary>
    internal static class Frames
    {
        /// <summary>No honest client sends more in one message. The longest is twelve commands.</summary>
        public const int MostFromClient = 8 * 1024;
        public const int MostFromServer = 1024 * 1024;

        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

        public static byte[] Pack(string json)
        {
            int length = Utf8.GetByteCount(json);
            var frame = new byte[4 + length];
            WriteLength(frame, length);
            Utf8.GetBytes(json, 0, json.Length, frame, 4);
            return frame;
        }

        public static void WriteLength(byte[] frame, int length) { for (int i = 0; i < 4; i++) frame[i] = (byte)(length >> (8 * i)); }

        /// <summary>Waits for the next message, which has to be text. Returns null when the stream has ended.</summary>
        /// <exception cref="InvalidDataException">The length or the text is impossible, so nothing after it can be trusted.</exception>
        public static string? Read(Stream stream, int most) => ReadBytes(stream, most) is byte[] body ? TextOf(body) : null;

        public static string TextOf(byte[] body)
        {
            try { return Utf8.GetString(body); }
            catch (ArgumentException) { throw new InvalidDataException("A message is not text."); }
        }

        public static byte[]? ReadBytes(Stream stream, int most)
        {
            var head = new byte[4];
            if (!Fill(stream, head)) return null;
            int length = head[0] | head[1] << 8 | head[2] << 16 | head[3] << 24;
            if (length <= 0 || length > most) throw new InvalidDataException($"A message of {length} bytes is not allowed.");
            var body = new byte[length];
            return Fill(stream, body) ? body : null;
        }

        private static bool Fill(Stream stream, byte[] buffer)
        {
            for (int at = 0; at < buffer.Length;)
            {
                int got = stream.Read(buffer, at, buffer.Length - at);
                if (got <= 0) return false;
                at += got;
            }
            return true;
        }
    }
}
