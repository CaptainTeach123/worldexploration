#nullable enable
using System;
using LongNight.Rules;

namespace LongNight.Interface
{
    /// <summary>A colour as it is written in a style sheet, from 0 to 1.</summary>
    public readonly struct Tint
    {
        public readonly float R, G, B;
        public Tint(int r, int g, int b) { R = r / 255f; G = g / 255f; B = b / 255f; }
    }

    /// <summary>
    /// A square piece of tracing paper on which a pen and a brush leave marks. Everything is given in metres of the world,
    /// and widths of lines in points of the picture. The hand shakes a little, and always in the same way at the same place,
    /// so that neighbouring pieces fit together. Works without the engine, on any thread, one thread at a time.
    /// </summary>
    public sealed class InkCanvas
    {
        public const int Size = 512;
        /// <summary>Points on every side that the next piece also draws, so that no seam shows.</summary>
        public const int Border = 1;

        private readonly float[] _r = new float[Size * Size], _g = new float[Size * Size], _b = new float[Size * Size], _a = new float[Size * Size];
        /// <summary>What one stroke or one shape covers, before it is laid on.</summary>
        private readonly float[] _cover = new float[Size * Size];
        private readonly float[] _shakeX = new float[Size * Size], _shakeZ = new float[Size * Size], _press = new float[Size * Size];
        private int _x0 = Size, _y0 = Size, _x1 = -1, _y1 = -1;
        private double _west, _north, _k;

        /// <summary>Points for each metre.</summary>
        public double Scale => _k;
        public double West => _west;
        public double North => _north;
        /// <summary>Metres along each side, without the border.</summary>
        public double Side { get; private set; }

        /// <summary>A fresh piece whose north-west corner lies here.</summary>
        /// <param name="shake">How far the hand strays, in points.</param>
        public void Begin(double west, double north, double side, double shake)
        {
            Side = side; _k = (Size - 2 * Border) / side; _west = west; _north = north;
            Array.Clear(_r, 0, _r.Length); Array.Clear(_g, 0, _g.Length); Array.Clear(_b, 0, _b.Length); Array.Clear(_a, 0, _a.Length); Array.Clear(_cover, 0, _cover.Length);
            _x0 = _y0 = Size; _x1 = _y1 = -1;
            for (int j = 0; j < Size; j++)
            {
                for (int i = 0; i < Size; i++)
                {
                    double x = XOf(i) * _k, z = ZOf(j) * _k;
                    int n = j * Size + i;
                    _shakeX[n] = (float)((Noise.Value(x / 23, z / 23, 301) - 0.5) * 2 * shake + (Noise.Value(x / 7, z / 7, 303) - 0.5) * 0.5 * shake);
                    _shakeZ[n] = (float)((Noise.Value(x / 23, z / 23, 302) - 0.5) * 2 * shake + (Noise.Value(x / 7, z / 7, 304) - 0.5) * 0.5 * shake);
                    _press[n] = (float)(0.62 + 0.76 * Noise.Value(x / 15, z / 15, 305));
                }
            }
        }

        public double XOf(int i) => _west + (i - Border + 0.5) / _k;
        public double ZOf(int j) => _north + (j - Border + 0.5) / _k;

        /// <summary>Whether anything within so many metres of a place could show here.</summary>
        public bool Sees(double x, double z, double radius)
        {
            double r = radius + 4 / _k;
            return x + r > _west && x - r < _west + Side && z + r > _north && z - r < _north + Side;
        }

        // --- Shapes. Each adds to what is covered, and nothing shows until it is laid on. ---

        private bool Box(double x0, double z0, double x1, double z1, double spare, out int i0, out int j0, out int i1, out int j1)
        {
            i0 = Math.Max(0, (int)Math.Floor((x0 - _west) * _k + Border - spare)); i1 = Math.Min(Size - 1, (int)Math.Ceiling((x1 - _west) * _k + Border + spare));
            j0 = Math.Max(0, (int)Math.Floor((z0 - _north) * _k + Border - spare)); j1 = Math.Min(Size - 1, (int)Math.Ceiling((z1 - _north) * _k + Border + spare));
            if (i0 > i1 || j0 > j1) return false;
            _x0 = Math.Min(_x0, i0); _y0 = Math.Min(_y0, j0); _x1 = Math.Max(_x1, i1); _y1 = Math.Max(_y1, j1);
            return true;
        }

