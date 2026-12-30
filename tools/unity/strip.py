"""
Draws film strips of the motion system, with the real characters, from what unity/Tests/Motion/Strips has written.
    python tools/unity/strip.py <out.jpg> <frames.bin> <character> [time,time,... or first:last:count] [iso|near|side|front|back] [turn in degrees]
Each picture stands in its own column. Needs `pip install bpy numpy pillow ufbx`. SIZE sets the width of a column in pixels.
"""
import json, math, os, struct, sys
from pathlib import Path
import bpy
import numpy as np
import ufbx
from mathutils import Matrix, Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lnm
from lnm import BASE

OUT, FILE, WHO = sys.argv[1:4]; WHEN = sys.argv[4] if len(sys.argv) > 4 else '0:99:10'; VIEW = sys.argv[5] if len(sys.argv) > 5 else 'iso'; SPIN = math.radians(float(sys.argv[6])) if len(sys.argv) > 6 else 0
COL = int(os.environ.get('SIZE', 230)); ROWS = int(os.environ.get('ROWS', 1)); SAMPLES = int(os.environ.get('SAMPLES', 10)); WIDE = float(os.environ.get('WIDE', 0)); TRAVEL = os.environ.get('TRAVEL') == '1'
RIG = json.loads((BASE / 'Art/Characters/rigs.json').read_text())[WHO]; tall = RIG['height']


def read(path):
    b = Path(path).read_bytes(); n = struct.unpack_from('<I', b, 0)[0]; l = b[4]; weapon = b[5:5 + l].decode(); at = 5 + l; fps = struct.unpack_from('<f', b, at)[0]; at += 4; out = []
    while at < len(b):
        x, y, z, face, t = struct.unpack_from('<5f', b, at); at += 20; l = b[at]; act = b[at + 1:at + 1 + l].decode(); at += 1 + l
        J = np.frombuffer(b, '<f4', n * 7, at).reshape(n, 7); at += n * 28; held = []
        for _ in range(2): held.append((b[at], np.frombuffer(b, '<f4', 7, at + 1))); at += 29
        out.append(dict(place=np.array([x, y, z]), face=face, act=act, t=t, P=J[:, :3], R=J[:, 3:], held=held))
    return weapon, fps, out


def matrix(q):
    x, y, z, w = np.moveaxis(np.asarray(q, float), -1, 0); return np.moveaxis(np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]]), (0, 1), (-2, -1))


def load():
    """The mesh from the FBX file itself, turned into Unity space, with the skin of its file."""
    s = ufbx.load_file(str(BASE / f'Art/Characters/{WHO}.fbx')); m = s.meshes[0]; P = np.array([(-v.x, v.y, v.z) for v in m.vertices]); turned = (np.arange(len(m.faces))[:, None] * 3 + [0, 2, 1]).ravel()
    F = np.array(list(m.vertex_indices))[turned].reshape(-1, 3); uv = np.array([(v.x, v.y) for v in m.vertex_uv.values]); U = uv[np.array(list(m.vertex_uv.indices))[turned]]; K = np.array(list(m.face_material))
    names = [j[0] for j in RIG['joints']]; W = np.zeros((len(P), len(names)))
    for c in m.skin_deformers[0].clusters:
        j = names.index(c.bone_node.name); W[np.array(c.vertices, int), j] = np.array(c.weights)
    return P, F, U, K, W / W.sum(1, keepdims=True), [q.name for q in s.materials]


bpy.ops.wm.read_factory_settings(use_empty=True); scene = bpy.context.scene
to = lambda P: np.column_stack([-P[:, 0], -P[:, 2], P[:, 1]])
MATS = json.loads((BASE / 'Art/materials.json').read_text())['materials']; made = {}


def material(name):
    if name in made: return made[name]
    d = MATS.get(name, {}); m = made[name] = bpy.data.materials.new(name); m.use_nodes = True; t = m.node_tree; b = t.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = 0.75
    if d.get('base'): i = t.nodes.new('ShaderNodeTexImage'); i.image = bpy.data.images.load(str(BASE / 'Art' / d['base'])); g = t.nodes.new('ShaderNodeGamma'); g.inputs[1].default_value = 0.72; t.links.new(i.outputs[0], g.inputs[0]); t.links.new(g.outputs[0], b.inputs['Base Color'])
    elif name == 'steel': b.inputs['Base Color'].default_value = (0.75, 0.8, 0.9, 1); b.inputs['Metallic'].default_value = 0.3; b.inputs['Roughness'].default_value = 0.4
    elif d.get('color'): b.inputs['Base Color'].default_value = (*[min(1, c) for c in d['color']], 1); b.inputs['Emission Color'].default_value = b.inputs['Base Color'].default_value; b.inputs['Emission Strength'].default_value = 1.5
    return m


def mesh(name, P, F, mats, kind, uv=None):
    m = bpy.data.meshes.new(name); m.from_pydata(P.tolist(), [], F.tolist())
    for q in mats: m.materials.append(material(q))
    if len(m.polygons) == len(kind): m.polygons.foreach_set('material_index', np.asarray(kind, 'i4'))
    if uv is not None and len(m.polygons) == len(F): m.uv_layers.new().data.foreach_set('uv', uv.astype('f4').ravel())
    m.polygons.foreach_set('use_smooth', np.ones(len(m.polygons), bool)); o = bpy.data.objects.new(name, m); scene.collection.objects.link(o); return o


