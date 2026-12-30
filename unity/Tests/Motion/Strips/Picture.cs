#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using System.Threading.Tasks;

/// <summary>A triangle soup with a picture and a skin, from tools/unity/strip_mesh.py.</summary>
sealed class Soup
{
    public readonly int Count; public readonly Vector3[] Place, Colour; public readonly Vector2[] Uv; public readonly int[] Joint; public readonly float[] Weight; public readonly byte[] Texture;
    public Soup(string file)
    {
        using var r = new BinaryReader(new MemoryStream(File.ReadAllBytes(file))); Count = r.ReadInt32(); Place = new Vector3[Count]; Colour = new Vector3[Count]; Uv = new Vector2[Count]; Joint = new int[Count * 4]; Weight = new float[Count * 4];
        for (int i = 0; i < Count; i++) Place[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); for (int i = 0; i < Count; i++) Uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); for (int i = 0; i < Count; i++) Colour[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        for (int i = 0; i < Count * 4; i++) Joint[i] = r.ReadInt32(); for (int i = 0; i < Count * 4; i++) Weight[i] = r.ReadSingle(); Texture = r.ReadBytes(512 * 512 * 3);
    }
}

/// <summary>The shadow that climbs over the Professor: the sums of NightShade, NightDarken and NightSmoulder in Shaders/NightSurface.hlsl.</summary>
sealed class Gloom
{
    private readonly byte[] _noise; public float Share, Height, Clock, Eye; public Vector3 At, Left, Right;
    public Gloom(string folder) => _noise = File.ReadAllBytes(Path.Combine(folder, "noise.raw"));
    private Vector3 Noise(float u, float v)
    {
        u = (u - MathF.Floor(u)) * 256 - 0.5f; v = (1 - v - MathF.Floor(1 - v)) * 256 - 0.5f; int x = (int)MathF.Floor(u), y = (int)MathF.Floor(v); float a = u - x, b = v - y; Vector3 T(int i, int j) { int o = ((j & 255) * 256 + (i & 255)) * 3; return new Vector3(_noise[o], _noise[o + 1], _noise[o + 2]) / 255; }
        return Vector3.Lerp(Vector3.Lerp(T(x, y), T(x + 1, y), a), Vector3.Lerp(T(x, y + 1), T(x + 1, y + 1), a), b);
    }
    private static float Smooth(float a, float b, float v) { v = Math.Clamp((v - a) / (b - a), 0, 1); return v * v * (3 - 2 * v); }
    private static Vector3 Glare(Vector3 p, Vector3 eye, float r) { float d = (p - eye).Length() / r, halo = d * 0.42f; return new Vector3(0.80f, 0.84f, 1) * (5 * (1 - Smooth(0.45f, 1, d))) + new Vector3(0.34f, 0.16f, 0.90f) * (0.55f * MathF.Exp(-halo * halo)); }
    /// <summary>How dark it is at a place, and the light that it gives by itself.</summary>
    public (float Dark, Vector3 Light) Of(Vector3 p, Vector3 n, Vector3 back, bool face)
    {
        Vector3 q = p - At; float side = Math.Clamp((MathF.Abs(n.X) - MathF.Abs(n.Z)) * 2 + 0.5f, 0, 1), rise = Clock * 0.13f; Vector3 smoke = Vector3.Lerp(Noise(q.X * 1.9f, q.Y * 1.1f - rise), Noise(q.Z * 1.9f + 0.37f, q.Y * 1.1f - rise + 0.37f), side);
        float ragged = Math.Clamp((smoke.X - 0.55f) * 1.1f + (Noise((q.X + q.Z) * 2.3f, (q.Y - q.Z * 0.6f) * 2.3f).Z - 0.5f) * 0.12f, -0.32f, 0.32f), over = Height > 0.01f ? -0.38f + (Height + 0.76f) * Share - q.Y + ragged : Share * 1.4f - 0.7f + ragged, dark = Smooth(0, 0.05f, over), thin = Math.Clamp(1 - MathF.Abs(over - 0.010f) / 0.016f, 0, 1);
        float seam = (thin * thin + 0.10f * MathF.Exp(-MathF.Abs(over) * 16)) * Math.Clamp((1 - Share) * 14, 0, 1), smoulder = Smooth(0.50f, 0.70f, smoke.Y), rim = MathF.Pow(1 - Math.Clamp(MathF.Abs(Vector3.Dot(n, back)), 0, 1), 4);
        Vector3 light = new Vector3(0.33f, 0.10f, 0.86f) * (seam * 2.4f + dark * (rim * (0.05f + 0.85f * smoulder) + 0.010f * smoulder * 0.5f + 0.0012f)); if (Height <= 0.01f) { if (Eye > 0 && MathF.Min((p - Left).Length(), (p - Right).Length()) < Eye) light += new Vector3(3, 3.6f, 4.2f); } else if (face) light += (Glare(p, Left, Eye) + Glare(p, Right, Eye)) * Smooth(0.80f, 0.97f, Share); return (dark, light);
    }
}

