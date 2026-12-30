"""
Pictures of shops from the camera of the game, drawn in Blender from the exported files. The cut that NightSurface.hlsl makes round a
room is made here with knives, by the same rule.
    blender --background --python tools/unity/shops/look.py -- <folder> room <key> [turn] [distance] [x,z of the player in the house]
    blender --background --python tools/unity/shops/look.py -- <folder> front <key> [turn] [distance]
    blender --background --python tools/unity/shops/look.py -- <folder> wares
Light is that of the game: lux, nits and exposure from World/day.json as Atmosphere.cs uses them, lamps in candela as in ShopWorld.cs. Without
fog, puddles and the grade of the picture. NIGHT=1 draws moonrise, HOUR=Sunset any other moment by its name. MERCHANT=1 lays out the rare goods as well. SIZE=1280x720, SAMPLES=48.
"""
import json, math, os, sys
import bpy, bmesh
import numpy as np
from mathutils import Matrix, Quaternion, Vector
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
import lnm
from lnm import BASE

ARGS = sys.argv[sys.argv.index('--') + 1:]; OUT, MODE = os.path.abspath(ARGS[0]), ARGS[1]; os.makedirs(OUT, exist_ok=True)
W, H = map(int, os.environ.get('SIZE', '1280x720').split('x')); NIGHT = os.environ.get('NIGHT') == '1'; SAMPLES = int(os.environ.get('SAMPLES', 48))
bpy.ops.wm.read_factory_settings(use_empty=True); scene = bpy.context.scene
MATS = lnm.materials(); CAT = {c['name']: c for c in lnm.catalog()}; SHOPS = json.loads((BASE / 'World/shops.json').read_text())['shops']
STOCK = {'Baker': (['bread', 'turnip', 'berries', 'mushroom'], ['pork', 'spice']), 'Apothecary': (['bandage', 'salt', 'rowan', 'silver', 'oil'], ['spice', 'bell']), 'Innkeep': (['bread', 'turnip', 'pork', 'wood', 'oil', 'bell'], ['wine', 'spice', 'bandage']),
         'Smith': (['spear', 'axe', 'crossbow', 'bolt', 'tripwire'], ['silver', 'oil']), 'Merchant': (['wood', 'bandage', 'tripwire', 'bolt', 'oil', 'bread'], ['rowan', 'wine']), 'Pawnbroker': (['knife', 'bolt', 'bell'], ['silver', 'wine']), 'Chandler': (['oil', 'wood', 'salt', 'bell'], ['silver'])}
to = lambda p: Vector((-p[0], -p[2], p[1]))
spin = lambda deg: Quaternion((0, 0, 1), -math.radians(deg))
made, images, meshes = {}, {}, {}
LOOK = next(m for m in json.loads((BASE / 'World/day.json').read_text('utf-8-sig'))['moments'] if m['name'] == os.environ.get('HOUR', 'Moonrise' if NIGHT else 'Forenoon'))
INDOOR = 1 if MODE == 'room' else 0; DARK = min(1, max(0, (5.4 - LOOK['ev']) / 3.6)); EV = LOOK['ev'] - 1.5 * (1 - 0.25 * DARK) - 0.35 * INDOOR
FILL = LOOK['skyNits'] * (0.7 + DARK) * (1 - 0.72 * INDOOR) * 1.6  # Ambient light of the game reaches into corners that a true sky does not see.
candela, BRIGHT = lambda i: i * 4 * math.pi, 3.3


def image(path, data=False):
    if path not in images: i = bpy.data.images.load(str(BASE / 'Art' / path)); i.colorspace_settings.name = 'Non-Color' if data else 'sRGB'; i.alpha_mode = 'CHANNEL_PACKED'; images[path] = i
    return images[path]


