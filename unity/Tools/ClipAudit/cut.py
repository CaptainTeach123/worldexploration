"""
What the cutaway of the game takes out of the picture: the sums of Shaders/NightCut.hlsl and NightCutaway in Shaders/NightSurface.hlsl,
with the picture of the city that Game/Detail/TownWindows.cs paints. The numbers are read out of those files. Change them there, and
the sums on both sides. Used by cutaway.py, by draw.py and by tools/unity/detail/picture.py.
"""
import json, math, re
from pathlib import Path
import numpy as np

ROOT = Path(__file__).resolve().parents[3]; GAME = ROOT / 'unity/Assets/LongNight'
_cut, _windows, _camera, _houses = ((GAME / f).read_text(encoding='utf8') for f in ('Shaders/NightCut.hlsl', 'Game/Detail/TownWindows.cs', 'Game/World/Cutaway.cs', 'Game/Detail/SunkHouses.cs'))
_rows = lambda name: np.array([[float(v) for v in m.split(',')] for m in re.findall(r'float4\(([^)]*)\)', re.search(name + r'\b[^;]*;', _cut)[0])])
BOXES, SPANS, TREE = _rows('float4 NightBoxes'), _rows('float4 NightSpans'), _rows('float4 NightTree')[0]; HANGS, CHAIN, STAGE, LINE, SPAN = (int(re.search(n + r' (\d+)', _cut)[1]) for n in ('LN_HANGS', 'LN_CHAIN', 'LN_STAGE', 'LN_LINE', 'LN_SPAN'))
_one = lambda name, text: float(re.search(name + r' = ([\d.]+)f?', text)[1]); ROUND, ROUND_PLAY, JUT = (_one(r'\b' + n, _houses) for n in ('Round', 'RoundPlay', 'Jut')); HIP, OPEN, ASIDE, BODY, LOW, CITY, PIECES, PIECES_SIDE, STUB, LEAN, ENDS = (_one(n, _cut) for n in ('LN_HIP', 'LN_OPEN', 'LN_ASIDE', 'LN_BODY', 'LN_LOW', 'LN_CITY', 'LN_PIECE_MAIN', 'LN_PIECE_SIDE', 'LN_STUB', 'LN_LEAN', 'LN_ENDS')); BEHIND, PLAY, TURNED, TURNED_PLAY = (_one(r'\b' + n, _houses) for n in ('Behind', 'Play', 'Turned', 'TurnedPlay')); REACH, SEAM = _one('Reach', _windows), _one('Seam', _windows)
RADIUS, INDOORS, ROOM = _one('Radius', _camera), _one('RadiusInside', _camera), _one(r'\bLow', _camera); SINKS = tuple(int(re.search(n + r' (\d+)', _cut)[1]) for n in ('LN_ARCH', 'LN_PIER', 'LN_STAIR')); TREES = ('bark', 'leaf_oak', 'leaf_bough', 'leaf_pine', 'leaf_beard', 'leaf_twig')
assert len(BOXES) == 16 and len(SPANS) == 11
clip = lambda v: np.clip(v, 0, 1)
def smooth(a, b, v): t = clip((np.asarray(v, 'f8') - a) / (b - a)); return t * t * (3 - 2 * t)


