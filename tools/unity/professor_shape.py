"""
The shape of the Professor: takes the generated model apart, repairs it, and gives it arms that hang, a face, spectacles and dried plants.
Used by professor.py. The space is that of the FBX file: metres, +Y up, facing +Z, left is +X.

What the generator got right is kept: dress, apron with its pockets, shawl, satchel, hat, hair, hands and boots. What it
got wrong is made anew here: the face (a crooked mouth and no eyes), the flowers of the hat (lumps that hung in the air),
the spectacles (seven-cornered), and arms a hand too short.
"""
import json, struct
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

TALL = 1.68          # From the ground to the crown of the head. The hat stands above it.
CROWN = 0.910 * 0.944  # Where the skull ends in the units of the generated file, found by taking the hat off.
JOINTS = ['Hips', 'Spine02', 'Spine01', 'Spine', 'neck', 'Head', *(s + j for s in ('Left', 'Right') for j in ('Shoulder', 'Arm', 'ForeArm', 'Hand')), *(s + j for s in ('Left', 'Right') for j in ('UpLeg', 'Leg', 'Foot', 'ToeBase'))]
SKIN, HAIR, SHAWL, DRESS, LEATHER, HAT, BUNDLE, PLANT, BRASS = range(9)
unit = lambda v: v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)
ramp = lambda x, a, b: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
bell = lambda x, w: np.exp(-(x / w) ** 2)


def matrix(q):
    x, y, z, w = q; return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def quaternion(R):
    """x, y, z, w of a rotation."""
    w = np.sqrt(max(0, 1 + R[0, 0] + R[1, 1] + R[2, 2])) / 2; x, y, z = (np.sqrt(max(0, 1 + s * R[0, 0] + t * R[1, 1] + u * R[2, 2])) / 2 for s, t, u in ((1, -1, -1), (-1, 1, -1), (-1, -1, 1)))
    q = np.array([np.copysign(x, R[2, 1] - R[1, 2]), np.copysign(y, R[0, 2] - R[2, 0]), np.copysign(z, R[1, 0] - R[0, 1]), w]); return q / np.linalg.norm(q)


def between(a, b):
    """The shortest turn that takes one direction to another."""
    a, b = unit(a), unit(b); v = np.cross(a, b); c = a @ b; K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); return np.eye(3) + K + K @ K / (1 + c)


def islands(n, F):
    lab = np.arange(n)
    while True:
        m = lab[F].min(1); new = lab.copy(); [np.minimum.at(new, F[:, i], m) for i in range(3)]; new = new[new]
        if (new == lab).all(): return lab
        lab = new


class Shape:
    """Welded points, triangles, and for each corner its place in the generated picture (or in a swatch, see `made`)."""
    def __init__(self, P, F, U, W, joints): self.P, self.F, self.U, self.W, self.joints = P, F, U, W, joints
    def keep(self, faces):
        for k in ('F', 'U', 'kind', 'made', 'piece'):
            if hasattr(self, k): setattr(self, k, getattr(self, k)[faces])
        self.tidy()
    def tidy(self):
        used = np.unique(self.F); to = np.full(len(self.P), -1); to[used] = np.arange(len(used)); self.P, self.W, self.F = self.P[used], self.W[used], to[self.F]
    def add(self, P, F, U, kind, bone, made):
        """New triangles. `bone` is a joint or a row of weights for each point; `made` says what their U means."""
        P = np.asarray(P, float); F = np.asarray(F, int); W = np.zeros((len(P), len(JOINTS))); W[:, JOINTS.index(bone)] = 1
        self.F = np.concatenate([self.F, F + len(self.P)]); self.P = np.concatenate([self.P, P]); self.W = np.concatenate([self.W, W]); self.U = np.concatenate([self.U, np.asarray(U, float).reshape(-1, 3, 2)]); self.kind = np.concatenate([self.kind, np.broadcast_to(kind, len(F))]); self.made = np.concatenate([self.made, np.full(len(F), made)])
    def middle(self): return self.P[self.F].mean(1)
    def areas(self): a, b, c = (self.P[self.F[:, i]] for i in range(3)); return np.linalg.norm(np.cross(b - a, c - a), axis=1) / 2
    def tree(self, faces=None): return BVHTree.FromPolygons(self.P.tolist(), (self.F if faces is None else self.F[faces]).tolist())


def read(path):
    """The rigged export, in metres and as it stands, turned over so that the satchel hangs at the right hip: the left one carries the sheath and the lantern."""
    b = path.read_bytes(); n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + n]); raw = b[28 + n:]
    def get(i):
        a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]; t = np.dtype({5126: '<f4', 5123: '<u2', 5125: '<u4', 5121: 'u1'}[a['componentType']]); w = {'SCALAR': 1, 'VEC2': 2, 'VEC3': 3, 'VEC4': 4, 'MAT4': 16}[a['type']]; o = v.get('byteOffset', 0) + a.get('byteOffset', 0); s = v.get('byteStride') or t.itemsize * w
        at = np.arange(a['count'])[:, None] * s + np.arange(t.itemsize * w) + o; return np.frombuffer(raw, 'u1')[at].copy().view(t).reshape(a['count'], w)
    nodes = j['nodes']; up = {c: i for i, q in enumerate(nodes) for c in q.get('children', [])}
    def world(i):
        q = nodes[i]; M = np.eye(4); M[:3, :3] = matrix(q.get('rotation', [0, 0, 0, 1])) * np.array(q.get('scale', [1, 1, 1])); M[:3, 3] = q.get('translation', [0, 0, 0]); return world(up[i]) @ M if i in up else M
    skin = j['skins'][0]; names = [nodes[i]['name'] for i in skin['joints']]; worlds = [world(i) for i in skin['joints']]; prim = j['meshes'][0]['primitives'][0]; att = prim['attributes']
    bind = np.array([w @ m.reshape(4, 4).T for w, m in zip(worlds, get(skin['inverseBindMatrices']))]); P = get(att['POSITION']); J, Q = get(att['JOINTS_0']).astype(int), get(att['WEIGHTS_0']).astype(float); Q /= Q.sum(1, keepdims=True)
    k = TALL / CROWN; X = np.einsum('nk,nkab,nb->na', Q, bind[J], np.c_[P, np.ones(len(P))])[:, :3] * k * [-1, 1, 1]; swap = lambda s: s.replace('Left', '?').replace('Right', 'Left').replace('?', 'Right')
    to = np.array([JOINTS.index(swap(s)) if swap(s) in JOINTS else JOINTS.index('Head') if s.startswith('head') else JOINTS.index(swap(s).replace('_End', '').replace('Toe_end', 'ToeBase')) for s in names]); W = np.zeros((len(P), len(JOINTS)))
    for c in range(4): np.add.at(W, (np.arange(len(P)), to[J[:, c]]), Q[:, c])
    joints = {}
    for s, M in zip(names, worlds):
        if swap(s) not in JOINTS: continue
        R = unit(M[:3, :3].T).T; y, z = R[:, 1] * [-1, 1, 1], R[:, 2] * [-1, 1, 1]; joints[swap(s)] = (M[:3, 3] * k * [-1, 1, 1], np.stack([np.cross(y, z), y, z], 1))
    F = get(prim['indices']).reshape(-1, 3).astype(int)[:, ::-1]; U = get(att['TEXCOORD_0']).astype(float)[F]
    _, first, back = np.unique(np.round(X, 5), axis=0, return_index=True, return_inverse=True); F = back.reshape(-1)[F]; ok = (F[:, 0] != F[:, 1]) & (F[:, 1] != F[:, 2]) & (F[:, 0] != F[:, 2])
    v = j['bufferViews'][j['images'][j['textures'][j['materials'][0]['pbrMetallicRoughness']['baseColorTexture']['index']]['source']]['bufferView']]; picture = raw[v.get('byteOffset', 0):][:v['byteLength']]
    return Shape(X[first], F[ok], U[ok], W[first], joints), picture


