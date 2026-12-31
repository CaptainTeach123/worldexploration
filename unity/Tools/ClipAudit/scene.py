"""
Reads the exported world as it will be drawn: every mesh at full detail, every placement, tree and plant, the terrain
and the solids that the rules use. All in Unity space. Nothing here comes from the code that places things.
"""
import json, math, sys, zlib
from pathlib import Path
import numpy as np
from embreex import rtcore_scene as rtcs
from embreex.mesh_construction import TriangleMesh

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / 'tools/unity'))
import lnm

ART, WORLD = lnm.BASE / 'Art', lnm.BASE / 'World'
load = lambda name: json.loads((WORLD / name).read_text())
MATERIALS = lnm.materials()['materials']
CATALOG = {c['name']: c for c in lnm.catalog()}
# Light, dust and flames have no body, and neither has the lid that the cutaway lays over houses. Leaves are measured apart from what is hard.
AIR = {n for n, d in MATERIALS.items() if d['kind'] in ('beam', 'unlit')} | {'film', 'flame', 'lid', 'lidstone'}
LEAF = {n for n, d in MATERIALS.items() if d['kind'] == 'foliage'}
SHEET = {n for n, d in MATERIALS.items() if d.get('doubleSided')}


class Caster:
    """Nearest hit of many rays against one set of triangles."""
    def __init__(self, tris):
        self.tris = np.ascontiguousarray(tris, 'f4'); self.scene = None
        if len(tris): self.scene = rtcs.EmbreeScene(); TriangleMesh(self.scene, self.tris)
        n = np.cross(tris[:, 1] - tris[:, 0], tris[:, 2] - tris[:, 0]) if len(tris) else np.zeros((0, 3))
        self.n = n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-20)

    def hit(self, o, d, far=1e4):
        """Triangle (or -1) and distance."""
        o = np.ascontiguousarray(o, 'f4'); d = np.ascontiguousarray(np.broadcast_to(d, o.shape), 'f4')
        if self.scene is None or not len(o): return np.full(len(o), -1), np.full(len(o), np.inf)
        r = self.scene.run(o, d, dists=np.full(len(o), far, 'f4'), output=1); prim = r['primID'].astype('i8'); return prim, np.where(prim >= 0, r['tfar'], np.inf)


