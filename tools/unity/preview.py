"""
Pictures of the exported files, drawn with Cycles from what World/FORMAT.md says, so that a person can look at them.
    python tools/unity/preview.py <folder> sheet <level> <mesh> [mesh ...]     prototypes side by side
    python tools/unity/preview.py <folder> view <name> x,y,z x,y,z [radius]    the world, from one point towards another, in Unity metres
    python tools/unity/preview.py <folder> above <name> x,z [turn]             the game's view of a point, by moonlight in the wet. DAY=1 for daylight
    python tools/unity/preview.py <folder> people                             everybody at rest, from the front
    python tools/unity/preview.py <folder> clips <character> <clip> [clip ...] six moments of each clip
Back faces are drawn in bright red. Needs `pip install bpy numpy pillow`.
"""
import json, math, os, sys, zlib
import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import lnm
from lnm import BASE

OUT = os.path.abspath(sys.argv[1]); os.makedirs(OUT, exist_ok=True); MODE = sys.argv[2]; ARGS = sys.argv[3:]
RED = os.environ.get('RED', '1') == '1'; SAMPLES = int(os.environ.get('SAMPLES', 24)); W, H = map(int, os.environ.get('SIZE', '1400x800').split('x'))
bpy.ops.wm.read_factory_settings(use_empty=True); scene = bpy.context.scene
MATS = lnm.materials(); CAT = {c['name']: c for c in lnm.catalog()}
# Unity is left-handed and Blender is right-handed, so the picture is turned back into the same scene, not into its mirror image.
to = lambda p: Vector((-p[0], -p[2], p[1]))
spin = lambda deg: Quaternion((0, 0, 1), -math.radians(deg))
made, images = {}, {}


def image(path, data=False):
    if path not in images:
        i = bpy.data.images.load(str(BASE / 'Art' / path)); i.colorspace_settings.name = 'Non-Color' if data else 'sRGB'; i.alpha_mode = 'CHANNEL_PACKED'; images[path] = i
    return images[path]


