"""
Gives coats, capes, hair, sleeves and hats bones of their own, so that the game can let them swing.
Used by characters.py. Everything here is in the space of the FBX file: metres, +Y up, facing +Z, left is +X.

Each table row makes chains of bones. A chain hangs from a joint of the body, and every point of the cloth
follows the chains beside it instead of the leg or the arm that the automatic rig had tied it to.
"""
import heapq
import numpy as np

LIMBS = {'leg': [(f'{s}{a}', f'{s}{b}') for s in ('Left', 'Right') for a, b in (('UpLeg', 'Leg'), ('Leg', 'Foot'), ('Foot', 'ToeBase'))],
         'arm': [(f'{s}{a}', f'{s}{b}') for s in ('Left', 'Right') for a, b in (('Arm', 'ForeArm'), ('ForeArm', 'Hand'))]}

"""
ring   chains around the body. top and bottom are heights, flesh is how near a leg or arm counts as skin,
       share is how much of the old weight the chains take, arc limits it to a part of the circle (degrees, 0 ahead)
hang   chains along a bone, for sleeves and rags on an arm
cap    one bone for a hat. All above `over` belongs to it, and the brim beyond `brim` above `under`
bag    one bone for a thing that hangs on a belt, and swings from `pivot`. Down to `over` it is still sewn to the belt
seam   'open' when there are legs behind the coat, 'closed' when the skirt has a bottom out of which the shins grow,
       and 'apart' when the boots are pieces of their own
gap    a coat that stands open in front: no chain hangs within so many degrees of straight ahead, and the two edges do not hold on to each other
part   which pieces the row is about, for a model that comes with the parts of its surface told apart (d['part'])
stiff, drag and heavy are the character of the cloth: pull towards its cut, loss of speed, and pull of the earth
"""
COAT = dict(kind='ring', parent='Hips', limb='leg', soft=0.05, stiff=26, drag=3.2, heavy=0.5)
CAPE = dict(kind='ring', parent='Spine', limb='arm', soft=0.05, stiff=60, drag=5, heavy=0.35)
SLEEVE = dict(kind='hang', soft=0.06, stiff=9, drag=2.6, heavy=1.0)
HAT = dict(kind='cap', parent='Head', stiff=260, drag=11, heavy=0.0)
BAG = dict(kind='bag', parent='Hips', stiff=70, drag=5, heavy=0.8)
CLOTH = {
    'soldier': [dict(COAT, seam='open', name='Coat', chains=10, rows=3, top=1.06, bottom=0.40, flesh=0.085), dict(CAPE, name='Cape', chains=8, rows=1, top=1.43, bottom=1.24, flesh=0.075, share=0.55), dict(HAT, name='Hat', pivot=(0, 1.74, -0.01), over=1.79, under=1.735, brim=0.125)],
    'merchant': [dict(COAT, seam='open', name='Coat', chains=10, rows=3, top=1.05, bottom=0.50, flesh=0.085), dict(HAT, name='Hat', pivot=(0, 1.75, 0), over=1.765, under=1.735, brim=0.115)],
    'farmer': [dict(COAT, seam='open', name='Coat', chains=10, rows=3, top=1.05, bottom=0.36, flesh=0.085, heavy=0.6), dict(HAT, name='Hat', pivot=(0, 1.73, -0.01), over=1.77, under=1.68, brim=0.14)],
    'cook': [dict(COAT, seam='closed', name='Skirt', chains=10, rows=3, top=0.99, bottom=0.36, flesh=0.085, heavy=0.6)],
    'townswoman': [dict(COAT, seam='closed', name='Skirt', chains=8, rows=3, top=0.98, bottom=0.10, flesh=0.075, heavy=0.7), dict(CAPE, name='Cape', chains=6, rows=1, top=1.30, bottom=1.14, flesh=0.065, share=0.5)],
    'professor': [dict(COAT, seam='apart', part=('dress', 'apron', 'plants'), name='Skirt', chains=8, rows=3, top=0.99, bottom=0.25, flesh=0.085, heavy=0.7), dict(CAPE, part=('shawl',), name='Cape', chains=6, rows=1, top=1.34, bottom=1.17, flesh=0.10, share=0.5), dict(HAT, part=('hat',), name='Hat', pivot=(0, 1.655, -0.02)),
        dict(BAG, part=('satchel',), name='Satchel', pivot=(-0.262, 1.045, 0.055), over=1.02, tip=0.20, stiff=120, drag=6), dict(BAG, part=('bundle',), name='Herbs', pivot=(-0.155, 1.03, 0.235), over=1.03, tip=0.26, stiff=90, drag=5)],
    'veteran': [dict(COAT, seam='apart', part=('coat',), name='Coat', gap=27, chains=10, rows=3, top=1.02, bottom=0.53, flesh=0.085)],
    'townsman': [dict(COAT, seam='closed', name='Tunic', chains=8, rows=1, top=0.94, bottom=0.62, flesh=0.085)],
    'guard': [dict(COAT, seam='open', name='Tunic', chains=8, rows=1, top=0.98, bottom=0.72, flesh=0.09)],
    'hunter': [dict(COAT, seam='open', name='Coat', chains=8, rows=2, top=1.00, bottom=0.55, flesh=0.08)],
    'voice': [dict(COAT, name='Shroud', chains=10, rows=4, top=1.50, bottom=0.30, flesh=0.075, stiff=12, drag=2.2, heavy=0.8), dict(SLEEVE, name='RagL', bone=('LeftArm', 'LeftForeArm'), chains=3, rows=2, flesh=0.075), dict(SLEEVE, name='RagR', bone=('RightArm', 'RightForeArm'), chains=3, rows=2, flesh=0.075)],
    'marrow': [dict(COAT, name='Gown', chains=12, rows=4, top=1.95, bottom=0.04, flesh=0.05, soft=0.05, stiff=10, drag=2.4, heavy=0.8), dict(kind='ring', parent='Spine', limb='arm', name='Hair', chains=9, rows=3, top=2.62, bottom=1.86, flesh=0.12, soft=0.06, stiff=14, drag=2.4, heavy=0.7, share=0.8),
        dict(SLEEVE, name='RagL', bone=('LeftArm', 'LeftForeArm'), chains=3, rows=2, flesh=0.10), dict(SLEEVE, name='RagR', bone=('RightArm', 'RightForeArm'), chains=3, rows=2, flesh=0.10)],
    'murmur_shroud': [dict(COAT, seam='apart', part=('robe',), name='Robe', chains=10, rows=4, top=1.04, bottom=0.27, flesh=0.075, stiff=16, drag=2.6, heavy=0.7), dict(CAPE, name='Cape', chains=8, rows=1, top=1.49, bottom=1.31, flesh=0.075, share=0.55), dict(SLEEVE, name='RagL', bone=('LeftArm', 'LeftHand'), chains=4, rows=2, flesh=0.050, part=('arm',)), dict(SLEEVE, name='RagR', bone=('RightArm', 'RightHand'), chains=4, rows=2, flesh=0.050, part=('arm',))],
    'murmur_drowned': [dict(COAT, seam='apart', part=('robe',), name='Skirt', chains=10, rows=4, top=1.02, bottom=0.26, flesh=0.070, stiff=18, drag=2.8, heavy=0.7), dict(BAG, part=('hair',), parent='neck', name='Hair', pivot=(0, 1.50, -0.055), over=1.40, tip=0.24, stiff=60, drag=5, heavy=0.6), dict(SLEEVE, name='RagL', bone=('LeftArm', 'LeftHand'), chains=3, rows=2, flesh=0.045, part=('arm',)), dict(SLEEVE, name='RagR', bone=('RightArm', 'RightHand'), chains=3, rows=2, flesh=0.045, part=('arm',))],
    'saint': [dict(COAT, name='Robe', chains=12, rows=4, top=2.42, bottom=0.05, flesh=0.13, soft=0.08, stiff=10, drag=2.6, heavy=0.8), dict(CAPE, name='Hood', chains=8, rows=1, top=3.05, bottom=2.62, flesh=0.16, soft=0.08, share=0.6, stiff=40),
        dict(SLEEVE, name='SleeveL', bone=('LeftArm', 'LeftHand'), chains=4, rows=2, flesh=0.15), dict(SLEEVE, name='SleeveR', bone=('RightArm', 'RightHand'), chains=4, rows=2, flesh=0.15)],
}