def sort(s, picture):
    """What each triangle is made of, by its colour in the generated picture (linear rows from the top) and by where it lies."""
    n = len(picture); c = np.zeros((len(s.F), 3))
    for a in ([1 / 3] * 3, [.6, .2, .2], [.2, .6, .2], [.2, .2, .6]): q = np.einsum('i,nij->nj', a, s.U); c += picture[(q[:, 1] * n).astype(int).clip(0, n - 1), (q[:, 0] * n).astype(int).clip(0, n - 1)] / 4
    g = s.middle(); part = islands(len(s.P), s.F)[s.F[:, 0]]; ids, count = np.unique(part, return_counts=True); s.kind = np.full(len(s.F), LEATHER); s.made = np.zeros(len(s.F), int); body = ids[count.argmax()]
    r, gr, b = c.T; own = part == body
    s.kind[own & (r < gr * 1.13) & (gr > b * 1.1)] = DRESS; s.kind[own & (r > gr * 1.3) & (b > gr * 1.02) | own & (g[:, 1] > 1.2) & (g[:, 1] < 1.52) & (r > gr * 1.18) & (b > gr * 0.88) & (r < .45) | own & (g[:, 1] > 1.26) & (np.abs(g[:, 0]) > 0.075) & (np.abs(g[:, 0]) < 0.33) & (g[:, 1] < 1.44) & (r > gr * 1.05) & (b > gr * 0.7) & (r < .45)] = SHAWL; head = own & (g[:, 1] > 1.40) & (np.abs(g[:, 0]) < 0.17); skin = own & (r > .45) & (r > b * 1.22) & (gr > b)
    s.kind[own & head & (s.kind != SHAWL) & (g[:, 1] > 1.44)] = HAIR; s.kind[skin & ((np.abs(g[:, 0]) > 0.3) | (g[:, 1] < 1.62) & (np.abs(g[:, 0]) < 0.10) & (g[:, 2] > 0) | (g[:, 1] < 1.44) & head | (g[:, 1] > 1.25) & (np.abs(g[:, 0]) < 0.1))] = SKIN
    for i, k in sorted(zip(ids, count), key=lambda q: -q[1])[1:]:
        m = part == i; low, high = g[m].min(0), g[m].max(0); s.kind[m] = HAT if k > 1200 else LEATHER if high[1] < 0.3 else BUNDLE if k > 200 else -1
    # Holes of the lace showed the dress as a flat green stain. They become lace, which is painted there afterwards.
    m = np.flatnonzero(own & (s.kind != SHAWL) & (g[:, 1] > 1.1)); lab = islands(len(s.P), s.F[m])[s.F[m, 0]]; area = s.areas()
    for i in np.unique(lab):
        f = m[lab == i]
        if area[f].sum() < 0.004 and np.isin(s.F[s.kind == SHAWL], s.F[f]).any(): s.kind[f] = SHAWL; s.made[f] = 3
    f = own & np.isin(s.kind, (DRESS, LEATHER)) & ((np.abs(g[:, 0]) > 0.09) & (np.abs(g[:, 0]) < 0.25) & (g[:, 1] > 1.305) | (g[:, 2] < -0.09) & (np.abs(g[:, 0]) < 0.22) & (g[:, 1] > 1.17) & (g[:, 1] < 1.42)); s.kind[f] = SHAWL; s.made[f] = 3
    # Other small patches take the kind of what is around them.
    for _ in range(3):
        for a in np.unique(s.kind[own]):
            m = np.flatnonzero(s.kind == a); lab = islands(len(s.P), s.F[m])[s.F[m, 0]]
            for i in np.unique(lab):
                f = m[lab == i]
                if area[f].sum() > 0.0035: continue
                near = np.isin(s.F, np.unique(s.F[f])).any(1); near[f] = False; near &= s.kind >= 0
                if near.any(): s.kind[f] = np.bincount(s.kind[near]).argmax()
    apron = (s.kind == DRESS) & (g[:, 2] > 0.17) & (g[:, 1] < 0.98) & (g[:, 1] > 0.60) & (g[:, 0] > -0.16) & (g[:, 0] < 0.24); s.kind[apron] = PLANT  # Herbs that are painted on the pockets.
    return c


