"""
Reads every exported file back and checks it: sizes, winding, handedness, references and motion.
    python tools/unity/check.py
Needs `pip install numpy pillow ufbx`. ufbx is a reader that shares no code with the exporter that wrote the FBX files.
"""
import json, sys, zlib
import numpy as np
from PIL import Image
import lnm
from lnm import BASE

bad = []; say = lambda ok, text: bad.append(text) if not ok else None
cat = lnm.catalog(); names = {c['name'] for c in cat}; mats = lnm.materials()['materials']
CARDS = ('beam', 'cloth', 'flame'); worst = []; total = 0
for c in cat:
    head, lods = lnm.read(BASE / 'Art/Meshes' / c['file']); total += len(lods[0].i)
    for k, m in enumerate(lods):
        say(np.isfinite(m.p).all() and np.isfinite(m.uv).all(), f'{c["name"]} not finite'); say(m.i.max() < len(m.p), f'{c["name"]} index range')
        a, b, d = (m.p[m.i[:, q]] for q in range(3)); face = np.cross(b - a, d - a); area = np.linalg.norm(face, axis=1)
        for p in m.parts:
            say(p['material'] in mats, f'{c["name"]} unknown material {p["material"]}')
            s = slice(p['indexStart'] // 3, (p['indexStart'] + p['indexCount']) // 3); mean = m.n[m.i[s]].mean(1); w = area[s]; agree = w[(face[s] * mean).sum(1) > 0].sum() / max(w.sum(), 1e-9)
            if not p['material'].startswith(CARDS) and w.sum() > 0.01: worst.append((agree, c['name'], k, p['material']))
worst.sort(); print(len(cat), 'meshes,', total, 'triangles at level 0; least agreement of winding and normals:', [(round(float(a), 3), *r) for a, *r in worst[:6]]); say(worst[0][0] > 0.85, 'winding')

w = json.loads((BASE / 'World/world.json').read_text()); T = w['terrain']; H = {}
for x in range(T['columns']):
    for z in range(T['rows']):
        f = BASE / 'World' / f'Terrain/height_{x}_{z:02}.bytes'; h = np.frombuffer(f.read_bytes(), '<u2').reshape(T['heightSamples'], -1); H[x, z] = h / 65535 * T['heightSpan'] + T['heightBase']
        say(Image.open(BASE / 'World' / f'Terrain/ground_{x}_{z:02}.png').size == (T['groundTexels'],) * 2, f'ground {x} {z}')
for (x, z), h in H.items():
    if (x + 1, z) in H: say((h[:, -1] == H[x + 1, z][:, 0]).all(), f'seam {x} {z}')
    if (x, z + 1) in H: say((h[-1] == H[x, z + 1][0]).all(), f'seam {x} {z}')


def ground(p):
    """Height by bilinear reading of the tiles, as Unity Terrain does."""
    X, Z = p[0] - T['origin'][0], p[2] - T['origin'][1]; k = (int(X // T['tile']), int(Z // T['tile'])); h = H[k]; u, v = X - k[0] * T['tile'], Z - k[1] * T['tile']; i, j = int(u), int(v); f, g = u - i, v - j
    return (h[j, i] * (1 - f) + h[j, i + 1] * f) * (1 - g) + (h[j + 1, i] * (1 - f) + h[j + 1, i + 1] * f) * g


off = {k: max(abs(ground(q['position']) - q['position'][1]) for q in w[k]) for k in ('territories', 'clues', 'gather')}
off['people'] = max(abs(ground(q['position']) - q['position'][1]) for q in w['people']); off['road'] = max(abs(ground(p) - p[1]) for p in w['road']['points'] if abs(p[2] - w['bridge']['position'][2]) > 40 and p[2] < -120)
print('largest distance from the ground in metres', {k: round(float(v), 3) for k, v in off.items()}); say(max(off.values()) < 0.6, 'things float')
P = json.loads((BASE / 'World/placements.json').read_text())['placements']; C = json.loads((BASE / 'World/colliders.json').read_text())['colliders']
for p in P: say(p['mesh'] in names, f'placement without mesh {p["mesh"]}')
# A collider must enclose the ground floor of its mesh, since upper floors lean out over the street: this fails when a turn or a mirror is wrong.
box = {}; first = set()
for c in C:
    p = P[c['placement']]
    # The first solid of a house is the house. Those after it follow posts and awnings that stand clear of the wall.
    if p['kind'] != 'house' or c['placement'] in first: continue
    first.add(c['placement'])
    head, lods = box.setdefault(p['mesh'], lnm.read(BASE / 'Art/Meshes/Buildings' / f'{p["mesh"]}.lnm')); a = np.radians(p['yaw']); q = lods[-1].p * p['scale']; q = np.column_stack([q[:, 0] * np.cos(a) + q[:, 2] * np.sin(a), q[:, 1], -q[:, 0] * np.sin(a) + q[:, 2] * np.cos(a)]) + p['position']; q = q[lods[-1].p[:, 1] < 2.2]
    a = np.radians(c['yaw']); d = q - c['centre']; x = d[:, 0] * np.cos(a) - d[:, 2] * np.sin(a); z = d[:, 0] * np.sin(a) + d[:, 2] * np.cos(a); s = np.array(c['size']) / 2
    share = ((np.abs(x) < s[0] + 0.7) & (np.abs(z) < s[2] + 0.9)).mean(); say(share > 0.93, f'{p["mesh"]} leaves its collider ({share:.2f})')
I = json.loads((BASE / 'World/instances.json').read_text()); t = np.fromfile(BASE / 'World/trees.bytes', dtype=[('p', '<f4', 3), ('yaw', '<f4'), ('s', '<f4'), ('h', '<f4'), ('mesh', '<u2'), ('tint', '<u2')]); say(t['mesh'].max() < len(I['trees']['meshes']), 'tree mesh'); say(len(t) == sum(q['count'] for q in I['trees']['tiles']), 'tree count')
gap = np.array([ground(p) - p[1] for p in t['p'][::97]]); print(len(t), 'trees, sunk into the ground by', gap.min().round(3), 'to', gap.max().round(3)); say(np.mean(gap < -0.5) < 0.002 and gap.min() > -2, 'trees float')  # 61 of 182,000 stand on cliffs far from the road
say(set(I['trees']['meshes'] + I['undergrowth']['meshes']) <= names, 'instance meshes'); plants = 0
for q in I['undergrowth']['tiles']:
    d = zlib.decompress((BASE / 'World' / I['undergrowth']['files'].replace('{tile}', q['tile'])).read_bytes(), -15); say(len(d) == q['count'] * 14, f'plants {q["tile"]}'); plants += q['count']; n = q['count']; x, z = map(int, q['tile'].split('_')); u = np.frombuffer(d[:10 * n], '<u2').reshape(5, n); say(d[12 * n:13 * n] and max(d[12 * n:13 * n]) < len(I['undergrowth']['meshes']), 'plant mesh')
    e = [abs(ground((T['origin'][0] + (x + a / 65535) * T['tile'] - 1e-6, 0, T['origin'][1] + (z + c / 65535) * T['tile'] - 1e-6)) - (b / 65535 * T['heightSpan'] + T['heightBase'])) for a, b, c in u[:3, ::499].T]; say(np.percentile(e, 98) < 0.4, f'plants of {q["tile"]} float')
print(plants, 'plants,', len(P), 'placements,', len(C), 'colliders')

for m, d in mats.items():
    for k in ('base', 'normal', 'mask', 'height'):
        if d.get(k): say((BASE / 'Art' / d[k]).exists(), f'{m}: {d[k]} is missing')

import ufbx
A = json.loads((BASE / 'Art/Characters/avatars.json').read_text()); M = json.loads((BASE / 'Art/Characters/motion.json').read_text()); v3 = lambda v: np.array([v.x, v.y, v.z])
for n, d in A['characters'].items():
    s = ufbx.load_file(str(BASE / 'Art/Characters' / d['file'])); g = s.meshes[0]; p = np.array([v3(v) for v in g.vertices]); by = {q.name: q for q in s.nodes}; say(abs(s.settings.unit_meters - 1) < 1e-6 and v3(by['Armature'].local_transform.scale).max() == 1, f'{n} scale')
    left = 'LeftHand' if d['rig'] == 'Humanoid' or n == 'crawler' else 'ForePawL'; x = by[left].node_to_world; say(x.c3.x > 0, f'{n}: left must be +x in the file, which Unity turns to -x'); print(n, 'height', p[:, 1].max().round(3), 'triangles', g.num_triangles, 'materials', [q.name for q in s.materials], 'bones', len(s.skin_clusters)); say([q.name for q in s.materials] == d['materials'], f'{n} materials'); say(abs(p[:, 1].min()) < 0.03, f'{n} does not stand on the ground')
# Skeletons and clips as the motion system reads them must be those of the FBX files.
RIGS = json.loads((BASE / 'Art/Characters/rigs.json').read_text()); say(set(RIGS) == set(A['characters']), 'rigs.json lists other characters than avatars.json')
for n, d in RIGS.items():
    s = ufbx.load_file(str(BASE / f'Art/Characters/{n}.fbx')); by = {q.name: q for q in s.nodes}; far = max(np.abs(v3(by[j[0]].node_to_world.c3) * [-1, 1, 1] - j[2:5]).max() for j in d['joints']); say(far < 1e-3, f'{n}: a joint of rigs.json is {far:.3f} m from its place in the FBX'); moved = {c.bone_node.name for c in s.meshes[0].skin_deformers[0].clusters if c.num_weights}
    idle = [d['joints'][i][0] for c in d['chains'] if c['loop'] is not None for i in c['joints'][:1] if d['joints'][i][0] not in moved]; say(not idle, f'{n}: cloth without a skin: {idle}')
raw = (BASE / 'Art/Characters/motion.bytes').read_bytes(); say(raw[:4] == b'LNMO' and all(k.encode() in raw for k in M['clips']), 'motion.bytes lacks a clip'); say(len(raw) < 2e6, 'motion.bytes is too large')
for n, d in {**M['clips'], **{f'hound_{k}': v for k, v in M['hound'].items()}}.items():
    s = ufbx.load_file(str(BASE.parents[2] / d['file'])); a = s.anim_stacks[0]; say(not len(s.meshes), f'{n} has a mesh'); say(abs(a.time_end - a.time_begin - d['seconds']) < 0.002, f'{n} lasts {a.time_end - a.time_begin} instead of {d["seconds"]}')
print(len(M['clips']) + len(M['hound']), 'clips'); size = sum(f.stat().st_size for f in BASE.rglob('*') if f.is_file()); big = max((f.stat().st_size, f.name) for f in BASE.rglob('*') if f.is_file()); print(f'{size / 1e6:.0f} MB in total, largest file {big[0] / 1e6:.1f} MB ({big[1]})'); say(size < 320e6 and big[0] < 50e6, 'too large')
print('\n'.join(['FAILED', *bad[:40]]) if bad else 'All checks passed'); sys.exit(bool(bad))
