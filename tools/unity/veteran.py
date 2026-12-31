"""
Finishes the Veteran, from what Meshy generated for him to what Unity takes in: veteran.fbx, his entries in rigs.json and
avatars.json, his three pictures, and two things of iron that leave him: the grapnel and a piece of its chain.
    TLN_SOURCE=<folder with veteran.glb> python tools/unity/veteran.py [--fbx-only | --paint]
Needs `pip install bpy`, or Blender: blender --background --factory-startup --python tools/unity/veteran.py -- [--fbx-only]
Run it after characters.py, which keeps his entries, and before gear.py, which makes his strap. The same input gives the same files.
--fbx-only takes the mesh and the pictures of the run before, for work on skeleton and skin. --paint makes the pictures again
from what was baked. veteran_shape.py holds all that is measured on the body.

The full model has 2.4 million faces. It is welded first, because its points are split along the seams of its picture and the
skin would crack. Then launcher and grapnel are cut from it, each part is reduced with more left to face, hand, drum and
buckles, and colour, relief and hollows of the full model are baked onto one picture for all of them.
"""
import base64, os, sys, time, zlib
from pathlib import Path
import bpy
import numpy as np
from mathutils import Vector
from mathutils.kdtree import KDTree
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import characters as C
import io_scene_fbx.fbx_utils as fbx
import professor_paint as paint
import veteran_shape as S
from veteran_shape import ramp

NAME = 'veteran'; SOURCE = Path(os.environ['TLN_SOURCE']); PICTURES = C.ROOT / 'unity/Assets/LongNight/Art/Textures/Characters'; args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]
fbx.hash = lambda key: zlib.crc32(repr(key).encode()) + (zlib.adler32(repr(key).encode()) << 31)  # Identifiers that do not change from run to run, as in professor.py.
SIZE = 2048; BODY, LAUNCHER, GRAPNEL = 14600, 2700, 1000; KINDS = ('Skin', 'Hair', 'Leather', 'Wool')


def get(items, name, n, t): a = np.empty(len(items) * n, t); items.foreach_get(name, a); return a.reshape(-1, n) if n > 1 else a
def number(m, name, a): m.attributes.new(name, 'FLOAT', 'POINT').data.foreach_set('value', np.asarray(a, 'f4'))


def solid(name, P, F):
    m = bpy.data.meshes.new(name); m.vertices.add(len(P)); m.vertices.foreach_set('co', np.asarray(P, 'f4').ravel()); m.loops.add(len(F) * 3); m.loops.foreach_set('vertex_index', np.asarray(F, 'i4').ravel()); m.polygons.add(len(F)); m.polygons.foreach_set('loop_start', np.arange(len(F), dtype='i4') * 3); m.update(calc_edges=True)
    if m.validate(): print('    faces of', name, 'were mended')
    m.shade_smooth(); o = bpy.data.objects.new(name, m); bpy.context.collection.objects.link(o); return o


def read():
    """The full model as it stands in the source, with the stuff of each point, and the sockets of colour and metal."""
    C.reset(); bpy.ops.import_scene.gltf(filepath=str(SOURCE / f'{NAME}.glb')); full = next(o for o in bpy.context.scene.objects if o.type == 'MESH'); m = full.data; full.matrix_world = full.matrix_world.Identity(4); v = get(m.vertices, 'co', 3, 'f4').astype(float); nt = m.materials[0].node_tree; pbr = next(x for x in nt.nodes if x.type == 'BSDF_PRINCIPLED'); at = get(m.loops, 'vertex_index', 1, 'i4'); uv = get(m.uv_layers.active.data, 'uv', 2, 'f4') % 1
    def of(socket):
        node = pbr.inputs[socket].links[0].from_node
        while node.type != 'TEX_IMAGE': node = next(i.links[0].from_node for i in node.inputs if i.is_linked)
        w, h = node.image.size; px = np.empty(w * h * 4, 'f4'); node.image.pixels.foreach_get(px); out = np.zeros((len(v), 3)); out[at] = px.reshape(h, w, 4)[np.clip((uv[:, 1] * h).astype(int), 0, h - 1), np.clip((uv[:, 0] * w).astype(int), 0, w - 1), :3]; return out
    tone, metal = of('Base Color'), of('Metallic')[:, 2]; kinds = S.stuff(v, tone, metal)
    for k, a in kinds.items(): number(m, k, a)
    m.shade_smooth(); return full, v, kinds, pbr.inputs['Base Color'].links[0].from_socket, pbr.inputs['Metallic'].links[0].from_socket


