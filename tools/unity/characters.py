"""
Builds the FBX files of people, creatures and their motion from the data that tools/unity/motion.ts prepares.
    PYTHONHASHSEED=0 python tools/unity/characters.py
Needs `pip install bpy`. Reads $TLN_TMP/characters.json and writes unity/Assets/LongNight/Art/Characters.
Every node is written with the axes of FBX itself (+Y up, facing +Z), so Unity adds no rotation or scale.
"""
import base64, datetime, json, os, re, struct, sys
from pathlib import Path
import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from cloth import dress

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'unity/Assets/LongNight/Art/Characters'
CLIPS = ROOT / 'unity/Reference/Motion'
TMP = Path(os.environ.get('TLN_TMP', ROOT / 'node_modules/.unity-export'))
FPS = 30
if __name__ == '__main__' and os.environ.get('PYTHONHASHSEED') != '0':  # The exporter derives its identifiers from hash().
    os.execve(sys.executable, [sys.executable, *sys.argv], {**os.environ, 'PYTHONHASHSEED': '0'})


def arr(s, t, w):
    return np.frombuffer(base64.b64decode(s), dtype=t).reshape(-1, w) if w > 1 else np.frombuffer(base64.b64decode(s), dtype=t)


# The exporter stamps the time and the path of the unsaved file. Neither may change the bytes.
import io_scene_fbx.export_fbx_bin as exporter
class Fixed(datetime.datetime):
    @classmethod
    def now(cls, tz=None): return cls(2026, 1, 1, tzinfo=tz)
for name in ('datetime',):
    if hasattr(exporter, name):
        setattr(exporter, name, type('m', (), {'datetime': Fixed, 'timezone': datetime.timezone, 'timedelta': datetime.timedelta}) if isinstance(getattr(exporter, name), type(datetime)) else Fixed)


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    s = bpy.context.scene; s.render.fps = FPS; s.render.fps_base = 1; s.unit_settings.system = 'METRIC'; s.unit_settings.scale_length = 1


# Data is kept in FBX axes, and the object is turned so that the exporter's own turn cancels out.
UPRIGHT = Matrix.Rotation(np.pi / 2, 4, 'X')


def skeleton(joints, name='Armature'):
    a = bpy.data.armatures.new(name); o = bpy.data.objects.new(name, a); bpy.context.collection.objects.link(o)
    o.matrix_world = UPRIGHT; bpy.context.view_layer.objects.active = o; bpy.ops.object.mode_set(mode='EDIT')
    head = {j['name']: Vector(j['p']) for j in joints}
    for j in joints:
        b = a.edit_bones.new(j['name']); kids = [head[k['name']] for k in joints if k['parent'] == j['name']]
        b.head = (0, 0, 0); b.tail = (0, max(0.03, min((k - head[j['name']]).length for k in kids)) if kids else 0.06, 0)
        x, y, z, w = j['q']; b.matrix = Matrix.Translation(head[j['name']]) @ Quaternion((w, x, y, z)).to_matrix().to_4x4()
        if j['parent']: b.parent = a.edit_bones[j['parent']]
    bpy.ops.object.mode_set(mode='OBJECT')
    return o


