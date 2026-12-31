"""
Makes solids that fit the meshes, for the props whose solid is wrong by more than 15 cm either way.
    python unity/Tools/ClipAudit/fit.py          writes tools/unity/dressing/fitted.json
Then run tools/unity/dressing/rules.ts and tools/unity/world.ts. Each prop becomes a few upright boxes or one cylinder round
what is visible between a step and the crown of a hat. Buildings keep their own
solids and get more where something visible stands clear of them.
"""
import json
import numpy as np
from scipy import ndimage
import scene as S
import solids
from solids import away

OUT = S.ROOT / 'tools/unity/dressing/fitted.json'
LOW, HIGH, CELL, WASTE = 0.42, 1.8, 0.04, 0.12
MORE = {'house', 'church', 'wall', 'gatehouse', 'forge', 'cottage', 'archway', 'yardgate'}
USUAL = {'house': 1, 'wall': 1, 'gatehouse': 2, 'archway': 2, 'yardgate': 2, 'forge': 5, 'cottage': 5}
SKIP = {'stair', 'pier', 'corner', 'span', 'oriel', 'ironarm', 'turret', 'teeth', 'sluice', 'trench', 'lid', 'bridge', 'garland', 'banner', 'm_gargoyle', 'gutter', 'wheelway', 'slabs', 'plaza', 'rosette', 'court', 'mend', 'bed', 'terrace', 'lamp', 'portcullis'}


def cover(o, depth=2, taken=None):
    """
    Boxes over the occupied cells: one if it fits, or else the best two halves, each covered the same way. Cells that are
    `taken` by a solid already cost nothing.
    """
    z, x = np.nonzero(o); x0, x1, z0, z1 = x.min(), x.max() + 1, z.min(), z.max() + 1; w = o[z0:z1, x0:x1]; full = w if taken is None else w | taken[z0:z1, x0:x1]
    far = ndimage.distance_transform_edt(~np.pad(full, 1))[1:-1, 1:-1] * CELL; edge = np.concatenate([far[0], far[-1], far[:, 0], far[:, -1]]); empty = np.pad(np.cumsum(np.cumsum(~full, 0), 1), ((1, 0), (1, 0)))
    if depth == 0 or edge.max() <= WASTE or min(w.shape) < 3: return [(x0, x1, z0, z1)]
    # Waste is what a box would cover without need.
    waste = lambda h, dz, dx: (lambda k, l: empty[dz + k.max() + 1, dx + l.max() + 1] - empty[dz + k.min(), dx + l.max() + 1] - empty[dz + k.max() + 1, dx + l.min()] + empty[dz + k.min(), dx + l.min()])(*np.nonzero(h)); all_, best = int(empty[-1, -1]), None
    for axis in (0, 1):
        for c in range(2, w.shape[axis] - 2):
            p, q = (w[:c], w[c:]) if axis == 0 else (w[:, :c], w[:, c:])
            if not p.any() or not q.any(): continue
            e = waste(p, 0, 0) + (waste(q, c, 0) if axis == 0 else waste(q, 0, c))
            if best is None or e < best[0]: best = (e, axis, c)
    if best is None or all_ * CELL ** 2 < 0.05: return [(x0, x1, z0, z1)]
    if best[0] > 0.8 * all_:
        # A row of buttresses: no single cut saves much, so cut near the middle where the depth changes.
        t = w if w.shape[1] >= w.shape[0] else w.T; deep = t.shape[0] - t[::-1].argmax(0) - t.argmax(0); at = np.flatnonzero(np.abs(np.diff(deep.astype(int))) * CELL > WASTE) + 1; at = at[(at > 1) & (at < len(deep) - 1)]
        if len(at) and depth > 3 and all_ * CELL ** 2 > 2: best = (0, 1 if w.shape[1] >= w.shape[0] else 0, int(at[np.abs(at - len(deep) / 2).argmin()]))
        elif all_ * CELL ** 2 < 0.2: return [(x0, x1, z0, z1)]
    _, axis, c = best; p, q = np.zeros_like(o), np.zeros_like(o)
    if axis == 0: p[z0:z0 + c], q[z0 + c:z1] = o[z0:z0 + c], o[z0 + c:z1]
    else: p[:, x0:x0 + c], q[:, x0 + c:x1] = o[:, x0:x0 + c], o[:, x0 + c:x1]
    return cover(p, depth - 1, taken) + cover(q, depth - 1, taken)


