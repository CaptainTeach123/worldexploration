"""
Pictures of a place at several times of day, drawn with Cycles from the exported files and the curve of World/day.json, at the
camera of the game. Fog, mist, exposure and grade are worked out afterwards from the depth, close to what HDRP does.
    python tools/unity/detail/picture.py <folder> <name> x,z [turn] [distance] [minutes ...]
The turn is that of the game, -45 at the beginning: the way that the camera looks. (Before the streets, shops and life were joined this drew the view from the
opposite side, so a picture of -45 from then shows what the game shows at 135.) Minutes are those of the twelve-minute day. SIZE, SAMPLES, CUT=0 (no cutaway), LANTERN=1 (the traveller holds a lantern) and FIGURES=<file> (people as the motion of the game poses them) come from the environment.
Shops are furnished from World/shops.json and Rules/Trade/Shops.cs, and stand open by day. Whoever stands in one sees it cut as NightShopCut does. The light is kept in .npz files, so that
    python tools/unity/detail/picture.py <folder> again <file.npz ...>
tries another fog or grade within seconds.
"""
import json, math, os, re, sys, zlib
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__)))); sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../../unity/Tools/ClipAudit'))
import lnm
from lnm import BASE
import cut
from day import Day, towards

day = Day()


def finish(file, minute, rgb, P, eye, floor, lights, albedo=None):
    """What HDRP does after the surfaces are lit: fog, mist, glow, exposure and grade."""
    from PIL import ImageFilter
    H, W = rgb.shape[:2]; cycle = minute / 12 % 1; v = day.all(cycle); sun, moon = day.path('sun', cycle), day.path('moon', cycle); lit = sun if sun[2] * v['sunLux'] > moon[2] * v['moonLux'] else moon; E, tint = (sun[2] * v['sunLux'], v['sunColor']) if lit is sun else (moon[2] * v['moonLux'], v['moonColor']); q = towards(lit[0], max(lit[1], 5)); scale = 2 ** v['ev'] * 1.2
    # HDRP lights shade with the whole sky, less what traced rays and corners take away. Cycles lets hardly any of it into a narrow street.
    if albedo is not None: rgb = rgb + albedo * np.array(v['skyMiddle']) * v['skyNits'] * 0.3
    rng = np.random.default_rng(4); soft = np.asarray(Image.fromarray(np.tile((rng.random((24, 24)) * 255).astype('u1'), (3, 3))).resize((1536, 1536), Image.BICUBIC))[512:1024, 512:1024] / 255; noise = lambda x, z, s: soft[np.floor(z * s * 21).astype(int) % 512, np.floor(x * s * 21).astype(int) % 512]
    # Height fog and ground mist, with the glow of lamps in it.
    ux, uy, uz = -P[..., 0], P[..., 2], -P[..., 1]; far = (np.abs(P).sum(-1) < 1e-6); D = np.stack([ux - eye[0], uy - eye[1], uz - eye[2]], -1); L = np.linalg.norm(D, axis=-1); L[far] = 120; D /= np.maximum(L, 1e-3)[..., None]; sigma = 1 / v['fogMetres']; optical = sigma * L * 0.8; gy = floor
    # Sheets of ground mist as MistField lays them: wisps with bare ground between them, 2.6 m high and thickest at the foot.
    sheets = min(1, v['mist'] * 0.72); low = np.zeros(L.shape); steps = 7; reach = np.maximum(0.08, -D[..., 1]); enter = np.maximum(0, (eye[1] - (gy + 2.25)) / reach); long = np.clip(L - enter, 0, 40)
    for q_ in range(steps): s_ = enter + long * (q_ + 0.5) / steps; mx, my, mz = eye[0] + D[..., 0] * s_, eye[1] + D[..., 1] * s_, eye[2] + D[..., 2] * s_; w_ = 0.62 * noise(mx + minute * 3, mz, 0.05) + 0.38 * noise(mx, mz + minute * 5, 0.16); mask = np.clip((w_ - 0.47) / 0.27, 0, 1); mask = mask * mask * (3 - 2 * mask); low += sheets / 2.6 * mask * np.clip((gy + 2.25 - my) / 1.95, 0, 1) * (my > gy - 1.5) * long / steps
    tr = np.exp(-(optical + low)); key_dir = np.array(q); cosang = (D * key_dir).sum(-1); ph = 0.25 / math.pi * (1 - 0.3 ** 2) / (1.09 - 0.6 * cosang) ** 1.5; amb = np.array(v['skyMiddle']) * v['skyNits']; inscatter = np.array(v['fogColor']) * (amb * 0.34 + np.array(tint) * (E * ph * 0.8 * min(1, 2.2 * math.sin(math.radians(lit[1]))))[..., None]); rgb = rgb * tr[..., None] + inscatter * (1 - tr[..., None])
    for row in lights:
        I0 = row[6]
        if I0 < 0.5: continue
        o = row[:3] - np.array(eye); b = (D * o).sum(-1); near_ = np.sqrt(np.maximum((o * o).sum() - b * b, 0.02)); rgb += (I0 / (4 * math.pi) * (sigma + sheets * 0.03) / near_ * (np.arctan((L - b) / near_) - np.arctan(-b / near_)))[..., None] * row[3:6] * 0.5
    # Exposure, bloom, grade and the filmic curve.
    x = rgb / scale; small = Image.fromarray(np.clip(np.maximum(x - 0.9, 0).mean(-1) * 40, 0, 255).astype('u1'))
    halo = np.asarray(small.filter(ImageFilter.GaussianBlur(W / 90))) / 40.0 + np.asarray(small.filter(ImageFilter.GaussianBlur(W / 28))) / 40.0; x = x + halo[..., None] * np.array([1, 0.62, 0.3]) * 0.22
    lum = (x * [0.2126, 0.7152, 0.0722]).sum(-1, keepdims=True); x = np.maximum(lum + (x - lum) * (1 + v['saturation'] / 100), 0); sh = np.exp(-lum * 9); x = x * (np.array(v['shadowTint']) * sh + np.array(v['lightTint']) * (1 - sh)); x = 0.18 * (np.maximum(x, 1e-6) / 0.18) ** (1 + v['contrast'] / 100); x = np.clip(x * (2.51 * x + 0.03) / (x * (2.43 * x + 0.59) + 0.14), 0, 1); yy, xx = np.mgrid[0:H, 0:W]; x *= (1 - 0.32 * np.clip(np.hypot((xx - W / 2) / W, (yy - H / 2) / H) * 1.5 - 0.35, 0, 1) ** 1.2)[..., None]
    Image.fromarray((np.where(x < 0.0031308, x * 12.92, 1.055 * np.maximum(x, 1e-9) ** (1 / 2.4) - 0.055) * 255).clip(0, 255).astype('u1')).save(file + '.jpg', quality=90); print('wrote', file + '.jpg', flush=True)


if sys.argv[2] == 'again':
    for f in sys.argv[3:]: d = np.load(f); finish(f[:-4], float(f[:-4].rsplit('_', 1)[1]), *[d[k].astype('f8') if d[k].ndim else float(d[k]) for k in ('rgb', 'P', 'eye', 'floor', 'lights', 'albedo') if k in d])
    sys.exit()
import bpy
import OpenEXR
from mathutils import Matrix, Quaternion, Vector

OUT, NAME = os.path.abspath(sys.argv[1]), sys.argv[2]; os.makedirs(OUT, exist_ok=True); FX, FZ = map(float, sys.argv[3].split(',')); TURN = math.radians((float(sys.argv[4]) if len(sys.argv) > 4 else -45) + 180); DIST = float(sys.argv[5]) if len(sys.argv) > 5 else 18; TIMES = [float(a) for a in sys.argv[6:]] or [0.5, 3.5, 6.35, 9.5]
SAMPLES = int(os.environ.get('SAMPLES', 12)); W, H = map(int, os.environ.get('SIZE', '1120x630').split('x')); LAMPS = float(os.environ.get('LAMPS', 2.8)); CUT = os.environ.get('CUT', '1') == '1'
bpy.ops.wm.read_factory_settings(use_empty=True); scene = bpy.context.scene; MATS = lnm.materials(); CAT = {c['name']: c for c in lnm.catalog()}
to = lambda p: Vector((-p[0], -p[2], p[1])); spin = lambda deg: Quaternion((0, 0, 1), -math.radians(deg)); read = lambda f: json.loads((BASE / 'World' / f).read_text())
made, images, meshes, knobs = {}, {}, {}, {}


def knob(t, name, colour=False):
    """A value that changes with the time of day, shared by all materials."""
    n = t.nodes.new('ShaderNodeRGB' if colour else 'ShaderNodeValue'); knobs.setdefault(name, []).append(n.outputs[0]); return n.outputs[0]


