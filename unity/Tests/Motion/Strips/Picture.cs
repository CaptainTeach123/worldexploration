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

/// <summary>Draws triangles with a sun, its shadows and a grid on the ground. Quick rather than pretty.</summary>
sealed class Picture
{
    private const int Shade = 2048; private readonly int _w, _h; private readonly float[] _depth; private readonly Vector3[] _pixel; private readonly float[] _sun = new float[Shade * Shade];
    private readonly Vector3 _right, _up, _back, _mid; private readonly float _scale, _extent; private readonly Vector3 _light = Vector3.Normalize(new Vector3(0.45f, 1, 0.35f)); private readonly Vector3 _lx, _ly;
    private readonly List<(Vector3[] P, Soup S)> _things = new();

    public Picture(int width, int height, Vector3 mid, float pitch, float across, float extent)
    {
        _w = width * 2; _h = height * 2; _depth = new float[_w * _h]; _pixel = new Vector3[_w * _h]; Array.Fill(_depth, -1e9f); _mid = mid; _scale = _w / across; _extent = extent; _back = new Vector3(0, MathF.Sin(pitch), MathF.Cos(pitch)); _right = new Vector3(-1, 0, 0); _up = new Vector3(0, MathF.Cos(pitch), -MathF.Sin(pitch));
        _lx = Vector3.Normalize(Vector3.Cross(_light, Vector3.UnitY)); _ly = Vector3.Cross(_lx, _light); Array.Fill(_sun, -1e9f);
    }
    public void Add(Vector3[] p, Soup s) => _things.Add((p, s));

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
        Parallel.For(0, Bands, band => { foreach ((Vector3[] p, Soup s) in _things) for (int i = 0; i < s.Count; i += 3) Fill(Lit(p[i]), Lit(p[i + 1]), Lit(p[i + 2]), Shade, Shade, _sun, null, band * Shade / Bands, (band + 1) * Shade / Bands); });
        Parallel.For(0, Bands, band =>
        {
            foreach ((Vector3[] p, Soup s) in _things) for (int i = 0; i < s.Count; i += 3)
            {
                Vector3 a = p[i], b = p[i + 1], c = p[i + 2], n = Vector3.Cross(b - a, c - a); if (n.LengthSquared() < 1e-14f) continue; n = Vector3.Normalize(n); if (Vector3.Dot(n, _back) < 0) n = -n; int k = i;
                Fill(Screen(a), Screen(b), Screen(c), _w, _h, _depth, (at, u, v, t) =>
                {
                    Vector2 q = s.Uv[k] * u + s.Uv[k + 1] * v + s.Uv[k + 2] * t; int tx = (int)(q.X * 512) & 511, ty = 511 - ((int)(q.Y * 512) & 511), o = (ty * 512 + tx) * 3; var col = new Vector3(s.Texture[o], s.Texture[o + 1], s.Texture[o + 2]) / 255 * s.Colour[k]; col = new Vector3(MathF.Pow(col.X, 0.8f), MathF.Pow(col.Y, 0.8f), MathF.Pow(col.Z, 0.8f)) + new Vector3(0.03f);
                    float lit = MathF.Max(0, Vector3.Dot(n, _light)) * Sun(a * u + b * v + c * t + n * 0.01f); _pixel[at] = col * (new Vector3(0.42f, 0.48f, 0.6f) * (0.65f + 0.35f * n.Y) + new Vector3(1.05f, 0.98f, 0.88f) * lit);
                }, band * _h / Bands, (band + 1) * _h / Bands);
            }
            for (int y = band * _h / Bands; y < (band + 1) * _h / Bands; y++) for (int x = 0; x < _w; x++)
            {
                Vector3 at = _mid + _right * ((x + 0.5f - _w / 2f) / _scale) - _up * ((y + 0.5f - _h / 2f) / _scale); float z = -at.Y / _back.Y; if (z <= _depth[y * _w + x]) continue; Vector3 p = at + _back * z; float line = 0.012f * grid * 2;
                bool on = Near(p.X, grid) < line || Near(p.Z, grid) < line; _pixel[y * _w + x] = new Vector3(on ? 0.40f : 0.31f) * (0.6f + 0.4f * Sun(p));
            }
        });
        int w = _w / 2, h = _h / 2; var o = new byte[w * h * 3]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { Vector3 c = (_pixel[y * 2 * _w + x * 2] + _pixel[y * 2 * _w + x * 2 + 1] + _pixel[(y * 2 + 1) * _w + x * 2] + _pixel[(y * 2 + 1) * _w + x * 2 + 1]) * 0.25f; for (int k = 0; k < 3; k++) o[(y * w + x) * 3 + k] = (byte)Math.Clamp((k == 0 ? c.X : k == 1 ? c.Y : c.Z) * 255, 0, 255); }
        using var f = File.Create(file); f.Write(System.Text.Encoding.ASCII.GetBytes($"P6\n{w} {h}\n255\n")); f.Write(o);
    }
    private static float Near(float v, float step) { v = MathF.Abs(v % step); return MathF.Min(v, step - v); }
}
