"""
Measures clipping in the exported world and fails above the limits in limits.json.
    python unity/Tools/ClipAudit/audit.py [--out folder] [--only part ...] [--pictures 30] [--jobs 2] [--no-fail]
Parts: overlaps, standing, twins, solids, growth, living, cutaway. See README.md.
"""
import os
for v in ('OMP_NUM_THREADS', 'OPENBLAS_NUM_THREADS', 'MKL_NUM_THREADS'): os.environ.setdefault(v, '1')
import argparse, collections, json, math, multiprocessing as mp, sys, time
from pathlib import Path
import numpy as np
from scipy.spatial import cKDTree
sys.path.insert(0, str(Path(__file__).resolve().parent))
import cutaway, growth, living, overlaps, scene as S, solids, standing

HERE = Path(__file__).resolve().parent
s = None
own = {}


def start():
    global s, own
    s = S.Scene(); own = collections.defaultdict(list)
    for c in s.solids: own[c[0]].append(c)


label = lambda i: i if isinstance(i, str) else f'{i.name} ({i.p[0]:.1f}, {i.p[2]:.1f})' if i is not None else ''
ref = lambda i: [i.group, i.index] if isinstance(i, S.Item) else None
row = lambda what, size, at, a, b=None, turn=0.0, **more: dict(what=what, size=round(float(size), 3), at=[round(float(v), 2) for v in at], a=label(a), b=label(b), ra=ref(a), rb=ref(b), kinds='+'.join(sorted(i.kind for i in (a, b) if isinstance(i, S.Item))), turn=round(float(turn), 2), **{k: round(v, 3) if isinstance(v, float) else v for k, v in more.items()})


# --- Parts. Each takes a share of the work, k of n, and gives rows. ----------------------------------------------------

def part_overlaps(k, n):
    out = []
    for q, (a, b) in enumerate(overlaps.candidates(s)):
        if (a.index * 7 + (b.index if b.group == 'placement' else 0)) % n != k: continue
        m = overlaps.measure(s, a, b)
        if m: out.append(row('joined' if m['joined'] else 'through', m['seam'], m['at'], m['a'], m['b'], m['turn'], area=m['area'], depth=m['depth']))
    if k == 0: out += [row('trunks', d, (a.p + b.p) / 2, a, b) for a, b, d in overlaps.trunks(s)]
    return out


def part_standing(k, n):
    out = []
    for i in s.items[k::n]:
        if i.kind in standing.HUNG or (i.kind == 'nest' and i.lo[1] > float(s.ground.height(i.p[0], i.p[2])) + 0.6):
            if i.kind in ('web', 'garland', 'banner', 'm_gargoyle', 'lid'): continue
            # What hangs has to touch something that it can hang from.
            near = np.inf
            for o in s.items:
                if o is i or not S.overlap(i, o, 0.15): continue
                p, _, _, _ = o.points(0.05, i.lo - 0.15, i.hi + 0.15); q, _, _, _ = i.points(0.05)
                if len(p) and len(q): near = min(near, float(cKDTree(p).query(q)[0].min()))
            if near > 0.13: out.append(row('hangs on nothing', min(near, 9), i.p, i))
            continue
        w = 0.3 if i.kind in ('church', 'wall', 'house', 'bridge') else 0.1; g = S.Region(s, *((i.lo + i.hi) / 2)[[0, 2]], float(np.hypot(*(i.hi - i.lo)[[0, 2]]) / 2 + 1), trees=False); r = standing.rests(s, i, g)
        if r is None: out.append(row('floating', 9, i.p, i)); continue
        p, gap, _ = r; j = int(gap.argmax()); sunk = s.ground.height(p[:, 0], p[:, 2]) - i.p[1]; q = int(sunk.argmax()); tall = i.hi[1] - i.p[1]
        if gap[j] > 0.05 and i.kind != 'bridge': out.append(row('floating', gap[j], p[j], i, share=float((gap > 0.05).mean())))
        if sunk[q] > 0.05: out.append(row('sunk', sunk[q], p[q], i, share=float((sunk > 0.05).mean()), of=float(sunk[q] / tall)))
    return out


