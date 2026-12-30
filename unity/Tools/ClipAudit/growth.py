"""Trees and undergrowth: inside buildings and props, on the road, off the ground."""
import numpy as np
from scipy.spatial import cKDTree
import scene as S
import solids as C

ROAD, REACH = 2.6, 30


def base_ring(m):
    """The lowest point of the foot of a trunk or rock in each of sixteen directions."""
    p = m.tri[m.hard].reshape(-1, 3); p = p[p[:, 1] < p[:, 1].min() + (0.2 if 'sapling' in m.name else 0.6)]; a = np.floor(np.arctan2(p[:, 2], p[:, 0]) / (2 * np.pi) * 16).astype(int) % 16; return np.array([p[a == k][p[a == k][:, 1].argmin()] for k in range(16) if (a == k).any()])


def trees(s):
    """Trees near the way: distance to the road, how far the foot hangs in the air, and whether a trunk stands in a building."""
    p = s.trees['p'].astype('f8'); road = s.road_distance(p[:, 0], p[:, 2]); near = np.flatnonzero(road < REACH); hang = []; onroad = []
    for k, n in enumerate(s.tree_names):
        q = near[s.trees['mesh'][near] == k]
        if not len(q): continue
        ring = base_ring(S.mesh(n)); a = np.radians(s.trees['yaw'][q]); sc = s.trees['s'][q].astype('f8')[:, None]; h = s.trees['h'][q].astype('f8')[:, None]; c, d = np.cos(a)[:, None], np.sin(a)[:, None]
        x = p[q, :1] + (ring[:, 0] * c + ring[:, 2] * d) * sc; z = p[q, 2:] + (-ring[:, 0] * d + ring[:, 2] * c) * sc; y = p[q, 1:2] + ring[:, 1] * h; gap = (y - s.ground.height(x, z)).max(1)
        hang += [(int(i), float(g)) for i, g in zip(q, gap) if g > 0.05]
        b = s.tree_solids.get(n.rsplit('_', 1)[0]); r = (b['radius'] if b else 0.05) * sc[:, 0]; m = (road[q] - r < ROAD) & (np.hypot(p[q, 0], p[q, 2]) > 122); onroad += [(int(i), float(v)) for i, v in zip(q[m], road[q][m])]
    return sorted(hang, key=lambda t: -t[1]), onroad


TALL = {'fern', 'bramble', 'seedling', 'grass', 'flowers', 'cushion', 'stump', 'log', 'shroom'}


def plants(s):
    """Undergrowth that has its root inside a building or a prop, that stands on the track, or that has left the ground."""
    boxes = [(i, i.lo, i.hi) for i in s.items]; c = cKDTree([(i.lo + i.hi)[[0, 2]] / 2 for i in s.items]); reach = np.array([np.hypot(*(i.hi - i.lo)[[0, 2]]) / 2 for i in s.items]); inside, way, air, count = {}, [], [], 0
    for t in s.w['terrain'] and [q['tile'] for q in S.load('instances.json')['undergrowth']['tiles']]:
        g = s.plants(t); p = g['p']; kind = np.array([n.rsplit('_', 1)[0] for n in s.plant_names])[g['mesh']]; count += len(p); lift = p[:, 1] - s.ground.height(p[:, 0], p[:, 2]); air += [(t, int(k), float(lift[k])) for k in np.flatnonzero(np.abs(lift) > 0.05)]
        d = s.road_distance(p[:, 0], p[:, 2]); m = np.isin(kind, list(TALL)) & (d < 2.2) & (np.hypot(p[:, 0], p[:, 2]) > 122) & (np.array([S.CATALOG[n]['size'][1] for n in s.plant_names])[g['mesh']] * g['s'] > 0.2); m[m] &= s.ground.paint(p[m, 0], p[m, 2])[:, 0] > 0.6; way += [(t, int(k), kind[k], p[k]) for k in np.flatnonzero(m)]
        k2 = cKDTree(p[:, [0, 2]])
        for n, i in enumerate(s.items):
            if i.kind in ('garland', 'banner', 'gutter', 'wheelway'): continue
            q = np.array(k2.query_ball_point(c.data[n], reach[n]), int)
            if not len(q): continue
            q = q[(p[q] > i.lo - [0, 1, 0]).all(1) & (p[q] < i.hi).all(1)]
            if not len(q): continue
            # A root that lies just under the floor of a building shows its leaves through it, so ask a hand above the ground.
            high = np.array([0, 0.12, 0]); m = S.inside(i, p[q] + high) > 0.05
            if i.kind in ('church', 'cottage', 'forge', 'gatehouse', 'archway', 'bridge', 'tent'):
                t2, n2 = i.cast(p[q] + [0, 0.6, 0], np.array([0, 1.0, 0]), 60); f, nf = i.cast(p[q] + [0, 1.5, 0], np.array([0, -1.0, 0]), 1.6); m |= np.isfinite(t2) & np.isfinite(f) & (nf[:, 1] > 0.7)
            for k in q[m]: inside.setdefault(n, []).append((t, int(k), kind[k], p[k], float(S.CATALOG[s.plant_names[g['mesh'][k]]]['size'][1] * g['s'][k])))
    return dict(count=count, inside=inside, way=way, air=air)