def gear(name):
    if name == 'crook':
        P, F = [], []; r = 0.018
        for y in np.linspace(-1.22, 1.05, 12): P += [[math.cos(a) * r, y, math.sin(a) * r] for a in np.arange(6) * math.pi / 3]
        for i in range(11): F += [[i * 6 + k, i * 6 + (k + 1) % 6, i * 6 + 6 + k] for k in range(6)] + [[i * 6 + (k + 1) % 6, i * 6 + 6 + (k + 1) % 6, i * 6 + 6 + k] for k in range(6)]
        return np.array(P), np.array(F), ['timber'], np.zeros(len(F))
    _, lods = lnm.read(BASE / f'Art/Meshes/Gear/{name}.lnm'); l = lods[0]; kind = np.zeros(len(l.i))
    for k, p in enumerate(l.parts): kind[p['indexStart'] // 3:(p['indexStart'] + p['indexCount']) // 3] = k
    return l.p, l.i[:, [0, 2, 1]], [p['material'] for p in l.parts], kind


weapon, fps, frames = read(FILE); dur = len(frames) / fps
if ':' in WHEN: a, b, n = WHEN.split(':'); times = np.linspace(float(a), min(float(b), dur - 1 / fps), int(n))
else: times = [float(v) for v in WHEN.split(',')]
picks = [frames[min(len(frames) - 1, max(0, round(t * fps) - 1))] for t in times]
P0, F, U, K, W, mats = load(); rest = np.array([j[2:5] for j in RIG['joints']], float); restR = matrix(np.array([j[5:9] for j in RIG['joints']], float))
stature = {j[0]: j for j in RIG['joints']}.get('RightArm', [0, 0, 0, 0.8 * tall])[3] / 0.80; held = [gear(weapon) if weapon else None, gear('lantern')]
wide = WIDE or {'iso': 1.55, 'near': 1.0, 'side': 1.35, 'front': 1.2, 'back': 1.2}[VIEW]; wide *= tall; per = math.ceil(len(picks) / ROWS); deep = wide * {'iso': 1.35}.get(VIEW, 1.6); origin = picks[0]['place']
for n, f in enumerate(picks):
    M = matrix(f['R']) @ np.transpose(restR, (0, 2, 1)); T = f['P'] - np.einsum('jab,jb->ja', M, rest); P = np.einsum('vj,jab,vb->va', W, M, P0, optimize=True) + W @ T; things = [('body', P, F, mats, K, U)]
    for (shown, h), g in zip(f['held'], held):
        if shown and g is not None: things.append(('held', g[0] * (stature / 1.86 if g is held[0] else 1) @ matrix(h[3:]).T + h[:3], g[1], g[2], g[3], None))
    a = f['face'] + SPIN; c, s = math.cos(a), math.sin(a); col, row = n % per, n // per
    for name, P, Fs, ms, ks, uv in things:
        Q = np.column_stack([P[:, 0] * c + P[:, 2] * s, P[:, 1], -P[:, 0] * s + P[:, 2] * c]); d = f['place'] - origin if TRAVEL else np.array([0, 0, 0])
        cs, sn = math.cos(SPIN), math.sin(SPIN); d = np.array([d[0] * cs + d[2] * sn, d[1], -d[0] * sn + d[2] * cs]); Q = Q + d + np.array([-(col - (per - 1) / 2) * wide, 0, row * deep]); mesh(name, to(Q), Fs, ms, ks, uv)
g = 60; mesh('ground', np.array([[-g, -g, 0], [g, -g, 0], [g, g, 0], [-g, g, 0]], float), np.array([[0, 1, 2], [0, 2, 3]]), ['ground'], [0, 0]); made['ground'].node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.11, 0.115, 0.12, 1)
for v in np.arange(-40, 40, 0.5 * max(1, round(tall / 1.8))):  # A grid of half metres, against which a foot can be seen to slide.
    for flip in (0, 1):
        q = np.array([[v, -40, 0.003], [v + 0.012 * tall / 1.8, -40, 0.003], [v + 0.012 * tall / 1.8, 40, 0.003], [v, 40, 0.003]]); q = q[:, [1, 0, 2]] if flip else q; mesh('line', q, np.array([[0, 1, 2], [0, 2, 3]]), ['grid'], [0, 0])
made['grid'].node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (0.2, 0.2, 0.21, 1)
cam = bpy.data.objects.new('C', bpy.data.cameras.new('C')); scene.collection.objects.link(cam); scene.camera = cam; cam.data.type = 'ORTHO'; cam.data.ortho_scale = per * wide; cam.data.clip_end = 500
pitch = math.radians({'iso': 42, 'near': 12, 'side': 8, 'front': 8, 'back': 12}[VIEW]); mid = Vector((0, -(ROWS - 1) * deep / 2 * 1, tall * 0.47)); cam.location = mid + Vector((0, -math.cos(pitch), math.sin(pitch))) * 90; cam.rotation_euler = (mid - cam.location).to_track_quat('-Z', 'Y').to_euler()
high = ROWS * (tall * 1.3 * math.cos(pitch) + (deep if VIEW == 'iso' or ROWS > 1 else tall * 0.6) * math.sin(pitch)); scene.render.resolution_x = COL * per; scene.render.resolution_y = int(COL * high / wide)
sun = bpy.data.objects.new('S', bpy.data.lights.new('S', 'SUN')); sun.data.energy = 4.2; sun.data.angle = 0.05; sun.rotation_euler = (math.radians(42), math.radians(18), math.radians(-28)); scene.collection.objects.link(sun)
w = bpy.data.worlds.new('W'); scene.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (0.5, 0.6, 0.8, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 1.1
scene.render.engine = 'CYCLES'; scene.cycles.samples = SAMPLES; scene.cycles.use_denoising = True; scene.cycles.max_bounces = 2; scene.view_settings.view_transform = 'Standard'; scene.render.image_settings.file_format = 'JPEG'; scene.render.filepath = os.path.abspath(OUT); bpy.ops.render.render(write_still=True)
