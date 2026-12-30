#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;

namespace LongNight.Rules
{
    /// <summary>
    /// Lets other PCs join a <see cref="GameServer"/> over TCP. Threads only read and write bytes. Everything that
    /// touches the game happens in <see cref="Pump"/>, which must be called from the thread that ticks the server.
    /// </summary>
    public sealed class NetHost : IDisposable
    {
        public const int DefaultPort = 7777;
        /// <summary>Connections at once. More than there are places, so that somebody who dropped out can come back before the old line is given up.</summary>
        private const int MostConnections = 12;
        /// <summary>A client sends a command thirty times a second, and little else.</summary>
        private const int MostWaiting = 400;
        /// <summary>Clients send a ping every two seconds, so a line that is silent for longer than this is dead.</summary>
        private const int SilenceMs = 15000;

        private readonly TcpListener _listener;
        private readonly GameServer _server;
        private readonly ConcurrentQueue<Line> _arrivals = new ConcurrentQueue<Line>();
        private readonly List<Line> _lines = new List<Line>();
        private readonly JsonWriter _writer = new JsonWriter();
        private int _count;
        private volatile bool _isClosed;

        /// <exception cref="SocketException">The port is taken, or a firewall forbids it.</exception>
        public NetHost(GameServer server, int port = DefaultPort)
        {
            _server = server;
            _listener = new TcpListener(IPAddress.Any, port);
            _listener.Start(4);
            Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            new Thread(Accept) { IsBackground = true, Name = "Long Night door" }.Start();
        }

        public int Port { get; }
        /// <summary>PCs that are connected, whether they have joined or not.</summary>
        public int ConnectionCount => _lines.Count;

        /// <summary>Addresses at which others on the same network may find this PC.</summary>
        public static IReadOnlyList<string> LocalAddresses()
        {
            var found = new List<string>();
            foreach (NetworkInterface card in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (card.OperationalStatus != OperationalStatus.Up || card.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                foreach (UnicastIPAddressInformation a in card.GetIPProperties().UnicastAddresses) if (a.Address.AddressFamily == AddressFamily.InterNetwork) found.Add(a.Address.ToString());
            }
            return found;
        }

        /// <summary>Hands everything that has arrived to the game. Call it before each tick.</summary>
        public void Pump()
        {
            while (_arrivals.TryDequeue(out Line? line)) { line.Connection = _server.Connect(line); _lines.Add(line); }
            for (int i = _lines.Count - 1; i >= 0; i--)
            {
                Line line = _lines[i];
                line.Deliver();
                if (!line.IsOver) continue;
                _lines.RemoveAt(i);
                line.Connection!.Closed();
            }
        }

        public void Dispose()
        {
            _isClosed = true;
            _listener.Stop();
            foreach (Line line in _lines) line.Close();
            while (_arrivals.TryDequeue(out Line? line)) line.Close();
        }

        private void Accept()
        {
            while (!_isClosed)
            {
                TcpClient client;
                try { client = _listener.AcceptTcpClient(); }
                catch (SocketException) { if (_isClosed) return; Thread.Sleep(100); continue; }
                catch (ObjectDisposedException) { return; }
                catch (InvalidOperationException) { return; }
                if (Interlocked.Increment(ref _count) > MostConnections) { Interlocked.Decrement(ref _count); client.Close(); continue; }
                try { _arrivals.Enqueue(new Line(this, client)); }
                catch (Exception e) when (e is SocketException || e is IOException || e is InvalidOperationException) { Interlocked.Decrement(ref _count); client.Close(); }
            }
        }

        /// <summary>One PC.</summary>
        private sealed class Line : IClientLink
        {
            private readonly NetHost _host;
            private readonly TcpClient _client;
            private readonly Outbox _outbox;
            private readonly ConcurrentQueue<ClientMessage?> _inbox = new ConcurrentQueue<ClientMessage?>();
            private readonly SnapshotPacker _packer = new SnapshotPacker();
            private int _isBroken;

            public Line(NetHost host, TcpClient client)
            {
                _host = host; _client = client;
                client.NoDelay = true; client.ReceiveTimeout = SilenceMs; client.SendTimeout = SilenceMs;
                NetworkStream stream = client.GetStream();
                _outbox = new Outbox(stream, "Long Night out", Break);
                new Thread(() => Listen(stream)) { IsBackground = true, Name = "Long Night in" }.Start();
            }

            /// <summary>Set by the first <see cref="Pump"/>. Only that thread uses it.</summary>
            public ClientConnection? Connection { get; set; }
            public bool IsOver => _isBroken != 0 && _inbox.IsEmpty;

            public void Send(ServerMessage message)
            {
                // Packed when its turn comes, because it tells the difference to the last one that was really sent.
                if (message is SnapshotMessage snapshot) { if (!_outbox.AddLate(() => _packer.Pack(snapshot))) Break(); return; }
                JsonWriter w = _host._writer;
                w.Clear();
                ServerMessageJson.Write(message, w);
                if (!_outbox.Add(Frames.Pack(w.ToString()))) Break();
            }

            public void Close() => _outbox.Close();

            public void Deliver() { while (_inbox.TryDequeue(out ClientMessage? m)) Connection!.Receive(m); }

            private void Listen(Stream stream)
            {
                try
                {
                    while (_isBroken == 0 && Frames.Read(stream, Frames.MostFromClient) is string json)
                    {
                        if (_inbox.Count >= MostWaiting) break;
                        _inbox.Enqueue(ClientMessageJson.Read(json));
                    }
                }
                catch (IOException) { }
                catch (InvalidDataException) { }
                catch (ObjectDisposedException) { }
                Break();
            }

            private void Break()
            {
                if (Interlocked.Exchange(ref _isBroken, 1) != 0) return;
                _outbox.Stop();
                _client.Close();
                Interlocked.Decrement(ref _host._count);
            }
        }
    }
}
