"""
Finishes the small demons of the night, from what Meshy generated to what Unity takes in: a mesh in three levels, a
skeleton and a skin, four pictures, and their entries in rigs.json and avatars.json.
    TLN_SOURCE=<folder> python tools/unity/fiends.py [name ...] [--fbx-only]
Needs `pip install bpy`, or Blender: blender --background --factory-startup --python tools/unity/fiends.py -- [name ...]
The folder holds ribling.reshaped.blend, murmur_shroud.glb, murmur_drowned.glb and crawler.glb, a million and more faces each.
--fbx-only takes the mesh and the pictures of the run before, for work on skeleton and skin. fiends_shape.py holds all that is
measured on the bodies. Run it after characters.py, which keeps their entries.

What went wrong before, and must not again: a demon generated at 3,500 faces lost its teeth and got a beak. So the full model is
welded first (its points are split along the seams of its picture, and the skin would crack), then reduced, with more left
to faces and hands, and the relief that is lost comes back as a picture.
"""
import base64, os, sys, time, zlib
from pathlib import Path
import bpy
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import characters as C
import io_scene_fbx.fbx_utils as fbx
import fiends_shape as S
import professor_paint as paint

SOURCE = Path(os.environ['TLN_SOURCE']); PICTURES = C.ROOT / 'unity/Assets/LongNight/Art/Textures/Characters'; args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]
fbx.hash = lambda key: zlib.crc32(repr(key).encode()) + (zlib.adler32(repr(key).encode()) << 31)  # Identifiers that do not change from run to run, as in professor.py.
SIZE = 2048


def points(m): a = np.empty(len(m.vertices) * 3, 'f4'); m.vertices.foreach_get('co', a); return a.reshape(-1, 3).astype(float)
def move(m, P): m.vertices.foreach_set('co', P.astype('f4').ravel()); m.update()
def number(m, name, a): t = m.attributes.get(name) or m.attributes.new(name, 'FLOAT', 'POINT'); t.data.foreach_set('value', a.astype('f4'))


def read(name, d):
    """The full model in the space of the FBX file: metres, +Y up, facing +Z, left is +X."""
    file = SOURCE / d['file']
    if file.suffix == '.blend': bpy.ops.wm.open_mainfile(filepath=str(file))
    else: C.reset(); bpy.ops.import_scene.gltf(filepath=str(file))
    scene = bpy.context.scene; full = next(o for o in scene.objects if o.type == 'MESH')
    for o in list(scene.objects):
        if o != full: bpy.data.objects.remove(o)
    full.matrix_world = full.matrix_world.Identity(4); full.name = name + '.full'; m = full.data; raw = points(m); nt = m.materials[0].node_tree; link = next(x for x in nt.nodes if x.type == 'BSDF_PRINCIPLED').inputs['Base Color'].links[0]; tex = link.from_node
    while tex.type != 'TEX_IMAGE': tex = next(i.links[0].from_node for i in tex.inputs if i.is_linked)
    im = tex.image; w, h = im.size; px = np.empty(w * h * 4, 'f4'); im.pixels.foreach_get(px); px = px.reshape(h, w, 4); n = len(m.loops); uv = np.empty(n * 2, 'f4'); m.uv_layers.active.data.foreach_get('uv', uv); uv = uv.reshape(-1, 2) % 1; at = np.empty(n, 'i4'); m.loops.foreach_get('vertex_index', at); tone = np.zeros((len(raw), 3)); tone[at] = px[np.clip((uv[:, 1] * h).astype(int), 0, h - 1), np.clip((uv[:, 0] * w).astype(int), 0, w - 1), :3]
    raw, extra = d['mend'](raw, tone); move(m, S.place(raw, d))
    if hasattr(m, 'has_custom_normals') and m.has_custom_normals: bpy.context.view_layer.objects.active = full; full.select_set(True); bpy.ops.mesh.customdata_custom_splitnormals_clear()
    m.shade_smooth()
    for k, a in extra.items(): number(m, k, a)
    return full, raw, link.from_socket


