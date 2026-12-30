"""
Finishes the Professor, from what Meshy generated for her to what Unity takes in: professor.fbx, her entries in rigs.json
and avatars.json, and her three pictures.
    TLN_SOURCE=<folder with professor.rig.glb and professor.reference.png> python tools/unity/professor.py [--fbx-only]
Needs `pip install bpy`, or Blender: blender --background --factory-startup --python tools/unity/professor.py -- [--fbx-only]
Run it after characters.py, which keeps her entries, and before gear.py, which makes her strap. The same input gives the same files.
"""
import os, sys, time, zlib
from pathlib import Path
import bpy
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import characters as C
import io_scene_fbx.fbx_utils as fbx
import professor_paint as paint
import professor_shape as S
from cloth import dress

NAME = 'professor'; SOURCE = Path(os.environ['TLN_SOURCE']); args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else sys.argv[1:]
fbx.hash = lambda key: zlib.crc32(repr(key).encode()) + (zlib.adler32(repr(key).encode()) << 31)  # Identifiers that do not change from run to run. The others get theirs from PYTHONHASHSEED, which Blender ignores.


def shape():
    s, raw = S.read(SOURCE / f'{NAME}.rig.glb'); f = C.TMP / f'{NAME}.generated.png'; f.parent.mkdir(parents=True, exist_ok=True); f.write_bytes(raw); T = paint.picture(f); f.unlink()
    S.sort(s, T); s.keep(s.kind >= 0); S.mend(s); S.face(s, T); S.spectacles(s); hat = len(s.F); S.posy(s); pocket = len(s.F); S.pockets(s); hung = len(s.F); S.bundle(s); s.piece = np.full(len(s.F), 'body', dtype='U8'); g = s.middle()
    s.piece[np.isin(s.kind, (S.DRESS, S.LEATHER))] = 'dress'; s.piece[s.kind == S.PLANT] = 'dress'; s.piece[(s.kind == S.LEATHER) & (g[:, 1] < 0.32) & (S.islands(len(s.P), s.F)[s.F[:, 0]] != np.bincount(S.islands(len(s.P), s.F)[s.F[:, 0]]).argmax())] = 'boots'; s.piece[(s.kind == S.LEATHER) & (g[:, 0] < -0.205) & (g[:, 1] > 0.78) & (g[:, 1] < 1.055)] = 'satchel'
    s.piece[s.kind == S.SHAWL] = 'shawl'; s.piece[s.kind == S.HAT] = 'hat'; s.piece[hat:pocket] = 'hat'; s.piece[pocket:hung] = 'plants'; s.piece[hung:] = 'bundle'; s.piece[s.kind == S.BUNDLE] = 'bundle';
    cloth = S.hang(s); S.settle(s, cloth); S.trim(s); n = S.stockings(s); s.piece = np.concatenate([s.piece, np.full(n, 'boots')])
    q = np.unique(np.round(s.P.astype('f4'), 6), axis=0, return_inverse=True)[1].reshape(-1)[s.F]; ok = (q[:, 0] != q[:, 1]) & (q[:, 1] != q[:, 2]) & (q[:, 0] != q[:, 2]); once = np.zeros(len(q), bool); once[np.unique(np.sort(q, axis=1), axis=0, return_index=True)[1]] = True; s.keep(ok & once); s.P[:, 1] -= s.P[:, 1].min(); S.darn(s); S.darn(s, 45, 0.85); S.darn(s, -45, 0.85); return s, T


def corners(s, U):
    """One vertex for each point, place on the picture and normal. An edge sharper than 65 degrees stays an edge."""
    a, b, c = (s.P[s.F[:, i]] for i in range(3)); big = np.cross(b - a, c - a); n = S.unit(big); around = [[] for _ in s.P]
    for i, f in enumerate(s.F.tolist()):
        for v in f: around[v].append(i)
    N = np.zeros((len(s.F), 3, 3))
    for i, f in enumerate(s.F.tolist()):
        for k, v in enumerate(f): q = around[v]; m = n[q] @ n[i] > 0.42; N[i, k] = big[q][m].sum(0)
    N = S.unit(N); part = np.array(sorted(set(s.piece))); of = np.searchsorted(part, s.piece); first = np.full(len(s.P), 99); rank = {'body': 3, 'boots': 2, 'dress': 4, 'shawl': 1, 'hat': 0, 'satchel': 5, 'bundle': 0, 'plants': 0}; best = np.array([rank[p] for p in part])
    for i in range(3): np.minimum.at(first, s.F[:, i], best[of])  # A point between two stuffs belongs to the one that hangs over the other.
    where = np.array(['body'] * len(s.P), dtype='U8')
    for p in part: m = np.zeros(len(s.P), bool); m[np.unique(s.F[s.piece == p])] = True; where[m & (first == rank[p])] = p
    key, one, back = np.unique(np.round(np.c_[s.F.reshape(-1), U.reshape(-1, 2) * 1e5, N.reshape(-1, 3) * 1e3]), axis=0, return_index=True, return_inverse=True); v = s.F.reshape(-1)[one]
    return s.P[v].astype('f4'), N.reshape(-1, 3)[one].astype('f4'), U.reshape(-1, 2)[one].astype('f4'), back.reshape(-1, 3).astype('u4'), v, where[v]