ramp = lambda x, a, b: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))


def to_segment(P, a, b):
    d = b - a; t = np.clip(((P - a) @ d) / max(d @ d, 1e-9), 0, 1); return np.linalg.norm(P - (a + t[:, None] * d), axis=1), t


class Dresser:
    def __init__(self, name, d, position, joint, weight, index):
        self.name = name; self.joints = [dict(j) for j in d['joints']]; self.at = {j['name']: np.array(j['p'], float) for j in self.joints}; self.tall = d['height']
        # Vertices that differ only in UV are one point of the cloth.
        _, first, back = np.unique(np.round(position, 5), axis=0, return_index=True, return_inverse=True)
        self.back = back.reshape(-1); self.P = position[first].astype(float); n = len(first); self.W = np.zeros((n, len(self.joints)))
        for c in range(4): np.add.at(self.W, (np.arange(n), joint[first, c]), weight[first, c])
        self.part = d['part'][first] if 'part' in d else None; F = self.back[index]; E = np.concatenate([F[:, [0, 1]], F[:, [1, 2]], F[:, [2, 0]]]); self.E = np.unique(np.sort(E[E[:, 0] != E[:, 1]], axis=1), axis=0); self.chains = []

    def of(self, s):
        """1 for the points that a row is about."""
        return np.isin(self.part, s['part']).astype(float) if self.part is not None and 'part' in s else np.ones(len(self.P))

    def share_of(self, words): return self.W[:, [i for i, j in enumerate(self.joints) if any(w in j['name'] for w in words)]].sum(1)

    def along(self, sources):
        """Distance over the surface to the nearest of the sources."""
        if not hasattr(self, 'next'):
            self.next = [[] for _ in self.P]
            for (a, b), l in zip(self.E.tolist(), np.linalg.norm(self.P[self.E[:, 0]] - self.P[self.E[:, 1]], axis=1).tolist()): self.next[a].append((b, l)); self.next[b].append((a, l))
        d = np.full(len(self.P), 9.0); q = [(0.0, int(i)) for i in sources]; d[sources] = 0
        while q:
            l, i = heapq.heappop(q)
            if l > d[i]: continue
            for k, e in self.next[i]:
                if l + e < d[k]: d[k] = l + e; heapq.heappush(q, (l + e, k))
        return d

    def cloth_share(self, s):
        """
        Tells a coat from the leg behind it, 0 on the leg and 1 on the coat, by the way over the surface and not by the
        distance to the bone: from the foot a trouser leg is reached straight, and the coat only round the crotch. A
        distance would tie a coat that lies close to the thigh to the thigh, and tear it whenever the knee comes up.
        Some skirts are closed below and have no thighs inside. There only what grows out of the bottom is a leg.
        """
        if s['seam'] == 'apart': return np.ones(len(self.P))
        way = np.full(len(self.P), 9.0)
        for side in ('Left', 'Right'):
            foot = np.flatnonzero(self.W[:, [i for i, j in enumerate(self.joints) if j['name'] in (f'{side}Foot', f'{side}ToeBase')]].sum(1) > 0.5); way = np.minimum(way, (self.along(foot) + 0.055 * self.tall) / (np.linalg.norm(self.P - self.at[f'{side}Foot'], axis=1) + 0.055 * self.tall))
        y = self.P[:, 1]; body = self.share_of(['Arm', 'Hand']) < 0.3; coat = body & (way > 1.6) & (y < s['top']) & (y > s['bottom'] - 0.05); leg = (way < 1.18) & (y < 0.72 * self.at['LeftUpLeg'][1]) & (self.near('leg') < s['flesh'] * 1.15)
        if s['seam'] == 'closed': shin = (y < s['bottom'] - 0.02 * self.tall) & (self.near('leg') < s['flesh']) & body; return ramp(self.along(np.flatnonzero(shin)), 0.015 * self.tall, 0.05 * self.tall) if shin.sum() > 20 else np.ones(len(y))
        if coat.sum() < 60 or leg.sum() < 60: raise SystemExit(f'{self.name}: the coat has no legs behind it. Use seam="closed".')
        a, b = self.along(np.flatnonzero(leg)), self.along(np.flatnonzero(coat)); return ramp(a / np.maximum(a + b, 1e-6), 0.35, 0.65)

    def near(self, limb): return np.min([to_segment(self.P, self.at[a], self.at[b])[0] for a, b in LIMBS[limb]], axis=0)

    def add(self, name, parent, p):
        self.joints.append({'name': name, 'parent': parent, 'p': [float(v) for v in p], 'q': [0.0, 0.0, 0.0, 1.0]}); self.at[name] = np.array(p, float); self.W = np.column_stack([self.W, np.zeros(len(self.P))]); return len(self.joints) - 1

    def chain(self, s, name, points, loop=None):
        """Bones from each point to the next. The last point is the free end."""
        ids, parent = [], s['parent']
        for r in range(len(points) - 1): ids.append(self.add(f'{name}_{r}', parent, points[r])); parent = f'{name}_{r}'
        self.chains.append({'group': s['name'], 'joints': [self.joints[i]['name'] for i in ids], 'tip': [float(v) for v in points[-1] - points[-2]], 'stiff': s['stiff'], 'drag': s['drag'], 'heavy': s['heavy'], 'radius': round(0.012 * self.tall, 4), 'loop': loop})
        return ids

    def lay(self, c, rows):
        """Give share c of each vertex to bones. `rows` holds (bone or None for the parent, weight of each vertex)."""
        c = np.clip(c, 0, 1); new = self.W * (1 - c)[:, None]
        for i, w in rows: new[:, i] += c * w
        # The seam between skin and cloth is evened out along the surface, so that no triangle is torn.
        band = (c > 0); e = self.E; n = len(self.P)
        for _ in range(4):
            count = np.bincount(e[:, 0], minlength=n) + np.bincount(e[:, 1], minlength=n); acc = np.zeros_like(new); np.add.at(acc, e[:, 0], new[e[:, 1]]); np.add.at(acc, e[:, 1], new[e[:, 0]]); acc /= np.maximum(count, 1)[:, None]
            new[band] = new[band] * 0.45 + acc[band] * 0.55
        self.W = new

    def rows(self, h, count):
        """Shares of the parent and of each bone in a chain for a depth h, where 1 is the length of a bone."""
        out = [np.clip(0.5 - h, 0, 1)]
        for r in range(count):
            t = h - (r + 0.5); w = np.clip(1 - np.abs(t), 0, 1)
            if r == count - 1: w = np.where(t > 0, 1, w)
            out.append(w)
        return out

    def ring(self, s):
        P = self.P; hub = self.at['Hips'] if s['parent'] == 'Hips' else self.at[s['parent']]; cx, cz = hub[0], hub[2]; n, R = s['chains'], s['rows']; top, bottom = s['top'], s['bottom']; arms = s['limb'] == 'arm'; gap = np.radians(s['gap']) if 'gap' in s else None
        ang = np.arctan2(P[:, 0] - cx, P[:, 2] - cz); rad = np.hypot(P[:, 0] - cx, P[:, 2] - cz); step = 2 * np.pi / n if gap is None else 2 * (np.pi - gap) / (n - 1); begin = gap or 0
        loose = None if arms or 'seam' not in s else self.cloth_share(s); c = (ramp(self.near(s['limb']), s['flesh'], s['flesh'] + s['soft']) if loose is None else loose) * ramp(P[:, 1], top + 0.5 * (top - bottom) / R, top - 0.3 * (top - bottom) / R)
        if arms: c *= ramp(P[:, 1], bottom - 0.12 * self.tall, bottom - 0.05 * self.tall) * (1 - self.share_of(['Hand', 'Leg', 'Hips'])) * ramp(rad, 0.03 * self.tall, 0.06 * self.tall)
        else: c *= np.clip(1 - 2 * self.share_of(['Arm', 'Hand']), 0, 1) * ramp(P[:, 1], bottom - 0.10 * self.tall, bottom - 0.02 * self.tall)
        c = c * self.of(s); use = c > 0.6; at = np.zeros((n, R + 1, 3))
        for i in range(n):
            a = begin + i * step; off = np.abs((ang - a + np.pi) % (2 * np.pi) - np.pi); last = None
            for r in range(R + 1):
                y = top + (bottom - top) * r / R
                for wide in (1, 2, 3):
                    m = use & (off < step * 0.6 * wide) & (np.abs(P[:, 1] - y) < 0.035 * self.tall * wide)
                    if m.sum() > 3: break
                q = float(np.percentile(rad[m], 60)) if m.sum() > 3 else last if last else 0.1 * self.tall; q = max(q, 0.05 * self.tall); last = q; at[i, r] = (cx + np.sin(a) * q, y, cz + np.cos(a) * q)
        ids = [self.chain(s, f"{s['name']}_{i}", at[i], loop=i) for i in range(n)]
        for i in range(n):
            # How far the cloth hangs below the end of its last bone, so that the hem and not the bone stays above the ground.
            off = np.abs((ang - begin - i * step + np.pi) % (2 * np.pi) - np.pi); m = use & (off < step) & (P[:, 1] < bottom + 0.1 * self.tall); self.chains[i - n]['below'] = round(max(0.0, bottom - float(P[m, 1].min())), 4) if m.any() and not arms else 0.0
            if gap is not None: self.chains[i - n]['open'] = True
        u = (ang / step) % n if gap is None else np.clip((ang % (2 * np.pi) - gap) / step, 0, n - 1 - 1e-6); k = np.floor(u).astype(int) % n; f = u - np.floor(u); f = f * f * (3 - 2 * f); h = self.rows((top - P[:, 1]) / (top - bottom) * R, R); parent = [j['name'] for j in self.joints].index(s['parent'])
        lay = [(parent, h[0])]
        for i in range(n):
            w = np.where(k == i, 1 - f, 0) + np.where((k + 1) % n == i, f, 0)
            for r in range(R): lay.append((ids[i][r], w * h[r + 1]))
        self.lay(c * s.get('share', 1), lay); return int((c > 0.5).sum())

    def hang(self, s):
        P = self.P; a, b = (self.at[n] for n in s['bone']); s = dict(s, parent=s['bone'][0]); side = np.sign(a[0]); elbow = f"{'Left' if side > 0 else 'Right'}ForeArm"
        d, _ = to_segment(P, a, self.at[elbow]); e, _ = to_segment(P, self.at[elbow], b) if s['bone'][1].endswith('Hand') else (d, 0); d = np.minimum(d, e); n, R = s['chains'], s['rows']
        t = np.clip((P[:, 0] - a[0]) / (b[0] - a[0]), 0, 1); along = np.where(t < 0.5, 0, 1); full = s['bone'][1].endswith('Hand'); mid = self.at[elbow]; k = (mid[0] - a[0]) / (b[0] - a[0]) if full else 1
        line = lambda t: np.where(t[:, None] < k, a + (mid - a) * (t / k)[:, None], mid + (b - mid) * ((t - k) / max(1 - k, 1e-6))[:, None]) if full else a + (b - a) * t[:, None]
        L = line(t); under = L[:, 1] - P[:, 1]; mine = self.share_of([s['bone'][0], elbow]); c = ramp(d, s['flesh'], s['flesh'] + s['soft']) * (under > 0) * (P[:, 0] * side > a[0] * side - 0.02 * self.tall) * ramp(mine, 0.2, 0.6) * self.of(s); use = c > 0.5
        if use.sum() < 12: print('   ', self.name, s['name'], 'has no loose cloth'); return 0
        ids, depth = [], []
        for i in range(n):
            q = (i + 0.5) / n if not full else 0.3 + 0.62 * i / (n - 1); m = use & (np.abs(t - q) < 0.9 / n); p = line(np.array([q]))[0]; z = float(np.median(P[m, 2])) if m.sum() > 2 else p[2]; low = float(np.percentile(under[m], 92)) if m.sum() > 2 else 0.08 * self.tall; depth.append(max(low, 0.05 * self.tall)); parent = s['bone'][0] if not full or q < k else elbow
            pts = [np.array([p[0], p[1] - depth[-1] * r / R, p[2] + (z - p[2]) * r / R]) for r in range(R + 1)]; ids.append((self.chain(dict(s, parent=parent), f"{s['name']}_{i}", pts), q, parent))
        lay = []; qs = np.array([q for _, q, _ in ids]); deep = np.interp(t, qs, depth); h = self.rows(under / deep * R, R); names = [j['name'] for j in self.joints]
        for i, (bones, q, parent) in enumerate(ids):
            w = np.interp(t, qs, np.eye(n)[i]); lay.append((names.index(parent), w * h[0]))
            for r in range(R): lay.append((bones[r], w * h[r + 1]))
        self.lay(c, lay); return int(use.sum())

    def cap(self, s):
        P = self.P; hd = self.at['Head']; pv = np.array(s['pivot'], float); pv[0] = hd[0]; pv[2] += hd[2]; rad = np.hypot(P[:, 0] - pv[0], P[:, 2] - pv[2]); c = self.of(s) if 'part' in s else np.maximum(ramp(P[:, 1], s['over'] - 0.025, s['over']), ramp(P[:, 1], s['under'] - 0.02, s['under']) * ramp(rad, s['brim'] - 0.015, s['brim'])); i = self.chain(s, s['name'], [pv, pv + [0, 0.12, 0]])[0]; self.lay(c, [(i, np.ones(len(P)))]); return int((c > 0.5).sum())

    def bag(self, s):
        pv = np.array(s['pivot'], float); c = self.of(s) * ramp(self.P[:, 1], pv[1] + 0.02, s['over']); i = self.chain(s, s['name'], [pv, pv - [0, s['tip'], 0]])[0]; self.lay(c, [(i, np.ones(len(self.P)))]); return int((c > 0.5).sum())

    def finish(self):
        """Four bones for each vertex, as Unity skins them by default."""
        W = self.W; order = np.argsort(-W, axis=1)[:, :4]; w = np.take_along_axis(W, order, 1); w = np.where(w < 0.004, 0, w); w /= w.sum(1, keepdims=True); return order[self.back].astype('u2'), w[self.back].astype('f4')


