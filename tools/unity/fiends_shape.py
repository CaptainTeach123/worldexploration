"""
What is measured on the bodies of the small demons: where their joints lie, which skin belongs to which bone, how their eyes and
their pictures are mended. Used by fiends.py. Joints are written in the numbers of the source files (x left, y backwards, z up),
as they are read off there, and place() takes them to the space of the FBX file: metres, +Y up, facing +Z, left is +X.
"""
import heapq, json
from pathlib import Path
import numpy as np

unit = lambda v: v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)
ramp = lambda x, a, b: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))


def place(p, d): p = np.asarray(p, float); s = d['scale']; o = d['origin']; return np.stack([(p[..., 0] - o[0]) * s, (p[..., 2] - o[2]) * s, -(p[..., 1] - o[1]) * s], -1)


def to_segment(P, a, b): v = b - a; t = np.clip((P - a) @ v / max(v @ v, 1e-12), 0, 1); return np.linalg.norm(P - a - t[:, None] * v, axis=1)


# --- Skin -----------------------------------------------------------------------------------------------------------------

def laplacian(P, F):
    """Cotangent weights over the surface, and the area of each point."""
    n = len(P); L = np.zeros((n, n)); area = np.zeros(n); a = np.linalg.norm(np.cross(P[F[:, 1]] - P[F[:, 0]], P[F[:, 2]] - P[F[:, 0]]), axis=1) / 2
    for i in range(3):
        o, p, q = F[:, i], F[:, i - 2], F[:, i - 1]; u, v = P[p] - P[o], P[q] - P[o]; c = np.clip((u * v).sum(1) / np.maximum(2 * a, 1e-12), 0.02, 20) / 2; np.add.at(L, (p, q), c); np.add.at(L, (q, p), c); np.add.at(area, F[:, i], a / 3)
    L = np.diag(L.sum(1)) - L; return L, np.maximum(area, 1e-9)


def warm(P, F, bones, may, firm=1.0):
    """
    Weights as warmth: every point is held at the bone that is nearest to it, the firmer the nearer it lies, and warmth spreads over
    the skin. `bones` lists (column, from, to), and `may` says for each bone which points it may hold at all. So an elbow that
    lies against the ribs is not sewn to them.
    """
    n = len(P); D = np.stack([np.where(may.get(j, np.ones(n, bool)), to_segment(P, a, b), 9) for j, a, b in bones], 1); near = D.min(1); L, area = laplacian(P, F); H = firm * area / np.maximum(near, 0.004) ** 2; hold = (D <= near[:, None] * 1.0001 + 1e-6).astype(float); hold /= hold.sum(1, keepdims=True); w = np.linalg.solve(L + np.diag(H), H[:, None] * hold); columns = max(j for j, _, _ in bones) + 1; W = np.zeros((n, columns))
    for k, (j, _, _) in enumerate(bones): W[:, j] += w[:, k]
    W = np.clip(W, 0, 1); W[W < 0.01] = 0; return W / W.sum(1, keepdims=True)


def hull(joints, P, W, ways=20):
    """The outermost points of what each bone carries, in the space of Unity: enough to know how low a body lies."""
    k = np.arange(ways); up = 1 - 2 * (k + .5) / ways; turn = k * 2.399963; way = np.stack([np.sqrt(1 - up * up) * np.cos(turn), up, np.sqrt(1 - up * up) * np.sin(turn)], 1); own = W.argmax(1); out = []
    for j, joint in enumerate(joints):
        q = P[own == j] - joint['p']
        if len(q) < 6: continue
        x, y, z, w = joint['q']; R = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]]); q = q @ R * [-1, 1, 1]
        out += [[j, *(round(float(v), 4) + 0.0 for v in q[i])] for i in sorted(set((way @ q.T).argmax(1).tolist()))]
    return out


# --- Ribling: the hound's skeleton in a smaller, longer body ----------------------------------------------------------------

RIBLING = [('Pelvis', None, (0, .60, .80)), ('Spine', 'Pelvis', (0, .27, .71)), ('Chest', 'Spine', (0, -.08, .64)), ('Neck', 'Chest', (0, -.42, .67)), ('Head', 'Neck', (0, -.635, .69)),
    ('ForeUpperL', 'Chest', (.130, -.36, .63)), ('ForeLowerL', 'ForeUpperL', (.205, -.275, .43)), ('ForePawL', 'ForeLowerL', (.236, -.435, .024)), ('ForeUpperR', 'Chest', (-.120, -.31, .63)), ('ForeLowerR', 'ForeUpperR', (-.165, -.225, .43)), ('ForePawR', 'ForeLowerR', (-.225, -.385, .024)),
    ('Tail1', 'Pelvis', (0, .76, .84)), ('Tail2', 'Tail1', (0, .85, .83)),
    ('HindThighL', 'Pelvis', (.095, .62, .76)), ('HindShinL', 'HindThighL', (.155, .50, .54)), ('HindFootL', 'HindShinL', (.175, .645, .235)), ('HindPawL', 'HindFootL', (.200, .545, .024)), ('HindThighR', 'Pelvis', (-.095, .62, .76)), ('HindShinR', 'HindThighR', (-.140, .655, .53)), ('HindFootR', 'HindShinR', (-.160, .915, .235)), ('HindPawR', 'HindFootR', (-.200, .875, .024)),
    ('Jaw', 'Head', (0, -.672, .628))]
