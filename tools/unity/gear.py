"""
Makes what townsfolk carry, and the leather on which weapons hang when they are put away.
    python tools/unity/gear.py [picture.png]
Needs `pip install numpy ufbx`. Writes unity/Assets/LongNight/Art/Characters/Gear/<name>.lnm in the format of World/FORMAT.md,
already in Unity space. Long tools have their upper grip at the origin and their working end along +Y. Things that hang
have their handle at the origin. Straps lie as they do on the body at rest. Run it again after characters.py.
"""
import json, math, sys, zlib
from pathlib import Path
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent))
from lnm import BASE, read

OUT = BASE / 'Art/Characters/Gear'; TAU = 2 * math.pi
V = lambda *a: np.array(a, float)
unit = lambda v: np.asarray(v, float) / max(1e-12, np.linalg.norm(v))


class Thing:
    """Triangles in parts, one for each material. Colours are factors on that of the material."""
    def __init__(self): self.parts = {}

    def add(self, mat, P, N, U, F, colour=(1, 1, 1)):
        p = self.parts.setdefault(mat, dict(P=[], N=[], U=[], C=[], F=[], n=0)); P, N = np.asarray(P, float), np.asarray(N, float); F = np.asarray(F, int).reshape(-1, 3)
        # Unity shows the side from which the corners run clockwise.
        a, b, c = P[F[:, 0]], P[F[:, 1]], P[F[:, 2]]; turned = (np.cross(b - a, c - a) * (N[F[:, 0]] + N[F[:, 1]] + N[F[:, 2]])).sum(1) < 0; F = np.where(turned[:, None], F[:, [0, 2, 1]], F)
        p['P'].append(P); p['N'].append(N); p['U'].append(np.asarray(U, float)); p['C'].append(np.tile(colour, (len(P), 1))); p['F'].append(F + p['n']); p['n'] += len(P); return self

    def tube(self, mat, line, thick, sides=8, colour=(1, 1, 1), flat=1.0, across=None, caps=True):
        """A round bar along a line, with a thickness at each point. `flat` squeezes it along its second axis."""
        L = np.asarray(line, float); T = np.broadcast_to(np.asarray(thick, float), (len(L),)); side = unit(across if across is not None else [1, 0, 0]); P, N, U, run = [], [], [], 0
        for i in range(len(L)):
            way = unit(L[min(i + 1, len(L) - 1)] - L[max(i - 1, 0)]); side = side - way * (side @ way)
            if np.linalg.norm(side) < 0.2: side = np.cross(way, [0, 0, 1] if abs(way[2]) < 0.9 else [1, 0, 0])
            side = unit(side); other = np.cross(way, side); run += np.linalg.norm(L[i] - L[i - 1]) if i else 0
            for k in range(sides + 1): a = k * TAU / sides; P.append(L[i] + (side * math.cos(a) + other * math.sin(a) * flat) * T[i]); N.append(unit(side * math.cos(a) * flat + other * math.sin(a))); U.append((k / sides, run * 4))
        F = [t for i in range(len(L) - 1) for k in range(sides) for t in ((i * (sides + 1) + k, i * (sides + 1) + k + 1, (i + 1) * (sides + 1) + k), (i * (sides + 1) + k + 1, (i + 1) * (sides + 1) + k + 1, (i + 1) * (sides + 1) + k))]; self.add(mat, P, N, U, F, colour)
        if caps:
            for i, d in ((0, L[0] - L[1]), (len(L) - 1, L[-1] - L[-2])):
                if T[i] > 0.003: ring = [P[i * (sides + 1) + k] for k in range(sides)]; self.add(mat, ring + [L[i]], [unit(d)] * (sides + 1), [(0.5, 0.5)] * (sides + 1), [(k, (k + 1) % sides, sides) for k in range(sides)], colour)
        return self

    def box(self, mat, mid, size, turn=None, colour=(1, 1, 1)):
        R = np.eye(3) if turn is None else np.asarray(turn); m, s = np.asarray(mid, float), np.asarray(size, float) / 2
        for ax in range(3):
            for sign in (-1, 1):
                n = np.zeros(3); n[ax] = sign; a, b = np.eye(3)[(ax + 1) % 3], np.eye(3)[(ax + 2) % 3]; q = [(n + a * i + b * j) * s for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
                self.add(mat, [m + R @ v for v in q], [R @ n] * 4, [(i * s[(ax + 1) % 3] * 4, j * s[(ax + 2) % 3] * 4) for i, j in ((-1, -1), (1, -1), (1, 1), (-1, 1))], [(0, 1, 2), (0, 2, 3)], colour)
        return self

    def turned(self, mat, profile, sides=14, colour=(1, 1, 1), mid=(0, 0, 0)):
        """A pot, a cask or a bucket: (radius, height) from below, turned about +Y."""
        R = np.asarray(profile, float); P, N, U = [], [], []
        for i in range(len(R)):
            d = R[min(i + 1, len(R) - 1)] - R[max(i - 1, 0)]; n = unit([d[1], -d[0]])
            for k in range(sides + 1): a = k * TAU / sides; P.append((mid[0] + math.cos(a) * R[i][0], mid[1] + R[i][1], mid[2] + math.sin(a) * R[i][0])); N.append((math.cos(a) * n[0], n[1], math.sin(a) * n[0])); U.append((k / sides * 3, R[i][1] * 4))
        w = sides + 1; return self.add(mat, P, N, U, [t for i in range(len(R) - 1) for k in range(sides) for t in ((i * w + k, i * w + k + 1, (i + 1) * w + k), (i * w + k + 1, (i + 1) * w + k + 1, (i + 1) * w + k))], colour)

    def disc(self, mat, y, radius, up=1, sides=14, colour=(1, 1, 1), mid=(0, 0)):
        return self.add(mat, [(mid[0] + math.cos(k * TAU / sides) * radius, y, mid[1] + math.sin(k * TAU / sides) * radius) for k in range(sides)] + [(mid[0], y, mid[1])], [(0, up, 0)] * (sides + 1), [(0.5, 0.5)] * (sides + 1), [(k, (k + 1) % sides, sides) for k in range(sides)], colour)

    def ball(self, mat, mid, size, colour=(1, 1, 1), rings=6, sides=9):
        s = np.broadcast_to(np.asarray(size, float), (3,)); P, N, U = [], [], []
        for i in range(rings + 1):
            b = math.pi * i / rings
            for k in range(sides + 1): a = k * TAU / sides; n = V(math.sin(b) * math.cos(a), math.cos(b), math.sin(b) * math.sin(a)); P.append(np.asarray(mid) + n * s); N.append(unit(n / s)); U.append((k / sides, i / rings))
        w = sides + 1; return self.add(mat, P, N, U, [t for i in range(rings) for k in range(sides) for t in ((i * w + k, i * w + k + 1, (i + 1) * w + k), (i * w + k + 1, (i + 1) * w + k + 1, (i + 1) * w + k))], colour)

    def save(self, name):
        parts, P, N, U, C, I, vertex, index = [], [], [], [], [], [], 0, 0
        for mat, p in self.parts.items():
            a, n, u, c, f = (np.concatenate(p[k]) for k in ('P', 'N', 'U', 'C', 'F')); ok = np.linalg.norm(np.cross(a[f[:, 1]] - a[f[:, 0]], a[f[:, 2]] - a[f[:, 0]]), axis=1) > 1e-9; f = f[ok]; lo, hi = u.min(0), u.max(0); size = np.maximum(hi - lo, 1e-4)
            parts.append(dict(material=mat, vertexStart=vertex, vertexCount=len(a), indexStart=index, indexCount=int(f.size), uvMin=[round(float(v), 5) for v in lo], uvSize=[round(float(v), 5) for v in size])); P.append(a); N.append(n); U.append((u - lo) / size); C.append(c); I.append(f + vertex); vertex += len(a); index += f.size
        P, N, U, C, I = (np.concatenate(v) for v in (P, N, U, C, I)); lo = np.round(P.min(0) - 0.0005, 5); size = np.round(np.maximum(P.max(0) - lo, 0.001), 5); data = b''
        def plane(v, width):
            d = np.diff(np.concatenate([[0], v.astype('i8')])) & ((1 << (8 * width)) - 1); return b''.join(((d >> (8 * k)) & 255).astype('u1').tobytes() for k in range(width))
        e = N / np.abs(N).sum(1, keepdims=True); u, v = e[:, 0].copy(), e[:, 1].copy(); low = e[:, 2] < 0; e0, e1 = (1 - np.abs(v)) * np.where(u >= 0, 1, -1), (1 - np.abs(u)) * np.where(v >= 0, 1, -1); u[low], v[low] = e0[low], e1[low]
        q16 = lambda t: np.clip(np.round(t * 65535), 0, 65535).astype('i8'); octa = lambda t: np.clip(np.round((t * 0.5 + 0.5) * 65535 / 16) * 16, 0, 65535).astype('i8')
        for k in range(3): data += plane(q16((P[:, k] - lo[k]) / size[k]), 2)
        data += plane(octa(u), 2) + plane(octa(v), 2) + plane(q16(U[:, 0]), 2) + plane(q16(U[:, 1]), 2)
        for k in range(3): data += plane(np.clip(np.round(np.sqrt(np.clip(C[:, k], 0, 4) / 4) * 255), 0, 255).astype('i8'), 1)
        data += plane(np.zeros(len(P), 'i8'), 1) + plane(I.ravel(), 4)
        head = json.dumps(dict(name=name, boundsMin=[float(v) for v in lo], boundsSize=[float(v) for v in size], colorMax=4, marks=[], lods=[dict(vertices=len(P), indices=int(I.size), parts=parts)]), separators=(',', ':')).encode()
        raw = len(head).to_bytes(4, 'little') + head + data; z = zlib.compressobj(9, zlib.DEFLATED, -15); OUT.mkdir(parents=True, exist_ok=True); (OUT / f'{name}.lnm').write_bytes(b'LNM1' + len(raw).to_bytes(4, 'little') + z.compress(raw) + z.flush()); read(OUT / f'{name}.lnm'); print(f'{name:14s} {len(I):5d} triangles')


rng = np.random.default_rng(11)
haft = lambda t, a, b, r=0.015: t.tube('timber', [(math.sin(i * 1.7) * 0.003, a + (b - a) * i / 6, math.cos(i * 1.3) * 0.003) for i in range(7)], [r * (1 + 0.08 * math.sin(i * 2.1)) for i in range(7)])


def tools():
    # A besom: birch twigs bound twice round an ash pole.
    t = haft(Thing(), -0.42, 1.0, 0.014)
    for i in range(26):
        a, r = i * 2.399, 0.012 + 0.020 * math.sqrt((i + 0.5) / 26); o = V(math.cos(a), 0, math.sin(a)); long = 0.36 + 0.09 * rng.random(); t.tube('straw', [V(0, 0.90, 0) + o * r * 0.8, V(0, 1.02, 0) + o * r * 1.15, V(0, 1.02 + long * 0.5, 0) + o * r * 2.1, V(0, 1.02 + long * 0.75, 0) + o * r * 2.9 + rng.normal(0, 0.008, 3)], [0.006, 0.007, 0.005, 0.0015], 4, caps=False, colour=(0.8 + 0.4 * rng.random(),) * 3)
    for y in (0.945, 1.0): t.tube('leather', [(0, y - 0.008, 0), (0, y, 0), (0, y + 0.008, 0)], [0.034, 0.037, 0.034], 10)
    t.save('broom')
    # A sexton's spade: a T for a handle, and an iron shoe on a wooden blade.
    t = haft(Thing(), -0.38, 0.70, 0.017); t.tube('timber', [(-0.075, -0.385, 0), (0, -0.395, 0), (0.075, -0.385, 0)], [0.015, 0.018, 0.015]); W = [(0.68, 0.045, 0.010), (0.74, 0.105, 0.006), (0.90, 0.108, 0.005), (0.985, 0.095, 0.003), (1.03, 0.045, 0.001)]
    P, N, U, F = [], [], [], []
    for k, (y, w, d) in enumerate(W):
        for s in range(5): x = (s / 2 - 1) * w; z = 0.022 * (1 - (x / 0.11) ** 2) - 0.02; P += [(x, y, z + d), (x, y, z - d)]; N += [(x * 2, 0, 1), (-x * 2, 0, -1)]; U += [(x * 4, y * 4)] * 2
    N = [unit(n) for n in N]
    for k in range(len(W) - 1):
        for s in range(4):
            for side in (0, 1): a = (k * 5 + s) * 2 + side; F += [(a, a + 2, a + 10), (a + 2, a + 12, a + 10)]
    t.add('iron', P, N, U, F); t.save('shovel')
    # A lamplighter's pole: a hook for the glass, and a wick in a tin cap.
    t = haft(Thing(), -0.85, 1.55, 0.013); t.tube('iron', [(0, 1.50, 0), (0, 1.56, 0), (0, 1.62, 0)], [0.017, 0.019, 0.012]); t.tube('iron', [(0, 1.58, 0), (0, 1.63, 0.05), (0, 1.69, 0.06), (0, 1.72, 0.025), (0, 1.70, 0.0)], [0.007, 0.006, 0.006, 0.005, 0.003], 6)
    t.tube('iron', [(0, 1.62, 0), (0, 1.655, -0.012)], [0.011, 0.014], 8); t.tube('flame', [(0, 1.655, -0.012), (0, 1.675, -0.012), (0, 1.715, -0.010)], [0.007, 0.011, 0.001], 7); t.save('lamp_pole')
    # A halberd of the gate watch: spike, a blade like a half moon with a bite out of it, and a beak behind.
    t = haft(Thing(), -0.95, 1.12, 0.017); t.tube('iron', [(0, 0.80, 0), (0, 1.0, 0), (0, 1.16, 0)], [0.020, 0.021, 0.019], 6); t.tube('steel', [(0, 1.14, 0), (0, 1.22, 0), (0, 1.40, 0), (0, 1.52, 0)], [0.012, 0.021, 0.012, 0.001], 4, flat=0.55)
    def plate(line, thick=0.005):
        L = np.array(line, float); mid = L.mean(0); n = len(L); P = [(x, y, 0) for x, y in L] + [(mid[0], mid[1], thick), (mid[0], mid[1], -thick)]; F, Q, M = [], [], []
        for i in range(n):
            for c, s in ((n, 1), (n + 1, -1)): Q += [P[i], P[(i + 1) % n], P[c]]; M += [unit(np.array([0, 0, s]) + 0.15 * unit([*(L[i] - mid), 0]))] * 3; F.append((len(Q) - 3, len(Q) - 2, len(Q) - 1))
        t.add('steel', Q, M, [(q[0] * 4, q[1] * 4) for q in Q], F)
    plate([(0.015, 0.86), (0.10, 0.82), (0.185, 0.80), (0.205, 0.90), (0.20, 1.02), (0.165, 1.12), (0.115, 1.07), (0.06, 1.05), (0.015, 1.06)]); plate([(-0.015, 0.90), (-0.07, 0.93), (-0.15, 0.89), (-0.09, 0.98), (-0.015, 1.02)]); t.save('halberd')


def burdens():
    hoop = lambda t, y, r, mat='iron': t.turned(mat, [(r, y - 0.010), (r + 0.004, y - 0.008), (r + 0.004, y + 0.008), (r, y + 0.010)])
    t = Thing(); half = 0.23; bulge = [(0.135, -half), (0.158, -half * 0.6), (0.168, -half * 0.2), (0.168, half * 0.2), (0.158, half * 0.6), (0.135, half)]; t.turned('timber', bulge, 16)
    for y, r in ((-0.19, 0.147), (-0.10, 0.163), (0.10, 0.163), (0.19, 0.147)): hoop(t, y, r)
    for s in (-1, 1): t.disc('timber', s * (half - 0.018), 0.134, s, 16, (0.8, 0.8, 0.8))
    t.tube('timber', [(0, 0, 0.160), (0, 0, 0.186)], [0.017, 0.013], 7); t.save('barrel')
    t = Thing(); w, h, d = 0.44, 0.28, 0.32
    for s in (-1, 1):
        for k in range(3): y = -h / 2 + 0.045 + k * 0.095; c = (0.85 + 0.3 * rng.random(),) * 3; t.box('timber', (0, y, s * d / 2), (w, 0.080, 0.016), colour=c); t.box('timber', (s * w / 2, y, 0), (0.016, 0.080, d - 0.016), colour=c)
        for z in (-1, 1): t.box('timber', (s * (w / 2 - 0.022), 0, z * (d / 2 - 0.022)), (0.03, h, 0.03), colour=(0.75,) * 3)
    t.box('timber', (0, -h / 2 + 0.006, 0), (w - 0.02, 0.012, d - 0.02), colour=(0.7,) * 3); t.box('cloth', (0, h / 2 - 0.045, 0), (w - 0.035, 0.03, d - 0.035), colour=(0.8, 0.78, 0.7))
    for i in range(7): t.ball('straw' if i % 2 else 'leather', (-0.15 + 0.10 * (i % 4), h / 2 - 0.02, -0.07 + 0.13 * (i // 4)), (0.05, 0.035, 0.05), (0.9 + 0.3 * rng.random(),) * 3)
    t.save('crate')
    # Hangs from its bail, which lies in the hand.
    t = Thing(); t.turned('timber', [(0.105, -0.50), (0.118, -0.40), (0.135, -0.24)], 14); hoop(t, -0.45, 0.111); hoop(t, -0.29, 0.130); t.disc('timber', -0.49, 0.105, -1); t.turned('timber', [(0.127, -0.24), (0.115, -0.38)], 14, (0.6,) * 3); t.disc('water', -0.275, 0.127, 1)
    t.tube('iron', [(math.cos(a) * 0.133, -0.25 + math.sin(a) * 0.245, 0) for a in np.linspace(0, math.pi, 11)], 0.005, 6, across=(0, 0, 1)); t.tube('timber', [(-0.055, 0, 0), (0.055, 0, 0)], 0.014, 7); t.save('bucket')
    t = Thing(); weave = lambda k: (0.8 + 0.35 * (k % 2),) * 3; rows = [(0.125, -0.42), (0.150, -0.385), (0.165, -0.34), (0.172, -0.295), (0.176, -0.25)]
    for k in range(4): t.turned('straw', [rows[k], ((rows[k][0] + rows[k + 1][0]) / 2 + 0.006, (rows[k][1] + rows[k + 1][1]) / 2), rows[k + 1]], 14, weave(k))
    t.disc('straw', -0.42, 0.125, -1); t.tube('straw', [(math.cos(a) * 0.176, -0.25, math.sin(a) * 0.176) for a in np.linspace(0, TAU, 17)], 0.011, 6, colour=(0.7,) * 3, across=(0, 1, 0), caps=False); t.disc('cloth', -0.285, 0.165, 1, colour=(0.9, 0.86, 0.75))
    t.tube('straw', [(math.cos(a) * 0.170, -0.25 + math.sin(a) * 0.25, 0) for a in np.linspace(0, math.pi, 13)], 0.009, 6, colour=(0.75,) * 3, across=(0, 0, 1))
    for i, c in enumerate(((0.9, 0.42, 0.40), (0.75, 0.75, 0.42), (0.85, 0.38, 0.36), (0.80, 0.72, 0.50))): t.ball('straw', (math.cos(i * 1.9) * 0.08, -0.258, math.sin(i * 1.9) * 0.08), 0.042, c)
    t.tube('straw', [(-0.10, -0.24, -0.05), (0.02, -0.215, 0.01), (0.12, -0.23, 0.06)], [0.030, 0.038, 0.026], 8, colour=(1.1, 0.88, 0.62)); t.save('basket')


def small():
    # A book of hours: open, with its back along +Y and the pages looking along +Z, and shut.
    t = Thing()
    for s in (-1, 1):
        R = np.array([[math.cos(0.28 * s), 0, math.sin(0.28 * s)], [0, 1, 0], [-math.sin(0.28 * s), 0, math.cos(0.28 * s)]]); m = R @ V(s * 0.077, 0, 0); t.box('leather', m, (0.155, 0.215, 0.007), R); t.box('page', m + R @ V(-s * 0.004, 0, 0.012), (0.140, 0.200, 0.018), R)
        for k in range(8): t.box('leather', m + R @ V(-s * 0.004, 0.075 - k * 0.021, 0.0214), (0.10, 0.004, 0.0006), R, (0.5,) * 3)
    t.save('book_open'); t = Thing(); t.box('page', (0, 0, 0), (0.135, 0.198, 0.040))
    for s in (-1, 1): t.box('leather', (0, 0, s * 0.024), (0.150, 0.215, 0.007))
    t.box('leather', (-0.073, 0, 0), (0.008, 0.215, 0.05)); t.box('iron', (0.075, 0.04, 0), (0.005, 0.018, 0.056)); t.box('iron', (0.075, -0.04, 0), (0.005, 0.018, 0.056)); t.save('book')
    t = Thing(); t.ball('straw', (0, 0.035, 0.02), (0.050, 0.095, 0.042), (1.15, 0.90, 0.66), 8, 10)
    for k in (-1, 0, 1): t.tube('straw', [(-0.035, 0.035 + k * 0.045, 0.045), (0, 0.045 + k * 0.045, 0.064), (0.035, 0.055 + k * 0.045, 0.045)], [0.004, 0.006, 0.004], 5, colour=(1.7, 1.5, 1.15))
    t.save('bread')
    t = Thing(); t.turned('timber', [(0.044, -0.070), (0.052, -0.045), (0.049, 0.02), (0.052, 0.085), (0.045, 0.085), (0.043, 0.02)], 12, (1.7, 1.6, 1.5)); t.disc('timber', -0.069, 0.044, -1); t.disc('water', 0.062, 0.045, 1, colour=(3, 2, 0.8)); [t.turned('iron', [(r, y - 0.006), (r + 0.003, y), (r, y + 0.006)], 12) for y, r in ((-0.045, 0.0515), (0.055, 0.0505))]
    t.tube('timber', [(0.048, 0.055, 0), (0.088, 0.045, 0), (0.094, -0.005, 0), (0.050, -0.035, 0)], [0.009, 0.010, 0.010, 0.008], 6, across=(0, 0, 1), colour=(1.5, 1.4, 1.3)); t.save('mug')
    t = Thing()
    for i in range(15):
        a, r = i * 2.399, 0.085 * math.sqrt((i + 0.4) / 15); o = V(math.cos(a), 0, math.sin(a)); top = o * r + V(0, 0.24 + 0.07 * rng.random() - r * 0.5, 0); t.tube('leaf', [-o * r * 0.5 + V(0, -0.12, 0), o * 0.010, (o * r + V(0, 0.12, 0)) * 0.9, top], [0.002, 0.003, 0.0025, 0.002], 4, caps=False)
        for k in range(6): b = k * TAU / 6 + i; q = V(math.cos(b), 0.35, math.sin(b)); side = V(-math.sin(b), 0, math.cos(b)); t.add('page', [top, top + q * 0.020 + side * 0.009, top + q * 0.034, top + q * 0.020 - side * 0.009], [unit([q[0] * 0.3, 1, q[2] * 0.3])] * 4, [(0, 0), (1, 0), (1, 1), (0, 1)], [(0, 1, 2), (0, 2, 3)], (1.2, 1.2, 1.15))
        t.ball('straw', top + V(0, 0.004, 0), 0.006, (2, 1.4, 0.3), 4, 6)
        q = o * (r + 0.03) + V(0, 0.10 + 0.05 * rng.random(), 0); t.add('leaf', [o * r * 0.4 + V(0, 0.03, 0), q + V(-o[2], 0, o[0]) * 0.016, q + o * 0.03 + V(0, 0.05, 0), q - V(-o[2], 0, o[0]) * 0.016], [unit(o + V(0, 0.8, 0))] * 4, [(0, 0), (1, 0), (1, 1), (0, 1)], [(0, 1, 2), (0, 2, 3)])
    t.tube('cloth', [(0, -0.012, 0), (0, 0.0, 0), (0, 0.012, 0)], [0.014, 0.016, 0.014], 8); t.save('flowers')
    t = Thing(); t.tube('timber', [(0, math.sin(a) * 0.33, math.cos(a) * 0.33) for a in np.linspace(0, TAU, 33)], 0.012, 6, across=(1, 0, 0), caps=False)
    for a in (0.4, 2.5): t.tube('iron', [(0, math.sin(a + k * 0.03) * 0.33, math.cos(a + k * 0.03) * 0.33) for k in (-1, 0, 1)], 0.0145, 6, across=(1, 0, 0))
    t.save('hoop')
    t = Thing(); t.tube('timber', [(0, -0.10, 0), (0, 0, 0), (0, 0.42, 0)], [0.009, 0.008, 0.006], 6); t.save('stick')


def cart():
    """The dead cart. The axle is above the origin, and the bar for the hands is 1.28 ahead of it. The wheels turn by themselves, about their own axle."""
    t = Thing(); w = Thing(); R = 0.44
    for s in (-1, 1):
        x = s * 0.46; w.tube('timber', [(x, math.sin(a) * (R - 0.03), math.cos(a) * (R - 0.03)) for a in np.linspace(0, TAU, 25)], 0.030, 6, across=(1, 0, 0), caps=False); w.tube('iron', [(x, math.sin(a) * (R - 0.004), math.cos(a) * (R - 0.004)) for a in np.linspace(0, TAU, 25)], 0.017, 5, across=(1, 0, 0), caps=False, flat=0.35); w.tube('timber', [(x - 0.07, 0, 0), (x, 0, 0), (x + 0.07, 0, 0)], [0.045, 0.062, 0.045], 9)
        for k in range(8): a = k * TAU / 8; w.tube('timber', [(x, math.sin(a) * 0.05, math.cos(a) * 0.05), (x, math.sin(a) * (R - 0.05), math.cos(a) * (R - 0.05))], [0.019, 0.015], 5, colour=(0.8 + 0.3 * rng.random(),) * 3)
        t.tube('timber', [(s * 0.34, 0.52, -0.85), (s * 0.34, 0.55, 0), (s * 0.33, 0.62, 0.65), (s * 0.29, 0.79, 1.28)], [0.026, 0.030, 0.027, 0.020], 7); t.box('timber', (s * 0.36, 0.70, -0.12), (0.02, 0.17, 1.42), colour=(0.8,) * 3)
    w.save('cartwheels'); t.tube('timber', [(-0.44, R, 0), (0.44, R, 0)], 0.030, 7); t.tube('timber', [(-0.33, 0.80, 1.28), (0.33, 0.80, 1.28)], 0.017, 7)
    for k in range(9): t.box('timber', (0, 0.585, -0.76 + k * 0.165), (0.70, 0.022, 0.150), colour=(0.8 + 0.35 * rng.random(),) * 3)
    for z in (-0.84, 0.60): t.box('timber', (0, 0.68, z), (0.72, 0.15, 0.02), colour=(0.85,) * 3)
    for x, z, tilt in ((-0.15, -0.10, 0.02), (0.15, -0.16, -0.03)):  # Two who are wrapped, and tied three times.
        L = [(x + tilt * k, 0.70 + 0.012 * math.sin(k * 1.3), z + 0.62 - k * 0.205) for k in range(8)]; r = [0.045, 0.095, 0.085, 0.135, 0.130, 0.105, 0.080, 0.050]; t.tube('cloth', L, r, 10, flat=0.72, colour=(1.5, 1.45, 1.3)); [t.tube('leather', [np.array(L[k]) + V(0, 0, 0.012), np.array(L[k]), np.array(L[k]) - V(0, 0, 0.012)], np.array([1.02, 1.05, 1.02]) * r[k], 10, flat=0.72, caps=False) for k in (2, 4, 6)]
    t.save('handcart')


# --- Leather for weapons ---------------------------------------------------------------------------------------------

def frame(aim, edge):
    """The turn that Arsenal gives to a weapon that is put away: columns are its axes in the space of the character."""
    y = unit(aim); z = np.cross(-unit(edge), y); z = unit(z - y * (z @ y)); return np.stack([np.cross(y, z), y, z], 1)


def sheath(name, aim, edge, first, last, width, thick):
    t = Thing(); L, W = [], []
    for k in range(9): s = k / 8; L.append((0, first + (last - first) * s, 0)); W.append(width * (1.06 - 0.38 * s ** 2.2) if k < 8 else width * 0.25)
    t.tube('leather', L, W, 12, flat=thick / width, colour=(0.75, 0.72, 0.7)); t.tube('iron', [(0, first - 0.004, 0), (0, first + 0.022, 0), (0, first + 0.044, 0)], [width * 1.10, width * 1.13, width * 1.06], 12, flat=thick / width * 1.08, caps=False); t.tube('iron', [(0, last - 0.075 * (last - first) - 0.03, 0), (0, last - 0.02, 0), (0, last + 0.006, 0)], [width * 0.86, width * 0.66, width * 0.18], 10, flat=thick / width * 1.15)
    # Two straps go up to the belt, one from the mouth and one from a hand below it.
    R = frame(aim, edge).T; belt = V(0, first + 0.02, 0) + R @ V(0.050, 0.085, 0.045)
    for y in (first + 0.035, first + 0.035 + 0.17 * min(1, last)): a = V(0, y, 0); m = (a + belt) / 2 + R @ V(-0.012, -0.012, 0); t.tube('leather', [(0, y - 0.011, 0), (0, y, 0), (0, y + 0.011, 0)], np.array([1.10, 1.14, 1.10]) * width, 12, flat=thick / width * 1.1, caps=False); t.tube('leather', [a, m, belt], 0.011, 6, flat=0.3, across=R @ V(0, 0, 1))
    t.save(name)


def rings():
    # What holds an axe and a crossbow to the strap across the back: a loop round the haft, and one for the head to rest on.
    t = Thing(); t.tube('leather', [(0, 0.10, 0), (0, 0.125, 0), (0, 0.15, 0)], [0.026, 0.028, 0.026], 10, caps=False); t.tube('iron', [(math.cos(a) * 0.030, 0.36, math.sin(a) * 0.030) for a in np.linspace(0, TAU, 13)], 0.004, 5, across=(0, 1, 0), caps=False); t.tube('leather', [(0, 0.14, 0.0), (0, 0.25, 0.004), (0, 0.36, 0)], [0.012, 0.012, 0.012], 6, flat=0.3); t.save('axe_loop')
    t = Thing(); t.tube('leather', [(0, 0.06, 0), (0, 0.085, 0), (0, 0.11, 0)], [0.037, 0.040, 0.037], 10, caps=False); t.save('bow_loop')


def straps():
    """A strap from the right shoulder to the ribs on the left, drawn taut over the clothes that each of the callings wears."""
    import ufbx
    rigs = json.loads((BASE / 'Art/Characters/rigs.json').read_text())
    for who in ('soldier', 'merchant', 'farmer', 'cook', 'professor', 'veteran'):
        s = ufbx.load_file(str(BASE / f'Art/Characters/{who}.fbx')); m = s.meshes[0]; P = np.array([(-v.x, v.y, v.z) for v in m.vertices]); names = [j[0] for j in rigs[who]['joints']]; own = np.zeros(len(P))
        for c in m.skin_deformers[0].clusters:
            if any(k in c.bone_node.name for k in ('Arm', 'Hand', 'Head', 'Hat', 'neck', 'Leg')): own[np.array(c.vertices, int)] += np.array(c.weights)
        if who == 'veteran':  # His back is a few large triangles with hardly a corner under the strap, so their faces are measured as well.
            T = np.array(m.vertex_indices, int).reshape(-1, 3); g = [(a / 9, b / 9, (9 - a - b) / 9) for a in range(10) for b in range(10 - a)]; P, own = (np.concatenate([sum(X[T[:, k]] * w[k] for k in range(3)) for w in g]) for X in (P, own))
        at = {j[0]: np.array(j[2:5]) for j in rigs[who]['joints']}; tall = rigs[who]['height']; mid = V(at['Spine'][0], 0.735 * tall, at['Spine'][2]); along = unit(V(0.62, 0.78, 0)); n = unit(np.cross(along, [0, 0, 1])); Q = P[(own < (0.35 if who != 'veteran' else 0.8)) & (np.abs((P - mid) @ n) < 0.022)]; q = np.stack([(Q - mid) @ along, (Q - mid)[:, 2]], 1); q = q[(np.abs(q[:, 0]) < (0.17 if who != 'veteran' else 0.185) * tall)]
        pts = sorted(map(tuple, q)); turn = lambda o, a, b: (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0]); hull = []
        for run in (pts, pts[::-1]):
            h = []
            for p in run:
                while len(h) > 1 and turn(h[-2], h[-1], p) <= 0: h.pop()
                h.append(p)
            hull += h[:-1]
        H = np.array(hull); H = np.concatenate([H, H[:1]]); d = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(H, axis=0), axis=1))]); u = np.linspace(0, d[-1], 41)[:-1]; ring = np.stack([np.interp(u, d, H[:, k]) for k in range(2)], 1)
        for _ in range(3): ring = ring * 0.5 + (np.roll(ring, 1, 0) + np.roll(ring, -1, 0)) * 0.25
        if who == 'veteran':  # Rounded off like that it would sink into his shoulder and his ribs. No cloth may stand out over it.
            hub = ring.mean(0); polar = lambda X: (np.arctan2(*(X - hub).T), np.linalg.norm(X - hub, axis=1)); (a, far), (b, wide) = polar(ring), polar(q); near = np.abs((a[:, None] - b + np.pi) % (2 * np.pi) - np.pi) < 0.10; need = np.array([wide[m].max() if m.any() else 0 for m in near]); far2 = np.maximum(far, need + 0.003); far2 = np.maximum(far2, (np.roll(far2, 1) + np.roll(far2, -1)) / 2); ring = hub + (ring - hub) * (far2 / far)[:, None]
        out = ring - ring.mean(0); out /= np.linalg.norm(out, axis=1, keepdims=True); t = Thing(); k = len(ring); w, thick = 0.021, 0.005; X = lambda r, side: mid + along * r[0] + V(0, 0, 1) * r[1] + n * side
        rows = [[X(ring[i] + out[i] * 0.004, -w) for i in range(k)], [X(ring[i] + out[i] * (0.006 + thick), -w) for i in range(k)], [X(ring[i] + out[i] * (0.006 + thick), w) for i in range(k)], [X(ring[i] + out[i] * 0.004, w) for i in range(k)]]; O = [along * o[0] + V(0, 0, 1) * o[1] for o in out]
        for a, b, no in ((0, 1, -n), (1, 2, None), (2, 3, n)):
            for i in range(k): j = (i + 1) % k; ns = [no] * 4 if no is not None else [O[i], O[j], O[j], O[i]]; t.add('leather', [rows[a][i], rows[a][j], rows[b][j], rows[b][i]], ns, [(i / 4, 0), ((i + 1) / 4, 0), ((i + 1) / 4, 1), (i / 4, 1)], [(0, 1, 2), (0, 2, 3)], (0.8, 0.76, 0.72))
        # The buckle sits on the breast.
        i = int(np.argmax(ring[:, 1] - np.abs(ring[:, 0] + 0.02))); c = X(ring[i] + out[i] * 0.014, 0); e1, e2 = unit(X(ring[(i + 1) % k], 0) - X(ring[i - 1], 0)), n; loop = [c + e1 * 0.024 * a + e2 * 0.028 * b for a, b in ((-1, -1), (1, -1), (1, 1), (-1, 1), (-1, -1))]; t.tube('iron', loop, 0.004, 5, caps=False); t.save(f'strap_{who}')


if __name__ == '__main__':
    tools(); burdens(); small(); cart(); rings(); straps()
    sheath('scabbard', (-0.30, -0.72, -0.62), (0, -0.65, 0.75), 0.122, 0.955, 0.034, 0.0135); sheath('knife_sheath', (-0.12, -0.86, -0.5), (0, -0.5, 0.86), 0.072, 0.425, 0.027, 0.0125)