def shapes(name, k=1.0):
    m = S.mesh(name); low = min(LOW / k, max(0.12, m.hi[1] * 0.6)); p, i, _ = m.points(0.025, m.lo, np.array([m.hi[0], HIGH / k, m.hi[2]])); hard = p[(p[:, 1] > low)]
    # The rays round the head of a saint droop past a body without stopping it.
    if name.startswith('statue'): at = np.unique(np.floor(hard[:, [0, 2]] / 0.12).astype(int), axis=0, return_inverse=True)[1].ravel(); deep = np.full(at.max() + 1 if len(at) else 0, 9.0); np.minimum.at(deep, at, hard[:, 1]); hard = hard[deep[at] < 1.55 / k]
    if len(hard) < 20: return None
    # A twig, a chain or a hem that hangs over does not stop anybody: keep what fills a few cells.
    o0 = hard[:, [0, 2]].min(0) - 2 * CELL; key = np.floor((hard[:, [0, 2]] - o0) / CELL).astype(int); g = np.zeros((key[:, 1].max() + 3, key[:, 0].max() + 3), bool); g[key[:, 1], key[:, 0]] = True; g = ndimage.binary_fill_holes(ndimage.binary_closing(g, iterations=2)); lab, n = ndimage.label(g, np.ones((3, 3))); size = ndimage.sum(g, lab, range(1, n + 1)); high = np.array([np.ptp(hard[lab[key[:, 1], key[:, 0]] == j + 1][:, 1]) if size[j] * CELL ** 2 <= 0.012 else 9 for j in range(n)]); parts = [j + 1 for j in range(n) if high[j] > 0.8]; out = []
    r = np.hypot(hard[:, 0], hard[:, 2])
    if len(parts) == 1:
        a = np.floor(np.arctan2(hard[:, 2], hard[:, 0]) / 6.2832 * 16).astype(int) % 16; ring = np.array([r[a == t].max() if (a == t).any() else 0 for t in range(16)])
        if ring.min() > 0.05 and np.ptp(ring) < 0.16: return [['cyl', 0, 0, round(float(np.median(ring) + 0.02), 2), round(float(min(m.hi[1], 6)), 2)]]
    for j in parts:
        for x0, x1, z0, z1 in cover(lab == j, 4):
            a, b = o0 + np.array([x0, z0]) * CELL, o0 + np.array([x1, z1]) * CELL; q = p[((p[:, [0, 2]] >= a) & (p[:, [0, 2]] <= b)).all(1)]; c = (a + b) / 2; h = np.maximum((b - a) / 2 - CELL * 0.25, 0.05); top = float(np.percentile(q[:, 1], 99.5)) + 0.02; top = float(min(m.hi[1], 6)) if top > HIGH / k - 0.1 else top; out.append(['box', *(round(float(v), 2) for v in (*c, *h, max(top, LOW / k + 0.03 if k < 1 else top)))])
    if name.startswith('crosses'):
        # A mound is stepped onto, not walked through.
        q = p[(p[:, 1] > 0.15) & (p[:, 1] < LOW) & (p[:, 2] > 0.2)]; key = np.floor((q[:, [0, 2]] - o0) / CELL).astype(int); key = key[(key >= 0).all(1)]; g = np.zeros((key[:, 1].max() + 3, key[:, 0].max() + 3), bool); g[key[:, 1], key[:, 0]] = True; lab, n = ndimage.label(ndimage.binary_fill_holes(ndimage.binary_closing(g, iterations=2)))
        for sl in ndimage.find_objects(lab):
            a, b = o0 + np.array([sl[1].start, sl[0].start]) * CELL, o0 + np.array([sl[1].stop, sl[0].stop]) * CELL
            if (b - a).min() > 0.3: out.append(['box', *(round(float(v), 2) for v in (*(a + b) / 2, *(b - a) / 2 - 0.06, 0.3))])
    return out


