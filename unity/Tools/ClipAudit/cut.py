"""
What the cutaway of the game takes out of the picture: the sums of Shaders/NightCut.hlsl and NightCutaway in Shaders/NightSurface.hlsl,
with the picture of the city that Game/Detail/TownWindows.cs paints. The numbers are read out of those files. Change them there, and
the sums on both sides. Used by cutaway.py, by draw.py and by tools/unity/detail/picture.py.
"""
import json, math, re
from pathlib import Path
import numpy as np

ROOT = Path(__file__).resolve().parents[3]; GAME = ROOT / 'unity/Assets/LongNight'
_cut, _surface, _windows, _camera = ((GAME / f).read_text(encoding='utf8') for f in ('Shaders/NightCut.hlsl', 'Shaders/NightSurface.hlsl', 'Game/Detail/TownWindows.cs', 'Game/World/Cutaway.cs'))
BOXES = np.array([[float(v) for v in m.split(',')] for m in re.findall(r'^\s+float4\(([^)]*)\),', _cut, re.M)]); HANGS, STAGE = (int(re.search(n + r' (\d+)', _cut)[1]) for n in ('LN_HANGS', 'LN_STAGE'))
_one = lambda name, text: float(re.search(name + r' = ([\d.]+)f?', text)[1]); HIP, OPEN, ASIDE, BODY = (_one(n, _cut) for n in ('LN_HIP', 'LN_OPEN', 'LN_ASIDE', 'LN_BODY')); REACH, SEAM = _one('Reach', _windows), _one('Seam', _windows)
RADIUS, INDOORS = _one('Radius', _camera), _one('RadiusInside', _camera); SINKS = tuple(int(re.search(n + r' (\d+)', _cut)[1]) for n in ('LN_ARCH', 'LN_PIER', 'LN_STAIR')); TREES = ('bark', 'leaf_oak', 'leaf_bough', 'leaf_pine', 'leaf_beard', 'leaf_twig')
assert len(BOXES) == 16
clip = lambda v: np.clip(v, 0, 1)
def smooth(a, b, v): t = clip((np.asarray(v, 'f8') - a) / (b - a)); return t * t * (3 - 2 * t)


class Homes:
    """The picture of the city: metres inside of the nearest house, and the way that its front looks."""
    N = 256
    def __init__(self, homes=None):
        homes = homes or json.loads((GAME / 'World/detail.json').read_text())['homes']; n = self.N; X, Z = np.meshgrid(np.arange(n) + 0.5 - n / 2, np.arange(n) + 0.5 - n / 2); self.deep = np.full((n, n), -REACH); self.front = np.zeros((n, n, 2))
        for h in homes:
            a = math.radians(h['yaw']); s, c = math.sin(a), math.cos(a); x, z = X - h['position'][0], Z - h['position'][2]; d = np.minimum(h['size'][0] / 2 + SEAM - np.abs(x * c - z * s), h['size'][1] / 2 - np.abs(x * s + z * c)); m = d > self.deep; self.deep[m] = d[m]; self.front[m] = (s, c)
        self.byte = np.round((np.clip(self.deep / (2 * REACH), -0.5, 0.5) + 0.5) * 255)

    def inside(self, x, z):
        """As the card reads it: between four texels, and the front from the nearest."""
        x, z = np.broadcast_arrays(np.asarray(x, 'f8'), np.asarray(z, 'f8')); n = self.N; u, v = x + n / 2, z + n / 2; ok = (u >= 0) & (u < n) & (v >= 0) & (v < n); i, j = np.clip(u.astype(int), 0, n - 1), np.clip(v.astype(int), 0, n - 1)
        a, b = np.clip(u - 0.5, 0, n - 1.001), np.clip(v - 0.5, 0, n - 1.001); p, q = a.astype(int), b.astype(int); a, b = a - p, b - q; t = self.byte; d = ((t[q, p] * (1 - a) + t[q, p + 1] * a) * (1 - b) + (t[q + 1, p] * (1 - a) + t[q + 1, p + 1] * a) * b) / 255 * 2 * REACH - REACH
        return np.where(ok, d, -REACH), np.where(ok[..., None], self.front[j, i], 0)


_homes = None
def city():
    global _homes
    if _homes is None: _homes = Homes()
    return _homes


