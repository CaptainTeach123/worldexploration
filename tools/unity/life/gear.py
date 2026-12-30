"""
Makes what the crowd, the funeral and the penitents carry and wear, in the same way and into the same folder as tools/unity/gear.py.
    python tools/unity/life/gear.py
Needs numpy. Things for the hand have their grip at the origin, and long ones point along +Y. Things for the head have the joint of the
head at the origin and look along +Z. They are made for the body "hunter", whose own hood they cover. A coffin lies along Z with its middle at the origin.
"""
import math, sys
from pathlib import Path
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import gear
from gear import TAU, Thing, V, unit

rng = np.random.default_rng(23)


def shell(t, mat, rows, colour, sides=18, lump=0.0, cut=None):
    """Rings of an oval, from below: (half width, half depth, height, how far ahead). `cut` leaves out faces."""
    P, N = [], []
    for i, (w, d, y, z) in enumerate(rows):
        for k in range(sides + 1):
            a = k * TAU / sides; r = 1 + lump * math.sin(a * 5 + i * 1.3) * (1 - i / len(rows)); P.append(V(math.sin(a) * w * r, y, z + math.cos(a) * d * r))
    w = sides + 1; P = np.array(P); N = np.zeros_like(P); F = []
    for i in range(len(rows) - 1):
        for k in range(sides):
            if cut and cut(i, k): continue
            a = i * w + k; F += [(a, a + 1, a + w), (a + 1, a + w + 1, a + w)]
    for a, b, c in F:
        n = np.cross(P[c] - P[a], P[b] - P[a]); mid = (P[a] + P[b] + P[c]) / 3; n = n if n @ V(mid[0], 0.01, mid[2] - rows[0][3]) > 0 else -n
        for q in (a, b, c): N[q] += n
    for i in range(len(rows)): N[i * w] += N[i * w + sides]; N[i * w + sides] = N[i * w]
    N = np.array([unit(n) if np.linalg.norm(n) > 1e-9 else V(0, 1, 0) for n in N]); return t.add(mat, P, N, [(k / sides * 3, i * 0.4) for i in range(len(rows)) for k in range(sides + 1)], F, colour)


def heads():
    ash = (1.05, 1.02, 1.0)
    # A penitent's hood: a cape over the shoulders, no face, two holes, and a point that has begun to lean.
    t = Thing(); rows = [(0.235, 0.205, -0.175, -0.030), (0.215, 0.185, -0.100, -0.030), (0.172, 0.180, -0.030, -0.030), (0.160, 0.185, 0.060, -0.028), (0.158, 0.184, 0.140, -0.028), (0.150, 0.172, 0.215, -0.032), (0.128, 0.144, 0.300, -0.040), (0.098, 0.108, 0.420, -0.052), (0.066, 0.072, 0.560, -0.072), (0.034, 0.038, 0.700, -0.100), (0.004, 0.004, 0.800, -0.130)]
    shell(t, 'cloth', rows, ash, 20, 0.035)
    for s in (-1, 1): t.ball('leather', (s * 0.045, 0.150, 0.143), (0.022, 0.014, 0.012), (0.12, 0.12, 0.12), 5, 8)
    t.tube('leather', [(math.sin(a) * 0.171, 0.012, -0.030 + math.cos(a) * 0.182) for a in np.linspace(0, TAU, 21)], 0.007, 6, across=(0, 1, 0), caps=False, colour=(1.6, 1.4, 1.2)); t.save('capirote')
    # The physician: waxed hood, a beak of sewn leather, glass eyes, and a flat black hat above it all.
    t = Thing(); black = (0.55, 0.52, 0.5); rows = [(0.215, 0.190, -0.150, -0.030), (0.180, 0.182, -0.060, -0.030), (0.160, 0.184, 0.040, -0.028), (0.156, 0.182, 0.150, -0.028), (0.146, 0.168, 0.225, -0.032), (0.100, 0.116, 0.285, -0.036), (0.010, 0.010, 0.300, -0.036)]; shell(t, 'leather', rows, black, 18, 0.02)
    t.tube('leather', [(0, 0.120, 0.090), (0, 0.112, 0.170), (0, 0.090, 0.235), (0, 0.052, 0.300), (0, 0.000, 0.352), (0, -0.030, 0.368)], [0.075, 0.068, 0.050, 0.034, 0.016, 0.003], 10, colour=(2.5, 2.1, 1.7)); t.tube('leather', [(0, 0.190, 0.150), (0, 0.176, 0.205), (0, 0.140, 0.265), (0, 0.085, 0.322)], [0.007, 0.006, 0.005, 0.003], 5, colour=(0.8, 0.7, 0.6))
    for s in (-1, 1): t.tube('iron', [(s * 0.058, 0.168, 0.128), (s * 0.062, 0.171, 0.150), (s * 0.063, 0.172, 0.158)], [0.034, 0.034, 0.026], 12); t.ball('water', (s * 0.062, 0.171, 0.152), (0.025, 0.025, 0.010), (6, 6, 6), 5, 10)
    brim = [(0.185, 0.205, 0.222, -0.030), (0.330, 0.350, 0.205, -0.030), (0.335, 0.355, 0.213, -0.030), (0.180, 0.200, 0.240, -0.030)]; shell(t, 'cloth', brim, (0.16, 0.16, 0.18), 22); crown = [(0.176, 0.196, 0.225, -0.030), (0.168, 0.188, 0.300, -0.030), (0.140, 0.158, 0.330, -0.030), (0.004, 0.004, 0.336, -0.030)]; shell(t, 'cloth', crown, (0.17, 0.17, 0.19), 20); t.save('beak')