def image(path, data=False):
    if path not in images: i = bpy.data.images.load(str(BASE / 'Art' / path)); i.colorspace_settings.name = 'Non-Color' if data else 'sRGB'; i.alpha_mode = 'CHANNEL_PACKED'; images[path] = i
    return images[path]


def calc(t, op, a, b=None, c=None):
    n = t.nodes.new('ShaderNodeMath'); n.operation = op
    for k, v in enumerate((a, b, c)):
        if v is None: continue
        if hasattr(v, 'links'): t.links.new(v, n.inputs[k])
        else: n.inputs[k].default_value = v
    return n.outputs[0]


def times(t, a, b, op='MULTIPLY'):
    n = t.nodes.new('ShaderNodeVectorMath'); n.operation = op
    for k, v in enumerate((a, b)):
        if hasattr(v, 'links'): t.links.new(v, n.inputs[k])
        else: n.inputs[k].default_value = v if not isinstance(v, (int, float)) else (v,) * 3
    return n.outputs[0]


def blend(t, k, a, b):
    n = t.nodes.new('ShaderNodeMixRGB'); t.links.new(k, n.inputs[0])
    for i, v in ((1, a), (2, b)):
        if hasattr(v, 'links'): t.links.new(v, n.inputs[i])
        else: n.inputs[i].default_value = (*v, 1)
    return n.outputs[0]


def weather(t, col, rough, porous):
    """Wet stone after the night, and rime on what faces the sky, as in NightWeather."""
    g = t.nodes.new('ShaderNodeNewGeometry'); s = t.nodes.new('ShaderNodeSeparateXYZ'); t.links.new(g.outputs['Normal'], s.inputs[0]); up = calc(t, 'MAXIMUM', s.outputs[2], 0); nz = t.nodes.new('ShaderNodeTexNoise'); nz.inputs['Scale'].default_value = 1.3; nz.inputs['Detail'].default_value = 5; t.links.new(g.outputs['Position'], nz.inputs['Vector'])
    wet = calc(t, 'MULTIPLY', knob(t, 'wet'), calc(t, 'MULTIPLY', calc(t, 'ADD', calc(t, 'MULTIPLY', up, 0.65), 0.35), porous)); col = times(t, col, calc(t, 'SUBTRACT', 1, calc(t, 'MULTIPLY', wet, 0.5))); rough = calc(t, 'MULTIPLY', rough, calc(t, 'SUBTRACT', 1, calc(t, 'MULTIPLY', wet, 0.5)))
    lie = calc(t, 'MINIMUM', calc(t, 'MAXIMUM', calc(t, 'MULTIPLY', calc(t, 'SUBTRACT', calc(t, 'ADD', calc(t, 'MULTIPLY', knob(t, 'frost'), 1.05), calc(t, 'ADD', calc(t, 'MULTIPLY', up, 0.55), calc(t, 'MULTIPLY', nz.outputs[0], 0.5))), 1.48), 2.2), 0), 0.6); col = blend(t, lie, col, (0.5, 0.56, 0.62)); return col, rough


GRADES = {k: tuple(float(v.strip('f ')) for v in g.split(',')) for k, g in re.findall(r'\["(\w+)"\] = new Vector4\(([^)]*)\)', (BASE / 'Editor/World/MaterialStep.cs').read_text())}; ALIKE = {'hang_iron': 'grille', 'hang_board': 'board', 'hang_cloth': 'cloth', 'linen': 'cloth'}


def grade(t, c, g):
    """NightGrade of the shader: darker, with more step between light and dark, and drained of colour."""
    y = t.nodes.new('ShaderNodeRGBToBW'); t.links.new(c, y.inputs[0]); y = calc(t, 'MAXIMUM', y.outputs[0], 0.0001); grey = t.nodes.new('ShaderNodeCombineXYZ'); [t.links.new(y, grey.inputs[i]) for i in range(3)]; k = calc(t, 'MULTIPLY', calc(t, 'POWER', calc(t, 'MAXIMUM', calc(t, 'MULTIPLY', y, 7), 0.02), g[1]), g[0]); return times(t, times(t, times(t, c, g[2]), times(t, grey.outputs[0], 1 - g[2]), 'ADD'), k)


