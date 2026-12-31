"""What still stands between the camera and the player after the cut, and what it leaves hanging in the air. The sums are in cut.py."""
import math
import numpy as np
import cut, scene as S
from solids import away

# Editor/World/LibraryStep.cs: the height above which a church is lifted off.
CEILING = 4.4


def places(s):
    """200 points where people walk: streets, churches, bridge, road, abbey."""
    out = []; W = s.w
    def add(name, x, z):
        # Where nobody can stand, the nearest place where somebody can.
        for r in (0, 0.5, 1, 1.5, 2):
            for a in np.linspace(0, 6.2832, 9)[:-1]:
                u, v = x + math.sin(a) * r, z + math.cos(a) * r
                if all(c[9] - c[8] < 0.8 or away(c, u, v) > 0.37 for c in s.solids if abs(c[2] - u) < 30 and abs(c[3] - v) < 30): out.append((name, u, v)); return
    for z in np.linspace(-122, -28, 40): add('main street', 1.0 if int(z) % 2 else -1.2, z)
    for x in np.linspace(28, 98, 16): add('side street', x, -3.0); add('side street', -x, -3.0)
    for a in np.linspace(0, 2 * math.pi, 16, endpoint=False): add('square', math.sin(a) * 15, -3 + math.cos(a) * 15)
    churches = [i for i in s.items if i.kind == 'church']
    for c in churches:
        n = 12; d = c.shape; long = -(d.get('bays', 8) * d.get('bay', 6)) - 6
        for k in range(n): q = c.out(np.array([[0.0 if k % 3 else (3.2 if k % 2 else -3.2), 0, long * (k + 0.7) / n]]))[0]; add('church ' + c.name[-2:], q[0], q[2])
    b = W['bridge']; a = math.radians(b['yaw'])
    for k in np.linspace(-26, 26, 12): add('bridge', b['position'][0] + math.sin(a) * k, b['position'][2] + math.cos(a) * k)
    for p in s.road[np.linspace(20, len(s.road) - 30, 48).astype(int)]: add('road', p[0], p[2])
    ax, _, az = W['abbey']['centre']
    k = 0
    while len(out) < 200: k += 1; t = k * 2.4; r = 6 + (k * 1.5) % 26; add('abbey', ax + math.sin(t) * r * 0.6, az + 22 + math.cos(t) * r * 0.5)
    return out


BODY = np.array([(dx, h) for h in (0.15, 0.5, 0.9, 1.3, 1.65) for dx in (-0.2, 0, 0.2)])


def beside(s):
    """Where people walk close by what stands in the streets: at both ends of each bridge, and round stairs, piers and saints."""
    out = []; free = lambda u, v: all(c[9] - c[8] < 0.8 or away(c, u, v) > 0.36 for c in s.solids if abs(c[2] - u) < 30 and abs(c[3] - v) < 30)
    for i in s.items:
        if i.kind in ('span', 'gateway'): H = cut.SPANS[cut.which(cut.SPAN, i.name)][0]; q = [(e * (H - o), k) for e in (-1, 1) for k in (-2.2, -1.2, 0, 1.2, 2.2) for o in (0.75, 1.3)]
        elif i.kind in ('stair', 'pier', 'corner'): r = {'stair': 1.7, 'pier': 1.5, 'corner': 0.95}[i.kind]; q = [(math.sin(a) * r, math.cos(a) * r) for a in np.linspace(0, 6.2832, 9)[:-1]]
        else: continue
        p = i.out(np.array([[x, 0, z] for x, z in q])); out += [('beside ' + i.name, float(u), float(v)) for u, _, v in p if free(u, v)]
    return out


def indoors(s):
    """Where a player can stand in the rooms of the shops, a metre apart."""
    free = lambda u, v: all(c[9] - c[8] < 0.5 or away(c, u, v) > 0.37 for c in s.solids if abs(c[2] - u) < 30 and abs(c[3] - v) < 30); out = []
    for r in cut.rooms():
        for x in np.arange(-r.half[0] + 0.4, r.half[0] - 0.3, 1.0):
            for z in np.arange(-r.half[1] + 0.4, r.half[1] - 0.3, 1.0): u, v = r.out(r.middle[0] + x, r.middle[1] + z); free(u, v) and out.append(('room ' + r.key, u, v))
    return out


def fates(g, view):
    """What the cutaway does with each thing of a region, in the order of its items."""
    kinds = [cut.kind_of(i.name, S.CATALOG, S.lnm) if i.group != 'tree' else 0 for i in g.items]; return [view.fate(k, i.p, i.yaw, i.k[0], i.group == 'tree', which=cut.which(k, i.name)) for k, i in zip(kinds, g.items)]


def skipper(g, view, f, r, roof=None):
    """For Region.through: waves through what the game does not draw. Unity shows front faces only."""
    def skip(k, w, n, p):
        out = (n * r[k]).sum(1) > 0
        for o in np.unique(w[~out]):
            if o >= 0: m = (w == o) & ~out; out[m] = view.cut(f[o], p[m])
        return out | ((p[:, 1] > roof) & (w >= 0)) if roof is not None else out
    return skip