def part_twins(k, n):
    out = []; users = collections.defaultdict(list)
    for i in s.items: users[i.name].append(i)
    names = sorted(users) + [t for t in s.tree_names if t.startswith(('rock',))]
    for name in names[k::n]:
        m = S.mesh(name); p, nn, i, j, a = standing.twin(m, 0.12 if m.area.sum() > 3000 else 0.07)
        if not len(p): continue
        # Only what the camera can see: nothing of the same mesh in the way from any of eight sides.
        ok = np.zeros(len(p), bool)
        for t in range(8): v = np.array([math.sin(t * .7854) * math.cos(S.CAM), math.sin(S.CAM), math.cos(t * .7854) * math.cos(S.CAM)]); q, _ = m.body.hit(p + nn * 0.02, v, 24); ok |= (q < 0) & (nn @ v > 0.05)
        by = collections.defaultdict(float); where = {}
        for x, y, w, at in zip(m.mat[i[ok]], m.mat[j[ok]], a[ok], p[ok]):
            key = '/'.join(sorted((x, y))); by[key] += w; where.setdefault(key, []).append(at)
        exact = collections.defaultdict(float); p, _, i, j, a = standing.twin(m, 0.12 if m.area.sum() > 3000 else 0.07, 0.0)
        for x, y, w in zip(m.mat[i], m.mat[j], a): exact['/'.join(sorted((x, y)))] += w
        for key, w in by.items():
            if w > 0.05: u = users.get(name) or [S.Item(0, name, name, (0, 0, 0), 0, 1)]; out.append(row('twin', w, u[0].out(np.median(where[key], 0)[None])[0], u[0], materials=key, exact=round(min(w, exact[key]), 2), times=len(u)))
    cand = [(a, b) for q, a in enumerate(s.items) for b in s.items[q + 1:] if S.overlap(a, b, -0.001)]
    for a, b in cand[k::n]:
        r = standing.between(a, b)
        if r and r[2].sum() > 0.05: g = S.Region(s, *r[0].mean(0)[[0, 2]], 14); share, turn, _ = S.seen(g, r[0] + r[1] * 0.004, r[1]); w = r[2].sum() * share; w > 0.05 and out.append(row('coplanar', w, r[0].mean(0), a, b, turn))
    for i in s.items[k::n]:
        w, at = standing.on_ground(s, i)
        if w > 0.05: out.append(row('in the ground', w, at, i))
    return out


def part_solids(k, n):
    out = []; rooms = {tuple(np.round(i.p[[0, 2]], 2)): i for i in s.items if i.kind == 'shoproom'}
    for i in s.items[k::n]:
        if i.kind in ('garland', 'banner') or i.lo[1] > i.p[1] + 2.2: continue
        c = solids.clips(s, i); mine = own.get(i.index, [])
        if c['deep'] > 0.1 and c['area'] > 0.02: out.append(row('stands in', c['deep'], c['at'], i, area=c['area'], sheet=c['sheet'], solids=len(mine)))
        if c['feet_area'] > 0.05: out.append(row('feet in', c['feet'], i.p, i, area=c['feet_area'], solids=len(mine)))
        if mine and i.kind != 'shoproom':
            w, mean, at = solids.juts(s, i, mine, room=rooms.get(tuple(np.round(i.p[[0, 2]], 2))))
            if w > 0.15: out.append(row('invisible wall', w, at, i, mean=mean))
    if k == 0:
        for q, name in enumerate(s.tree_names):
            kind = name.rsplit('_', 1)[0]; m = S.mesh(name); c = s.tree_solids.get(kind); p = m.points(0.05, m.lo, np.array([m.hi[0], 1.8, m.hi[2]]))[0]; p = p[p[:, 1] > solids.STEP + 0.12]; r = np.hypot(p[:, 0], p[:, 2]); have = c['radius'] if c else 0; a = np.floor(np.arctan2(p[:, 2], p[:, 0]) / 6.2832 * 24).astype(int) % 24; ring = np.array([r[a == t].max() if (a == t).any() else 0 for t in range(24)])
            out.append(row('trunk', max(0, ring.max() - have), (0, 0, 0), name, solid=float(have), widest=float(ring.max()), narrowest=float(ring.min()), outside=float((r > have + 0.1).mean()), number=int((s.trees['mesh'] == q).sum())))
    return out