        /// <summary>One stroke of the pen.</summary>
        /// <param name="width">In points.</param>
        /// <param name="pressure">0 keeps the line even, 1 lets it swell and thin.</param>
        public InkCanvas Line(double ax, double az, double bx, double bz, double width, double pressure = 1)
        {
            if (!Box(Math.Min(ax, bx), Math.Min(az, bz), Math.Max(ax, bx), Math.Max(az, bz), width + 5, out int i0, out int j0, out int i1, out int j1)) return this;
            float x0 = (float)((ax - _west) * _k + Border - 0.5), y0 = (float)((az - _north) * _k + Border - 0.5), dx = (float)((bx - ax) * _k), dy = (float)((bz - az) * _k);
            float length = dx * dx + dy * dy, half = (float)width * 0.5f, p = (float)pressure;
            for (int j = j0; j <= j1; j++)
            {
                for (int i = i0; i <= i1; i++)
                {
                    int n = j * Size + i;
                    float x = i + _shakeX[n] - x0, y = j + _shakeZ[n] - y0;
                    float t = length < 1e-6f ? 0 : (x * dx + y * dy) / length;
                    t = t < 0 ? 0 : t > 1 ? 1 : t;
                    x -= dx * t; y -= dy * t;
                    float reach = half * (1 + (_press[n] - 1) * p) + 0.5f, d = x * x + y * y;
                    if (d >= reach * reach) continue;
                    float c = reach - (float)Math.Sqrt(d);
                    // A line thinner than a point is a faint one.
                    c = c > 1 ? 1 : c;
                    if (reach < 1) c *= reach;
                    if (c > _cover[n]) _cover[n] = c;
                }
            }
            return this;
        }

        public InkCanvas Path(ReadOnlySpan<GroundPoint> points, double width, bool closed = false, double pressure = 1)
        {
            for (int i = 1; i < points.Length; i++) Line(points[i - 1].X, points[i - 1].Z, points[i].X, points[i].Z, width, pressure);
            if (closed && points.Length > 2) Line(points[points.Length - 1].X, points[points.Length - 1].Z, points[0].X, points[0].Z, width, pressure);
            return this;
        }