def material(name):
    if name in made: return made[name]
    d = MATS['materials'][name]; m = bpy.data.materials.new(name); made[name] = m; m.use_nodes = True; t = m.node_tree; N = t.nodes; L = t.links; N.clear()
    out = N.new('ShaderNodeOutputMaterial'); b = N.new('ShaderNodeBsdfPrincipled'); last = b.outputs[0]
    def mul(a, c):
        q = N.new('ShaderNodeVectorMath'); q.operation = 'MULTIPLY'; L.new(a, q.inputs[0])
        if hasattr(c, 'links'): L.new(c, q.inputs[1])
        else: q.inputs[1].default_value = c
        return q.outputs[0]
    uv = N.new('ShaderNodeUVMap').outputs[0]; k = 1 / d.get('tile', 1) if d.get('uvInMetres') else 1; uv = mul(uv, (k, k, 1)); col = N.new('ShaderNodeVertexColor'); col.layer_name = 'Col'
    def tex(key, data):
        q = N.new('ShaderNodeTexImage'); q.image = image(d[key], data); L.new(uv, q.inputs[0]); return q
    if d.get('base'):
        q = tex('base', False); c = q.outputs[0]
        if d.get('vertexColour'): c = mul(c, col.outputs[0])
        if d.get('tint'): c = mul(c, d['tint'])
        L.new(c, b.inputs['Base Color']); b.inputs['Roughness'].default_value = d['roughness']; b.inputs['Metallic'].default_value = 0
        if d.get('normal'):
            n = N.new('ShaderNodeNormalMap'); L.new(tex('normal', True).outputs[0], n.inputs[1]); L.new(n.outputs[0], b.inputs['Normal'])
        if d.get('mask'):
            q2 = tex('mask', True); sep = N.new('ShaderNodeSeparateColor'); L.new(q2.outputs[0], sep.inputs[0]); r = N.new('ShaderNodeMath'); r.operation = 'SUBTRACT'; r.inputs[0].default_value = 1; L.new(q2.outputs[1], r.inputs[1]); L.new(r.outputs[0], b.inputs['Roughness']); mt = N.new('ShaderNodeMath'); mt.operation = 'MULTIPLY'; L.new(sep.outputs[0], mt.inputs[0]); mt.inputs[1].default_value = d['metallic']; L.new(mt.outputs[0], b.inputs['Metallic'])
        if d['kind'] == 'foliage':
            a = N.new('ShaderNodeMath'); a.operation = 'GREATER_THAN'; L.new(q.outputs[1], a.inputs[0]); a.inputs[1].default_value = d['alphaCutoff']; mix = N.new('ShaderNodeMixShader'); L.new(a.outputs[0], mix.inputs[0]); L.new(N.new('ShaderNodeBsdfTransparent').outputs[0], mix.inputs[1]); L.new(last, mix.inputs[2]); last = mix.outputs[0]
        if d['kind'] == 'glass': L.new(mul(q.outputs[0], col.outputs[0]), b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 1
    elif d['kind'] == 'beam': last = N.new('ShaderNodeBsdfTransparent').outputs[0]
    else:
        c = d.get('color', [0.1] * 3); b.inputs['Base Color'].default_value = (*[min(1, v) for v in c], 1); b.inputs['Roughness'].default_value = d.get('roughness', 1)
        if d.get('vertexColour'): L.new(mul(col.outputs[0], c), b.inputs['Base Color'])
        if d['kind'] in ('unlit', 'glass'): b.inputs['Emission Color'].default_value = (*[min(1, v) for v in d.get('glow', c)], 1); b.inputs['Emission Strength'].default_value = min(2, d.get('strength', 0.6))
    if RED and not d.get('doubleSided') and d['kind'] != 'beam':
        g = N.new('ShaderNodeNewGeometry'); e = N.new('ShaderNodeEmission'); e.inputs[0].default_value = (1, 0, 0, 1); e.inputs[1].default_value = 3; mix = N.new('ShaderNodeMixShader'); lp = N.new('ShaderNodeLightPath'); f = N.new('ShaderNodeMath'); f.operation = 'MULTIPLY'; L.new(g.outputs['Backfacing'], f.inputs[0]); L.new(lp.outputs['Is Camera Ray'], f.inputs[1]); L.new(f.outputs[0], mix.inputs[0]); L.new(last, mix.inputs[1]); L.new(e.outputs[0], mix.inputs[2]); last = mix.outputs[0]
    L.new(last, out.inputs[0]); return m


meshes = {}
def mesh(name, level):
    c = CAT[name]; level = min(level, len(c['lods']) - 1); key = (name, level)
    if key in meshes: return meshes[key]
    _, lods = lnm.read(BASE / 'Art/Meshes' / c['file']); m = lods[level]; me = bpy.data.meshes.new(f'{name}:{level}'); P = np.column_stack([-m.p[:, 0], -m.p[:, 2], m.p[:, 1]]); N = np.column_stack([-m.n[:, 0], -m.n[:, 2], m.n[:, 1]]); F = m.i[:, [0, 2, 1]]
    fill(me, P, F, m.uv, m.c); me.normals_split_custom_set_from_vertices(N.tolist())
    kind = np.zeros(len(F), 'i4')
    for k, p in enumerate(m.parts): me.materials.append(material(p['material'])); kind[p['indexStart'] // 3:(p['indexStart'] + p['indexCount']) // 3] = k
    me.polygons.foreach_set('material_index', kind); meshes[key] = me; return me


def fill(me, P, F, uv=None, col=None):
    n = len(F); me.vertices.add(len(P)); me.vertices.foreach_set('co', P.astype('f4').ravel()); me.loops.add(n * 3); me.loops.foreach_set('vertex_index', F.astype('i4').ravel()); me.polygons.add(n); me.polygons.foreach_set('loop_start', np.arange(0, n * 3, 3, dtype='i4')); me.polygons.foreach_set('loop_total', np.full(n, 3, 'i4'))
    if uv is not None: me.uv_layers.new(name='UVMap').data.foreach_set('uv', uv[F.ravel()].astype('f4').ravel())
    if col is not None: a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', col.astype('f4').ravel())
    me.update(calc_edges=True); me.polygons.foreach_set('use_smooth', np.ones(n, bool))


def place(me, p=(0, 0, 0), yaw=0, s=(1, 1, 1), tilt=None):
    o = bpy.data.objects.new(me.name, me); q = spin(yaw)
    if tilt: q = Vector((0, 0, 1)).rotation_difference(to((tilt[0], 1, tilt[1])).normalized()) @ q
    o.matrix_world = Matrix.LocRotScale(to(p), q, Vector((s[0], s[2], s[1]))); bpy.context.collection.objects.link(o); return o


def look(eye, at, lens=28):
    c = bpy.data.objects.new('Camera', bpy.data.cameras.new('Camera')); bpy.context.collection.objects.link(c); scene.camera = c; c.location = eye; c.rotation_euler = (at - eye).to_track_quat('-Z', 'Y').to_euler(); c.data.lens = lens; c.data.clip_end = 3000; return c


def moonlight(name):
    """Close to the night of the game: one cold key, little fill, and the lamps of World/lights.json."""
    day = os.environ.get('DAY') == '1'; scene.render.engine = 'CYCLES'; c = scene.cycles; c.samples = SAMPLES; c.use_denoising = True; c.max_bounces = 3; c.diffuse_bounces = 1; c.transparent_max_bounces = 16; c.device = 'CPU'; c.sample_clamp_indirect = 3; scene.render.resolution_x = W; scene.render.resolution_y = H; scene.view_settings.view_transform = 'AgX'; scene.view_settings.look = 'AgX - Medium High Contrast'; scene.view_settings.exposure = float(os.environ.get('EV', 2.4))
    w = bpy.data.worlds.new('W'); scene.world = w; w.use_nodes = True; b = w.node_tree.nodes['Background']; b.inputs[0].default_value = (0.55, 0.66, 0.85, 1) if day else (0.16, 0.24, 0.42, 1); b.inputs[1].default_value = 0.7 if day else 0.10
    l = bpy.data.objects.new('Moon', bpy.data.lights.new('Moon', 'SUN')); l.data.energy = 2.2 if day else 1.5; l.data.color = (1, 0.93, 0.84) if day else (0.62, 0.76, 1.0); l.data.angle = 0.015; l.rotation_euler = to((float(os.environ.get('MX', -0.55)), -0.98, float(os.environ.get('MZ', 0.72)))).to_track_quat('-Z', 'Y').to_euler(); bpy.context.collection.objects.link(l)
    # Rain has soaked everything: stones darken and shine.
    for m in bpy.data.materials:
        if not m.use_nodes: continue
        for n in m.node_tree.nodes:
            if n.type == 'BSDF_PRINCIPLED' and not day:
                r = n.inputs['Roughness']
                if r.is_linked: s = r.links[0].from_socket; q = m.node_tree.nodes.new('ShaderNodeMath'); q.operation = 'MULTIPLY'; q.inputs[1].default_value = 0.52; m.node_tree.links.new(s, q.inputs[0]); m.node_tree.links.new(q.outputs[0], r)
                else: r.default_value *= 0.6
                b = n.inputs['Base Color']
                if b.is_linked: s = b.links[0].from_socket; q = m.node_tree.nodes.new('ShaderNodeVectorMath'); q.operation = 'MULTIPLY'; q.inputs[1].default_value = (0.42, 0.45, 0.5); m.node_tree.links.new(s, q.inputs[0]); m.node_tree.links.new(q.outputs[0], b)
    scene.render.image_settings.file_format = 'JPEG'; scene.render.filepath = f'{OUT}/{name}.jpg'; bpy.ops.render.render(write_still=True); print('wrote', scene.render.filepath)


def shoot(name, sky=0.8, sun=3.0, angle=(50, 0, 40)):
    scene.render.engine = 'CYCLES'; scene.cycles.samples = SAMPLES; scene.cycles.use_denoising = False; scene.cycles.max_bounces = 4; scene.cycles.transparent_max_bounces = 16; scene.cycles.device = 'CPU'; scene.render.resolution_x = W; scene.render.resolution_y = H; scene.view_settings.view_transform = 'Standard'
    w = bpy.data.worlds.new('W'); scene.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = (0.62, 0.7, 0.85, 1); w.node_tree.nodes['Background'].inputs[1].default_value = sky
    l = bpy.data.objects.new('Sun', bpy.data.lights.new('Sun', 'SUN')); l.data.energy = sun; l.data.angle = 0.03; l.rotation_euler = [math.radians(v) for v in angle]; bpy.context.collection.objects.link(l)
    scene.render.image_settings.file_format = 'JPEG'; scene.render.filepath = f'{OUT}/{name}.jpg'; bpy.ops.render.render(write_still=True); print('wrote', scene.render.filepath)


def person(name, x, yaw=0, suffix=''):
    """A character from its FBX file, with the material that its name stands for."""
    old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=str(BASE / f'Art/Characters/{name}.fbx'), use_anim=False); new = [o for o in bpy.data.objects if o not in old]; rig = next(o for o in new if o.type == 'ARMATURE'); body = next(o for o in new if o.type == 'MESH')
    for s in body.material_slots: s.material = material(s.material.name.split('.')[0])
    rig.matrix_world = Matrix.LocRotScale(to(x), spin(yaw), Vector((1, 1, 1))) @ rig.matrix_world; return rig, body


def pose(rig, src, frame):
    """Local transforms carry over by joint name, as they do in the browser game."""
    scene.frame_set(int(frame), subframe=frame % 1); hip = None
    for b in src.pose.bones:
        t = rig.pose.bones.get(b.name)
        if not t: continue
        local = (b.parent.matrix.inverted() @ b.matrix) if b.parent else b.matrix; rest = (t.bone.parent.matrix_local.inverted() @ t.bone.matrix_local) if t.parent else t.bone.matrix_local; q = rest.to_quaternion().inverted() @ local.to_quaternion(); t.rotation_mode = 'QUATERNION'; t.rotation_quaternion = q
        if not t.parent: k = t.bone.matrix_local.translation.length / b.bone.matrix_local.translation.length; t.location = rest.inverted() @ (local.translation * k)


if MODE == 'sheet':
    level = int(ARGS[0]); x = 0; tall = 0; last = 0
    for n in ARGS[1:]:
        c = CAT[n]; w = c['size'][0]; x += last / 2 + w / 2 + max(0.3, 0.12 * w); last = w; place(mesh(n, level), (-x, 0, 0), float(os.environ.get('YAW', 0))); tall = max(tall, c['size'][1])
    # The picture shows the front of each object, which faces +Z. Its own +x is on the left of the viewer.
    mid = x / 2 + CAT[ARGS[1]]['size'][0] / 4; span = x + last; d = max(span * 0.85, tall * 1.5) * 1.05; look(Vector((mid, -d, tall * 0.75)), Vector((mid, 0, tall * 0.45))); shoot(os.environ.get('NAME', f'sheet_{level}_{ARGS[1]}'))
elif MODE == 'people':
    for i, n in enumerate(['hunter', 'townsman', 'townswoman', 'guard', 'voice', 'warden', 'hound']): person(n, (-(i * 1.35 + (1.6 if n == 'warden' else 4.2 if n == 'hound' else 0)), 0, 0), 0)
    look(Vector((5.6, -10.5, 1.7)), Vector((5.6, 0, 2.4)), 26); shoot('people')
elif MODE == 'clips':
    who = ARGS[0]; row = 0; K = 6; wide = {'warden': 4.5, 'voice': 2.0}.get(who, 1.9); high = {'warden': 6.6, 'voice': 2.8}.get(who, 2.3)
    for n in ARGS[1:]:
        old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=str(BASE.parents[1] / f'Reference/Motion/{n}.fbx')); src = next(o for o in bpy.data.objects if o not in old and o.type == 'ARMATURE'); a, b = src.animation_data.action.frame_range
        for k in range(K): rig, _ = person(who, (-k * wide, -row * high, 0), float(os.environ.get('YAW', 50))); pose(rig, src, a + (b - a) * k / (K - 1 if not os.environ.get('LOOP') else K))
        for o in [o for o in bpy.data.objects if o not in old and o == src]: o.hide_render = True
        row += 1
    mid = (K - 1) * wide / 2; y = -(row - 1) * high / 2 + high * 0.42; look(Vector((mid, -max(K * wide, row * high * W / H) * 1.02, y + 0.4)), Vector((mid, 0, y)), 36); shoot(os.environ.get('NAME', f'clips_{who}'), 1.0, 2.5)