def mend(s):
    """Closes the slits along which the generator left the shawl open: edges with one triangle whose ends nearly touch."""
    E = np.sort(np.concatenate([s.F[:, [0, 1]], s.F[:, [1, 2]], s.F[:, [2, 0]]]), 1); u, c = np.unique(E, axis=0, return_counts=True); open_ = np.unique(u[c == 1]); open_ = open_[s.P[open_, 1] > 0.5]; to = np.arange(len(s.P)); D = np.linalg.norm(s.P[open_][:, None] - s.P[open_][None], axis=2) + np.eye(len(open_)); done = set()
    for a, b in sorted(((i, k) for i, k in zip(*np.nonzero(D < 0.007)) if i < k), key=lambda q: D[q]):
        if a in done or b in done: continue
        done |= {a, b}; to[open_[b]] = open_[a]; s.P[open_[a]] = (s.P[open_[a]] + s.P[open_[b]]) / 2
    s.F = to[s.F]; ok = (s.F[:, 0] != s.F[:, 1]) & (s.F[:, 1] != s.F[:, 2]) & (s.F[:, 0] != s.F[:, 2]); s.keep(ok); print('   ', len(done) // 2, 'slits closed')


# --- The face ---------------------------------------------------------------------------------------------------------

FACE_X, FACE_Z = -0.0045, -0.0106  # The axis of the head, after the scale of 1.68 / crown.
SCALE = 1.68 / CROWN / (1.68 / 0.910)  # The table below was measured on the model when the hat's tip counted as height.
ANGLES = [0, 15, 30, 45, 60, 75, 90, 110, 130]
ROUND = [  # Height, then the distance from the axis in millimetres at each of the angles. A full face with jowls and a second chin.
    (1.575, 66, 66, 66, 64, 62, 60, 59, 59, 59), (1.555, 79, 79, 78, 75, 71, 67, 64, 64, 64), (1.530, 87, 87, 85, 80, 74, 68, 65, 64, 64), (1.505, 89, 89, 86, 81, 74, 67, 63, 62, 62),
    (1.480, 89, 89, 87, 81, 74, 67, 62, 61, 61), (1.455, 90, 91, 90, 85, 77, 69, 63, 61, 61), (1.430, 91, 91, 89, 85, 77, 69, 63, 60, 60), (1.410, 91, 90, 87, 82, 75, 67, 61, 58, 57), (1.395, 88, 87, 83, 78, 71, 64, 59, 57, 56), (1.383, 81, 80, 77, 72, 66, 60, 57, 55, 54),
    (1.372, 72, 72, 70, 67, 62, 58, 54, 53, 52), (1.358, 66, 66, 65, 62, 59, 55, 52, 51, 51), (1.343, 58, 58, 58, 57, 55, 52, 50, 49, 49), (1.328, 55, 55, 56, 56, 55, 51, 49, 49, 49), (1.313, 57, 58, 59, 60, 58, 53, 50, 49, 49), (1.295, 65, 66, 68, 69, 64, 56, 51, 50, 50), (1.275, 78, 79, 81, 77, 67, 58, 52, 50, 50)]


def relief(x, y):
    """How far the features stand out of the round of the head, in metres, for a place seen from the front. Eyes at x = 28 mm, y = 1.481."""
    a = np.abs(x); h = -0.0062 * bell(a - 0.0270, 0.0150) * bell(y - 1.4835, 0.0085) + 0.0042 * bell(a - 0.0280, 0.0100) * bell(y - 1.4808, 0.0056)
    h += 0.0034 * bell(a - 0.024, 0.020) * bell(y - 1.4985, 0.0065) - 0.0022 * bell(a, 0.010) * bell(y - 1.489, 0.008)  # Brows, and the root of the nose.
    down = np.clip((1.492 - y) / (1.492 - 1.4535), 0, 1); wide = 0.0062 + 0.0050 * down ** 2; h += 0.0205 * down ** 1.35 * bell(a, wide * 1.25) * ramp(y, 1.4435, 1.4525)  # The nose.
    h += 0.0085 * bell(a - 0.0115, 0.0062) * bell(y - 1.4505, 0.0068) * ramp(y, 1.4430, 1.4480) - 0.0022 * bell(a - 0.0185, 0.004) * bell(y - 1.450, 0.009)
    h += 0.0058 * bell(a - 0.0370, 0.0190) * bell(y - 1.4530, 0.0150)  # Cheeks.
    fold = 0.0170 + 0.0115 * np.clip((1.449 - y) / 0.027, 0, 1.25); h -= 0.0022 * bell(a - fold, 0.0032) * ramp(y, 1.410, 1.422) * ramp(1.456 - y, 0, 0.008)
    lip = ramp(0.0225 - a, 0, 0.012); h += lip * (0.0034 * bell(y - 1.4302, 0.0032) + 0.0042 * bell(y - 1.4215, 0.0036)); h -= 0.0026 * bell(y - 1.4263 - 0.35 * a * a / 0.0225, 0.0016) * ramp(0.026 - a, 0, 0.006); h -= 0.0012 * bell(a, 0.0035) * bell(y - 1.437, 0.005)
    h -= 0.0028 * bell(a, 0.016) * bell(y - 1.4115, 0.0050); h += 0.0052 * bell(a, 0.0165) * bell(y - 1.3985, 0.0095)  # Under the lip, and the chin.
    return h


def head(theta, y):
    """The distance of the skin from the axis of the head."""
    rows = np.array([r[0] for r in ROUND]); T = np.array([r[1:] for r in ROUND]) / 1000; t = np.abs(np.degrees(theta)); y = np.asarray(y, float); i = np.clip(len(rows) - 1 - np.searchsorted(rows[::-1], y), 0, len(rows) - 2); f = np.clip((rows[i] - y) / (rows[i] - rows[i + 1]), 0, 1)
    def along(q):  # A smooth curve through the values of one row.
        k = np.clip(np.searchsorted(ANGLES, t, side='right') - 1, 0, len(ANGLES) - 2); A = np.array(ANGLES, float); w = np.clip((t - A[k]) / (A[k + 1] - A[k]), 0, 1); V = T[q]; at = lambda j: np.take_along_axis(V, np.clip(np.abs(j), 0, len(A) - 1)[..., None], -1)[..., 0]
        a, b, c, d = at(k - 1), at(k), at(k + 1), at(k + 2); return b + 0.5 * w * (c - a + w * (2 * a - 5 * b + 4 * c - d + w * (3 * (b - c) + d - a)))
    a, b, c, d = along(np.clip(i - 1, 0, len(rows) - 1)), along(i), along(i + 1), along(np.clip(i + 2, 0, len(rows) - 1)); R = b + 0.5 * f * (c - a + f * (2 * a - 5 * b + 4 * c - d + f * (3 * (b - c) + d - a)))
    return R + relief(R * np.sin(theta), y) * ramp(np.cos(theta), 0.1, 0.5)


def skin_at(theta, y): R = head(theta, y); return np.stack([FACE_X + R * np.sin(theta), y, FACE_Z / SCALE + R * np.cos(theta)], -1)
def grow(P): return P * np.array([1, 1, 1]) * SCALE


def face(s, picture):
    """A new skin for face, neck and breast. Its edge lies under the hair, the collar and the shawl, so no seam is seen."""
    half = np.radians([0, 2.2, 4.6, 7.2, 10, 13.2, 16.4, 19.6, 23, 27, 32, 38, 46, 56, 68, 82, 98, 116]); th = np.concatenate([-half[:0:-1], half])
    ys = np.array([1.572, 1.555, 1.538, 1.522, 1.508, 1.499, 1.4925, 1.487, 1.482, 1.477, 1.471, 1.464, 1.4575, 1.4525, 1.4485, 1.4445, 1.439, 1.434, 1.4305, 1.4275, 1.4250, 1.4215, 1.4175, 1.412, 1.405, 1.398, 1.390, 1.382, 1.373, 1.362, 1.350, 1.337, 1.322, 1.305, 1.288, 1.274]); T, Y = np.meshgrid(th, ys); P = grow(skin_at(T, Y)).reshape(-1, 3)
    n, m = T.shape; q = np.arange(n * m).reshape(n, m); a, b, c, d = q[:-1, :-1], q[:-1, 1:], q[1:, :-1], q[1:, 1:]; F = np.concatenate([np.stack([a, c, b], -1).reshape(-1, 3), np.stack([b, c, d], -1).reshape(-1, 3)]); flat = np.stack([T, Y], -1).reshape(-1, 2)
    # Whatever of the old face lies in the way goes, and so does everything that the new one hides.
    g = s.middle() / SCALE; x, z = g[:, 0] - FACE_X, g[:, 2] - FACE_Z / SCALE; t = np.arctan2(x, z); r = np.hypot(x, z); y = np.clip(g[:, 1], 1.274, 1.572); R = head(t, y); near = (g[:, 1] < 1.60) & (g[:, 1] > 1.26) & (np.abs(t) < 2.0); old = (s.kind == SKIN) & (np.abs(g[:, 0]) < 0.16) & (g[:, 1] > 1.2) & (g[:, 1] < 1.62); fringe = old & (r > R + 0.004) & ((g[:, 1] > 1.530) | (np.abs(x) > 0.050) & (g[:, 1] > 1.43)); s.kind[fringe] = HAIR; old &= ~fringe; hidden = near & (r < R - 0.004) & (s.kind != HAT)
    s.keep(~(old | hidden)); s.add(P, F, flat[F], SKIN, 'Head', 1); print('   ', int((old | hidden).sum()), 'old triangles of the head for', len(F))
    i = np.arange(len(s.P) - len(P), len(s.P)); low = ramp(P[:, 1] / SCALE, 1.395, 1.335); deep = ramp(P[:, 1] / SCALE, 1.335, 1.280); s.W[i] = 0; s.W[i, JOINTS.index('Head')] = 1 - low; s.W[i, JOINTS.index('neck')] = low * (1 - deep); s.W[i, JOINTS.index('Spine')] = low * deep


# --- Things that are made here ----------------------------------------------------------------------------------------

SWATCH = {'brass': 0, 'stem': 1, 'fern': 2, 'sage': 3, 'lavender': 4, 'straw': 5, 'rust': 6, 'cap': 7, 'gill': 8, 'moss': 9, 'wool': 10, 'cream': 11}


class Bouquet:
    """Little plants of a few triangles. The place in a swatch runs across the leaf and from its foot to its tip."""
    def __init__(self, seed): self.r = np.random.default_rng(seed); self.P, self.F, self.U, self.n = [], [], [], 0
    def put(self, colour, P, F, along):
        # A swatch is a column of the picture, dark at the foot and pale at the tip.
        P = np.asarray(P, float); F = np.asarray(F); side = np.arange(len(P)) % 3 / 2; U = np.stack([(SWATCH[colour] + 0.25 + 0.5 * side) / len(SWATCH), np.asarray(along, float) * 0.9 + 0.05], 1); self.P.append(P); self.F.append(F + self.n); self.U.append(U[F]); self.n += len(P)
    def frame(self, d): d = unit(np.asarray(d, float)); a = unit(np.cross(d, [0.31, 0.9, 0.2] if abs(d[1]) < 0.9 else [1, 0, 0.2])); return d, a, np.cross(d, a)
    def stem(self, pts, width, colour='stem'):
        P, F, al = [], [], []
        for i, p in enumerate(pts):
            d, a, b = self.frame(pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]); w = width * (1 - 0.5 * i / (len(pts) - 1))
            for k in range(3): P.append(p + (a * np.cos(k * 2.094) + b * np.sin(k * 2.094)) * w); al.append(i / (len(pts) - 1))
            if i:
                for k in range(3): u, v = 3 * i + k, 3 * i + (k + 1) % 3; F += [(u - 3, v - 3, u), (u, v - 3, v)]
        self.put(colour, P, F, al)
    def leaf(self, at, way, out, length, width, colour, bend=0.25):
        """Four triangles, folded along the middle."""
        d, out = unit(way), np.asarray(out, float); out = unit(out - d * (out @ d)); side = np.cross(d, out); m = at + d * length * 0.5 + out * length * bend * 0.4; tip = at + d * length + out * length * bend * -0.2
        self.put(colour, [at, m + side * width / 2 + out * width * 0.22, m, m - side * width / 2 + out * width * 0.22, tip], [(0, 1, 2), (0, 2, 3), (2, 1, 4), (3, 2, 4)], [0, .5, .45, .5, 1])
    def bud(self, at, way, size, colour, long=1.5):
        d, a, b = self.frame(way); P = [at + (a * np.cos(k * 2.094) + b * np.sin(k * 2.094)) * size * 0.55 for k in range(3)] + [at + d * size * long]; self.put(colour, P, [(0, 2, 1), (0, 1, 3), (1, 2, 3), (2, 0, 3)], [.1, .3, .2, 1])
    def curve(self, at, way, length, droop, n=4): d = unit(np.asarray(way, float)); return [np.asarray(at) + d * length * t + np.array([0, -1.0, 0]) * droop * length * t * t for t in np.linspace(0, 1, n)]
    def fern(self, at, way, out, length, pairs=7):
        c = self.curve(at, way, length, 0.25, 5); self.stem(c[::2], 0.0016, 'fern')
        for i in range(pairs): t = 0.16 + 0.80 * i / (pairs - 1); q = np.array([np.interp(t, np.linspace(0, 1, 5), [p[k] for p in c]) for k in range(3)]); d = unit(c[min(4, int(t * 4) + 1)] - c[int(t * 3.99)]); side = unit(np.cross(d, out)); l = length * 0.30 * np.sin(np.pi * (0.20 + 0.76 * t)); [self.leaf(q, side * k + d * 0.55, out, l, l * 0.34, 'fern', 0.3) for k in (1, -1)]
    def lavender(self, at, way, length, colour='lavender', buds=7):
        c = self.curve(at, way, length, 0.12, 4); self.stem(c[::3] if length < 0.05 else [c[0], c[2], c[3]], 0.0013)
        for i in range(buds): t = 0.52 + 0.48 * i / (buds - 1); q = c[0] + (c[3] - c[0]) * t; d = unit(np.asarray(way, float)); a = i * 2.4; _, u, v = self.frame(d); self.bud(q, d + (u * np.cos(a) + v * np.sin(a)) * (0.9 - 0.6 * (i == buds - 1)), 0.0105 * (1.1 - 0.35 * i / buds), colour)
    def umbel(self, at, way, length, colour='straw', n=7):
        c = self.curve(at, way, length, 0.05, 3); self.stem([c[0], c[2]], 0.0014, 'stem'); d, a, b = self.frame(np.asarray(way, float))
        for i in range(n): k = i * 2.4; r = 0.016 * np.sqrt((i + 0.4) / n); e = c[2] + (a * np.cos(k) + b * np.sin(k)) * r + d * (0.012 - 18 * r * r); self.bud(e - d * 0.006, d + (a * np.cos(k) + b * np.sin(k)) * 0.5, 0.0115, colour, 0.9)
    def daisy(self, at, face, size, petals='cream', heart='rust', n=8):
        d, a, b = self.frame(face); P = [at + d * size * 0.10]; al = [0.1]
        for i in range(n): k = i * 2 * np.pi / n; w = np.pi / n * 0.82; e = lambda q, r, h: at + (a * np.cos(q) + b * np.sin(q)) * size * r + d * size * h; P += [e(k - w, 0.62, 0.16), e(k, 1.0, 0.02 + 0.10 * self.r.random()), e(k + w, 0.62, 0.16)]; al += [.6, 1, .6]
        self.put(petals, P, [t for i in range(n) for t in ((0, 1 + 3 * i, 2 + 3 * i), (0, 2 + 3 * i, 3 + 3 * i))], al); self.bud(at - d * size * 0.02, d, size * 0.62, heart, 0.6)
    def mushroom(self, at, way, height, cap):
        d, a, b = self.frame(way); N = 9; ring = lambda h, r: [at + d * h + (a * np.cos(k * 2 * np.pi / N) + b * np.sin(k * 2 * np.pi / N)) * r for k in range(N)]; band = lambda i: [t for k in range(N) for t in ((i * N + k, i * N + (k + 1) % N, (i + 1) * N + k), ((i + 1) * N + k, i * N + (k + 1) % N, (i + 1) * N + (k + 1) % N))]
        self.put('gill', ring(0, cap * 0.26) + ring(height * 0.86, cap * 0.18) + ring(height * 0.90, cap * 0.98), band(0) + band(1), [.2] * N + [.7] * N + [.35] * N)
        self.put('cap', ring(height * 0.90, cap * 0.98) + ring(height * 0.90 + cap * 0.30, cap * 0.86) + ring(height * 0.90 + cap * 0.56, cap * 0.48) + [at + d * (height * 0.90 + cap * 0.66)], band(0) + band(1) + [(2 * N + k, 2 * N + (k + 1) % N, 3 * N) for k in range(N)], [.15] * N + [.45] * N + [.8] * N + [1])
    def moss(self, at, out, size):
        for i in range(9): d, a, b = self.frame(out); k = i * 2.4; r = size * np.sqrt(i / 9); self.leaf(at + (a * np.cos(k) + b * np.sin(k)) * r * 0.7, d * 0.8 + (a * np.cos(k) + b * np.sin(k)) * 1.1 + self.r.normal(0, .25, 3), d, size * 0.8, size * 0.55, 'moss', 0.5)
    def onto(self, s, bone, kind=PLANT): s.add(np.concatenate(self.P), np.concatenate(self.F), np.concatenate(self.U), kind, bone, 2); return self.n


