"""
Finds the front door of every house in its exported mesh and writes Tests/Rules/Fixtures/doors.json. The rules work the
place of a door out for themselves (Rules/Town/HouseDoor.cs), and a test compares the two, so that nobody in town ever
walks out of a wall. Run it after a change to the houses.
"""
import json
import numpy as np
import lnm

doors, files = {}, {m['name']: m for m in lnm.catalog()}
# The front of a shop is built anew round the place of the old door, which tools/unity/shops/shops.ts names.
shops = {s['house']: s['door']['x'] for s in json.loads((lnm.BASE / 'World/shops.json').read_text())['shops']}
for p in json.loads((lnm.BASE / 'World/placements.json').read_text())['placements']:
    if p['kind'] != 'house': continue
    if p['id'] in shops: doors[p['id']] = shops[p['id']]; continue
    mesh = lnm.read(lnm.BASE / 'Art/Meshes' / files[p['mesh']]['file'])[1][0]; front = p['shape']['d'] / 2
    sill = {}
    for part in mesh.parts:
        t = mesh.i[part['indexStart'] // 3:(part['indexStart'] + part['indexCount']) // 3]
        if t.max() < part['vertexStart']: t = t + part['vertexStart']
        q = mesh.p[np.unique(t)]; q = q[(np.abs(q[:, 2] - (front - 0.35)) < 0.012) & (np.abs(q[:, 1] - 0.14) < 0.01)]
        if len(q): sill[part['material']] = q[:, 0]
    # Behind the planks hangs one dark board, a little wider than the door. Its foot is 14 cm above the street.
    wide = 1.9 if p['shape'].get('grand') else 1.45; dark = sill.get('dark', [])
    pairs = [(a + b) / 2 for a in dark for b in dark if abs(b - a - wide) < 0.012]
    # A door that stands open has a room behind it instead, as wide to the left as to the right. Its floor boards must not be asked.
    if not pairs and 'plaster' in sill: pairs = [(sill['plaster'].min() + sill['plaster'].max()) / 2]
    # The mesh is in the space of Unity, where x runs the other way.
    if pairs: doors[p['id']] = round(-float(np.mean(pairs)), 3)
out = lnm.BASE.parents[1] / 'Tests/Rules/Fixtures/doors.json'
out.write_text(json.dumps(doors, indent=1, sort_keys=True) + '\n')
print(len(doors), 'doors')
