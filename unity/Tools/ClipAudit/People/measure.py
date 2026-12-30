"""
Measures every frame that Perform has written: how deep weapons, limbs, cloth and feet lie in what they should not touch.
Imported by audit.py. Lengths are metres. All tests use the skinned triangles themselves and never the capsules of the game.
"""
import json, re, struct
from pathlib import Path
import numpy as np
from numba import njit, prange
import geometry as G

PARTS = ['head', 'trunk', 'coat', 'cape', 'hair', 'hat', 'arm L', 'arm R', 'forearm L', 'forearm R', 'hand L', 'hand R', 'sleeve L', 'sleeve R', 'thigh L', 'thigh R', 'shin L', 'shin R', 'foot L', 'foot R', 'tail']
ID = {p: i for i, p in enumerate(PARTS)}
HOUND = {'Pelvis': 'trunk', 'Spine': 'trunk', 'Chest': 'trunk', 'Neck': 'trunk', 'Head': 'head', 'ForeUpper': 'arm', 'ForeLower': 'forearm', 'ForePaw': 'hand', 'Tail1': 'tail', 'Tail2': 'tail', 'HindThigh': 'thigh', 'HindShin': 'shin', 'HindFoot': 'foot', 'HindPaw': 'foot'}


def part_of(j):
    if j in HOUND: return HOUND[j]
    if j[:-1] in HOUND and j != 'Spine': return f'{HOUND[j[:-1]]} {j[-1]}'
    m = re.match(r'(Coat|Skirt|Tunic|Shroud|Gown|Robe|Cape|Hood|Hair|Hat|Rag|Sleeve)([LR]?)', j)
    if m: return {'Cape': 'cape', 'Hood': 'cape', 'Hair': 'hair', 'Hat': 'hat', 'Rag': 'sleeve ' + m[2], 'Sleeve': 'sleeve ' + m[2]}.get(m[1], 'coat')
    for side in ('Left', 'Right'):
        if j.startswith(side + 'Hand'): return f'hand {side[0]}'
        if j.startswith(side): return {'Shoulder': 'trunk', 'Arm': f'arm {side[0]}', 'ForeArm': f'forearm {side[0]}', 'UpLeg': f'thigh {side[0]}', 'Leg': f'shin {side[0]}', 'Foot': f'foot {side[0]}', 'ToeBase': f'foot {side[0]}'}[j[len(side):]]
    return 'head' if j in ('Head', 'neck') else 'trunk'


@njit(cache=True, fastmath=True)
def ray(ox, oy, oz, dx, dy, dz, far, V, F, start, C, R):
    for g in range(len(start) - 1):
        x, y, z = C[g, 0] - ox, C[g, 1] - oy, C[g, 2] - oz; t = x * dx + y * dy + z * dz; r = R[g]
        if t < -r or t > far + r or x * x + y * y + z * z - t * t > r * r: continue
        for i in range(start[g], start[g + 1]):
            a, b, c = V[F[i, 0]], V[F[i, 1]], V[F[i, 2]]; ex, ey, ez = b[0] - a[0], b[1] - a[1], b[2] - a[2]; fx, fy, fz = c[0] - a[0], c[1] - a[1], c[2] - a[2]
            px, py, pz = dy * fz - dz * fy, dz * fx - dx * fz, dx * fy - dy * fx; det = ex * px + ey * py + ez * pz
            if abs(det) < 1e-14: continue
            tx, ty, tz = ox - a[0], oy - a[1], oz - a[2]; u = (tx * px + ty * py + tz * pz) / det
            if u < 0 or u > 1: continue
            qx, qy, qz = ty * ez - tz * ey, tz * ex - tx * ez, tx * ey - ty * ex; v = (dx * qx + dy * qy + dz * qz) / det
            if v < 0 or u + v > 1: continue
            if 1e-4 < (fx * qx + fy * qy + fz * qz) / det < far: return True
    return False


@njit(cache=True, parallel=True)
def shut_in(P, N, V, F, start, C, R, dirs, far):
    """Share of the directions in which a point of the surface looks at the body itself."""
    out = np.zeros(len(P))
    for i in prange(len(P)):
        hit = n = 0
        for d in dirs:
            if d[0] * N[i, 0] + d[1] * N[i, 1] + d[2] * N[i, 2] < 0.15: continue
            n += 1; hit += ray(P[i, 0], P[i, 1], P[i, 2], d[0], d[1], d[2], far, V, F, start, C, R)
        out[i] = hit / max(n, 1)
    return out


