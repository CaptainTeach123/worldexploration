"""
What is measured on the body of the Veteran: where his joints lie, where his launcher is cut from his arm and the grapnel from
the launcher, which skin belongs to which bone, and the few things that the generated model lacks: a bore in the barrel, a
knuckle in the elbow, a crank on the drum. Used by veteran.py. Places are written in the numbers of the source file (x to his
left, y backwards, z up), as they were read off there. place() takes them to the space of the FBX file: metres, +Y up, facing
+Z, left is +X.
"""
import heapq, json, math
from pathlib import Path
import numpy as np

TALL = 1.84; SCALE = TALL / 1.9013; ORIGIN = np.array([-0.015, 0.0, -0.9508])
V = lambda *a: np.array(a, float)
unit = lambda v: v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)
ramp = lambda x, a, b: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))


def turned(p): p = np.asarray(p, float); return np.stack([p[..., 0], p[..., 2], -p[..., 1]], -1)
def place(p): return turned(np.asarray(p, float) - ORIGIN) * SCALE
def back(P): P = np.asarray(P, float) / SCALE; return np.stack([P[..., 0], -P[..., 2], P[..., 1]], -1) + ORIGIN


def to_segment(P, a, b): v = b - a; t = np.clip((P - a) @ v / max(v @ v, 1e-12), 0, 1); return np.linalg.norm(P - a - t[:, None] * v, axis=1)


# --- The launcher -----------------------------------------------------------------------------------------------------

BORE, ALONG = V(0.4427, -0.0518, 0.1793), unit(V(0.3704, -0.5072, -0.7782))   # A point in the middle of the barrel, and the way in which it shoots.
MUZZLE = BORE + ALONG * 0.0885                                               # The end of its rim.
SLEEVE, DOWN = V(0.2807, 0.0574, 0.4585), unit(V(0.2148, 0.0272, -0.9763))     # The iron cup on the stump, and the way in which it hangs.
ELBOW = SLEEVE + DOWN * 0.071
AHEAD = unit(V(0, -1, 0) - ALONG * (ALONG @ V(0, -1, 0)))                       # The code takes this for the way in which the drum looks.
AXLE = unit(V(0.895, 0.255, 0.367) - ALONG * (ALONG @ V(0.895, 0.255, 0.367)))  # The axle of the drum, outwards.
HUB = V(0.4465, 0.0395, 0.3305)                                               # The middle of its outer cheek.


def from_axis(v, o, d): s = (v - o) @ d; return s, np.linalg.norm(v - o - s[:, None] * d, axis=1)


def is_launcher(v):
    """All that lies below the brass ring in the elbow. The cut leans, as the ring does."""
    out = unit(V(1, 0, 0) - DOWN * DOWN[0]); fore = unit(V(0, -1, 0) - DOWN * (DOWN @ V(0, -1, 0))); lean = fore * math.cos(math.radians(60)) + out * math.sin(math.radians(60)); s, _ = from_axis(v, SLEEVE, DOWN); return (s > 0.0705 - 0.30 * ((v - SLEEVE) @ lean)) & (v[:, 0] > 0.236) & (v[:, 2] > -0.10) & (to_segment(v, ELBOW, MUZZLE + ALONG * 0.24) < 0.17) & ~((v[:, 2] < 0.10) & (v[:, 0] < 0.40))


def is_grapnel(v): s, r = from_axis(v, BORE, ALONG); return is_launcher(v) & ((s > 0.0895) | (s > 0.0725) & (r < 0.0262))


# --- What is made here --------------------------------------------------------------------------------------------------

SWATCHES = ['bore', 'iron', 'steel', 'timber', 'leather', 'knuckle']; STRIP = 0.036  # A strip along the upper edge of the picture is kept for them.


class Made:
    """Bars and rings of a few triangles, in the numbers of the source, with their places in the strip."""
    def __init__(self): self.P, self.F, self.U, self.n = [], [], [], 0

    def bar(self, colour, line, thick, sides, dark=(0.1, 0.9), inward=False, caps=(True, True)):
        L = np.asarray(line, float); T = np.broadcast_to(np.asarray(thick, float), (len(L),)); P = []; side = V(0.31, 0.2, 0.93); k = np.arange(sides + 1) * 2 * math.pi / sides
        for i in range(len(L)):
            way = unit(L[min(i + 1, len(L) - 1)] - L[max(i - 1, 0)]); way = way if np.linalg.norm(way) > 0.5 else unit(L[-1] - L[0]); side = unit(side - way * (side @ way)); other = np.cross(way, side); P.append(L[i] + (np.cos(k)[:, None] * side + np.sin(k)[:, None] * other) * T[i])
        w = sides + 1; F = [t for i in range(len(L) - 1) for j in range(sides) for t in ((i * w + j, i * w + j + 1, (i + 1) * w + j), (i * w + j + 1, (i + 1) * w + j + 1, (i + 1) * w + j))]; along = np.linspace(*dark, len(L)).repeat(w); round_ = np.tile(np.arange(w) / sides, len(L)); P = np.concatenate(P)
        for end, on in ((0, caps[0]), (len(L) - 1, caps[1])):
            if not on: continue
            m = len(P); P = np.concatenate([P, L[end][None]]); along = np.append(along, along[end * w]); round_ = np.append(round_, 0.5); F += [(end * w + j + 1, end * w + j, m) if end == 0 else (end * w + j, end * w + j + 1, m) for j in range(sides)]
        F = np.array(F); F = F[:, ::-1] if inward else F; u = (SWATCHES.index(colour) + 0.08 + 0.84 * round_) / len(SWATCHES); self.P.append(P); self.F.append(F + self.n); self.U.append(np.stack([u, 1 - STRIP * (0.12 + 0.76 * along)], 1)[F]); self.n += len(P); return self

    def ball(self, colour, mid, way, size, sides=14, rings=8): b = np.linspace(0.12, math.pi - 0.12, rings); return self.bar(colour, [mid - way * math.cos(a) * size for a in b], [math.sin(a) * size for a in b], sides)
    def all(self): return np.concatenate(self.P), np.concatenate(self.F), np.concatenate(self.U)