EYES = (np.array([.052, -.756, .707]), np.array([-.120, -.724, .702]))


def eyes(raw, tone, near, far, inner, deep=.021, wide=.031, light=.0050):
    """Two bright balls in a head look like a toy. They sink into dark hollows, and a small cold light is left at the bottom."""
    lum = tone.mean(1); found = []
    for c in (near, far): m = np.linalg.norm(raw - c, axis=1) < 0.03; top = m & (lum > np.quantile(lum[m], 0.93)); found.append(np.median(raw[top], 0))
    print('   eyes', [f.round(3).tolist() for f in found]); v = raw.copy(); mid = (found[0] + found[1]) / 2 + inner; dark = np.zeros(len(raw)); glow = np.zeros(len(raw))
    for c in found: r = np.linalg.norm(raw - c, axis=1); v += (np.exp(-(r / deep) ** 2) * deep)[:, None] * unit(mid - c); dark = np.maximum(dark, np.exp(-(r / wide) ** 4)); glow = np.maximum(glow, np.exp(-(r / light) ** 2))
    return v, {'Dark': dark, 'Glow': glow}


def contrast(c, dark, light, at, steep):
    """Darkens the skin and leaves the bones pale: the shape has to be read from high above, at night."""
    l = c.mean(-1, keepdims=True); k = 1 / (1 + np.exp(-(l - at) * steep)); return c * (dark * (1 - k) + light * k), k


def paint_ribling(m, blur):
    c, bone = contrast(m['colour'], .62, 1.06, .40, 16); tooth = m['pale'][..., :1]; c = c * (1 - tooth) + np.array([.60, .55, .44]) * (.55 + .9 * m['colour'].mean(-1, keepdims=True)) * tooth; ao = blur(m['hollow'][..., :1], 1.2); c = c * (0.42 + 0.58 * ao); l = m['colour'].mean(-1, keepdims=True); grain = blur(l, 1) - blur(l, 8); c = np.clip(c + ((l - blur(l, 6)) * 0.55 + grain * 0.5) * np.array([1.0, .93, .84]) * (1 - .6 * bone) * (0.3 + 0.7 * ao), 0, 1); c *= 1 - m['dark'][..., :1] * 0.93
    smooth = np.clip(0.27 - 0.07 * bone + grain * 1.2, 0.08, 0.45) * (0.55 + 0.45 * ao); return c, np.concatenate([np.zeros_like(ao), ao, np.zeros_like(ao), smooth], 2), np.clip(m['glow'][..., :1] * 1.04 - .04, 0, 1)


