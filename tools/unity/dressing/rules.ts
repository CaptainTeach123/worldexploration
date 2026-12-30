/**
 * Writes the solid part of the dressing for the rules, so that the server and the picture agree:
 * unity/Assets/LongNight/Rules/World/Dressing.Table.cs and Fitted.Table.cs, and the solids that Tests/Rules compares it with.
 *   npx tsx tools/unity/dressing/rules.ts
 */
import { put, ROOT, UNITY } from '../lib';
import { scene } from '../prototypes';
import type { Placement } from '@tln/game/world/types';
import { FITTED, fitted, solidsFor } from './solids';

const { map, dressing: d, name } = scene(), n = (v: number): string => (Object.is(v, -0) ? '0' : String(v));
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
/** The id as Placement.Id writes it, which rounds a few positions the other way than toFixed. */
const tenths = (v: number): string => { const t = Math.floor(Math.abs(v) * 10 + 0.5); return `${v < 0 ? '-' : ''}${Math.floor(t / 10)}.${t % 10}`; }, idOf = (p: Placement): string => `${p.kind}@${tenths(p.x)},${tenths(p.z)}`;
const worn = map.settlements.flatMap((p): [string, string][] => { const m = name.get(p); return m && FITTED[m] && fitted(p, m).length ? [[idOf(p), m]] : []; }), used = [...new Set(worn.map(([, m]) => m))].sort(), flip = (v: number): string => n(-v || 0);
put(`${UNITY}Rules/World/Fitted.Table.cs`, `#nullable enable
using System.Collections.Generic;

namespace LongNight.Rules
{
    // Made by tools/unity/dressing/rules.ts from the sizes that unity/Tools/ClipAudit/fit.py measured. Do not edit.
    public static partial class Fitted
    {
        private static readonly Dictionary<string, Fit> s_fits = new Dictionary<string, Fit>
        {
${used.map((m) => `            ["${m}"] = new Fit(${FITTED[m].more ? 'true' : 'false'}, ${FITTED[m].list.map((f) => (f[0] === 'box' ? `Box(${flip(f[1])}, ${f.slice(2).map((v) => n(v as number)).join(', ')})` : `Round(${flip(f[1])}, ${f.slice(2).map((v) => n(v as number)).join(', ')})`)).join(', ')}),`).join('\n')}
        };

        /// <summary>Which mesh each object is drawn with, by the id of the object.</summary>
        private static readonly Dictionary<string, string> s_meshes = new Dictionary<string, string>
        {
${worn.map(([id, m]) => `            ["${id}"] = "${m}",`).join('\n')}
        };
    }
}
`);
if (new Set(worn.map(([id]) => id)).size !== worn.length) throw new Error('Two things share an id');
const own = map.settlements.flatMap((p) => fitted(p, name.get(p) ?? '').map((c) => (c.t === 'box' ? ['box', c.x, c.y, c.z, c.hx, c.hy, c.hz, c.yaw] : ['cyl', c.x, c.y, c.z, c.r, c.hh])));
put(`${ROOT}unity/Tests/Rules/Fixtures/dressing.json`, `{"solids":[\n${own.map((s) => JSON.stringify(s)).join(',\n')}\n]}\n`);
console.log(`${d.solid.length} solid things, ${d.solid.flatMap(solidsFor).length} solids, ${d.removed.length} removed, ${d.refused} had no room, ${worn.length} things with solids of their own shape`);
