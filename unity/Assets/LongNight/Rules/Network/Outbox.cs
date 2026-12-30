#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace LongNight.Rules
{
    /// <summary>
    /// Sends frames from a thread of its own, so that a slow line never holds up the game. A snapshot that still
    /// waits when the next one comes is replaced by it: only the newest is of any use.
    /// </summary>
    internal sealed class Outbox
    {
        /// <summary>Whoever lets more than this pile up is not listening.</summary>
        private const int MostWaiting = 4 * 1024 * 1024, MostFrames = 20000;

        private readonly Stream _stream;
        private readonly Action _onBroken;
        /// <summary>Frames in their order. An empty place stands for the newest snapshot at that time, and only the last of them is used.</summary>
        private readonly Queue<byte[]?> _waiting = new Queue<byte[]?>();
        /// <summary>The newest snapshot, if it has not been sent.</summary>
        private Func<byte[]>? _late;
        private int _bytes, _places;
        private bool _isClosing, _isStopped;

        /// <param name="onBroken">Called once from the sending thread when the line is dead, or when closing has sent everything.</param>
        public Outbox(Stream stream, string name, Action onBroken)
        {
            _stream = stream; _onBroken = onBroken;
            new Thread(Run) { IsBackground = true, Name = name }.Start();
        }

        /// <summary>Returns false when too much is waiting already.</summary>
        public bool Add(byte[] frame)
        {
            lock (_waiting)
            {
                if (_isClosing || _isStopped) return true;
                _waiting.Enqueue(frame);
                _bytes += frame.Length;
                Monitor.Pulse(_waiting);
                return _bytes <= MostWaiting;
            }
        }

        /// <summary>
        /// Something of which only the newest matters. It takes the place of the last one if that still waits.
        /// </summary>
        /// <param name="make">Called on the sending thread, once, and never for one that was replaced.</param>
        public bool AddLate(Func<byte[]> make)
        {
            lock (_waiting)
            {
                if (_isClosing || _isStopped) return true;
                _late = make;
                _waiting.Enqueue(null); _places++;
                Monitor.Pulse(_waiting);
                return _waiting.Count < MostFrames;
            }
        }

        /// <summary>Sends what is waiting, and then stops.</summary>
        public void Close() { lock (_waiting) { _isClosing = true; Monitor.Pulse(_waiting); } }

        /// <summary>Stops at once.</summary>
        public void Stop() { lock (_waiting) { _isStopped = true; Monitor.Pulse(_waiting); } }

        private void Run()
        {
            try
            {
                while (true)
                {
                    byte[]? frame;
                    Func<byte[]>? late = null;
                    lock (_waiting)
                    {
                        while (_waiting.Count == 0 && !_isClosing && !_isStopped) Monitor.Wait(_waiting);
                        if (_isStopped || _waiting.Count == 0) break;
                        frame = _waiting.Dequeue();
                        if (frame != null) _bytes -= frame.Length;
                        else
                        {
                            // A later place holds the newest one, so that nothing is told before what came first.
                            if (_places > 1) { _places--; continue; }
                            _places = 0; late = _late; _late = null;
                        }
                    }
                    frame ??= late!();
                    _stream.Write(frame, 0, frame.Length);
                }
            }
            catch (IOException) { }
            catch (ObjectDisposedException) { }
            lock (_waiting) _isStopped = true;
            _onBroken();
        }
    }
}