def skin_ribling(d, P, F):
    at = {n: place(p, d) for n, _, p in RIBLING}; names = [n for n, _, _ in RIBLING]; i = names.index; s = d['scale']; X, Y, Z = P.T; zone = (P / s); zone = np.stack([zone[:, 0] + d['origin'][0], -zone[:, 2] + d['origin'][1], zone[:, 1] + d['origin'][2]], 1); x, y, z = zone.T
    kids = {'Pelvis': 'Spine', 'Spine': 'Chest', 'Chest': 'Neck', 'Neck': 'Head', 'ForeUpperL': 'ForeLowerL', 'ForeLowerL': 'ForePawL', 'ForeUpperR': 'ForeLowerR', 'ForeLowerR': 'ForePawR', 'Tail1': 'Tail2', 'HindThighL': 'HindShinL', 'HindShinL': 'HindFootL', 'HindFootL': 'HindPawL', 'HindThighR': 'HindShinR', 'HindShinR': 'HindFootR', 'HindFootR': 'HindPawR'}
    ends = {'Head': place((0, -.86, .50), d), 'Tail2': place((0, .95, .81), d), 'ForePawL': place((.25, -.56, .02), d), 'ForePawR': place((-.25, -.50, .02), d), 'HindPawL': place((.205, .42, .02), d), 'HindPawR': place((-.225, .80, .02), d)}; bones = [(i(n), at[n], at[kids[n]] if n in kids else ends[n]) for n in names if n != 'Jaw']
    fore, hind, left = y < .02, y > .20, x > 0; under = z < .60; ribs = (y > -.40) & (y < .40) & (z > .52); trunk = ~ribs | True; may = {}
    for n in names:
        if n.startswith('Fore'): may[i(n)] = fore & (left if n.endswith('L') else ~left) & (np.abs(x) > .05) & (y > -.52 - .3 * (z < .3)) & (z < .72)
        elif n.startswith('Hind'): may[i(n)] = hind & (left if n.endswith('L') else ~left) & (np.abs(x) > .03) & (z < .86) & (y > (.30 if n[4:9] != 'Thigh' else .36) - .2 * (z < .3))
        elif n in ('Pelvis', 'Spine', 'Chest'): may[i(n)] = z > .45
        elif n == 'Tail1': may[i(n)] = (y > .72) & (z > .74)
        elif n == 'Tail2': may[i(n)] = (y > .80) & (z > .74)
        elif n == 'Head': may[i(n)] = y < -.58
        elif n == 'Neck': may[i(n)] = (y < -.30) & (z > .42)
    # A rib is one stiff piece with the back it stands on: legs and neck have no hold on it.
    basket = (z > .74 - .10 * ramp(np.abs(x), .10, .16)) & (y > -.36) & (y < .42)
    for n in names:
        if n[:4] in ('Fore', 'Hind', 'Neck', 'Tail'): may[i(n)] = may[i(n)] & ~basket
    W = warm(P, F, bones, may); W = np.column_stack([W, np.zeros(len(P))])
    # The lower jaw hangs free in the source, so it can open. It is all that lies below the line of the teeth.
    line = .621 + (y + .692) * (.621 - .489) / (.8455 - .692) * -1 * -1; line = .621 - (-.692 - y) * (.132 / .1535); line = line + .010 * np.sin(np.clip((-.692 - y) / .1535, 0, 1) * np.pi) * -1; k = ramp(line - z, -.003, .006) * ramp(-y, .672, .700); j = i('Jaw'); W[:, j] = k * (W[:, i('Head')] + W[:, i('Neck')]); W[:, i('Head')] *= 1 - k; W[:, i('Neck')] *= 1 - k
    joints = [{'name': n, 'parent': p, 'p': [float(v) for v in at[n]], 'q': [0.0, 0.0, 0.0, 1.0]} for n, p, _ in RIBLING]; return joints, W / W.sum(1, keepdims=True), []


def keep_ribling(v):
    """1 where every face counts: the skull with its teeth, then paws and ribs."""
    x, y, z = v.T; return np.clip(1.0 * ramp(-y, .60, .68) + .55 * ramp(-z, -.13, -.09) + .35 * ((z > .74) & (y > -.4) & (y < .42)), 0, 1)


def mend_ribling(raw, tone):
    """Its teeth had the colour of its skin. All that stands between the two lips is a tooth, or lies in the dark behind them."""
    x, y, z = raw.T; high = np.interp(y, [-.8434, -.825, -.775, -.6985], [.499, .530, .586, .6316]); low = np.interp(y, [-.837, -.779, -.7378, -.694], [.491, .530, .561, .6047]); v, extra = eyes(raw, tone, *EYES, np.array([0, .05, -.01])); extra['Pale'] = ramp(z, low - .002, low + .003) * ramp(-z, -high - .002, -high + .003) * ramp(-y, .690, .700) * ramp(y, -.850, -.843); return v, extra


# --- The Murmurs: people, with the skeleton of people --------------------------------------------------------------------------

def person(hips, waist, belly, chest, neck, head, shoulder, elbow, wrist, palm, hip, knee, ankle, ball):
    """Joints on the left side as measured, and mirrored about the middle of the body unless a pair is given."""
    two = lambda p: p if isinstance(p[0], tuple) else (p, (2 * hips[0] - p[0], p[1], p[2])); mid = {'Hips': hips, 'Spine02': waist, 'Spine01': belly, 'Spine': chest, 'neck': neck, 'Head': head}
    for i, s in enumerate(('Left', 'Right')):
        a = two(shoulder)[i]; mid[s + 'Shoulder'] = (hips[0] + (a[0] - hips[0]) * .22, a[1], a[2] + .005)
        for n, p in (('Arm', shoulder), ('ForeArm', elbow), ('Hand', wrist), ('palm', palm), ('UpLeg', hip), ('Leg', knee), ('Foot', ankle), ('ToeBase', ball)): mid[s + n] = two(p)[i]
    return mid