def body(name, d, rig):
    n = d['vertices']; P = arr(d['position'], 'f4', 3); N = arr(d['normal'], 'f4', 3); U = arr(d['uv'], 'f4', 2); I = arr(d['index'], 'u4', 3)
    # Vertices that differ only in their UV are one vertex, so that the surface has no open seams.
    key, first, back = np.unique(np.round(P, 6), axis=0, return_index=True, return_inverse=True); back = back.reshape(-1)
    order = np.argsort(first); rank = np.empty_like(order); rank[order] = np.arange(len(order)); first = first[order]; back = rank[back]
    F = back[I]; ok = (F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2]); F = F[ok]; C = I[ok]
    kind = np.arange(len(I))[ok] >= d['second']['first'] if 'second' in d else np.zeros(len(F), bool)
    m = bpy.data.meshes.new(name); m.from_pydata(P[first].tolist(), [], F.tolist())
    if len(m.polygons) != len(F): raise SystemExit(f'{name}: faces were lost')
    u = m.uv_layers.new(name='UVMap'); u.data.foreach_set('uv', U[C.reshape(-1)].reshape(-1))
    for k in [d['material']] + ([d['second']['material']] if 'second' in d else []): m.materials.append(bpy.data.materials.new(k))
    m.polygons.foreach_set('material_index', kind.astype('i4')); m.polygons.foreach_set('use_smooth', np.ones(len(F), bool))
    m.normals_split_custom_set(N[C.reshape(-1)].tolist())
    o = bpy.data.objects.new(name, m); bpy.context.collection.objects.link(o); o.parent = rig
    names = [j['name'] for j in d['joints']]; J = d['J'][first]; W = d['W'][first]
    groups = [o.vertex_groups.new(name=k) for k in names]
    for i in range(len(first)):
        s = {}
        for j, w in zip(J[i], W[i]):
            if w > 1e-4: s[int(j)] = s.get(int(j), 0) + float(w)
        t = sum(s.values())
        for j, w in s.items(): groups[j].add([i], w / t, 'REPLACE')
    mod = o.modifiers.new('Armature', 'ARMATURE'); mod.object = rig
    print(name, len(F), 'triangles', len(first), 'vertices', 'size', [round(float(v), 3) for v in np.ptp(P, axis=0)])
    return o


def save(path, motion):
    path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=str(path), object_types={'ARMATURE', 'MESH'}, axis_forward='-Z', axis_up='Y', global_scale=1, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        use_space_transform=True, bake_space_transform=False, primary_bone_axis='Y', secondary_bone_axis='X', add_leaf_bones=False, armature_nodetype='NULL', use_armature_deform_only=False, mesh_smooth_type='OFF', use_tspace=False,
        path_mode='STRIP', embed_textures=False, bake_anim=motion, bake_anim_use_all_bones=True, bake_anim_use_nla_strips=False, bake_anim_use_all_actions=False, bake_anim_force_startend_keying=True, bake_anim_step=1, bake_anim_simplify_factor=0)
    raw = path.read_bytes()
    if re.search(rb'/(home|tmp|root)/', raw): raise SystemExit(f'{path.name} contains a local path')


def rest(joints):
    M = {j['name']: Matrix.Translation(Vector(j['p'])) @ Quaternion((j['q'][3], *j['q'][:3])).to_matrix().to_4x4() for j in joints}
    return M, {j['name']: (M[j['parent']].inverted() @ M[j['name']]) if j['parent'] else M[j['name']] for j in joints}


def clip(path, joints, names, c):
    """One motion on a skeleton without a mesh. Rotations are local, and only the hips move."""
    reset(); rig = skeleton(joints); _, L = rest(joints); n = c['frames']; Q = arr(c['rot'], 'f4', 4).reshape(n, len(names), 4); H = arr(c['hips'], 'f4', 3)
    top = joints[0]; up = top['p'][1]; s = bpy.context.scene; s.frame_start = 0; s.frame_end = n - 1
    a = bpy.data.actions.new(path.stem); rig.animation_data_create().action = a
    last = {}
    for k, name in enumerate(names):
        b = rig.pose.bones[name]; b.rotation_mode = 'QUATERNION'; inv = L[name].to_quaternion().inverted()
        for f in range(n):
            x, y, z, w = Q[f, k]; q = inv @ Quaternion((w, x, y, z)); q.normalize()
            if name in last and last[name].dot(q) < 0: q.negate()
            last[name] = q.copy(); b.rotation_quaternion = q; b.keyframe_insert('rotation_quaternion', frame=f, group=name)
            if k == 0:
                b.location = L[name].inverted() @ Vector([float(v) * up for v in H[f]]); b.keyframe_insert('location', frame=f, group=name)
    s.frame_set(0); save(path, True)


# --- Humanoid description --------------------------------------------------------------------------------------------

HUMAN = {'Hips': 'Hips', 'Spine02': 'Spine', 'Spine01': 'Chest', 'Spine': 'UpperChest', 'neck': 'Neck', 'Head': 'Head',
    **{f'{s}{a}': f'{s}{b}' for s in ('Left', 'Right') for a, b in (('Shoulder', 'Shoulder'), ('Arm', 'UpperArm'), ('ForeArm', 'LowerArm'), ('Hand', 'Hand'), ('UpLeg', 'UpperLeg'), ('Leg', 'LowerLeg'), ('Foot', 'Foot'), ('ToeBase', 'Toes'))}}