def material(name):
    if name in made: return made[name]
    d = MATS['materials'][name]; m = bpy.data.materials.new(name); made[name] = m; m.use_nodes = True; N, L = m.node_tree.nodes, m.node_tree.links; N.clear(); out = N.new('ShaderNodeOutputMaterial'); b = N.new('ShaderNodeBsdfPrincipled'); last = b.outputs[0]
    def mul(a, c):
        q = N.new('ShaderNodeVectorMath'); q.operation = 'MULTIPLY'; L.new(a, q.inputs[0])
        if hasattr(c, 'links'): L.new(c, q.inputs[1])
        else: q.inputs[1].default_value = c
        return q.outputs[0]
    k = 1 / d.get('tile', 1) if d.get('uvInMetres') else 1; uv = mul(N.new('ShaderNodeUVMap').outputs[0], (k, k, 1)); col = N.new('ShaderNodeVertexColor'); col.layer_name = 'Col'
    def tex(key, data): q = N.new('ShaderNodeTexImage'); q.image = image(d[key], data); L.new(uv, q.inputs[0]); return q
    if d.get('base'):
        q = tex('base', False); c = q.outputs[0]
        # The grade of the game darkens what is dull and takes colour away: MaterialStep.Grades and NightGrade.
        g = N.new('ShaderNodeHueSaturation'); g.inputs['Saturation'].default_value = 0.72; g.inputs['Value'].default_value = 0.72; L.new(c, g.inputs['Color']); c = g.outputs[0]
        if d.get('vertexColour'): c = mul(c, col.outputs[0])
        if d.get('tint'): c = mul(c, d['tint'])
        L.new(c, b.inputs['Base Color']); b.inputs['Roughness'].default_value = d.get('roughness', 0.8)
        if d.get('normal'): n = N.new('ShaderNodeNormalMap'); L.new(tex('normal', True).outputs[0], n.inputs[1]); L.new(n.outputs[0], b.inputs['Normal'])
        if d['kind'] == 'foliage':
            a = N.new('ShaderNodeMath'); a.operation = 'GREATER_THAN'; L.new(q.outputs[1], a.inputs[0]); a.inputs[1].default_value = d['alphaCutoff']; x = N.new('ShaderNodeMixShader'); L.new(a.outputs[0], x.inputs[0]); L.new(N.new('ShaderNodeBsdfTransparent').outputs[0], x.inputs[1]); L.new(last, x.inputs[2]); last = x.outputs[0]
        if d['kind'] == 'glass': b.inputs['Emission Color'].default_value = (0.9, 0.42, 0.13, 1); b.inputs['Emission Strength'].default_value = 17 if NIGHT else 0
    elif d['kind'] == 'beam': last = N.new('ShaderNodeBsdfTransparent').outputs[0]
    else:
        c = d.get('color', [0.1] * 3); b.inputs['Base Color'].default_value = (*[min(1, v) for v in c], 1); b.inputs['Roughness'].default_value = d.get('roughness', 1)
        if d.get('vertexColour'): L.new(mul(col.outputs[0], c), b.inputs['Base Color'])
        if d['kind'] == 'unlit': b.inputs['Emission Color'].default_value = (*c, 1); b.inputs['Emission Strength'].default_value = 95 if 'flame' in name else 0.9
        if name == 'ember': b.inputs['Emission Color'].default_value = (1, 0.18, 0.02, 1); b.inputs['Emission Strength'].default_value = 150
    if d['kind'] == 'surface' and not d.get('doubleSided'):
        # The back of a wall that was opened: deep shade.
        g = N.new('ShaderNodeNewGeometry'); e = N.new('ShaderNodeBsdfDiffuse'); e.inputs[0].default_value = (0.012, 0.011, 0.010, 1); x = N.new('ShaderNodeMixShader'); L.new(g.outputs['Backfacing'], x.inputs[0]); L.new(last, x.inputs[1]); L.new(e.outputs[0], x.inputs[2]); last = x.outputs[0]
    L.new(last, out.inputs[0]); return m


