#nullable enable
using System;
using System.IO;
using System.Text;

namespace LongNight.Session
{
    /// <summary>Reads what <see cref="WireWriter"/> wrote. Anything malformed throws <see cref="InvalidDataException"/> and nothing else.</summary>
    public ref struct WireReader
    {
        private readonly ReadOnlySpan<byte> _bytes;
        private int _at;

        public WireReader(ReadOnlySpan<byte> bytes) { _bytes = bytes; _at = 0; }

        public int Left => _bytes.Length - _at;

        public byte Byte() => Take(1)[0];

        public long Whole()
        {
            ulong n = 0;
            for (int shift = 0; shift < 64; shift += 7)
            {
                byte b = Byte();
                n |= (ulong)(b & 127) << shift;
                if (b < 128) return (long)(n >> 1) ^ -(long)(n & 1);
            }
            throw new InvalidDataException("A number is too long.");
        }

        public double Number()
        {
            switch (Byte())
            {
                case 0: return Whole() / 1000.0;
                case 1: return BitConverter.ToDouble(Take(8));
                default: throw new InvalidDataException("A number has an unknown form.");
            }
        }

        public string? Text()
        {
            long size = Whole();
            if (size == -1) return null;
            if (size < 0 || size > Left) throw new InvalidDataException("A text is longer than its message.");
            return Encoding.UTF8.GetString(Take((int)size));
        }

        /// <summary>A count of things that each take at least one byte.</summary>
        public int Count()
        {
            long n = Whole();
            if (n < 0 || n > Left) throw new InvalidDataException("A list is longer than its message.");
            return (int)n;
        }

        private ReadOnlySpan<byte> Take(int count)
        {
            if (count > Left) throw new InvalidDataException("A message ends too early.");
            ReadOnlySpan<byte> part = _bytes.Slice(_at, count);
            _at += count;
            return part;
        }
    }
}