/// <summary>Draws triangles with a sun, its shadows and a grid on the ground. Quick rather than pretty.</summary>
sealed class Picture
{
    private const int Shade = 2048; private readonly int _w, _h; private readonly float[] _depth; private readonly Vector3[] _pixel; private readonly float[] _sun = new float[Shade * Shade];
    private readonly Vector3 _right, _up, _back, _mid; private readonly float _scale, _extent; private readonly Vector3 _light = Vector3.Normalize(new Vector3(0.45f, 1, 0.35f)); private readonly Vector3 _lx, _ly;
    private readonly List<(Vector3[] P, Soup S, Gloom? G, bool Face)> _things = new();
    /// <summary>Share of the light that is left at night.</summary>
    public float Light = 1;

    public Picture(int width, int height, Vector3 mid, float pitch, float across, float extent)
    {
        _w = width * 2; _h = height * 2; _depth = new float[_w * _h]; _pixel = new Vector3[_w * _h]; Array.Fill(_depth, -1e9f); _mid = mid; _scale = _w / across; _extent = extent; _back = new Vector3(0, MathF.Sin(pitch), MathF.Cos(pitch)); _right = new Vector3(-1, 0, 0); _up = new Vector3(0, MathF.Cos(pitch), -MathF.Sin(pitch));
        _lx = Vector3.Normalize(Vector3.Cross(_light, Vector3.UnitY)); _ly = Vector3.Cross(_lx, _light); Array.Fill(_sun, -1e9f);
    }
    public void Add(Vector3[] p, Soup s, Gloom? g = null, bool face = false) => _things.Add((p, s, g, face));