def mesh(name, level=0):
    c = CAT[name]; key = (name, min(level, len(c['lods']) - 1))
    if key in meshes: return meshes[key]
    m = lnm.read(BASE / 'Art/Meshes' / c['file'])[1][key[1]]; me = bpy.data.meshes.new(name); P = np.column_stack([-m.p[:, 0], -m.p[:, 2], m.p[:, 1]]); N = np.column_stack([-m.n[:, 0], -m.n[:, 2], m.n[:, 1]]); F = m.i[:, [0, 2, 1]]; n = len(F)
    me.vertices.add(len(P)); me.vertices.foreach_set('co', P.astype('f4').ravel()); me.loops.add(n * 3); me.loops.foreach_set('vertex_index', F.astype('i4').ravel()); me.polygons.add(n); me.polygons.foreach_set('loop_start', np.arange(0, n * 3, 3, dtype='i4'))
    me.uv_layers.new(name='UVMap').data.foreach_set('uv', m.uv[F.ravel()].astype('f4').ravel()); a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', m.c.astype('f4').ravel()); me.update(calc_edges=True); me.polygons.foreach_set('use_smooth', np.ones(n, bool)); me.normals_split_custom_set_from_vertices(N.tolist())
    kind = np.zeros(n, 'i4')
    for k, p in enumerate(m.parts): me.materials.append(material(p['material'])); kind[p['indexStart'] // 3:(p['indexStart'] + p['indexCount']) // 3] = k
    me.polygons.foreach_set('material_index', kind); meshes[key] = me; return me


def place(name, p, yaw=0, s=1, level=0, turn=None):
    o = bpy.data.objects.new(name, mesh(name, level)); o.matrix_world = Matrix.LocRotScale(to(p), spin(yaw) @ (turn or Quaternion()), Vector((s, s, s))); bpy.context.collection.objects.link(o); return o


def cut(o, keep):
    """Keeps the parts of a thing that lie in one of the boxes [x0, x1, z0, z1, top], given in the space of a house, and drops the rest."""
    # Only what the camera sees is cut in the game: the whole thing still throws its shadow.
    ghost = o.copy(); bpy.context.collection.objects.link(ghost); ghost.visible_camera = ghost.visible_diffuse = ghost.visible_glossy = ghost.visible_transmission = False
    frame, boxes = keep; inv = frame.inverted() @ o.matrix_world; me = o.data.copy(); me.transform(inv); bm = bmesh.new(); bm.from_mesh(me); planes = set()
    for x0, x1, z0, z1, top in boxes:
        for axis, v in ((0, x0), (0, x1), (1, z0), (1, z1), (2, top)):
            if abs(v) < 90: planes.add((axis, round(v, 4)))
    for axis, v in planes: n = [0, 0, 0]; n[axis] = 1; co = [0, 0, 0]; co[axis] = v; bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-5, plane_co=co, plane_no=n)
    dead = []
    for f in bm.faces:
        c = f.calc_center_median(); top = -99
        for b in boxes:
            if b[0] <= c.x <= b[1] and b[2] <= c.y <= b[3]: top = b[4]; break
        if c.z > top: dead.append(f)
    bmesh.ops.delete(bm, geom=dead, context='FACES'); bm.to_mesh(me); bm.free(); o.data = me; o.matrix_world = frame


def light(p, c, e, r=0.12, kind='POINT'):
    l = bpy.data.objects.new('L', bpy.data.lights.new('L', kind)); l.data.energy = e; l.data.color = c; l.location = to(p)
    if kind == 'POINT': l.data.shadow_soft_size = r; l.data.use_shadow = not INDOOR
    bpy.context.collection.objects.link(l); return l


def person(name, p, yaw):
    old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=str(BASE / f'Art/Characters/{name}.fbx'), use_anim=False); new = [o for o in bpy.data.objects if o not in old]; rig = next(o for o in new if o.type == 'ARMATURE')
    for o in new:
        for s in o.material_slots: s.material = material(s.material.name.split('.')[0]) if s.material.name.split('.')[0] in MATS['materials'] else s.material
    for n, side in (('LeftArm', 1), ('RightArm', -1)):
        for b in rig.pose.bones:
            if b.name.endswith(n): b.rotation_mode = 'XYZ'; b.rotation_euler = (-1.1, 0, 0)
    rig.matrix_world = Matrix.LocRotScale(to(p), spin(yaw), Vector((1, 1, 1))) @ rig.matrix_world


def shoot(name, eye, at, fov=26):
    c = bpy.data.objects.new('Camera', bpy.data.cameras.new('Camera')); bpy.context.collection.objects.link(c); scene.camera = c; e, a = to(eye), to(at); c.location = e; c.rotation_euler = (a - e).to_track_quat('-Z', 'Y').to_euler(); c.data.sensor_fit = 'VERTICAL'; c.data.angle = math.radians(fov)
    scene.render.engine = 'CYCLES'; q = scene.cycles; q.samples = SAMPLES; q.use_denoising = True; q.max_bounces = 4; q.diffuse_bounces = 2; q.transparent_max_bounces = 12; q.sample_clamp_indirect = 4
    try:
        pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices()
        for d in pr.devices: d.use = d.type == 'OPTIX'
        q.device = 'GPU'
    except Exception as x: print('no card:', x)
    scene.render.resolution_x, scene.render.resolution_y = W, H; v = scene.view_settings; v.view_transform = 'AgX'; v.look = 'AgX - Base Contrast'; q.film_exposure = 2 ** float(os.environ.get('EV', 0.4)) / (1.2 * 2 ** EV)
    w = bpy.data.worlds.new('W'); scene.world = w; w.use_nodes = True; b = w.node_tree.nodes['Background']; b.inputs[0].default_value = (*LOOK['skyMiddle'], 1); b.inputs[1].default_value = FILL; w.cycles.sampling_method = 'NONE'
    s = light((0, 60, 0), LOOK['moonColor'] if NIGHT else LOOK['sunColor'], LOOK['moonLux'] * 0.5 if NIGHT else LOOK['sunLux'], kind='SUN'); s.data.angle = 0.03; s.rotation_euler = to(tuple(map(float, os.environ.get('SUN', '-0.55,-0.85,0.5').split(',')))).to_track_quat('-Z', 'Y').to_euler()
    scene.render.image_settings.file_format = 'JPEG'; scene.render.image_settings.quality = 92; scene.render.filepath = f'{OUT}/{name}.jpg'; bpy.ops.render.render(write_still=True); print('wrote', scene.render.filepath)