def reduce(full, raw, d, name):
    """Welds a copy, and takes faces away where they show least."""
    import bmesh
    g = full.copy(); g.data = full.data.copy(); bpy.context.collection.objects.link(g); g.name = name; keep = d['keep'](raw)
    layer = g.data.attributes.new('keep', 'FLOAT', 'POINT'); layer.data.foreach_set('value', keep.astype('f4')); b = bmesh.new(); b.from_mesh(g.data); was = len(b.verts); bmesh.ops.remove_doubles(b, verts=b.verts, dist=1e-5); print('   welded', was, '->', len(b.verts), 'open edges', sum(e.is_boundary for e in b.edges)); b.to_mesh(g.data); b.free()
    k = np.empty(len(g.data.vertices), 'f4'); g.data.attributes['keep'].data.foreach_get('value', k); group = g.vertex_groups.new(name='keep')
    for v in np.unique(np.round(k, 2)): group.add(np.flatnonzero(np.round(k, 2) == v).tolist(), 1 - 0.8 * float(v), 'REPLACE')  # A weight of nothing would forbid it altogether.
    m = g.modifiers.new('less', 'DECIMATE'); m.ratio = d['faces'] / len(g.data.polygons); m.vertex_group = 'keep'; m.vertex_group_factor = d.get('care', 1.0); bpy.ops.object.select_all(action='DESELECT'); g.select_set(True); bpy.context.view_layer.objects.active = g; bpy.ops.object.modifier_apply(modifier='less')
    g.vertex_groups.clear()
    for a in [a.name for a in g.data.attributes if a.name in ('Dark', 'Glow', 'Pale', 'Skin', 'keep')]: g.data.attributes.remove(g.data.attributes[a])
    while g.data.uv_layers: g.data.uv_layers.remove(g.data.uv_layers[0])
    g.data.uv_layers.new(name='UV'); g.data.shade_smooth(); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.quads_convert_to_tris(); bpy.ops.uv.smart_project(angle_limit=np.radians(66), island_margin=0.003, area_weight=0.6); bpy.ops.object.mode_set(mode='OBJECT'); room(g.data, d)
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method='FRACTION', margin=0.003); bpy.ops.object.mode_set(mode='OBJECT'); return g


def room(m, d):
    """Faces and hands get more of the picture than a yard of cloth does."""
    n = len(m.loops); uv = np.empty(n * 2, 'f4'); m.uv_layers.active.data.foreach_get('uv', uv); uv = uv.reshape(-1, 2).astype(float); v = np.empty(n, 'i4'); m.loops.foreach_get('vertex_index', v); key = np.unique(np.c_[v, np.round(uv * 1e5)], axis=0, return_inverse=True)[1].reshape(-1, 3); p = np.arange(key.max() + 1); E = np.concatenate([key[:, [0, 1]], key[:, [1, 2]]])
    while True:
        q = p.copy(); np.minimum.at(q, E[:, 0], p[E[:, 1]]); np.minimum.at(q, E[:, 1], p[E[:, 0]]); q = q[q]
        if (q == p).all(): break
        p = q
    keep = d['keep'](S.back(points(m), d))[v]; own = np.unique(p[key.reshape(-1)], return_inverse=True)[1]; count = np.bincount(own); mean = np.stack([np.bincount(own, uv[:, k]) / count for k in (0, 1)], 1); big = 1 + d.get('room', 1.0) * np.bincount(own, keep) / count; uv = mean[own] + (uv - mean[own]) * big[own][:, None]; m.uv_layers.active.data.foreach_set('uv', uv.astype('f4').ravel())


def bake(full, g, colour, name, d):
    """Colour, relief, hollows and glow of the full model on the picture of the small one."""
    scene = bpy.context.scene; scene.render.engine = 'CYCLES'; scene.cycles.samples = 1; b = scene.render.bake; b.use_selected_to_active = True; b.cage_extrusion = d.get('reach', 0.012); b.max_ray_distance = 0; b.margin = 10; b.margin_type = 'EXTEND'; b.normal_space = 'TANGENT'
    try: p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices(); [setattr(q, 'use', q.type != 'CPU') for q in p.devices]; scene.cycles.device = 'GPU'
    except Exception as e: print('   no graphics card:', e)
    own = bpy.data.materials.new(name); own.use_nodes = True; N = own.node_tree; g.data.materials.clear(); g.data.materials.append(own); nt = full.data.materials[0].node_tree; end = next(x for x in nt.nodes if x.type == 'OUTPUT_MATERIAL'); lit = end.inputs[0].links[0].from_socket; em = nt.nodes.new('ShaderNodeEmission'); out = {}
    def attr(k): x = nt.nodes.new('ShaderNodeAttribute'); x.attribute_name = k; return x.outputs['Fac']
    def one(kind, key, source=None, samples=1, data=True):
        i = bpy.data.images.new(key, SIZE, SIZE, is_data=data, float_buffer=data); x = N.nodes.new('ShaderNodeTexImage'); x.image = i
        for y in N.nodes: y.select = False
        x.select = True; N.nodes.active = x; scene.cycles.samples = samples
        if source is not None: nt.links.new(em.outputs[0], end.inputs[0]); nt.links.new(source, em.inputs[0])
        else: nt.links.new(lit, end.inputs[0])
        bpy.ops.object.select_all(action='DESELECT'); full.select_set(True); g.select_set(True); bpy.context.view_layer.objects.active = g; bpy.ops.object.bake(type=kind); a = np.empty(SIZE * SIZE * 4, 'f4'); i.pixels.foreach_get(a); out[key] = a.reshape(SIZE, SIZE, 4)[::-1, :, :3].copy()
    scene.world = scene.world or bpy.data.worlds.new('w'); scene.world.light_settings.distance = d.get('hollow', 0.12)
    one('EMIT', 'colour', colour, data=False); one('NORMAL', 'normal'); one('AO', 'hollow', samples=48)
    for k in ('Dark', 'Glow', 'Pale', 'Skin'): one('EMIT', k.lower(), attr(k))
    return out


