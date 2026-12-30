"""
What is measured on the bodies of the small demons: where their joints lie, which skin belongs to which bone, how their eyes and
their pictures are mended. Used by fiends.py. Joints are written in the numbers of the source files (x left, y backwards, z up),
as they are read off there, and place() takes them to the space of the FBX file: metres, +Y up, facing +Z, left is +X.
"""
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
EYES = (np.array([.052, -.756, .707]), np.array([-.076, -.752, .706]))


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


# --- All of them ------------------------------------------------------------------------------------------------------------

DEMONS = {
    'ribling': dict(kind='beast', file='ribling.reshaped.blend', scale=1.10, origin=(0, .036, 0), height=1.2244, faces=13500, far=(5000, 1700), care=1.0, mend=mend_ribling, keep=keep_ribling, measures=lambda d, P, F, W, joints: {'hull': hull(joints, P, W)}, paint=paint_ribling, skin=skin_ribling),
}


def skin(name, d, P, F): return d['skin'](d, P, F)
def measures(name, d, P, F, W, joints): return d['measures'](d, P, F, W, joints) if 'measures' in d else {}
