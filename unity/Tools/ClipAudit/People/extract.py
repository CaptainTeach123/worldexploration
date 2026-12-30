"""
Reads the skinned meshes out of the FBX files, and the gear out of the .lnm files, into plain arrays in Unity space.
    python extract.py <work folder>
Needs `pip install bpy numpy`. A file is read again only when it has changed.
"""
import hashlib, json, os, sys
from pathlib import Path
import numpy as np
ROOT = Path(__file__).resolve().parents[4]; ART = Path(os.environ.get('CLIP_ART', ROOT / 'unity/Assets/LongNight')) / 'Art'
sys.path.insert(0, str(ROOT / 'tools/unity'))
OUT = Path(sys.argv[1]) / 'mesh'; OUT.mkdir(parents=True, exist_ok=True)
rigs = json.loads((ART / 'Characters/rigs.json').read_text()); facts = json.loads((ART / 'Characters/avatars.json').read_text())['characters']


def stale(target, *sources):
    h = hashlib.sha1(b'3' + b''.join(Path(s).read_bytes() for s in sources)).hexdigest(); mark = target.with_suffix('.sha')
    if target.exists() and mark.exists() and mark.read_text() == h: return False
    mark.write_text(h); return True


def person(name):
    import bpy
    bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=str(ART / f'Characters/{name}.fbx'), use_custom_normals=False)
    o = next(o for o in bpy.data.objects if o.type == 'MESH'); arm = next(a for a in bpy.data.objects if a.type == 'ARMATURE'); m = o.data; n = len(m.vertices)
    p = np.empty(n * 3); m.vertices.foreach_get('co', p); W = np.array(o.matrix_world); p = p.reshape(-1, 3) @ W[:3, :3].T + W[:3, 3]
    m.calc_loop_triangles(); T = len(m.loop_triangles); t = np.empty(T * 3, 'i4'); m.loop_triangles.foreach_get('vertices', t); l = np.empty(T * 3, 'i4'); m.loop_triangles.foreach_get('loops', l); mat = np.empty(T, 'i4'); m.loop_triangles.foreach_get('material_index', mat)
    uv = np.empty(len(m.loops) * 2); m.uv_layers[0].data.foreach_get('uv', uv); uv = uv.reshape(-1, 2)[l].reshape(-1, 3, 2)
    joints = [j[0] for j in rigs[name]['joints']]; J = np.zeros((n, 4), 'i4'); w = np.zeros((n, 4)); group = {g.index: joints.index(g.name) for g in o.vertex_groups}
    for v in m.vertices:
        g = sorted(((e.weight, group[e.group]) for e in v.groups if e.weight > 0), reverse=True)[:4]
        for k, (a, j) in enumerate(g): J[v.index, k] = j; w[v.index, k] = a
    w /= w.sum(1, keepdims=True)
    # Blender is +Z up and faces -Y here. Unity: x = -x of the file, y up, z ahead.
    B = np.stack([-p[:, 0], p[:, 2], -p[:, 1]], 1); head = np.array(arm.matrix_world @ arm.data.bones[joints[0]].head_local); want = np.array(rigs[name]['joints'][0][2:5])
    if np.abs(np.array([-head[0], head[2], -head[1]]) - want).max() > 2e-3: raise SystemExit(f'{name}: the FBX and rigs.json disagree on the hips: {head} {want}')
    # Mirroring x turned every triangle over.
    np.savez(OUT / f'{name}.npz', P=B, F=t.reshape(-1, 3)[:, ::-1], UV=uv[:, ::-1], M=mat, J=J, W=w, joints=np.array(joints), parent=np.array([j[1] for j in rigs[name]['joints']]), rest=np.array([j[2:9] for j in rigs[name]['joints']], float), height=rigs[name]['height'], materials=np.array(facts[name]['materials']))
    print(name, n, 'points', T, 'triangles', 'box', B.min(0).round(2), B.max(0).round(2))


for name in rigs:
    f = ART / f'Characters/{name}.fbx'
    if f.exists() and stale(OUT / f'{name}.npz', f, ART / 'Characters/rigs.json'): person(name)
import lnm
for f in sorted([*(ART / 'Meshes/Gear').glob('*.lnm'), *(ART / 'Characters/Gear').glob('*.lnm')]):
    if not stale(OUT / f'gear_{f.stem}.npz', f): continue
    head, lods = lnm.read(f); m = lods[0]
    key, first, back = np.unique(np.round(m.p, 4), axis=0, return_index=True, return_inverse=True); F = back.reshape(-1)[m.i]; keep = (F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2])
    np.savez(OUT / f'gear_{f.stem}.npz', P=m.p[first], F=F[keep], C=m.c[first][:, :3], N=m.n[first], marks=json.dumps(head['marks']))
    print(f.stem, len(first), 'points', keep.sum(), 'triangles', np.array(head['boundsMin']).round(3), np.array(head['boundsSize']).round(3), head['marks'], [p['material'] for p in m.parts])


def crook():
    """The staff of the Antlered Saint, which GearStep.cs makes in the editor: a pole and the curl at its head."""
    line = [(np.sin(t * 9) * 0.010, -1.22 + 2.02 * t, np.cos(t * 7) * 0.008) for t in np.linspace(0, 1, 23)]; a = np.linspace(-0.2, 4.9, 27); r = np.linspace(0.15, 0.055, 27); line += [(0, 0.93 + np.sin(x) * q, 0.13 - np.cos(x) * q * 0.95) for x, q in zip(a, r)]; P, F = [], []
    for i, (p, q) in enumerate(zip(line, line[1:])):
        p, q = np.array(p), np.array(q); d = (q - p) / np.linalg.norm(q - p); u = np.cross(d, [1, 0, 0.1]); u /= np.linalg.norm(u); v = np.cross(d, u); w = 0.019 if i < 23 else 0.014; b = len(P)
        for k in range(6): o = (np.cos(k * np.pi / 3) * u + np.sin(k * np.pi / 3) * v) * w; P += [p + o, q + o]
        for k in range(6): x, y = b + 2 * k, b + 2 * ((k + 1) % 6); F += [(x, x + 1, y), (y, x + 1, y + 1)]
    np.savez(OUT / 'gear_crook.npz', P=np.array(P), F=np.array(F), C=np.full((len(P), 3), 0.3), N=np.zeros((len(P), 3)), marks='[]')


crook()