class Homes:
    """The picture of the city: metres inside of the nearest house, and which one that is."""
    N = 256
    def __init__(self, homes=None):
        homes = homes or json.loads((GAME / 'World/detail.json').read_text())['homes']; n = self.N; X, Z = np.meshgrid(np.arange(n) + 0.5 - n / 2, np.arange(n) + 0.5 - n / 2); self.deep = np.full((n, n), -REACH); self.number = np.full((n, n), -1); self.list = [(h['position'][0], h['position'][2], round(math.sin(math.radians(h['yaw'])), 6), round(math.cos(math.radians(h['yaw'])), 6), h['size'][1] / 2, h['size'][0] / 2) for h in homes]
        for k, h in enumerate(homes):
            a = math.radians(h['yaw']); s, c = math.sin(a), math.cos(a); x, z = X - h['position'][0], Z - h['position'][2]; d = np.minimum(h['size'][0] / 2 + SEAM - np.abs(x * c - z * s), h['size'][1] / 2 - np.abs(x * s + z * c)); m = d > self.deep; self.deep[m] = d[m]; self.number[m] = k
        self.byte = np.round((np.clip(self.deep / (2 * REACH), -0.5, 0.5) + 0.5) * 255)

    def inside(self, x, z):
        """As the card reads it: between four texels, and the number of the house from the nearest."""
        x, z = np.broadcast_arrays(np.asarray(x, 'f8'), np.asarray(z, 'f8')); n = self.N; u, v = x + n / 2, z + n / 2; ok = (u >= 0) & (u < n) & (v >= 0) & (v < n); i, j = np.clip(u.astype(int), 0, n - 1), np.clip(v.astype(int), 0, n - 1)
        a, b = np.clip(u - 0.5, 0, n - 1.001), np.clip(v - 0.5, 0, n - 1.001); p, q = a.astype(int), b.astype(int); a, b = a - p, b - q; t = self.byte; d = ((t[q, p] * (1 - a) + t[q, p + 1] * a) * (1 - b) + (t[q + 1, p] * (1 - a) + t[q + 1, p + 1] * a) * b) / 255 * 2 * REACH - REACH
        return np.where(ok, d, -REACH), np.where(ok, self.number[j, i], -1)


_homes = None
def city():
    global _homes
    if _homes is None: _homes = Homes()
    return _homes


EAVES = _one('float Eaves', (GAME / 'Editor/World/LibraryStep.cs').read_text(encoding='utf-8-sig'))


class Room:
    """The room of a shop as Editor/World/LibraryStep.cs measures it: its floor, and the shell of all that is cut together with it."""
    def __init__(self, s):
        a = math.radians(s['yaw']); self.key, self.floor, self.sin, self.cos = s['key'], s['position'][1], math.sin(a), math.cos(a); x0, x1, z0, z1 = s['room']; back, front = -s['size'][1] / 2 - EAVES, s['size'][1] / 2 + 2.3; low, high = (e * (s['size'][0] / 2 + (EAVES if f else 0.02)) for e, f in zip((-1, 1), s['free']))
        self.at, self.middle, self.half, self.top, self.shell = np.array([s['position'][0], s['position'][2]]), np.array([(x0 + x1) / 2, (z0 + z1) / 2]), np.array([(x1 - x0) / 2, (z1 - z0) / 2]), s['height'], ((low + high) / 2, (back + front) / 2, (high - low) / 2, (front - back) / 2)

    def into(self, x, z): x, z = np.asarray(x, 'f8') - self.at[0], np.asarray(z, 'f8') - self.at[1]; return np.stack([x * self.cos - z * self.sin, x * self.sin + z * self.cos], -1)
    def out(self, x, z): return float(self.at[0] + x * self.cos + z * self.sin), float(self.at[1] - x * self.sin + z * self.cos)
    def holds(self, x, z): q = self.into(x, z) - self.middle; return bool(abs(q[0]) <= self.half[0] and -self.half[1] <= q[1] <= self.half[1] + 0.3)


def rooms(): return [Room(s) for s in json.loads((GAME / 'World/shops.json').read_text())['shops'] if not s.get('isOpen')]