def barrel_inside():
    """Where the shaft came out there was no barrel but a hole. Now one can look down it as far as the light does."""
    ring = [(0.0722, 0.0275), (0.0700, 0.0238), (0.050, 0.0232), (0.010, 0.0232), (-0.030, 0.0232)]; return Made().bar('bore', [BORE + ALONG * s for s, _ in ring], [r for _, r in ring], 14, (0.05, 1.0), True, (False, True))


def knuckle(): return Made().ball('knuckle', ELBOW + DOWN * 0.004, DOWN, 0.060)


CRANK = 0.056  # From the axle to the grip. The grip stands off so far that a hilt in the same fist goes by the rim of the drum.
MIDDLE = HUB + AXLE * 0.036                                                   # Where the bone of the crank lies: on its axle, before the drum.
def crank():
    a, o = HUB, AXLE; r = CRANK; m = Made().bar('iron', [a - o * 0.010, a + o * 0.016, a + o * 0.022], [0.0165, 0.0155, 0.010], 10); y = ALONG
    m.bar('iron', [a + o * 0.012 - y * 0.016, a + o * 0.015, a + o * 0.019 + y * r * 0.55, a + o * 0.019 + y * (r + 0.010)], [0.0072, 0.0092, 0.0070, 0.0082], 7); g = a + y * r
    return m.bar('iron', [g + o * 0.014, g + o * 0.122, g + o * 0.126], [0.0050, 0.0050, 0.0072], 7).bar('timber', [g + o * v for v in (0.0580, 0.0620, 0.0880, 0.1130, 0.1175)], [0.0085, 0.0125, 0.0150, 0.0125, 0.0085], 10)


def shank():
    """The part of the shaft that is in the barrel. It is seen when the grapnel flies, with the ring for the chain at its end."""
    ring = [BORE + ALONG * (-0.018 + 0.0135 * math.cos(a)) + AXLE * 0.0135 * math.sin(a) for a in np.linspace(0, 2 * math.pi, 11)]; return Made().bar('steel', [BORE + ALONG * s for s in (-0.008, -0.004, 0.030, 0.0735)], [0.014, 0.0190, 0.0205, 0.0212], 14).bar('steel', ring, 0.0036, 6, caps=(False, False))


# --- What the skin is made of ----------------------------------------------------------------------------------------------

def stuff(v, tone, metal):
    """Skin, hair, wool and leather of each point, by its colour and its place. `tone` is the colour in the picture, `metal` what the generator said."""
    x, y, z = v.T; lum = tone.mean(1); r, g, b = tone.T; red = r / np.maximum(b, 0.01); head = (z > 0.665) & (np.abs(x + 0.014) < 0.115); hand = (x < -0.435) & (z < 0.105)
    skin = (head & (lum > 0.30) & (red > 1.16) & (y < 0.03) | hand & (lum > 0.24) & (red > 1.10)).astype(float); shirt = head & (z < 0.755) & (np.abs(x + 0.014) > np.interp(z, [0.66, 0.70, 0.755], [0.030, 0.052, 0.076])) & (y > -0.100) & (r - b > 0.06) & (lum > 0.32) & (z < 0.745); skin[shirt] = 0; skin[head & (z < 0.742) & (np.abs(x + 0.014) < 0.055) & (y < -0.085)] = 0
    hair = (head & ~shirt & (lum > 0.17) & (skin == 0) & ((z > 0.76) | (metal < 0.3) & (lum > 0.22))).astype(float); m = x + 0.014; iron = is_launcher(v)
    # Stains on the wool have the colour of leather. So leather and iron are only looked for where there are any.
    plate = (np.abs(m) < 0.185) & (y < -0.075) & (z > 0.215) & (z < 0.665); harness = (x > 0.085) & (z > 0.355); belt = (z > 0.135) & (z < 0.262) | (z > -0.01) & (z < 0.262) & ((x > 0.055) & (y < 0.10) | (x < -0.06) & (y < -0.03)); boots = z < -0.475; there = (plate | harness | belt | boots | iron) & ~head & ~hand; navy = (r < b * 1.03) & (lum < 0.24) & (metal < 0.35) & ~boots
    leather = (there & ~navy & (red > 1.10) & (metal < 0.30) | boots).astype(float); wool = (~head & ~hand & ~there | there & navy).astype(float); wool[iron] = 0; return dict(Skin=skin, Hair=hair, Leather=leather, Wool=wool)