def part_growth(k, n):
    if k: return []
    out = []; hang, road = growth.trees(s); out += [row('tree hangs', g, s.trees['p'][i], s.tree(i)) for i, g in hang]; out += [row('tree in the road', d, s.trees['p'][i], s.tree(i)) for i, d in road]
    g = growth.plants(s); out += [row('plant off the ground', abs(v), (0, 0, 0), t, number=k2) for t, k2, v in g['air']]
    for q, l in g['inside'].items(): i = s.items[q]; big = [v for v in l if v[4] > 0.12]; out += [row('plants in', len(big), big[0][3], i, plants=dict(collections.Counter(v[2] for v in big)))] if big else []
    out += [row('plant on the track', 1, p, f'{kind} {t}:{q}') for t, q, kind, p in g['way']]; return out


def part_living(k, n):
    if k == 0: return [row('no room for', d['deep'], d['at'], d['item'], None, name=d['name']) for d in living.standing(s)] + [row('beast', b['clipped'], (0, 0, 0), b['name'], creature=b['creature'], open=b['open'], worst=b['worst'], whole=b['whole']) for b in living.beasts(s)]
    if k == 1 or n == 1: return [row('walks through', w['clipped'], w['at'], w['name'], stuck=w['stuck'], room=w['room'], by=[[label(i), c, round(d, 2)] for i, c, d in w['by']]) for w in living.walks(s)]
    return []


def part_cutaway(k, n):
    out = []
    for p in (cutaway.places(s) + cutaway.beside(s) + cutaway.indoors(s))[k::n]: r = cutaway.measure(s, p); out.append(row('hidden beside' if p[0].startswith('beside') else 'hidden in a shop' if p[0].startswith('room') else 'hidden', r['hidden'], r['at'], p[0], None, math.radians(r['turn']), before=r['before'], by=label(r['by']) if r['by'] is not None else ''))
    for place, turn, d in [(p, t, d) for p in cutaway.VIEWS for t in (315, 135, 180, 90) for d in (18, 26)][k::n]:
        for c in cutaway.scraps(s, place, turn, d): out.append(row('scrap', c['size'], c['at'], place[0], None, math.radians(turn), of=', '.join(c['items']), distance=d))
    rooms = {'room ' + r.key: r for r in cutaway.cut.rooms()}
    for place, turn, d in cutaway.shops()[k::n]:
        for c in cutaway.scraps(s, place, turn, d): out.append(row('scrap in a shop', c['size'], c['at'], place[0], None, math.radians(turn), of=', '.join(c['items']), distance=d))
        share, by = cutaway.overlooks(s, rooms[place[0]], turn, d); out.append(row('room hidden', share, (place[1], rooms[place[0]].floor, place[2]), place[0], by, math.radians(turn), distance=d))
    return out


PARTS = {k[5:]: v for k, v in list(globals().items()) if k.startswith('part_')}
def work(job): t = time.time(); r = PARTS[job[0]](*job[1:]); print(f'  {job[0]} {job[1] + 1}/{job[2]} {time.time() - t:.0f} s', file=sys.stderr, flush=True); return job[0], r