@njit(cache=True, fastmath=True)
def maybe(x, y, z, C, R, use, box):
    """False when so few sides have surface that a point cannot be inside. Cheap, and never wrong for a closed body."""
    s0 = s1 = s2 = s3 = s4 = s5 = False
    for g in use:
        r = R[g]; dx, dy, dz = C[g, 0] - x, C[g, 1] - y, C[g, 2] - z; r2 = r * r
        if dx * dx + dz * dz <= r2: s0 |= dy > -r; s1 |= dy < r
        if dy * dy + dz * dz <= r2: s2 |= dx > -r; s3 |= dx < r
        if dx * dx + dy * dy <= r2: s4 |= dz > -r; s5 |= dz < r
    return int(s0) + int(s1) + int(s2) + int(s3) + int(s4) + int(s5) >= 5


@njit(cache=True, parallel=True, fastmath=True)
def depths(Q, skip, V, F, start, C, R, A, use, part):
    """For every point: how deep it lies inside the surface that `use` leaves, and the part of the body nearest to it."""
    n = len(Q); out = np.zeros(n); who = np.full(n, -1); lo = np.full(3, 1e9); hi = np.full(3, -1e9)
    for g in use:
        for k in range(3): lo[k] = min(lo[k], C[g, k] - R[g]); hi[k] = max(hi[k], C[g, k] + R[g])
    for i in prange(n):
        x, y, z = Q[i, 0], Q[i, 1], Q[i, 2]
        if skip[i] or x < lo[0] or x > hi[0] or y < lo[1] or y > hi[1] or z < lo[2] or z > hi[2] or not maybe(x, y, z, C, R, use, lo): continue
        if G.winding(x, y, z, V, F, start, C, R, A, use) < 0.5: continue
        d, t = G.nearest(x, y, z, V, F, start, C, R, use, 9.0); out[i] = d; who[i] = part[t]
    return out, who


@njit(cache=True, fastmath=True)
def follow(L, at, q):
    """Points of a thing that is held, at a place with a turn."""
    x, y, z, w = q; m = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
    out = np.empty_like(L)
    for i in range(len(L)):
        for k in range(3): out[i, k] = m[k, 0] * L[i, 0] + m[k, 1] * L[i, 1] + m[k, 2] * L[i, 2] + at[k]
    return out


def matrices(p, q):
    x, y, z, w = np.moveaxis(q, -1, 0); M = np.empty(q.shape[:-1] + (3, 4))
    M[..., 0, 0] = 1 - 2 * (y * y + z * z); M[..., 0, 1] = 2 * (x * y - z * w); M[..., 0, 2] = 2 * (x * z + y * w); M[..., 1, 0] = 2 * (x * y + z * w); M[..., 1, 1] = 1 - 2 * (x * x + z * z); M[..., 1, 2] = 2 * (y * z - x * w)
    M[..., 2, 0] = 2 * (x * z - y * w); M[..., 2, 1] = 2 * (y * z + x * w); M[..., 2, 2] = 1 - 2 * (x * x + y * y); M[..., 3] = p; return M