def far(base):
    """From the camera of the game white ribs on black hide were all that was left of a Ribling: a beetle, and no hound. So the
    hide is lifted, and the bone is old, brown and only a little lighter than it. base goes from 0 to 1, as on a screen."""
    light = base @ np.array([0.30, 0.59, 0.11]); gain = np.interp(light, [0, 0.15, 0.35, 0.70, 1], [1.75, 1.6, 0.90, 0.52, 0.45]); bone = np.interp(light, [0.22, 0.5], [0, 1])[..., None]
    return np.clip(base * gain[..., None] * (1 - bone + bone * np.array([1.06, 0.90, 0.74])), 0, 1)


def finish(maps, name, d):
    """Turns what was baked into the four pictures. Matt on the whole: what made the first one look like plastic was its gloss."""
    base, mask, glow = d['paint'](maps, paint.blur); base = far(base) if name == 'ribling' else base; half = lambda a: a.reshape(SIZE // 2, 2, SIZE // 2, 2, -1).mean((1, 3))
    paint.keep(PICTURES / f'{name}_body_base.jpg', base); paint.keep(PICTURES / f'{name}_body_normal.jpg', maps['normal'], 94); paint.keep(PICTURES / f'{name}_body_mask.png', half(mask)); paint.keep(PICTURES / f'{name}_body_glow.png', np.repeat(half(glow), 4, 2))  # No JPG: around the eyes it would sparkle.


def arrays(m):
    """Places, triangles, and the picture coordinates of their corners."""
    m.calc_loop_triangles(); F = np.empty(len(m.loop_triangles) * 3, 'i4'); m.loop_triangles.foreach_get('vertices', F); L = np.empty(len(F), 'i4'); m.loop_triangles.foreach_get('loops', L); uv = np.empty(len(m.loops) * 2, 'f4'); m.uv_layers.active.data.foreach_get('uv', uv); F = F.reshape(-1, 3); P = points(m); U = uv.reshape(-1, 2)[L].reshape(-1, 3, 2); return tidy(P, F, U)


def tidy(P, F, U):
    ok = (F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2]); ok &= np.linalg.norm(np.cross(P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]]), axis=1) > 1e-10; once = np.zeros(len(F), bool); once[np.unique(np.sort(F, axis=1), axis=0, return_index=True)[1]] = True; ok &= once; F, U = F[ok], U[ok]; used, back = np.unique(F, return_inverse=True); return P[used], back.reshape(-1, 3), U, used


def coarser(P, F, U, W, faces):
    """A level for the distance, made from the one before it, so that pictures and skin stay the same."""
    m = bpy.data.meshes.new('far'); m.from_pydata(P.tolist(), [], F.tolist()); m.uv_layers.new(name='UV').data.foreach_set('uv', U.astype('f4').ravel()); o = bpy.data.objects.new('far', m); bpy.context.collection.objects.link(o)
    for j in range(W.shape[1]):
        g = o.vertex_groups.new(name=str(j)); some = np.flatnonzero(W[:, j] > 0)
        for i in some.tolist(): g.add([i], float(W[i, j]), 'REPLACE')
    k = o.modifiers.new('less', 'DECIMATE'); k.ratio = faces / len(F); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier='less'); P, F, U, used = arrays(o.data); X = np.zeros((len(o.data.vertices), W.shape[1]))
    for v in o.data.vertices:
        for e in v.groups: X[v.index, e.group] = e.weight
    return P, F, U, X[used]


