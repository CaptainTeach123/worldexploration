"""
Counts what the camera of the game would draw at the densest places, from the exported files, and holds it against the budget.
    python tools/unity/detail/budget.py [--json file]
Everything is an upper estimate at the widest zoom (28 m) and the worst of four turns: what is in the frustum, at the level of
detail that Editor/World/PrefabStep.cs gives it. Goods, doors and flaps that Game/Detail/ShopWorld.cs puts there are counted, and
in the city a fixed allowance for people. Nothing here has been measured on a graphics card.

  drawn        triangles of the picture itself                 draws   mesh and material pairs, which the GPU Resident Drawer turns into calls
  sun          triangles in the two cascades of sun or moon    lamps   triangles that the shadow maps of the street lamps cost in every frame
  once         triangles that one lamp costs when it comes near, spread over nothing and paid a single time
  overdraw     how often cards of leaves cover the picture on average: their area, seen from the camera, over that of the picture
"""
import json, math, os, re, sys, zlib
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
import lnm
from lnm import BASE

CAT = {c['name']: c for c in lnm.catalog()}; MATS = lnm.materials()['materials']; read = lambda f: json.loads((BASE / 'World' / f).read_text())
P = read('placements.json')['placements']; I = read('instances.json'); L = read('lights.json')['lights']; W = read('world.json'); T = W['terrain']; M = read('marks.json')['marks']
TREES = np.fromfile(BASE / 'World/trees.bytes', dtype=[('p', '<f4', 3), ('yaw', '<f4'), ('s', '<f4'), ('h', '<f4'), ('mesh', '<u2'), ('tint', '<u2')])
DIST, PITCH, HALF, ASPECT = 28, math.radians(42), math.tan(math.radians(13)), 16 / 9
# Game/World/PlantField.cs, LampField.cs, NightQuality.cs and Atmosphere.cs hold the same numbers.
PLANT_NEAR, PLANT_END, SHADE, LAMPS, LAMP_REACH = 26, 46, 30, 7, 42; CASCADE = math.ceil((DIST * 1.55 + 12) / 10) * 10
BUDGET = dict(drawn=3_000_000, draws=1500, lamps=6, memory=5000)
road = W['road']; at = lambda s: tuple(road['points'][int(s / road['spacing'])][::2]); place = {p['id']: tuple(p['position'][::2]) for p in W['places']}
# The most that the crowd and those with names cost at one place, by docs/streets/life.md: triangles in the picture, in the shadow of the
# sun with both cascades, and draws of 32 bodies with cloth and gear, which nobody has counted yet.
CROWD = dict(drawn=170_000, sun=440_000, draws=128)
PLACES = {'The square': (5, -12), 'In the tavern': (31.4, -17.8), 'Main street, north': (0, -84), 'Main street, south': (0, -46), 'West street': (62, -3), 'East street': (-60, -3), 'South row': (0, 95), 'Burial garden': (-39, 54), "Paupers' field": (-38, -74), 'Forest road': at(2080), 'Toll bridge': (-48, -2072), 'Stones': place['stones'], 'Ruined chapel': place['chapel'], 'Last-Light Shrine': place['lastlight'], 'Caravan camp': place['caravan'], "Saint Veyr's": (-40, -4764)}
def furniture():
    """What ShopWorld.cs puts into each shop while somebody is within 27 metres: goods, leaves of doors, flaps, and what swings. Its lights throw no shadow."""
    text = (BASE / 'Rules/Trade/Shops.cs').read_text(encoding='utf-8-sig'); names = {}; out = []
    for kind, body in re.findall(r'\[\]\[\] (Common|Rare) =\s*\{(.*?)\};', text, re.S): names[kind] = [[w.lower() for w in re.findall(r'(?:ItemId|WeaponId)\.(\w+)', l)] for l in re.findall(r'new Goods\[\] \{([^}]*)\}', body)]
    order = re.findall(r'\w+', re.search(r'enum ShopId\s*\{([^}]*)\}', ''.join(f.read_text(encoding='utf-8-sig') for f in (BASE / 'Rules/Trade').glob('*.cs')))[1])
    for s in read('shops.json')['shops']:
        k = order.index(s['shop']); goods = names['Common'][k] + names['Rare'][k]; things = [(f'ware_{n}' if f'ware_{n}' in CAT else n, q['position'], q.get('scale', 1), q['yaw']) for q in s['slots'] if 0 <= q['n'] < len(goods) for n in [goods[q['n']]]] + [(q['part'], q['position'], 1, 0) for q in s['swings']] + [('shopwheel', s['middle'], 1, 0)] * (s['key'] == 'chandler')
        if not s.get('isOpen'): things += [(f"shopleaf_{s['key']}_{e}", s['door'][d], 1, 0) for e, d in (('l', 'left'), ('r', 'right'))] + [(f"shop{e}_{s['key']}", s['flaps'][e], 1, 0) for e in ('low', 'high') if s['flaps']['hasWindow']]
        out.append((s['middle'], [t for t in things if t[0] in CAT]))
    return out