class Figure:
    """One character with everything that can be worked out from its pose at rest."""
    def __init__(self, folder, kind):
        d = np.load(Path(folder) / f'{kind}.npz'); self.kind = kind; self.P = d['P'].astype(float); self.J = d['J'].astype(np.int64); self.W = d['W'].astype(float); self.height = float(d['height']); self.joints = [str(j) for j in d['joints']]; self.size = self.height / 1.8; self.stature = float(d['rest'][self.joints.index('RightArm')][1]) / 0.80 if 'RightArm' in self.joints else self.height
        self.materials = [str(m) for m in d['materials']]; rest = matrices(d['rest'][:, :3], d['rest'][:, 3:]); self.back = np.empty_like(rest); T = np.swapaxes(rest[:, :, :3], 1, 2); self.back[:, :, :3] = T; self.back[:, :, 3] = -np.einsum('jab,jb->ja', T, rest[:, :, 3])
        of = np.array([ID[part_of(j)] for j in self.joints]); share = np.zeros((len(self.P), len(PARTS)))
        for k in range(4): np.add.at(share, (np.arange(len(self.P)), of[self.J[:, k]]), self.W[:, k])
        share[:, ID['cape']] *= 2.2; self.vpart = share.argmax(1);  # A cape shares its points with the shoulders under it.
        F = d['F'].astype(np.int64); tpart = share[F].sum(1).argmax(1)
        order, start = G.groups(self.P, F); self.F = F[order]; self.UV = d['UV'][order]; self.M = d['M'][order]; self.start = start; self._fit(self.P); C, R = self.C, self.R
        # Lining: surface that sees nothing but the body itself, as inside a skirt. Clothes count as filled up, or a sword could hide in them.
        V = self.P; c = V[self.F].mean(1); n = np.cross(V[self.F[:, 1]] - V[self.F[:, 0]], V[self.F[:, 2]] - V[self.F[:, 0]]); n /= np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)
        i = np.arange(96) + 0.5; phi = np.arccos(1 - 2 * i / 96); th = np.pi * (1 + 5 ** 0.5) * i; dirs = np.stack([np.cos(th) * np.sin(phi), np.cos(phi), np.sin(th) * np.sin(phi)], 1)
        lining = shut_in(c + n * 0.002, n, V, self.F, start, C, R, dirs, 0.35 * self.size) > 0.86; tpart = tpart[order]
        order, start = G.groups(self.P, self.F, tpart * 2 + lining); self.F = self.F[order]; self.UV = self.UV[order]; self.M = self.M[order]; self.start = start; self.tpart = tpart[order]; self.lining = lining[order]
        self.gpart = self.tpart[start[:-1]]; self.glining = self.lining[start[:-1]]; self._fit(self.P)
        area = np.linalg.norm(np.cross(V[self.F[:, 1]] - V[self.F[:, 0]], V[self.F[:, 2]] - V[self.F[:, 0]]), axis=1) / 6; self.varea = np.zeros(len(V)); [np.add.at(self.varea, self.F[:, k], area) for k in range(3)]; self.vlining = np.zeros(len(V), bool); self.vlining[self.F[self.lining].reshape(-1)] = True
        self._tests()

    def _fit(self, V):
        g = len(self.start) - 1; self.C = np.empty((g, 3)); self.R = np.empty(g); self.A = np.empty((g, 3)); G.refit(V, self.F, self.start, self.C, self.R, self.A); self.V = V

    def pose(self, p, q):
        """Puts the body into one frame."""
        now = matrices(p, q); M = np.empty_like(now); M[:, :, :3] = now[:, :, :3] @ self.back[:, :, :3]; M[:, :, 3] = np.einsum('jab,jb->ja', now[:, :, :3], self.back[:, :, 3]) + now[:, :, 3]
        V = np.empty_like(self.P); G.skin(self.P, self.J, self.W, M, V); G.refit(V, self.F, self.start, self.C, self.R, self.A); self.V = V; return V

    def mask(self, *parts, lining=False):
        """Groups of triangles that belong to these parts. Without lining, only what can be seen at rest."""
        ids = [ID[p] for p in parts]; return np.flatnonzero(np.isin(self.gpart, ids) & (np.ones(len(self.gpart), bool) if lining else ~self.glining))

    def _tests(self):
        every = [p for p in PARTS]; two = (('L', 'R'), ('R', 'L')); T = []; hound = self.kind == 'hound'
        for a, b in two:
            limb = [f'forearm {a}', f'hand {a}']; arm = [f'arm {a}', *limb, f'sleeve {a}']
            T.append((f'arm {a} in head', limb, self.mask('head', 'hat', 'hair'), None)); T.append((f'arm {a} in trunk or clothes', limb, np.union1d(self.mask('trunk', lining=True), self.mask('coat', f'thigh {a}', f'shin {a}')), None))  # Under a cape is where an arm belongs.
            T.append((f'arm {a} in arm {b}', limb, self.mask(f'arm {b}', f'forearm {b}', f'hand {b}', f'sleeve {b}'), None)); T.append((f'arm {a} in leg {b}', limb, self.mask(f'thigh {b}', f'shin {b}', f'foot {b}', lining=True), None))
            T.append((f'leg {a} in leg {b}', [f'thigh {a}', f'shin {a}', f'foot {a}'], self.mask(f'thigh {b}', f'shin {b}', f'foot {b}', lining=True), None))
            T.append((f'coat in leg {a}', ['coat'], self.mask(f'thigh {a}', f'shin {a}', f'foot {a}', lining=True), None))
            T.append((f'cape or hair in arm {a}', ['cape', 'hair'], self.mask(*arm, lining=True), None)); T.append((f'upper arm {a} in trunk', [f'arm {a}'], np.union1d(self.mask('trunk', lining=True), self.mask('coat')), None)); T.append((f'sleeve {a} in body', [f'sleeve {a}'], self.mask('trunk', 'coat', 'thigh L', 'thigh R', 'head'), None))
        T.append(('head in collar', ['head', 'hat'], self.mask('trunk', 'cape', 'coat'), None)); T.append(('coat in trunk', ['coat'], self.mask('trunk'), None))
        if hound: T.append(('legs in belly', ['shin L', 'shin R', 'foot L', 'foot R'], self.mask('trunk', 'head'), None))
        if (self.vpart == ID['cape']).any(): T = [t for t in T if not t[0].startswith('upper arm')]  # A cape covers them, as it should.
        self.tests = []; rng = np.random.default_rng(3)
        for name, parts, use, _ in T:
            v = np.flatnonzero(np.isin(self.vpart, [ID[p] for p in parts]))
            if len(v) < 5 or not len(use): continue
            d, _ = depths(self.P[v], np.zeros(len(v), bool), self.V, self.F, self.start, self.C, self.R, self.A, use, self.tpart); near = d > 0
            # What lies inside already at rest is the cut of the clothes and no mistake of the motion. Its neighbourhood is left out as well.
            if near.any(): rest = self.P[v][near]; near |= np.array([np.min(np.linalg.norm(rest - p, axis=1)) < 0.03 * self.size for p in self.P[v]])
            v = v[~near]
            if len(v) >= 5: some = rng.permutation(len(v))[:140]; self.tests.append((name, v, use, v[some], len(v) / len(some)))
        cloth = np.isin(self.vpart, [ID[p] for p in ('coat', 'cape', 'hair', 'hat', 'sleeve L', 'sleeve R')]); f = self.F[cloth[self.F].all(1)]; e = np.unique(np.sort(np.concatenate([f[:, [0, 1]], f[:, [1, 2]], f[:, [2, 0]]]), 1), axis=0) if len(f) else np.zeros((0, 2), int); l = np.linalg.norm(self.P[e[:, 0]] - self.P[e[:, 1]], axis=1); self.edges = e[l > 0.012 * self.size]; self.long = l[l > 0.012 * self.size]
        self.soles = [np.flatnonzero(np.isin(self.vpart, [ID[f'foot {s}']])) for s in 'LR'] if self.kind != 'hound' else [np.flatnonzero(np.isin(self.vpart, [ID[p]])) for p in ('foot L', 'foot R', 'hand L', 'hand R')]; self.soles = [k for k in self.soles if len(k)] or [np.array([int(self.P[:, 1].argmin())])]; self.hem = np.flatnonzero(self.vpart == ID['coat'])
        self.rest = np.flatnonzero(~np.isin(self.vpart, [ID['foot L'], ID['foot R'], ID['coat'], ID['hat'], ID['cape'], ID['hair']])); self.loose = np.flatnonzero(np.isin(self.vpart, [ID['hat'], ID['cape'], ID['hair']]))
        self.solid = np.flatnonzero(~self.glining & ~np.isin(self.gpart, [ID['hand L'], ID['hand R']]))