def reduce(name, P, F, keep, faces):
    """Takes faces away where they show least."""
    used, F = np.unique(F, return_inverse=True); P = P[used]; o = solid(name, P, F.reshape(-1, 3)); k = np.round(keep(P), 2); g = o.vertex_groups.new(name='keep')
    for a in np.unique(k): g.add(np.flatnonzero(k == a).tolist(), 1 - 0.85 * float(a), 'REPLACE')  # A weight of nothing would forbid it altogether.
    d = o.modifiers.new('less', 'DECIMATE'); d.ratio = faces / len(o.data.polygons); d.vertex_group = 'keep'; d.vertex_group_factor = 1.0; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.modifier_apply(modifier='less'); o.vertex_groups.clear(); print('   ', name, len(o.data.polygons), 'triangles'); return arrays(o)


def arrays(o): m = o.data; m.calc_loop_triangles(); F = get(m.loop_triangles, 'vertices', 3, 'i4'); return get(m.vertices, 'co', 3, 'f4').astype(float), F


def parts(full, v):
    """Welds, cuts and reduces. Returns the pieces one after the other, and to which of them each face belongs."""
    P, back = np.unique(np.round(v, 5), axis=0, return_inverse=True); full.data.calc_loop_triangles(); F = back.reshape(-1)[get(full.data.loop_triangles, 'vertices', 3, 'i4')]; F = F[(F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2])]; print('    welded', len(v), '->', len(P)); g = P[F].mean(1); iron, hook = S.is_launcher(g), S.is_grapnel(g)
    return [reduce('body', P, F[~iron], S.keep, BODY), reduce('launcher', P, F[iron & ~hook], S.keep_launcher, LAUNCHER), reduce('grapnel', P, F[hook], lambda q: np.full(len(q), 0.5), GRAPNEL)]


