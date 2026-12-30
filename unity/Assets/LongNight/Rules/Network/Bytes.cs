#nullable enable
using System;
using System.IO;
using System.Text;

namespace LongNight.Rules
{
    /// <summary>A growing row of bytes. Whole numbers take as few bytes as they need, seven bits in each.</summary>
    internal sealed class ByteWriter
    {
        private byte[] _bytes = new byte[1024];

        public int Count { get; private set; }

        public void Clear() => Count = 0;

        public void Byte(byte value)
        {
            if (Count == _bytes.Length) Array.Resize(ref _bytes, _bytes.Length * 2);
            _bytes[Count++] = value;
        }

        public void Number(ulong value)
        {
            while (value > 127) { Byte((byte)(value | 128)); value >>= 7; }
            Byte((byte)value);
        }

        /// <summary>Small numbers of either sign are short.</summary>
        public void Signed(long value) => Number((ulong)(value << 1) ^ (ulong)(value >> 63));

        /// <summary>Every bit of it, for what prediction compares.</summary>
        public void Exact(double value) { long bits = BitConverter.DoubleToInt64Bits(value); for (int i = 0; i < 8; i++) Byte((byte)(bits >> (8 * i))); }

        public void Text(string text)
        {
            byte[] utf8 = Encoding.UTF8.GetBytes(text);
            Number((ulong)utf8.Length);
            foreach (byte b in utf8) Byte(b);
        }

        /// <summary>Everything that another one holds.</summary>
        public void Append(ByteWriter other) { for (int i = 0; i < other.Count; i++) Byte(other._bytes[i]); }

        /// <summary>A copy, with room for the length in front as <see cref="Frames"/> wants it.</summary>
        public byte[] ToFrame()
        {
            var frame = new byte[4 + Count];
            Frames.WriteLength(frame, Count);
            Array.Copy(_bytes, 0, frame, 4, Count);
            return frame;
        }
    }

    /// <summary>Reads what <see cref="ByteWriter"/> wrote. Whatever cannot be read throws <see cref="InvalidDataException"/>.</summary>
    internal struct ByteReader
    {
        private readonly byte[] _bytes;
        private int _at;

        public ByteReader(byte[] bytes) { _bytes = bytes; _at = 0; }

        public bool IsAtEnd => _at == _bytes.Length;

        public byte Byte() => _at < _bytes.Length ? _bytes[_at++] : throw new InvalidDataException("A message ends too early.");

        public ulong Number()
        {
            ulong value = 0;
            for (int shift = 0; shift < 64; shift += 7)
            {
                byte b = Byte();
                value |= (ulong)(b & 127) << shift;
                if (b < 128) return value;
            }
            throw new InvalidDataException("A number is too long.");
        }

        public long Signed() { ulong v = Number(); return (long)(v >> 1) ^ -(long)(v & 1); }

        public double Exact() { long bits = 0; for (int i = 0; i < 8; i++) bits |= (long)Byte() << (8 * i); return BitConverter.Int64BitsToDouble(bits); }

        public string Text()
        {
            ulong length = Number();
            if (length > (ulong)(_bytes.Length - _at)) throw new InvalidDataException("A text is longer than its message.");
            string text = Encoding.UTF8.GetString(_bytes, _at, (int)length);
            _at += (int)length;
            return text;
        }
    }
}