class Gear:
    """Points spread over the surface of something that is held, one for each step x step."""
    def __init__(self, folder, name, step=0.018, scale=1.0):
        d = np.load(Path(folder) / f'gear_{name}.npz'); P = d['P'].astype(float) * scale; F = d['F'].astype(np.int64); rng = np.random.default_rng(1); out = []; self.P = P; self.F = F; self.C = d['C']
        for a, b, c in P[F]:
            area = np.linalg.norm(np.cross(b - a, c - a)) / 2; n = max(1, int(np.ceil(area / (step * step)))); u = rng.random((n, 2)); m = u.sum(1) > 1; u[m] = 1 - u[m]; out.append(a + u[:, :1] * (b - a) + u[:, 1:] * (c - a))
            for p, q in ((a, b), (b, c), (c, a)): k = int(np.linalg.norm(q - p) / step); out.append(p + (q - p) * np.linspace(0, 1, k + 2)[:, None])
        q = np.concatenate(out); _, i = np.unique(np.round(q / (step * 0.8)), axis=0, return_index=True); self.points = q[np.sort(i)]; self.step = step


def ground_of(programme): return {'uphill': (0.35, 0), 'downhill': (-0.35, 0), 'steps': (0, 0.16)}.get(programme, (0, 0))


def read(path):
    raw = path.read_bytes(); J = struct.unpack('<i', raw[:4])[0]; a = np.frombuffer(raw, '<f4', offset=4).reshape(-1, 22 + 7 * J); i = np.frombuffer(raw, '<i4', offset=4).reshape(a.shape)
    return dict(scene=i[:, 0], time=a[:, 1], place=a[:, 2:5].astype(float), facing=a[:, 5].astype(float), speed=a[:, 6], flags=i[:, 7], weapon=a[:, 8:15].astype(float), lantern=a[:, 15:22].astype(float), joints=a[:, 22:].reshape(-1, J, 7).astype(float), names=path.with_suffix('.txt').read_text().split('\n'))