def material(name):
    if name in made: return made[name]
    d = MATS['materials'][name]; m = bpy.data.materials.new(name); made[name] = m; m.use_nodes = True; t = m.node_tree; N, L = t.nodes, t.links; N.clear(); out = N.new('ShaderNodeOutputMaterial'); b = N.new('ShaderNodeBsdfPrincipled'); last = b.outputs[0]
    k = 1 / d.get('tile', 1) if d.get('uvInMetres') else 1; uv = times(t, N.new('ShaderNodeUVMap').outputs[0], (k, k, 1)); col = N.new('ShaderNodeVertexColor'); col.layer_name = 'Col'
    def tex(key, data): q = N.new('ShaderNodeTexImage'); q.image = image(d[key], data); L.new(uv, q.inputs[0]); return q
    if d['kind'] == 'glass':
        # Leaded panes, lit from a room behind.
        b.inputs['Base Color'].default_value = (0.02, 0.02, 0.022, 1); b.inputs['Roughness'].default_value = 0.16; glow = times(t, tuple(d.get('glow', [0.9, 0.5, 0.25])), knob(t, 'windows')); u2 = N.new('ShaderNodeSeparateXYZ'); L.new(uv, u2.inputs[0]); a, c = calc(t, 'MULTIPLY', calc(t, 'ADD', u2.outputs[0], u2.outputs[1]), 5), calc(t, 'MULTIPLY', calc(t, 'SUBTRACT', u2.outputs[0], u2.outputs[1]), 5); e = lambda v: calc(t, 'ABSOLUTE', calc(t, 'SUBTRACT', calc(t, 'FRACT', v), 0.5)); lead = calc(t, 'LESS_THAN', calc(t, 'MAXIMUM', e(a), e(c)), 0.455); red = N.new('ShaderNodeSeparateColor'); L.new(col.outputs[0], red.inputs[0]); glow = times(t, glow, calc(t, 'MULTIPLY', lead, red.outputs[0]))
        if d.get('base'): glow = times(t, glow, tex('base', False).outputs[0])
        L.new(glow, b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 1
    elif d.get('base'):
        q = tex('base', False); c = q.outputs[0]
        if d.get('tint'): c = times(t, c, tuple(d['tint']))
        c = grade(t, c, (0.62, 0.16, 0.58, 0.9) if d['kind'] == 'foliage' else (0.62, 0.2, 0.5, 1) if d['kind'] == 'sculpt' else GRADES.get(ALIKE.get(name, name), (1, 0, 1, 1)))
        if d.get('vertexColour'): c = times(t, c, col.outputs[0])
        rough = d['roughness']
        if d.get('normal'): n = N.new('ShaderNodeNormalMap'); L.new(tex('normal', True).outputs[0], n.inputs[1]); L.new(n.outputs[0], b.inputs['Normal'])
        if d.get('mask'): q2 = tex('mask', True); s = N.new('ShaderNodeSeparateColor'); L.new(q2.outputs[0], s.inputs[0]); rough = calc(t, 'SUBTRACT', 1, q2.outputs[1]); L.new(calc(t, 'MULTIPLY', s.outputs[0], d.get('metallic', 0)), b.inputs['Metallic'])
        c, rough = weather(t, c, rough, d.get('porous') or 0.25); L.new(c, b.inputs['Base Color']); L.new(rough, b.inputs['Roughness'])
        if d['kind'] == 'foliage': mix = N.new('ShaderNodeMixShader'); L.new(calc(t, 'GREATER_THAN', q.outputs[1], d['alphaCutoff']), mix.inputs[0]); L.new(N.new('ShaderNodeBsdfTransparent').outputs[0], mix.inputs[1]); L.new(last, mix.inputs[2]); last = mix.outputs[0]
    elif d['kind'] == 'beam': last = N.new('ShaderNodeBsdfTransparent').outputs[0]
    else:
        c = d.get('color', [0.1] * 3); b.inputs['Base Color'].default_value = (*[min(1, v) for v in c], 1); b.inputs['Roughness'].default_value = d.get('roughness', 1)
        if d.get('vertexColour') and d['kind'] != 'unlit': L.new(times(t, col.outputs[0], tuple(c)), b.inputs['Base Color'])
        if d['kind'] == 'unlit': e = N.new('ShaderNodeEmission'); e.inputs[0].default_value = (*c, 1); L.new(knob(t, 'flame'), e.inputs[1]); last = e.outputs[0]
        elif name == 'ember': L.new(times(t, (1, 0.22, 0.04), calc(t, 'MULTIPLY', knob(t, 'flame'), 0.35)), b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 1
    if d.get('lid'):
        # As in NightGlow: the light of the open sky, and enough of the sun or the moon to tell a wall from a floor.
        g = N.new('ShaderNodeNewGeometry'); s = N.new('ShaderNodeSeparateXYZ'); L.new(g.outputs['Normal'], s.inputs[0]); dv = N.new('ShaderNodeVectorMath'); dv.operation = 'DOT_PRODUCT'; L.new(g.outputs['Normal'], dv.inputs[0]); L.new(knob(t, 'keyWay', True), dv.inputs[1]); shine = times(t, times(t, knob(t, 'lidSky', True), calc(t, 'ADD', 0.35, calc(t, 'MULTIPLY', s.outputs[2], 0.25))), times(t, knob(t, 'lidKey', True), calc(t, 'MAXIMUM', dv.outputs['Value'], 0)), 'ADD'); L.new(times(t, c, shine), b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 1
    if not d.get('doubleSided') and d['kind'] not in ('beam', 'unlit'):
        # Seen from behind these faces vanish in the game, but for the feet of walls that were cut.
        g = N.new('ShaderNodeNewGeometry'); lp = N.new('ShaderNodeLightPath'); z_ = N.new('ShaderNodeSeparateXYZ'); L.new(g.outputs['Position'], z_.inputs[0]); oi = N.new('ShaderNodeObjectInfo'); foot = calc(t, 'MULTIPLY', calc(t, 'GREATER_THAN', oi.outputs['Object Index'], 0.5), calc(t, 'LESS_THAN', z_.outputs[2], at[1] + 0.6)); inner = N.new('ShaderNodeBsdfDiffuse'); inner.inputs[0].default_value = (0.012, 0.011, 0.010, 1); hide = N.new('ShaderNodeMixShader'); L.new(calc(t, 'MULTIPLY', g.outputs['Backfacing'], foot), hide.inputs[0]); L.new(last, hide.inputs[1]); L.new(inner.outputs[0], hide.inputs[2]); last = hide.outputs[0]
        mix = N.new('ShaderNodeMixShader'); L.new(calc(t, 'MULTIPLY', calc(t, 'MULTIPLY', g.outputs['Backfacing'], calc(t, 'SUBTRACT', 1, foot)), lp.outputs['Is Camera Ray']), mix.inputs[0]); L.new(last, mix.inputs[1]); L.new(N.new('ShaderNodeBsdfTransparent').outputs[0], mix.inputs[2]); last = mix.outputs[0]
    L.new(last, out.inputs[0]); return m


def fill(me, P, F, uv=None, col=None):
    n = len(F); me.vertices.add(len(P)); me.vertices.foreach_set('co', np.asarray(P).astype('f4').ravel()); me.loops.add(n * 3); me.loops.foreach_set('vertex_index', np.asarray(F).astype('i4').ravel()); me.polygons.add(n); me.polygons.foreach_set('loop_start', np.arange(0, n * 3, 3, dtype='i4')); me.polygons.foreach_set('loop_total', np.full(n, 3, 'i4'))
    if uv is not None: me.uv_layers.new(name='UVMap').data.foreach_set('uv', uv[np.asarray(F).ravel()].astype('f4').ravel())
    if col is not None: a = me.color_attributes.new('Col', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', col.astype('f4').ravel())
    me.update(calc_edges=True); me.polygons.foreach_set('use_smooth', np.ones(n, bool))


def mesh(name, level):
    c = CAT[name]; level = min(level, len(c['lods']) - 1); key = (name, level)
    if key not in meshes:
        _, lods = lnm.read(BASE / 'Art/Meshes' / c['file']); m = lods[level]; me = bpy.data.meshes.new(f'{name}:{level}'); F = m.i[:, [0, 2, 1]]; fill(me, np.column_stack([-m.p[:, 0], -m.p[:, 2], m.p[:, 1]]), F, m.uv, m.c); me.normals_split_custom_set_from_vertices(np.column_stack([-m.n[:, 0], -m.n[:, 2], m.n[:, 1]]).tolist()); kind = np.zeros(len(F), 'i4')
        for k, p in enumerate(m.parts): me.materials.append(material(p['material'])); kind[p['indexStart'] // 3:(p['indexStart'] + p['indexCount']) // 3] = k
        me.polygons.foreach_set('material_index', kind); meshes[key] = me
    return meshes[key]


HOMES = json.loads((BASE / 'World/detail.json').read_text())['homes']; city = cut.Homes(HOMES); seen_as = None


def place(me, p=(0, 0, 0), yaw=0, s=(1, 1, 1), tilt=None, kind=0, tree=False, hollow=True, which=0):
    """Puts a mesh into the picture. What the cutaway does with it is decided here for the whole thing, and carried out by the nodes at the end."""
    o = bpy.data.objects.new(me.name, me); q = spin(yaw)
    if tilt: q = Vector((0, 0, 1)).rotation_difference(to((tilt[0], 1, tilt[1])).normalized()) @ q
    o.matrix_world = Matrix.LocRotScale(to(p), q, Vector((s[0], s[2], s[1]))); bpy.context.collection.objects.link(o); o['top'], o['open'], o['tube'], o['fx'], o['fz'] = 1e6, 0.0, 0.0, 0.0, 0.0; o['wide'] = 0.0; o['from'], o['to'] = 99.0, -99.0
    if not CUT or not seen_as: return o
    # In the room of a shop only the room itself is cut. See the nodes at the end.
    if room and not tree and (np.abs(room.into(p[0], p[2]) - room.shell[:2]) < room.shell[2:]).all() and kind: return o
    f = seen_as.fate(kind, p, yaw, s[0], tree, which=which); hip = floor + cut.HIP
    if f[0] == 'fades': o.visible_camera = f[1] < 0.5
    elif f[0] == 'gap': o['from'], o['to'] = float(f[1]), float(f[2])
    elif f[0] == 'sinks': o['top'] = hip + 12 * (1 - f[1]) ** 2 if f[1] > 0.02 else 1e6
    elif f[0] == 'house': o['top'], o['open'], o['fx'], o['fz'] = hip if f[1] > 0.5 else 1e6, 1.0, float(f[2][0]), float(f[2][1]); o['wide'] = seen_as.wide(f[2]) - 0.25
    else: o['tube'] = 1.0; o.pass_index = 1
    return o


def lid(name, p):
    """The lid over the houses that have sunk, and over no other. Its colours say to which house each corner belongs."""
    _, lods = lnm.read(BASE / 'Art/Meshes' / CAT[name]['file']); m = lods[0]; k = (m.i[:, 0]); f = np.round(m.c[k, :2] * 2 - 1); q = m.p[k][:, [0, 2]] - (m.c[k, 2:3] - 0.5) * 16 * f - (m.c[k, 3:4] - 0.5) * 16 * np.column_stack([f[:, 1], -f[:, 0]]); known = {}
    keep = np.array([known.setdefault((round(a), round(b)), seen_as.sunk(int(city.inside(a, b)[1]))) > 0.5 and not (room and (np.abs(room.into(a, b) - room.shell[:2]) < room.shell[2:]).all()) for a, b in q], bool); me = bpy.data.meshes.new('lid'); F = m.i[keep][:, [0, 2, 1]]
    if not len(F): return
    fill(me, np.column_stack([-m.p[:, 0], -m.p[:, 2], m.p[:, 1]]), F, m.uv, m.c); part = np.zeros(len(m.i), 'i4')
    for j, r in enumerate(m.parts): me.materials.append(material(r['material'])); part[r['indexStart'] // 3:(r['indexStart'] + r['indexCount']) // 3] = j
    me.polygons.foreach_set('material_index', part[keep]); o = place(me, p); o['tube'] = 0.0; o['open'] = 0.0; o['top'] = 1e6; o.visible_shadow = False


# --- The place ---------------------------------------------------------------------------------------------------------
w = read('world.json'); T = w['terrain']; ox, oz = T['origin']; S = T['tile']; cache = {}
def tile(x, z):
    k = (int((x - ox) // S), int((z - oz) // S))
    if k not in cache: cache[k] = (np.frombuffer((BASE / 'World' / f'Terrain/height_{k[0]}_{k[1]:02}.bytes').read_bytes(), '<u2').reshape(S + 1, S + 1) / 65535 * T['heightSpan'] + T['heightBase'], np.asarray(Image.open(BASE / 'World' / f'Terrain/ground_{k[0]}_{k[1]:02}.png')) / 255)
    return k, cache[k]
def height(x, z): k, (h, _) = tile(x, z); return h[int(z - oz - k[1] * S), int(x - ox - k[0] * S)]
floor = height(FX, FZ); bridge = w['bridge']; floor = bridge['position'][1] if math.hypot(FX - bridge['position'][0], FZ - bridge['position'][2]) < 24 and abs((FX - bridge['position'][0]) * math.cos(math.radians(bridge['yaw'])) - (FZ - bridge['position'][2]) * math.sin(math.radians(bridge['yaw']))) < 3.6 else floor; PITCH = math.radians(42); at = (FX, floor + 1.0, FZ); back = (math.sin(TURN) * math.cos(PITCH), math.sin(PITCH), math.cos(TURN) * math.cos(PITCH)); eye = tuple(at[i] + back[i] * DIST for i in range(3)); R = DIST * 1.5 + 4
room = next((r for r in cut.rooms() if r.holds(FX, FZ)), None); seen_as = cut.View((FX, floor, FZ), eye, city, room=room)
c = bpy.data.objects.new('Camera', bpy.data.cameras.new('Camera')); bpy.context.collection.objects.link(c); scene.camera = c; c.location = to(eye); c.rotation_euler = (to(at) - to(eye)).to_track_quat('-Z', 'Y').to_euler(); c.data.sensor_fit = 'VERTICAL'; c.data.angle = math.radians(26); c.data.clip_end = 900; bpy.context.view_layer.update(); view = c.matrix_world.inverted()
half = math.tan(math.radians(13)); wide = half * W / H
def seen(p, r):
    """Whether a thing can be in the picture. Things that stand outside may still throw a shadow into it, so they are kept to a third of the way."""
    v = view @ to(p); return -v.z + r > 1 and abs(v.x) < -v.z * wide + r and abs(v.y) < -v.z * half + r
near = lambda p: math.dist(p, eye); lod = lambda n, d: next((i for i, l in enumerate(CAT[n]['lods']) if d < l['until']), None); count = 0
n = int(R + 14) * 2; X, Z = np.meshgrid(np.arange(int(FX) - n // 2, int(FX) - n // 2 + n + 1), np.arange(int(FZ) - n // 2, int(FZ) - n // 2 + n + 1)); h = np.zeros(X.shape); g = np.zeros((*X.shape, 4))
for j in range(n + 1):
    for i in range(n + 1): k, (a, b) = tile(X[j, i], Z[j, i]); u, v = X[j, i] - ox - k[0] * S, Z[j, i] - oz - k[1] * S; h[j, i] = a[v, u]; g[j, i] = b[S - 1 - v, u]
idx = np.arange((n + 1) ** 2).reshape(n + 1, n + 1); a, b, cc, d = (q.ravel() for q in (idx[:-1, :-1], idx[:-1, 1:], idx[1:, :-1], idx[1:, 1:])); me = bpy.data.meshes.new('ground'); fill(me, np.column_stack([-X.ravel(), -Z.ravel(), h.ravel()]), np.vstack([np.column_stack([a, b, cc]), np.column_stack([b, d, cc])]), np.column_stack([X.ravel(), Z.ravel()]), g.reshape(-1, 4))
way = np.array([list(p[::2]) for p in w['road']['points']]); fine = np.concatenate([way[:-1] + (way[1:] - way[:-1]) * k / 8 for k in range(8)]); from scipy.spatial import cKDTree
dist, at_ = cKDTree(way).query(np.column_stack([X.ravel(), Z.ravel()])); i0 = np.clip(at_, 1, len(way) - 2); best = np.full(len(at_), 99.0)
for a_, b_ in ((i0 - 1, i0), (i0, i0 + 1)):
    P_, Q_ = way[a_], way[b_]; d_ = Q_ - P_; f_ = np.column_stack([X.ravel(), Z.ravel()]) - P_; k_ = np.clip((f_ * d_).sum(1) / (d_ ** 2).sum(1), 0, 1); r_ = f_ - d_ * k_[:, None]; s_ = np.sign(d_[:, 0] * f_[:, 1] - d_[:, 1] * f_[:, 0]) * np.hypot(r_[:, 0], r_[:, 1]); best = np.where(np.abs(s_) < np.abs(best), s_, best)
dark_ = me.attributes.new('Under', 'FLOAT', 'POINT'); dark_.data.foreach_set('value', np.array([v_ for v_ in cut.smooth(0.06, 0.3, city.inside(X.ravel(), Z.ravel())[0])], 'f4')); a = me.attributes.new('Way', 'FLOAT', 'POINT'); a.data.foreach_set('value', np.clip(best, -8, 8).astype('f4'))
m = bpy.data.materials.new('ground'); m.use_nodes = True; t = m.node_tree; bs = t.nodes['Principled BSDF']; uv = t.nodes.new('ShaderNodeUVMap').outputs[0]; vc = t.nodes.new('ShaderNodeVertexColor'); vc.layer_name = 'Col'; sep = t.nodes.new('ShaderNodeSeparateColor'); t.links.new(vc.outputs[0], sep.inputs[0]); cur = nrm = rgh = None
for l, ch in zip(MATS['terrain']['layers'][:4], [None, 1, 0, 2]):
    s = times(t, uv, 1 / l['tile']); tx = []
    for key in ('base', 'normal', 'mask'): q = t.nodes.new('ShaderNodeTexImage'); q.image = image(l[key], key != 'base'); t.links.new(s, q.inputs[0]); tx.append(q)
    if cur is None: cur, nrm, rgh = tx[0].outputs[0], tx[1].outputs[0], tx[2].outputs[1]; continue
    r = t.nodes.new('ShaderNodeMapRange'); r.inputs[1].default_value, r.inputs[2].default_value = l['from'], l['to']; t.links.new(sep.outputs[ch], r.inputs[0]); cur = blend(t, r.outputs[0], cur, tx[0].outputs[0]); nrm = blend(t, r.outputs[0], nrm, tx[1].outputs[0]); rgh = blend(t, r.outputs[0], rgh, tx[2].outputs[1])
def speck(scale, turn=(0, 0)):
    q = t.nodes.new('ShaderNodeTexImage'); q.image = image('Textures/noise.png', True); t.links.new(times(t, times(t, uv, scale), (*turn, 0), 'ADD'), q.inputs[0]); s = t.nodes.new('ShaderNodeSeparateColor'); t.links.new(q.outputs[0], s.inputs[0]); return s.outputs
def ramp(x, lo, hi): r = t.nodes.new('ShaderNodeMapRange'); r.interpolation_type = 'SMOOTHSTEP'; r.inputs[1].default_value, r.inputs[2].default_value = lo, hi; t.links.new(x, r.inputs[0]); return r.outputs[0]
# From here on the same sums as NightSurface for the ground in Shaders/NightSurface.hlsl.
sw = t.nodes.new('ShaderNodeTexImage'); plan_ = bpy.data.images.load(str(BASE / 'World/Terrain/streets.png')); plan_.colorspace_settings.name = 'Non-Color'; plan_.alpha_mode = 'CHANNEL_PACKED'; sw.image = plan_; sw.extension = 'CLIP'; t.links.new(times(t, times(t, uv, 1 / 256), (0.5, 0.5, 0), 'ADD'), sw.inputs[0]); s3 = t.nodes.new('ShaderNodeSeparateColor'); t.links.new(sw.outputs[0], s3.inputs[0]); sa = sw.outputs[1]
half_ = lambda q: calc(t, 'MULTIPLY', calc(t, 'SUBTRACT', calc(t, 'MULTIPLY', q, 2), 1.0039), calc(t, 'GREATER_THAN', sa, 0.004) if q is s3.outputs[0] else calc(t, 'GREATER_THAN', q, 0.0001)); across_, wear_, damp_ = half_(s3.outputs[0]), half_(s3.outputs[1]), half_(s3.outputs[2]); far_ = calc(t, 'ABSOLUTE', across_)
def smoother(x, lo, hi): r = t.nodes.new('ShaderNodeMapRange'); r.interpolation_type = 'SMOOTHSTEP'; r.inputs[1].default_value, r.inputs[2].default_value = min(lo, hi), max(lo, hi); t.links.new(x, r.inputs[0]); return r.outputs[0] if lo < hi else calc(t, 'SUBTRACT', 1, r.outputs[0])
broadway = calc(t, 'MULTIPLY', sa, smoother(calc(t, 'ADD', far_, calc(t, 'MULTIPLY', calc(t, 'SUBTRACT', speck(0.13)[0], 0.5), 0.35)), 0.62, 0.38)); big = []
turned_ = t.nodes.new('ShaderNodeMapping'); turned_.inputs['Rotation'].default_value = (0, 0, math.pi / 2); t.links.new(times(t, uv, 0.68 / MATS['terrain']['layers'][3]['tile']), turned_.inputs[0])
for key in ('base', 'normal', 'mask'): q = t.nodes.new('ShaderNodeTexImage'); q.image = image(MATS['terrain']['layers'][3][key], key != 'base'); t.links.new(turned_.outputs[0], q.inputs[0]); big.append(q)
cur, nrm, rgh = blend(t, broadway, cur, big[0].outputs[0]), blend(t, broadway, nrm, big[1].outputs[0]), blend(t, broadway, rgh, big[2].outputs[1]); edge_ = calc(t, 'MULTIPLY', sa, smoother(far_, 0.35, 0.95))
sr = t.nodes.new('ShaderNodeSeparateColor'); t.links.new(rgh, sr.inputs[0]); relief = sr.outputs[1]; mud, cobble = ramp(sep.outputs[0], 0.22, 0.78), ramp(sep.outputs[2], 0.36, 0.72); bare = calc(t, 'SUBTRACT', 1, cobble); broad, close, patch = speck(0.021), speck(0.13), speck(0.057, (0.31, 0.77))
damp = calc(t, 'MULTIPLY', ramp(calc(t, 'ADD', calc(t, 'MULTIPLY', patch[0], 0.7), calc(t, 'MULTIPLY', close[1], 0.3)), 0.52, 0.68), calc(t, 'ADD', calc(t, 'MULTIPLY', bare, 0.65), 0.35)); tone = calc(t, 'ADD', 0.62, calc(t, 'MULTIPLY', ramp(calc(t, 'ADD', calc(t, 'MULTIPLY', broad[0], 0.4), calc(t, 'MULTIPLY', close[0], 0.6)), 0.38, 0.74), 0.8))
wv = t.nodes.new('ShaderNodeAttribute'); wv.attribute_name = 'Way'; lane = calc(t, 'ABSOLUTE', calc(t, 'ADD', wv.outputs['Fac'], calc(t, 'MULTIPLY', calc(t, 'SUBTRACT', close[0], 0.55), 0.6))); rut = calc(t, 'MULTIPLY', calc(t, 'MULTIPLY', ramp(calc(t, 'ABSOLUTE', calc(t, 'SUBTRACT', lane, 0.80)), 0.30, 0.06), mud), calc(t, 'MULTIPLY', ramp(patch[1], 0.40, 0.58), bare))
hue = blend(t, ramp(broad[1], 0.42, 0.70), (1.10, 1.0, 0.86), (0.92, 1.0, 1.05)); cur = times(t, times(t, grade(t, cur, (0.80, 0.34, 0.60, 0.9)), hue), calc(t, 'MULTIPLY', tone, calc(t, 'SUBTRACT', 1, calc(t, 'MULTIPLY', calc(t, 'MAXIMUM', damp, rut), 0.5))))
town_ = calc(t, 'MULTIPLY', cobble, float(math.hypot(FX, FZ) < 122)); cur = times(t, cur, blend(t, town_, (1, 1, 1), (0.76, 0.80, 0.85))); cur = times(t, cur, calc(t, 'MULTIPLY', calc(t, 'ADD', 1, calc(t, 'ADD', calc(t, 'MULTIPLY', calc(t, 'MAXIMUM', wear_, 0), 0.34), calc(t, 'MULTIPLY', calc(t, 'MINIMUM', wear_, 0), 0.62))), calc(t, 'SUBTRACT', 1, calc(t, 'MULTIPLY', edge_, 0.2))))
ud = t.nodes.new('ShaderNodeAttribute'); ud.attribute_name = 'Under'; bk = t.nodes.new('ShaderNodeTexBrick'); bk.inputs['Scale'].default_value = 1; bk.inputs['Brick Width'].default_value = 2.7; bk.inputs['Row Height'].default_value = 0.22; bk.inputs['Mortar Size'].default_value = 0.008; bk.inputs['Color1'].default_value = (0.019, 0.014, 0.010, 1); bk.inputs['Color2'].default_value = (0.049, 0.036, 0.026, 1); bk.inputs['Mortar'].default_value = (0.005, 0.004, 0.003, 1); t.links.new(uv, bk.inputs['Vector']); cur = blend(t, ud.outputs['Fac'], cur, bk.outputs['Color'])
g_ = t.nodes.new('ShaderNodeNewGeometry'); n_ = t.nodes.new('ShaderNodeSeparateXYZ'); t.links.new(g_.outputs['Normal'], n_.inputs[0]); up = n_.outputs[2]; soak = calc(t, 'ADD', calc(t, 'ADD', knob(t, 'wet'), calc(t, 'MULTIPLY', damp, 0.22)), calc(t, 'ADD', calc(t, 'MULTIPLY', mud, 0.12), calc(t, 'MULTIPLY', cobble, 0.1))); joint = calc(t, 'MULTIPLY', relief, 0.5)
dry = t.nodes.new('ShaderNodeMapRange'); dry.interpolation_type = 'SMOOTHSTEP'; t.links.new(soak, dry.inputs[0]); t.links.new(joint, dry.inputs[1]); t.links.new(calc(t, 'ADD', joint, 0.5), dry.inputs[2]); wet = dry.outputs[0]; cur = times(t, cur, calc(t, 'SUBTRACT', 1, calc(t, 'MULTIPLY', wet, 0.46))); rough = calc(t, 'SUBTRACT', 1, sr.outputs[0]); rough = calc(t, 'ADD', calc(t, 'MULTIPLY', rough, calc(t, 'SUBTRACT', 1, wet)), calc(t, 'MULTIPLY', calc(t, 'SUBTRACT', 0.48, calc(t, 'MULTIPLY', relief, 0.10)), wet))
hollow = speck(0.045); level = calc(t, 'MULTIPLY', calc(t, 'ADD', calc(t, 'MULTIPLY', hollow[0], 0.75), calc(t, 'MULTIPLY', hollow[1], 0.35)), calc(t, 'MULTIPLY', calc(t, 'ADD', 0.62, calc(t, 'MULTIPLY', calc(t, 'MAXIMUM', calc(t, 'MULTIPLY', mud, 0.5), cobble), 0.38)), ramp(up, 0.93, 0.99))); level = calc(t, 'ADD', level, calc(t, 'ADD', calc(t, 'ADD', calc(t, 'MULTIPLY', rut, 0.22), calc(t, 'MULTIPLY', damp, 0.07)), calc(t, 'ADD', calc(t, 'MULTIPLY', calc(t, 'MAXIMUM', damp_, 0), 0.2), calc(t, 'MULTIPLY', calc(t, 'MINIMUM', damp_, 0), 0.9))))
water = calc(t, 'MULTIPLY', calc(t, 'SUBTRACT', calc(t, 'SUBTRACT', calc(t, 'ADD', level, calc(t, 'MULTIPLY', wet, 0.62)), calc(t, 'SUBTRACT', 0.98, calc(t, 'MULTIPLY', cobble, 0.04))), calc(t, 'MULTIPLY', calc(t, 'SUBTRACT', relief, 0.5), 0.3)), 5); water.node.use_clamp = True; cur = times(t, cur, calc(t, 'SUBTRACT', 1, calc(t, 'MULTIPLY', water, 0.58))); rough = calc(t, 'ADD', calc(t, 'MULTIPLY', rough, calc(t, 'SUBTRACT', 1, water)), calc(t, 'MULTIPLY', water, 0.10))
cur, rough = weather(t, cur, rough, 0.0); t.links.new(cur, bs.inputs['Base Color']); t.links.new(rough, bs.inputs['Roughness']); nm = t.nodes.new('ShaderNodeNormalMap'); t.links.new(nrm, nm.inputs[1]); t.links.new(calc(t, 'MULTIPLY', calc(t, 'SUBTRACT', 1, water), 1.2), nm.inputs[0]); t.links.new(nm.outputs[0], bs.inputs['Normal']); me.materials.append(m); place(me)
for p in read('placements.json')['placements']:
    if p['kind'] == 'lid':
        if CUT: lid(p['mesh'], p['position'])
        continue
    size = CAT[p['mesh']]['size']; r = max(size) * p['scale'] * 0.7; mid = (p['position'][0], p['position'][1] + size[1] / 2, p['position'][2])
    if not seen(mid, r + (min(9, size[1]) if size[1] > 2 else 0.4)): continue
    k = lod(p['mesh'], max(0, near(p['position']) - max(size) / 2))
    if k is not None: place(mesh(p['mesh'], k), p['position'], p['yaw'], (p['scale'],) * 3, p.get('lean'), kind_ := cut.kind_of(p['mesh'], CAT, lnm), which=cut.which(kind_, p['mesh'])); count += 1
I = read('instances.json'); tr = np.fromfile(BASE / 'World/trees.bytes', dtype=[('p', '<f4', 3), ('yaw', '<f4'), ('s', '<f4'), ('h', '<f4'), ('mesh', '<u2'), ('tint', '<u2')])
for q in tr[np.hypot(tr['p'][:, 0] - FX, tr['p'][:, 2] - FZ) < R + 6]:
    if seen(tuple(q['p']), 9): name = I['trees']['meshes'][q['mesh']]; place(mesh(name, lod(name, near(q['p'])) or 0), q['p'], q['yaw'], (q['s'], q['h'], q['s']), tree=True); count += 1
(kx, kz), _ = tile(FX, FZ); f = BASE / 'World' / f'Undergrowth/plants_{kx}_{kz:02}.bytes'
if f.exists():
    d = zlib.decompress(f.read_bytes(), -15); n = len(d) // 14; u = np.frombuffer(d[:10 * n], '<u2').reshape(5, n).astype('f8'); sl = np.frombuffer(d[10 * n:12 * n], 'i1').reshape(2, n) / 100; ms = np.frombuffer(d[12 * n:13 * n], 'u1'); x = ox + (kx + u[0] / 65535) * S; z = oz + (kz + u[2] / 65535) * S; y = u[1] / 65535 * T['heightSpan'] + T['heightBase']
    for i in np.flatnonzero(np.hypot(x - FX, z - FZ) < R):
        if not seen((x[i], y[i], z[i]), 0.6): continue
        q = I['undergrowth']['meshes'][ms[i]]; k = lod(q, max(0, near((x[i], y[i], z[i])) - 8))
        if k is not None: place(mesh(q, k), (x[i], y[i], z[i]), u[3, i] / 65535 * 360, (u[4, i] / 1000,) * 3, tilt=tuple(sl[:, i]) if sl[:, i].any() else None); count += 1

# --- Shops -------------------------------------------------------------------------------------------------------------
SHOPS = read('shops.json')['shops']; _trade = (BASE / 'Rules/Trade/Shops.cs').read_text(encoding='utf-8-sig'); _names = [n for n in re.findall(r'(\w+)', re.search(r'enum ShopId\s*\{([^}]*)\}', ''.join(f.read_text(encoding='utf-8-sig') for f in (BASE / 'Rules').rglob('*.cs') if 'enum ShopId' in f.read_text(encoding='utf-8-sig')))[1])]
_lists = [[w.lower() for w in re.findall(r'(?:ItemId|WeaponId)\.(\w+)', l)] for l in re.findall(r'new Goods\[\] \{([^}]*)\}', _trade)]; STOCK = {n: _lists[i] for i, n in enumerate(_names) if i < len(_lists)}
OPENS = os.environ.get('SHOPS', '1' if 0.55 < TIMES[0] < 6.6 else '0') == '1'; INDOOR = []
for s in SHOPS:
    if math.hypot(s['middle'][0] - FX, s['middle'][2] - FZ) > 27: continue
    y = s['yaw']; is_open = OPENS or s.get('isOpen')
    def part(name, p, yaw_=y, turn=None, k=1.0):
        if name not in CAT: print('no mesh', name); return
        o = place(mesh(name, 0), p, yaw_, (k,) * 3, kind=cut.kind_of(name, CAT, lnm))
        if turn: l_, r_, s_ = o.matrix_world.decompose(); o.matrix_world = Matrix.LocRotScale(l_, r_ @ turn, s_)
    if not s.get('isOpen'):
        part(f"shopleaf_{s['key']}_l", s['door']['left'], y - (90 if is_open else 0)); part(f"shopleaf_{s['key']}_r", s['door']['right'], y + (90 if is_open else 0))
        if s['flaps']['hasWindow']: part(f"shoplow_{s['key']}", s['flaps']['low'], turn=Quaternion((1, 0, 0), 0 if is_open else -math.pi / 2)); part(f"shophigh_{s['key']}", s['flaps']['high'], turn=Quaternion((1, 0, 0), -math.pi / 2 if is_open else math.pi / 2))
    for q in s['slots']:
        l = STOCK.get(s['shop'], [])
        if not 0 <= q['n'] < len(l) or q.get('outside') and not is_open: continue
        n = f"ware_{l[q['n']]}"; part(n if n in CAT else l[q['n']], q['position'], q['yaw'], None if n in CAT or q.get('hangs') else Quaternion((0, 1, 0), math.pi / 2), q.get('scale', 1))
    for q in s['swings']: part(q['part'], q['position'])
    INDOOR += [{**l, 'kind': 'shop', 'open': is_open} for l in s['lights']]
if os.environ.get('FIGURES'):
    import struct
    d = open(os.environ['FIGURES'], 'rb').read(); at_ = 0; dyed = {}
    def word():
        global at_; n = shift = 0
        while True:
            b = d[at_]; at_ += 1; n |= (b & 127) << shift; shift += 7
            if b < 128: break
        at_ += n; return d[at_ - n:at_].decode()
    word(); many = struct.unpack_from('<i', d, at_)[0]; at_ += 4
    for _ in range(many):
        key = word(); n = struct.unpack_from('<i', d, at_)[0]; at_ += 4; p, uv_, c_ = (np.frombuffer(d, '<f4', n * k, at_ + o).reshape(n, k) for k, o in ((3, 0), (2, n * 12), (3, n * 20))); at_ += n * 32; new = d[at_]; at_ += 1; pic = None
        if new: pic = np.frombuffer(d, 'u1', 512 * 512 * 3, at_).reshape(512, 512, 3); at_ += 512 * 512 * 3
        if key not in dyed:
            m = bpy.data.materials.new('figure ' + key); m.use_nodes = True; t = m.node_tree; b = t.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = 0.85; vc = t.nodes.new('ShaderNodeVertexColor'); vc.layer_name = 'Col'
            if pic is not None:
                im = bpy.data.images.new(key, 512, 512); im.colorspace_settings.name = 'sRGB'; im.pixels.foreach_set(np.concatenate([pic[::-1], np.full((512, 512, 1), 255, 'u1')], 2).astype('f4').ravel() / 255); tx = t.nodes.new('ShaderNodeTexImage'); tx.image = im; t.links.new(times(t, tx.outputs[0], 0.62), b.inputs['Base Color'])
            else: t.links.new(times(t, vc.outputs[0], 0.7), b.inputs['Base Color'])
            dyed[key] = m
        me = bpy.data.meshes.new('figure'); fill(me, np.column_stack([-p[:, 0], -p[:, 2], p[:, 1]]), np.arange(n).reshape(-1, 3)[:, [0, 2, 1]], uv_, np.column_stack([c_, np.ones(n)])); me.materials.append(dyed[key]); o = bpy.data.objects.new('figure', me); bpy.context.collection.objects.link(o)
DETAIL = read('detail.json')
def marks(key, list_, upright):
    K = MATS[key]; m = bpy.data.materials.new(key); m.use_nodes = True; t = m.node_tree; b = t.nodes['Principled BSDF']; q = t.nodes.new('ShaderNodeTexImage'); q.image = image(K['base']); col, rough = weather(t, q.outputs[0], 0.75, 0.5); t.links.new(col, b.inputs['Base Color']); t.links.new(rough, b.inputs['Roughness']); t.links.new(q.outputs[1], b.inputs['Alpha']); n = K['across']
    for i, k in enumerate(list_):
        if not seen(k['position'], 2): continue
        u, v = k['picture'] % n / n, 1 - (k['picture'] // n) / n; a, l = k['size'][0] / 2, k['size'][1] / 2; me = bpy.data.meshes.new(key); P = [(-a, 0, -l), (a, 0, -l), (a, 0, l), (-a, 0, l)] if upright else [(-a, -l, 0), (a, -l, 0), (a, l, 0), (-a, l, 0)]; fill(me, np.array(P), np.array([(0, 1, 2), (0, 2, 3)]), np.array([(u, v - 1 / n), (u + 1 / n, v - 1 / n), (u + 1 / n, v), (u, v)])); me.materials.append(m); y = math.radians(k['yaw']); off = 0.055 + (i % 7) * 0.001 if upright else 0; place(me, (k['position'][0] + math.sin(y) * off, k['position'][1] + (0 if upright else 0.03 + (i % 40) * 0.0004), k['position'][2] + math.cos(y) * off), k['yaw'])
marks('marks', read('marks.json')['marks'], False); marks('wallMarks', DETAIL['walls'], True)
for p in w['people']:
    if not seen(p['position'], 2) or os.environ.get('PEOPLE') == '0': continue
    look = p['look']; who = 'guard' if look in (1, 5, 6) else 'townswoman' if look in (2, 9) or (look >= 20 and look % 5 in (1, 3)) else 'townsman'; old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=str(BASE / f'Art/Characters/{who}.fbx'), use_anim=False); new = [o for o in bpy.data.objects if o not in old]; rig = next(o for o in new if o.type == 'ARMATURE')
    for o in new:
        if o.type == 'MESH':
            for s in o.material_slots: s.material = material(s.material.name.split('.')[0])
    rig.matrix_world = Matrix.LocRotScale(to(p['position']), spin(p['yaw']), Vector((1, 1, 1))) @ rig.matrix_world
if os.environ.get('PLAYER') != '0':
    old = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=str(BASE / 'Art/Characters/hunter.fbx'), use_anim=False); new = [o for o in bpy.data.objects if o not in old]; rig = next(o for o in new if o.type == 'ARMATURE')
    for o in new:
        if o.type == 'MESH':
            for q in o.material_slots: q.material = material(q.material.name.split('.')[0])
    rig.matrix_world = Matrix.LocRotScale(to((FX, floor, FZ)), spin(math.degrees(TURN) + 215), Vector((1, 1, 1))) @ rig.matrix_world
lamps = []
HELD = [{'kind': 'candle', 'always': True, 'position': [FX + 0.45, floor + 1.15, FZ + 0.3], 'color': [1, 0.6, 0.28], 'intensity': 38, 'radius': 14}] if os.environ.get('LANTERN') == '1' else []
for l in HELD + read('lights.json')['lights'] + [{**r, 'kind': 'candle', 'always': True} for r in DETAIL['rooms']] + INDOOR:
    if not seen(l['position'], l['radius']): continue
    p = bpy.data.objects.new('L', bpy.data.lights.new('L', 'POINT')); p.data.shadow_soft_size = 0.07; p.data.color = l['color']; p.location = to(l['position']); bpy.context.collection.objects.link(p); lamps.append((l, p))
for o in bpy.data.objects:
    if 'from' not in o: o['from'], o['to'] = 99.0, -99.0
    if 'top' not in o: o['top'], o['open'], o['tube'], o['fx'], o['fz'] = 1e6, 0.0, 0.0, 0.0, 0.0
if CUT:
    V, F = to(eye), to(at); ax = F - V; hip = floor + cut.HIP; plot = bpy.data.images.new('homes', cut.Homes.N, cut.Homes.N, float_buffer=True, is_data=True); plot.pixels.foreach_set(np.repeat(city.byte.ravel()[:, None] / 255, 4, 1).astype('f4').ravel())
    for m in [m for m in bpy.data.materials if m.use_nodes and m.name not in ('ground', 'marks') and not m.name.startswith('figure') and MATS['materials'].get(m.name.split('.')[0], {}).get('kind') != 'character']:
        # The sums of NightCutaway and of ClipAudit/cut.py, for what is not decided for the whole thing in `place`.
        t = m.node_tree; o = next(q for q in t.nodes if q.type == 'OUTPUT_MATERIAL'); src = o.inputs[0].links[0].from_socket; P_ = t.nodes.new('ShaderNodeNewGeometry').outputs['Position']; clip = lambda a: calc(t, 'MINIMUM', calc(t, 'MAXIMUM', a, 0), 1); less = lambda a, b: calc(t, 'LESS_THAN', a, b); both = lambda *a: a[0] if len(a) == 1 else calc(t, 'MULTIPLY', a[0], both(*a[1:]))
        def vec(op, a, b=None, out='Vector'):
            n = t.nodes.new('ShaderNodeVectorMath'); n.operation = op
            for k, v in enumerate((a, b)):
                if v is None: continue
                if hasattr(v, 'links'): t.links.new(v, n.inputs[k])
                else: n.inputs[k].default_value = v
            return n.outputs[out]
        def own(name): n = t.nodes.new('ShaderNodeAttribute'); n.attribute_type = 'OBJECT'; n.attribute_name = name; return n.outputs['Fac']
        def scaled(v, k): n = t.nodes.new('ShaderNodeVectorMath'); n.operation = 'SCALE'; [t.links.new(v, n.inputs[0]) if hasattr(v, 'links') else setattr(n.inputs[0], 'default_value', v)]; t.links.new(k, n.inputs['Scale']); return n.outputs[0]
        s_ = vec('SUBTRACT', P_, tuple(V)); al = vec('DOT_PRODUCT', s_, tuple(ax / ax.dot(ax)), 'Value'); away = vec('DISTANCE', s_, scaled(tuple(ax), al), 'Value'); sz = t.nodes.new('ShaderNodeSeparateXYZ'); t.links.new(P_, sz.inputs[0]); up = sz.outputs[2]; near_ = calc(t, 'ADD', 0.45, calc(t, 'MULTIPLY', clip(al), 0.55))
        # Trees, churches and walls: the tube round the line of sight, as wide as the picture near the camera.
        k_ = clip(calc(t, 'DIVIDE', calc(t, 'SUBTRACT', 0.92, al), 0.22)); rad = calc(t, 'MULTIPLY', cut.RADIUS, near_)
        if m.name in cut.TREES or not MATS['materials'].get(m.name, {}).get('doubleSided'): rad = calc(t, 'MAXIMUM', rad, calc(t, 'MULTIPLY', calc(t, 'MULTIPLY', al, 13), calc(t, 'MULTIPLY', calc(t, 'MULTIPLY', k_, k_), calc(t, 'SUBTRACT', 3, calc(t, 'MULTIPLY', k_, 2)))))
        tube = both(own('tube'), clip(calc(t, 'DIVIDE', calc(t, 'SUBTRACT', rad, away), calc(t, 'MULTIPLY', rad, 0.12))), clip(calc(t, 'MULTIPLY', calc(t, 'SUBTRACT', 0.965, al), 60)), clip(calc(t, 'MULTIPLY', calc(t, 'ADD', calc(t, 'SUBTRACT', up, at[1]), 0.45), 6)))
        # Houses: the street round the player, his own body, and the place of the camera.
        g_ = vec('ADD', tuple(V), scaled(s_, calc(t, 'DIVIDE', V.z - floor, calc(t, 'MAXIMUM', calc(t, 'SUBTRACT', V.z, up), 0.05)))); flat_ = vec('MULTIPLY', g_, (1, 1, 0)); ring = less(vec('DISTANCE', flat_, (F.x, F.y, 0), 'Value'), own('wide')); tx = t.nodes.new('ShaderNodeTexImage'); tx.image = plot; tx.extension = 'CLIP'; t.links.new(vec('ADD', vec('MULTIPLY', g_, (-1 / 256, -1 / 256, 0)), (0.5, 0.5, 0)), tx.inputs[0]); street = less(tx.outputs[0], 0.5)
        ahead = lambda q: calc(t, 'ADD', calc(t, 'MULTIPLY', calc(t, 'SUBTRACT', sz.outputs[0], q.x), own('fx')), calc(t, 'MULTIPLY', calc(t, 'SUBTRACT', sz.outputs[1], q.y), own('fz'))); hides = less(calc(t, 'MINIMUM', ahead(F), ahead(V)), 0.1)
        hole = calc(t, 'MAXIMUM', both(ring, street, less(al, 0.99)), calc(t, 'MAXIMUM', both(less(away, calc(t, 'SUBTRACT', calc(t, 'MULTIPLY', cut.BODY, near_), 0.06)), less(al, 0.965), hides), less(vec('DISTANCE', P_, tuple(V), 'Value'), max(0.0, seen_as.lens - 0.25))))
        gone = calc(t, 'MAXIMUM', calc(t, 'MAXIMUM', tube, both(own('open'), hole, calc(t, 'GREATER_THAN', up, hip))), calc(t, 'GREATER_THAN', up, own('top')))
        # Within the walls of a house that has sunk nothing stands up through the floor of the lid, and a bridge gives way piece by piece.
        ty = t.nodes.new('ShaderNodeTexImage'); ty.image = plot; ty.extension = 'CLIP'; t.links.new(vec('ADD', vec('MULTIPLY', P_, (-1 / 256, -1 / 256, 0)), (0.5, 0.5, 0)), ty.inputs[0]); gone = calc(t, 'MAXIMUM', gone, both(own('open'), calc(t, 'GREATER_THAN', ty.outputs[0], 0.5 + 0.55 / (2 * cut.REACH)), calc(t, 'GREATER_THAN', up, calc(t, 'SUBTRACT', own('top'), cut.LOW))))
        lx = t.nodes.new('ShaderNodeSeparateXYZ'); t.links.new(t.nodes.new('ShaderNodeTexCoord').outputs['Object'], lx.inputs[0]); inward = calc(t, 'MULTIPLY', lx.outputs[0], -1); gone = calc(t, 'MAXIMUM', gone, both(calc(t, 'GREATER_THAN', inward, own('from')), less(inward, own('to'))))
        if room:
            # NightShopCut: above the ceiling all of it goes, above the hip what stands in the walls towards the camera, and round about what would hide the floor.
            xy = lambda u, v: (calc(t, 'SUBTRACT', calc(t, 'MULTIPLY', calc(t, 'SUBTRACT', u, room.at[0]), room.cos), calc(t, 'MULTIPLY', calc(t, 'SUBTRACT', v, room.at[1]), room.sin)), calc(t, 'ADD', calc(t, 'MULTIPLY', calc(t, 'SUBTRACT', u, room.at[0]), room.sin), calc(t, 'MULTIPLY', calc(t, 'SUBTRACT', v, room.at[1]), room.cos)))
            ux_, uz_ = calc(t, 'MULTIPLY', sz.outputs[0], -1), calc(t, 'MULTIPLY', sz.outputs[1], -1); ax_, az_ = xy(ux_, uz_); dist_ = lambda q, c: calc(t, 'ABSOLUTE', calc(t, 'SUBTRACT', q, c)); mine_ = both(less(dist_(ax_, room.shell[0]), room.shell[2]), less(dist_(az_, room.shell[1]), room.shell[3])); high_ = calc(t, 'GREATER_THAN', up, room.floor + cut.ROOM)
            way_ = (seen_as.to[0] * room.cos - seen_as.to[1] * room.sin, seen_as.to[0] * room.sin + seen_as.to[1] * room.cos); near2 = 0
            for q_, k_i in ((ax_, 0), (az_, 1)):
                if abs(way_[k_i]) > 0.3: near2 = calc(t, 'MAXIMUM', near2, calc(t, 'GREATER_THAN', calc(t, 'MULTIPLY', calc(t, 'SUBTRACT', q_, room.middle[k_i]), math.copysign(1, way_[k_i])), room.half[k_i] - 0.62))
            kk = calc(t, 'DIVIDE', room.floor - eye[1], calc(t, 'MINIMUM', calc(t, 'SUBTRACT', up, eye[1]), -0.01)); gx, gz = xy(calc(t, 'ADD', eye[0], calc(t, 'MULTIPLY', calc(t, 'SUBTRACT', ux_, eye[0]), kk)), calc(t, 'ADD', eye[2], calc(t, 'MULTIPLY', calc(t, 'SUBTRACT', uz_, eye[2]), kk)))
            over_ = both(own('open'), less(calc(t, 'MAXIMUM', calc(t, 'SUBTRACT', dist_(gx, room.middle[0]), room.half[0]), calc(t, 'SUBTRACT', dist_(gz, room.middle[1]), room.half[1])), 0.3), high_)
            gone = calc(t, 'ADD', calc(t, 'MULTIPLY', mine_, calc(t, 'MAXIMUM', calc(t, 'GREATER_THAN', up, room.floor + room.top), both(near2, high_) if near2 else 0)), calc(t, 'MULTIPLY', calc(t, 'SUBTRACT', 1, mine_), calc(t, 'MAXIMUM', gone, over_)))
        mx = t.nodes.new('ShaderNodeMixShader'); t.links.new(both(t.nodes.new('ShaderNodeLightPath').outputs['Is Camera Ray'], calc(t, 'GREATER_THAN', gone, 0.5)), mx.inputs[0]); t.links.new(src, mx.inputs[1]); t.links.new(t.nodes.new('ShaderNodeBsdfTransparent').outputs[0], mx.inputs[2]); t.links.new(mx.outputs[0], o.inputs[0])
print(count, 'objects', len(lamps), 'lamps', flush=True)

# --- The time ----------------------------------------------------------------------------------------------------------
cy = scene.cycles; scene.render.engine = 'CYCLES'; cy.samples = SAMPLES; cy.use_denoising = True; cy.max_bounces = 3; cy.diffuse_bounces = 1; cy.glossy_bounces = 1; cy.transparent_max_bounces = 96; cy.device = 'CPU'; cy.sample_clamp_indirect = 40; scene.render.threads_mode = 'FIXED'; scene.render.threads = int(os.environ.get('THREADS', 3)); scene.render.resolution_x, scene.render.resolution_y = W, H; scene.view_layers[0].use_pass_position = True; scene.view_layers[0].use_pass_diffuse_color = True; scene.render.image_settings.media_type = 'MULTI_LAYER_IMAGE'; scene.render.image_settings.file_format = 'OPEN_EXR_MULTILAYER'
world = bpy.data.worlds.new('W'); scene.world = world; world.use_nodes = True; t = world.node_tree; bg = t.nodes['Background']; g = t.nodes.new('ShaderNodeTexCoord'); s = t.nodes.new('ShaderNodeSeparateXYZ'); t.links.new(g.outputs['Generated'], s.inputs[0]); ramp = t.nodes.new('ShaderNodeValToRGB'); t.links.new(calc(t, 'MAXIMUM', s.outputs[2], 0), ramp.inputs[0]); t.links.new(ramp.outputs[0], bg.inputs[0]); ramp.color_ramp.elements.new(0.4); key = bpy.data.objects.new('Key', bpy.data.lights.new('Key', 'SUN')); key.data.angle = math.radians(1.2); bpy.context.collection.objects.link(key); rim = bpy.data.objects.new('Rim', bpy.data.lights.new('Rim', 'SUN')); rim.data.use_shadow = False; rim.data.color = (0.60, 0.74, 1); bpy.context.collection.objects.link(rim); rim.rotation_euler = to((-math.sin(math.radians(100)) * math.cos(math.radians(24)), math.sin(math.radians(24)), -math.cos(math.radians(100)) * math.cos(math.radians(24)))).to_track_quat('Z', 'Y').to_euler()

for minute in TIMES:
    cycle = minute / 12 % 1; v = day.all(cycle); sun, moon = day.path('sun', cycle), day.path('moon', cycle); lit = sun if sun[2] * v['sunLux'] > moon[2] * v['moonLux'] else moon; E, tint = (sun[2] * v['sunLux'], v['sunColor']) if lit is sun else (moon[2] * v['moonLux'], v['moonColor'])
    stage = lambda a, b: min(1, max(0, (cycle - day.when(a)) / max(1e-6, day.when(b) - day.when(a)))); wd, ld = __import__('day').DATA['windows'], __import__('day').DATA['lamps']; win = stage(wd['from'], wd['to']) * (1 - 0.7 * stage(wd['outFrom'], wd['outTo'])) if cycle > 0.3 else 0.12 * (1 - cycle / 0.05 if cycle < 0.05 else 0); lamp = stage(ld['from'], ld['to']) if cycle > 0.3 else 1 - stage(ld['outFrom'], ld['outTo'])
    key.data.energy = E; rim.data.energy = 0.10 * v['moonLux']; key.data.color = tint; q = towards(lit[0], max(lit[1], 5)); key.rotation_euler = to(q).to_track_quat('Z', 'Y').to_euler(); bg.inputs[1].default_value = v['skyNits']
    for e, (pos_, name) in zip(ramp.color_ramp.elements, ((0, 'skyLow'), (0.4, 'skyMiddle'), (1, 'skyTop'))): e.position = pos_; e.color = (*v[name], 1)
    scale = 2 ** v['ev'] * 1.2
    lift = lambda q: (*q, 1); way_ = to(towards(lit[0], max(lit[1], 5))); lit_ = cut._one('LN_LIT', cut._cut)
    for name, val in (('keyWay', lift(way_)), ('lidSky', lift([v['skyMiddle'][i] * v['skyNits'] * 0.6 for i in range(3)])), ('lidKey', lift([tint[i] * E * lit_ / math.pi for i in range(3)]))):
        for s in knobs.get(name, []): s.default_value = val
    for name, val in (('wet', min(1, 0.25 + v['dew'] * 0.6 + (0.25 if cycle > 0.6 else 0))), ('frost', v['frost'] * (0.42 + 0.58 * min(1, max(0, -FZ / 4200)))), ('windows', win * 7.5), ('flame', 26 if cycle > 0.5 or cycle < 0.05 else 60)):
        for s in knobs.get(name, []): s.default_value = val
    for l, p in lamps: k = 1 if l.get('always') or l['kind'] in ('candle', 'torch', 'forge') else lamp; k = (3.3 / LAMPS) * 2 ** (max(0, v['ev'] - 1.4) * 0.85) * (1 if l['open'] else 0.16) if l['kind'] == 'shop' else k; p.data.energy = l['intensity'] * LAMPS * 4 * math.pi * k
    file = f'{OUT}/{NAME}_{minute:05.2f}'; scene.render.filepath = file + '.exr'; bpy.ops.render.render(write_still=True)
    ex = {k: c for part in OpenEXR.File(file + '.exr', separate_channels=True).parts for k, c in part.channels.items()}; get = lambda layer, cs: np.stack([ex[next(k for k in ex if f'{layer}.{c}' in k)].pixels for c in cs], -1).astype('f8'); rgb = get('Combined', 'RGB'); P = get('Position', 'XYZ'); albedo = get('Diffuse Color', 'RGB'); os.remove(file + '.exr')
    lights = np.array([[*l['position'], *l['color'], p.data.energy / (4 * math.pi)] for l, p in lamps] or np.zeros((0, 7))); np.savez_compressed(file + '.npz', rgb=rgb.astype('f4'), P=P.astype('f4'), eye=eye, floor=floor, lights=lights, albedo=albedo.astype('f4')); finish(file, minute, rgb, P, eye, floor, lights, albedo)