class Mesh:
    """One prototype. `hard` is everything with a body, `solid` leaves out sheets such as cloth, which have no inside."""
    def __init__(self, name):
        c = CATALOG[name]; self.name = name; self.head, lods = lnm.read(ART / 'Meshes' / c['file']); m = lods[0]
        self.tri = m.p[m.i]; self.mat = np.empty(len(m.i), object)
        for p in m.parts: self.mat[p['indexStart'] // 3:(p['indexStart'] + p['indexCount']) // 3] = p['material']
        n = np.cross(self.tri[:, 1] - self.tri[:, 0], self.tri[:, 2] - self.tri[:, 0]); self.area = np.linalg.norm(n, axis=1) / 2
        # Unity winds triangles clockwise seen from the front, in a left-handed space: the cross product points outwards.
        self.n = n / np.maximum(2 * self.area, 1e-20)[:, None]; shade = m.n[m.i].mean(1); self.agree = float((self.area * np.sign((shade * self.n).sum(1))).sum() / max(self.area.sum(), 1e-9))
        u = np.unique(self.mat); has = lambda s: np.isin(self.mat, list(s))
        self.air, self.leaf, self.sheet = has(AIR), has(LEAF), has(SHEET); self.hard = ~self.air & ~self.leaf; self.lo, self.hi = self.tri.reshape(-1, 3).min(0), self.tri.reshape(-1, 3).max(0)
        self._solid = self._all = None

    @property
    def solid(self):
        if self._solid is None: self._solid = Caster(self.tri[self.hard & ~self.sheet])
        return self._solid

    @property
    def body(self):
        if self._all is None: self._all = Caster(self.tri[self.hard])
        return self._all

    def points(self, step=0.06, lo=None, hi=None, which=None):
        """Points spread evenly over the hard surface, all of it or what lies in a box, with triangle and the area that each stands for."""
        k = self.hard if which is None else which
        if lo is not None: k = k & (self.tri.min(1) <= hi).all(1) & (self.tri.max(1) >= lo).all(1)
        k = np.flatnonzero(k); p, i, a = spread(self.tri[k], self.area[k], step)
        if lo is not None: m = ((p >= lo) & (p <= hi)).all(1); p, i, a = p[m], i[m], a[m]
        return p, k[i], a


def spread(tri, area, step, seed=1):
    """At least one point on each triangle, else one for each step x step, on a low-discrepancy pattern."""
    n = np.maximum(1, np.ceil(area / step ** 2)).astype('i8'); i = np.repeat(np.arange(len(tri)), n); k = np.arange(len(i)) - np.repeat(np.cumsum(n) - n, n)
    u = (0.5 + (k + 1) * 0.7548776662466927) % 1; v = (0.5 + (k + 1) * 0.5698402909980532) % 1; one = n[i] == 1; u[one] = v[one] = 1 / 3; f = u + v > 1; u[f], v[f] = 1 - u[f], 1 - v[f]
    t = tri[i]; return t[:, 0] + (t[:, 1] - t[:, 0]) * u[:, None] + (t[:, 2] - t[:, 0]) * v[:, None], i, area[i] / n[i]


_meshes = {}
def mesh(name):
    if name not in _meshes: _meshes[name] = Mesh(name)
    return _meshes[name]


class Item:
    """Something placed. Local to world: scale, turn about +Y, move."""
    def __init__(self, index, name, kind, p, yaw, scale, tall=None, shape=None, group='placement', id='', lean=None):
        self.index, self.name, self.kind, self.p, self.yaw, self.shape, self.group, self.id = index, name, kind, np.array(p, 'f8'), yaw, shape or {}, group, id
        self.k = np.array([scale, tall or scale, scale]); a = math.radians(yaw); s, c = math.sin(a), math.cos(a); self.r = np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])
        if lean:
            # From straight up to the normal of the ground, as Quaternion.FromToRotation does it.
            n = np.array([lean[0], 1, lean[1]]); n /= np.linalg.norm(n); v = np.array([n[2], 0, -n[0]]); x = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); self.r = (np.eye(3) + x + x @ x / (1 + n[1])) @ self.r
        b = CATALOG[name]; size, mid = np.array(b['size']), np.array(b['centre']); q = np.array([[x, y, z] for x in (-.5, .5) for y in (-.5, .5) for z in (-.5, .5)]) * size + mid; q = self.out(q); self.lo, self.hi = q.min(0), q.max(0)
        # The lid over sunken houses spans the whole city, and only the eye ever meets it.
        if kind == 'lid': self.lo = self.hi = self.p + [0, 1e4, 0]

    @property
    def mesh(self): return mesh(self.name)
    def out(self, q): return (q * self.k) @ self.r.T + self.p
    def into(self, q): return ((q - self.p) @ self.r) / self.k
    def turn_out(self, v): return v @ self.r.T
    def turn_in(self, v): return v @ self.r
    def __repr__(self): return f'{self.name} at {self.p[0]:.1f}, {self.p[2]:.1f}'

    def points(self, step=0.06, lo=None, hi=None, which=None):
        """The same in the world: points, normals, triangles, areas."""
        if lo is not None: q = self.into(np.array([[x, y, z] for x in (lo[0], hi[0]) for y in (lo[1], hi[1]) for z in (lo[2], hi[2])])); l, h = q.min(0), q.max(0)
        p, i, a = self.mesh.points(step / self.k[0], *((l, h) if lo is not None else ()), which=which); p = self.out(p)
        if lo is not None: m = ((p >= lo) & (p <= hi)).all(1); p, i, a = p[m], i[m], a[m]
        n = self.turn_out(self.mesh.n[i] / self.k); return p, n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12), i, a * self.k[0] ** 2

    def cast(self, o, d, far=1e4, which='body'):
        """Nearest hit in metres of the world, with the normal of the surface."""
        c = getattr(self.mesh, which); ld = self.turn_in(np.broadcast_to(d, np.shape(o))) / self.k; f = np.linalg.norm(ld, axis=1, keepdims=True); prim, t = c.hit(self.into(np.asarray(o)), ld / f, far * float(f.max()) if len(f) else far); t = t / f[:, 0]; n = np.zeros((len(o), 3)); ok = prim >= 0
        if ok.any(): q = self.turn_out(c.n[prim[ok]] / self.k); n[ok] = q / np.linalg.norm(q, axis=1, keepdims=True)
        t[t > far] = np.inf; return t, n