    private static void Fill(Vector3 a, Vector3 b, Vector3 c, int w, int h, float[] depth, Action<int, float, float, float>? shade, int y0, int y1)
    {
        float area = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X); if (MathF.Abs(area) < 1e-9f) return; int lx = Math.Max(0, (int)MathF.Min(a.X, MathF.Min(b.X, c.X))), hx = Math.Min(w - 1, (int)MathF.Max(a.X, MathF.Max(b.X, c.X)) + 1), ly = Math.Max(y0, (int)MathF.Min(a.Y, MathF.Min(b.Y, c.Y))), hy = Math.Min(y1 - 1, (int)MathF.Max(a.Y, MathF.Max(b.Y, c.Y)) + 1);
        for (int y = ly; y <= hy; y++) for (int x = lx; x <= hx; x++)
        {
            float px = x + 0.5f, py = y + 0.5f, u = ((b.X - px) * (c.Y - py) - (b.Y - py) * (c.X - px)) / area, v = ((c.X - px) * (a.Y - py) - (c.Y - py) * (a.X - px)) / area, t = 1 - u - v; if (u < 0 || v < 0 || t < 0) continue;
            float z = u * a.Z + v * b.Z + t * c.Z; int i = y * w + x; if (z <= depth[i]) continue; depth[i] = z; shade?.Invoke(i, u, v, t);
        }
    }
    private Vector3 Screen(Vector3 p) { p -= _mid; return new Vector3(_w / 2f + Vector3.Dot(p, _right) * _scale, _h / 2f - Vector3.Dot(p, _up) * _scale, Vector3.Dot(p, _back)); }
    private Vector3 Lit(Vector3 p) { p -= _mid; return new Vector3(Shade / 2f + Vector3.Dot(p, _lx) * Shade / _extent, Shade / 2f + Vector3.Dot(p, _ly) * Shade / _extent, Vector3.Dot(p, _light)); }
    private float Sun(Vector3 p) { Vector3 q = Lit(p); int x = (int)q.X, y = (int)q.Y; float s = 0; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { int a = x + i, b = y + j; s += a < 0 || b < 0 || a >= Shade || b >= Shade || _sun[b * Shade + a] < q.Z + 0.03f * _extent / 10 ? 1 : 0; } return s / 9; }

    public void Save(string file, float grid)
    {
        const int Bands = 16;
        Parallel.For(0, Bands, band => { foreach ((Vector3[] p, Soup s, _, _) in _things) for (int i = 0; i < s.Count; i += 3) Fill(Lit(p[i]), Lit(p[i + 1]), Lit(p[i + 2]), Shade, Shade, _sun, null, band * Shade / Bands, (band + 1) * Shade / Bands); });
        Parallel.For(0, Bands, band =>
        {
            foreach ((Vector3[] p, Soup s, Gloom? g, bool own) in _things) for (int i = 0; i < s.Count; i += 3)
            {
                Vector3 a = p[i], b = p[i + 1], c = p[i + 2], n = Vector3.Cross(b - a, c - a); if (n.LengthSquared() < 1e-14f) continue; n = Vector3.Normalize(n); if (Vector3.Dot(n, _back) < 0) n = -n; int k = i;
                Fill(Screen(a), Screen(b), Screen(c), _w, _h, _depth, (at, u, v, t) =>
                {
                    Vector2 q = s.Uv[k] * u + s.Uv[k + 1] * v + s.Uv[k + 2] * t; int tx = (int)(q.X * 512) & 511, ty = 511 - ((int)(q.Y * 512) & 511), o = (ty * 512 + tx) * 3; var col = new Vector3(s.Texture[o], s.Texture[o + 1], s.Texture[o + 2]) / 255 * s.Colour[k]; col = new Vector3(MathF.Pow(col.X, 0.8f), MathF.Pow(col.Y, 0.8f), MathF.Pow(col.Z, 0.8f)) + new Vector3(0.03f);
                    float lit = MathF.Max(0, Vector3.Dot(n, _light)) * Sun(a * u + b * v + c * t + n * 0.01f); _pixel[at] = col * (new Vector3(0.42f, 0.48f, 0.6f) * (0.65f + 0.35f * n.Y) + new Vector3(1.05f, 0.98f, 0.88f) * lit) * Light;
                    if (g == null || g.Share <= 0 && g.Height > 0.01f) return; Vector3 at3 = a * u + b * v + c * t; (float dark, Vector3 glow) = g.Of(at3, n, _back, own); Vector3 Curve(Vector3 l, float e) => new Vector3(MathF.Pow(l.X, e), MathF.Pow(l.Y, e), MathF.Pow(l.Z, e));
                    Vector3 stuff = new Vector3(s.Texture[o], s.Texture[o + 1], s.Texture[o + 2]) / 255; float grey = Vector3.Dot(Curve(stuff, 2.2f), new Vector3(0.21f, 0.72f, 0.07f)); Vector3 black = (grey * new Vector3(0.13f, 0.12f, 0.155f) + new Vector3(0.0060f, 0.0052f, 0.0078f)) * (0.35f + 1.3f * lit) * MathF.Pow(Light, 2.2f);
                    Vector3 sum = Vector3.Lerp(Curve(_pixel[at], 2.2f), black, dark) + glow; _pixel[at] = Curve(new Vector3(1 - MathF.Exp(-sum.X * 1.1f), 1 - MathF.Exp(-sum.Y * 1.1f), 1 - MathF.Exp(-sum.Z * 1.1f)), 1 / 2.2f);
                }, band * _h / Bands, (band + 1) * _h / Bands);
            }
            for (int y = band * _h / Bands; y < (band + 1) * _h / Bands; y++) for (int x = 0; x < _w; x++)
            {
                Vector3 at = _mid + _right * ((x + 0.5f - _w / 2f) / _scale) - _up * ((y + 0.5f - _h / 2f) / _scale); float z = -at.Y / _back.Y; if (z <= _depth[y * _w + x]) continue; Vector3 p = at + _back * z; float line = 0.012f * grid * 2;
                bool on = Near(p.X, grid) < line || Near(p.Z, grid) < line; _pixel[y * _w + x] = new Vector3(on ? 0.40f : 0.31f) * ((0.6f + 0.4f * Sun(p)) * Light);
            }
        });
        int w = _w / 2, h = _h / 2; var o = new byte[w * h * 3]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { Vector3 c = (_pixel[y * 2 * _w + x * 2] + _pixel[y * 2 * _w + x * 2 + 1] + _pixel[(y * 2 + 1) * _w + x * 2] + _pixel[(y * 2 + 1) * _w + x * 2 + 1]) * 0.25f; for (int k = 0; k < 3; k++) o[(y * w + x) * 3 + k] = (byte)Math.Clamp((k == 0 ? c.X : k == 1 ? c.Y : c.Z) * 255, 0, 255); }
        using var f = File.Create(file); f.Write(System.Text.Encoding.ASCII.GetBytes($"P6\n{w} {h}\n255\n")); f.Write(o);
    }
    private static float Near(float v, float step) { v = MathF.Abs(v % step); return MathF.Min(v, step - v); }
}