SHROUD = person((.008, .045, .150), (.008, .045, .275), (.008, .042, .400), (.008, .035, .530), (.006, .025, .640), (.005, .005, .735), ((.190, .030, .555), (-.180, .030, .540)), ((.312, .030, .335), (-.300, .030, .318)), ((.452, -.060, .105), (-.448, -.070, .090)), ((.515, -.108, .000), (-.508, -.112, -.020)), ((.095, .040, .050), (-.080, .040, .050)), ((.090, .025, -.430), (-.073, .025, -.430)), ((.082, .042, -.862), (-.066, .042, -.862)), ((.094, -.080, -.930), (-.078, -.080, -.930)))
DROWNED = person((0, .030, .140), (0, .025, .265), (0, .022, .390), (0, .030, .530), (0, .030, .650), (0, .010, .738), (.168, .035, .588), (.272, .042, .300), (.350, -.010, .088), (.405, -.045, -.025), (.085, .030, .040), (.075, .020, -.440), (.066, .030, -.862), (.076, -.080, -.930))
CHILD = {'Hips': 'Spine02', 'Spine02': 'Spine01', 'Spine01': 'Spine', 'Spine': 'neck', 'neck': 'Head', **{s + a: s + b for s in ('Left', 'Right') for a, b in (('Shoulder', 'Arm'), ('Arm', 'ForeArm'), ('ForeArm', 'Hand'), ('Hand', 'palm'), ('UpLeg', 'Leg'), ('Leg', 'Foot'), ('Foot', 'ToeBase'))}}


def turn(q): x, y, z, w = q; return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
def quaternion(R): w = np.sqrt(max(1e-9, 1 + np.trace(R))) / 2; q = np.array([(R[2, 1] - R[1, 2]) / (4 * w), (R[0, 2] - R[2, 0]) / (4 * w), (R[1, 0] - R[0, 1]) / (4 * w), w]) if w > .1 else other(R); return [float(v) for v in q / np.linalg.norm(q)]


def other(R):
    i = int(np.argmax(np.diag(R))); j, k = (i + 1) % 3, (i + 2) % 3; s = 2 * np.sqrt(max(1e-12, 1 + R[i, i] - R[j, j] - R[k, k])); q = np.zeros(4); q[i] = s / 4; q[j] = (R[j, i] + R[i, j]) / s; q[k] = (R[k, i] + R[i, k]) / s; q[3] = (R[k, j] - R[j, k]) / s; return q


def arc(a, b): a, b = unit(a), unit(b); v = np.cross(a, b); c = a @ b; K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); return np.eye(3) + K + K @ K / (1 + c)


def people(d, at):
    """The axes of every joint, taken from the hunter and turned with the bone: the recorded motion holds turns, and means the same by them for everybody."""
    rigs = json.loads((Path(__file__).resolve().parents[2] / 'unity/Assets/LongNight/Art/Characters/rigs.json').read_text()); J = rigs['hunter']['joints'][:22]; name = [j[0] for j in J]; out, last = [], {}
    for n, up, x, y, z, a, b, c, w in J:
        R = turn((a, -b, -c, w)); axis = R[:, 1]; p = place(at[n], d)
        if n in CHILD: last[n] = arc(axis, place(at[CHILD[n]], d) - p)
        else: last[n] = last[n.replace('ToeBase', 'Foot')] if n.endswith('ToeBase') else np.eye(3)
        if n.endswith('ToeBase'): f = last[n] @ axis; last[n] = arc(axis, np.array([f[0], 0, f[2]]))
        out.append({'name': n, 'parent': name[up] if up >= 0 else None, 'p': [float(v) for v in p], 'q': quaternion(last[n] @ R)})
    return out


def along(P, F, seeds):
    """Distance over the surface."""
    E = np.unique(np.sort(np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]), axis=1), axis=0); near = [[] for _ in P]
    for (a, b), l in zip(E.tolist(), np.linalg.norm(P[E[:, 0]] - P[E[:, 1]], axis=1).tolist()): near[a].append((b, l)); near[b].append((a, l))
    far = np.full(len(P), 9.0); far[seeds] = 0; q = [(0.0, int(i)) for i in seeds]
    while q:
        l, i = heapq.heappop(q)
        if l > far[i]: continue
        for k, e in near[i]:
            if l + e < far[k]: far[k] = l + e; heapq.heappush(q, (l + e, k))
    return far


def back(P, d): s, o = d['scale'], d['origin']; return np.stack([P[:, 0] / s + o[0], o[1] - P[:, 2] / s, P[:, 1] / s + o[2]], 1)


