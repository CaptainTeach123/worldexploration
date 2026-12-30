#nullable enable
using System;
using System.Collections.Concurrent;
using System.Net.Sockets;
using System.Threading.Tasks;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>Joins a server on another machine.</summary>
    public sealed class RemoteLink : IServerLink
    {
        private const int LargestMessage = 4 << 20;

        private readonly ConcurrentQueue<ServerMessage> _arrived = new ConcurrentQueue<ServerMessage>();
        private readonly WireWriter _writer = new WireWriter();
        private readonly Pipe _pipe;
        private long _bytesIn;
        private volatile string? _ended;

        private RemoteLink(TcpClient socket)
        {
            _pipe = new Pipe(socket, LargestMessage, Received, why => _ended ??= why);
            _pipe.Start();
        }

        public string? Ended => _arrived.IsEmpty ? _ended : null;
        public long BytesIn => System.Threading.Interlocked.Read(ref _bytesIn);

        /// <summary>Connects. Fails with a message for the player.</summary>
        public static async Task<RemoteLink> ConnectAsync(ServerAddress address)
        {
            var socket = new TcpClient();
            Task connecting = socket.ConnectAsync(address.Host, address.Port);
            if (await Task.WhenAny(connecting, Task.Delay(8000)).ConfigureAwait(false) != connecting)
            {
                socket.Close();
                _ = connecting.ContinueWith(t => _ = t.Exception, TaskScheduler.Default);
                throw new InvalidOperationException($"Nobody answered at {address}. Is the host playing, and is port {address.Port} open in their firewall?");
            }
            if (connecting.Exception != null)
                throw new InvalidOperationException($"Could not reach {address}. Check the address, and that the host has chosen to open their world.", connecting.Exception.InnerException);
            return new RemoteLink(socket);
        }

        public void Send(ClientMessage message)
        {
            _writer.Clear();
            MessageCodec.Write(message, _writer);
            _pipe.Send(_writer.Written);
        }

        public bool TryReceive(out ServerMessage message) => _arrived.TryDequeue(out message!);

        private void Received(byte[] bytes, int size)
        {
            System.Threading.Interlocked.Add(ref _bytesIn, size);
            _arrived.Enqueue(MessageCodec.ReadServer(bytes.AsSpan(0, size)));
        }

        public void Dispose() => _pipe.Dispose();
    }
}