def spectacles(s):
    """Round, of brass, and low on the nose, where she looks over them."""
    b = Bouquet(1); N = 20; r, wire = 0.0178, 0.00115; eye = {}
    for side in (1, -1):
        cx, cy = FACE_X + side * 0.0285, 1.4672; q = np.linspace(0, 2 * np.pi, N, endpoint=False); lean = 0.10  # The frame stands off the cheeks, its lower edge nearer to them.
        z = lambda x, y: 0.0905 + FACE_Z / SCALE - 0.10 * abs(x - FACE_X) + (y - cy) * lean; c = np.array([[cx + r * np.cos(a), cy + r * np.sin(a), 0] for a in q]); c[:, 2] = [z(*p[:2]) for p in c]; under = [skin_at(np.arctan2(p[0] - FACE_X, p[2] - FACE_Z / SCALE), p[1])[2] for p in c]; c[:, 2] += max(0, max(np.array(under) - c[:, 2]) + 0.0022); out = np.array([[np.cos(a), np.sin(a), 0] for a in q]); fore = np.array([0, 0, 1.0]); K = 5
        P = np.concatenate([c + (out * np.cos(k * 2 * np.pi / K) + fore * np.sin(k * 2 * np.pi / K)) * wire for k in range(K)]); F = [t for k in range(K) for i in range(N) for t in ((k * N + i, k * N + (i + 1) % N, (k + 1) % K * N + i), ((k + 1) % K * N + i, k * N + (i + 1) % N, (k + 1) % K * N + (i + 1) % N))]; b.put('brass', P, [f[::-1] for f in F], [.6] * len(P)); eye[side] = c
        a = c[np.argmax(side * c[:, 0])] + [side * 0.001, 0.004, 0]; ear = skin_at(np.radians(side * 88), 1.487) + [side * 0.004, 0, 0]; mid = skin_at(np.radians(side * 58), 1.482) + [side * 0.007, 0, 0.004]; b.stem([a, mid, ear], 0.0013, 'brass')
    nose = skin_at(0.0, 1.4695); top = [eye[-1][2] , nose + [-0.005, 0.0035, 0.0012], nose + [0.005, 0.0035, 0.0012], eye[1][7]]; b.stem(top, 0.0014, 'brass'); b.P = [grow(p) for p in b.P]; b.onto(s, 'Head', BRASS)