def skin_person(d, P, F):
    """Warmth for the body, then the cloth of cloth.py over it. An arm is what is reached from its hand before its shoulder: so its rags are its own, and the robe beside it is not."""
    from cloth import dress
    at = d['joints']; joints = people(d, at); names = [j['name'] for j in joints]; i = names.index; p = {n: place(q, d) for n, q in at.items()}; v = back(P, d); x, y, z = v.T; mid = at['Hips'][0]; may, arm = {}, {}
    for s, side in (('Left', 1), ('Right', -1)):
        hand = np.flatnonzero((to_segment(P, p[s + 'Hand'], p[s + 'palm']) < .05) & ((x - mid) * side > .3)); far = along(P, F, hand); reach = np.linalg.norm(p[s + 'Hand'] - p[s + 'ForeArm']) + np.linalg.norm(p[s + 'ForeArm'] - p[s + 'Arm']); arm[s] = far < reach * d.get('arm', .97); half = (x - mid) * side
        may[i(s + 'Hand')] = may[i(s + 'ForeArm')] = arm[s]; may[i(s + 'Arm')] = arm[s] | (z > .30) & (half > .14); may[i(s + 'Shoulder')] = (z > .42) & (half > .02) & ~(arm[s] & (half > at[s + 'Arm'][0] * side + .03))
        may[i(s + 'UpLeg')] = may[i(s + 'Leg')] = (z < .10) & (half > -.005) & ~arm[s]; may[i(s + 'Foot')] = (z < -.78) & (half > 0); may[i(s + 'ToeBase')] = (z < -.88) & (half > 0) & (y < at[s + 'ToeBase'][1] + .05)
    body = ~(arm['Left'] & (x - mid > .22) | arm['Right'] & (mid - x > .22))
    for n in ('Hips', 'Spine02', 'Spine01', 'Spine'): may[i(n)] = body & (z < .66)
    may[i('neck')] = body & (z > .52); may[i('Head')] = z > .66
    end = {'Head': place((at['Head'][0], at['Head'][1] - .01, .92), d), 'LeftToeBase': p['LeftToeBase'] + [0, 0, .05], 'RightToeBase': p['RightToeBase'] + [0, 0, .05]}; bones = [(i(n), p[n], end.get(n) if n in end else p[CHILD[n]]) for n in names]; bones[i('Spine')] = (i('Spine'), p['Spine'], (p['Spine'] + 2 * p['neck']) / 3)
    for s in ('Left', 'Right'): bones[i(s + 'Hand')] = (i(s + 'Hand'), p[s + 'Hand'], p[s + 'Hand'] + (p[s + 'palm'] - p[s + 'Hand']) * 1.8)
    # Under the robe a leg is what the way up from the foot reaches straight. The robe is reached only round its hem.
    leg = np.zeros(len(P), bool)
    for s in ('Left', 'Right'): far = along(P, F, np.flatnonzero((to_segment(P, p[s + 'Foot'], p[s + 'ToeBase']) < .06) & may[i(s + 'Foot')] & (z < -.80))); near = np.minimum(to_segment(P, p[s + 'UpLeg'], p[s + 'Leg']) / d['thick'][0], to_segment(P, p[s + 'Leg'], p[s + 'Foot']) / d['thick'][1]); leg |= (near < 1) & (far < 1.12 * np.linalg.norm(P - p[s + 'Foot'], axis=1) + .02)
    leg |= z < -.87; part = np.where(leg, 'leg', np.where(arm['Left'] | arm['Right'], 'arm', 'robe')).astype('U8')
    if 'hair' in d: part[d['hair'](v)] = 'hair'
    for n in names:
        if n.endswith('Leg'): may[i(n)] = may[i(n)] & leg  # The robe hangs from the hips and never from a thigh.
    W = warm(P, F, bones, may, 5.0); J = np.argsort(-W, axis=1, kind='stable')[:, :4].astype('u2'); w = np.take_along_axis(W, J.astype(int), 1); w /= w.sum(1, keepdims=True); joints, J, w, chains = dress(d['name'], {'joints': joints, 'height': d['height'], 'part': part}, P, J, w.astype('f4'), F)
    X = np.zeros((len(P), len(joints)))
    for c in range(4): np.add.at(X, (np.arange(len(P)), J[:, c]), w[:, c])
    loose = np.array([not any(k in j['name'] for k in ('Left', 'Right', 'Hips', 'Spine', 'neck', 'Head')) for j in joints]); some = X[:, loose].sum(1) > .05; X = even(X, F, some, 5); return joints, X, chains


def even(W, F, some, times):
    """Neighbours on the cloth hang from much the same threads, or a fold would be pulled apart between two of them."""
    E = np.unique(np.sort(np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]), axis=1), axis=0); count = np.maximum(np.bincount(E.ravel(), minlength=len(W)), 1)[:, None]
    for _ in range(times): a = np.zeros_like(W); np.add.at(a, E[:, 0], W[E[:, 1]]); np.add.at(a, E[:, 1], W[E[:, 0]]); W = np.where(some[:, None], .5 * W + .5 * a / count, W)
    return W


def ball(raw, c, r): return np.linalg.norm(raw - c, axis=1) < r