def keep(v):
    """1 where every triangle counts: the face, then the hand and the launcher, then buckles and edges."""
    x, y, z = v.T; m = x + 0.014; face = ((z > 0.70) & (z < 0.895) & (np.abs(m) < 0.080) & (y < -0.035)); front = (y < -0.09); belt = (z > 0.02) & (z < 0.255) & ((np.abs(m) < 0.05) & front & (z > 0.13) | (x < -0.155) & (y < -0.02) & (z > 0.07) | (x > 0.17) & (np.abs(y) < 0.09))
    return np.clip(np.maximum.reduce([1.0 * face, 0.45 * (z > 0.66) * (np.abs(m) < 0.12), 0.80 * ((x < -0.435) & (z < 0.10)), 0.40 * belt, 0.30 * ((z > 0.42) & (x > 0.10)), 0.95 * ((x > 0.055) & (x < 0.135) & (y < -0.165) & (z > 0.02) & (z < 0.17)), 0.16 * ((z < 0.02) & (z > -0.48) & (np.abs(m) > 0.17)), 0.22 * (front & (z > 0.24)), 0.10 * (z < -0.76)]), 0, 1)


def keep_launcher(v): s, r = from_axis(v, BORE, ALONG); return np.clip(0.15 + 0.45 * ((s < 0.09) & (s > -0.07) & (r > 0.041)), 0, 1)


# --- Joints --------------------------------------------------------------------------------------------------------------

def joints():
    """On his left the bone of the forearm lies in the barrel and not in an arm: it starts in the knuckle and goes the way of the shot."""
    mid = {'Hips': (-0.015, 0.0, 0.156), 'Spine02': (-0.015, 0.002, 0.282), 'Spine01': (-0.015, 0.006, 0.407), 'Spine': (-0.014, 0.010, 0.532), 'neck': (-0.013, 0.012, 0.622), 'Head': (-0.013, -0.005, 0.706)}
    mid.update(LeftArm=(0.205, 0.060, 0.585), LeftForeArm=ELBOW, LeftHand=ELBOW + ALONG * 0.300, Leftpalm=ELBOW + ALONG * 0.38, RightArm=(-0.235, 0.060, 0.585), RightForeArm=(-0.373, 0.053, 0.305), RightHand=(-0.482, -0.052, 0.100), Rightpalm=(-0.527, -0.098, 0.000))
    for s, side in (('Left', 1), ('Right', -1)): a = mid[s + 'Arm']; mid[s + 'Shoulder'] = (-0.015 + side * 0.045, a[1] - 0.010, a[2] + 0.005)
    mid.update(LeftUpLeg=(0.095, 0.0, 0.047), LeftLeg=(0.127, 0.018, -0.392), LeftFoot=(0.168, 0.082, -0.805), LeftToeBase=(0.205, -0.068, -0.905), RightUpLeg=(-0.128, 0.0, 0.047), RightLeg=(-0.163, 0.018, -0.392), RightFoot=(-0.197, 0.082, -0.805), RightToeBase=(-0.237, -0.068, -0.905)); return mid


CHILD = {'Hips': 'Spine02', 'Spine02': 'Spine01', 'Spine01': 'Spine', 'Spine': 'neck', 'neck': 'Head', **{s + a: s + b for s in ('Left', 'Right') for a, b in (('Shoulder', 'Arm'), ('Arm', 'ForeArm'), ('ForeArm', 'Hand'), ('Hand', 'palm'), ('UpLeg', 'Leg'), ('Leg', 'Foot'), ('Foot', 'ToeBase'))}}


def turn(q): x, y, z, w = q; return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def quaternion(R):
    """x, y, z, w, from the row that is safest."""
    t = np.array([R[0, 0], R[1, 1], R[2, 2], np.trace(R)]); i = int(t.argmax()); q = np.zeros(4)
    if i == 3: q[:] = (R[2, 1] - R[1, 2], R[0, 2] - R[2, 0], R[1, 0] - R[0, 1], 1 + t[3])
    else: j, k = (i + 1) % 3, (i + 2) % 3; q[i] = 1 + R[i, i] - R[j, j] - R[k, k]; q[j] = R[j, i] + R[i, j]; q[k] = R[k, i] + R[i, k]; q[3] = R[k, j] - R[j, k]
    return [float(v) for v in q / np.linalg.norm(q)]


def arc(a, b): a, b = unit(a), unit(b); v = np.cross(a, b); c = a @ b; K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); return np.eye(3) + K + K @ K / (1 + c)


def skeleton(rigs):
    """The axes of every joint, taken from the hunter and turned with the bone: the recorded motion holds turns, and means the same by them for everybody."""
    J = json.loads(Path(rigs).read_text())['hunter']['joints'][:22]; name = [j[0] for j in J]; at = joints(); out, last = [], {}
    for n, up, x, y, z, a, b, c, w in J:
        R = turn((a, -b, -c, w)); axis = R[:, 1]; p = place(at[n])
        if n in CHILD: last[n] = arc(axis, place(at[CHILD[n]]) - p)
        else: last[n] = last[n.replace('ToeBase', 'Foot')] if n.endswith('ToeBase') else np.eye(3)
        if n.endswith('ToeBase'): f = last[n] @ axis; last[n] = arc(axis, np.array([f[0], 0, f[2]]))
        out.append({'name': n, 'parent': name[up] if up >= 0 else None, 'p': [float(v) for v in p], 'q': quaternion(last[n] @ R)})
    # The fingers that he has not. They hold no skin, but the first 28 bones of all people are the same.
    h = out[name.index('LeftHand')]; R = turn(h['q'])
    for n, up, far in (('HandFingers', 'Hand', 0.09), ('HandTips', 'HandFingers', 0.135), ('HandThumb', 'Hand', 0.04)): out.append({'name': 'Left' + n, 'parent': 'Left' + up, 'p': [float(v) for v in np.array(h['p']) + R[:, 1] * far], 'q': list(h['q'])})
    return out