def goods(s, open_=True):
    common, rare = STOCK[s['shop']]; both = common + (rare if os.environ.get('MERCHANT') == '1' else [])
    for q in s['slots']:
        if q['n'] < 0 or q['n'] >= len(both) or (q.get('outside') and not open_): continue
        n = both[q['n']]; name = f'ware_{n}' if f'ware_{n}' in CAT else n; turn = None
        if q.get('hangs'): turn = Quaternion((1, 0, 0), 0)
        elif name == n: turn = Quaternion((0, 1, 0), math.pi / 2)
        place(name, q['position'], q['yaw'], q.get('scale', 1), 0, turn)


if MODE == 'wares':
    names = sorted(n for n in CAT if n.startswith('ware_'))
    for i, n in enumerate(names): place(n, (-(i % 6) * 0.85, 0, (i // 6) * 0.8))
    f = bpy.data.meshes.new('f'); f.from_pydata([(-3, -9, 0), (9, -9, 0), (9, 9, 0), (-3, 9, 0)], [], [(0, 1, 2, 3)]); bpy.context.collection.objects.link(bpy.data.objects.new('f', f)); f.materials.append(material('plaster')); light((-2, 3, 2.5), (1, 0.8, 0.6), 160); shoot('wares', (-2.12, 5.2, 5.6), (-2.12, 0, 0.9), 34); sys.exit()

s = next(q for q in SHOPS if q['key'] == ARGS[2]); turn = float(ARGS[3]) if len(ARGS) > 3 else -45; dist = float(ARGS[4]) if len(ARGS) > 4 else 18
ROOM = MODE == 'room'; hp, hy = s['position'], math.radians(s['yaw'])
out = lambda x, z: (hp[0] + x * math.cos(hy) + z * math.sin(hy), hp[1], hp[2] - x * math.sin(hy) + z * math.cos(hy))
x0, x1, z0, z1 = s['room']; X, D = s['size'][0] / 2, s['size'][1] / 2
if len(ARGS) > 5: who = out(*map(float, ARGS[5].split(',')))
elif ROOM: who = out((x0 + x1) / 2, z1 - 1.6)
else: who = s['door']['step']
a = math.radians(turn); pitch = math.radians(float(os.environ.get('PITCH', 42))); away = (-math.sin(a), -math.cos(a)); at = (who[0], who[1] + 1, who[2]); eye = (at[0] + away[0] * dist * math.cos(pitch), at[1] + dist * math.sin(pitch), at[2] + away[1] * dist * math.cos(pitch))
frame = Matrix.LocRotScale(to(hp), spin(s['yaw']), Vector((1, 1, 1)))
# Ways to the camera along the axes of the house, in Unity's x of the house.
cx = away[0] * math.cos(hy) - away[1] * math.sin(hy); cz = away[0] * math.sin(hy) + away[1] * math.cos(hy)
boxes = None
if ROOM:
    # In Blender's space of the house x is Unity's -x and y is -z. Low walls on the sides of the camera, the others up to the ceiling.
    low, high = 1.0, s['height']; g = 0.62; bx = lambda a0, a1, b0, b1, top: (-a1, -a0, -b1, -b0, top); lx = (x1 - g if cx > 0.3 else 99, x0 + g if cx < -0.3 else -99); lz = (z1 - g if cz > 0.3 else 99, z0 + g if cz < -0.3 else -99); R = 60
    boxes = []
    if s.get('isOpen'): lx = (99, -99); lz = (99, -99)
    if lx[0] < 90: boxes.append(bx(lx[0], X + 0.1, -D - 0.1, D + 1.4, low))
    if lx[1] > -90: boxes.append(bx(-X - 0.1, lx[1], -D - 0.1, D + 1.4, low))
    if lz[0] < 90: boxes.append(bx(-X - 0.1, X + 0.1, lz[0], D + 1.4, low))
    if lz[1] > -90: boxes.append(bx(-X - 0.1, X + 0.1, -D - 0.1, lz[1], low))
    boxes.append(bx(-X - 0.1, X + 0.1, -D - 0.1, D + 1.4, high))
if not ROOM and cz < -0.3: boxes = [(-60, 60, -60, 60, 0.95)]  # The street stands behind this house, so all of it ends at the hip.
P = json.loads((BASE / 'World/placements.json').read_text())['placements']; seen = lambda p: math.hypot(p['position'][0] - at[0], p['position'][2] - at[2])
for p in P:
    if p['kind'] in ('garland', 'washing') and (ROOM or (p['position'][0] - at[0]) * away[0] + (p['position'][2] - at[2]) * away[1] > 0): continue
    big = p['kind'] in ('house', 'forge', 'church'); d = seen(p)
    if d > (24 if big else 15): continue
    o = place(p['mesh'], p['position'], p['yaw'], p.get('scale', 1), 0 if d < 16 else 1); mine = p['id'] == s['house'] or p['kind'] in ('shoproom', 'shopsign', 'shopawning')
    q = frame.inverted() @ to(p['position']); own = mine and abs(q.x) < X + 0.3 and abs(q.y) < D + 1.6
    if boxes and own: cut(o, (frame, boxes))
    elif big and not own:
        # Neighbours open where they would hide the room, and in the street where they hide the player.
        f2 = Matrix.LocRotScale(to(p['position']), spin(p['yaw']), Vector((1, 1, 1))); h = p.get('shape') or {}; near = (p['position'][0] - at[0]) * away[0] + (p['position'][2] - at[2]) * away[1]
        if near > 2: cut(o, (f2, [(-60, 60, -60, 60, 1.0)]))
# Doors stand open into the room; flaps lie flat before the windows.
is_open = os.environ.get('SHUT') != '1'
def moving():
    if s.get('isOpen'): return
    y = s['yaw']; parts = [place(f"shopleaf_{s['key']}_l", s['door']['left'], y - (100 if is_open else 0)), place(f"shopleaf_{s['key']}_r", s['door']['right'], y + (100 if is_open else 0))]
    if s['flaps']['hasWindow']: parts += [place(f"shoplow_{s['key']}", s['flaps']['low'], y, turn=Quaternion((1, 0, 0), 0 if is_open else -math.pi / 2)), place(f"shophigh_{s['key']}", s['flaps']['high'], y, turn=Quaternion((1, 0, 0), -math.pi / 2 if is_open else math.pi / 2))]
    if boxes:
        for o in parts: cut(o, (frame, boxes))
if s['key'] == 'chandler': place('shopwheel', out(1.9, -0.55)[:1] + (hp[1] + 1.95,) + out(1.9, -0.55)[2:], 20)
moving(); goods(s, is_open)
for q in s['swings']: place(q['part'], q['position'], s['yaw'])
fl = bpy.data.meshes.new('ground'); c = to((at[0], hp[1], at[2])); K = 30; fl.from_pydata([(c.x - K, c.y - K, c.z), (c.x + K, c.y - K, c.z), (c.x + K, c.y + K, c.z), (c.x - K, c.y + K, c.z)], [], [(0, 1, 2, 3)]); uv = fl.uv_layers.new(name='UVMap'); a_ = fl.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT')
for i, v in enumerate(((0, 0), (2 * K, 0), (2 * K, 2 * K), (0, 2 * K))): uv.data[i].uv = v; a_.data[i].color = (0.7, 0.72, 0.75, 1)
fl.materials.append(material('cobble')); bpy.context.collection.objects.link(bpy.data.objects.new('ground', fl))
for l in s['lights']: light(l['position'], l['color'], candela(l['intensity'] * 3.3 * 2 ** (max(0, LOOK['ev'] - 1.4) * 0.85)))
if NIGHT:
    for l in json.loads((BASE / 'World/lights.json').read_text())['lights']:
        if l['kind'] in ('lamp', 'candle') and math.hypot(l['position'][0] - at[0], l['position'][2] - at[2]) < 20: light(l['position'], l['color'], candela(l['intensity'] * BRIGHT))
if os.environ.get('PEOPLE', '1') == '1':
    try:
        person('hunter', who, math.degrees(math.atan2(-away[0], -away[1])) + 20)
        if ROOM and 'counter' in s: person('merchant', s['counter'][:3], s['counter'][3])
    except Exception as x: print('nobody:', x)
shoot(os.environ.get('NAME', f'{MODE}_{s["key"]}'), eye, at)
