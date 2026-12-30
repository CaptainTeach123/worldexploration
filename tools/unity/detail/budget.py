"""
Counts what the camera of the game would draw at a number of places: triangles, meshes and memory, from the exported files.
    python tools/unity/detail/budget.py
Numbers are an upper estimate for the widest zoom (28 m): everything in the frustum or able to throw a shadow into it, at the
level of detail that Editor/World/PrefabStep.cs gives it. Nothing here has been measured on a graphics card.
"""
import json, math, os, sys, zlib
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import lnm
from lnm import BASE

CAT = {c['name']: c for c in lnm.catalog()}; read = lambda f: json.loads((BASE / 'World' / f).read_text())
P = read('placements.json')['placements']; I = read('instances.json'); D = read('detail.json'); L = read('lights.json')['lights']; M = read('marks.json')['marks']
tr = np.fromfile(BASE / 'World/trees.bytes', dtype=[('p', '<f4', 3), ('yaw', '<f4'), ('s', '<f4'), ('h', '<f4'), ('mesh', '<u2'), ('tint', '<u2')])
w = read('world.json')['terrain']; DIST, PITCH, HALF, ASPECT = 28, math.radians(42), math.tan(math.radians(13)), 16 / 9
PLACES = {'The square': (5, -12), 'Main street, north': (0, -84), 'Main street, south': (0, -46), 'East street': (-60, -3), 'West street': (62, -3), 'South row': (0, 95), 'Outskirts': None, 'Toll bridge': (-48, -2060), 'Caravan camp': (213, -3300), 'Saint Veyr\'s': (-40, -4764)}
road = read('world.json')['road']; PLACES['Outskirts'] = tuple(road['points'][int(236 / road['spacing'])][::2])


def count(fx, fz, dist=DIST):
    worst = {}
    for turn in (-45, 45, 135, 225):
        a = math.radians(turn); back = np.array([math.sin(a) * math.cos(PITCH), math.sin(PITCH), math.cos(a) * math.cos(PITCH)]); fwd = -back; right = np.cross([0, 1, 0], fwd); right /= np.linalg.norm(right); up = np.cross(fwd, right); base = np.array([fx, 0, fz]); eye = base + back * dist
        def seen(p, r, h=0): v = np.array(p) - eye; z = v @ fwd; return z + r > 0 and abs(v @ right) < z * HALF * ASPECT + r and abs(v @ up) < z * HALF + r
        o = {'tris': 0, 'detail': 0, 'objects': 0, 'detailObjects': 0, 'pairs': set(), 'detailPairs': set(), 'shadow': 0}
        def add(name, p, scale, ground):
            c = CAT[name]; big = max(c['size']) * scale; q = (p[0], p[1] - ground + c['size'][1] * scale / 2, p[2]); d = math.dist(q, eye)
            if math.hypot(p[0] - fx, p[2] - fz) > 60 + big / 2: return
            level = next((l for l in c['lods'] if d < l['until'] * scale + big * 0.3), None)
            if level is None: return
            mine = c['group'] == 'Detail'
            if math.hypot(p[0] - fx, p[2] - fz) < 44 + big / 2: o['shadow'] += level['triangles'] * 1.6
            if not seen(q, big * 0.6): return
            o['tris'] += level['triangles']; o['objects'] += 1; o['pairs'] |= {(name, c['lods'].index(level), m) for m in c['materials']}
            if mine: o['detail'] += level['triangles']; o['detailObjects'] += 1; o['detailPairs'] |= {(name, c['lods'].index(level), m) for m in c['materials']}
        ground = min((p['position'][1] for p in P if math.hypot(p['position'][0] - fx, p['position'][2] - fz) < 40), default=0)
        for p in P: add(p['mesh'], p['position'], p['scale'], ground)
        near = tr[np.hypot(tr['p'][:, 0] - fx, tr['p'][:, 2] - fz) < 60]
        if near.size and not ground: ground = float(near['p'][:, 1].min())
        for q in near: add(I['trees']['meshes'][q['mesh']], tuple(map(float, q['p'])), float(q['s']), ground)
        kx, kz = int((fx - w['origin'][0]) // w['tile']), int((fz - w['origin'][1]) // w['tile']); f = BASE / 'World' / f'Undergrowth/plants_{kx}_{kz:02}.bytes'
        if f.exists():
            d = zlib.decompress(f.read_bytes(), -15); n = len(d) // 14; u = np.frombuffer(d[:10 * n], '<u2').reshape(5, n).astype('f8'); ms = np.frombuffer(d[12 * n:13 * n], 'u1'); x = w['origin'][0] + (kx + u[0] / 65535) * w['tile']; z = w['origin'][1] + (kz + u[2] / 65535) * w['tile']
            for i in np.flatnonzero(np.hypot(x - fx, z - fz) < 30): add(I['undergrowth']['meshes'][ms[i]], (x[i], ground, z[i]), u[4, i] / 1000, ground)
        if not worst or o['tris'] > worst['tris']: worst = o
    return worst


print(f"{'place':22}{'triangles':>11}{'of detail':>11}{'objects':>9}{'of detail':>11}{'mesh x material':>17}{'of detail':>11}{'shadow triangles':>18}{'stains':>8}{'wall marks':>12}{'lights':>8}{'alive':>7}")
for name, (x, z) in PLACES.items():
    o = count(x, z); near = lambda l, r: sum(math.hypot(q['position'][0] - x, q['position'][2] - z) < r for q in l)
    print(f"{name:22}{o['tris']:11,}{o['detail']:11,}{o['objects']:9}{o['detailObjects']:11}{len(o['pairs']):17}{len(o['detailPairs']):11}{int(o['shadow']):18,}{near(M, 30):8}{near(D['walls'], 30):12}{near(L, 42):8}{near(D['living'], 46):7}")
v = sum(l['vertices'] for c in CAT.values() if c['group'] == 'Detail' for l in c['lods']); i = sum(l['triangles'] for c in CAT.values() if c['group'] == 'Detail' for l in c['lods']); a = sum(l['vertices'] for c in CAT.values() for l in c['lods']); b = sum(l['triangles'] for c in CAT.values() for l in c['lods'])
print(f"Meshes in memory: {(a * 48 + b * 12) / 1e6:.0f} MB in all, {(v * 48 + i * 12) / 1e6:.1f} MB of them detail. New pictures: wall marks 2048 x 2048 (BC7, 5.6 MB) and a web 512 x 512 (0.35 MB).")
