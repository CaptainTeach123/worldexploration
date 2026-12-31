"""Things through things: props, buildings, trees and rocks, two at a time, by how much surface of one lies inside the other."""
import numpy as np
from scipy.spatial import cKDTree
import scene as S

STEP, DEEP = 0.05, 0.03
# Built to be joined: masonry that runs into masonry of the same wall, and things that are fixed to a wall or grow out of a planter.
JOINED = [{'shoproom', 'house'}, {'shoproom', 'forge'}, {'shopsign', 'house'}, {'shopawning', 'house'}, {'tower', 'wall'}, {'wall'}, {'gatehouse', 'wall'}, {'m_gargoyle', 'church'}, {'m_gargoyle', 'gatehouse'}, {'m_gargoyle', 'house'}, {'dead', 'terrace'}, {'garland', 'house'}, {'garland', 'archway'}, {'garland', 'stair'}, {'banner', 'church'}, {'banner', 'gatehouse'}, {'banner', 'house'}, {'lamp', 'house'}, {'archway', 'wall'}, *({k, 'house'} for k in ('span', 'stair', 'pier', 'oriel', 'ironarm', 'turret')), {'span', 'stair'}, {'teeth', 'archway'}, {'sluice', 'gutter'}, {'ruinwall'}, {'fence'}, *({k, 'house'} for k in ('bracket', 'board', 'downpipe', 'ladder', 'washing', 'web', 'nest', 'tools')), {'bracket', 'sign'}, {'bracket', 'hanger'}]
PAVING = {'sluice', 'trench', 'rosette', 'wheelway', 'slabs', 'court', 'gutter', 'mend', 'plaza'}


def pair(a, b, which=None):
    """The part of the surface of a that lies inside b."""
    lo, hi = np.maximum(a.lo, b.lo) - 0.01, np.minimum(a.hi, b.hi) + 0.01
    if (lo >= hi).any(): return None
    step = float(np.clip(float(np.prod(np.sort(hi - lo)[1:])) ** 0.5 / 60, STEP, 0.2)); p, n, _, w = a.points(step, lo - 0.1, hi + 0.1, which)
    if not len(p): return None
    d = S.inside(b, p); m = d > DEEP
    # No masonry is three metres thick. Such a depth means a ray slipped through a joint of a big building.
    if b.kind in ('church', 'gatehouse', 'house') and a.kind not in ('house', 'wall'): m &= d < 3
    # What stands on a floor or a pavement goes a little way into it. Between two kinds of paving the same thing shows.
    if not (a.kind in PAVING and b.kind in PAVING): m &= p[:, 1] > max(a.p[1], b.p[1]) + 0.1
    if w[m].sum() < 0.004: return None
    # The seam: points still outside, next to points inside. That is what a player sees as clipping.
    out = np.flatnonzero(d == 0); seam = out[cKDTree(p[m]).query(p[out])[0] < step * 1.6] if len(out) else out
    return dict(area=float(w[m].sum()), depth=float(np.percentile(d[m], 95)), at=p[m].mean(0), step=step, seam=p[seam], normals=n[seam])


_around = {}
def around(s, x, z):
    """The neighbourhood of a place, kept for the next pair that is close by."""
    k = (round(x / 8), round(z / 8))
    if k not in _around:
        while len(_around) > 5: _around.pop(next(iter(_around)))
        _around[k] = S.Region(s, k[0] * 8, k[1] * 8, 19)
    return _around[k]


def measure(s, a, b):
    """Both ways round. The seam in metres is how much of the cut the camera can see from its best side."""
    found = [(x, y, r) for x, y, r in ((a, b, pair(a, b)), (b, a, pair(b, a))) if r]
    if not found: return None
    x, y, r = max(found, key=lambda f: f[2]['area']); q = max((f[2] for f in found), key=lambda f: len(f['seam'])); long = 0.0; turn = 0.0; at = r['at']
    depth = min(f[2]['depth'] for f in found) if len(found) == 2 else r['depth']
    # Under the vault of a church some points look like the inside of its walls. Nothing small can lie two metres deep and still be seen.
    if depth > 2 and 'church' in (a.kind, b.kind): return None
    if len(q['seam']):
        g = around(s, *q['seam'].mean(0)[[0, 2]]); share, turn, m = S.seen(g, q['seam'], q['normals']); long = float(m.sum() * q['step'] / 1.6)
        if m.any(): at = q['seam'][m].mean(0)
    return dict(a=x, b=y, area=r['area'], depth=depth, seam=long, turn=turn, at=at, joined={a.kind, b.kind} in JOINED)


def candidates(s):
    """Pairs of placements whose boxes meet, and trees or rocks that meet a placement."""
    P = s.items; c = cKDTree(s.trees['p'][:, [0, 2]].astype('f8')); trees = {}
    for i, a in enumerate(P):
        for b in P[i + 1:]:
            if S.overlap(a, b, -0.02): yield a, b
        for k in c.query_ball_point((a.hi + a.lo)[[0, 2]] / 2, np.hypot(*(a.hi - a.lo)[[0, 2]]) / 2 + 14):
            t = trees.get(k) or trees.setdefault(k, s.tree(k))
            if S.overlap(a, t, -0.02): yield a, t


def trunks(s, reach=30):
    """Trunks and rocks that grow through one another where somebody walks. By the size of their solids, so without a mesh."""
    p = s.trees['p'].astype('f8'); near = np.flatnonzero(s.road_distance(p[:, 0], p[:, 2]) < reach); solid = {i: s.tree_solid(i) for i in near}; near = [i for i in near if solid[i]]; q = p[near][:, [0, 2]]; out = []
    for i, j in cKDTree(q).query_pairs(6):
        a, b = solid[near[i]], solid[near[j]]; d = np.hypot(*(q[i] - q[j])); deep = a[4] * 0.8 + b[4] * 0.8 - d
        if deep > 0.05: out.append((s.tree(near[i]), s.tree(near[j]), deep))
    return out