def corners(P, F, U):
    """One vertex for each point and place on the picture. The skin is round everywhere: its sharp edges are in the relief."""
    big = np.cross(P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]]); N = np.zeros_like(P); side = [S.unit(P[F[:, (i + 1) % 3]] - P[F[:, i]]) for i in range(3)]
    for i in range(3): angle = np.arccos(np.clip(-(side[i] * side[i - 1]).sum(1), -1, 1)); np.add.at(N, F[:, i], S.unit(big) * angle[:, None])
    v = F.reshape(-1); key, one, back = np.unique(np.c_[v, np.round(U.reshape(-1, 2) * 1e5)], axis=0, return_index=True, return_inverse=True); return P[v[one]].astype('f4'), S.unit(N)[v[one]].astype('f4'), U.reshape(-1, 2)[one].astype('f4'), back.reshape(-1, 3).astype('u4'), v[one]


def data(name, d, joints, P, F, U, W):
    code = lambda a, t: base64.b64encode(np.ascontiguousarray(a, dtype=t).tobytes()); p, n, u, f, v = corners(P, F, U); J, w = four(W[v]); return {'height': d['height'], 'material': name + '_body', 'joints': joints, 'vertices': len(p), 'position': code(p, 'f4'), 'normal': code(n, 'f4'), 'uv': code(u, 'f4'), 'index': code(f, 'u4'), 'J': J, 'W': w, 'P': p}


def four(W):
    J = np.argsort(-W, axis=1, kind='stable')[:, :4].astype('u2'); w = np.take_along_axis(W, J.astype(int), 1); w = np.where(w < 0.004, 0, w); return J, (w / w.sum(1, keepdims=True)).astype('f4')


def make(name):
    t = time.time(); d = S.DEMONS[name]; kept = C.TMP / f'{name}.game.npz'; C.TMP.mkdir(parents=True, exist_ok=True)
    if '--fbx-only' in args and kept.exists(): P, F, U = (np.load(kept)[k] for k in 'PFU')
    else:
        full, raw, colour = read(name, d); g = reduce(full, raw, d, name); print('  ', name, 'reduced', round(time.time() - t), 's'); maps = bake(full, g, colour, name, d); print('  ', name, 'baked', round(time.time() - t), 's'); P, F, U, _ = arrays(g.data); np.savez(kept, P=P, F=F, U=U); np.savez(C.TMP / f'{name}.maps.npz', **{k: (v * 255 if k != 'normal' else v * 65535).round().astype('u1' if k != 'normal' else 'u2') for k, v in maps.items()})
        finish(maps, name, d)
    if '--paint' in args: q = np.load(C.TMP / f'{name}.maps.npz'); C.reset(); finish({k: q[k].astype('f4') / (255 if k != 'normal' else 65535) for k in q.files}, name, d)
    C.reset(); P[:, 1] -= P[:, 1].min(); joints, W, chains = S.skin(name, d, P, F); levels = [(P, F, U, W)]
    for n in d['far']: levels.append(coarser(*levels[-1], n))
    C.reset(); rig = C.skeleton(joints); first = None
    for i, (p, f, u, w) in enumerate(levels): q = data(name, d, joints, p, f, u, w); first = first or q; o = C.body(name + (f'_{i}' if i else ''), q, rig); o.data.materials[0] = bpy.data.materials[name + '_body']  # One material for all levels.
    C.save(C.OUT / f'{name}.fbx', False); person = d['kind'] == 'person'; r = C.rig(name if person else 'hound', first, chains); r.update(S.measures(name, d, P, F, W, joints))
    fact = {'file': f'{name}.fbx', 'height': d['height'], 'materials': [name + '_body'], 'rig': 'Humanoid' if person else 'Generic', 'triangles': len(levels[0][1]), 'levels': [len(l[1]) for l in levels]}
    if person: fact['tPose'] = C.tpose(joints)
    C.write({name: r}, {name: fact}); np.savez(C.TMP / f'{name}.skinned.npz', names=[j['name'] for j in joints], **{f'{k}{i}': a for i, l in enumerate(levels) for k, a in zip('PFUW', l)}); print(name, fact['levels'], round(time.time() - t), 's')


if __name__ == '__main__':
    for n in [a for a in args if not a.startswith('--')] or S.DEMONS: make(n)