def women():
    """What women of the crowd wear over the white cloth that belongs to their body, so that not all of them have the same head. For the body "townswoman"."""
    # The face looks out between the third row and the seventh, 54 degrees to either side.
    def wrapped(name, rows, colour, first, last, sides=20):
        t = Thing(); shell(t, 'cloth', rows, colour, sides, 0.03, cut=lambda i, k: first <= i < last and min(k, sides - 1 - k) < 3); rim = []
        for s in (-1, 1): rim.append([(s * math.sin(3 * TAU / sides) * w * 1.01, y, z + math.cos(3 * TAU / sides) * d * 1.01) for w, d, y, z in rows[first:last + 1]])
        top = [(math.sin(a) * rows[last][0] * 1.01, rows[last][2], rows[last][3] + math.cos(a) * rows[last][1] * 1.01) for a in np.linspace(-3 * TAU / sides, 3 * TAU / sides, 7)]
        t.tube('cloth', rim[0] + top[1:-1] + rim[1][::-1], 0.0075, 6, colour=tuple(c * 0.8 for c in colour)); return t
    # A black shawl drawn over the head and round the shoulders.
    rows = [(0.215, 0.160, -0.110, -0.042), (0.188, 0.152, -0.055, -0.045), (0.142, 0.142, 0.000, -0.030), (0.120, 0.132, 0.050, -0.006), (0.120, 0.130, 0.110, 0.000), (0.116, 0.126, 0.160, -0.002), (0.106, 0.116, 0.205, -0.006), (0.080, 0.090, 0.247, -0.010), (0.042, 0.048, 0.270, -0.014), (0.003, 0.003, 0.276, -0.016)]
    wrapped('shawl', rows, (0.24, 0.23, 0.27), 2, 6).save('shawl')
    # A kerchief the colour of rust, knotted at the nape.
    rows = [(0.112, 0.120, 0.020, -0.018), (0.117, 0.128, 0.060, -0.008), (0.119, 0.129, 0.110, -0.002), (0.115, 0.125, 0.160, -0.004), (0.104, 0.114, 0.205, -0.007), (0.078, 0.088, 0.244, -0.010), (0.040, 0.046, 0.264, -0.013), (0.003, 0.003, 0.270, -0.014)]
    t = wrapped('kerchief', rows, (0.95, 0.42, 0.24), 0, 4); t.ball('cloth', (0, 0.030, -0.142), (0.026, 0.020, 0.018), (0.85, 0.38, 0.22), 6, 9)
    for s in (-1, 1): t.tube('cloth', [(0, 0.028, -0.148), (s * 0.030, -0.010, -0.172), (s * 0.044, -0.070, -0.186)], [0.010, 0.024, 0.006], 6, flat=0.35, colour=(0.90, 0.40, 0.23))
    t.save('kerchief')
    # A hat of straw for those who work in the sun, when there is one. Its brim has been wet too often to be level.
    t = Thing(); sides = 24
    for lower in (0.0, 0.006): t.add('straw', *brim(sides, lower))
    crown = [(0.108, 0.118, 0.166, -0.004), (0.104, 0.114, 0.215, -0.004), (0.092, 0.102, 0.262, -0.004), (0.060, 0.068, 0.284, -0.004), (0.003, 0.003, 0.290, -0.004)]
    for i in range(len(crown) - 1): shell(t, 'straw', crown[i:i + 2], ((1.1, 1.05, 0.95), (0.9, 0.86, 0.78))[i % 2], 20)
    t.tube('leather', [(math.sin(a) * 0.110, 0.180, -0.004 + math.cos(a) * 0.120) for a in np.linspace(0, TAU, 21)], 0.0075, 6, across=(0, 1, 0), caps=False, colour=(0.8, 0.7, 0.7)); t.save('straw_hat')