def measure(s, place, turns=(0, 45, 90, 135, 180, 225, 270, 315), d=16.0):
    """Worst share of the body that stays hidden over the turns of the camera, by whom, with and without the cut."""
    name, x, z = place; g = S.Region(s, x, z, 17); y = float(s.ground.height(x, z)); t, w, n = g.cast(np.array([[x, y + 1.6, z]]), np.array([0, -1.0, 0]), 4)
    if np.isfinite(t[0]) and n[0, 1] > 0.7: y = max(y, y + 1.6 - float(t[0]))
    room = next((r for r in cut.rooms() if r.holds(x, z)), None); roof = next((i for i in g.items if i.kind == 'church' and (i.lo[[0, 2]] < [x, z]).all() and (i.hi[[0, 2]] > [x, z]).all()), None); worst = None
    looks = []
    for turn in turns:
        # Near the line where a house makes way it may be up or down, and he has to be seen both ways.
        v = [cut.View((x, y, z), S.eye((x, y, z), math.radians(turn), d), inside=roof is not None, was=w, room=room) for w in (None, True, False)]; near = [k for k, h in enumerate(v[0].homes.list) if abs(h[0] - x) + abs(h[1] - z) < 40]; known = []
        for view in v:
            state = [view.sunk(k) for k in near]
            if state not in known: known.append(state); looks.append((turn, view))
    for turn, view in looks:
        a = math.radians(turn); cam = view.cam; f = fates(g, view); side = np.array([math.cos(a), 0, -math.sin(a)]); q = np.array([x, y, z]) + side * BODY[:, :1] + np.array([0, 1, 0]) * BODY[:, 1:]; r = q - cam; far = np.linalg.norm(r, axis=1); r = r / far[:, None]
        T, W, _ = g.through(cam[None] + 0 * q, r, far - 0.25, skipper(g, view, f, r, y + CEILING if roof is not None else None)); hid = W > -2; T0, W0, _ = g.through(cam[None] + 0 * q, r, far - 0.25, lambda k, w, n, p: (n * r[k]).sum(1) > 0)
        row = dict(name=name, at=np.array([x, y, z]), turn=turn, hidden=float(hid.mean()), before=float((W0 > -2).mean()), by='ground' if hid.any() and np.bincount(W[hid] + 1).argmax() == 0 else g.items[np.bincount(W[hid] + 1).argmax() - 1] if hid.any() else None)
        if worst is None or row['hidden'] > worst['hidden']: worst = row
    return worst


# Where the pictures of the streets were taken that showed what was wrong with the first cutaway, and one place in each kind of street.
VIEWS = [('gate', 0, -104), ('main north', 0, -85), ('main middle', 0, -66), ('main south', 0, -40), ('west street', 45, -3), ('west end', 80, -3), ('east street', -60, -3), ('east end', -84, -3), ('kerb', 3.9, -76), ('square', -12, -12), ('south row', 0, 96), ('lane', 26, -28.5)]


def scraps(s, place, turn, d, r=13.0, step=0.22):
    """
    Pieces that the cutaway leaves in the air: what is still drawn, more than a metre up, seen by the camera, and joined to nothing
    that stands on the ground, although it was before.
    """
    from scipy.spatial import cKDTree
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    _, x, z = place; y = float(s.ground.height(x, z)); g = S.Region(s, x, z, r + 6, trees=False, ground=False); a = math.radians(turn); cam = S.eye((x, y, z), a, d); view = cut.View((x, y, z), cam); f = fates(g, view); lo, hi = np.array([x - r, y - 1, z - r]), np.array([x + r, y + 12, z + r]); P, W = [], []
    for k, i in enumerate(g.items):
        p = i.points(step, lo, hi)[0]
        if len(p): P.append(p); W.append(np.full(len(p), k))
    p, w = np.concatenate(P), np.concatenate(W); gone = np.zeros(len(p), bool)
    for k in np.unique(w): m = w == k; gone[m] = view.cut(f[k], p[m])
    # The end of what was looked at is not an end of the thing.
    held = (p[:, 1] < y + 1) | (np.abs(p[:, [0, 2]] - [x, z]).max(1) > r - 0.6)
    def loose(m):
        q = np.flatnonzero(m); e = cKDTree(p[q]).query_pairs(step * 2.4, output_type='ndarray'); n, l = connected_components(coo_matrix((np.ones(len(e)), (e[:, 0], e[:, 1])), shape=(len(q), len(q))), directed=False); stands = np.bincount(l, held[q], n) > 0; o = np.zeros(len(p), bool); o[q] = ~stands[l]; c = np.full(len(p), -1); c[q] = l; return o, c
    before, _ = loose(np.ones(len(p), bool)); after, piece = loose(~gone); bad = after & ~before; out = []
    for k in np.unique(piece[bad]):
        m = bad & (piece == k)
        if m.sum() < 6: continue
        # A cage on its own pole, from which nothing was cut, only lost the neighbour that it touched.
        if all(f[j][0] == 'fades' and g.items[j].lo[1] < y + 0.3 for j in set(w[m])): continue
        v = cam - p[m]; far = np.linalg.norm(v, axis=1); T, _, _ = g.through(p[m] + v / far[:, None] * 0.05, v / far[:, None], far - 0.3, skipper(g, view, f, v / far[:, None])); share = float(np.isinf(T).mean())
        if share > 0.2: out.append(dict(at=p[m].mean(0), size=float(np.linalg.norm(np.ptp(p[m], 0))), items=sorted({g.items[j].name for j in w[m]}), seen=share))
    return out