def numbers(rows):
    """What limits.json holds limits for."""
    w = lambda what, f=lambda r: True: [r for r in rows if r['what'] == what and f(r)]; q = {}
    t = w('through', lambda r: r['size'] > 0.1 and r['depth'] > 0.05 and r['kinds'] != 'house+house'); rows_ = w('through', lambda r: r['kinds'] == 'house+house')
    q['pairs of things through one another, with a visible seam above 10 cm'] = len(t)
    q['visible seam of those in metres'] = round(sum(r['size'] for r in t), 1)
    q['seam between neighbouring houses in metres'] = round(sum(r['size'] for r in rows_), 1)
    q['trunks and rocks through one another within 30 m of the road'] = len(w('trunks'))
    q['things floating by more than 5 cm'] = len(w('floating')); q['worst floating in metres'] = max([r['size'] for r in w('floating')] or [0])
    q['things that hang on nothing'] = len(w('hangs on nothing'))
    q['things sunk by more than half a metre or half their height'] = len(w('sunk', lambda r: r['size'] > 0.5 or r['of'] > 0.5))
    q['visible flicker within meshes in square metres, all placements'] = round(sum(r['size'] * r['times'] for r in w('twin')), 1)
    q['of that within a fifth of a millimetre, where a depth buffer cannot tell them apart'] = round(sum(r['exact'] * r['times'] for r in w('twin')), 1)
    q['pairs of things with a flickering face'] = len(w('coplanar')); q['things with a face in the ground'] = len(w('in the ground'))
    q['things that a body can stand in by more than 15 cm'] = len(w('stands in', lambda r: r['size'] > 0.15 and r['area'] > 0.05))
    q['things whose solid reaches more than 15 cm past them'] = len(w('invisible wall'))
    q['trees near the road that hang by more than 5 cm'] = len(w('tree hangs')); q['trees in the road'] = len(w('tree in the road'))
    q['plants with their root in a thing or building'] = int(sum(r['size'] for r in w('plants in'))); q['tall plants on the track'] = len(w('plant on the track'))
    q['places of people, clues and gathering without room'] = len(w('no room for')); q['townsfolk who walk through things on more than 2% of their ground'] = len(w('walks through', lambda r: r['size'] > 0.02)); q['townsfolk who cannot walk'] = len(w('walks through', lambda r: r['stuck'] or r['room'] < 0.15))
    q['of 200 places, those where half of the player can be hidden'] = len(w('hidden', lambda r: r['size'] > 0.45)); q['places close by bridges, stairs, piers and saints where half of him can be hidden'] = len(w('hidden beside', lambda r: r['size'] > 0.45)); q['places in the rooms of the shops where half of him can be hidden'] = len(w('hidden in a shop', lambda r: r['size'] > 0.45)); q['pieces that the cutaway leaves in the air, in 96 views of the city'] = len(w('scrap')); q['pieces that it leaves in the air, in 96 views of the rooms of the shops'] = len(w('scrap in a shop')); q['views of the rooms of the shops, of 96, where things outside hide more than 5% of the room'] = len(w('room hidden', lambda r: r['size'] > 0.05)); return q


def main():
    a = argparse.ArgumentParser(); a.add_argument('--out', default=str(S.ROOT / 'unity/Tools/ClipAudit/out')); a.add_argument('--only', nargs='*'); a.add_argument('--pictures', type=int, default=0); a.add_argument('--jobs', type=int, default=2); a.add_argument('--no-fail', action='store_true'); a = a.parse_args(); out = Path(a.out); out.mkdir(parents=True, exist_ok=True)
    shares = {'overlaps': 8, 'standing': 4, 'twins': 4, 'solids': 6, 'growth': 1, 'living': 2, 'cutaway': 6}; jobs = [(p, k, n) for p, n in shares.items() if not a.only or p in a.only for k in range(n)]; rows = {}
    with mp.get_context('fork' if 'fork' in mp.get_all_start_methods() else 'spawn').Pool(a.jobs, start, maxtasksperchild=3) as pool:
        for p, r in pool.imap_unordered(work, jobs): rows.setdefault(p, []).extend(r)
    for p, r in rows.items(): r.sort(key=lambda r: (r['what'], -r['size'], r['a'], r['b'])); (out / f'{p}.json').write_text('[\n' + ',\n'.join(json.dumps(x, ensure_ascii=False) for x in r) + '\n]\n')
    every = [r for p in shares if (out / f'{p}.json').exists() for r in json.loads((out / f'{p}.json').read_text())]; q = numbers(every); f = HERE / 'limits.json'; limits = json.loads(f.read_text()) if f.exists() else {}; bad = 0
    for k, v in q.items(): over = k in limits and v > limits[k]; bad += over; print(f"{'OVER ' if over else '     '}{v:>9}  {'(limit ' + str(limits[k]) + ')' if k in limits else ''}  {k}")
    (out / 'numbers.json').write_text(json.dumps(q, indent=1) + '\n')
    if a.pictures: import pictures; pictures.make(every, a.pictures, out)
    sys.exit(1 if bad and not a.no_fail else 0)


if __name__ == '__main__': main()