class View:
    """One look of the camera at a player whose feet stand at `at`."""
    def __init__(self, at, cam, homes=None, inside=False, was=None, room=None):
        self.room = room; inside = inside or room is not None; self.was = was; self.at, self.cam = np.array(at, 'f8'), np.array(cam, 'f8'); self.focus = self.at + [0, 1, 0]; d = (self.cam - self.focus)[[0, 2]]; self.long = max(np.hypot(*d), 0.01); self.to = d / self.long; self.homes = homes or city(); self.radius = INDOORS if inside else RADIUS; self.lens = 6 * float(smooth(-1.2, -0.4, self.homes.inside(self.cam[0], self.cam[2])[0]))

    def sunk(self, number):
        """1 when the house has made way, 0 when it stands. `was` of the view is what all did before, for the play of SunkHouses.cs."""
        mx, mz, fx, fz, half, _ = self.homes.list[number]; way = 0 if self.was is None else -1 if self.was else 1
        if self.room is not None and self.hides_room(number, way): return 1.0
        faces = fx * self.to[0] + fz * self.to[1]; before = (self.focus[0] - mx) * fx + (self.focus[2] - mz) * fz - half + BEHIND; turned = TURNED + way * TURNED_PLAY
        if (mx - self.focus[0]) * self.to[0] + (mz - self.focus[2]) * self.to[1] + self.long * 1.6 + 4 < 1 + way: return 0.0
        return float((-faces > turned and before > way * PLAY) or (faces > turned and before < -way * PLAY))

    def hides_room(self, number, way):
        """Whether another house reaches into what lies between the camera and the room of a shop: no line at all runs between the two."""
        mx, mz, fx, fz, half, wide = self.homes.list[number]; m, r = np.array([mx, mz]), self.room
        if (np.abs(r.into(mx, mz) - r.shell[:2]) < r.shell[2:]).all(): return False
        c = self.cam[[0, 2]]; look = np.array([r.out(r.middle[0] + i * (r.half[0] + ROUND), r.middle[1] + j * (r.half[1] + ROUND)) for i in (-1, 1) for j in (-1, 1)] + [c]); d = c - look[:4]; d = d[:, ::-1] * [1, -1] / np.linalg.norm(d, axis=1)[:, None]
        axes = np.vstack([d, [[r.cos, -r.sin], [r.sin, r.cos], [fx, fz], [fz, -fx]]]); v = (look - m) @ axes.T; reach = np.abs(axes @ [fx, fz]) * (half + JUT) + np.abs(axes @ [fz, -fx]) * wide
        return bool(np.maximum(v.min(0) - reach, -reach - v.max(0)).max() < -way * ROUND_PLAY)

    def wide(self, front):
        """Metres of street round the player that a house with this front may not hide."""
        return float(ASIDE + (OPEN - ASIDE) * smooth(0.2, 0.5, abs(front[0] * self.to[0] + front[1] * self.to[1])))

    def axes(self, p, yaw):
        """The player seen from a thing, and the way to the camera, in its own axes."""
        a = math.radians(yaw); right, on = np.array([math.cos(a), -math.sin(a)]), np.array([math.sin(a), math.cos(a)]); o = self.focus[[0, 2]] - np.array([p[0], p[2]]); return np.array([o @ right, o @ on]), np.array([self.to @ right, self.to @ on]), (self.cam[1] - self.focus[1]) / self.long, self.focus[1] - p[1]

    def before_room(self, box, p, yaw):
        """Whether a thing stands between the camera and the room of a shop: NightBeforeRoom."""
        r = self.room
        if r is None or (np.abs(r.into(p[0], p[2]) - r.shell[:2]) < r.shell[2:]).all(): return False
        roof, eye = r.floor + r.top, self.cam[1]; share = np.clip([(p[1] + box[2] - roof) / max(eye - roof, 1), (p[1] + box[3] - r.floor - ROOM) / max(eye - r.floor, 1)], 0, 1)
        if share[0] >= share[1]: return False
        a = math.radians(yaw); right, on = np.array([math.cos(a), -math.sin(a)]), np.array([math.sin(a), math.cos(a)]); x, z = np.array([r.cos, -r.sin]), np.array([r.sin, r.cos]); o = np.array([p[0], p[2]]); m = np.array(r.out(*r.middle)) - o; way = self.cam[[0, 2]] - o - m; gap = -99.0
        edges = [way - x * r.half[0] * i - z * r.half[1] * j for i in (-1, 1) for j in (-1, 1)]
        for axis in [x, z, right, on] + [np.array([e[1], -e[0]]) / np.hypot(*e) for e in edges]:
            reach = abs(axis @ right) * box[0] + abs(axis @ on) * box[1]; at = m @ axis + (way @ axis) * share; w = (abs(x @ axis) * r.half[0] + abs(z @ axis) * r.half[1]) * (1 - share); gap = max(gap, max((at - w).min(), -(at + w).max()) - reach)
        return bool(gap <= -0.2)

    def hides(self, kind, p, yaw, size=1.0, box=None):
        """Whether a thing that goes as a whole stands in the lines of sight."""
        hx, hz, lo, hi = BOXES[kind] if box is None else box
        if self.before_room(np.array([hx, hz, lo, hi]) * size, p, yaw): return 1.0
        o, d, slope, tall = self.axes(p, yaw); d = np.where(np.abs(d) < 1e-3, 1e-3, d); e = np.array([hx, hz]) * size + 0.4; u, v = (-e - o) / d, (e - o) / d; enter = max(np.minimum(u, v).max(), 0); leave = np.maximum(u, v).min()
        return float(leave >= enter + 0.2 and leave >= 1 and hi * size >= tall - 0.5 + slope * enter and tall + 0.9 + slope * leave >= lo * size)

    def gap(self, which, p, yaw):
        """The part of a bridge that gives way, from and to along its length."""
        H, deep, under, top = SPANS[which]; o, d, slope, tall = self.axes(p, yaw); slope = max(slope, 0.05); dx, dy = (v if abs(v) >= 1e-3 else 1e-3 for v in d); wide, pad, knee, crown = deep + 0.12, 0.26 / max(abs(d[1]), 0.3), tall - 0.5, tall + 0.8; q = sorted(((-wide - o[1]) / dy, (wide - o[1]) / dy)); q[0] = max(q[0], 0.1)
        a, b = max(q[0], (under - crown) / slope), min(q[1], (top - knee) / slope); lo, hi = 99.0, -99.0
        if a < b: x = o[0] + d[0] * a, o[0] + d[0] * b; lo, hi = min(x) - pad, max(x) + pad
        for s in (-1, 1):
            f = sorted(((s * (H - 0.24) - 0.42 - o[0]) / dx, (s * (H - 0.24) + 0.42 - o[0]) / dx))
            if max(q[0], f[0]) < min(q[1], f[1], (under - knee) / slope): lo, hi = min(lo, s * (H - 0.05)), max(hi, s * (H - 0.05))
        if lo < hi and under > 3.5: lo, hi = -H if lo + H < STUB else lo, H if H - hi < STUB else hi
        return lo, hi

    def hole(self, which, p, yaw):
        """The same, to the ends of the pieces that go."""
        H = SPANS[which][0]
        if self.before_room(SPANS[which], p, yaw): return -99.0, 99.0
        n = int(PIECES if H > 5 else PIECES_SIDE); lo, hi = self.gap(which, p, yaw); e = (np.arange(n + 1) / n * 2 - 1) * H; k = np.flatnonzero((e[1:] >= lo) & (e[:-1] <= hi)); return (e[k[0]] - (k[0] == 0), e[k[-1] + 1] + (k[-1] == n - 1)) if len(k) else (99.0, -99.0)

    def belongs(self, kind, p):
        """The number of the house to which a thing is fixed, or None."""
        if kind not in (0, HANGS, STAGE, *SINKS): return None
        k = int(self.homes.inside(p[0], p[2])[1])
        if k < 0: return None
        f = self.homes.list[k][2:4]; w = 1.3 if kind or p[1] > self.focus[1] + 1.5 else 0.4; d, k = self.homes.inside(p[0] - f[0] * w, p[2] - f[1] * w); return int(k) if d > 0 and k >= 0 else None

    def fate(self, kind, p, yaw=0.0, size=1.0, tree=False, hollow=True, which=0):
        """What happens to one thing: ('house', sunk, front, whether it is that of the shop that he is in), ('fades', share), ('sinks', share), ('gap', from, to, place, yaw), ('tube', wide), or ('gone',) for the sign of the shop that he is in."""
        ours = self.room is None or bool((np.abs(self.room.into(p[0], p[2]) - self.room.shell[:2]) < self.room.shell[2:]).all())
        if self.room is not None and kind == HANGS and ours and self.opens(np.array([p], 'f8'))[0]: return 'gone',
        home = None if tree else self.belongs(kind, p); sunk = self.sunk(home) if home is not None else 0.0
        if tree and max(abs(p[0]), abs(p[2])) < CITY: return 'fades', self.hides(0, p, yaw, size, TREE)
        if kind in SINKS: return 'sinks', max(self.hides(kind, p, yaw, size), sunk)
        if kind == STAGE: return 'fades', max(self.hides(kind, p, yaw, size), sunk)
        if kind == SPAN: return ('gap', *self.hole(which, p, yaw), p, yaw)
        if home is not None: return 'house', sunk, np.array(self.homes.list[home][2:4]), ours
        if kind == HANGS:
            v = self.focus - self.cam; t = float((np.asarray(p, 'f8') - self.cam) @ v / (v @ v)); miss = float(np.linalg.norm(np.asarray(p, 'f8') - self.cam - v * t))
            if t < 0.965 and miss < max(self.radius, 13 * t * float(smooth(0, 1, (0.92 - t) / 0.22))) + 0.4: return 'fades', 1.0
        if kind in (CHAIN, LINE):
            # What hangs between two houses goes when both have sunk.
            a = math.radians(yaw); ends = [int(self.homes.inside(p[0] + math.cos(a) * e, p[2] - math.sin(a) * e)[1]) for e in (-ENDS, ENDS)]; return 'fades', max(self.hides(kind, p, yaw, size), min(self.sunk(k) if k >= 0 else 0.0 for k in ends))
        if kind: return 'fades', self.hides(kind, p, yaw, size)
        return 'tube', tree or hollow

    def opens(self, q):
        """NightShopOpens: what goes from places in the house of a shop. All above the ceiling, and above a metre what stands in the walls towards the camera or leans on them."""
        r = self.room; from_ = r.into(q[:, 0], q[:, 2]) - r.middle; way = np.array([self.to[0] * r.cos - self.to[1] * r.sin, self.to[0] * r.sin + self.to[1] * r.cos]); near = ((np.abs(from_) - r.half > -LEAN) & (way * np.sign(from_) > 0.3)).any(1); return (q[:, 1] > r.floor + r.top) | (near & (q[:, 1] > r.floor + ROOM))

    def cut(self, fate, q):
        """Which points of one thing are taken away."""
        if fate[0] == 'gone': return np.ones(len(q), bool)
        out = self.outside(fate, q)
        if self.room is None: return out
        # NightShopCut. The furniture stays, and so do the eaves of a neighbour that reach over the shop.
        if fate[0] == 'house' and not fate[3]: return out
        r = self.room; q = np.asarray(q, 'f8'); own = (np.abs(r.into(q[:, 0], q[:, 2]) - r.shell[:2]) < r.shell[2:]).all(1); return np.where(own, self.opens(q), out)

    def outside(self, fate, q):
        """The same without a room."""
        q = np.asarray(q, 'f8'); f, c, hip = self.focus, self.cam, self.at[1] + HIP; v = f - c; along = (q - c) @ v / (v @ v); away = np.linalg.norm(q - c - along[:, None] * v, axis=1); near = 0.45 + 0.55 * clip(along); y = q[:, 1]
        if fate[0] == 'fades': return np.full(len(q), fate[1] > 0.5)
        if fate[0] == 'gap': a = math.radians(fate[4]); x = (q[:, 0] - fate[3][0]) * math.cos(a) - (q[:, 2] - fate[3][2]) * math.sin(a); return (x > fate[1]) & (x < fate[2])
        if fate[0] == 'sinks': return (y > hip + 12 * (1 - fate[1]) ** 2) & (fate[1] > 0.02)
        if fate[0] == 'house':
            sunk, front = fate[1], fate[2]; out = (y > hip - LOW * (self.homes.inside(q[:, 0], q[:, 2])[0] > 0.55)) & (sunk > 0.5); k = (c[1] - f[1] + 1) / np.maximum(c[1] - y, 0.05); g = c[[0, 2]] + (q[:, [0, 2]] - c[[0, 2]]) * k[:, None]
            open_ = (np.hypot(*(g - f[[0, 2]]).T) < self.wide(front) - 0.25) & (self.homes.inside(g[:, 0], g[:, 1])[0] < 0) & (along < 0.99); free = np.minimum((f[[0, 2]] - q[:, [0, 2]]) @ front, (c[[0, 2]] - q[:, [0, 2]]) @ front) > 0.1
            open_ |= (away < BODY * near - 0.06) & (along < 0.965) & ~free; open_ &= self.room is None; open_ |= np.linalg.norm(q - c, axis=1) < self.lens - 0.25; return out | (open_ & (y > hip))
        r = self.radius * near
        if fate[1]: r = np.maximum(r, 13 * along * smooth(0, 1, (0.92 - along) / 0.22))
        return clip((r - away) / (r * 0.12)) * clip((0.965 - along) * 60) * clip((y - f[1] + 0.45) * 6) > 0.5


_kinds = {}
def which(kind, name):
    """Which of the bridges this is. tools/unity/meshes.ts numbers them as streets/kit.ts does."""
    return 0 if kind != SPAN else 10 if name.startswith('gateway') else int(name.rsplit('_', 1)[1])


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