class View:
    """One look of the camera at a player whose feet stand at `at`."""
    def __init__(self, at, cam, homes=None, inside=False):
        self.at, self.cam = np.array(at, 'f8'), np.array(cam, 'f8'); self.focus = self.at + [0, 1, 0]; d = (self.cam - self.focus)[[0, 2]]; self.long = max(np.hypot(*d), 0.01); self.to = d / self.long; self.homes = homes or city(); self.radius = INDOORS if inside else RADIUS; self.lens = 6 * float(smooth(-1.2, -0.4, self.homes.inside(self.cam[0], self.cam[2])[0]))

    def sunk(self, mx, mz, front):
        """How far the house at the place has sunk to the hip."""
        fx, fz = front; faces = fx * self.to[0] + fz * self.to[1]; before = (self.focus[0] - mx) * fx + (self.focus[2] - mz) * fz; ahead = (mx - self.focus[0]) * self.to[0] + (mz - self.focus[2]) * self.to[1]
        return float(max(smooth(0.2, 0.4, -faces) * smooth(-1, 1, before), smooth(0.2, 0.4, faces) * smooth(1, -1, before)) * clip((ahead + self.long * 1.6 + 4) / 4))

    def wide(self, front):
        """Metres of street round the player that a house with this front may not hide."""
        return float(ASIDE + (OPEN - ASIDE) * smooth(0.2, 0.5, abs(front[0] * self.to[0] + front[1] * self.to[1])))

    def hides(self, kind, p, yaw, size=1.0):
        """How much a thing that goes as a whole stands in the lines of sight."""
        hx, hz, lo, hi = BOXES[kind]; a = math.radians(yaw); right = np.array([math.cos(a), -math.sin(a)]); on = np.array([math.sin(a), math.cos(a)]); o = self.focus[[0, 2]] - np.array([p[0], p[2]]); o = np.array([o @ right, o @ on]); d = np.array([self.to @ right, self.to @ on]); d[np.abs(d) < 1e-3] = 1e-3
        e = np.array([hx, hz]) * size + 0.55; u, v = (-e - o) / d, (e - o) / d; enter = max(np.minimum(u, v).max(), 0); leave = np.maximum(u, v).min(); slope = (self.cam[1] - self.focus[1]) / self.long; knee, crown = self.focus[1] - 0.5, self.focus[1] + 0.9
        return float(clip((leave - enter) * 2.5) * clip((leave - 0.8) * 3) * clip((p[1] + hi * size + 0.1 - knee - slope * enter) * 3) * clip((crown + slope * leave - p[1] - lo * size) * 3))

    def belongs(self, kind, p):
        """The front of the house to which a thing is fixed, or None."""
        if kind not in (0, HANGS, STAGE, *SINKS): return None
        _, f = self.homes.inside(p[0], p[2]); f = np.asarray(f, 'f8'); k = 1.3 if kind or p[1] > self.focus[1] + 1.5 else 0.4
        if not f.any(): return None
        d, f = self.homes.inside(p[0] - f[0] * k, p[2] - f[1] * k); return np.asarray(f, 'f8') if d > 0 else None

    def fate(self, kind, p, yaw=0.0, size=1.0, tree=False, hollow=True):
        """What happens to one thing: ('house', sunk, front), ('fades', share), ('sinks', share) or ('tube', wide)."""
        front = None if tree else self.belongs(kind, p); back = 5.0 if front is not None and self.homes.inside(p[0], p[2])[0] < 1.4 else 0.0
        if kind in SINKS: return 'sinks', max(self.hides(kind, p, yaw, size), self.sunk(p[0] - front[0] * back, p[2] - front[1] * back, front) if front is not None else 0)
        if kind == STAGE: return 'fades', max(self.hides(kind, p, yaw, size), self.sunk(p[0] - front[0] * back, p[2] - front[1] * back, front) if front is not None else 0)
        if front is not None: return 'house', self.sunk(p[0] - front[0] * back, p[2] - front[1] * back, front), front
        if kind == HANGS:
            v = self.focus - self.cam; t = float((np.asarray(p, 'f8') - self.cam) @ v / (v @ v)); miss = float(np.linalg.norm(np.asarray(p, 'f8') - self.cam - v * t))
            if t < 0.965 and miss < max(self.radius, 13 * t * float(smooth(0, 1, (0.92 - t) / 0.22))) + 0.4: return 'fades', 1.0
        if kind: return 'fades', self.hides(kind, p, yaw, size)
        return 'tube', tree or hollow

    def cut(self, fate, q):
        """Which points of one thing are taken away."""
        q = np.asarray(q, 'f8'); f, c, hip = self.focus, self.cam, self.at[1] + HIP; v = f - c; along = (q - c) @ v / (v @ v); away = np.linalg.norm(q - c - along[:, None] * v, axis=1); near = 0.45 + 0.55 * clip(along); y = q[:, 1]
        if fate[0] == 'fades': return np.full(len(q), fate[1] > 0.5)
        if fate[0] == 'sinks': return (y > hip + 12 * (1 - fate[1]) ** 2) & (fate[1] > 0.02)
        if fate[0] == 'house':
            sunk, front = fate[1], fate[2]; out = (y > hip + 30 * (1 - sunk) ** 2) & (sunk > 0.02); k = (c[1] - f[1] + 1) / np.maximum(c[1] - y, 0.05); g = c[[0, 2]] + (q[:, [0, 2]] - c[[0, 2]]) * k[:, None]
            open_ = (np.hypot(*(g - f[[0, 2]]).T) < self.wide(front) - 0.25) & (self.homes.inside(g[:, 0], g[:, 1])[0] < 0) & (along < 0.99); free = np.minimum((f[[0, 2]] - q[:, [0, 2]]) @ front, (c[[0, 2]] - q[:, [0, 2]]) @ front) > 0.1
            open_ |= (away < BODY * near - 0.06) & (along < 0.965) & ~free; open_ |= np.linalg.norm(q - c, axis=1) < self.lens - 0.25; return out | (open_ & (y > hip))
        r = self.radius * near
        if fate[1]: r = np.maximum(r, 13 * along * smooth(0, 1, (0.92 - along) / 0.22))
        return clip((r - away) / (r * 0.12)) * clip((0.965 - along) * 60) * clip((y - f[1] + 0.45) * 6) > 0.5


_kinds = {}
def kind_of(name, catalog, lnm):
    """The number that the vertices of a mesh carry, or that of its material."""
    if name not in _kinds:
        c = catalog[name]; mats = lnm.materials()['materials']; m = lnm.read(lnm.BASE / 'Art/Meshes' / c['file'])[1][0]; n = 0
        for p in m.parts:
            k = mats.get(p['material'], {}).get('cut', 0)
            if k > 0: n = k
            elif k < 0 and p['vertexCount']: n = max(n, int(m.c[p['vertexStart'], 3] * 255 / 16 + 0.01))
        _kinds[name] = n
    return _kinds[name]
