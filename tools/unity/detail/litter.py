"""Tells the rules what small things lie about in the city, so that townspeople walk round them.

They have no solids, because a player may step over them. Run it after every export of placements.json:
    python3 tools/unity/detail/litter.py
unity/Tests/Day/DetailTests.cs fails when it was forgotten.
"""
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3] / 'unity/Assets/LongNight'
KINDS = {'clutch', 'offering', 'shoes', 'toy', 'dropped', 'nest', 'oilcan', 'bushel', 'tools', 'bones', 'vermin', 'exvoto', 'physician', 'rubbish', 'circle'}
CITY, GROUND = 116, 24

sizes = {m['name']: m for m in json.loads((ROOT / 'Art/Meshes/catalog.json').read_text())['meshes']}
rows = []
for p in json.loads((ROOT / 'World/placements.json').read_text())['placements']:
    x, y, z = p['position']
    if p['kind'] not in KINDS or x * x + z * z > CITY * CITY: continue
    m, s = sizes[p['mesh']], p['scale']
    # What lies on a wall, a cart or a table is in nobody's way.
    if y - GROUND + (m['centre'][1] - m['size'][1] / 2) * s > 0.4: continue
    # Unity's X points the other way.
    rows.append(f"{-x:.1f}f, {z:.1f}f, {max(m['size'][0], m['size'][2]) / 2 * s:.2f}f,")
rows.sort()
lines = [' '.join(rows[i:i + 8]) for i in range(0, len(rows), 8)]
(ROOT / 'Rules/Town/Litter.cs').write_text('''#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    // Made by tools/unity/detail/litter.py. Do not edit.
    /// <summary>Small things on the ground of the city: baskets, candles, shoes. Players may walk through them, and townspeople go round.</summary>
    public static class Litter
    {
        /// <summary>X, Z and the radius of each, one after another.</summary>
        public static IReadOnlyList<float> InTown => s_town;

        private static readonly float[] s_town =
        {
''' + '\n'.join('            ' + l for l in lines) + '''
        };
    }
}
''')
print(len(rows), 'things')