FRAME = np.stack([-turned(AXLE), turned(ALONG), turned(AHEAD)], 1); FRAME[:, 0] = np.cross(FRAME[:, 1], FRAME[:, 2])
def iron():
    """Bones that only he has: the crank turns about its X axis, and the socket lies in the muzzle with +Y the way of the shot. Both have the axes that the code gives to the launcher."""
    q = quaternion(FRAME); return [{'name': n, 'parent': 'LeftForeArm', 'p': [float(v) for v in place(p)], 'q': q} for n, p in (('LeftForeArmCrank', MIDDLE), ('LeftForeArmMuzzle', MUZZLE))]


# --- Skin ---------------------------------------------------------------------------------------------------------------------

def edges(F): return np.unique(np.sort(np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]), axis=1), axis=0)


def along(P, F, seeds):
    """Distance over the surface."""
    E = edges(F); near = [[] for _ in P]
    for (a, b), l in zip(E.tolist(), np.linalg.norm(P[E[:, 0]] - P[E[:, 1]], axis=1).tolist()): near[a].append((b, l)); near[b].append((a, l))
    far = np.full(len(P), 9.0); far[seeds] = 0; q = [(0.0, int(i)) for i in seeds]
    while q:
        l, i = heapq.heappop(q)
        if l > far[i]: continue
        for k, e in near[i]:
            if l + e < far[k]: far[k] = l + e; heapq.heappush(q, (l + e, k))
    return far


def warm(P, F, bones, may, firm):
    """
    Weights as warmth, as for the demons: every point is held at the nearest bone that may hold it, the firmer the nearer it
    lies, and warmth spreads over the skin. `bones` lists (column, from, to).
    """
    n = len(P); L = np.zeros((n, n)); area = np.zeros(n); a = np.linalg.norm(np.cross(P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]]), axis=1) / 2
    for i in range(3):
        o, p, q = F[:, i], F[:, i - 2], F[:, i - 1]; u, w = P[p] - P[o], P[q] - P[o]; c = np.clip((u * w).sum(1) / np.maximum(2 * a, 1e-12), 0.02, 20) / 2; np.add.at(L, (p, q), c); np.add.at(L, (q, p), c); np.add.at(area, F[:, i], a / 3)
    L = np.diag(L.sum(1)) - L; D = np.stack([np.where(may[j], to_segment(P, a, b), 9) for j, a, b in bones], 1); near = D.min(1); H = firm * np.maximum(area, 1e-9) / np.maximum(near, 0.004) ** 2; hold = (D <= near[:, None] * 1.0001 + 1e-6).astype(float); hold /= hold.sum(1, keepdims=True); w = np.linalg.solve(L + np.diag(H), H[:, None] * hold)
    W = np.zeros((n, max(j for j, _, _ in bones) + 1))
    for k, (j, _, _) in enumerate(bones): W[:, j] += w[:, k]
    W = np.clip(W, 0, 1); W[W < 0.01] = 0; return W / W.sum(1, keepdims=True)


def charts(P, F, loose, most=0.42):
    """
    Which triangles lie together on the picture. Pieces grow together where the surface is flat, the smoothest seams first, and
    no triangle leans further from its piece than the picture could bear. `loose` triangles may lean more: a face in one piece has
    no seam across the nose.
    """
    big = np.cross(P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]]) / 2; area = np.maximum(np.linalg.norm(big, axis=1), 1e-12); seen = {}; near = [dict() for _ in F]
    for i, f in enumerate(F.tolist()):
        for a, b in ((f[0], f[1]), (f[1], f[2]), (f[2], f[0])):
            e = (min(a, b), max(a, b)); j = seen.setdefault(e, i)
            if j != i: l = float(np.linalg.norm(P[a] - P[b])); near[i][j] = near[i].get(j, 0) + l; near[j][i] = near[j].get(i, 0) + l
    soft = big.copy()
    for _ in range(2): soft = soft + 0.5 * np.array([np.sum([big[k] for k in q], axis=0) if q else np.zeros(3) for q in near]); big, soft = soft, soft
    N = unit(soft); S = N * area[:, None]; A = area.copy(); edge = np.array([sum(np.linalg.norm(P[f[k]] - P[f[k - 1]]) for k in range(3)) for f in F.tolist()]); all_ = [[i] for i in range(len(F))]; age = [0] * len(F); alive = [True] * len(F); least = np.where(loose, -0.05, most)
    def cost(i, j): a = A[i] + A[j]; return 1 - np.linalg.norm(S[i] + S[j]) / a + 0.012 * (edge[i] + edge[j] - 2 * near[i][j]) ** 2 / a / 12.57 + 0.004 * a / 0.01
    heap = [(cost(i, j), i, j, 0, 0) for i in range(len(F)) for j in near[i] if j > i]; heapq.heapify(heap)
    while heap:
        c, i, j, x, y = heapq.heappop(heap)
        if not (alive[i] and alive[j]) or age[i] != x or age[j] != y: continue
        if len(all_[i]) < len(all_[j]): i, j = j, i
        way = unit(S[i] + S[j]); both = all_[i] + all_[j]
        if (N[both] @ way < least[both]).any(): continue
        edge[i] += edge[j] - 2 * near[i][j]; S[i] += S[j]; A[i] += A[j]; all_[i] = both; alive[j] = False; age[i] += 1
        for k, l in near[j].items():
            del near[k][j]
            if k != i: near[i][k] = near[i].get(k, 0) + l; near[k][i] = near[i][k]
        near[j] = {}
        for k in near[i]: heapq.heappush(heap, (cost(i, k), i, k, age[i], age[k]))
    own = np.zeros(len(F), int)
    for n, i in enumerate(k for k in range(len(F)) if alive[k]): own[all_[i]] = n
    return own


