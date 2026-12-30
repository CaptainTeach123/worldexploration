"""Solids against pictures: where a body can stand inside something visible, and where something invisible stops it."""
import numpy as np
from scipy import ndimage
from scipy.spatial import cKDTree
import scene as S

RADIUS, HEIGHT, GAP, STEP = 0.34, 1.8, 0.03, 0.42
CELL = 0.05
BIG = {'church', 'house', 'wall', 'gatehouse', 'tower', 'bridge', 'forge'}


def away(c, x, z):
    """Distance from a solid seen from above, 0 inside."""
    dx, dz = x - c[2], z - c[3]
    if not c[1]: return np.maximum(0, np.hypot(dx, dz) - c[4])
    lx, lz = dx * c[7] - dz * c[6], dx * c[6] + dz * c[7]; return np.hypot(np.maximum(0, np.abs(lx) - c[4]), np.maximum(0, np.abs(lz) - c[5]))


class Floor:
    """Where the middle of a body can be in a square window, by the rules of CapsuleMover, and how high its feet are."""
    def __init__(self, s, x0, z0, x1, z1, solids, cell=CELL, radius=RADIUS, deck=None):
        self.x, self.z = np.arange(x0, x1, cell), np.arange(z0, z1, cell); X, Z = np.meshgrid(self.x, self.z); self.y = s.ground.height(X, Z); free = np.ones(X.shape, bool); self.cell = cell
        for c in sorted(solids, key=lambda c: c[9]):
            low = (c[9] - self.y <= STEP) & (c[9] > self.y) & (c[8] < self.y + 1); d = away(c, X, Z)
            self.y = np.where(low & (d < radius), np.maximum(self.y, c[9] + np.sqrt(np.maximum(0, radius ** 2 - np.minimum(d, radius) ** 2)) - radius), self.y)
        for c in solids:
            # The deck of a bridge carries whoever is above it, however far down the ground is.
            if c[1] and c[9] - c[8] < 0.8 and max(c[4], c[5]) > 10: self.y = np.where(away(c, X, Z) < 0.05, np.maximum(self.y, c[9]), self.y)
        for c in solids:
            h = c[9] - self.y; wall = (h > STEP) & (c[8] < self.y + HEIGHT); keep = np.where(h >= radius, radius, np.sqrt(np.maximum(0, radius ** 2 - (radius - h) ** 2))) + GAP; free &= ~(wall & (away(c, X, Z) < keep))
        # Only what can be walked to from the edge of the window counts.
        lab, _ = ndimage.label(free); edge = np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]])); self.free = np.isin(lab, edge[edge > 0]); self.X, self.Z = X, Z

    def bodies(self): m = self.free; return np.column_stack([self.X[m], self.y[m], self.Z[m]])


def reach(h, r=RADIUS):
    """Width of the capsule at a height above the feet."""
    return np.where(h < r, np.sqrt(np.maximum(0, r * r - (r - np.maximum(h, 0)) ** 2)), np.where(h > HEIGHT - r, np.sqrt(np.maximum(0, r * r - (np.minimum(h, HEIGHT) - HEIGHT + r) ** 2)), r))


def near_solids(s, lo, hi, trees=True):
    out = [c for c in s.solids if abs(c[2] - (lo[0] + hi[0]) / 2) < (hi[0] - lo[0]) / 2 + max(c[4], c[5]) * 1.5 + 0.5 and abs(c[3] - (lo[2] + hi[2]) / 2) < (hi[2] - lo[2]) / 2 + max(c[4], c[5]) * 1.5 + 0.5]
    if trees: out += [c for c in (s.tree_solid(i) for i in s.trees_near((lo[0] + hi[0]) / 2, (lo[2] + hi[2]) / 2, np.hypot(*(hi - lo)[[0, 2]]) / 2 + 3)) if c]
    return out


