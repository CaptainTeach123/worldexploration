"""
Builds the FBX files of people, creatures and their motion from the data that tools/unity/motion.ts prepares.
    PYTHONHASHSEED=0 python tools/unity/characters.py
Needs `pip install bpy`. Reads $TLN_TMP/characters.json and writes unity/Assets/LongNight/Art/Characters.
Every node is written with the axes of FBX itself (+Y up, facing +Z), so Unity adds no rotation or scale.
"""
import base64, datetime, json, os, re, sys
from pathlib import Path
import bpy
import numpy as np
from mathutils import Matrix, Quaternion, Vector

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'unity/Assets/LongNight/Art/Characters'
TMP = Path(os.environ.get('TLN_TMP', ROOT / 'node_modules/.unity-export'))
FPS = 30
if os.environ.get('PYTHONHASHSEED') != '0':  # The exporter derives its identifiers from hash().
    os.execve(sys.executable, [sys.executable, *sys.argv], {**os.environ, 'PYTHONHASHSEED': '0'})
data = json.loads((TMP / 'characters.json').read_text())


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
    names = [j['name'] for j in d['joints']]; J = arr(d['skinJoint'], 'u2', 4)[first]; W = arr(d['skinWeight'], 'f4', 4)[first]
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
        else: turn[n] = Quaternion()
    world = {n: (turn[n] @ M[n].to_quaternion()) for n in M}; out = []
    for j in joints:
        n, p = j['name'], j['parent']; q = (world[p].inverted() @ world[n]) if p else world[n]; t = (M[p].inverted() @ M[n]).translation if p else M[n].translation; q.normalize()
        if q.w < 0: q.negate()
        out.append({'name': n, 'parent': p or 'Armature', 'position': [round(v, 5) + 0.0 for v in (-t.x, t.y, t.z)], 'rotation': [round(v, 6) + 0.0 for v in (q.x, -q.y, -q.z, q.w)]})
    return out


only = set(sys.argv[1:]); people = data['people']; facts = {}
for name, d in people.items():
    facts[name] = {'file': f'{name}.fbx', 'height': round(d['height'], 4), 'materials': [d['material']] + ([d['second']['material']] if 'second' in d else []), 'rig': 'Generic' if name == 'hound' else 'Humanoid', 'triangles': len(arr(d['index'], 'u4', 3))}
    if name != 'hound': facts[name]['tPose'] = tpose(d['joints'])
    if only and name not in only: continue
    reset(); body(name, d, skeleton(d['joints'])); save(OUT / f'{name}.fbx', False)
for name, c in data['clips'].items():
    if not only or name in only: clip(OUT / 'Motion' / f'{name}.fbx', people['hunter']['joints'], data['joints'], c)
for name, c in data['hound']['clips'].items():
    if not only or f'hound_{name}' in only: clip(OUT / 'Motion' / f'hound_{name}.fbx', people['hound']['joints'], data['hound']['joints'], c)
bones = lambda n: '[\n    ' + ',\n    '.join(json.dumps(b) for b in facts[n]['tPose']) + '\n   ]'
text = '{\n "version": 1,\n "note": "Bone name to Unity HumanBodyBones name. tPose lists local transforms in Unity space for HumanDescription.skeleton.",\n "human": ' + json.dumps(HUMAN) + ',\n "clipSkeleton": "hunter",\n "characters": {\n' + ',\n'.join(f'  "{n}": {{' + ', '.join(f'"{k}": {json.dumps(v)}' for k, v in f.items() if k != 'tPose') + (f',\n   "tPose": {bones(n)}' if 'tPose' in f else '') + '}' for n, f in facts.items()) + '\n }\n}\n'
json.loads(text); (OUT / 'avatars.json').write_text(text)