class Terrain:
    def __init__(self):
        t = load('world.json')['terrain']; self.t = t; self.cache, self.pictures = {}, {}; self.o = np.array(t['origin']); self.S = t['tile']

    def tile(self, a, b):
        if (a, b) not in self.cache: self.cache[a, b] = np.frombuffer((WORLD / f'Terrain/height_{a}_{b:02}.bytes').read_bytes(), '<u2').reshape(self.S + 1, self.S + 1) / 65535 * self.t['heightSpan'] + self.t['heightBase']
        return self.cache[a, b]

    def height(self, x, z):
        """Unity splits each square of the height map along the diagonal from low x, high z to high x, low z."""
        x, z = np.broadcast_arrays(np.asarray(x, 'f8'), np.asarray(z, 'f8')); u, v = x - self.o[0], z - self.o[1]; tx, tz = np.clip(u // self.S, 0, self.t['columns'] - 1).astype(int), np.clip(v // self.S, 0, self.t['rows'] - 1).astype(int); out = np.zeros(x.shape)
        for k in set(zip(tx.ravel().tolist(), tz.ravel().tolist())):
            m = (tx == k[0]) & (tz == k[1]); a, b = u[m] - k[0] * self.S, v[m] - k[1] * self.S; i, j = np.clip(a.astype(int), 0, self.S - 1), np.clip(b.astype(int), 0, self.S - 1); a, b = a - i, b - j; h = self.tile(*k)
            h00, h10, h01, h11 = h[j, i], h[j, i + 1], h[j + 1, i], h[j + 1, i + 1]; out[m] = np.where(a + b <= 1, h00 + (h10 - h00) * a + (h01 - h00) * b, h11 + (h01 - h11) * (1 - a) + (h10 - h11) * (1 - b))
        return out

    def paint(self, x, z):
        """Track, litter, paving, sky: 0 to 1."""
        from PIL import Image
        x, z = np.asarray(x), np.asarray(z); u, v = x - self.o[0], z - self.o[1]; tx, tz = (u // self.S).astype(int), (v // self.S).astype(int); out = np.zeros(x.shape + (4,))
        for k in set(zip(tx.ravel().tolist(), tz.ravel().tolist())):
            if k not in self.pictures: self.pictures[k] = np.asarray(Image.open(WORLD / f'Terrain/ground_{k[0]}_{k[1]:02}.png'))
            m = (tx == k[0]) & (tz == k[1]); out[m] = self.pictures[k][self.S - 1 - (v[m] - k[1] * self.S).astype(int), (u[m] - k[0] * self.S).astype(int)] / 255
        return out


class Scene:
    def __init__(self):
        self.w = load('world.json'); self.ground = Terrain(); self.items = [Item(i, p['mesh'], p['kind'], p['position'], p['yaw'], p['scale'], shape=p.get('shape'), id=p['id'], lean=p.get('lean')) for i, p in enumerate(load('placements.json')['placements'])]
        I = load('instances.json'); self.tree_names = I['trees']['meshes']; self.trees = np.fromfile(WORLD / 'trees.bytes', dtype=[('p', '<f4', 3), ('yaw', '<f4'), ('s', '<f4'), ('h', '<f4'), ('mesh', '<u2'), ('tint', '<u2')]); self.plant_names = I['undergrowth']['meshes']
        c = load('colliders.json'); self.tree_solids, self.gate = c['trees'], c['gate']; self.solids = [self.solid(s) for s in c['colliders']]; self.road = np.array(self.w['road']['points'])
        fine = []; [fine.append(a + (b - a) * t) for a, b in zip(self.road[:-1], self.road[1:]) for t in np.arange(0, 1, 1 / 16)]; self.way = np.array(fine)

    @staticmethod
    def solid(s):
        """(placement, box?, x, z, half x or radius, half z, sin, cos, bottom, top)"""
        h = (s['size'][1] if s['type'] == 'box' else s['height']) / 2; a = math.radians(s.get('yaw', 0)); r = s.get('radius', 0); x, y, z = s['centre']
        return (s.get('placement', -1), s['type'] == 'box', x, z, s['size'][0] / 2 if s['type'] == 'box' else r, s['size'][2] / 2 if s['type'] == 'box' else r, math.sin(a), math.cos(a), y - h, y + h)

    def tree(self, i):
        t = self.trees[i]; n = self.tree_names[t['mesh']]; return Item(int(i), n, n.rsplit('_', 1)[0], t['p'], float(t['yaw']), float(t['s']), float(t['h']), group='tree')

    def tree_solid(self, i):
        t = self.trees[i]; s = self.tree_solids.get(self.tree_names[t['mesh']].rsplit('_', 1)[0])
        if not s: return None
        k = float(t['h']) if s['heightScales'] else 1; y = float(t['p'][1]) + s['centreY'] * k; h = s['height'] * k / 2; r = s['radius'] * float(t['s']); return (-1, False, float(t['p'][0]), float(t['p'][2]), r, r, 0., 1., y - h, y + h)

    def trees_near(self, x, z, r): return np.flatnonzero(np.hypot(self.trees['p'][:, 0] - x, self.trees['p'][:, 2] - z) < r)

    def plants(self, tile):
        t = self.w['terrain']; S = t['tile']; d = zlib.decompress((WORLD / f'Undergrowth/plants_{tile}.bytes').read_bytes(), -15); n = len(d) // 14; u = np.frombuffer(d[:10 * n], '<u2').reshape(5, n).astype('f8'); kx, kz = (int(v) for v in tile.split('_'))
        return dict(p=np.column_stack([t['origin'][0] + (kx + u[0] / 65535) * S, u[1] / 65535 * t['heightSpan'] + t['heightBase'], t['origin'][1] + (kz + u[2] / 65535) * S]), yaw=u[3] / 65535 * 360, s=u[4] / 1000, slope=np.frombuffer(d[10 * n:12 * n], 'i1').reshape(2, n).T / 100, mesh=np.frombuffer(d[12 * n:13 * n], 'u1'))

    def road_distance(self, x, z):
        from scipy.spatial import cKDTree
        if not hasattr(self, '_way'): self._way = cKDTree(self.way[:, [0, 2]])
        return self._way.query(np.column_stack([np.ravel(x), np.ravel(z)]))[0]


# Directions for asking whether a point lies inside something: no two alike and none along a wall. They all rise, because
# buildings stand on the ground without a floor of their own.
_y = np.array([0.06, 0.11, 0.17, 0.24, 0.32, 0.41, 0.52, 0.66, 0.85]); _a = np.arange(9) * 2.399963 + 0.37; DIRS = np.column_stack([np.cos(_a) * np.sqrt(1 - _y ** 2), _y, np.sin(_a) * np.sqrt(1 - _y ** 2)])
AXES = np.array([[1, 0, 0], [-1, 0, 0], [0, 0, 1], [0, 0, -1], [0, 1, 0], [0, -1, 0.]])


def leave(item, q, d, reach, most=40):
    """Follows rays out of an item. Returns how often each goes out more than in, and where it first comes to be outside."""
    n = len(q); net, out, at, left = np.zeros(n, int), np.full(n, np.inf), np.zeros(n), np.arange(n)
    for _ in range(most):
        t, nn = item.cast(q[left] + d * at[left, None], d, reach, 'solid'); hit = np.isfinite(t); left, t, back = left[hit], t[hit], (nn[hit] @ d) > 0
        if not len(left): break
        at[left] += t + 2e-4; net[left] += np.where(back, 1, -1); f = left[back & (net[left] == 1) & np.isinf(out[left])]; out[f] = at[f]
    return net, out


def inside(item, q, need=0.75, reach=80):
    """
    How deep each point lies inside the solid parts of an item, 0 when outside. A point is inside when most rays out of it
    leave the material more often than they enter it. That holds for the many overlapping blocks that a building is made
    of, and the air inside a church does not count. The depth is the shortest way out along the axes of the item.
    """
    q = np.asarray(q); n = len(q); depth = np.zeros(n)
    if not n: return depth
    no, left, most = np.zeros(n, int), np.arange(n), (1 - need) * len(DIRS)
    for d in DIRS:
        net, _ = leave(item, q[left], d, reach); no[left] += net < 1; left = left[no[left] <= most]
        if not len(left): return depth
    near = np.full(len(left), np.inf)
    for d in AXES: near = np.minimum(near, leave(item, q[left], item.turn_out(d), reach)[1])
    depth[left] = np.where(np.isfinite(near), near, 0.5); return depth


def overlap(a, b, pad=0.0): return bool((a.lo - pad < b.hi).all() and (b.lo - pad < a.hi).all())
CAM = math.radians(42)
def eye(at, turn, d=16.0):
    """The camera of the game: it looks at a point one metre above the feet."""
    return np.array([at[0] + math.sin(turn) * d * math.cos(CAM), at[1] + 1 + d * math.sin(CAM), at[2] + math.cos(turn) * d * math.cos(CAM)])


class Region:
    """Everything hard within reach of a place in one set of triangles, with whom each belongs to. The ground is owner -1."""
    def __init__(self, s, x, z, r, trees=True, ground=True):
        self.o = np.array([x, 0, z], 'f8'); near = lambda i: i.lo[0] < x + r and i.hi[0] > x - r and i.lo[2] < z + r and i.hi[2] > z - r
        self.items = [i for i in s.items if near(i)] + ([s.tree(i) for i in s.trees_near(x, z, r + 8)] if trees else []); T, W = [], []
        for k, i in enumerate(self.items):
            m = i.mesh; w = m.tri[m.hard]; q = i.out(w.reshape(-1, 3)).reshape(-1, 3, 3) - self.o
            if i.kind in ('house', 'wall', 'church') or len(q) > 20000: q = q[(q[:, :, 0].min(1) < r) & (q[:, :, 0].max(1) > -r) & (q[:, :, 2].min(1) < r) & (q[:, :, 2].max(1) > -r)]
            T.append(q); W.append(np.full(len(q), k))
        if ground:
            a = np.arange(math.floor(x - r), math.ceil(x + r) + 1.); b = np.arange(math.floor(z - r), math.ceil(z + r) + 1.); X, Z = np.meshgrid(a, b); Y = s.ground.height(X, Z); P = np.stack([X, Y, Z], 2) - self.o
            p, q, u, v = P[:-1, :-1].reshape(-1, 3), P[:-1, 1:].reshape(-1, 3), P[1:, :-1].reshape(-1, 3), P[1:, 1:].reshape(-1, 3); g = np.concatenate([np.stack([p, u, q], 1), np.stack([q, u, v], 1)]); T.append(g); W.append(np.full(len(g), -1))
        self.tri = np.concatenate(T); self.who = np.concatenate(W); self.caster = Caster(self.tri)

    def cast(self, o, d, far=1e4):
        """Nearest hit: distance, owner (-2 for none), normal."""
        i, t = self.caster.hit(np.asarray(o) - self.o, d, far); m = i >= 0; w = np.where(m, self.who[i], -2); return t, w, np.where(m[:, None], self.caster.n[i], 0)

    def through(self, o, d, far, skip, most=30):
        """Nearest hit that `skip` does not wave through. skip(index of ray, owner, normal, point) -> bool array."""
        o = np.array(o, 'f8'); d = np.array(np.broadcast_to(d, o.shape), 'f8'); far = np.broadcast_to(np.asarray(far, 'f8'), (len(o),)); at = np.zeros(len(o)); T, W, N, left = np.full(len(o), np.inf), np.full(len(o), -2), np.zeros((len(o), 3)), np.arange(len(o))
        for _ in range(most):
            if not len(left): break
            q = o[left] + d[left] * at[left, None]; t, w, n = self.cast(q, d[left], 1e4); t = t + at[left]; m = t < far[left]; left, t, w, n = left[m], t[m], w[m], n[m]
            if not len(left): break
            s = skip(left, w, n, o[left] + d[left] * t[:, None]); done = left[~s]; T[done], W[done], N[done] = t[~s], w[~s], n[~s]; at[left[s]] = t[s] + 1e-3; left = left[s]
        return T, W, N


def seen(region, q, n, turns=8, d=16.0):
    """Share of points that the camera sees, for the turn from which it sees most, and that turn. Walls in the way are left standing."""
    best = (0.0, 0.0, np.zeros(len(q), bool)); q = q + n * 0.012
    for k in range(turns):
        a = k * 2 * math.pi / turns; v = np.array([math.sin(a) * math.cos(CAM), math.sin(CAM), math.cos(a) * math.cos(CAM)]); t, _, _ = region.cast(q, v, d); m = np.isinf(t)
        if m.mean() > best[0]: best = (float(m.mean()), a, m)
    return best