def clips(s, i, which=None, low=0.12):
    """
    How deep a body can stand inside the visible surface of an item. For each point of the surface between shin and crown:
    the nearest place where the middle of a body can be, and how far the capsule reaches past the point from there.
    Feet, below the height of a step, are counted apart: a mound that is walked through hides a shoe, a wall hides a person.
    """
    lo, hi = i.lo - 0.6, i.hi + 0.6; f = Floor(s, lo[0], lo[2], hi[0], hi[2], near_solids(s, lo, hi), cell=CELL if i.kind not in BIG else 0.1); b = f.bodies(); none = dict(deep=0.0, area=0.0, at=i.p, sheet=False, feet=0.0, feet_area=0.0)
    if not len(b): return none
    top = b[:, 1].max() + HEIGHT; p, n, t, w = i.points(0.05 if i.kind not in BIG else 0.1, i.lo - 0.01, np.array([i.hi[0] + 0.01, top, i.hi[2] + 0.01]), which)
    if not len(p): return none
    k = cKDTree(b[:, [0, 2]]); best, h = np.zeros(len(p)), np.zeros(len(p)); d, j = k.query(p[:, [0, 2]], distance_upper_bound=RADIUS); m = np.isfinite(d); h[m] = p[m, 1] - b[j[m], 1]; best[m] = np.where((h[m] > low) & (h[m] < HEIGHT), reach(h[m]) - d[m], 0)
    foot = (best > 0.1) & (h < STEP); q = (best > 0.1) & (h >= STEP); out = dict(none, feet=float(np.percentile(h[foot], 95)) if foot.any() else 0.0, feet_area=float(w[foot].sum()))
    if q.any(): out.update(deep=float(np.percentile(best[q], 95)), area=float(w[q].sum()), at=p[q][np.argsort(-best[q])[: max(1, q.sum() // 10)]][0], sheet=bool(i.mesh.sheet[t[q]].mean() > 0.5))
    return out


def around(i, room, q):
    """Which points lie in the room of a shop, or outside of its house."""
    e = room.shape; l = i.into(np.column_stack([q[:, 0], np.full(len(q), i.p[1]), q[:, 1]])); x, z = -l[:, 0], l[:, 2]
    if e['x1'] <= e['x0']: return np.ones(len(q), bool)  # A workshop is one room.
    return ((x > e['x0'] - 0.1) & (x < e['x1'] + 0.1) & (z > e['z0'] - 0.1) & (z < e['z1'] + 0.1)) | (np.abs(x) > e['w'] / 2) | (np.abs(z) > e['d'] / 2)


def juts(s, i, own, body=HEIGHT, room=None):
    """
    How far the solids of an item reach past what is seen of it, at the heights of a body: worst and mean over their outline.
    A shop is a house and the `room` in it, and what is closed of that house has no outline that anybody could touch.
    """
    worst = (0.0, 0.0, i.p); p = None
    for c in own:
        if c[9] - i.p[1] <= STEP: continue
        a = np.linspace(0, 1, 40, endpoint=False)
        if c[1]:
            e = np.concatenate([np.column_stack([u * c[4], v * c[5]]) for u, v in [(np.linspace(-1, 1, 40), np.full(40, e)) for e in (-1, 1)] + [(np.full(40, e), np.linspace(-1, 1, 40)) for e in (-1, 1)]]); q = np.column_stack([c[2] + e[:, 0] * c[7] + e[:, 1] * c[6], c[3] - e[:, 0] * c[6] + e[:, 1] * c[7]])
        else: q = np.column_stack([c[2] + np.sin(a * 6.2832) * c[4], c[3] + np.cos(a * 6.2832) * c[4]])
        if p is None: p, _, _, _ = i.points(0.06 if i.kind != 'church' else 0.12, i.lo - 0.01, np.array([i.hi[0] + 0.01, i.p[1] + body + 0.3, i.hi[2] + 0.01])); p = p[p[:, 1] > i.p[1] + 0.1]; p = p if room is None else np.concatenate([p, room.points(0.06, room.lo - 0.01, np.array([room.hi[0] + 0.01, i.p[1] + body + 0.3, room.hi[2] + 0.01]))[0]])
        if not len(p): return (9.0, 9.0, i.p)
        d, _ = cKDTree(p[:, [0, 2]]).query(q); o = d > 0.12
        for e in own:
            if e is not c and e[9] - i.p[1] > STEP: d[away(e, q[:, 0], q[:, 1]) <= 0] = 0
        if room is not None: d[~around(i, room, q)] = 0
        o = d > 0.12
        # Outlines that run through the inside of a thing are no surprise to anybody.
        if o.any(): x = np.column_stack([q[o, 0], np.full(o.sum(), i.p[1] + 0.9), q[o, 1]]); d[np.flatnonzero(o)[S.inside(i, x) > 0]] = 0
        if d.max() > worst[0]: worst = (float(d.max()), float(d.mean()), np.array([q[d.argmax(), 0], i.p[1], q[d.argmax(), 1]]))
    return worst