def even(W, E, some, times):
    count = np.maximum(np.bincount(E.ravel(), minlength=len(W)), 1)[:, None]; some = np.asarray(some, float)[:, None] * 0.5
    for _ in range(times): a = np.zeros_like(W); np.add.at(a, E[:, 0], W[E[:, 1]]); np.add.at(a, E[:, 1], W[E[:, 0]]); W = W * (1 - some) + some * a / count
    return W


def islands(n, E):
    """The least number of all that hangs together."""
    mark = np.arange(n)
    while True:
        q = mark.copy(); np.minimum.at(q, E[:, 0], mark[E[:, 1]]); np.minimum.at(q, E[:, 1], mark[E[:, 0]]); q = q[q]
        if (q == mark).all(): return mark
        mark = q


def cut(P, F, kind, lab):
    """
    Tells coat, legs and right arm apart, and cuts the coat from the thighs. The generator had fused its lining with them at the
    hips, and a knee that came up would have drawn the coat along. Nobody sees the cut, for it lies under the coat.
    """
    n = len(P); v = back(P); x, y, z = v.T; body = kind == 0; E = edges(F[body[F].all(1)]); X = P; at = joints(); low = z < -0.170; mark = islands(n, E[low[E].all(1)]); arm = (x < -0.43) & (z > -0.13); leg = body & low & np.isin(mark, np.unique(mark[body & (z < -0.55)])); sheet = body & low & ~leg & ~arm
    near = body[F].all(1); reach = SCALE * (np.linalg.norm(np.subtract(at['RightHand'], at['RightForeArm'])) + np.linalg.norm(np.subtract(at['RightForeArm'], at['RightArm']))); right = body & (along(X, F[near], np.flatnonzero(body & (x < -0.47) & (z < 0.06))) < reach * 1.02) & (x < -0.20) | body & (z > -0.13) & (z < 0.36) & (x < np.interp(z, [0.05, 0.10, 0.26, 0.36], [-0.345, -0.330, -0.285, -0.262])); to_leg, to_sheet = (along(X, F[near], np.flatnonzero(k & (z > -0.24))) for k in (leg, sheet)); apron = (x > -0.118) & (x < 0.068) & (y < -0.115) & (z > -0.17)
    coat = sheet | body & (z < 0.165) & ~leg & ~right & (to_sheet < to_leg) & ~apron; legs = leg | body & ~coat & ~right & (z < 0.0) & (z > -0.2); both = coat[F].any(1) & legs[F].any(1) & (v[F][:, :, 2].max(1) < 0.03); F = F.copy(); own = np.unique(F[both][legs[F[both]]]); copy = np.full(n, -1); copy[own] = n + np.arange(len(own)); f = F[both]; F[both] = np.where(copy[f] >= 0, copy[f], f)
    # Under the coat a thigh may be thinner than it was made. That gives the knee room before the cloth has to give way.
    far = np.degrees(np.abs(np.arctan2(x + 0.015, -y))); out = unit(v * [1, 1, 0] - [-0.015, 0, 0]); hip = np.where(x > -0.015, 0.105, -0.137); side = unit(np.stack([x - hip, y, 0 * x], 1)); thin = legs * ramp(far, 25, 42) * ramp(z, -0.42, -0.20) * np.clip((side * out).sum(1), 0, 1); P = P - place(ORIGIN + side) * thin[:, None] * 0.036
    P = np.concatenate([P, P[own] + unit(P[own] * [1, 0, 1]) * 2e-4]); lab = {k: np.concatenate([a, a[own]]) for k, a in lab.items()}; more = lambda a, fill: np.concatenate([a, np.full(len(own), fill)]); lab.update(Coat=more(coat, True), Leg=more(leg, False), Right=more(right, False)); print('    coat', int(coat.sum()), 'cut from the thighs at', len(own), 'points'); return P, F, np.concatenate([kind, kind[own]]), lab


def loops(F):
    """The open edges, one ring of points after the other, in the way in which their faces go round."""
    half = np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]); there = set(map(tuple, half.tolist())); nxt = {}
    for a, b in half.tolist():
        if (b, a) not in there: nxt.setdefault(a, []).append(b)
    out = []
    while nxt:
        a = min(nxt); ring = [a]
        while ring[-1] in nxt:
            b = nxt[ring[-1]].pop()
            if not nxt[ring[-1]]: del nxt[ring[-1]]
            if b in ring: i = ring.index(b); out.append(ring[i:]); ring = ring[:i + 1]
            else: ring.append(b)
    return [q for q in out if len(q) > 2]