def mend_shroud(raw, tone):
    x, y, z = raw.T; lum = tone.mean(1); face = y < np.interp(z, [.70, .80, .90], [-.02, -.04, -.06]); glow = np.zeros(len(raw)); dark = glow.copy()
    for c in (np.array([-.024, 0, .826]), np.array([.035, 0, .826])):
        m = (np.hypot(x - c[0], z - c[2]) < .02) & face; e = m & (lum > np.quantile(lum[m], .90)); q = np.median(raw[e], 0); print('    eye', q.round(3), lum[e].mean().round(2)); r = np.linalg.norm(raw - q, axis=1); glow = np.maximum(glow, (.25 * np.exp(-(r / .0085) ** 4) + .75 * np.exp(-(r / .0048) ** 2)) * ramp(lum, .25, .5)); dark = np.maximum(dark, .75 * np.exp(-(r / .026) ** 2) * (1 - ramp(lum, .35, .5)))
    skin = np.maximum.reduce([((np.abs(x) < .065) & (z > .66) & (z < .89) & face & (y < -.0)).astype(float), (np.abs(x) > .425) * (z < .2) * 1., (z < -.55) & (np.abs(np.abs(x - .008) - .078) < .05) & (y > -.02) | (z < -.84)]); return raw, {'Dark': dark, 'Glow': glow, 'Skin': skin}


def mend_drowned(raw, tone):
    """One eye looks out between the strands and the other one through them. Light stands in the cracks of the skin, and the teeth are teeth."""
    x, y, z = raw.T; lum = tone.mean(1); teeth = (np.abs(x + .008) < .045) & (y < -.078) & (z > .732) & (z < .782); glow = .15 * ramp(lum, .36, .60) * ~teeth * (z < .70) * ((z > .22) | (np.abs(x) > .235) | (np.hypot(np.abs(x) - .072, y - .02) < .06)); dark = np.zeros(len(raw))
    for c, k in ((np.array([.036, 0, .824]), 1.0), (np.array([-.030, 0, .821]), .55)):
        m = (np.hypot(x - c[0], z - c[2]) < .016) & (y < -.05); e = m & (lum > np.quantile(lum[m], .93)); q = np.median(raw[e], 0); print('    eye', q.round(3), lum[e].mean().round(2)); r = np.linalg.norm(raw - q, axis=1); glow = np.maximum(glow, k * (.25 * np.exp(-(r / .0085) ** 4) + .75 * np.exp(-(r / .0048) ** 2)) * ramp(lum, .25, .5)); dark = np.maximum(dark, .7 * np.exp(-(r / .024) ** 2) * (1 - ramp(lum, .3, .45)))
    line = np.minimum(np.hypot(x - .072, y - .025 + .02 * (z + .4)), np.hypot(x + .072, y - .025 + .02 * (z + .4))); skin = (z > .19) | (np.abs(x) > .235) & (z > -.32) & (z < .2) | (z < -.87) | (line < .055) & (z < .0); return raw, {'Dark': dark, 'Glow': glow, 'Skin': skin.astype(float), 'Pale': teeth * ramp(lum, .16, .34)}


def keep_person(v): x, y, z = v.T; return np.clip(1.0 * ((z > .69) & (z < .90) & (np.abs(x) < .075) & (y < 0)) + .5 * ((np.abs(x) > .34) & (z < .16)) + .25 * (z < -.86), 0, 1)


def paint_shroud(m, blur):
    c = m['colour']; l = c.mean(-1, keepdims=True); ao = blur(m['hollow'][..., :1], 1.2); skin = blur(m['skin'][..., :1], 6); fine = l - blur(l, 7); c = np.clip(c * (.60 + .28 * skin) + fine * (.75 + .5 * skin), 0, 1) * (.30 + .70 * ao); c *= 1 - m['dark'][..., :1]; smooth = np.clip(.15 + .12 * skin + fine * .8, .06, .4) * (.5 + .5 * ao); return c, np.concatenate([np.zeros_like(ao), ao, 1 - skin, smooth], 2), np.clip(m['glow'][..., :1] * 1.04 - .04, 0, 1)


def paint_drowned(m, blur):
    c = m['colour']; l = c.mean(-1, keepdims=True); ao = blur(m['hollow'][..., :1], 1.2); skin = blur(m['skin'][..., :1], 4); tooth = m['pale'][..., :1]; fine = l - blur(l, 7); c = np.clip(c * .62 + fine * .95, 0, 1) * (.32 + .68 * ao); c *= 1 - m['dark'][..., :1]; c = c * (1 - tooth) + np.array([.66, .62, .52]) * (.45 + .75 * l) * tooth
    smooth = np.clip(.14 + .15 * skin + fine * .8 + .15 * tooth, .06, .45) * (.5 + .5 * ao); g = np.clip(m['glow'][..., :1] * 1.03 - .03, 0, 1); return c, np.concatenate([np.zeros_like(ao), ao, 1 - skin, smooth], 2), g * (.6 + .4 * ramp(g, .16, .3))