def tpose(joints):
    """Local transforms, in Unity space, with arms level, palms down and legs straight, as an avatar definition needs them."""
    M, _ = rest(joints); kid = {'LeftArm': 'LeftForeArm', 'LeftForeArm': 'LeftHand', 'LeftUpLeg': 'LeftLeg', 'LeftLeg': 'LeftFoot'}; kid |= {a.replace('Left', 'Right'): b.replace('Left', 'Right') for a, b in kid.items()}
    turn = {}
    for j in joints:
        n = j['name']; side = 1 if n.startswith('Left') else -1
        if n in kid:
            d = (M[kid[n]].translation - M[n].translation).normalized(); want = Vector((side, 0, 0)) if 'Arm' in n else Vector((0, -1, 0)); turn[n] = d.rotation_difference(want)
        elif n.endswith('Hand'): turn[n] = M[n].to_quaternion() @ Vector((0, 1, 0)); turn[n] = turn[n].rotation_difference(Vector((side, 0, 0)))
        elif n.endswith('Foot'):
            d = M[n.replace('Foot', 'ToeBase')].translation - M[n].translation; turn[n] = Vector((d.x, 0, d.z)).rotation_difference(Vector((0, 0, 1)))
        elif n.endswith('ToeBase'): turn[n] = turn[n.replace('ToeBase', 'Foot')]
        elif n not in HUMAN: turn[n] = turn[j['parent']]
        else: turn[n] = Quaternion()
    world = {n: (turn[n] @ M[n].to_quaternion()) for n in M}; out = []
    for j in joints:
        n, p = j['name'], j['parent']; q = (world[p].inverted() @ world[n]) if p else world[n]; t = (M[p].inverted() @ M[n]).translation if p else M[n].translation; q.normalize()
        if q.w < 0: q.negate()
        out.append({'name': n, 'parent': p or 'Armature', 'position': [round(v, 5) + 0.0 for v in (-t.x, t.y, t.z)], 'rotation': [round(v, 6) + 0.0 for v in (q.x, -q.y, -q.z, q.w)]})
    return out


# --- What the motion system in Game/Characters/Motion reads, already in Unity space ---------------------------------------

def shape(d, P, J, W):
    """Outline of the body from knee to neck: height, half width, reach ahead and behind, and the furthest that anything stands out behind. Hands are kept outside it."""
    names = [j['name'] for j in d['joints']]; arm = np.array([bool(re.search('Arm|Hand|Rag|Sleeve', n)) for n in names]); of = (arm[J] * W).sum(1); at = {j['name']: j['p'] for j in d['joints']}; tall = d['height']; out = []
    low, high = (at['LeftLeg'][1] + at['RightLeg'][1]) / 2, at['neck'][1] - 0.01 * tall
    for i in range(9):
        y = low + (high - low) * i / 8; m = (np.abs(P[:, 1] - y) < 0.02 * tall) & (of < 0.25); x, z = P[m, 0] - at['Hips'][0], P[m, 2]
        out.append([round(float(v), 4) for v in (y, np.percentile(np.abs(x), 92), np.percentile(z, 95), np.percentile(z, 5), z[np.abs(x) < 0.09 * tall].min() if (np.abs(x) < 0.09 * tall).any() else z.min())] if m.sum() > 8 else [*([round(float(y), 4)] + out[-1][1:])] if out else [round(float(y), 4), 0.12 * tall, 0.08 * tall, -0.08 * tall, -0.09 * tall])
    return out


def foot(d, P, J, W):
    """Length of the sole behind the ankle and ahead of the ball, and half of its width."""
    names = [j['name'] for j in d['joints']]; own = np.array([n in ('LeftFoot', 'LeftToeBase') for n in names]); m = ((own[J] * W).sum(1) > 0.6) & (P[:, 1] < 0.05 * d['height']); at = {j['name']: np.array(j['p']) for j in d['joints']}; a, b = at['LeftFoot'], at['LeftToeBase']; f = np.array([b[0] - a[0], b[2] - a[2]]); f /= np.linalg.norm(f); q = (P[m][:, [0, 2]] - a[[0, 2]]) @ f; w = (P[m][:, [0, 2]] - a[[0, 2]]) @ np.array([f[1], -f[0]])
    return [round(float(v), 4) for v in (max(0.02, -np.percentile(q, 3)), max(0.03, np.percentile(q, 97) - (b - a)[[0, 2]] @ f), np.percentile(np.abs(w), 85))]


