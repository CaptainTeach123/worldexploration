#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>
    /// Lets others into a running server. Nothing that arrives is trusted: messages are short, not too many, and are
    /// checked again by the server.
    /// </summary>
    public sealed class OpenDoor : IDisposable
    {
        private const int LargestMessage = 2048, MostGuests = 8, MostMessagesPerSecond = 150;

        private readonly TcpListener _listener;
        private readonly ServerThread _server;
        private readonly HashSet<Guest> _guests = new HashSet<Guest>();
        private volatile bool _closed;

        /// <exception cref="InvalidOperationException">With a message for the player.</exception>
        public OpenDoor(ServerThread server, int port = Pipe.DefaultPort)
        {
            _server = server;
            _listener = new TcpListener(Socket.OSSupportsIPv6 ? IPAddress.IPv6Any : IPAddress.Any, port);
            try
            {
                if (Socket.OSSupportsIPv6) _listener.Server.DualMode = true;
                _listener.Start();
            }
            catch (SocketException e) { throw new InvalidOperationException($"Port {port} cannot be opened ({e.SocketErrorCode}). Is another host running on this PC?", e); }
            Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            new Thread(Listen) { Name = "The Long Night door", IsBackground = true }.Start();
        }

        public int Port { get; }

        private void Listen()
        {
            while (!_closed)
            {
                TcpClient socket;
                try { socket = _listener.AcceptTcpClient(); }
                catch (Exception e) when (e is SocketException || e is ObjectDisposedException || e is InvalidOperationException) { if (_closed) return; Thread.Sleep(50); continue; }
                lock (_guests)
                {
                    if (_closed || _guests.Count >= MostGuests) { socket.Close(); continue; }
                    var guest = new Guest(this, socket);
                    _guests.Add(guest);
                    guest.Start();
                }
            }
        }

        public void Dispose()
        {
            if (_closed) return;
            _closed = true;
            _listener.Stop();
            Guest[] all;
            lock (_guests) { all = new Guest[_guests.Count]; _guests.CopyTo(all); }
            foreach (Guest g in all) g.Close();
        }

        /// <summary>One connection from outside.</summary>
        private sealed class Guest : IClientLink
        {
            private readonly OpenDoor _door;
            private readonly Pipe _pipe;
            private readonly WireWriter _writer = new WireWriter();
            private ClientConnection? _connection;
            private int _second, _thisSecond;

            public Guest(OpenDoor door, TcpClient socket) { _door = door; _pipe = new Pipe(socket, LargestMessage, Received, Ended); }

            public void Start()
            {
                _door._server.Post(s => _connection = s.Connect(this));
                _pipe.Start();
            }

            /// <summary>Called on the server's thread.</summary>
            public void Send(ServerMessage message)
            {
                _writer.Clear();
                MessageCodec.Write(message, _writer);
                _pipe.Send(_writer.Written);
            }

            public void Close() => _pipe.Dispose();

            private void Received(byte[] bytes, int size)
            {
                int second = Environment.TickCount / 1000;
                if (second != _second) { _second = second; _thisSecond = 0; }
                if (++_thisSecond > MostMessagesPerSecond) throw new InvalidDataException("too many messages");
                ClientMessage message = MessageCodec.ReadClient(bytes.AsSpan(0, size));
                _door._server.Post(_ => _connection!.Receive(message));
            }

            private void Ended(string why)
            {
                lock (_door._guests) _door._guests.Remove(this);
                _door._server.Post(_ => _connection?.Closed());
            }
        }
    }
}