# --- Crawler: half a body that drags the rest of itself -------------------------------------------------------------------------

CRAWLER = [('Chest', None, (0, -.50, .040)), ('Neck', 'Chest', (0, -.655, .120)), ('Head', 'Neck', (0, -.700, .250)), ('Jaw', 'Head', (0, -.722, .278)),
    ('LeftArm', 'Chest', (.140, -.620, .075)), ('LeftForeArm', 'LeftArm', (.238, -.645, -.117)), ('LeftHand', 'LeftForeArm', (.231, -.846, -.222)), ('LeftHandFingers', 'LeftHand', (.236, -.888, -.268)), ('RightArm', 'Chest', (-.140, -.620, .075)), ('RightForeArm', 'RightArm', (-.240, -.645, -.117)), ('RightHand', 'RightForeArm', (-.228, -.846, -.222)), ('RightHandFingers', 'RightHand', (-.234, -.888, -.268)),
    ('Spine1', 'Chest', (0, -.360, -.010)), ('Spine2', 'Spine1', (0, -.220, -.075)), ('Spine3', 'Spine2', (-.015, -.080, -.150)), ('Tail1', 'Spine3', (-.050, .050, -.268)), ('Tail2', 'Tail1', (-.028, .200, -.290)), ('Tail3', 'Tail2', (.030, .350, -.280)), ('Tail4', 'Tail3', (.034, .500, -.309)), ('Tail5', 'Tail4', (.017, .650, -.336)), ('Tail6', 'Tail5', (-.002, .800, -.331))]


def mend_crawler(raw, tone): return eyes(raw, tone, np.array([.047, -.758, .332]), np.array([-.048, -.758, .332]), np.array([0, .05, -.005]), .015, .022, .0052)
def keep_crawler(v): x, y, z = v.T; return np.clip(1.0 * ((y < -.69) & (z > .15)) + .6 * ((y < -.80) & (z < -.15)) + .15 * (y > .02), 0, 1)


def paint_crawler(m, blur):
    c, bone = contrast(m['colour'], .60, 1.02, .42, 16); ao = blur(m['hollow'][..., :1], 1.2); l = m['colour'].mean(-1, keepdims=True); fine = l - blur(l, 7); c = c * (.36 + .64 * ao); c = np.clip(c + fine * .6 * (1 - .5 * bone) * (.3 + .7 * ao), 0, 1); c *= 1 - m['dark'][..., :1] * .93
    smooth = np.clip(.26 - .06 * bone + fine * .8, .08, .42) * (.5 + .5 * ao); return c, np.concatenate([np.zeros_like(ao), ao, np.zeros_like(ao), smooth], 2), np.clip(m['glow'][..., :1] * 1.04 - .04, 0, 1)