def layout(o):
    """A new picture for all of them, in which faces, hands and iron have more room than a yard of cloth. Its upper edge is left free for S.SWATCHES."""
    m = o.data; m.uv_layers.new(name='UV'); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; edit = lambda *steps: (bpy.ops.object.mode_set(mode='EDIT'), bpy.ops.mesh.select_all(action='SELECT'), [f() for f in steps], bpy.ops.object.mode_set(mode='OBJECT')); at = get(m.loops, 'vertex_index', 1, 'i4'); v, F = arrays(o); g = v[F].mean(1)
    own = S.charts(v, F, (g[:, 2] > 0.70) & (g[:, 1] < -0.02) & (np.abs(g[:, 0] + 0.014) < 0.085)); print('   ', own.max() + 1, 'pieces on the picture'); side = {}
    for i, f in enumerate(F.tolist()):
        for a, b in ((f[0], f[1]), (f[1], f[2]), (f[2], f[0])): side.setdefault((min(a, b), max(a, b)), []).append(own[i])
    m.edges.foreach_set('use_seam', [len(set(side.get((min(e), max(e)), [0, 1]))) > 1 for e in get(m.edges, 'vertices', 2, 'i4').tolist()]); edit(lambda: bpy.ops.uv.unwrap(method='ANGLE_BASED', margin=0), lambda: bpy.ops.uv.select_all(action='SELECT'), lambda: bpy.ops.uv.average_islands_scale()); uv = get(m.uv_layers.active.data, 'uv', 2, 'f4').astype(float); p = own.repeat(3)
    v = get(m.vertices, 'co', 3, 'f4').astype(float); k = np.where(S.is_launcher(v), 0.45, S.keep(v)); face = (v[:, 2] > 0.70) & (v[:, 1] < -0.03) & (np.abs(v[:, 0] + 0.014) < 0.085); k = np.where(face, 1.8, k)[at]; own = p; count = np.bincount(own); mid = np.stack([np.bincount(own, uv[:, j]) / count for j in (0, 1)], 1); big = 1 + np.bincount(own, k) / count
    m.uv_layers.active.data.foreach_set('uv', (mid[own] + (uv - mid[own]) * big[own][:, None]).astype('f4').ravel()); edit(lambda: bpy.ops.uv.select_all(action='SELECT'), lambda: bpy.ops.uv.pack_islands(rotate=True, scale=True, margin_method='FRACTION', margin=0.0020)); uv = get(m.uv_layers.active.data, 'uv', 2, 'f4'); uv = uv * (1 - S.STRIP - 0.004) + [0.5 * (S.STRIP + 0.004), 0]; m.uv_layers.active.data.foreach_set('uv', uv.astype('f4').ravel())
    # The picture is square, and what is packed stays so. The strip runs along its upper edge.
    return get(m.uv_layers.active.data, 'uv', 2, 'f4').reshape(-1, 3, 2).astype(float), at.reshape(-1, 3)


def bake(full, o, colour, metal):
    """Colour, metal, relief, hollows and stuff of the full model on the picture of the small one."""
    scene = bpy.context.scene; scene.render.engine = 'CYCLES'; b = scene.render.bake; b.use_selected_to_active = True; b.cage_extrusion = 0.015; b.max_ray_distance = 0; b.margin = 10; b.margin_type = 'EXTEND'; b.normal_space = 'TANGENT'; b.use_clear = True
    try: p = bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type = 'OPTIX'; p.get_devices(); [setattr(q, 'use', q.type != 'CPU') for q in p.devices]; scene.cycles.device = 'GPU'
    except Exception as e: print('    no graphics card:', e)
    own = bpy.data.materials.new(NAME); own.use_nodes = True; N = own.node_tree; o.data.materials.clear(); o.data.materials.append(own); nt = full.data.materials[0].node_tree; end = next(x for x in nt.nodes if x.type == 'OUTPUT_MATERIAL'); lit = end.inputs[0].links[0].from_socket; em = nt.nodes.new('ShaderNodeEmission'); out = {}
    def attr(k): x = nt.nodes.new('ShaderNodeAttribute'); x.attribute_name = k; return x.outputs['Fac']
    def one(kind, key, source=None, samples=1, data=True):
        i = bpy.data.images.new(key, SIZE, SIZE, is_data=data, float_buffer=data); x = N.nodes.new('ShaderNodeTexImage'); x.image = i
        for y in N.nodes: y.select = False
        x.select = True; N.nodes.active = x; scene.cycles.samples = samples
        if source is not None: nt.links.new(em.outputs[0], end.inputs[0]); nt.links.new(source, em.inputs[0])
        else: nt.links.new(lit, end.inputs[0])
        bpy.ops.object.select_all(action='DESELECT'); full.select_set(True); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.bake(type=kind); a = np.empty(SIZE * SIZE * 4, 'f4'); i.pixels.foreach_get(a); out[key] = a.reshape(SIZE, SIZE, 4)[::-1, :, :3].copy(); bpy.data.images.remove(i)
    hollow = nt.nodes.new('ShaderNodeAmbientOcclusion'); hollow.only_local = True; hollow.samples = 32; hollow.inputs['Distance'].default_value = 0.12  # The usual bake would find the small mesh in the light of the full one, and paint its edges as black stains.
    one('EMIT', 'colour', colour, data=False); one('EMIT', 'metal', metal); one('NORMAL', 'normal'); one('EMIT', 'hollow', hollow.outputs['AO'], 4)
    for k in KINDS: one('EMIT', k.lower(), attr(k))
    return out