def sheet_over(P, ring):
    """The smallest sheet of triangles over a ring of points."""
    n = len(ring); Q = P[ring]; best = np.zeros((n, n)); via = np.zeros((n, n), int); area = lambda a, b, c: np.linalg.norm(np.cross(Q[b] - Q[a], Q[c] - Q[a])) / 2 + 0.02 * np.linalg.norm(Q[c] - Q[a]) ** 2
    for d in range(2, n):
        for i in range(n - d): j = i + d; costs = [best[i, k] + best[k, j] + area(i, k, j) for k in range(i + 1, j)]; via[i, j] = i + 1 + int(np.argmin(costs)); best[i, j] = min(costs)
    out, todo = [], [(0, n - 1)]
    while todo:
        i, j = todo.pop()
        if j - i < 2: continue
        k = via[i, j]; out.append((ring[j], ring[k], ring[i])); todo += [(i, k), (k, j)]
    return out


def mend(P, F, U, kind, lab, below=1.03):
    """
    The cut leaves a hole in the thigh and one in the lining. The coat stands open, so whoever runs past would see into both. Each
    is closed with a sheet of its own, and painted with the cloth beside it.
    """
    coat = lab['Coat'] > 0.5; add, paint = [], []; big = np.abs(np.cross(U[:, 1] - U[:, 0], U[:, 2] - U[:, 0])); at = {}
    for i, f in enumerate(F.tolist()):
        for a in f: at.setdefault(a, []).append(i)
    for ring in loops(F):
        if (kind[ring] != 0).any() or P[ring, 1].max() > below: continue
        side = coat[ring]; pieces = [ring]
        if side.any() and not side.all():  # Leg and lining hang together at the ends of the cut, and there one goes over into the other.
            k = next(i for i in range(len(ring)) if side[i] != side[i - 1]); q = ring[k:] + ring[:k]; t = coat[q]; runs, start = [], 0
            for i in range(1, len(q) + 1):
                if i == len(q) or t[i] != t[start]: runs.append(q[start:i]); start = i
            if len(runs) == 2: a, b = runs; pieces = [a + [b[0]], b + [a[0]]]
        for q in pieces:
            if len(q) < 3: continue
            own = coat[q].mean() > 0.5; beside = [i for v in q for i in at[v] if (coat[F[i]].mean() > 0.5) == own] or [i for v in q for i in at[v]]; f = max(beside, key=lambda i: big[i]); new = sheet_over(P, q); add += new; paint += [U[f]] * len(new)
        print('    a hole of', len(ring), 'points closed at', P[ring].mean(0).round(2))
    if add: F, U = np.concatenate([F, np.array(add, F.dtype)]), np.concatenate([U, np.array(paint)])
    left = [q for q in loops(F) if (kind[q] == 0).all() and P[q, 1].max() <= below]
    if left: raise SystemExit(f'{len(left)} holes are left below the belt, the first of them at {P[left[0]].mean(0).round(2)}.')
    return F, U


def finer(P, F, U, kind, lab, most=0.06, bent=0.032):
    """
    Long triangles of the coat are halved until none is longer than `most`. Cloth and lining lie a finger apart, and where the one
    bends at points that the other has not, the lining came out through the pleats like a slit. Round his elbow and under his arm they are shorter still.
    """
    at = joints(); elbow, pit = place(at['RightForeArm']), place((-0.215, 0.030, 0.42))
    for _ in range(4):
        coat = (lab['Coat'] > 0.5) & (kind == 0); near = (kind == 0) & ((np.linalg.norm(P - elbow, axis=1) < 0.12) | (np.linalg.norm((P - pit) * [1, 0.6, 1], axis=1) < 0.10)); E = edges(F); long = np.linalg.norm(P[E[:, 0]] - P[E[:, 1]], axis=1); E = E[coat[E].all(1) & (long > most) | near[E].all(1) & (long > bent)]
        if not len(E): break
        mid = {tuple(e): len(P) + i for i, e in enumerate(E.tolist())}; P = np.concatenate([P, P[E].mean(1)]); kind = np.concatenate([kind, kind[E[:, 0]]]); lab = {k: np.concatenate([a, a[E].mean(1) if a.dtype.kind == 'f' else a[E].all(1)]) for k, a in lab.items()}; nf, nu = [], []
        for f, u in zip(F.tolist(), U):
            m = [mid.get((min(f[i], f[(i + 1) % 3]), max(f[i], f[(i + 1) % 3]))) for i in range(3)]; c = [(u[i] + u[(i + 1) % 3]) / 2 for i in range(3)]; n = sum(x is not None for x in m)
            if n == 0: nf.append(f); nu.append(u); continue
            if n == 3: nf += [(f[0], m[0], m[2]), (m[0], f[1], m[1]), (m[2], m[1], f[2]), (m[0], m[1], m[2])]; nu += [(u[0], c[0], c[2]), (c[0], u[1], c[1]), (c[2], c[1], u[2]), (c[0], c[1], c[2])]; continue
            k = next(i for i in range(3) if m[i] is not None and (n == 1 or m[(i + 1) % 3] is not None)); a, b, d = f[k], f[(k + 1) % 3], f[(k + 2) % 3]; ua, ub, ud = u[k], u[(k + 1) % 3], u[(k + 2) % 3]; x, ux = m[k], c[k]
            if n == 1: nf += [(a, x, d), (x, b, d)]; nu += [(ua, ux, ud), (ux, ub, ud)]
            else: y, uy = m[(k + 1) % 3], c[(k + 1) % 3]; nf += [(x, b, y), (a, x, y), (a, y, d)]; nu += [(ux, ub, uy), (ua, ux, uy), (ua, uy, ud)]
        F, U = np.array(nf, F.dtype), np.array(nu)
    return P, F, U, kind, lab


