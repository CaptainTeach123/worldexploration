import type { Placement } from '@tln/game/world/types';
import { placementId, WorldMap } from '@tln/game/world/worldMap';
import { level } from './dressing/level';
import { STREWN } from './dressing/build';
import { detailed, type Detail } from './detail/plan';
import { DETAIL_INDIVIDUALS } from './detail/solids';
import { ORDER, streets } from './streets/plan';
import { shops } from './shops/plan';

/**
 * How many individuals of each loose prop are exported. The browser game builds every single one from its own seed.
 * Unity draws them as instances instead, and nobody remembers which of 49 gravestones has which chip. Kinds that are
 * not listed, such as houses, churches and garlands, are exported for every placement that differs.
 */
export const INDIVIDUALS: Record<string, number> = { barrel: 6, crates: 6, sacks: 5, m_clutter: 6, planter: 8, bench: 3, lamp: 4, grave: 12, cross: 8, tomb: 2, woodpile: 5, well: 3, brazier: 2, log: 5, ruinwall: 8, wall: 4, tower: 4, fence: 3, banner: 1,
  statue: 2, coffins: 2, deadcart: 2, vigil: 3, terrace: 1, urn: 2, crosses: 3, cairn: 3, fallen: 2, barricade: 3, wheelpole: 2, gibbet: 2, lychlamp: 3, lowwall: 3, rail: 2, bier: 3, kneeler: 2, bed: 2, cage: 3, shrine: 1, carriage: 1, censer: 1, cistern: 1, obelisk: 1, notice: 1, chainrow: 1, yardgate: 1, slabs: 2, gutter: 3, wheelway: 3, mend: 4, rosette: 1, court: 1, ...DETAIL_INDIVIDUALS,
  span: 1, stair: 2, pier: 2, corner: 1, oriel: 1, ironarm: 1, turret: 1, sluice: 1, gateway: 1, teeth: 1, lid: 1 };
/** Models that come from a sculpted source instead of a kit. See tools/unity/sculpts.py. */
export const SCULPTED = ['m_fountain', 'm_gargoyle', 'm_knight', 'm_stallfood', 'm_stallcloth', 'm_horsecart'];
export const TREES = ['oak', 'oldoak', 'pine', 'dead', 'sapling', 'rock'];

/** The world of the Unity version: that of the browser game with the dressing laid over it. `items` leaves out trees and what is strewn as instances. */
export interface Scene { map: WorldMap; dressing: Detail; items: Placement[]; list: Map<string, Placement>; name: Map<Placement, string> }

/** Prototypes by name, and the name for each thing in the world. Names count through the world of the browser game first, so that dressing it changes none of them. */
export function scene(): Scene {
  const bare = new WorldMap(), dressing = shops(streets(detailed()), bare.settlements), map = level(new WorldMap({ version: 1, placements: dressing.solid, removed: dressing.removed }), dressing.solid.length), gone = new Set(dressing.removed);
  const list = new Map<string, Placement>(), name = new Map<Placement, string>(), families = new Map<string, { made: string[]; seen: number }>(), count: Record<string, number> = {}, kept = bare.settlements.filter((p) => !gone.has(placementId(p)));
  // Both worlds are built by the same code in the same order, so what is left of the first is the start of the second.
  kept.forEach((p, i) => { if (map.settlements[i].kind !== p.kind || map.settlements[i].seed !== p.seed) throw new Error('The dressed world no longer begins with the bare one'); });
  const items = [...map.settlements, ...dressing.flat.filter((p) => !STREWN[p.kind])].filter((p) => !TREES.includes(p.kind)), used = new Set<string>(), twin = new Map<Placement, Placement>(kept.map((p, i) => [p, map.settlements[i]]));
  // What the streets took away still counts, or everything after it would get the mesh of its neighbour.
  dressing.solid.forEach((p, i) => twin.set(p, map.settlements[kept.length + i])); const before = new Set([...ORDER.solid, ...ORDER.flat]), old = new Set(bare.settlements), alive = new Set(items);
  for (const p of [...bare.settlements, ...ORDER.solid, ...ORDER.flat, ...dressing.solid.filter((q) => !before.has(q)), ...dressing.flat.filter((q) => !before.has(q))]) {
    if (TREES.includes(p.kind) || STREWN[p.kind]) continue;
    const mine = twin.get(p) ?? p, here = old.has(p) ? p !== mine : alive.has(mine);
    if (SCULPTED.includes(p.kind)) { name.set(mine, p.kind); continue; }
    const limit = INDIVIDUALS[p.kind] ?? Infinity, key = `${p.kind}|${JSON.stringify(Object.entries(p.p ?? {}).map(([k, v]) => [k, Math.round(v * 1000) / 1000]).sort())}|${limit === Infinity ? `${p.seed}|${p.tag ?? ''}` : ''}`;
    let f = families.get(key); if (!f) families.set(key, (f = { made: [], seen: 0 }));
    if (f.made.length < limit) { const n = (count[p.kind] = (count[p.kind] ?? -1) + 1), id = `${p.kind}_${String(n).padStart(2, '0')}`; f.made.push(id); list.set(id, p); }
    const id = f.made[f.seen++ % f.made.length]; if (here) { name.set(mine, id); used.add(id); }
  }
  for (const id of [...list.keys()]) if (!used.has(id)) list.delete(id);
  return { map, dressing, items, list, name };
}