def brim(sides, lower):
    P, N, U, F = [], [], [], []; rings = [(0.100, 0.000), (0.160, -0.006), (0.215, -0.020), (0.245, -0.034)]
    for r, (radius, y) in enumerate(rings):
        for k in range(sides + 1): a = k * TAU / sides; wave = 0.012 * math.sin(2 * a + 0.7) * r / 3; P.append((math.sin(a) * radius, 0.176 + y + wave - lower, -0.004 + math.cos(a) * radius * 1.04)); N.append(unit(V(math.sin(a) * 0.2, 1 if lower == 0 else -1, math.cos(a) * 0.2))); U.append((k / sides * 6, r))
    w = sides + 1
    for r in range(len(rings) - 1):
        for k in range(sides): a = r * w + k; F += [(a, a + 1, a + w), (a + 1, a + w + 1, a + w)]
    return P, N, U, F, (1.05, 1.0, 0.9)


def hands():
    t = Thing(); t.turned('timber', [(0.022, -0.030), (0.052, -0.016), (0.072, 0.018), (0.075, 0.028), (0.068, 0.026), (0.048, -0.004), (0.004, -0.014)], 14, (1.5, 1.4, 1.2)); t.disc('timber', -0.030, 0.022, -1)
    for x, z in ((0.012, 0.01), (-0.018, 0.016), (0.0, -0.02)): t.turned('iron', [(0.013, -0.012), (0.013, -0.008), (0.001, -0.008)], 9, (2.2, 1.9, 1.3), (x, 0, z))
    t.save('bowl')
    # Held by the handle, with the mouth hanging below the fist.
    t = Thing(); t.tube('timber', [(0, -0.055, 0), (0, 0, 0), (0, 0.055, 0)], [0.012, 0.015, 0.013], 8); t.turned('steel', [(0.062, -0.190), (0.058, -0.178), (0.040, -0.140), (0.034, -0.095), (0.026, -0.070), (0.010, -0.058)], 16, (1.1, 0.78, 0.36)); t.turned('steel', [(0.055, -0.186), (0.034, -0.110), (0.010, -0.085)], 12, (0.3, 0.2, 0.1)); t.tube('iron', [(0, -0.08, 0), (0.008, -0.185, 0)], [0.004, 0.010], 6); t.save('hand_bell')
    # Hangs from three chains. The hand holds the ring.
    t = Thing(); t.turned('steel', [(0.020, -0.720), (0.045, -0.700), (0.062, -0.660), (0.064, -0.635), (0.050, -0.600), (0.030, -0.575), (0.012, -0.550), (0.004, -0.535)], 14, (1.0, 0.76, 0.38)); t.turned('flame', [(0.034, -0.640), (0.040, -0.630), (0.034, -0.622)], 10, (0.3, 0.16, 0.08))
    for k in range(3): a = k * TAU / 3; t.tube('iron', [(math.sin(a) * 0.062, -0.635, math.cos(a) * 0.062), (math.sin(a) * 0.020, -0.30, math.cos(a) * 0.020), (0, -0.02, 0)], 0.0032, 5)
    t.tube('iron', [(math.sin(a) * 0.022, math.cos(a) * 0.022 - 0.004, 0) for a in np.linspace(0, TAU, 13)], 0.004, 5, across=(0, 0, 1), caps=False); t.save('censer')
    # A processional cross, tall enough to be seen above everybody, with a rag of black tied under it.
    t = gear.haft(Thing(), -1.05, 1.02, 0.017); t.tube('steel', [(0, 0.98, 0), (0, 1.02, 0), (0, 1.06, 0)], [0.022, 0.034, 0.020], 10, colour=(0.9, 0.7, 0.36)); t.box('timber', (0, 1.33, 0), (0.050, 0.56, 0.030), colour=(1.1, 1.0, 0.9)); t.box('timber', (0, 1.42, 0), (0.36, 0.050, 0.030), colour=(1.1, 1.0, 0.9))
    for p in ((0, 1.62, 0), (-0.19, 1.42, 0), (0.19, 1.42, 0)): t.ball('steel', p, (0.030, 0.030, 0.022), (0.95, 0.74, 0.38), 5, 8)
    for s in (-1, 1): t.tube('cloth', [(0, 1.08, 0.02), (s * 0.05, 0.98, 0.035), (s * 0.07, 0.78, 0.030), (s * 0.055, 0.60, 0.02)], [0.016, 0.034, 0.040, 0.012], 6, flat=0.2, colour=(0.12, 0.11, 0.13))
    t.save('procession_cross')
    # A stick for the old: a knob above the fist, a little bent, and worn at the end.
    t = Thing(); t.tube('timber', [(0, 0.12, 0), (0.004, -0.05, 0), (0.012, -0.36, 0.006), (0.002, -0.74, 0.008), (0, -1.12, 0)], [0.017, 0.016, 0.015, 0.014, 0.012], 8, colour=(1.2, 1.1, 1.0)); t.ball('timber', (0, 0.13, 0), (0.028, 0.030, 0.028), (1.3, 1.2, 1.0), 5, 8); t.save('cane')
    # Everything that somebody owns, in a blanket with four knots.
    t = Thing(); t.ball('cloth', (0, 0, 0), (0.20, 0.155, 0.165), (1.05, 0.80, 0.62), 9, 14); t.tube('leather', [(math.sin(a) * 0.205, math.cos(a) * 0.160, 0) for a in np.linspace(0, TAU, 19)], 0.007, 5, across=(0, 0, 1), caps=False); t.tube('leather', [(0, math.cos(a) * 0.160, math.sin(a) * 0.170) for a in np.linspace(0, TAU, 19)], 0.007, 5, across=(1, 0, 0), caps=False)
    for s in (-1, 1): t.tube('cloth', [(0, 0.145, 0), (s * 0.05, 0.195, 0.02), (s * 0.10, 0.185, 0.05)], [0.030, 0.026, 0.004], 6, flat=0.5, colour=(1.1, 0.85, 0.65))
    t.save('bundle')
    t = Thing(); t.tube('cloth', [(0, 0, -0.27), (0, 0.004, -0.22), (0, -0.012, -0.08), (0, -0.016, 0.08), (0, 0.002, 0.20), (0, 0.006, 0.235), (0, 0.004, 0.285)], [0.045, 0.125, 0.150, 0.146, 0.100, 0.030, 0.062], 12, flat=0.78, colour=(1.15, 0.95, 0.66)); t.tube('leather', [(0, 0.006, 0.226), (0, 0.006, 0.236), (0, 0.006, 0.246)], [0.034, 0.038, 0.034], 8, caps=False); t.save('sack')
    # Two carry it between them, so it is as long as an arm's reach on either side.
    t = Thing(); weave = lambda k: (0.75 + 0.35 * (k % 2),) * 3; rows = [(0.225, 0.155, -0.60, 0), (0.250, 0.175, -0.52, 0), (0.262, 0.185, -0.44, 0), (0.270, 0.190, -0.36, 0)]
    for k in range(3): shell(t, 'straw', [rows[k], tuple((a + b) / 2 + (0.007 if i < 2 else 0) for i, (a, b) in enumerate(zip(rows[k], rows[k + 1]))), rows[k + 1]], weave(k), 18)
    shell(t, 'cloth', [(0.262, 0.182, -0.385, 0), (0.18, 0.12, -0.335, 0), (0.01, 0.01, -0.320, 0)], (1.6, 1.55, 1.4), 16, 0.06)
    for s in (-1, 1): t.tube('straw', [(s * 0.255, -0.36, -0.10), (s * 0.300, -0.16, -0.055), (s * 0.310, -0.02, 0), (s * 0.300, -0.16, 0.055), (s * 0.255, -0.36, 0.10)], 0.011, 6, colour=(0.7,) * 3)
    t.save('hamper')
    # Dragged by its end: from the hand to the ground, and a good way along it.
    t = Thing(); line = [V(0, 0.0, 0), V(0, -0.24, -0.03), V(0.01, -0.50, -0.12), V(0.0, -0.70, -0.30), V(-0.02, -0.775, -0.52), V(0.02, -0.79, -0.80), V(-0.03, -0.79, -1.10), V(0.02, -0.79, -1.40)]; L = np.array(line); d = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(L, axis=0), axis=1))]); n = int(d[-1] / 0.056)
    for i in range(n):
        u = (i + 0.5) / n * d[-1]; at = V(*(np.interp(u, d, L[:, k]) for k in range(3))); way = unit(V(*(np.interp(min(u + 0.03, d[-1]), d, L[:, k]) for k in range(3))) - V(*(np.interp(max(u - 0.03, 0), d, L[:, k]) for k in range(3)))); side = unit(np.cross(way, V(1, 0, 0) if i % 2 else V(0.01, 1, 0.3))); t.tube('iron', [at + way * math.cos(a) * 0.036 + side * math.sin(a) * 0.017 for a in np.linspace(0, TAU, 9)], 0.0055, 4, across=np.cross(way, side), caps=False)
    t.ball('iron', (0.02, -0.765, -1.47), 0.055, (0.8, 0.8, 0.8), 6, 9); t.save('chain')
    t = Thing(); t.box('timber', (0, 0, 0), (0.028, 0.20, 0.050), colour=(1.3, 1.2, 1.0)); [t.box('straw', (x, 0.0 + y, 0.036), (0.012, 0.014, 0.026), colour=(1.2, 1.1, 0.9)) for x in (-0.007, 0.007) for y in np.linspace(-0.085, 0.085, 7)]; t.save('brush')
    t = Thing(); t.tube('timber', [(0, -0.20, 0), (0, 0.10, 0), (0, 0.52, 0)], [0.018, 0.015, 0.017], 8); t.tube('iron', [(0, 0.50, -0.070), (0, 0.50, 0.0), (0, 0.505, 0.080), (0, 0.50, 0.150)], [0.030, 0.034, 0.030, 0.004], 8, flat=1.3, across=(1, 0, 0)); t.save('maul')
    t = Thing(); t.box('steel', (0, 0.36, 0), (0.0016, 0.56, 0.085)); t.box('timber', (0, 0.03, 0), (0.024, 0.13, 0.095), colour=(1.3, 1.1, 0.9)); t.save('saw')
    # What a mother carries when it is not bread: the smallest of them all, wrapped against her shoulder.
    t = Thing(); t.tube('cloth', [(0, -0.17, 0), (0, -0.13, 0.01), (0, 0.0, 0.015), (0, 0.10, 0.005), (0, 0.15, 0)], [0.030, 0.075, 0.098, 0.090, 0.055], 12, flat=0.85, colour=(1.75, 1.65, 1.45)); t.ball('page', (0, 0.175, 0.020), (0.058, 0.066, 0.060), (1.25, 0.86, 0.72), 8, 10); t.tube('cloth', [(0, 0.12, -0.012), (0, 0.19, -0.022), (0, 0.235, -0.010)], [0.074, 0.070, 0.028], 10, colour=(1.8, 1.7, 1.5)); t.save('infant')


