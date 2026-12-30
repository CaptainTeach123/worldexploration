/**
 * Writes World/detail.json: marks on walls, everything that moves by itself, and the houses whose windows are lit.
 * Writes docs/DETAIL_CATALOGUE.md as well, from the same scenes.
 *   npx tsx tools/unity/detail/life.ts
 */
import { MeshBuilder } from '@nocturne/engine/renderer/meshBuilder';
import { toWorld } from '@tln/game/world/types';
import { placementId } from '@tln/game/world/worldMap';
import { TILES } from '../../../apps/client/src/view/library';
import { build } from '../dressing/build';
import { json, pos, put, r, ROOT, WORLD, yaw } from '../lib';
import { scene } from '../prototypes';
import { shopOf } from '../shops/shops';
import { OPEN } from './open';
import { WALL_MARKS, type Living } from './plan';

const { map, dressing: d, items } = scene(), living: Living[] = [...d.living];
// Smoke rises where a chimney has its mouth, and a fire in an open room makes a light of its own.
const rooms: Record<string, unknown>[] = [];
for (const p of items) {
  if (!['house', 'cottage', 'forge'].includes(p.kind)) continue;
  const b = new MeshBuilder(TILES); b.level = 0; build(b, p);
  for (const m of b.marks) { const [x, z] = toWorld(p.x, p.z, p.yaw, m.x * p.scale, m.z * p.scale), y = p.y + m.y * p.scale; if (m.name === 'smoke' || m.name === 'chimney') living.push({ kind: 'smoke', x, y, z, yaw: 0, size: p.kind === 'forge' ? 1.7 : 1 }); else if (m.name === 'hearth') rooms.push({ position: pos(x, y, z), color: OPEN[placementId(p)] === 'kitchen' ? [1, 0.47, 0.16] : [1, 0.58, 0.24], intensity: 9, radius: 5.5 }); }
}
const homes = items.filter((p) => p.kind === 'house' || p.kind === 'cottage').map((p) => ({ id: placementId(p), position: pos(p.x, p.y, p.z), yaw: yaw(p.yaw), size: [r(p.p!.w, 2), r(p.p!.d, 2)], label: p.tag, open: OPEN[placementId(p)] ?? (shopOf(p) ? 'shop' : undefined) }));
living.sort((a, b) => (a.kind < b.kind ? -1 : a.kind > b.kind ? 1 : a.z - b.z || a.x - b.x));
put(`${WORLD}detail.json`, `${json({
  version: 1,
  walls: d.walls.map((w) => ({ picture: w.i, position: pos(w.x, w.y, w.z), yaw: yaw(w.yaw), size: [r(w.w, 2), r(w.h, 2)] })),
  living: living.map((l) => ({ kind: l.kind, position: pos(l.x, l.y, l.z), yaw: yaw(l.yaw), size: r(l.size, 2) })),
  rooms, homes,
  // Chains, lines of washing: whatever hangs across a street, for the cutaway.
  across: items.filter((p) => p.kind === 'garland' || p.kind === 'washing').map((p) => ({ position: pos(p.x, p.y, p.z), yaw: yaw(p.yaw), size: [r(p.p!.len, 2)] })),
}, 2)}\n`);

const by = new Map<string, typeof d.told>(); for (const s of d.told) { const l = by.get(s.story.place); if (l) l.push(s); else by.set(s.story.place, [s]); }
const NAMES: Record<string, string> = { chattel: 'abandoned household goods', shoes: 'shoes', toy: 'toys', physician: 'mask and bag', offering: 'offerings', tools: 'tools', coffinwork: 'unfinished coffin', bones: 'bones', clutch: 'candles', oilcan: 'hook and oil can', dropped: 'something dropped', meal: 'an interrupted meal', goods: 'trade table', circle: 'ring of salt', barrow: 'barrow', bushel: 'baskets', vermin: 'dead vermin', rubbish: 'rubble', scaffold: 'scaffold', coldcamp: 'cold camp', exvoto: 'crutches and wax limbs', nest: 'nests', hitch: 'hitching posts', mortar: 'mason\'s corner', downpipe: 'rain pipes', web: 'cobwebs', bracket: 'brackets', sign: 'trade signs', drain: 'drains', ladder: 'ladders', washing: 'washing lines', board: 'notice boards', hanger: 'hanging lanterns, cages, herbs and hams' };
const moving = living.reduce<Record<string, number>>((o, l) => { o[l.kind] = (o[l.kind] ?? 0) + 1; return o; }, {}), wall = d.walls.reduce<Record<string, number>>((o, w) => { const k = WALL_MARKS[w.i]; o[k] = (o[k] ?? 0) + 1; return o; }, {});
const list = (o: Record<string, number>, n: Record<string, string> = {}): string => Object.entries(o).sort((a, b) => b[1] - a[1]).map(([k, v]) => `${v} ${n[k] ?? k}`).join(', ');
put(`${ROOT}docs/DETAIL_CATALOGUE.md`, `# Detail catalogue

What people left behind in the Unity version, place by place. Made by \`tools/unity/detail/life.ts\` from \`tools/unity/detail/stories.ts\`, so change that file and not this one. Positions are metres in Unity's space, with north at -Z.

${[...by].map(([place, l]) => `## ${place}\n\n| Scene | What it tells | Where | Made of |\n|---|---|---|---|\n${l.map(({ story: s, x, z }) => `| ${s.title} | ${s.tells} | ${(-x).toFixed(0)}, ${z.toFixed(0)} | ${[...new Set((s.parts ?? []).map((p) => NAMES[p[0]] ?? p[0]))].join(', ')} |`).join('\n')}`).join('\n\n')}

## By rule

Behind every door in the city lives one household: a trade, a family, mourners, the sick, people who fled, the poor, or the careful. What stands before the house, what is painted on it and how it is kept all follow from that. Streets, roofs and the road add the rest. In all:

- **Placed:** ${list(d.count, NAMES)}.
- **On walls:** ${list(wall)}.
- **Moving by themselves:** ${list(moving)}.
- **Rooms to look into:** ${Object.keys(OPEN).length} doors stand open, and every lit window shows a shallow room behind its glass.
`);
console.log(`${d.walls.length} wall marks, ${living.length} living things (${list(moving)}), ${homes.length} homes, ${rooms.length} rooms with light`, map.settlements.length);
