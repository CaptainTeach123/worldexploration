"""
Draws one moment as the game camera sees it, and close by. A small rasteriser with the real textures, so that a
picture takes a fraction of a second. Lengths are metres in Unity space.
"""
import json
from pathlib import Path
import numpy as np
from numba import njit
from PIL import Image, ImageDraw
ROOT = Path(__file__).resolve().parents[4]; ART = ROOT / 'unity/Assets/LongNight/Art'
_pictures, _materials = {}, None
GEAR = {'steel': (0.62, 0.65, 0.70), 'iron': (0.3, 0.3, 0.33), 'timber': (0.42, 0.27, 0.14), 'leather': (0.2, 0.12, 0.07)}


def picture(material):
    global _materials
    if _materials is None: _materials = json.loads((ART / 'materials.json').read_text())['materials']
    if 'base' not in _materials[material]: return np.full((1, 1, 3), 0.8)
    if material not in _pictures:
        im = Image.open(ART / _materials[material]['base']).convert('RGB').resize((1024, 1024), Image.BOX); _pictures[material] = (np.asarray(im)[::-1] / 255.0) ** 2.2
    return _pictures[material]


@njit(cache=True, fastmath=True)
def raster(S, Z, T, UV, tex, tone, tag, depth, color, who, N, base):
    H, W = depth.shape; h, w = tex.shape[:2]
    for i in range(len(T)):
        a, b, c = T[i]
        if Z[a] <= 0.05 or Z[b] <= 0.05 or Z[c] <= 0.05: continue
        ax, ay, bx, by, cx, cy = S[a, 0], S[a, 1], S[b, 0], S[b, 1], S[c, 0], S[c, 1]; den = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay)
        if abs(den) < 1e-12: continue
        x0, x1 = max(0, int(np.floor(min(ax, bx, cx)))), min(W - 1, int(np.ceil(max(ax, bx, cx)))); y0, y1 = max(0, int(np.floor(min(ay, by, cy)))), min(H - 1, int(np.ceil(max(ay, by, cy))))
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                px, py = x + 0.5, y + 0.5; v = ((px - ax) * (cy - ay) - (cx - ax) * (py - ay)) / den; u = ((bx - ax) * (py - ay) - (px - ax) * (by - ay)) / den; t = 1 - v - u
                if v < -1e-9 or u < -1e-9 or t < -1e-9: continue
                q = t / Z[a] + v / Z[b] + u / Z[c]; z = 1 / q
                if z >= depth[y, x]: continue
                depth[y, x] = z; k0, k1, k2 = t / Z[a] * z, v / Z[b] * z, u / Z[c] * z; who[y, x] = tag[i]
                tu = (UV[i, 0, 0] * k0 + UV[i, 1, 0] * k1 + UV[i, 2, 0] * k2) % 1.0; tv = (UV[i, 0, 1] * k0 + UV[i, 1, 1] * k1 + UV[i, 2, 1] * k2) % 1.0
                m = tex[min(h - 1, int(tv * h)), min(w - 1, int(tu * w))]
                for k in range(3): color[y, x, k] = m[k] * tone[i, k] * base
                nx = N[a, 0] * k0 + N[b, 0] * k1 + N[c, 0] * k2; ny = N[a, 1] * k0 + N[b, 1] * k1 + N[c, 1] * k2; nz = N[a, 2] * k0 + N[b, 2] * k1 + N[c, 2] * k2
                s = np.sqrt(nx * nx + ny * ny + nz * nz) + 1e-9; light = 0.45 + 0.35 * ny / s + 0.55 * max(0.0, (0.45 * nx + 0.65 * ny + 0.61 * nz) / s)
                for k in range(3): color[y, x, k] *= light


LENS, PITCH = 26, 42  # As in OverheadCamera.cs.


