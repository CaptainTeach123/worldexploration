"""
Writes characters and weapons in a plain form for the quick drawing of film strips in unity/Tests/Motion/Strips.
    python tools/unity/strip_mesh.py <folder> [character ...]
Needs `pip install numpy pillow ufbx`. Everything is read back from the FBX and LNM files that Unity gets.
"""
import json, math, os, sys
from pathlib import Path
import numpy as np
import ufbx
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lnm
from lnm import BASE

OUT = Path(sys.argv[1]); OUT.mkdir(parents=True, exist_ok=True); RIGS = json.loads((BASE / 'Art/Characters/rigs.json').read_text()); MATS = json.loads((BASE / 'Art/materials.json').read_text())['materials']


def write(name, P, F, U, C, J, W, texture):
    """Triangles without shared corners: place, picture coordinate, colour, four joints and their weights."""
    i = F.ravel(); n = len(i); t = np.zeros((512, 512, 3), 'u1') + 255
    if texture: t = np.asarray(Image.open(BASE / 'Art' / texture).convert('RGB').resize((512, 512), Image.LANCZOS))
    with open(OUT / f'{name}.mesh', 'wb') as f: f.write(np.array([n], '<i4').tobytes()); [f.write(a.tobytes()) for a in (P[i].astype('<f4'), U.astype('<f4'), C.astype('<f4'), J[i].astype('<i4'), W[i].astype('<f4'), t)]


(OUT / 'noise.raw').write_bytes(np.asarray(Image.open(BASE / 'Art/Textures/noise.png').convert('RGB')).tobytes())  # For the shadow of the Professor.
for who in sys.argv[2:] or RIGS:
    s = ufbx.load_file(str(BASE / f'Art/Characters/{who}.fbx')); m = s.meshes[0]; P = np.array([(-v.x, v.y, v.z) for v in m.vertices]); turned = (np.arange(len(m.faces))[:, None] * 3 + [0, 2, 1]).ravel()
    F = np.array(list(m.vertex_indices))[turned].reshape(-1, 3); U = np.array([(v.x, v.y) for v in m.vertex_uv.values])[np.array(list(m.vertex_uv.indices))[turned]]; names = [j[0] for j in RIGS[who]['joints']]; W = np.zeros((len(P), len(names)))
    for c in m.skin_deformers[0].clusters: W[np.array(c.vertices, int), names.index(c.bone_node.name)] = np.array(c.weights)
    J = np.argsort(-W, axis=1)[:, :4]; w = np.take_along_axis(W, J, 1); w /= w.sum(1, keepdims=True); C = np.ones((F.size, 3)); C[np.repeat(np.array(list(m.face_material)) > 0, 3)] = (6, 4, 1.5); write(who, P, F, U, C, J, w, MATS[s.materials[0].name]['base'])
for g in ('sword', 'knife', 'axe', 'spear', 'crossbow', 'lantern'):
    _, lods = lnm.read(BASE / f'Art/Meshes/Gear/{g}.lnm'); l = lods[0]; C = np.ones((l.i.size, 3))
    for p in l.parts: C[p['indexStart']:p['indexStart'] + p['indexCount']] = {'steel': (0.75, 0.8, 0.9), 'iron': (0.25, 0.26, 0.28), 'timber': (0.3, 0.2, 0.12)}.get(p['material'], (0.2, 0.17, 0.14) if g != 'lantern' or 'glass' not in p['material'] and 'flame' not in p['material'] else (5, 3, 1))
    write(g, l.p, l.i, np.zeros((l.i.size, 2)), C, np.zeros((len(l.p), 4)), np.tile([1.0, 0, 0, 0], (len(l.p), 1)), None)
TONE = {'steel': (0.75, 0.8, 0.9), 'iron': (0.25, 0.26, 0.28), 'timber': (0.3, 0.2, 0.12), 'leather': (0.17, 0.10, 0.07), 'cloth': (0.42, 0.38, 0.31), 'straw': (0.42, 0.31, 0.15), 'page': (0.75, 0.70, 0.58), 'leaf': (0.10, 0.16, 0.07), 'water': (0.10, 0.13, 0.15), 'flame': (5, 3, 1)}
for g in sorted((BASE / 'Art/Characters/Gear').glob('*.lnm')):
    _, lods = lnm.read(g); l = lods[0]; C = l.c[l.i.ravel(), :3].copy()
    for p in l.parts: C[p['indexStart']:p['indexStart'] + p['indexCount']] *= TONE.get(p['material'], (0.3, 0.3, 0.3))
    write(g.stem, l.p, l.i, np.zeros((l.i.size, 2)), C, np.zeros((len(l.p), 4)), np.tile([1.0, 0, 0, 0], (len(l.p), 1)), None)
P, F, r = [], [], 0.018
for y in np.linspace(-1.22, 1.05, 12): P += [[math.cos(a) * r, y, math.sin(a) * r] for a in np.arange(6) * math.pi / 3]
for i in range(11): F += [[i * 6 + k, i * 6 + 6 + k, i * 6 + (k + 1) % 6] for k in range(6)] + [[i * 6 + (k + 1) % 6, i * 6 + 6 + k, i * 6 + 6 + (k + 1) % 6] for k in range(6)]
F = np.array(F); write('crook', np.array(P), F, np.zeros((F.size, 2)), np.full((F.size, 3), 0.3), np.zeros((len(P), 4)), np.tile([1.0, 0, 0, 0], (len(P), 1)), None)
