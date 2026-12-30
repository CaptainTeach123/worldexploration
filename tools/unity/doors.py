"""
Finds the front door of every house in its exported mesh and writes Tests/Rules/Fixtures/doors.json. The rules work the
place of a door out for themselves (Rules/Town/HouseDoor.cs), and a test compares the two, so that nobody in town ever
walks out of a wall. Run it after a change to the houses.
"""
import json
import numpy as np
import lnm

doors, files = {}, {m['name']: m for m in lnm.catalog()}
for p in json.loads((lnm.BASE / 'World/placements.json').read_text())['placements']:
    if p['kind'] != 'house': continue
    mesh = lnm.read(lnm.BASE / 'Art/Meshes' / files[p['mesh']]['file'])[1][0]; front = p['shape']['d'] / 2
    # Behind the planks hangs one dark board, a little wider than the door. Its foot is 14 cm above the street.
    q = mesh.p[(np.abs(mesh.p[:, 2] - (front - 0.35)) < 0.012) & (np.abs(mesh.p[:, 1] - 0.14) < 0.01)]
    wide = 1.9 if p['shape'].get('grand') else 1.45
    pairs = [(a + b) / 2 for a in q[:, 0] for b in q[:, 0] if abs(b - a - wide) < 0.012]
    # The mesh is in the space of Unity, where x runs the other way.
    if pairs: doors[p['id']] = round(-float(np.mean(pairs)), 3)
out = lnm.BASE.parents[1] / 'Tests/Rules/Fixtures/doors.json'
out.write_text(json.dumps(doors, indent=1, sort_keys=True) + '\n')
print(len(doors), 'doors')