elif MODE in ('view', 'above'):
    ABOVE = MODE == 'above'
    if ABOVE:
        fx, fz = map(float, ARGS[1].split(',')); turn = math.radians(float(ARGS[2]) if len(ARGS) > 2 else 0); tw = json.loads((BASE / 'World/world.json').read_text())['terrain']; tx, tz = int((fx - tw['origin'][0]) // tw['tile']), int((fz - tw['origin'][1]) // tw['tile'])
        hh = np.frombuffer((BASE / 'World' / f'Terrain/height_{tx}_{tz:02}.bytes').read_bytes(), '<u2').reshape(tw['heightSamples'], -1)[int(fz - tw['origin'][1]) % tw['tile'], int(fx - tw['origin'][0]) % tw['tile']] / 65535 * tw['heightSpan'] + tw['heightBase']
        name = ARGS[0]; at = (fx, hh + 1.0, fz); d, a = 16, math.radians(42); view = (fx + math.sin(turn) * d * math.cos(a), hh + 1.0 + d * math.sin(a), fz + math.cos(turn) * d * math.cos(a)); eye = (fx, hh, fz); R = float(os.environ.get('R', 34))
    else: name, eye, at = ARGS[0], *[tuple(map(float, a.split(','))) for a in ARGS[1:3]]; R = float(ARGS[3]) if len(ARGS) > 3 else 160
    near = lambda p: math.hypot(p[0] - eye[0], p[2] - eye[2])
    w = json.loads((BASE / 'World/world.json').read_text()); T = w['terrain']; ox, oz = T['origin']; S = T['tile']
    tile = lambda x, z: (int((x - ox) // S), int((z - oz) // S)); cache = {}
    def ground(x0, z0, n):
        P, C = [], []; xs = np.arange(x0, x0 + n + 1); zs = np.arange(z0, z0 + n + 1); h = np.zeros((n + 1, n + 1)); g = np.zeros((n + 1, n + 1, 4))
        for j, z in enumerate(zs):
            for i, x in enumerate(xs):
                k = tile(x, z)
                if k not in cache: cache[k] = (np.frombuffer((BASE / 'World' / f'Terrain/height_{k[0]}_{k[1]:02}.bytes').read_bytes(), '<u2').reshape(S + 1, S + 1), np.asarray(Image.open(BASE / 'World' / f'Terrain/ground_{k[0]}_{k[1]:02}.png')))
                a, b = cache[k]; u, v = int(x - ox - k[0] * S), int(z - oz - k[1] * S); h[j, i] = a[v, u] / 65535 * T['heightSpan'] + T['heightBase']; g[j, i] = b[S - 1 - v, u] / 255
        X, Z = np.meshgrid(xs, zs); return X, Z, h, g
    n = int(min(R, 220)) * 2; X, Z, h, g = ground(int(eye[0]) - n // 2, int(eye[2]) - n // 2, n); idx = np.arange((n + 1) ** 2).reshape(n + 1, n + 1); a, b, c, d = (q.ravel() for q in (idx[:-1, :-1], idx[:-1, 1:], idx[1:, :-1], idx[1:, 1:]))
    P = np.column_stack([-X.ravel(), -Z.ravel(), h.ravel()]); F = np.vstack([np.column_stack([a, b, c]), np.column_stack([b, d, c])]); me = bpy.data.meshes.new('ground'); fill(me, P, F, np.column_stack([X.ravel(), Z.ravel()]), g.reshape(-1, 4)); print('ground faces up:', np.mean([p.normal.z > 0 for p in me.polygons[:200]]))
    m = bpy.data.materials.new('ground'); m.use_nodes = True; t = m.node_tree; bs = t.nodes['Principled BSDF']; bs.inputs['Roughness'].default_value = 0.95; uv = t.nodes.new('ShaderNodeUVMap').outputs[0]; vc = t.nodes.new('ShaderNodeVertexColor'); vc.layer_name = 'Col'; sep = t.nodes.new('ShaderNodeSeparateColor'); t.links.new(vc.outputs[0], sep.inputs[0]); cur = None
    for l, ch in zip(MATS['terrain']['layers'][:4], [None, 1, 0, 2]):
        s = t.nodes.new('ShaderNodeVectorMath'); s.operation = 'MULTIPLY'; s.inputs[1].default_value = (1 / l['tile'],) * 3; t.links.new(uv, s.inputs[0]); q = t.nodes.new('ShaderNodeTexImage'); q.image = image(l['base']); t.links.new(s.outputs[0], q.inputs[0])
        if cur is None: cur = q.outputs[0]; continue
        r = t.nodes.new('ShaderNodeMapRange'); r.inputs[1].default_value, r.inputs[2].default_value = l['from'], l['to']; t.links.new(sep.outputs[ch], r.inputs[0]); mx = t.nodes.new('ShaderNodeMixRGB'); t.links.new(r.outputs[0], mx.inputs[0]); t.links.new(cur, mx.inputs[1]); t.links.new(q.outputs[0], mx.inputs[2]); cur = mx.outputs[0]
    t.links.new(cur, bs.inputs[0]); me.materials.append(m); place(me)
    lod = lambda n, d: next((i for i, l in enumerate(CAT[n]['lods']) if d < l['until']), None); count = 0
    for p in json.loads((BASE / 'World/placements.json').read_text())['placements']:
        d = near(p['position']); big = CAT[p['mesh']]['size']; k = lod(p['mesh'], max(0, d - max(big) / 2))
        if k is not None and d < R + max(big) / 2: place(mesh(p['mesh'], k), p['position'], p['yaw'], (p['scale'],) * 3); count += 1
    I = json.loads((BASE / 'World/instances.json').read_text()); tr = np.fromfile(BASE / 'World/trees.bytes', dtype=[('p', '<f4', 3), ('yaw', '<f4'), ('s', '<f4'), ('h', '<f4'), ('mesh', '<u2'), ('tint', '<u2')])
    for q in tr[np.hypot(tr['p'][:, 0] - eye[0], tr['p'][:, 2] - eye[2]) < R]: n = I['trees']['meshes'][q['mesh']]; place(mesh(n, lod(n, near(q['p'])) or 0), q['p'], q['yaw'], (q['s'], q['h'], q['s'])); count += 1
    k = '%d_%02d' % tile(eye[0], eye[2]); f = BASE / 'World' / f'Undergrowth/plants_{k}.bytes'
    if f.exists():
        d = zlib.decompress(f.read_bytes(), -15); n = len(d) // 14; u = np.frombuffer(d[:10 * n], '<u2').reshape(5, n).astype('f8'); sl = np.frombuffer(d[10 * n:12 * n], 'i1').reshape(2, n) / 100; ms = np.frombuffer(d[12 * n:13 * n], 'u1'); kx, kz = tile(eye[0], eye[2]); x = ox + (kx + u[0] / 65535) * S; z = oz + (kz + u[2] / 65535) * S; y = u[1] / 65535 * T['heightSpan'] + T['heightBase']
        for i in np.flatnonzero(np.hypot(x - eye[0], z - eye[2]) < 30): q = I['undergrowth']['meshes'][ms[i]]; k = lod(q, near((x[i], 0, z[i]))); k is not None and place(mesh(q, k), (x[i], y[i], z[i]), u[3, i] / 65535 * 360, (u[4, i] / 1000,) * 3, tilt=(-0, 0) if not sl[:, i].any() else tuple(sl[:, i])); count += 1
    for p in w['people']:
        if near(p['position']) < 40: person('guard' if p['look'] in (1, 5, 6) else 'townswoman' if p['look'] in (2, 9) or (p['look'] >= 20 and p['look'] % 5 in (1, 3)) else 'townsman', p['position'], p['yaw'])
    if ABOVE:
        # What the game cuts away: anything above the ground that stands in a cone between the camera and the player.
        if os.environ.get('CUT', '1') == '1':
            for m in [m for m in bpy.data.materials if m.use_nodes and m.name != 'ground']:
                t = m.node_tree; o = next(n for n in t.nodes if n.type == 'OUTPUT_MATERIAL'); src = o.inputs[0].links[0].from_socket; g = t.nodes.new('ShaderNodeNewGeometry'); V, F = to(view), to(at); ax = (F - V); L2 = ax.dot(ax)
                sub = t.nodes.new('ShaderNodeVectorMath'); sub.operation = 'SUBTRACT'; t.links.new(g.outputs['Position'], sub.inputs[0]); sub.inputs[1].default_value = V; dt = t.nodes.new('ShaderNodeVectorMath'); dt.operation = 'DOT_PRODUCT'; t.links.new(sub.outputs[0], dt.inputs[0]); dt.inputs[1].default_value = ax / L2
                pr = t.nodes.new('ShaderNodeVectorMath'); pr.operation = 'SCALE'; pr.inputs[0].default_value = ax; t.links.new(dt.outputs['Value'], pr.inputs['Scale']); df = t.nodes.new('ShaderNodeVectorMath'); df.operation = 'DISTANCE'; t.links.new(sub.outputs[0], df.inputs[0]); t.links.new(pr.outputs[0], df.inputs[1])
                def cmp(a, op, v): q = t.nodes.new('ShaderNodeMath'); q.operation = op; t.links.new(a, q.inputs[0]); q.inputs[1].default_value = v; return q.outputs[0]
                sep = t.nodes.new('ShaderNodeSeparateXYZ'); t.links.new(g.outputs['Position'], sep.inputs[0]); lp = t.nodes.new('ShaderNodeLightPath'); acc = lp.outputs['Is Camera Ray']
                for c in (cmp(df.outputs['Value'], 'LESS_THAN', 3.0), cmp(dt.outputs['Value'], 'LESS_THAN', 0.95), cmp(sep.outputs[2], 'GREATER_THAN', at[1] - 0.45)): q = t.nodes.new('ShaderNodeMath'); q.operation = 'MULTIPLY'; t.links.new(acc, q.inputs[0]); t.links.new(c, q.inputs[1]); acc = q.outputs[0]
                mx = t.nodes.new('ShaderNodeMixShader'); t.links.new(acc, mx.inputs[0]); t.links.new(src, mx.inputs[1]); t.links.new(t.nodes.new('ShaderNodeBsdfTransparent').outputs[0], mx.inputs[2]); t.links.new(mx.outputs[0], o.inputs[0])
        for l in json.loads((BASE / 'World/lights.json').read_text())['lights']:
            if near(l['position']) > R: continue
            p = bpy.data.objects.new('L', bpy.data.lights.new('L', 'POINT')); p.data.energy = l['intensity'] * 4 * math.pi * 0.9; p.data.color = l['color']; p.data.shadow_soft_size = 0.06; p.location = to(l['position']); bpy.context.collection.objects.link(p)
        K = MATS.get('marks')
        if K:
            m = bpy.data.materials.new('mark'); m.use_nodes = True; t = m.node_tree; b = t.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = 0.4; q = t.nodes.new('ShaderNodeTexImage'); q.image = image(K['base']); t.links.new(q.outputs[0], b.inputs['Base Color']); t.links.new(q.outputs[1], b.inputs['Alpha']); n = K['across']
            for i, k in enumerate(json.loads((BASE / 'World/marks.json').read_text())['marks']):
                if near(k['position']) > R: continue
                u, v = k['picture'] % n / n, 1 - (k['picture'] // n) / n; w, l = k['size'][0] / 2, k['size'][1] / 2; me = bpy.data.meshes.new('mark'); fill(me, np.array([(-w, -l, 0), (w, -l, 0), (w, l, 0), (-w, l, 0)]), np.array([(0, 1, 2), (0, 2, 3)]), np.array([(u, v - 1 / n), (u + 1 / n, v - 1 / n), (u + 1 / n, v), (u, v)])); me.materials.append(m); place(me, (k['position'][0], k['position'][1] + 0.03 + (i % 40) * 0.0004, k['position'][2]), k['yaw'])
        c = look(to(view), to(at)); c.data.sensor_fit = 'VERTICAL'; c.data.angle = math.radians(26); print(count, 'objects'); moonlight(name); sys.exit()
    print(count, 'objects'); look(to(eye), to(at), float(os.environ.get('LENS', 24))); shoot(name, 0.9, 3)