        /// <summary>A shape without any inward corner, whichever way round.</summary>
        /// <param name="soft">How many points its edge takes to fade.</param>
        public InkCanvas Shape(ReadOnlySpan<GroundPoint> corners, double soft = 1)
        {
            double x0 = double.MaxValue, z0 = double.MaxValue, x1 = double.MinValue, z1 = double.MinValue, area = 0;
            for (int i = 0; i < corners.Length; i++)
            {
                GroundPoint p = corners[i], q = corners[(i + 1) % corners.Length];
                x0 = Math.Min(x0, p.X); x1 = Math.Max(x1, p.X); z0 = Math.Min(z0, p.Z); z1 = Math.Max(z1, p.Z);
                area += p.X * q.Z - q.X * p.Z;
            }
            if (!Box(x0, z0, x1, z1, 5 + soft, out int i0, out int j0, out int i1, out int j1)) return this;
            int n = corners.Length;
            Span<float> ex = stackalloc float[n], ey = stackalloc float[n], ec = stackalloc float[n];
            float sign = area > 0 ? 1 : -1;
            for (int i = 0; i < n; i++)
            {
                float ax = (float)((corners[i].X - _west) * _k + Border - 0.5), ay = (float)((corners[i].Z - _north) * _k + Border - 0.5);
                float bx = (float)((corners[(i + 1) % n].X - _west) * _k + Border - 0.5), by = (float)((corners[(i + 1) % n].Z - _north) * _k + Border - 0.5);
                float length = Math.Max(1e-6f, (float)Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay)));
                ex[i] = -(by - ay) / length * sign; ey[i] = (bx - ax) / length * sign; ec[i] = -(ex[i] * ax + ey[i] * ay);
            }
            float s = 1 / (float)Math.Max(1, soft);
            for (int j = j0; j <= j1; j++)
            {
                for (int i = i0; i <= i1; i++)
                {
                    int m = j * Size + i;
                    float x = i + _shakeX[m], y = j + _shakeZ[m], c = 1;
                    for (int e = 0; e < n && c > 0; e++) c = Math.Min(c, (ex[e] * x + ey[e] * y + ec[e]) * s + 0.5f);
                    if (c > _cover[m]) _cover[m] = c;
                }
            }
            return this;
        }

        public InkCanvas Disc(double x, double z, double radius, double soft = 1) => Round(x, z, radius, 0, soft);
        /// <summary>The line of a circle, or with bumps that of a crown of leaves.</summary>
        public InkCanvas Circle(double x, double z, double radius, double width, double bumps = 0, int count = 6, double turn = 0) => Round(x, z, radius, width, 1, bumps, count, turn);

        private InkCanvas Round(double x, double z, double radius, double width, double soft, double bumps = 0, int count = 6, double turn = 0)
        {
            double r = radius * (1 + bumps);
            if (!Box(x - r, z - r, x + r, z + r, 5 + width + soft, out int i0, out int j0, out int i1, out int j1)) return this;
            float cx = (float)((x - _west) * _k + Border - 0.5), cy = (float)((z - _north) * _k + Border - 0.5), big = (float)(radius * _k), half = (float)width * 0.5f, s = 1 / (float)Math.Max(1, soft);
            for (int j = j0; j <= j1; j++)
            {
                for (int i = i0; i <= i1; i++)
                {
                    int n = j * Size + i;
                    float dx = i + _shakeX[n] - cx, dy = j + _shakeZ[n] - cy, d = (float)Math.Sqrt(dx * dx + dy * dy), edge = big, c;
                    if (bumps > 0) edge *= 1 + (float)(bumps * Math.Cos(Math.Atan2(dy, dx) * count + turn));
                    if (width <= 0) c = (edge - d) * s + 0.5f;
                    else { float reach = half * _press[n] + 0.5f; c = reach - Math.Abs(d - edge); if (reach < 1) c *= reach; }
                    c = c > 1 ? 1 : c;
                    if (c > _cover[n]) _cover[n] = c;
                }
            }
            return this;
        }

        /// <summary>Lets a function of the place decide, over the whole piece. It is asked once for each point.</summary>
        public InkCanvas Everywhere(Func<double, double, double> cover)
        {
            for (int j = 0; j < Size; j++) for (int i = 0; i < Size; i++) { int n = j * Size + i; float c = (float)cover(XOf(i), ZOf(j)); if (c > _cover[n]) _cover[n] = c; }
            _x0 = _y0 = 0; _x1 = _y1 = Size - 1;
            return this;
        }

        /// <summary>Leaves only thin parallel lines of what is covered.</summary>
        /// <param name="angle">Of the lines, from east towards south.</param>
        /// <param name="spacing">Between them, in points.</param>
        public InkCanvas Hatched(double angle, double spacing, double width)
        {
            float nx = (float)-Math.Sin(angle), ny = (float)Math.Cos(angle), gap = (float)spacing, half = (float)width * 0.5f;
            // Counted from the middle of the world, so that lines run on into the next piece.
            double shift = ((_west * _k - Border + 0.5) * nx + (_north * _k - Border + 0.5) * ny) % spacing;
            for (int j = _y0; j <= _y1; j++)
            {
                for (int i = _x0; i <= _x1; i++)
                {
                    int n = j * Size + i;
                    if (_cover[n] <= 0) continue;
                    float v = (i + _shakeX[n]) * nx + (j + _shakeZ[n]) * ny + (float)shift;
                    v -= (float)Math.Floor(v / gap) * gap;
                    float d = Math.Min(v, gap - v), reach = half * _press[n] + 0.5f, c = reach - d;
                    c = c <= 0 ? 0 : c > 1 ? 1 : c;
                    if (reach < 1) c *= reach;
                    _cover[n] = Math.Min(_cover[n], 1) * c;
                }
            }
            return this;
        }

        /// <summary>Takes everything away that a shape covers. The shape is given by where it is 1.</summary>
        public InkCanvas Without(Func<double, double, double> hole)
        {
            for (int j = _y0; j <= _y1; j++) for (int i = _x0; i <= _x1; i++) { int n = j * Size + i; if (_cover[n] > 0) _cover[n] *= 1 - (float)hole(XOf(i), ZOf(j)); }
            return this;
        }

        // --- Laying on ---

        /// <summary>Lays what is covered on the paper, and begins afresh.</summary>
        /// <param name="uneven">0 is flat. 1 pools like water that dries.</param>
        public void Lay(Tint t, double strength, double uneven = 0)
        {
            float s = (float)strength, u = (float)uneven;
            for (int j = _y0; j <= _y1; j++)
            {
                for (int i = _x0; i <= _x1; i++)
                {
                    int n = j * Size + i;
                    float c = _cover[n];
                    if (c <= 0) continue;
                    _cover[n] = 0;
                    c = (c > 1 ? 1 : c) * s;
                    if (u > 0) c *= 1 + (_press[n] - 1) * u;
                    if (c > 1) c = 1;
                    float rest = 1 - c;
                    _r[n] = _r[n] * rest + t.R * c; _g[n] = _g[n] * rest + t.G * c; _b[n] = _b[n] * rest + t.B * c; _a[n] = _a[n] * rest + c;
                }
            }
            _x0 = _y0 = Size; _x1 = _y1 = -1;
        }

        /// <summary>Lets everything fade by a function of the place, such as towards what nobody has seen.</summary>
        public void Fade(Func<double, double, double> keep)
        {
            for (int j = 0; j < Size; j++)
                for (int i = 0; i < Size; i++)
                {
                    int n = j * Size + i;
                    if (_a[n] <= 0) continue;
                    float k = (float)keep(XOf(i), ZOf(j));
                    _r[n] *= k; _g[n] *= k; _b[n] *= k; _a[n] *= k;
                }
        }

        /// <summary>True when there is nothing on it at all.</summary>
        public bool IsBlank { get { foreach (float a in _a) if (a > 0.004f) return false; return true; } }

        /// <summary>
        /// Red, green, blue and alpha of each point, the northernmost row first. Alpha is not multiplied into the colours.
        /// </summary>
        /// <param name="forLinear">
        /// Unity blends in linear light, in which thin ink would look washed out. Alpha is then raised to what gives the same
        /// picture over parchment as ordinary blending does.
        /// </param>
        public void Write(byte[] into, bool forLinear)
        {
            for (int n = 0; n < _a.Length; n++)
            {
                float a = _a[n];
                int at = n * 4;
                if (a <= 0.002f) { into[at] = 60; into[at + 1] = 44; into[at + 2] = 30; into[at + 3] = 0; continue; }
                float r = _r[n] / a, g = _g[n] / a, b = _b[n] / a;
                into[at] = ToByte(r); into[at + 1] = ToByte(g); into[at + 2] = ToByte(b);
                into[at + 3] = ToByte(forLinear ? Linearly(a, (r + g * 2 + b) * 0.25f) : a);
            }
        }

        /// <summary>The alpha that gives in linear light what this one gives in the light of the screen, over parchment.</summary>
        public static float Linearly(float alpha, float tone)
        {
            const float paper = 0.66f;
            if (alpha <= 0 || alpha >= 1 || Math.Abs(tone - paper) < 0.05f) return alpha;
            float seen = tone * alpha + paper * (1 - alpha), under = Light(paper);
            return Math.Max(0, Math.Min(1, (under - Light(seen)) / (under - Light(tone))));
        }

        private static float Light(float v) => (float)Math.Pow(v, 2.2);
        private static byte ToByte(float v) => (byte)(v <= 0 ? 0 : v >= 1 ? 255 : v * 255 + 0.5f);
    }
}
