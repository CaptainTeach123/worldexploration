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
        private const int MostWaiting = 4 * 1024 * 1024;

        private readonly Stream _stream;
        private readonly Action _onBroken;
        private readonly LinkedList<(byte[] Frame, bool CanBeReplaced)> _waiting = new LinkedList<(byte[], bool)>();
        private int _bytes;
        private bool _isClosing, _isStopped;

        /// <param name="onBroken">Called once from the sending thread when the line is dead, or when closing has sent everything.</param>
        public Outbox(Stream stream, string name, Action onBroken)
        {
            _stream = stream; _onBroken = onBroken;
            new Thread(Run) { IsBackground = true, Name = name }.Start();
        }

        /// <summary>Returns false when too much is waiting already.</summary>
        public bool Add(byte[] frame, bool canBeReplaced = false)
        {
            lock (_waiting)
            {
                if (_isClosing || _isStopped) return true;
                if (canBeReplaced)
                    for (LinkedListNode<(byte[] Frame, bool CanBeReplaced)>? n = _waiting.First; n != null; n = n.Next)
                        if (n.Value.CanBeReplaced) { _bytes -= n.Value.Frame.Length; _waiting.Remove(n); break; }
                _waiting.AddLast((frame, canBeReplaced));
                _bytes += frame.Length;
                Monitor.Pulse(_waiting);
                return _bytes <= MostWaiting;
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
                    byte[] frame;
                    lock (_waiting)
                    {
                        while (_waiting.Count == 0 && !_isClosing && !_isStopped) Monitor.Wait(_waiting);
                        if (_isStopped || _waiting.Count == 0) break;
                        frame = _waiting.First!.Value.Frame;
                        _waiting.RemoveFirst();
                        _bytes -= frame.Length;
                    }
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