def on(tree, at, way): h = tree.ray_cast(Vector(at), Vector(way)); return None if h[0] is None else (np.array(h[0]), np.array(h[1]))


def posy(s):
    """Dried flowers, ferns and mushrooms in the band of the hat, most of them on her left, where the tip of the hat does not hang."""
    hat = s.kind == HAT; tree = s.tree(hat); g = s.middle()[hat]; mid = np.array([np.median(g[:, 0]), 0, np.median(g[:, 2])]); b = Bouquet(5); up = np.array([0, 1.0, 0]); r = b.r
    def spot(deg, y):
        a = np.radians(deg); o = np.array([np.sin(a), 0, np.cos(a)]); h = on(tree, mid + up * y + o * 0.5, -o); return h[0], unit(o + up * 0.15), o
    band = 1.700; far = {}
    for deg, what in [(-62, 'fern'), (-40, 'lav'), (-30, 'umb'), (-20, 'lav'), (-9, 'daisy'), (2, 'sage'), (10, 'lav'), (18, 'umb'), (27, 'cap'), (37, 'cap2'), (46, 'fern'), (57, 'umbr'), (66, 'sage'), (76, 'fern'), (88, 'lav'), (99, 'daisy'), (112, 'umb'), (126, 'fern'), (-78, 'umb'), (-94, 'lav')]:
        y = band + 0.004 * r.normal(); at, out, o = spot(deg, y); side = np.cross(up, o); lean = up * 1.0 + o * (0.42 + 0.14 * r.random()) + side * r.normal(0, 0.16); at = at - o * 0.002
        if what == 'fern': b.fern(at, lean, o, 0.125 + 0.03 * r.random())
        elif what == 'lav': [b.lavender(at + side * 0.006 * k, lean + side * 0.22 * k + r.normal(0, .06, 3), 0.105 + 0.03 * r.random()) for k in (-1, 0.6)]
        elif what == 'umb': [b.umbel(at + side * 0.008 * k, lean + side * 0.25 * k, 0.085 + 0.03 * r.random()) for k in (-1, 1)]
        elif what == 'umbr': [b.umbel(at + side * 0.008 * k, lean + side * 0.25 * k, 0.075 + 0.03 * r.random(), 'rust', 6) for k in (-1, 1)]
        elif what == 'daisy': b.daisy(at + o * 0.012 + up * 0.012, o + up * 0.35, 0.022); b.daisy(at + o * 0.010 + side * 0.026 - up * 0.002, o + up * 0.2 + side * 0.4, 0.018)
        elif what == 'sage': [b.leaf(at + side * 0.004 * k, lean + side * 0.45 * k, o, 0.062, 0.021, 'sage') for k in (-1.4, -0.4, 0.5, 1.5)]
        elif what == 'cap': b.mushroom(at + o * 0.014 - up * 0.012, up + o * 0.25, 0.058, 0.0215)
        elif what == 'cap2': b.mushroom(at + o * 0.016 - up * 0.014, up + o * 0.35 + side * 0.15, 0.040, 0.0165)
    for deg in (-70, -50, -14, 22, 33, 52, 82, 105): at, out, o = spot(deg, band - 0.010); b.moss(at, o + up * 0.6, 0.026)
    return b.onto(s, 'Head')


def pockets(s):
    """What was only painted on the apron also stands out of its pockets."""
    front = s.tree(s.kind == LEATHER); b = Bouquet(9); r = b.r; up = np.array([0, 1.0, 0]); fore = np.array([0, 0, 1.0])
    for x, y, what, n in ((0.165, 0.862, 'lav', 4), (0.095, 0.856, 'fern', 3), (0.062, 0.742, 'lavender', 4), (0.160, 0.745, 'umb', 4), (-0.072, 0.822, 'sage', 5)):
        for k in range(n):
            q = x + (k - (n - 1) / 2) * 0.017; h = on(front, (q, y, 0.6), (0, 0, -1.0))
            if h is None: continue
            at = h[0] + fore * 0.002; way = up + fore * (0.24 + 0.12 * r.random()) + np.array([(k - (n - 1) / 2) * 0.13 + r.normal(0, .05), 0, 0])
            if what == 'lav': b.lavender(at, way, 0.085, 'rust', 6)
            elif what == 'lavender': b.lavender(at, way, 0.095 + 0.02 * r.random(), 'lavender', 7)
            elif what == 'fern': b.fern(at, way, fore, 0.095, 6)
            elif what == 'umb': b.umbel(at, way, 0.050 + 0.045 * r.random(), 'straw', 6)
            else: b.leaf(at, way, fore, 0.085, 0.026, 'sage')
    return b.onto(s, 'Hips')


def bundle(s):
    """The herbs at the belt were a besom. Heads and leaves at their lower end make them a bundle that hangs to dry."""
    m = s.kind == BUNDLE; g = s.P[np.unique(s.F[m])]; low, high = g[:, 1].min(), g[:, 1].max(); b = Bouquet(21); r = b.r
    for i in range(16):
        t = r.random() * 0.62; y = low + (high - low) * t; ring = g[np.abs(g[:, 1] - y) < 0.05]; c = ring.mean(0); a = i * 2.4; o = np.array([np.cos(a), 0, np.sin(a)]); w = np.ptp(ring[:, 0]) * 0.42; at = np.array([c[0], y, c[2]]) + o * w; way = np.array([0, -1.0, 0]) + o * 0.38 + r.normal(0, .08, 3)
        [lambda: b.lavender(at, way, 0.085, 'lavender', 6), lambda: b.umbel(at, way, 0.07, 'straw', 6), lambda: b.leaf(at, way, o, 0.075, 0.022, 'sage'), lambda: b.lavender(at, way, 0.08, 'rust', 6)][i % 4]()
    first = len(s.F); b.onto(s, 'Hips'); s.posy = np.arange(first, len(s.F)); return b.n