def more(i, own):
    """Boxes round what stands clear of the solids of a building: buttresses, pews, porches and posts."""
    m = i.mesh; p = m.points(0.05, m.lo, np.array([m.hi[0], HIGH, m.hi[2]]), m.hard & ~m.sheet)[0]; p = p[p[:, 1] > LOW]; w = i.out(p); free = np.full(len(p), 9.0)
    for c in own: free = np.minimum(free, away(c, w[:, 0], w[:, 2]))
    p, free = p[free > 0.03], free[free > 0.03]
    if not len(p): return []
    o0 = p[:, [0, 2]].min(0) - 2 * CELL; key = np.floor((p[:, [0, 2]] - o0) / CELL).astype(int); g = np.zeros((key[:, 1].max() + 3, key[:, 0].max() + 3), bool); g[key[:, 1], key[:, 0]] = True; far = np.zeros(g.shape); np.maximum.at(far, (key[:, 1], key[:, 0]), free); g = ndimage.binary_closing(g, iterations=2); lab, n = ndimage.label(g, np.ones((3, 3))); out = []
    Z, X = np.mgrid[0:g.shape[0], 0:g.shape[1]]; q = i.out(np.column_stack([o0[0] + (X.ravel() + 0.5) * CELL, 0 * X.ravel(), o0[1] + (Z.ravel() + 0.5) * CELL])); taken = np.zeros(g.size, bool)
    for c in own: taken |= away(c, q[:, 0], q[:, 2]) <= 0
    taken = taken.reshape(g.shape)
    for j, sl in enumerate(ndimage.find_objects(lab)):
        o = np.pad(lab[sl] == j + 1, 1)
        if o.sum() * CELL ** 2 < 0.02 or far[sl].max() < 0.13: continue
        for x0, x1, z0, z1 in cover(o, 8, np.pad(taken[sl], 1)):
            x0, x1, z0, z1 = x0 + sl[1].start - 1, x1 + sl[1].start - 1, z0 + sl[0].start - 1, z1 + sl[0].start - 1
            if far[z0:z1, x0:x1].max() < 0.1: continue
            a, b = o0 + np.array([x0, z0]) * CELL, o0 + np.array([x1, z1]) * CELL; q = p[((p[:, [0, 2]] >= a) & (p[:, [0, 2]] <= b)).all(1)]; c, h = (a + b) / 2, np.maximum((b - a) / 2 - CELL * 0.25, 0.05); top = float(q[:, 1].max()) + 0.02; out.append(['box', *(round(float(v), 2) for v in (*c, *h, 5 if top > HIGH - 0.1 else top))])
    return out


if __name__ == '__main__':
    s = S.Scene(); own = {}; items = {}; [own.setdefault(c[0], []).append(c) for c in s.solids]; before = json.loads(OUT.read_text()) if OUT.exists() else {}; fit = {}
    for i in s.items: items.setdefault(i.name, []).append(i)
    shops = [i.p for i in s.items if i.kind == 'shoproom']  # Their solids come from tools/unity/shops/shops.ts.
    for n, l in sorted(items.items()):
        if n.startswith('house') and any(np.hypot(*(l[0].p - q)[[0, 2]]) < 0.01 for q in shops): continue
        i = l[0]; k = float(np.median([j.k[0] for j in l]))
        if i.kind in SKIP: continue
        if i.kind == 'tower': fit[n] = dict(list=[['cyl', 0, 0, round(i.shape['r'] + 0.48, 2), 14]]); continue
        if i.kind == 'church' and i.shape.get('ruin'): fit[n] = dict(list=more(i, [])); continue
        if i.kind in MORE:
            # Measured against the usual solids of the building, without what an earlier run added.
            mine = own.get(i.index, []); mine = mine[: USUAL.get(i.kind, len(mine) - len(before.get(n, {}).get('list', [])))]; v = more(i, mine)
            if v: fit[n] = dict(more=True, list=v)
            continue
        if n in before or (own.get(i.index) and (solids.juts(s, i, own[i.index])[0] > 0.15 or solids.clips(s, i)['deep'] > 0.15)) or not own.get(i.index):
            v = shapes(n, k)
            if v: fit[n] = dict(list=v)
    OUT.write_text('{\n' + ',\n'.join(f' "{k}": {json.dumps(v)}' for k, v in fit.items()) + '\n}\n'); print(len(fit), 'meshes', sum(len(v['list']) for v in fit.values()), 'solids', max((len(v['list']), k) for k, v in fit.items()))
