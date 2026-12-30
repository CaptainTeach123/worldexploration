#nullable enable
using System;
using LongNight.Rules;

namespace LongNight.Session
{
    /// <summary>
    /// Which parts of the country the company has come near, in squares of 32 metres. The city is known to everybody.
    /// Kept in the profile as text, one for each world, because what was learned outlives whoever learned it.
    /// </summary>
    public sealed class Discovery
    {
        public const int Cell = 32, Columns = 48, Rows = 168;
        /// <summary>North-west corner of the first square.</summary>
        public const double West = -768, North = -5120;
        /// <summary>How far somebody sees well enough to draw it.</summary>
        public const double Sight = 74;
        private const double Fields = 200;

        private readonly byte[] _bits = new byte[Columns * Rows / 8];
        private int _lastX = int.MinValue, _lastZ;

        public Discovery(string? text = null)
        {
            // The fields below the walls can be seen from them.
            for (int j = 0; j < Rows; j++) for (int i = 0; i < Columns; i++) if (GameMath.Distance(West + (i + 0.5) * Cell, North + (j + 0.5) * Cell, 0, 0) < Fields) Set(j * Columns + i);
            if (string.IsNullOrEmpty(text)) return;
            try { byte[] had = Convert.FromBase64String(text); if (had.Length == _bits.Length) for (int i = 0; i < had.Length; i++) _bits[i] |= had[i]; }
            catch (FormatException) { }
        }

        private void Set(int n) => _bits[n >> 3] |= (byte)(1 << (n & 7));

        /// <summary>Rises with every change.</summary>
        public int Version { get; private set; }

        public string ToText() => Convert.ToBase64String(_bits);
        /// <summary>For another thread, which must not see it change.</summary>
        public Discovery Copy() { var d = new Discovery { Version = Version }; _bits.CopyTo(d._bits, 0); return d; }

        /// <summary>The player stands here. Cheap to call in every frame.</summary>
        public bool Visit(double x, double z)
        {
            int i = (int)Math.Floor(x / 8), j = (int)Math.Floor(z / 8);
            if (i == _lastX && j == _lastZ) return false;
            _lastX = i; _lastZ = j;
            return Reveal(x, z);
        }

        /// <summary>Somebody of the company stands here. True when anything new was seen.</summary>
        public bool Reveal(double x, double z)
        {
            bool isNew = false;
            int reach = (int)Math.Ceiling(Sight / Cell), cx = (int)Math.Floor((x - West) / Cell), cz = (int)Math.Floor((z - North) / Cell);
            for (int j = cz - reach; j <= cz + reach; j++)
                for (int i = cx - reach; i <= cx + reach; i++)
                {
                    if (i < 0 || j < 0 || i >= Columns || j >= Rows || GameMath.Distance(West + (i + 0.5) * Cell, North + (j + 0.5) * Cell, x, z) > Sight) continue;
                    int n = j * Columns + i;
                    if ((_bits[n >> 3] >> (n & 7) & 1) != 0) continue;
                    Set(n);
                    isNew = true;
                }
            if (isNew) Version++;
            return isNew;
        }

        public bool Has(int column, int row) => column >= 0 && row >= 0 && column < Columns && row < Rows && (_bits[(row * Columns + column) >> 3] >> ((row * Columns + column) & 7) & 1) != 0;

        /// <summary>Whether a place is drawn on the map.</summary>
        public bool Knows(double x, double z) => Has((int)Math.Floor((x - West) / Cell), (int)Math.Floor((z - North) / Cell));

        /// <summary>From 0 to 1, running smoothly from one square to the next.</summary>
        public double Clearness(double x, double z)
        {
            double u = (x - West) / Cell - 0.5, v = (z - North) / Cell - 0.5;
            int i = (int)Math.Floor(u), j = (int)Math.Floor(v);
            double a = u - i, b = v - j;
            return (Is(i, j) * (1 - a) + Is(i + 1, j) * a) * (1 - b) + (Is(i, j + 1) * (1 - a) + Is(i + 1, j + 1) * a) * b;
        }

        private double Is(int i, int j) => Has(i, j) ? 1 : 0;

        /// <summary>Whether anything at all is known within a rectangle.</summary>
        public bool Touches(double x0, double z0, double x1, double z1) => Count(x0, z0, x1, z1) > 0;

        /// <summary>How many squares are known within a rectangle and next to it. Nothing is ever forgotten, so a different number is the only sign of a change.</summary>
        public int Count(double x0, double z0, double x1, double z1)
        {
            int n = 0;
            for (int j = (int)Math.Floor((z0 - North) / Cell) - 1; j <= (int)Math.Floor((z1 - North) / Cell) + 1; j++)
                for (int i = (int)Math.Floor((x0 - West) / Cell) - 1; i <= (int)Math.Floor((x1 - West) / Cell) + 1; i++) if (Has(i, j)) n++;
            return n;
        }
    }
}