def stockings(s):
    """The boots ended in the air under the skirt. Legs in the green of the dress join them to the hips. The skirt is laid over them by `drape`. The cloth is also kept off the legs where they really are."""
    N = 9; total = 0
    for side in ('Left', 'Right'):
        hip, knee, foot = (s.joints[side + j][0] for j in ('UpLeg', 'Leg', 'Foot')); g = s.middle(); boot = s.P[np.unique(s.F[(s.kind == LEATHER) & (g[:, 1] < 0.27) & (g[:, 0] * hip[0] > 0) & (np.abs(g[:, 0]) > 0.09)])]; top = boot[boot[:, 1] > boot[:, 1].max() - 0.05]; c = top.mean(0); c[1] = boot[:, 1].max() - 0.035; down, up = c - knee, hip - knee; rear = np.array([0, 0, -1.0])
        # Middle, thickness, and how much the thigh and not the shin moves it. The thigh is thin and lies far back: nobody sees it, and it must not come through the apron.
        line = [(c, 0.046, 0), (knee + down * 0.70, 0.055, 0), (knee + down * 0.38, 0.056, 0), (knee + down * 0.12 + rear * 0.006, 0.050, 0.12), (knee + rear * 0.022, 0.044, 0.5), (knee + up * 0.13 + rear * 0.038, 0.038, 0.88), (knee + up * 0.5 + rear * 0.050, 0.034, 1), (knee + up * 0.85 + rear * 0.040, 0.034, 1)]; P, F = [], []; R = len(line)
        for i, (p, r, _) in enumerate(line):
            d = unit(line[min(i + 1, R - 1)][0] - line[max(i - 1, 0)][0]); x = unit(np.cross([0, 0, 1.0], d)); z = np.cross(d, x); P += [p + (x * np.cos(k * 2 * np.pi / N) - z * np.sin(k * 2 * np.pi / N)) * r for k in range(N)]
            if i: F += [t for k in range(N) for t in (((i - 1) * N + k, (i - 1) * N + (k + 1) % N, i * N + k), (i * N + k, (i - 1) * N + (k + 1) % N, i * N + (k + 1) % N))]
        first = len(s.P); U = np.stack([(SWATCH['wool'] + 0.25 + 0.25 * (np.tile(np.arange(N), R) % 3)) / len(SWATCH), np.repeat(np.linspace(0.1, 0.9, R), N)], 1); F = np.array(F); s.add(P, F, U[F], DRESS, side + 'Leg', 2); w = np.repeat([q[2] for q in line], N); s.W[first:, JOINTS.index(side + 'Leg')] = 1 - w; s.W[first:, JOINTS.index(side + 'UpLeg')] = w; total += len(F)
    return total


# --- Arms that hang ---------------------------------------------------------------------------------------------------

def neighbours(F, n):
    E = np.unique(np.sort(np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]), 1), axis=0); count = np.bincount(E.ravel(), minlength=n)
    def mean(X): out = np.zeros_like(X); np.add.at(out, E[:, 0], X[E[:, 1]]); np.add.at(out, E[:, 1], X[E[:, 0]]); return out / np.maximum(count, 1)[:, None]
    return mean


def frames(P, F):
    """A frame that turns with the surface: its normal, and the way to one neighbour."""
    a, b, c = P[F[:, 0]], P[F[:, 1]], P[F[:, 2]]; n = np.zeros_like(P); f = np.cross(b - a, c - a); [np.add.at(n, F[:, i], f) for i in range(3)]; n = unit(n); other = np.zeros(len(P), int); other[F[:, 0]] = F[:, 1]; other[F[:, 1]] = F[:, 2]; other[F[:, 2]] = F[:, 0]
    t = P[other] - P; t = unit(t - n * (t * n).sum(1, keepdims=True)); return np.stack([t, np.cross(n, t), n], 2)


def hang(s, down=(0.36, -0.93, -0.03), fore=(0.42, -0.86, 0.28), out=0.020, sink=0.016, upper=0.236, lower=0.232, hand=1.06):
    """
    Lets the arms down to where the others have theirs at rest, and gives them the length that belongs to her height.
    Skin and sleeves turn with their bones. The shawl does not turn: what lies on the arm goes with it, and what hangs below stays hanging.
    """
    P0 = s.P.copy(); new = dict(s.joints); T = {}
    for side, k in (('Left', 1), ('Right', -1)):
        flip = np.array([k, 1, 1.0]); a, e, h = (s.joints[side + j][0] for j in ('Arm', 'ForeArm', 'Hand')); a2 = a + np.array([k * out, -sink, 0]); e2 = a2 + unit(np.array(down)) * flip * upper; h2 = e2 + unit(np.array(fore)) * flip * lower
        for j, o, o2, d, d2, stretch in (('Arm', a, a2, e - a, e2 - a2, upper / np.linalg.norm(e - a)), ('ForeArm', e, e2, h - e, h2 - e2, lower / np.linalg.norm(h - e)), ('Hand', h, h2, s.joints[side + 'Hand'][1][:, 1], unit(np.array([0.30, -0.89, 0.34])) * flip, hand)):
            R = between(d, d2); u = unit(d); S = np.eye(3) + (stretch - 1) * np.outer(u, u) if j != 'Hand' else np.eye(3) * hand; M = np.eye(4); M[:3, :3] = R @ S; M[:3, 3] = o2 - M[:3, :3] @ o; T[side + j] = M; new[side + j] = (o2, R @ s.joints[side + j][1])
        M = np.eye(4); M[:2, 3] = k * out * 0.5, -sink * 0.5; T[side + 'Shoulder'] = M
    B = np.array([T.get(j, np.eye(4)) for j in JOINTS]); H = np.c_[P0, np.ones(len(P0))]; skinned = np.einsum('nk,kab,nb->na', s.W, B, H)[:, :3]
    # Linear skinning flattens the shoulder. The relief of the surface at rest is laid over the smoothed new one.
    mean = neighbours(s.F, len(P0)); arm = s.W[:, [JOINTS.index(a + b) for a in ('Left', 'Right') for b in ('Arm', 'ForeArm', 'Shoulder')]].sum(1); a, b = P0.copy(), skinned.copy()
    for _ in range(12): a, b = a * 0.5 + mean(a) * 0.5, b * 0.5 + mean(b) * 0.5
    local = np.einsum('nba,nb->na', frames(a, s.F), P0 - a); eased = b + np.einsum('nab,nb->na', frames(b, s.F), local); near = np.minimum(s.W[:, JOINTS.index('LeftHand')] + s.W[:, JOINTS.index('RightHand')], 1)[:, None]; k = (ramp(arm, 0.02, 0.3) * (1 - near[:, 0]))[:, None]; s.P = skinned * (1 - k) + eased * k
    # The shawl.
    cloth = np.zeros(len(P0), bool); cloth[np.unique(s.F[s.kind == SHAWL])] = True
    for side, k in (('Left', 1), ('Right', -1)):
        a, e, h = (s.joints[side + j][0] for j in ('Arm', 'ForeArm', 'Hand')); a2, e2 = new[side + 'Arm'][0], new[side + 'ForeArm'][0]; m = cloth & (P0[:, 0] * k > a[0] * k - 0.10); p = P0[m]; t = (p[:, 0] - a[0]) / (e[0] - a[0]); line = a + t[:, None] * (e - a); o = p - line; deep = np.clip(-o[:, 1] - 0.045, 0, None)
        to = a2 + np.clip(t, 0, None)[:, None] * (e2 - a2); to[t < 0] = (line + (a2 - a))[t < 0]; R = T[side + 'Arm'][:3, :3]; turned = o @ between(e - a, e2 - a2).T; turned = o + (turned - o) * (ramp(t, -0.35, 0.55) * np.exp(-(deep / 0.05) ** 2))[:, None]
        q = to + turned; w = ramp(t, -0.55, 0.10)[:, None]; s.P[m] = P0[m] * (1 - w) + q * w
        own = 0.8 * ramp(t, -0.10, 0.50) * np.exp(-(deep / 0.10) ** 2); limb = [JOINTS.index(side + j) for j in ('Arm', 'ForeArm', 'Hand')]; W = s.W[m]; W[:, limb] = 0; short = W.sum(1) < 0.05; W[short, JOINTS.index('Spine')] = 1; W *= ((1 - own) / W.sum(1))[:, None]; W[:, limb[0]] = own; s.W[m] = W
    s.joints = new; s.before = P0; s.cloth = cloth; return cloth


