#nullable enable
using System;
using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.IO;
using System.Net.Sockets;
using System.Threading;

namespace LongNight.Session
{
    /// <summary>
    /// One TCP connection that carries whole messages. Each begins with its length. Reading and writing have a thread
    /// each, so that a slow line never holds up a frame or a tick.
    /// </summary>
    internal sealed class Pipe : IDisposable
    {
        private const uint Magic = 0x31_4E_4C_54; // "TLN1"
        public const int DefaultPort = 8787;
        /// <summary>Messages waiting to be sent. A line that falls this far behind is given up.</summary>
        private const int MostWaiting = 400;

        private readonly TcpClient _socket;
        private readonly BlockingCollection<byte[]> _waiting = new BlockingCollection<byte[]>(MostWaiting);
        private readonly Action<byte[], int> _received;
        private readonly Action<string> _ended;
        private readonly int _largest;
        private int _over;

        /// <param name="received">Called on the reading thread. The buffer is used again afterwards.</param>
        /// <param name="ended">Called once, on any thread.</param>
        /// <param name="largest">Longest message accepted from the other end, in bytes.</param>
        public Pipe(TcpClient socket, int largest, Action<byte[], int> received, Action<string> ended)
        {
            _socket = socket; _largest = largest; _received = received; _ended = ended;
            socket.NoDelay = true;
            socket.ReceiveTimeout = 20000;
            socket.SendTimeout = 10000;
        }

        /// <summary>Greets the other end and then keeps reading and writing.</summary>
        public void Start()
        {
            new Thread(Read) { Name = "The Long Night reading", IsBackground = true }.Start();
            new Thread(Write) { Name = "The Long Night writing", IsBackground = true }.Start();
        }

        public void Send(ReadOnlySpan<byte> message)
        {
            var framed = new byte[message.Length + 4];
            BinaryPrimitives.WriteInt32LittleEndian(framed, message.Length);
            message.CopyTo(framed.AsSpan(4));
            bool taken;
            try { taken = _waiting.TryAdd(framed); }
            catch (InvalidOperationException) { return; }
            if (!taken) End("The connection is too slow.");
        }

        private void Write()
        {
            try
            {
                NetworkStream to = _socket.GetStream();
                var hello = new byte[12];
                BinaryPrimitives.WriteUInt32LittleEndian(hello, Magic);
                BinaryPrimitives.WriteUInt64LittleEndian(hello.AsSpan(4), MessageCodec.Schema);
                to.Write(hello, 0, hello.Length);
                foreach (byte[] framed in _waiting.GetConsumingEnumerable()) to.Write(framed, 0, framed.Length);
            }
            catch (Exception e) when (e is IOException || e is SocketException || e is ObjectDisposedException || e is InvalidOperationException) { End("The connection was lost."); }
        }

        private void Read()
        {
            try
            {
                NetworkStream from = _socket.GetStream();
                var head = new byte[12];
                Fill(from, head, 12);
                if (BinaryPrimitives.ReadUInt32LittleEndian(head) != Magic) { End("That address does not answer as The Long Night does."); return; }
                if (BinaryPrimitives.ReadUInt64LittleEndian(head.AsSpan(4)) != MessageCodec.Schema) { End("The other end has a different version of the game."); return; }
                var body = new byte[Math.Min(_largest, 65536)];
                while (Volatile.Read(ref _over) == 0)
                {
                    Fill(from, head, 4);
                    int size = BinaryPrimitives.ReadInt32LittleEndian(head);
                    if (size <= 0 || size > _largest) { End("A message was too long."); return; }
                    if (size > body.Length) body = new byte[size];
                    Fill(from, body, size);
                    _received(body, size);
                }
            }
            catch (InvalidDataException e) { End("A message made no sense: " + e.Message); }
            catch (Exception e) when (e is IOException || e is SocketException || e is ObjectDisposedException || e is InvalidOperationException) { End("The connection was lost."); }
        }

        private static void Fill(NetworkStream from, byte[] into, int count)
        {
            for (int at = 0; at < count;)
            {
                int n = from.Read(into, at, count - at);
                if (n == 0) throw new IOException("The other end has gone.");
                at += n;
            }
        }

        private void End(string why)
        {
            if (Interlocked.Exchange(ref _over, 1) != 0) return;
            _waiting.CompleteAdding();
            _socket.Close();
            _ended(why);
        }

        public void Dispose() => End("You have left.");
    }
}
