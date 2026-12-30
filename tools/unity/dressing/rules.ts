/**
 * Writes the solid part of the dressing for the rules, so that the server and the picture agree:
 * unity/Assets/LongNight/Rules/World/Dressing.Table.cs, and the solids that Tests/Rules compares it with.
 *   npx tsx tools/unity/dressing/rules.ts
 */
import { put, ROOT, UNITY } from '../lib';
import { detailed } from '../detail/plan';
import { solidsFor } from './solids';

const d = detailed(), n = (v: number): string => (Object.is(v, -0) ? '0' : String(v));
const row = (p: (typeof d.solid)[number]): string => `            yield return new Placement("${p.kind}", ${n(p.x)}, ${n(p.y)}, ${n(p.z)}, ${n(p.yaw)}, ${n(p.scale)}, ${p.seed}${p.p ? `, new Sizes { ${Object.entries(p.p).map(([k, v]) => `["${k}"] = ${n(v)}`).join(', ')} }` : ''});`;
put(`${UNITY}Rules/World/Dressing.Table.cs`, `#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    // Made by tools/unity/dressing/rules.ts. Do not edit.
    public static partial class Dressing
    {
        private static readonly string[] s_removed =
        {
${d.removed.map((id) => `            "${id}",`).join('\n')}
        };

        private static IEnumerable<Placement> List()
        {
${d.solid.map(row).join('\n')}
        }
    }
}
`);
const own = d.solid.flatMap((p) => solidsFor(p).map((c) => (c.t === 'box' ? ['box', c.x, c.y, c.z, c.hx, c.hy, c.hz, c.yaw] : ['cyl', c.x, c.y, c.z, c.r, c.hh])));
put(`${ROOT}unity/Tests/Rules/Fixtures/dressing.json`, `{"solids":[\n${own.map((s) => JSON.stringify(s)).join(',\n')}\n]}\n`);
console.log(`${d.solid.length} solid things, ${own.length} solids, ${d.removed.length} removed, ${d.refused} had no room`);