def finish(m):
    """
    The three pictures. Wool and leather are matt: the generator's own gloss looked like plastic. Fine marks of the colour are
    drawn a little stronger, since he is mostly seen from far above, and dark lies in the hollows.
    """
    blur = paint.blur; c = m['colour'].astype(float); known = (c.max(-1, keepdims=True) > 0.035).astype(float); found = known * (m['normal'][..., 2:3] > 0.60)
    for wide in (3, 12, 40): some = blur(known, wide); c = np.where(known > 0, c, np.where(some > 0.02, blur(c * known, wide) / np.maximum(some, 1e-6), c)); known = np.maximum(known, some > 0.02)  # Where one garment lies on another no ray found anything, and black would show as a hole.
    l = c.mean(-1, keepdims=True); ao = blur(m['hollow'][..., :1], 1.0); soft = lambda k, s=2.0: np.clip(blur(m[k][..., :1], s), 0, 1); skin, hair, leather, wool = (soft(k) for k in ('skin', 'hair', 'leather', 'wool')); metal = np.clip(m['metal'][..., 2:3] * 1.35, 0, 1) * (1 - np.clip(skin + hair, 0, 1)) * (1 - 0.8 * wool); fine = l - blur(l, 7)
    c = c * (1 - 0.85 * hair) + l * np.array([1.0, 0.985, 0.96]) * 0.85 * hair  # The beard on the chin had the colour of skin.
    navy = np.array([0.84, 0.97, 1.34]); warm = np.clip(np.maximum(ramp((c[..., :1] - c[..., 2:3]) / np.maximum(l, 0.02), 0.04, 0.20), ramp(l, 0.27, 0.40)), 0, 1); brass = np.array([1.16, 1.0, 0.74]); blue = wool * (1 - warm); c = c * (1 - wool) + (c * 0.60 + l * 0.40 * navy) * 1.22 * blue + (c * 0.5 + l * 0.5 * brass) * 1.05 * wool * warm; c = np.clip(c * (1 + 0.12 * leather + 0.22 * metal) + fine * (0.20 + 0.20 * metal - 0.10 * skin), 0, 1); c *= 0.60 + 0.40 * ao
    smooth = 0.30 * skin + 0.22 * hair + 0.13 * wool + 0.26 * leather; rest = np.clip(1 - skin - hair - wool - leather, 0, 1); smooth = (smooth + 0.26 * rest) * (1 - metal) + 0.47 * metal; smooth = np.clip(smooth + fine * (0.5 + 0.9 * metal), 0.05, 0.62) * (0.6 + 0.4 * ao); normal = np.where(found > 0, m['normal'].astype(float), [0.5, 0.5, 1.0]); mask = np.concatenate([metal * 0.92, ao, np.clip(wool, 0, 1), smooth], 2)
    # The strip: what no part of the model could lend a colour to.
    n = int(round(SIZE * S.STRIP)); W = SIZE; t = np.linspace(0, 1, n)[:, None]; r = np.random.default_rng(3); grain = blur(r.random((n, W, 1)), 1.2); grain = (grain - grain.mean()) / grain.std(); col = (np.arange(W) * len(S.SWATCHES) // W); look = {'bore': ((0.085, 0.080, 0.078), 0.7, 0.18), 'iron': ((0.30, 0.285, 0.27), 0.9, 0.42), 'steel': ((0.33, 0.32, 0.31), 0.9, 0.45), 'timber': ((0.25, 0.17, 0.11), 0.0, 0.24), 'leather': ((0.20, 0.15, 0.13), 0.0, 0.22), 'knuckle': ((0.19, 0.175, 0.165), 0.8, 0.34)}
    for i, k in enumerate(S.SWATCHES): tint, iron, shine = look[k]; a = col == i; shade = (1 - 0.88 * t) if k == 'bore' else np.ones_like(t); c[:n, a] = np.clip(np.array(tint) * (1 + 0.13 * grain[:, a]) * shade[..., None], 0, 1); mask[:n, a] = np.concatenate([np.full((n, a.sum(), 1), iron), np.broadcast_to(shade[..., None], (n, a.sum(), 1)), np.zeros((n, a.sum(), 1)), np.clip(shine + 0.03 * grain[:, a], 0.05, 0.6)], 2)
    normal[:n] = [0.5, 0.5, 1]; half = mask.reshape(SIZE // 2, 2, SIZE // 2, 2, 4).mean((1, 3)); paint.keep(PICTURES / f'{NAME}_body_base.jpg', c); paint.keep(PICTURES / f'{NAME}_body_normal.jpg', normal, 94); paint.keep(PICTURES / f'{NAME}_body_mask.png', half)


def model():
    """The small mesh with everything that was made for it, in the numbers of the source."""
    t = time.time(); full, v, kinds, colour, metal = read(); pieces = parts(full, v); print('    reduced', round(time.time() - t), 's'); n = np.cumsum([0] + [len(p) for p, _ in pieces]); P = np.concatenate([p for p, _ in pieces]); F = np.concatenate([f + k for (_, f), k in zip(pieces, n)]); o = solid(NAME, P, F); U, F = layout(o); maps = bake(full, o, colour, metal); print('    baked', round(time.time() - t), 's')
    np.savez(C.TMP / f'{NAME}.maps.npz', **{k: (a * 255 if k != 'normal' else a * 65535).round().astype('u1' if k != 'normal' else 'u2') for k, a in maps.items()}); finish(maps); tree = KDTree(len(v))
    for i, p in enumerate(v.tolist()): tree.insert(p, i)
    tree.balance(); near = np.array([[q[1] for q in tree.find_n(p, 12)] for p in P.tolist()]); lab = {k: a[near].mean(1) for k, a in kinds.items()}; at = np.digitize(np.arange(len(P)), n[1:3]); return P, F, U, at, lab


def corners(P, F, U):
    """One vertex for each point and place on the picture. The skin is round everywhere: its sharp edges are in the relief."""
    big = np.cross(P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]]); N = np.zeros_like(P); side = [S.unit(P[F[:, (i + 1) % 3]] - P[F[:, i]]) for i in range(3)]
    for i in range(3): angle = np.arccos(np.clip(-(side[i] * side[i - 1]).sum(1), -1, 1)); np.add.at(N, F[:, i], S.unit(big) * angle[:, None])
    v = F.reshape(-1); one, back = np.unique(np.c_[v, np.round(U.reshape(-1, 2) * 1e5)], axis=0, return_index=True, return_inverse=True)[1:]; return P[v[one]].astype('f4'), S.unit(N)[v[one]].astype('f4'), U.reshape(-1, 2)[one].astype('f4'), back.reshape(-1, 3).astype('u4'), v[one]


