"""
Finds in the exported meshes what moves in the town, and writes World/town.json: the panes on the ground floor of every house,
its door, and what lies on the counter of every stall. The meshes themselves stay whole: the game hangs boards, a door leaf
and a cover before them (Game/Play/Stage/TownParts.cs). Run it after a change to houses or stalls:

    python3 tools/unity/town-parts.py
"""
import json
import numpy as np
import lnm

FILES = {m['name']: m for m in lnm.catalog()}
PLACES = json.loads((lnm.BASE / 'World/placements.json').read_text())['placements']
OPEN = {h['id'] for h in json.loads((lnm.BASE / 'World/detail.json').read_text())['homes'] if h.get('open')}


def nearest(mesh):
    return lnm.read(lnm.BASE / 'Art/Meshes' / FILES[mesh]['file'])[1][0]


def panes(m):
    """
    Boxes [x, y, width, height, z] of the windows of the ground floor that face the street, in the space of the mesh. The
    floors above keep their panes free: a town in which no window shines at night would be a town without people.
    """
    boxes = []
    for part in m.parts:
        if part['material'] != 'pane': continue
        tri = m.i[part['indexStart'] // 3:(part['indexStart'] + part['indexCount']) // 3]
        if tri.size and tri.max() < part['vertexStart']: tri = tri + part['vertexStart']
        front = tri[m.n[tri[:, 0], 2] > 0.95]
        for t in front:
            p = m.p[t]; boxes.append([p[:, 0].min(), p[:, 1].min(), p[:, 0].max(), p[:, 1].max(), p[:, 2].mean()])
    # Panes between the bars of one window belong together.
    merged = True
    while merged:
        merged = False
        for i in range(len(boxes)):
            for j in range(len(boxes) - 1, i, -1):
                a, b = boxes[i], boxes[j]
                if abs(a[4] - b[4]) < 0.03 and a[0] - 0.16 < b[2] and b[0] - 0.16 < a[2] and a[1] - 0.2 < b[3] and b[1] - 0.2 < a[3]:
                    boxes[i] = [min(a[0], b[0]), min(a[1], b[1]), max(a[2], b[2]), max(a[3], b[3]), (a[4] + b[4]) / 2]; boxes.pop(j); merged = True
    out = [[(b[0] + b[2]) / 2, b[1], b[2] - b[0], b[3] - b[1], b[4]] for b in boxes]
    return sorted([[round(float(v), 3) for v in b] for b in out if 0.35 < b[2] < 2.4 and 0.6 < b[3] < 3 and b[1] < 3 and b[4] > 0], key=lambda b: (b[1], b[0]))


def spread(m, across=13, deep=7):
    """The heights of what lies on a counter, so that a cloth can be laid over it."""
    low = m.p[(m.p[:, 1] > 0.75) & (m.p[:, 1] < 1.5)]
    x0, x1 = np.percentile(low[:, 0], [1, 99]) + [-0.03, 0.03]; z0, z1 = np.percentile(low[:, 2], [2, 98]) + [-0.07, 0.07]
    h = np.zeros((deep, across)); rx, rz = (x1 - x0) / (across - 1), (z1 - z0) / (deep - 1)
    # Whatever stands higher than its surroundings by itself is a post, and the cloth hangs beside it.
    for j in range(deep):
        for i in range(across):
            q = low[(np.abs(low[:, 0] - (x0 + i * rx)) < rx * 0.75) & (np.abs(low[:, 2] - (z0 + j * rz)) < rz * 0.75)]
            h[j, i] = np.percentile(q[:, 1], 92) if len(q) > 3 else 0.9
    h = np.minimum(h, np.median(h) + 0.32)
    for _ in range(2):
        g = np.pad(h, 1, mode='edge'); h = np.maximum(h, (g[1:-1, :-2] + g[1:-1, 2:] + g[:-2, 1:-1] + g[2:, 1:-1]) / 4)
    return {'x0': round(float(x0), 3), 'x1': round(float(x1), 3), 'z0': round(float(z0), 3), 'z1': round(float(z1), 3), 'across': across, 'deep': deep, 'heights': [round(float(v) + 0.065, 3) for v in h.ravel()]}


houses, stalls, cache = [], [], {}
for p in PLACES:
    if p['kind'] == 'house':
        s, front = p['shape'], p['shape']['d'] / 2
        m = cache.get(p['mesh']) or cache.setdefault(p['mesh'], nearest(p['mesh']))
        grand = bool(s.get('grand'))
        houses.append({'id': p['id'], 'panes': [v for b in panes(m) for v in b],
                       'doorWidth': 1.7 if grand else 1.25, 'doorHeight': 3.0 if grand else 2.45, 'doorDepth': round(front - 0.3, 4), 'isOpen': p['id'] in OPEN})
    elif p['kind'] in ('stall', 'm_stallfood', 'm_stallcloth'):
        stalls.append({'id': p['id'], **spread(nearest(p['mesh']))})
out = lnm.BASE / 'World/town.json'
out.write_text(json.dumps({'version': 1, 'houses': houses, 'stalls': stalls}, separators=(',', ':')) + '\n')
n = [len(h['panes']) // 5 for h in houses]
print(len(houses), 'houses with', sum(n), 'windows, at least', min(n), 'and at most', max(n), 'and', len(stalls), 'stalls,', out.stat().st_size // 1024, 'KiB')