def lining(P, F, coat):
    """Tells the inner side of the coat from the outer one: by the way in which its faces look, evened out over the sheet."""
    f = F[coat[F].all(1)]; mid = P[f].mean(1); n = np.cross(P[f[:, 1]] - P[f[:, 0]], P[f[:, 2]] - P[f[:, 0]]); out = unit(mid * [1, 0, 1]); a = np.zeros(len(P))
    for i in range(3): np.add.at(a, f[:, i], (n * out).sum(1))
    E = edges(f); count = np.maximum(np.bincount(E.ravel(), minlength=len(P)), 1); big = np.zeros(len(P))
    for i in range(3): np.add.at(big, f[:, i], np.linalg.norm(n, axis=1))
    a /= np.maximum(big, 1e-12)
    for _ in range(4): b = np.zeros(len(P)); np.add.at(b, E[:, 0], a[E[:, 1]]); np.add.at(b, E[:, 1], a[E[:, 0]]); a = 0.6 * a + 0.4 * b / count
    return coat & (a < -0.05)


def over(P, F, coat, inner, far=0.05):
    """For each point of the lining the triangle of cloth over it: the point, the triangle, its shares and the way out of it."""
    f = F[coat[F].all(1) & ~inner[F].any(1)]; A, B, C = (P[f[:, k]] for k in range(3)); mid = (A + B + C) / 3
    for i in np.flatnonzero(inner):
        near = np.flatnonzero(np.linalg.norm(mid - P[i], axis=1) < 0.09)
        if not len(near): continue
        a, b, c = A[near], B[near], C[near]; n = np.cross(b - a, c - a); nn = np.maximum((n * n).sum(1), 1e-14); v = P[i] - a; w = (np.cross(b - a, v) * n).sum(1) / nn; q = (np.cross(v, c - a) * n).sum(1) / nn; share = np.clip(np.stack([1 - q - w, q, w], 1), 0, 1); share /= share.sum(1, keepdims=True); spot = (share[:, :, None] * np.stack([a, b, c], 1)).sum(1); d = np.linalg.norm(spot - P[i], axis=1); k = int(d.argmin())
        if d[k] < far: yield i, f[near[k]], share[k], spot[k], unit(n[k])


def lined(P, F, kind, lab, thick=0.012):
    """The lining keeps a finger's breadth behind the cloth, also where the generator had pressed them on each other."""
    coat = (lab['Coat'] > 0.5) & (kind == 0); Q = P.copy()
    for i, _, _, spot, n in over(P, F, coat, lining(P, F, coat)): Q[i] -= n * max(0.0, thick - (spot - P[i]) @ n) * ramp(-P[i, 1], -0.98, -0.90)
    return Q


def together(P, F, W, coat, inner):
    """The lining follows the cloth that lies over it: the same weights at the same place."""
    new = W.copy()
    for i, f, share, _, _ in over(P, F, coat, inner): new[i] = share @ W[f]
    return new


