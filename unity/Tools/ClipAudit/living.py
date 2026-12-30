"""People, things to find and beasts: whether they have room where they stand and walk, against what is seen and not only against the solids."""
import numpy as np
from scipy import ndimage
from scipy.spatial import cKDTree
import scene as S
import solids as C

# Half width of the drawn body at rest and in a stride, and its height. Beasts: radius in the rules, half width and height of the model.
PERSON = 0.3
BEASTS = {'hound': (0.55, 0.45, 1.5), 'voice': (0.45, 0.5, 2.4), 'marrow': (0.7, 1.0, 3.4), 'saint': (0.9, 1.1, 4.6), 'warden': (1.3, 1.7, 6.3)}


def surface(s, x, z, r, low, high, trees=True, skip=()):
    """Points of everything hard near a place, between two heights above the ground, with the item that each belongs to."""
    lo, hi = np.array([x - r, -50, z - r]), np.array([x + r, 500, z + r]); P, W = [], []; items = [i for i in s.items if i.kind not in skip and (i.lo < hi).all() and (i.hi > lo).all()] + ([s.tree(k) for k in s.trees_near(x, z, r + 8)] if trees else [])
    y = float(s.ground.height(x, z)); lo[1], hi[1] = y - 3, y + high + 3
    for i in items:
        p, _, _, _ = i.points(0.09, lo, hi)
        if len(p): h = p[:, 1] - s.ground.height(p[:, 0], p[:, 2]); m = (h > low) & (h < high); P.append(p[m]); W += [i] * int(m.sum())
    return (np.concatenate(P) if P else np.zeros((0, 3))), W


def standing(s):
    """Fixed places: people, the player's first steps, clues, things to gather. How near the closest visible surface comes."""
    out = []; w = s.w; spots = [('person ' + p['id'], p['position'], PERSON) for p in w['people']] + [('spawn', [w['spawn']['position'][0] + (k % 4 - 1.5) * w['spawn']['spacing'], w['spawn']['position'][1], w['spawn']['position'][2] + (k // 4) * w['spawn']['spacing']], 0.34) for k in range(4)] + [('clue ' + c['id'], c['position'], 0.12) for c in w['clues']] + [(f"gather {g['item']} {k}", g['position'], 0.12) for k, g in enumerate(w['gather'])]
    for name, p, r in spots:
        low = C.STEP if r > 0.2 else 0.1; q, who = surface(s, p[0], p[2], 1.2, 0.15, 1.8 if r > 0.2 else 0.4, skip=('gutter', 'wheelway', 'slabs', 'plaza', 'rosette', 'court', 'mend'))
        if len(q):
            d = np.hypot(q[:, 0] - p[0], q[:, 2] - p[2]); k = int(d.argmin())
            if d[k] < r: out.append(dict(name=name, at=np.array(p), deep=float(r - d[k]), item=who[k]))
        i = [i for i in s.items if (i.lo < np.array(p) + [0, 1, 0]).all() and (i.hi > np.array(p)).all()]
        for j in i:
            if S.inside(j, np.array([p]) + [0, 0.4, 0])[0] > 0: out.append(dict(name=name, at=np.array(p), deep=9.0, item=j))
    return out


def walks(s):
    """The ground that each person wanders over, by the test of the rules (0.3 m, corners not rounded), and what they walk through on it."""
    out = []
    for n in s.w['people']:
        r = n.get('roam')
        if not r: continue
        x, _, z = n['position']; g = np.arange(-r, r + 0.01, 0.1); X, Z = np.meshgrid(x + g, z + g); ok = np.hypot(X - x, Z - z) <= r; full = ok.sum()
        for c in C.near_solids(s, np.array([x - r, 0, z - r]), np.array([x + r, 0, z + r])): dx, dz = X - c[2], Z - c[3]; ok &= ~((np.abs(dx * c[7] - dz * c[6]) < c[4] + 0.3) & (np.abs(dx * c[6] + dz * c[7]) < c[5] + 0.3)) if c[1] else ~(np.hypot(dx, dz) < c[4] + 0.3)
        lab, k = ndimage.label(ok); mid = lab[len(g) // 2, len(g) // 2]; ok = lab == mid if mid else ok & False; q, who = surface(s, x, z, r + 0.5, 0.3, 1.75)
        d, j = cKDTree(q[:, [0, 2]]).query(np.column_stack([X[ok], Z[ok]])) if len(q) and ok.any() else (np.zeros(0), None); by = {}
        for a in np.flatnonzero(d < PERSON - 0.08): i = who[j[a]]; by.setdefault(id(i), [i, 0, 0.0]); by[id(i)][1] += 1; by[id(i)][2] = max(by[id(i)][2], PERSON - d[a])
        out.append(dict(name=n['id'], at=np.array(n['position']), stuck=not mid, room=float(ok.sum() / full), clipped=float((d < PERSON - 0.08).mean()) if len(d) else 0.0, by=sorted(by.values(), key=lambda v: -v[1])[:4]))
    return out


def beasts(s, seed=5, spots=24):
    """
    Beasts at home: at places spread over each territory and along the road through it, the share of ground open to the size in
    the rules, whether open ground hangs together, and how far the drawn body reaches into trunks and stones where the rules let it stand.
    """
    r = np.random.default_rng(seed); out = []; near = [np.array(t['position']) for t in s.w['territories']]
    for t in s.w['territories'] + [dict(t, creature=c) for t, c in ((t, c) for t in s.w['territories'] if t['creature'] == 'voice' for c in ('marrow', 'saint'))]:
        rad, half, tall = BEASTS[t['creature']]; rows = []
        for k in range(spots):
            a, d = r.random() * 6.283, np.sqrt(r.random()) * min(t['radius'], 200); x, z = t['position'][0] + np.sin(a) * d, t['position'][2] + np.cos(a) * d
            if abs(x) > 1200: continue
            R = 14; g = np.arange(-R, R + 0.01, 0.25); X, Z = np.meshgrid(x + g, z + g); ok = np.ones(X.shape, bool); own = min(1, rad); visible = np.full(X.shape, 99.0)
            for c in C.near_solids(s, np.array([x - R, 0, z - R]), np.array([x + R, 0, z + R])):
                e = C.away(c, X, Z); ok &= e > own; visible = np.minimum(visible, e)
            lab, n = ndimage.label(ok); size = np.bincount(lab.ravel())[1:] if n else np.zeros(1); body = visible[ok]; rows.append((ok.mean(), size.max() / max(ok.sum(), 1), (body < half - 0.15).mean() if len(body) else 0))
        rows = np.array(rows); out.append(dict(name=t['id'], creature=t['creature'], open=float(rows[:, 0].mean()), worst=float(rows[:, 0].min()), whole=float(rows[:, 1].mean()), clipped=float(rows[:, 2].mean())))
    return out