def limbs(name, d, P, J, W):
    """How thick thighs, shins, upper arms and forearms are, clothes included: four fifths of the surface lie within it."""
    names = [j['name'] for j in d['joints']]; at = {j['name']: np.array(j['p']) for j in d['joints']}; own = J[np.arange(len(J)), W.argmax(1)]; out = []
    for up, down, usual in (('UpLeg', 'Leg', 0.055), ('Leg', 'Foot', 0.045), ('Arm', 'ForeArm', 0.045), ('ForeArm', 'Hand', 0.034)):
        far = []
        for side in ('Left', 'Right') if 'Leg' not in up or name not in ('voice', 'marrow', 'saint') else ():  # Under a robe that reaches the ground there is no leg to measure.
            a, b = at[side + up], at[side + down]; q = P[own == names.index(side + up)] - a; t = q @ (b - a) / ((b - a) @ (b - a)); m = (t > 0.25) & (t < 0.9); far += list(np.linalg.norm(q[m] - t[m][:, None] * (b - a), axis=1))
        out.append(round(float(np.clip(np.percentile(far, 80) if len(far) > 40 else usual * d['height'], 0.6 * usual * d['height'], 1.6 * usual * d['height'])), 4))
    return out


def legs(name, d, P, J, W):
    """
    Where both thighs and both shins really lie. The automatic rig puts its bones up to 10 cm away from the middle of
    the leg, and cloth that was laid round the bones stood off like a hoop skirt. Offset x and z from the bone, and radius.
    """
    names = [j['name'] for j in d['joints']]; at = {j['name']: np.array(j['p']) for j in d['joints']}; own = J[np.arange(len(J)), W.argmax(1)]; out = []
    for up, down, usual in (('UpLeg', 'Leg', 0.052), ('Leg', 'Foot', 0.040)):
        for side in ('Left', 'Right'):
            a, b = at[side + up], at[side + down]; v = b - a; q = P[own == names.index(side + up)] - a; t = q @ v / (v @ v); m = (t > 0.2) & (t < 0.95); q = (q - t[:, None] * v)[m][:, [0, 2]]
            if len(q) < 40 or name in ('voice', 'marrow', 'saint'): out.append([0.0, 0.0, round(usual * d['height'], 4)]); continue
            lo, hi = np.percentile(q, [4, 96], axis=0); c = (lo + hi) / 2; r = np.percentile(np.linalg.norm(q - c, axis=1), 85); out.append([round(float(-c[0]), 4) + 0.0, round(float(c[1]), 4) + 0.0, round(float(np.clip(r, 0.6 * usual * d['height'], 1.6 * usual * d['height'])), 4)])
    return out


def rig(name, d, chains):
    index = {j['name']: i for i, j in enumerate(d['joints'])}; r = lambda v, k=5: round(float(v), k) + 0.0
    joints = [[j['name'], index[j['parent']] if j['parent'] else -1, *(r(v) for v in (-j['p'][0], j['p'][1], j['p'][2])), *(r(v, 6) for v in (j['q'][0], -j['q'][1], -j['q'][2], j['q'][3]))] for j in d['joints']]
    out = {'height': r(d['height'], 4), 'joints': joints}
    if name != 'hound': out['shape'] = shape(d, d['P'], d['J'], d['W']); out['foot'] = foot(d, d['P'], d['J'], d['W']); out['limbs'] = limbs(name, d, d['P'], d['J'], d['W']); out['legs'] = legs(name, d, d['P'], d['J'], d['W'])
    out['chains'] = [dict(c, joints=[index[n] for n in c['joints']], tip=[r(-c['tip'][0]), r(c['tip'][1]), r(c['tip'][2])]) for c in chains]
    return out


