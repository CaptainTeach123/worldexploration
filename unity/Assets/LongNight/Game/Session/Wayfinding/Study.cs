#nullable enable
using System;
using System.Collections.Concurrent;
using System.Threading;
using System.Threading.Tasks;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>
    /// A room at the back where ways are searched and maps are drawn, one thing after another and never on the thread of the
    /// picture. It has a map of the world of its own, because a map must not be shared.
    /// </summary>
    public sealed class Study : IDisposable
    {
        private readonly ConcurrentQueue<Action<WorldMap>> _urgent = new ConcurrentQueue<Action<WorldMap>>(), _patient = new ConcurrentQueue<Action<WorldMap>>();
        private readonly Func<WorldMap> _make;
        private WorldMap? _map;
        private int _working;
        private volatile bool _closed;
        private volatile Exception? _fault;

        public Study(Func<WorldMap>? make = null) => _make = make ?? (() => new WorldMap());

        /// <summary>What went wrong first, if anything did.</summary>
        public Exception? Fault => _fault;
        public bool IsIdle => Volatile.Read(ref _working) == 0 && _urgent.IsEmpty && _patient.IsEmpty;

        /// <param name="isUrgent">Goes before everything that is not.</param>
        public void Ask(Action<WorldMap> work, bool isUrgent)
        {
            if (_closed) return;
            (isUrgent ? _urgent : _patient).Enqueue(work);
            Begin();
        }

        private void Begin() { if (Interlocked.CompareExchange(ref _working, 1, 0) == 0) Task.Run(Work); }

        private void Work()
        {
            try
            {
                while (!_closed && (_urgent.TryDequeue(out Action<WorldMap>? work) || _patient.TryDequeue(out work)))
                    work(_map ??= _make());
            }
            catch (Exception e) { _fault ??= e; }
            Volatile.Write(ref _working, 0);
            // Something may have come in between the last look and the closing of the door.
            if (!_closed && !(_urgent.IsEmpty && _patient.IsEmpty)) Begin();
        }

        public void Dispose() => _closed = true;
    }
}