def skin_crawler(d, P, F):
    at = {n: place(p, d) for n, _, p in CRAWLER}; names = [n for n, _, _ in CRAWLER]; i = names.index; x, y, z = back(P, d).T; may = {}; kids = {'Chest': 'Neck', 'Neck': 'Head', 'Spine1': 'Spine2', 'Spine2': 'Spine3', 'Spine3': 'Tail1', **{f'Tail{k}': f'Tail{k + 1}' for k in range(1, 6)}, **{s + a: s + b for s in ('Left', 'Right') for a, b in (('Arm', 'ForeArm'), ('ForeArm', 'Hand'), ('Hand', 'HandFingers'))}}
    ends = {'Head': place((0, -.70, .36), d), 'Tail6': place((-.020, .95, -.25), d), 'LeftHandFingers': place((.24, -.93, -.33), d), 'RightHandFingers': place((-.24, -.93, -.33), d)}; bones = [(i(n), at[n], at[kids[n]] if n in kids else ends[n]) for n in names if n != 'Jaw']; bones.append((i('Chest'), at['Chest'], at['Spine1'])); arm = np.zeros(len(P), bool)
    for s, side in (('Left', 1), ('Right', -1)):
        far = along(P, F, np.flatnonzero((np.linalg.norm(P - at[s + 'Hand'], axis=1) < .05) & (x * side > .1))); mine = (far < .97 * (np.linalg.norm(at[s + 'Hand'] - at[s + 'ForeArm']) + np.linalg.norm(at[s + 'ForeArm'] - at[s + 'Arm']))) & (x * side > .1); arm |= mine
        for n in ('ForeArm', 'Hand'): may[i(s + n)] = mine
        may[i(s + 'HandFingers')] = mine & (z < -.225) & ((y < -.885) | (z < -.262)); may[i(s + 'Arm')] = mine | (x * side > .10) & (y < -.53) & (y > -.72) & (z > -.02)
    trunk = ~arm; may[i('Chest')] = trunk & (y < -.30) & (z < .20); may[i('Neck')] = trunk & (y < -.60) & (z > .09); may[i('Head')] = (y < -.62) & (z > .20)
    # The ribs are a stiff basket. Each goes with the piece of the back over it, and so does all that hangs in it.
    for n, a, b in (('Spine1', -.46, -.16), ('Spine2', -.34, -.02), ('Spine3', -.20, .09), ('Tail1', .02, .24), *((f'Tail{k}', .02 + .15 * (k - 1), .24 + .15 * (k - 1)) for k in range(2, 6)), ('Tail6', .76, 2)): may[i(n)] = trunk & (y > a) & (y < b)
    ribs = trunk & (y > -.52) & (y < .02) & (z < .0) & (np.abs(x) > .02); up = y + .42 * np.clip(-.02 - z, 0, .3); W = warm(P, F, bones, may, 2.0); hold = np.zeros((len(P), len(names))); knots = [-.36, -.24, -.10, .03]
    for k, n in enumerate(('Spine1', 'Spine2', 'Spine3', 'Tail1')): hold[:, i(n)] = np.interp(up, knots, np.eye(4)[k])
    W = np.column_stack([W, np.zeros((len(P), len(names) - W.shape[1]))]); k = (ribs * ramp(-z, .03, .10))[:, None]; W = W * (1 - k) + hold * k
    # The jaw hangs wide open in the source. It is all below a line through the middle of the mouth, with the sinews of the cheek between.
    line = .278 + (y + .722) * .25; k = ramp(line - z, -.018, .026) * ramp(-y, .690, .742) * (z > .12); j = i('Jaw'); W[:, j] = k * (W[:, i('Head')] + W[:, i('Neck')]); W[:, i('Head')] *= 1 - k; W[:, i('Neck')] *= 1 - k
    joints = [{'name': n, 'parent': p, 'p': [float(v) for v in at[n]], 'q': [0.0, 0.0, 0.0, 1.0]} for n, p, _ in CRAWLER]; return joints, W / W.sum(1, keepdims=True), []


# --- All of them ------------------------------------------------------------------------------------------------------------

DEMONS = {
    'ribling': dict(kind='beast', file='ribling.reshaped.blend', scale=1.10, origin=(0, .036, 0), height=1.2244, faces=13500, far=(5000, 1700), care=1.0, mend=mend_ribling, keep=keep_ribling, measures=lambda d, P, F, W, joints: {'hull': hull(joints, P, W)}, paint=paint_ribling, skin=skin_ribling),
    'murmur_shroud': dict(kind='person', name='murmur_shroud', file='murmur_shroud.glb', scale=.979, origin=(.008, .030, -.950), height=1.86, thick=(.085, .058), faces=14000, far=(5000, 1700), joints=SHROUD, mend=mend_shroud, keep=keep_person, measures=lambda d, P, F, W, joints: {'hull': hull(joints, P, W, 10), 'limbs': [.080, .050, .060, .045], 'legs': [[0.0, 0.0, .080], [0.0, 0.0, .080], [0.0, 0.0, .050], [0.0, 0.0, .050]]}, paint=paint_shroud, skin=skin_person),
    'murmur_drowned': dict(kind='person', name='murmur_drowned', file='murmur_drowned.glb', scale=.947, origin=(0, .030, -.952), height=1.80, thick=(.085, .056), faces=14000, far=(5000, 1700), joints=DROWNED, mend=mend_drowned, keep=keep_person, hair=lambda v: (np.abs(v[:, 0]) < .125) & (v[:, 1] > .050) & (v[:, 2] > .26) & (v[:, 2] < .70),
        measures=lambda d, P, F, W, joints: {'hull': hull(joints, P, W, 10), 'limbs': [.075, .048, .045, .034], 'legs': [[0.0, 0.0, .075], [0.0, 0.0, .075], [0.0, 0.0, .048], [0.0, 0.0, .048]]}, paint=paint_drowned, skin=skin_person),
    'crawler': dict(kind='beast', file='crawler.glb', scale=1.18, origin=(0, -.40, -.3655), height=.87, faces=14000, far=(5000, 1700), mend=mend_crawler, keep=keep_crawler, measures=lambda d, P, F, W, joints: {'hull': hull(joints, P, W, 16)}, paint=paint_crawler, skin=skin_crawler),
}


def skin(name, d, P, F): return d['skin'](d, P, F)
def measures(name, d, P, F, W, joints): return d['measures'](d, P, F, W, joints) if 'measures' in d else {}