def iron(P, F, U):
    """The grapnel as a thing of its own: its place in the muzzle at the origin, its claws along +Y, and the drum's side at +Z. And two links of chain, from the origin along +Y."""
    from gear import Thing
    p, n, u, f, _ = corners(S.place(P), F, U); X = np.array([-1.0, 1, 1]); R = np.stack([-S.FRAME[:, 0], S.FRAME[:, 1], S.FRAME[:, 2]], 1) * X[:, None]; Thing().add(NAME, ((p - S.place(S.MUZZLE)) * X) @ R, (n * X) @ R, u, f).save('grapnel'); S.chain(Thing()).save('chain_piece')


def main():
    t = time.time(); C.TMP.mkdir(parents=True, exist_ok=True); kept = C.TMP / f'{NAME}.game.npz'
    if '--paint' in args: q = np.load(C.TMP / f'{NAME}.maps.npz'); C.reset(); finish({k: q[k].astype('f4') / (255 if k != 'normal' else 65535) for k in q.files}); return
    if '--fbx-only' in args and kept.exists(): q = np.load(kept); P, F, U, at = (q[k] for k in ('P', 'F', 'U', 'at')); lab = {k: q[k] for k in KINDS}
    else: P, F, U, at, lab = model(); np.savez(kept, P=P, F=F, U=U, at=at, **lab)
    C.reset(); hook = at[F[:, 0]] == 2
    def together(*some):
        n = 0; out = [[], [], []]
        for p, f, u in some: out[0].append(p); out[1].append(f + n); out[2].append(u); n += len(p)
        return [np.concatenate(a) for a in out]
    def piece(faces): used, f = np.unique(F[faces], return_inverse=True); return P[used], f.reshape(-1, 3), U[faces]
    iron(*together(piece(hook), S.shank().all())); body = P[at < 2]; made = [S.barrel_inside().all(), S.crank().all(), S.knuckle().all()]; kind = np.concatenate([at[at < 2]] + [np.full(len(m[0]), k) for m, k in zip(made, (1, 2, 3))]); lab = {k: np.concatenate([a[at < 2], np.zeros(len(kind) - len(body))]) for k, a in lab.items()}; P, F, U = together((body, F[~hook], U[~hook]), *made)
    P = S.place(P); P[:, 1] -= P[:, 1].min(); weld = np.unique(np.round(P, 6), axis=0, return_index=True, return_inverse=True); one, back = weld[1], weld[2].reshape(-1); P, F, kind, lab = P[one], back[F], kind[one], {k: a[one] for k, a in lab.items()}; ok = (F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2]) & (np.linalg.norm(np.cross(P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]]), axis=1) > 1e-10); once = np.zeros(len(F), bool); once[np.unique(np.sort(F, axis=1), axis=0, return_index=True)[1]] = True; F, U = F[ok & once], U[ok & once]
    P, F, kind, lab = S.cut(P, F, kind, lab); F, U = S.mend(P, F, U, kind, lab); P, F, U, kind, lab = S.finer(P, F, U, kind, lab); P = S.lined(P, F, kind, lab); joints, J, W, chains, part = S.skin(P, F, kind, lab, C.OUT / 'rigs.json'); code = lambda a, t: base64.b64encode(np.ascontiguousarray(a, dtype=t).tobytes()); p, n, u, f, v = corners(P, F, U); d = {'height': S.TALL, 'material': f'{NAME}_body', 'joints': joints, 'vertices': len(p), 'position': code(p, 'f4'), 'normal': code(n, 'f4'), 'uv': code(u, 'f4'), 'index': code(f, 'u4'), 'J': J[v], 'W': W[v], 'P': p}
    C.reset(); C.body(NAME, d, C.skeleton(joints)); C.save(C.OUT / f'{NAME}.fbx', False); r = C.rig(NAME, d, chains); flesh = kind[v] == 0; r['limbs'] = C.limbs(NAME, d, d['P'][flesh], d['J'][flesh], d['W'][flesh])  # No drum is as round as an arm.
    C.write({NAME: r}, {NAME: {'file': f'{NAME}.fbx', 'height': S.TALL, 'materials': [f'{NAME}_body'], 'rig': 'Humanoid', 'triangles': len(f), 'tPose': C.tpose(joints)}}); np.savez(C.TMP / f'{NAME}.skinned.npz', P0=P, F0=F, U0=U, names=[j['name'] for j in joints], W0=np.stack([np.bincount(np.repeat(np.arange(len(P)), 4), (W * (J == j)).ravel(), len(P)) for j in range(len(joints))], 1).astype('f4'), part=part, kind=kind); print(NAME, len(f), 'triangles', len(p), 'corners', round(time.time() - t), 's')


if __name__ == '__main__': main()