def main():
    t = time.time(); C.reset(); s, T = shape(); print(len(s.F), 'triangles'); cache = C.TMP / f'{NAME}.layout.npz'
    if '--fbx-only' in args and cache.exists() and len(np.load(cache)['U']) == len(s.F): U = np.load(cache)['U']
    else:
        U, frame, scale = paint.layout(s, paint.seen(s)); C.TMP.mkdir(parents=True, exist_ok=True); np.savez(cache, U=U)
        paint.paint(s, U, frame, scale, T, paint.picture(SOURCE / f'{NAME}.reference.png'), C.ROOT / 'unity/Assets/LongNight/Art/Textures/Characters', f'{NAME}_body')
    P, N, V, F, v, part = corners(s, U); W = s.W[v]; J = np.argsort(-W, axis=1)[:, :4].astype('u2'); W = np.take_along_axis(W, J.astype(int), 1); W = (W / W.sum(1, keepdims=True)).astype('f4'); joints = []
    parents = {'Spine02': 'Hips', 'Spine01': 'Spine02', 'Spine': 'Spine01', 'neck': 'Spine', 'Head': 'neck', **{a + b: c if c == 'Spine' or c == 'Hips' else a + c for a in ('Left', 'Right') for b, c in (('Shoulder', 'Spine'), ('Arm', 'Shoulder'), ('ForeArm', 'Arm'), ('Hand', 'ForeArm'), ('UpLeg', 'Hips'), ('Leg', 'UpLeg'), ('Foot', 'Leg'), ('ToeBase', 'Foot'))}}
    for j in S.JOINTS: p, R = s.joints[j]; joints.append({'name': j, 'parent': parents.get(j), 'p': [float(x) for x in p], 'q': [float(x) for x in S.quaternion(R)]})
    d = {'height': S.TALL, 'material': f'{NAME}_body', 'joints': joints, 'vertices': len(P), 'part': part}; d['joints'], J, W, chains = dress(NAME, d, P, J, W, F)
    J, W = S.follow(s, v, J, W, len(d['joints'])); lab = S.islands(len(s.P), s.F)[v]; apron = np.flatnonzero(part == 'dress')
    def plants(J, W):
        """A plant in a pocket goes with the leather behind its foot, all in one piece."""
        J, W = J.copy(), W.copy()
        for i in np.unique(lab[part == 'plants']): m = np.flatnonzero(lab == i); foot = P[m[P[m, 1].argmin()]]; k = apron[np.linalg.norm(P[apron] - foot, axis=1).argmin()]; J[m], W[m] = J[k], W[k]
        return J, W
    laid = plants(*S.drape(P, J, W, d['joints'], part == 'dress')); J, W = plants(J, W)  # Legs and outline are measured before the skirt takes part in the legs, or it would count as leg.
    import base64; code = lambda a, t: base64.b64encode(np.ascontiguousarray(a, dtype=t).tobytes()); d.update(position=code(P, 'f4'), normal=code(N, 'f4'), uv=code(V, 'f4'), index=code(F, 'u4'), J=laid[0], W=laid[1], P=P)
    C.reset(); C.body(NAME, d, C.skeleton(d['joints'])); C.save(C.OUT / f'{NAME}.fbx', False); fact = {'file': f'{NAME}.fbx', 'height': S.TALL, 'materials': [d['material']], 'rig': 'Humanoid', 'triangles': len(F), 'tPose': C.tpose(d['joints'])}
    # Her skirt is of long triangles, between whose corners the outline found nothing. So it is measured on points all over the surface.
    d.update(J=J, W=W); r = C.rig(NAME, d, chains); at, who = [P], [np.arange(len(P))]; long = max(np.linalg.norm(P[F[:, i]] - P[F[:, i - 1]], axis=1).max() for i in range(3)); n = int(np.ceil(long / 0.02))
    for i in range(1, n):
        for k in range(0, n - i): w = np.array([i, k, n - i - k]) / n; at.append(np.einsum('k,nkc->nc', w, P[F])); who.append(F[:, int(w.argmax())])
    keep = np.unique(np.round(np.concatenate(at) / 0.008), axis=0, return_index=True)[1]; who = np.concatenate(who)[keep]; r['shape'] = C.shape(d, np.concatenate(at)[keep], J[who], W[who])
    C.write({NAME: r}, {NAME: fact}); print(round(time.time() - t), 's')


if __name__ == '__main__': main()