def settle(s, cloth, gap=0.006, rounds=14):
    """Smooths the shawl where the arms have folded it, and lays it on what it covers."""
    mean = neighbours(s.F, len(s.P)); under = s.tree(np.isin(s.kind, (DRESS, SKIN, LEATHER))); E = np.unique(np.sort(np.concatenate([s.F[:, [0, 1]], s.F[:, [1, 2]], s.F[:, [2, 0]]]), 1), axis=0); long = np.linalg.norm(s.before[E[:, 0]] - s.before[E[:, 1]], axis=1); moved = np.linalg.norm(s.P - s.before, axis=1) > 0.004; free = np.zeros(len(s.P), bool); free[np.unique(s.F[s.kind == SHAWL])] = True
    edge = np.unique(s.F[s.kind != SHAWL]); shared = np.isin(np.arange(len(s.P)), edge); free &= moved & ~shared
    for i in range(rounds):
        if i < 8: q = mean(s.P); s.P[free] = s.P[free] * 0.6 + q[free] * 0.4
        for _ in range(6):  # Threads keep the length that they were made with.
            d = s.P[E[:, 1]] - s.P[E[:, 0]]; l = np.linalg.norm(d, axis=1); c = np.clip((l - long * 1.06) / np.maximum(l, 1e-9), 0, None) + np.clip((l - long * 0.7) / np.maximum(l, 1e-9), None, 0); mv = d * (c * 0.25)[:, None]; add = np.zeros_like(s.P); np.add.at(add, E[:, 0], mv); np.add.at(add, E[:, 1], -mv); s.P[free] += add[free]
        for v in np.flatnonzero(free):
            p, n, _, dist = under.find_nearest(Vector(s.P[v]))
            if p is None or dist > 0.12: continue
            o = s.P[v] - np.array(p); high = o @ np.array(n)
            if high < gap and dist < 0.06: s.P[v] += np.array(n) * (gap - high) * 0.8


def trim(s):
    """What the shawl covers would come through it when she moves, so it goes. The lid that closed the skirt below goes too: it came out over the hem, and there are shins now."""
    n = unit(np.cross(s.P[s.F[:, 1]] - s.P[s.F[:, 0]], s.P[s.F[:, 2]] - s.P[s.F[:, 0]])); g = s.middle(); shawl = s.tree(s.kind == SHAWL); under = np.isin(s.kind, (DRESS, LEATHER)) & (g[:, 1] > 1.0) & (s.made != 2); gone = np.zeros(len(s.F), bool)
    # Points of the dress that stand out of the shawl by a little go back behind it.
    out = np.zeros_like(s.P); [np.add.at(out, s.F[under][:, i], n[under]) for i in range(3)]; out = unit(out)
    for v in np.unique(s.F[under]):
        q, m, _, d = shawl.find_nearest(Vector(s.P[v]), 0.02)
        if q is not None and 1e-5 < d and np.array(m) @ out[v] > 0.4 and (s.P[v] - np.array(q)) @ np.array(m) > 0.5 * d: s.P[v] = np.array(q) - np.array(m) * 0.006
    g = s.middle()
    for i in np.flatnonzero(under):
        a = unit(np.cross(n[i], [0.1, 0.2, 0.97] if abs(n[i][2]) < 0.8 else [1, 0.1, 0])); b = np.cross(n[i], a); pts = [g[i]] + [g[i] * 0.2 + p * 0.8 for p in s.P[s.F[i]]]; ways = [n[i]] + [unit(n[i] + w * 0.8) for w in (a, -a, b, -b)]
        gone[i] = all(shawl.ray_cast(Vector(p), Vector(n[i]), 0.07)[0] is not None for p in pts) and all(shawl.ray_cast(Vector(g[i]), Vector(w), 0.10)[0] is not None for w in ways)
    body = s.kind == DRESS; hem = body & (s.made == 0) & (g[:, 1] < 0.42) & (n[:, 1] < -0.5); gone |= hem; s.keep(~gone); print('   ', int((gone & under).sum()), 'triangles under the shawl and', int(hem.sum()), 'of the lid are gone')
    # The same for what lies behind the apron: its own lining, and the skirt.
    n = unit(np.cross(s.P[s.F[:, 1]] - s.P[s.F[:, 0]], s.P[s.F[:, 2]] - s.P[s.F[:, 0]])); g = s.middle(); up = np.array([0, 1.0, 0]); flat = lambda p: unit(p * [1, 0, 1]); face_out = (n * flat(g)).sum(1); front = (g[:, 2] > 0.02) & (g[:, 1] < 1.04) & (g[:, 1] > 0.25) & (s.made == 0) & np.isin(s.kind, (LEATHER, DRESS, PLANT)); skin_ = front & (s.kind != DRESS) & (face_out > 0.25); apron = s.tree(skin_)
    hit = lambda p, w, far: apron.ray_cast(Vector(p + unit(w) * 0.0025), Vector(unit(w)), far)[0] is not None; gone = np.zeros(len(s.F), bool)
    for i in np.flatnonzero(front):
        pts = [g[i]] + [g[i] * 0.15 + p * 0.85 for p in s.P[s.F[i]]]; o = flat(g[i]); gone[i] = face_out[i] < 0.1 and hit(pts[0], o, 0.06) or all(hit(p, o, 0.06) for p in pts) and (hit(g[i], o + up * 0.9, 0.12) and hit(g[i], o - up * 0.6, 0.12) and (s.kind[i] != DRESS or all(hit(p, o - up * 1.5, 0.22) for p in pts)))
    for v in np.unique(s.F[front & (s.kind == DRESS) & ~gone]):
        if hit(s.P[v], flat(s.P[v]), 0.025): s.P[v] -= flat(s.P[v]) * 0.014
    s.keep(~gone); print('   ', int(gone.sum()), 'behind the apron')


