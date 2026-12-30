#nullable enable
using System;
using System.Text;

namespace LongNight.Session
{
    /// <summary>A growing buffer of little-endian values. Reused between messages, so that sending leaves no garbage.</summary>
    public sealed class WireWriter
    {
        private byte[] _bytes = new byte[4096];

        public int Length { get; private set; }
        public ReadOnlySpan<byte> Written => _bytes.AsSpan(0, Length);

        public void Clear() => Length = 0;
        public byte[] ToArray() => Written.ToArray();

        public void Byte(byte v) { Reserve(1); _bytes[Length++] = v; }

        /// <summary>Small numbers of either sign take one byte.</summary>
        public void Whole(long v)
        {
            ulong n = (ulong)(v << 1) ^ (ulong)(v >> 63);
            while (n >= 128) { Byte((byte)(n | 128)); n >>= 7; }
            Byte((byte)n);
        }

        /// <summary>
        /// Exact, but short for numbers that the server has rounded to a thousandth or less, which are most of them.
        /// </summary>
        public void Number(double v)
        {
            double k = v * 1000;
            if (Math.Abs(k) < 1e12)
            {
                long n = (long)Math.Round(k);
                if (n / 1000.0 == v && (n != 0 || !double.IsNegative(v))) { Byte(0); Whole(n); return; }
            }
            Byte(1);
            Reserve(8);
            BitConverter.TryWriteBytes(_bytes.AsSpan(Length), v);
            Length += 8;
        }

        public void Text(string? v)
        {
            if (v == null) { Whole(-1); return; }
            int size = Encoding.UTF8.GetByteCount(v);
            Whole(size);
            Reserve(size);
            Length += Encoding.UTF8.GetBytes(v, 0, v.Length, _bytes, Length);
        }

        private void Reserve(int count)
        {
            if (Length + count > _bytes.Length) Array.Resize(ref _bytes, Math.Max(_bytes.Length * 2, Length + count));
        }
    }
}