def coffins():
    # Six-sided and narrow at the feet, on two bars. The head goes first, towards +Z, and a black cloth with a pale cross lies over it.
    t = Thing(); plan = [(-0.15, -0.95), (0.15, -0.95), (0.27, 0.45), (0.17, 0.95), (-0.17, 0.95), (-0.27, 0.45)]
    def prism(mat, poly, y0, y1, colour):
        n = len(poly)
        for i in range(n):
            a, b = poly[i], poly[(i + 1) % n]; out = unit(V(b[1] - a[1], 0, a[0] - b[0])); out = out if out @ V((a[0] + b[0]) / 2, 0, (a[1] + b[1]) / 2) > 0 else -out; w = math.dist(a, b); t.add(mat, [(a[0], y0, a[1]), (b[0], y0, b[1]), (b[0], y1, b[1]), (a[0], y1, a[1])], [out] * 4, [(0, 0), (w * 3, 0), (w * 3, y1 * 3), (0, y1 * 3)], [(0, 1, 2), (0, 2, 3)], colour)
        for y, s in ((y0, -1), (y1, 1)): t.add(mat, [(x, y, z) for x, z in poly] + [(0, y, 0)], [(0, s, 0)] * (n + 1), [(x * 3, z * 3) for x, z in poly] + [(0, 0)], [(i, (i + 1) % n, n) for i in range(n)], colour)
    prism('timber', plan, 0.05, 0.36, (1.25, 1.1, 0.95)); prism('timber', [(x * 1.06, z * 1.02) for x, z in plan], 0.36, 0.405, (1.05, 0.92, 0.8))
    # The cloth follows the box and hangs unevenly.
    rows, cols = 13, 9; P = []
    for i in range(rows):
        z = -0.62 + 1.30 * i / (rows - 1); w = np.interp(z, [-0.95, 0.45, 0.95], [0.165, 0.292, 0.185])
        for k in range(cols):
            u = k / (cols - 1) * 2 - 1; a = abs(u) * (w + 0.22 + 0.03 * math.sin(i * 1.1 + (2 if u > 0 else 0))); x, y = (a, 0.412) if a < w else (w + 0.012 + 0.012 * math.sin(i * 1.9 + k), 0.412 - (a - w)); P.append(V(math.copysign(x, u) if u else 0, y, z))
    P = np.array(P); F = [q for i in range(rows - 1) for k in range(cols - 1) for q in ((i * cols + k, i * cols + k + 1, (i + 1) * cols + k), (i * cols + k + 1, (i + 1) * cols + k + 1, (i + 1) * cols + k))]; N = np.array([V(np.sign(p[0]) * (1 if p[1] < 0.40 else 0.15), 0.1 if p[1] < 0.40 else 1, 0) for p in P]); N = np.array([unit(n) for n in N]); t.add('cloth', P, N, [(p[0] * 3, p[2] * 3) for p in P], F, (0.13, 0.115, 0.135))
    t.box('cloth', (0, 0.417, 0.05), (0.075, 0.006, 1.24), colour=(1.7, 1.6, 1.35)); t.box('cloth', (0, 0.4175, 0.32), (0.44, 0.006, 0.075), colour=(1.7, 1.6, 1.35))
    for z in (-0.60, 0.60): t.tube('timber', [(-0.48, 0.02, z), (0, 0.028, z), (0.48, 0.02, z)], 0.024, 7, colour=(0.9, 0.85, 0.8))
    for i in range(9): a = i * 2.399; r = 0.05 + 0.012 * i; c = V(math.cos(a) * r, 0.430, 0.66 + math.sin(a) * r * 0.8 - 0.06); t.ball('page', c, (0.022, 0.012, 0.022), (1.2, 1.18, 1.15), 4, 7); t.tube('leaf', [c, c + V(math.cos(a) * 0.05, -0.006, math.sin(a) * 0.05)], [0.004, 0.002], 4)
    t.save('coffin')


if __name__ == '__main__': heads(); women(); hands(); coffins()