def darn(s, yaw=0, enclosed=0.0, step=0.008, wide=(-0.30, 0.30), tall=(1.045, 1.36), reach=0.030, sunk=0.0025):
    """
    The generator left holes in the back of the shawl, whose rims run into its lining. While the arms were level they were
    slits; when these came down they opened to the width of a hand. Each gets a piece of knitting of its own, which lies
    in the hole as the cloth round it does, goes on for a finger's breadth under its edge, and moves with it. It is looked for
    from behind, `yaw` degrees to one side, and `enclosed` is how much of its edge must be shawl.
    """
    k = np.radians(yaw); turn = np.array([[np.cos(k), 0, np.sin(k)], [0, 1, 0], [-np.sin(k), 0, np.cos(k)]]); P0, F0, W0 = s.P @ turn.T, s.F.copy(), s.W.copy()  # From here on, behind is where she is looked at from.
    n = unit(np.cross(P0[F0[:, 1]] - P0[F0[:, 0]], P0[F0[:, 2]] - P0[F0[:, 0]])); tree = BVHTree.FromPolygons(P0.tolist(), F0.tolist()); xs, ys = np.arange(wide[0], wide[1], step), np.arange(tall[0], tall[1], step); shape = (len(ys), len(xs)); good = np.zeros(shape, bool); deep = np.full(shape, np.nan); hit = np.full(shape, -1)
    for i, y in enumerate(ys):
        for k, x in enumerate(xs):
            h = tree.ray_cast(Vector((x, y, -1.0)), Vector((0, 0, 1.0)))
            if h[0] is not None: hit[i, k] = h[2]; deep[i, k] = h[0][2]; good[i, k] = s.kind[h[2]] == SHAWL and n[h[2]][2] < -0.02
    def grown(m, r):
        out = m.copy(); R = int(np.ceil(r / step))
        for a in range(-R, R + 1):
            for b in range(-R, R + 1):
                if a * a + b * b <= (r / step) ** 2: q = np.zeros_like(m); q[max(a, 0):shape[0] + min(a, 0), max(b, 0):shape[1] + min(b, 0)] = m[max(-a, 0):shape[0] + min(-a, 0), max(-b, 0):shape[1] + min(-b, 0)]; out |= q
        return out
    pad = int(reach / step) + 1; whole = np.pad(good, pad); shape = whole.shape; whole = ~grown(~grown(whole, reach), reach); shape = good.shape; hole = whole[pad:-pad, pad:-pad] & ~good & (hit >= 0)
    # Pieces of the hole that hang together. A single point is the slope of a fold and no hole.
    lab = np.where(hole, np.arange(hole.size).reshape(shape), -1)
    while True:
        new = lab.copy()
        for ax in (0, 1):
            for d in (1, -1): q = np.roll(lab, d, ax); q[(0 if d == 1 else -1, slice(None)) if ax == 0 else (slice(None), 0 if d == 1 else -1)] = -1; new = np.where(hole, np.maximum(new, q), -1)
        if (new == lab).all(): break
        lab = new
    if not hasattr(s, 'darned'): s.darned = []
    rate = np.sqrt(np.median((lambda e, f: np.abs(e[:, 0] * f[:, 1] - e[:, 1] * f[:, 0]) / 2)(*(s.U[(s.kind == SHAWL) & (s.made == 0)][:, i] - s.U[(s.kind == SHAWL) & (s.made == 0)][:, 0] for i in (1, 2))) / s.areas()[(s.kind == SHAWL) & (s.made == 0)]))
    for one in np.unique(lab[lab >= 0]):
        m = lab == one
        edge = grown(m, step) & ~m
        if m.sum() * step * step < 1.2e-4 or good[edge].mean() < enclosed: continue
        cells = grown(m, step * 1.5) & (m | good); at = np.argwhere(cells); of = np.full(shape, -1); of[cells] = np.arange(len(at)); inner = m[cells]; z = deep[cells].copy(); size = len(at)
        # The ring lies on the shawl, and the middle is a film that is spanned between: a share of the ring's points for each of its own.
        L = np.zeros((size, size))
        for a, (i, k) in enumerate(at):
            if not inner[a]: L[a, a] = 1; continue
            near = [of[p, q] for p, q in ((i + 1, k), (i - 1, k), (i, k + 1), (i, k - 1)) if 0 <= p < shape[0] and 0 <= q < shape[1] and of[p, q] >= 0]; L[a, a] = len(near); L[a, near] = -1
        share = np.linalg.pinv(L)[:, ~inner] if not inner.all() else np.zeros((size, 0)); span = share @ z[~inner]; refs = F0[hit[cells][~inner]]; ray = np.stack([xs[at[~inner][:, 1]], ys[at[~inner][:, 0]], z[~inner]], 1); bary = np.array([np.linalg.lstsq(np.vstack([P0[f].T, np.ones(3)]), np.r_[p, 1], rcond=None)[0] for f, p in zip(refs, ray)])
        Q = np.stack([xs[at[:, 1]], ys[at[:, 0]], np.where(inner, np.minimum(span, z - 0.004), z + sunk)], 1); faces = []
        for i, k in np.argwhere(cells[:-1, :-1] | cells[1:, 1:] | cells[:-1, 1:] | cells[1:, :-1]):
            a, b, c, d = of[i, k], of[i, k + 1], of[i + 1, k], of[i + 1, k + 1]
            faces += [t for t in (((a, c, b), (b, c, d)) if min(a, d) < 0 or min(b, c) >= 0 else ((a, c, d), (a, d, b))) if min(t) >= 0]
        faces = np.array(faces); used = np.unique(faces); to = np.full(size, -1); to[used] = np.arange(len(used)); c = Q[used].mean(0); u, v, w = np.linalg.svd(Q[used] - c)[2]; w = w if w[2] < 0 else -w; u = unit(np.cross([0, 1.0, 0], w)); v = np.cross(w, u); U = np.stack([(Q - c) @ u, (Q - c) @ v], 1) * rate + [0.5, 0.5 + len(s.darned)]
        first = len(s.P); piece = s.piece; s.add(Q[used] @ turn, to[faces], U[faces], SHAWL, 'Spine', 4); s.piece = np.concatenate([piece, np.full(len(faces), 'shawl')]); from_ = np.einsum('ar,rk->ark', share[used], bary); s.W[first:] = np.einsum('ark,rkj->aj', from_, W0[refs]); s.darned.append((first, refs, from_)); print(f'    a hole of {m.sum() * step * step * 1e4:.0f} cm2 darned at {(c @ turn).round(2)}, {len(faces)} triangles')


def follow(s, v, J, W, count):
    """What was darned takes the weights that the shawl round it has now, after cloth has been given bones of its own."""
    whole = np.zeros((len(v), count)); [np.add.at(whole, (np.arange(len(v)), J[:, c]), W[:, c]) for c in range(4)]; one = np.zeros(len(s.P), int); one[v] = np.arange(len(v))
    for first, refs, share in s.darned: m = (v >= first) & (v < first + len(share)); whole[m] = np.einsum('ark,rkj->aj', share[v[m] - first], whole[one[refs]])
    return four(whole)


def four(W): J = np.argsort(-W, axis=1, kind='stable')[:, :4]; W = np.take_along_axis(W, J, 1); return J.astype('u2'), (W / W.sum(1, keepdims=True)).astype('f4')


def drape(P, J, W, joints, skirt, most=0.66, behind=0.45):
    """
    Lets the skirt lie on the legs, more in front than behind. Chains alone bend too little for a knee that comes up to the height of
    the hips. So the cloth over a thigh goes along with it by a share, and what hangs below the knee goes with the shin.
    """
    names = [j['name'] for j in joints]; at = {j['name']: np.array(j['p']) for j in joints}; whole = np.zeros((len(P), len(names))); [np.add.at(whole, (np.arange(len(P)), J[:, c]), W[:, c]) for c in range(4)]
    hip, knee = (np.array([at['Left' + j], at['Right' + j]]).mean(0) for j in ('UpLeg', 'Leg')); front = np.cos(np.arctan2(P[:, 0] - hip[0], P[:, 2] - hip[2])); share = skirt * (most * ramp(front, -0.05, 0.65) + behind * ramp(-front, 0.05, 0.75)) * ramp(P[:, 1], hip[1] + 0.02, (hip[1] + knee[1]) / 2 + 0.03); left = ramp(P[:, 0] - hip[0], -0.17, 0.17); shin = ramp(P[:, 1], knee[1] + 0.06, knee[1] - 0.10)
    whole *= (1 - share)[:, None]
    for side, k in (('Left', left), ('Right', 1 - left)): whole[:, names.index(side + 'UpLeg')] += share * k * (1 - shin); whole[:, names.index(side + 'Leg')] += share * k * shin
    return four(whole)
