"""How things stand: floating above or sunk into what is under them, and two surfaces in one place, which flicker."""
import numpy as np
import scene as S

HUNG = {'garland', 'banner', 'm_gargoyle', 'bracket', 'sign', 'hanger', 'washing', 'board', 'downpipe', 'ladder', 'web', 'span', 'oriel', 'ironarm', 'teeth', 'turret', 'lid', 'shopsign', 'shopawning', 'shopflags'}
CELL = 0.1


def feet(m, wide=CELL):
    """Lowest hard surface in each cell of a grid, where that is part of the base: within 10 cm of the origin of the mesh. Local."""
    t = m.tri[m.hard & (m.tri[:, :, 1].min(1) < 0.12)]
    if not len(t): return np.zeros((0, 3))
    n = np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]); p, _, _ = S.spread(t, np.linalg.norm(n, axis=1) / 2, wide / 3); p = np.concatenate([p, t.reshape(-1, 3)]); p = p[p[:, 1] < 0.1]
    key = np.floor(p[:, [0, 2]] / wide).astype('i8'); o = np.lexsort((p[:, 1], key[:, 1], key[:, 0])); p, key = p[o], key[o]; first = np.ones(len(p), bool); first[1:] = (key[1:] != key[:-1]).any(1); return p[first]


def rests(s, i, g):
    """
    For the base of an item: how far it hangs over the ground or floor, and how far that rises above its origin.
    The height of a rounded edge over its own origin is not counted as hanging.
    """
    f = feet(i.mesh); 
    if not len(f): return None
    if len(f) > 4000: f = f[:: len(f) // 4000 + 1]
    p = i.out(f); own = g.items.index(i) if i in g.items else -9; o = p.copy(); o[:, 1] = np.maximum(p[:, 1], i.p[1]) + 0.35
    t, w, n = g.through(o, np.array([0, -1.0, 0]), 9, lambda k, w, n, q: (w == own) | (n[:, 1] < 0.3)); floor = np.where(np.isfinite(t), o[:, 1] - t, s.ground.height(p[:, 0], p[:, 2]))
    gap = p[:, 1] - np.maximum(0, f[:, 1]) * i.k[1] - floor; return p, gap, floor - i.p[1]


def pieces(m):
    """Which block each triangle belongs to. The faces of one block may cover one another in their own plane, with the same picture, and nothing flickers."""
    from scipy.sparse import coo_matrix
    from scipy.sparse.csgraph import connected_components
    if not hasattr(m, '_piece'):
        _, v = np.unique(np.round(m.tri.reshape(-1, 3) * 5000).astype('i8'), axis=0, return_inverse=True); v = v.reshape(-1, 3); n = v.max() + 1; a, b = np.concatenate([v[:, 0], v[:, 1]]), np.concatenate([v[:, 1], v[:, 2]])
        m._piece = connected_components(coo_matrix((np.ones(len(a)), (a, b)), shape=(n, n)), directed=False)[1][v[:, 0]]
    return m._piece


def twin(m, step=0.1, gap=0.003):
    """Within one mesh: area where two faces that look the same way lie within `gap` of one another, by pair of materials."""
    keep = m.hard & (m.n[:, 1] > -0.3); p, i, a = m.points(step, which=keep); n = m.n[i]; o = p + n * (gap + 2e-4); at = np.zeros(len(p)); left = np.arange(len(p)); hit = np.full(len(p), -1); c = m.body; ids = np.flatnonzero(m.hard); piece = pieces(m)
    for _ in range(5):
        j, t = c.hit(o[left] + -n[left] * at[left, None], -n[left], 2 * gap + 4e-4); t = t + at[left]; ok = (j >= 0) & (t < 2 * gap + 4e-4); left, j, t = left[ok], j[ok], t[ok]
        if not len(left): break
        j = ids[j]; same = (j != i[left]) & ((m.n[j] * n[left]).sum(1) > 0.9995) & ~((piece[j] == piece[i[left]]) & (m.mat[j] == m.mat[i[left]])); hit[left[same]] = j[same]; at[left] = t + 2e-5; left = left[~same]
    k = hit >= 0; return p[k], n[k], i[k], hit[k], a[k]


def between(a, b, gap=0.003, step=0.07):
    """The same between two items."""
    lo, hi = np.maximum(a.lo, b.lo) - 0.01, np.minimum(a.hi, b.hi) + 0.01
    if (lo >= hi).any(): return None
    p, n, i, w = a.points(step, lo, hi); up = n[:, 1] > -0.3; p, n, i, w = p[up], n[up], i[up], w[up]
    if not len(p): return None
    # One by one, since each ray has a direction of its own.
    o = p + n * gap; ld = a.turn_out(np.zeros((1, 3))); q = b.into(o); d = b.turn_in(-n); j, t = b.mesh.body.hit(q, d, 2 * gap / b.k[0]); ok = j >= 0
    if ok.any(): m = b.turn_out(b.mesh.body.n[j[ok]]); k = np.flatnonzero(ok); ok[k[(m * n[k]).sum(1) < 0.9995]] = False
    return (p[ok], n[ok], w[ok]) if ok.any() else None


def on_ground(s, i, gap=0.003, step=0.05):
    """Faces of an item that look up and lie in the ground."""
    m = i.mesh; k = m.hard & (m.n[:, 1] > 0.98) & (m.tri[:, :, 1].min(1) < 1); 
    if not k.any(): return 0.0, None
    p, n, _, w = i.points(step, which=k); h = s.ground.height(p[:, 0], p[:, 2]); f = np.abs(p[:, 1] - h) < gap; q = np.flatnonzero(f)
    # On a slope the two only cross, which does not flicker.
    rise = np.hypot(s.ground.height(p[q, 0] + 0.2, p[q, 2]) - h[q], s.ground.height(p[q, 0], p[q, 2] + 0.2) - h[q]) / 0.2; f[q[rise > 0.02]] = False; return float(w[f].sum()), p[f].mean(0) if f.any() else None