def shot(things, target, azimuth, distance=16.0, pitch=PITCH, size=(520, 520), span=None):
    """
    things: (points, triangles, uv of each corner, picture, tone of each triangle, tag of each triangle). Azimuth in degrees:
    0 looks at the front of a character that faces +Z. `span` is the height in metres that the picture shows; without it
    a metre has as many pixels as on a screen of 1440 lines.
    """
    a, e = np.radians(azimuth), np.radians(pitch); back = np.array([np.sin(a) * np.cos(e), np.sin(e), np.cos(a) * np.cos(e)]); front = -back; r = np.cross([0, 1, 0], front); r /= np.linalg.norm(r); R = np.stack([r, np.cross(front, r), front]); eye = np.asarray(target) + back * distance
    W, H = size; f = 720 / np.tan(np.radians(LENS) / 2) if span is None else H / span * distance; depth = np.full((H, W), 1e9); color = np.full((H, W, 3), 0.03); who = np.full((H, W), -1)
    for P, F, UV, tex, tone, tag in things:
        q = (P - eye) @ R.T; z = q[:, 2]; S = np.stack([W / 2 + f * q[:, 0] / np.maximum(z, 1e-3), H / 2 - f * q[:, 1] / np.maximum(z, 1e-3)], 1); n = np.cross(P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]]); N = np.zeros_like(P); [np.add.at(N, F[:, k], n) for k in range(3)]
        raster(S, z, F, UV, tex, tone, tag, depth, color, who, N, 2.0)
    m = depth < 1e8; y, x = np.mgrid[0:H, 0:W]; at = np.zeros((H, W, 3)); at[m] = eye + (np.stack([(x + 0.5 - W / 2) / f, (H / 2 - y - 0.5) / f, np.ones((H, W))], -1)[m] * depth[m][:, None]) @ R
    return (np.clip(color, 0, 1) ** (1 / 2.2) * 255).astype('u1'), depth, who, at


def floor(fn):
    n = 40; g = np.linspace(-3, 3, n + 1); X, Z = np.meshgrid(g, g); Y = fn(X, Z); P = np.stack([X, Y, Z], -1).reshape(-1, 3); i = np.arange(n * (n + 1)).reshape(n, n + 1)[:, :-1].reshape(-1); F = np.concatenate([np.stack([i, i + n + 1, i + 1], 1), np.stack([i + 1, i + n + 1, i + n + 2], 1)]); c = np.floor(P[F].mean(1)[:, [0, 2]] * 2).sum(1) % 2; tone = (0.10 + 0.035 * c)[:, None] * np.ones(3)
    return P, F, np.zeros((len(F), 3, 2)), np.ones((1, 1, 3)), tone, np.full(len(F), -2)


def person(fig, V, parts=False):
    """The figure as one thing for each material. With parts, every part of the body has a plain colour of its own."""
    out = []
    for k, m in enumerate(fig.materials):
        s = fig.M == k
        if parts: t = palette()[fig.tpart[s]]; out.append((V, fig.F[s], fig.UV[s], np.ones((1, 1, 3)), t, np.arange(len(fig.F))[s]))
        else: out.append((V, fig.F[s], fig.UV[s], picture(m), np.ones((s.sum(), 3)), np.arange(len(fig.F))[s]))
    return out


def palette(): r = np.random.default_rng(5); return 0.12 + 0.6 * r.random((32, 3))


def gear(g, Q, tone=None): F = g.F; c = np.tile(tone, (len(F), 1)) if tone is not None else np.clip(g.C[F].mean(1) * 0.55 + 0.05, 0, 1); return Q, F, np.zeros((len(F), 3, 2)), np.ones((1, 1, 3)), c, np.full(len(F), 10 ** 6)


def label(img, lines):
    im = Image.fromarray(img); d = ImageDraw.Draw(im); y = 4
    for l in lines: d.text((6, y), l, fill=(255, 255, 255), stroke_width=2, stroke_fill=(0, 0, 0)); y += 13
    return im