def clips(path, sets):
    """See MotionLibrary.cs. Rotations are 16-bit, hips are in heights of the hips at rest."""
    text = lambda t: struct.pack('<H', len(t)) + t.encode(); out = [b'LNMO', struct.pack('<II', 1, len(sets))]
    for joints, library in sets:
        out += [struct.pack('<I', len(joints))] + [text(j) for j in joints] + [struct.pack('<I', len(library))]
        for n, c in library.items():
            g = c.get('gait'); k = len(joints); q = arr(c['rot'], 'f4', 4).reshape(-1, k, 4) * [1, -1, -1, 1]; h = arr(c['hips'], 'f4', 3) * [-1, 1, 1]; sign = np.ones((len(q), k, 1))
            for f in range(1, len(q)): sign[f] = np.where((q[f] * sign[f] * q[f - 1] * sign[f - 1]).sum(-1, keepdims=True) < 0, -1, 1) * 1.0
            q = q * sign; speed = g['speed'] if g else c.get('speed') or 0
            out += [text(n), struct.pack('<IIf', len(q), int(c['loop']), FPS), struct.pack('<5f', speed, -g['heading'] if g else 0, *((g['lOff'], g['rOn'], g['rOff']) if g else (0, 0, 0))), h.astype('<f4').tobytes(), np.round(q * 32767).astype('<i2').tobytes()]
    path.write_bytes(b''.join(out)); print(path.name, path.stat().st_size, 'bytes')


def write(rigs, facts):
    """rigs.json and avatars.json. Whoever is in them already and is not made in this run stays as he is: the Professor has a script of her own."""
    old = lambda f: json.loads((OUT / f).read_text()) if (OUT / f).exists() else {}
    rigs = {**old('rigs.json'), **rigs}; facts = {**old('avatars.json').get('characters', {}), **facts}
    (OUT / 'rigs.json').write_text('{\n' + ',\n'.join(f' "{n}": ' + json.dumps(q, separators=(',', ':')) for n, q in rigs.items()) + '\n}\n')
    bones = lambda n: '[\n    ' + ',\n    '.join(json.dumps(b) for b in facts[n]['tPose']) + '\n   ]'
    text = '{\n "version": 1,\n "note": "Bone name to Unity HumanBodyBones name. tPose lists local transforms in Unity space for HumanDescription.skeleton.",\n "human": ' + json.dumps(HUMAN) + ',\n "clipSkeleton": "hunter",\n "characters": {\n' + ',\n'.join(f'  "{n}": {{' + ', '.join(f'"{k}": {json.dumps(v)}' for k, v in f.items() if k != 'tPose') + (f',\n   "tPose": {bones(n)}' if 'tPose' in f else '') + '}' for n, f in facts.items()) + '\n }\n}\n'
    json.loads(text); (OUT / 'avatars.json').write_text(text)


if __name__ == '__main__':
    data = json.loads((TMP / 'characters.json').read_text()); only = set(sys.argv[1:]); people = data['people']; facts, rigs = {}, {}; bare = people['hunter']['joints']
    for name, d in people.items():
        d['P'] = arr(d['position'], 'f4', 3); chains = []; J, W = arr(d['skinJoint'], 'u2', 4), arr(d['skinWeight'], 'f4', 4); d['joints'], d['J'], d['W'], chains = dress(name, d, d['P'], J, W, arr(d['index'], 'u4', 3)); rigs[name] = rig(name, d, chains)
        facts[name] = {'file': f'{name}.fbx', 'height': round(d['height'], 4), 'materials': [d['material']] + ([d['second']['material']] if 'second' in d else []), 'rig': 'Generic' if name == 'hound' else 'Humanoid', 'triangles': len(arr(d['index'], 'u4', 3))}
        if name != 'hound': facts[name]['tPose'] = tpose(d['joints'])
        if only and name not in only: continue
        reset(); body(name, d, skeleton(d['joints'])); save(OUT / f'{name}.fbx', False)
    for name, c in data['clips'].items():
        if not only or name in only: clip(CLIPS / f'{name}.fbx', bare, data['joints'], c)
    for name, c in data['hound']['clips'].items():
        if not only or f'hound_{name}' in only: clip(CLIPS / f'hound_{name}.fbx', people['hound']['joints'], data['hound']['joints'], c)
    clips(OUT / 'motion.bytes', [(data['joints'], data['clips']), (data['hound']['joints'], data['hound']['clips'])])
    write(rigs, facts)