def sane(q):
    """The automatic rig gave some finger tips to a leg that was near them. Such weights stretch into threads."""
    kids = {}
    for j in q.joints: kids.setdefault(j['parent'], []).append(j['name'])
    D = np.stack([np.min([to_segment(q.P, q.at[j['name']], q.at[k])[0] for k in kids.get(j['name'], [j['name']])], axis=0) for j in q.joints], 1); least = D.min(1, keepdims=True); bad = (q.W > 0) & (D > np.maximum(3.2 * least, least + 0.10 * q.tall)); keep = np.where(bad, 0, q.W); empty = keep.sum(1) < 0.05
    keep[empty] = 0; keep[empty, D[empty].argmin(1)] = 1; q.W = keep / keep.sum(1, keepdims=True); print('   ', q.name, int(bad.any(1).sum()), 'vertices freed from far bones')


def fingers(q):
    """Three bones for each hand, so that it can close: the fingers from the knuckles, their ends, and the thumb. In a hand +Y runs along the fingers and +Z towards the thumb."""
    for side in ('Left', 'Right'):
        i = [j['name'] for j in q.joints].index(side + 'Hand'); x, y, z, w = q.joints[i]['q']; R = np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])
        o = q.at[side + 'Hand']; L = (q.P - o) @ R; own = q.W[:, i].copy(); m = own > 0.6
        if m.sum() < 60: continue
        long = np.percentile(L[m, 1], 98); knuckle, mid = 0.50 * long, 0.75 * long; thumb = (L[:, 2] > 0.17 * long) & (L[:, 1] < 0.72 * long) & (L[:, 1] > 0.12 * long); add = lambda n, p, up: q.joints.append({'name': side + n, 'parent': side + up, 'p': [float(v) for v in o + R @ np.array(p)], 'q': list(q.joints[i]['q'])}) or q.at.__setitem__(side + n, o + R @ np.array(p)) or len(q.joints) - 1
        cx = float(np.median(L[m & (np.abs(L[:, 1] - knuckle) < 0.08 * long), 0])); a = add('HandFingers', (cx, knuckle, 0), 'Hand'); b = add('HandTips', (cx, mid, 0), 'HandFingers'); c = add('HandThumb', (cx, 0.22 * long, 0.12 * long), 'Hand'); q.W = np.column_stack([q.W, np.zeros((len(q.P), 3))])
        t = np.where(thumb, ramp(L[:, 2], 0.15 * long, 0.27 * long), 0); f = (1 - t) * ramp(L[:, 1], knuckle - 0.07 * long, knuckle + 0.07 * long); e = ramp(L[:, 1], mid - 0.06 * long, mid + 0.06 * long); q.W[:, c] = own * t; q.W[:, b] = own * f * e; q.W[:, a] = own * f * (1 - e); q.W[:, i] = own * (1 - t - f)


def dress(name, d, position, joint, weight, index):
    """New joints, skin and chains for one character. Characters without a row in the table keep their own joints."""
    if name == 'hound': return d['joints'], joint, weight, []
    q = Dresser(name, d, position, joint, weight, index)
    if not name.startswith('murmur'): sane(q)  # Theirs come from fiends_shape.py, which knows a sleeve from the robe beside it.
    if name != 'warden': fingers(q)
    for s in CLOTH.get(name, []): print('   ', name, s['name'], getattr(q, s['kind'])(s), 'vertices')
    J, W = q.finish(); return q.joints, J, W, q.chains
