#nullable enable
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace LongNight.Rules
{
    /// <summary>A server on another PC. See <see cref="NetHost"/>.</summary>
    public sealed class NetClient : IServerLink
    {
        private const int PatienceMs = 6000, SilenceMs = 15000, PingEveryMs = 2000;

        private readonly TcpClient _client;
        private readonly Outbox _outbox;
        private readonly ConcurrentQueue<ServerMessage> _inbox = new ConcurrentQueue<ServerMessage>();
        private readonly JsonWriter _writer = new JsonWriter();
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private readonly Timer _pings;
        private int _isClosed;

        private NetClient(TcpClient client)
        {
            _client = client;
            client.NoDelay = true; client.ReceiveTimeout = SilenceMs; client.SendTimeout = SilenceMs;
            NetworkStream stream = client.GetStream();
            _outbox = new Outbox(stream, "Long Night out", () => End("The connection to the server was lost."));
            new Thread(() => Listen(stream)) { IsBackground = true, Name = "Long Night in" }.Start();
            _pings = new Timer(_ => SendNow(new PingMessage(_clock.Elapsed.TotalSeconds)), null, PingEveryMs, PingEveryMs);
        }

        public bool IsOpen => _isClosed == 0;
        public string? Problem { get; private set; }
        /// <summary>Seconds that the last question took to be answered.</summary>
        public double RoundTrip { get; private set; }

        /// <summary>
        /// Finds a server. The address may end in a port, as in "192.168.1.20:7777". Runs in the background, and fails
        /// with an <see cref="IOException"/> whose message can be shown to the player.
        /// </summary>
        public static async Task<NetClient> ConnectAsync(string address)
        {
            if (!TryParse(address, out string host, out int port)) throw new IOException("That is not an address. It should look like 192.168.1.20 or 192.168.1.20:7777.");
            var client = new TcpClient();
            try
            {
                Task connecting = client.ConnectAsync(host, port);
                if (await Task.WhenAny(connecting, Task.Delay(PatienceMs)).ConfigureAwait(false) != connecting)
                {
                    _ = connecting.ContinueWith(t => t.Exception, TaskContinuationOptions.OnlyOnFaulted);
                    throw new IOException("Nobody answers at that address. Is the host's game open, and does their firewall let it through?");
                }
                await connecting.ConfigureAwait(false);
                return new NetClient(client);
            }
            catch (SocketException e)
            {
                client.Close();
                throw new IOException("No game is open at that address.", e);
            }
            catch { client.Close(); throw; }
        }

        internal static bool TryParse(string address, out string host, out int port)
        {
            host = address.Trim(); port = NetHost.DefaultPort;
            int colon = host.LastIndexOf(':');
            // More than one colon is an IPv6 address without a port.
            if (colon >= 0 && host.IndexOf(':') == colon)
            {
                if (!int.TryParse(host.Substring(colon + 1), out port) || port < 1 || port > 65535) return false;
                host = host.Substring(0, colon);
            }
            return host.Length > 0 && host.IndexOf(' ') < 0;
        }

        public void Send(ClientMessage message) => SendNow(message);

        private void SendNow(ClientMessage message)
        {
            if (!IsOpen) return;
            byte[] frame;
            // Pings come from a timer.
            lock (_writer)
            {
                _writer.Clear();
                ClientMessageJson.Write(message, _writer);
                frame = Frames.Pack(_writer.ToString());
            }
            if (!_outbox.Add(frame)) End("The connection to the server was lost.");
        }

        public bool TryReceive(out ServerMessage message)
        {
            while (_inbox.TryDequeue(out message!))
            {
                if (!(message is PongMessage pong)) return true;
                RoundTrip = _clock.Elapsed.TotalSeconds - pong.Clock;
            }
            return false;
        }

        public void Dispose() => End(null);

        private void Listen(Stream stream)
        {
            string? problem = "The server has closed.";
            var snapshots = new SnapshotUnpacker();
            try
            {
                while (Frames.ReadBytes(stream, Frames.MostFromServer) is byte[] body)
                    if ((body[0] == SnapshotWire.Mark ? snapshots.Unpack(body) : ServerMessageReader.Read(Frames.TextOf(body))) is ServerMessage m) _inbox.Enqueue(m);
            }
            catch (IOException) { problem = "The connection to the server was lost."; }
            catch (InvalidDataException) { problem = "The server speaks another language. Is it the same version?"; }
            catch (ObjectDisposedException) { }
            End(problem);
        }

        private void End(string? problem)
        {
            if (Interlocked.Exchange(ref _isClosed, 1) != 0) return;
            Problem = problem;
            _pings.Dispose();
            _outbox.Stop();
            _client.Close();
        }
    }
}
