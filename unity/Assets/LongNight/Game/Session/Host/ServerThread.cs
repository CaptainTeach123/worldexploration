#nullable enable
using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Threading;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>
    /// Runs the game server on a thread of its own, both for solo play and for hosting. The server and its map belong to
    /// that thread alone, so everything from outside arrives through <see cref="Post"/>.
    /// </summary>
    public sealed class ServerThread : IDisposable
    {
        /// <summary>After a long stop the server drops time instead of racing to catch up.</summary>
        private const int MostTicksAtOnce = 6;

        private readonly ConcurrentQueue<Action<GameServer>> _work = new ConcurrentQueue<Action<GameServer>>();
        private readonly Func<GameServer> _make;
        private readonly Thread _thread;
        private readonly ManualResetEventSlim _ready = new ManualResetEventSlim();
        private volatile bool _stop, _paused;
        private volatile Exception? _fault;
        private long _slowest;

        /// <param name="make">Builds the server. Called on the server's thread, because building the world takes a moment.</param>
        public ServerThread(Func<GameServer> make)
        {
            _make = make;
            _thread = new Thread(Run) { Name = "The Long Night server", IsBackground = true, Priority = ThreadPriority.AboveNormal };
            _thread.Start();
        }

        /// <summary>True once the world stands and the server is ticking.</summary>
        public bool IsReady => _ready.IsSet && _fault == null;
        public Exception? Fault => _fault;
        /// <summary>Stops time. Only sensible while nobody else is playing.</summary>
        public bool Paused { get => _paused; set => _paused = value; }
        /// <summary>The longest tick of late, in milliseconds.</summary>
        public double SlowestTick => Interlocked.Read(ref _slowest) * 1000.0 / Stopwatch.Frequency;

        /// <summary>Does something on the server's thread, before the next tick.</summary>
        public void Post(Action<GameServer> work) => _work.Enqueue(work);

        private void Run()
        {
            try
            {
                GameServer server = _make();
                _ready.Set();
                Loop(server);
                Drain(server);
                server.SaveAll();
            }
            catch (Exception e) { _fault = e; _ready.Set(); }
        }

        private void Loop(GameServer server)
        {
            long step = Stopwatch.Frequency / Simulation.TickRate, next = Stopwatch.GetTimestamp();
            while (!_stop)
            {
                Drain(server);
                long now = Stopwatch.GetTimestamp();
                if (_paused) { next = now + step; Thread.Sleep(10); continue; }
                if (now - next > step * MostTicksAtOnce) next = now;
                if (now < next)
                {
                    long wait = (next - now) * 1000 / Stopwatch.Frequency;
                    if (wait > 1) Thread.Sleep((int)wait - 1); else Thread.Yield();
                    continue;
                }
                server.Tick();
                long took = Stopwatch.GetTimestamp() - now;
                if (took > _slowest || server.TickCount % 300 == 0) Interlocked.Exchange(ref _slowest, took);
                next += step;
            }
        }

        private void Drain(GameServer server) { while (_work.TryDequeue(out Action<GameServer>? work)) work(server); }

        /// <summary>Saves and stops. Waits for it, because the game may be closing.</summary>
        public void Dispose()
        {
            if (_stop) return;
            _stop = true;
            if (!_thread.Join(5000)) _fault ??= new TimeoutException("The server did not stop in time.");
        }
    }
}