def frames(fig, run, weapon, lantern, programme, every=1, body=3, which=None):
    """One row for each frame. Yields a dictionary of depth, area and place for everything that was found."""
    slope, rise = ground_of(programme); exact = which is not None; n = len(run['scene']); hr = fig.joints.index('RightHand') if 'RightHand' in fig.joints else -1; hl = fig.joints.index('LeftHand') if hr >= 0 else -1; palm = np.array([0, 0.047, 0.016]) * fig.height / 1.8
    for f in (which if which is not None else range(0, n, every)):
        p, q = run['joints'][f, :, :3], run['joints'][f, :, 3:]; V = fig.pose(p, q); s, c = np.sin(run['facing'][f]), np.cos(run['facing'][f]); at = run['place'][f]; found = {}
        def low(Q):
            z = at[2] - Q[:, 0] * s + Q[:, 2] * c
            if rise: near = np.minimum(np.floor((z - 0.02) / 0.4), np.floor((z + 0.02) / 0.4)) * rise  # The edge of a step is no ground yet.
            else: near = slope * z
            return Q[:, 1] + at[1] - near
        def put(name, d, who, Q, area):
            m = d > 0.004
            if m.any(): i = int(np.argmax(np.where(m, d, 0))); found[name] = (float(d[i]), float(area[m].sum() if hasattr(area, '__len__') else m.sum() * area), *Q[i])
        flags = run['flags'][f]
        for gear, bit, field, hand, use, label in ((weapon, 2, 'weapon', hr, fig.solid, 'weapon'), (lantern, 4, 'lantern', hl, fig.solid, 'lantern')):
            if gear is None or not flags & bit: continue
            g = run[field][f]; Q = follow(gear.points, g[:3], g[3:]); grip = matrices(p[hand], q[hand])[None]; held = np.linalg.norm(grip[0, :, :3] @ palm + grip[0, :, 3] - g[:3]) < 0.10 * fig.size; state = label if held or label == 'lantern' else 'weapon put away'
            if label == 'weapon' and flags & 8: state = 'weapon on the ground'
            skip = np.linalg.norm(Q - g[:3], axis=1) < 0.10 * fig.size if held else np.zeros(len(Q), bool)
            if programme == 'work' and label == 'weapon':
                state = 'load'  # Hands lie on it in many places, and none of those is a mistake.
                for h in (hl, hr): skip |= np.linalg.norm(Q - (matrices(p[h], q[h])[None][0, :, :3] @ palm + p[h]), axis=1) < 0.12 * fig.size
            d, who = depths(Q, skip, V, fig.F, fig.start, fig.C, fig.R, fig.A, use, fig.tpart)
            for name, parts in (('head', ('head', 'hat', 'hair')), ('trunk', ('trunk', 'cape')), ('coat', ('coat',)), ('legs', ('thigh L', 'thigh R', 'shin L', 'shin R', 'foot L', 'foot R')), ('arms', ('arm L', 'arm R', 'forearm L', 'forearm R', 'sleeve L', 'sleeve R'))):
                m = np.isin(who, [ID[x] for x in parts]); put(f'{state} in {name}', np.where(m, d, 0), who, Q, gear.step ** 2)
            h = -low(Q); put(f'{state} in the ground', h, None, Q, gear.step ** 2)
        if f % body == 0 or which is not None:
            for name, every, use, some, k in fig.tests:
                v = every if exact else some
                Q = V[v]; d, who = depths(Q, np.zeros(len(v), bool), V, fig.F, fig.start, fig.C, fig.R, fig.A, use, fig.tpart); put(name, d, who, Q, fig.varea[v] * (1 if exact else k))
            if len(fig.edges): r = np.linalg.norm(V[fig.edges[:, 0]] - V[fig.edges[:, 1]], axis=1) / fig.long; found['cloth stretched'] = (float(np.percentile(r, 99.5)), float((r > 1.6).mean()), *V[fig.edges[int(np.argmax(r)), 0]])
        soles = [low(V[k]) for k in fig.soles]; under = max(-float(h.min()) for h in soles); k = int(np.argmin([h.min() for h in soles])); i = fig.soles[k][int(np.argmin(soles[k]))]
        if under > 0.004: found['feet in the ground'] = (under, 0, *V[i])
        elif under < -0.012 and not flags & 1: found['feet above the ground'] = (-under, 0, *V[i])
        for name, v in (('hem in the ground', fig.hem), ('body in the ground', fig.rest), ('hat or cape in the ground', fig.loose)):
            if not len(v): continue
            if len(v): h = low(V[v]); put(name, -h, None, V[v], fig.varea[v])
        yield f, found