def skin(P, F, kind, lab, rigs):
    """
    Joints, weights and chains. `kind` says of each point whether it is body (0), launcher (1), crank (2) or knuckle (3), and
    `lab` holds what stuff() and cut() found. Iron, leather and buckles are stiff: every point of a piece has the same weights.
    """
    from cloth import CLOTH, Dresser, fingers
    J = skeleton(rigs); names = [j['name'] for j in J]; i = names.index; at = {n: place(q) for n, q in joints().items()}; n = len(P); v = back(P); x, y, z = v.T; body = kind == 0; use = np.flatnonzero(body); to = np.full(n, -1); to[use] = np.arange(len(use)); Fb = to[F[body[F].all(1)]]; X, (bx, by, bz) = P[use], (x[use], y[use], z[use]); E = edges(Fb); coat, leg, right = (lab[k][use].astype(bool) for k in ('Coat', 'Leg', 'Right'))
    skin_, hair, leather = (lab[k][use] for k in ('Skin', 'Hair', 'Leather')); tabs = (bz > -0.03) & (bz < 0.26) & ((bx > 0.165) & (np.abs(by) < 0.095) & (leather > 0.35) | (bx > 0.050) & (bx < 0.140) & (by < -0.179) & (leather > 0.30) | (bx > 0.045) & (bz > 0.072) & (leather > 0.55) | (bx < -0.150) & (by < -0.030) & (leather > 0.35) & (bz > 0.05)) & ~right; belt = (bz > 0.148) & (bz < 0.245) & ~right; coat &= ~(tabs | belt)
    s_, r_ = from_axis(v[use], SLEEVE, DOWN); half = bx + 0.015; may = {i(k): np.zeros(len(use), bool) for k in names}
    trunk = ~right & ~leg; may[i('Hips')] = trunk & (bz < 0.33); may[i('Spine02')] = trunk & (bz > 0.20) & (bz < 0.50); may[i('Spine01')] = trunk & (bz > 0.30) & (bz < 0.62); may[i('Spine')] = trunk & (bz > 0.42) & (bz < 0.78); may[i('neck')] = trunk & (bz > 0.60) & (bz < 0.74); may[i('Head')] = bz > 0.67
    may[i('RightForeArm')] = right & (bz < 0.42); may[i('RightHand')] = right & (bz < 0.16); may[i('RightArm')] = right | (half < -0.17) & (bz > 0.47); may[i('RightShoulder')] = (half < -0.05) & (bz > 0.46) & (half > -0.26); may[i('LeftArm')] = (half > 0.18) & (bz > 0.36); may[i('LeftShoulder')] = (half > 0.05) & (bz > 0.46) & (half < 0.26)
    for s, side in (('Left', 1), ('Right', -1)): own = half * side > -0.004; may[i(s + 'UpLeg')] = own & (leg | ~coat & (bz < 0.09) & ~right); may[i(s + 'Leg')] = own & leg; may[i(s + 'Foot')] = own & leg & (bz < -0.74); may[i(s + 'ToeBase')] = own & leg & (bz < -0.84) & (by < -0.03)
    ends = {'Head': place((-0.013, -0.01, 0.92)), 'LeftToeBase': at['LeftToeBase'] + [0.01, 0, 0.06], 'RightToeBase': at['RightToeBase'] + [-0.01, 0, 0.06], 'RightHand': at['RightHand'] + (at['Rightpalm'] - at['RightHand']) * 1.7, 'Spine': (at['Spine'] + 2 * at['neck']) / 3}; bones = [(i(k), at[k], ends[k] if k in ends else at[CHILD[k]]) for k in names if k in at and k not in ('LeftForeArm', 'LeftHand')]; W = warm(X, Fb, bones, may, 4.0); W = np.column_stack([W, np.zeros((len(use), len(names) - W.shape[1]))])
    def hold(k, **what):
        """Gives share k of each point to a mixture of bones."""
        nonlocal W; row = np.zeros(len(names)); total = sum(what.values())
        for b, w in what.items(): row[i(b)] = w / total
        k = np.asarray(k, float)[:, None]; W = W * (1 - k) + row * k
    # The breastplate is one piece, and what lies on it goes with it. So is the belt with everything that is hung on it.
    hold(ramp(-by, 0.045, 0.110) * ramp(bz, 0.225, 0.275) * ramp(-bz, -0.70, -0.62) * ramp(-np.abs(half + 0.0), -0.245, -0.165) * ~right, Spine=0.55, Spine01=0.45); hold(np.maximum(belt, tabs) * 1.0, Hips=1)
    hold(ramp(-bz, -0.300, -0.250) * (bz > 0.14) * trunk * ~coat * ramp(by, -0.10, -0.05), Hips=0.8, Spine02=0.2)
    # The harness: a cup of iron on the upper arm, and plates on the shoulder that ride on it.
    plates = (bz > 0.545) & (bx > 0.085) & (hair + skin_ < 0.5); hold(plates * ramp(bx, 0.085, 0.215) * ramp(bz, 0.545, 0.60), LeftShoulder=1); hold(plates * ramp(bx, 0.195, 0.295) * 0.75, LeftArm=1); hold(ramp(s_, -0.112, -0.080) * (r_ < 0.098) * ramp(bx, 0.205, 0.232), LeftArm=1)
    # Hair and beard go with the head, and the collars do not.
    head = np.maximum(skin_, hair); hold(np.where(bz > 0.755, 1.0, ramp(head, 0.35, 0.65)) * ramp(bz, 0.660, 0.690), Head=1); hold((bz > 0.60) * (bz < 0.755) * ramp(head, 0.55, 0.30) * (np.abs(half) < 0.14) * 0.9, Spine=1); W = even(W, E, (bz > 0.63) & (bz < 0.80) & (np.abs(half) < 0.15), 3)
    W[coat] = 0; W[coat, i('Hips')] = 1; full = np.zeros((n, len(names))); full[use] = W; full[~body, i('LeftForeArm')] = 1; part = np.full(n, 'body', dtype='U8'); part[use[coat]] = 'coat'; part[~body] = 'iron'
    q = Dresser('veteran', {'joints': J, 'height': TALL, 'part': part}, P, np.zeros((n, 4), int), np.tile([1.0, 0, 0, 0], (n, 1)), F); first = np.zeros(len(q.P), int); first[q.back] = np.arange(n); q.W = full[first]; fingers(q)
    for s in CLOTH['veteran']: print('   ', s['name'], getattr(q, s['kind'])(s), 'vertices')
    E = q.E; loose = np.array([j['name'].startswith('Coat') for j in q.joints]); q.W = even(q.W, E, q.W[:, loose].sum(1) > 0.05, 3); cloth = q.part == 'coat'; G = q.back[F]; q.W = together(q.P, G, q.W, cloth, lining(q.P, G, cloth)); jw, ww = q.finish(); all_, extra = q.joints, iron(); m = kind == 2; jw[m] = 0; ww[m] = 0; jw[m, 0] = len(all_); ww[m, 0] = 1; return all_ + extra, jw, ww, q.chains, part


def chain(t, pitch=0.054, links=2):
    """Two links, the second turned by a right angle. The next piece starts where this one ends, at y = 2 * pitch."""
    for k in range(links):
        a = np.linspace(0, 2 * math.pi, 15); u = np.array([1.0, 0, 0]) if k == 0 else np.array([0, 0, 1.0]); line = [u * math.cos(b) * 0.0165 + np.array([0, (k + 0.5) * pitch + math.sin(b) * 0.0175 + math.copysign(0.0165, math.sin(b)) * (abs(math.sin(b)) > 1e-6), 0]) for b in a]; t.tube('iron', line, 0.0062, 6, colour=(0.62, 0.60, 0.60), across=np.cross(u, [0, 1, 0]), caps=False)
    return t
