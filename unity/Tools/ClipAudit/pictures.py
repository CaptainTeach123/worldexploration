"""Draws the cases that a player would notice most, from 16 m and from 11 m."""
import math
import numpy as np
import draw, scene as S

# How much of each kind shows: metres of seam, area or depth, turned into one scale.
WEIGHT = {'through': lambda r: r['size'] * (0.4 + 2 * r['depth']), 'floating': lambda r: r['size'] * 4 * (0.3 + r.get('share', 1)), 'stands in': lambda r: (r['size'] - 0.1) * 12 * min(1, r['area'] + 0.2), 'coplanar': lambda r: r['size'] * 0.8, 'twin': lambda r: min(3, r['size'] * 0.5), 'in the ground': lambda r: r['size'] * 0.8, 'trunks': lambda r: r['size'], 'plants in': lambda r: r['size'] * 0.12, 'invisible wall': lambda r: r['size'] * 1.2, 'no room for': lambda r: min(2, r['size'] * 5), 'sunk': lambda r: r['size'] * 1.5 * (r['of'] > 0.1)}
def score(r): return WEIGHT[r['what']](r) if r['what'] in WEIGHT else 0


def item(s, ref): return None if not ref else s.items[ref[1]] if ref[0] == 'placement' else s.tree(ref[1])


def make(rows, count, out, per=4, only=None, name='case'):
    s = S.Scene(); seen, P, L, picked = {}, [], [], []
    for r in sorted(rows, key=lambda r: -score(r)):
        k = (r['what'], r['kinds'] or r['a'].split('_')[0])
        if score(r) <= 0 or seen.get(k, 0) >= per or (only and not only(r)): continue
        seen[k] = seen.get(k, 0) + 1; picked.append(r)
        if len(picked) >= count: break
    for n, r in enumerate(picked):
        a, b = item(s, r['ra']), item(s, r['rb']); at = np.array(r['at']); g = S.Region(s, at[0], at[2], 16); turn = r['turn']
        if not turn:
            # Without a measured best side, take the turn from which least stands before the place.
            free = []
            for q in range(8): c = S.eye(at, q * math.pi / 4); v = c - at; t, _, _ = g.cast(at[None] + v / np.linalg.norm(v) * 0.4, v / np.linalg.norm(v), 16); free.append(min(float(t[0]), 16))
            turn = int(np.argmax(free)) * math.pi / 4
        for d in (16, 11): P.append(draw.picture(s, at, turn, d, a, b, (640, 420), region=g, person=at if r['what'] in ('stands in', 'no room for') else None, marks=[at])); L.append(f"{n + 1}. {r['what']} {r['size']}  {r['a']}  {r['b']}  {d} m")
    for k in range(0, len(P), 12): draw.sheet(P[k:k + 12], L[k:k + 12], 4).save(out / f'{name}_{k // 12 + 1}.jpg', quality=88)
    return picked