SHOPS = furniture(); leaf = {n for n, d in MATS.items() if d['kind'] == 'foliage'}; cards = {}


def leaves(name, level):
    """Middle, normal and area of every triangle of leaves in a mesh."""
    if (name, level) not in cards:
        m = lnm.read(BASE / 'Art/Meshes' / CAT[name]['file'])[1][level]; out = [np.zeros((0, 6))]
        for p in m.parts:
            if p['material'] in leaf: t = m.p[m.i[p['indexStart'] // 3:(p['indexStart'] + p['indexCount']) // 3]]; out.append(np.column_stack([t.mean(1), np.cross(t[:, 1] - t[:, 0], t[:, 2] - t[:, 0]) / 2]))
        cards[name, level] = np.concatenate(out)
    return cards[name, level]


def covers(name, level, p, yaw, s, eye, fwd, right, up):
    """The share of the picture that the leaves of one plant would cover if they lay side by side."""
    c = leaves(name, level); a = math.radians(yaw); u, v = math.cos(a), math.sin(a); r = np.array([[u, 0, v], [0, 1, 0], [-v, 0, u]]); q = c[:, :3] @ r.T * s + p - eye; z = q @ fwd; k = (z > 0.3) & (np.abs(q @ right) < z * HALF * ASPECT) & (np.abs(q @ up) < z * HALF); q, z = q[k], z[k]; n = c[k, 3:] @ r.T * s * s; d = np.linalg.norm(q, axis=1)
    return float((np.abs((n * q).sum(1)) / d ** 3 / (z / d) ** 3).sum() / (4 * HALF * HALF * ASPECT)) if len(z) else 0.0


def ground(x, z):
    k = int((x - T['origin'][0]) // T['tile']), int((z - T['origin'][1]) // T['tile']); h = np.memmap(BASE / 'World' / f'Terrain/height_{k[0]}_{k[1]:02}.bytes', '<u2').reshape(T['tile'] + 1, -1); return h[int(z - T['origin'][1] - k[1] * T['tile']), int(x - T['origin'][0] - k[0] * T['tile'])] / 65535 * T['heightSpan'] + T['heightBase']


def plants(x, z, r):
    out = []
    for kx in {int((x + d - T['origin'][0]) // T['tile']) for d in (-r, r)}:
        for kz in {int((z + d - T['origin'][1]) // T['tile']) for d in (-r, r)}:
            f = BASE / 'World' / f'Undergrowth/plants_{kx}_{kz:02}.bytes'
            if not f.exists(): continue
            d = zlib.decompress(f.read_bytes(), -15); n = len(d) // 14; u = np.frombuffer(d[:10 * n], '<u2').reshape(5, n).astype('f8'); ms = np.frombuffer(d[12 * n:13 * n], 'u1'); px = T['origin'][0] + (kx + u[0] / 65535) * T['tile']; pz = T['origin'][1] + (kz + u[2] / 65535) * T['tile']; y = u[1] / 65535 * T['heightSpan'] + T['heightBase']; k = np.hypot(px - x, pz - z) < r; out.append((px[k], y[k], pz[k], u[4][k] / 1000, ms[k]))
    return [np.concatenate(c) for c in zip(*out)] if out else [np.zeros(0)] * 4 + [np.zeros(0, int)]


def count(fx, fz):
    y0 = ground(fx, fz); worst = None; near = [(p['mesh'], p['position'], p['scale'], p['yaw']) for p in P if math.hypot(p['position'][0] - fx, p['position'][2] - fz) < 95] + [(I['trees']['meshes'][t['mesh']], [float(v) for v in t['p']], float(t['s']), float(t['yaw'])) for t in TREES[np.hypot(TREES['p'][:, 0] - fx, TREES['p'][:, 2] - fz) < 84]] + [t for m, things in SHOPS if math.hypot(m[0] - fx, m[2] - fz) < 27 for t in things]; px, py, pz, ps, pm = plants(fx, fz, PLANT_END + 6); small = I['undergrowth']['meshes']
    lit = sorted((math.dist(l['position'], (fx, y0, fz)), i) for i, l in enumerate(L)); lit = [L[i] for d, i in lit if d < LAMP_REACH][:LAMPS]
    for turn in (-45, 45, 135, 225):
        a = math.radians(turn); back = np.array([math.sin(a) * math.cos(PITCH), math.sin(PITCH), math.cos(a) * math.cos(PITCH)]); fwd = -back; right = np.cross([0, 1, 0], fwd); right /= np.linalg.norm(right); up = np.cross(fwd, right); eye = np.array([fx, y0 + 1, fz]) + back * DIST; o = dict(drawn=0, draws=set(), sun=0, lampsBefore=0, once=0, cards=0.0, objects=0)
        def seen(q, r): v = q - eye; z = v @ fwd; return z + r > 0 and abs(v @ right) < z * HALF * ASPECT + r and abs(v @ up) < z * HALF + r
        for name, p, s, turned in near:
            c = CAT[name]; big = max(c['size']) * s; q = np.array([p[0], p[1] + c['size'][1] * s / 2, p[2]]); d = float(np.linalg.norm(q - eye)); tree = c['group'] == 'Trees'; k = next((i for i, l in enumerate(c['lods']) if d < l['until'] * (1.7 if tree and i < len(c['lods']) - 1 else 1) * max(s, 0.6) + big * 0.3), None)
            if k is None: continue
            t = c['lods'][k]['triangles']; flat = math.hypot(p[0] - fx, p[2] - fz)
            # Both cascades where they overlap, and only what is large enough to be a caster.
            if flat < CASCADE * 0.62 + big / 2:
                f = 1.35 if flat < CASCADE * 0.46 else 1; o['sunBefore'] = o.get('sunBefore', 0) + t * f
                # The crown of a near tree throws the shadow of its next level.
                o['sun'] += (c['lods'][1]['triangles'] if tree and k == 0 and c['kind'] != 'rock' else t) * f
            for l in lit:
                far = math.dist(l['position'], q) - big / 2
                if far < l['radius'] * 1.15: o['lampsBefore'] += t * (1.6 if far > 2 else 3); o['once'] += t * (1.6 if far > 2 else 3)
            if seen(q, big * 0.55): o['drawn'] += t; o['objects'] += 1; o['draws'] |= {(name, k, m) for m in c['materials']}; o['cards'] += covers(name, k, np.array(p), turned, s, eye, fwd, right, up) if leaf & set(c['materials']) else 0
        plantsDrawn = plantsLamp = plantsShade = 0
        for i in range(len(px)):
            name = small[pm[i]]; c = CAT[name]; q = np.array([px[i], py[i], pz[i]]); f = math.hypot(px[i] - fx, pz[i] - fz)
            if f > PLANT_END or not seen(q, 3.5): continue
            k = 0 if f < PLANT_NEAR else len(c['lods']) - 1; t = c['lods'][k]['triangles']; far = c['lods'][-1]['triangles']; cast = c['size'][1] > 0.12
            plantsDrawn += t; o['draws'] |= {(name, k, m) for m in c['materials']}
            if seen(q, 0.9): o['cards'] += covers(name, k, q, 0, ps[i], eye, fwd, right, up)
            if cast:
                o.setdefault('shadeBefore', 0); o['shadeBefore'] += t * 1.35; o['shadeNow'] = o.get('shadeNow', 0) + (far * 1.35 if f < SHADE else 0)
        # All plants of one kind are culled as one box, so each lamp drew all of them for all of its faces.
        o['plants'] = plantsDrawn; o['drawn'] += plantsDrawn; o['lampPlants'] = o.get('shadeBefore', 0) / 1.35 * 6 * len(lit)
        o['overdraw'] = o['cards']; o['draws'] = len(o['draws']); folk = max(abs(fx), abs(fz)) < 118; o['drawn'] += CROWD['drawn'] * folk; o['draws'] += CROWD['draws'] * folk; o['sun'] += CROWD['sun'] * folk; o['lamps'] = len(lit)
        o['sunBefore'] = o.get('sunBefore', 0) + o.get('shadeBefore', 0); o['sun'] += o.get('shadeNow', 0); total = o['drawn'] + o['sunBefore'] + o['lampsBefore'] + o['lampPlants']
        if worst is None or total > worst['total']: worst = dict(o, total=total)
    return worst


if __name__ == '__main__':
    rows = {n: count(*p) for n, p in PLACES.items()}; k = lambda v: f'{v / 1000:,.0f}'
    print(f"{'thousands of triangles':20}{'drawn':>8}{'plants':>8}{'sun':>8}{'was':>8}{'lamps':>8}{'was':>9}{'once':>8}{'draws':>7}{'lamps lit':>10}{'overdraw':>9}{'stains':>7}")
    for n, r in sorted(rows.items(), key=lambda r: -r[1]['total']):
        x, z = PLACES[n]; print(f"{n:20}{k(r['drawn']):>10}{k(r['plants']):>8}{k(r['sun']):>8}{k(r['sunBefore']):>8}{0:>8}{k(r['lampsBefore'] + r['lampPlants']):>9}{k(r['once'] / max(1, r['lamps'])):>8}{r['draws']:>7}{r['lamps']:>10}{r['overdraw']:>9.2f}{sum(math.hypot(m['position'][0] - x, m['position'][2] - z) < 30 for m in M):>7}")
    def mb(l): return sum((v['vertices'] * 48 + v['triangles'] * (12 if v['vertices'] > 65535 else 6)) for c in l for v in c['lods']) / 1e6
    from PIL import Image
    pics = 0
    for f in (BASE / 'Art/Textures').rglob('*'):
        if f.suffix in ('.jpg', '.png') and not f.stem.endswith('_height'): w, h = Image.open(f).size; pics += w * h * 4 / 3 / 1e6 if f.stem != 'noise' else w * h * 4 / 1e6
    land = (T['columns'] * T['rows'] * 512 * 512 * 4 + len(road.get('tiles', [])) * 512 * 512) / 1e6
    # Colour, depth, motion, five surfaces and history at 1707 x 960, and the last picture at 2560 x 1440.
    small, full = 1707 * 960 / 1e6, 2560 * 1440 / 1e6; targets = small * (4 * 9 + 8 * 4) * 1.5 + full * 8 * 5; shadows = (4096 * 4096 * 2 * 2 + 4096 * 4096 * 4 * 2) / 1e6
    total = mb(CAT.values()) + pics + land + targets + shadows
    print(f"\nVideo memory in MB, if every mesh and every picture lay there at once: meshes {mb(CAT.values()):.0f}, pictures {pics:.0f} (BC7), ground weights {land:.0f}, targets about {targets:.0f}, shadow maps {shadows:.0f}. Together {total:.0f} of {BUDGET['memory']}.")
    over = [f'{n}: {q} {r[q]:,} of {BUDGET[q]:,}' for n, r in rows.items() for q in ('drawn', 'draws') if r[q] > BUDGET[q]]; print('Over the budget: ' + '; '.join(over) if over else 'Every place is within the budget of 3 million triangles and 1,500 draws.')
    if '--json' in sys.argv: open(sys.argv[sys.argv.index('--json') + 1], 'w').write(json.dumps(dict(rows=rows, memory=total), indent=1, default=float))
    sys.exit(bool(over))
