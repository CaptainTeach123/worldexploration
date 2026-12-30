import type { Placement } from '@tln/game/world/types';
import type { WorldMap } from '@tln/game/world/worldMap';

/**
 * How many individuals of each loose prop are exported. The browser game builds every single one from its own seed.
 * Unity draws them as instances instead, and nobody remembers which of 49 gravestones has which chip. Kinds that are
 * not listed, such as houses, churches and garlands, are exported for every placement that differs.
 */
export const INDIVIDUALS: Record<string, number> = { barrel: 6, crates: 6, sacks: 5, m_clutter: 6, planter: 8, bench: 3, lamp: 4, grave: 12, cross: 8, tomb: 2, woodpile: 5, well: 3, brazier: 2, log: 5, ruinwall: 8, wall: 4, tower: 4, fence: 3, banner: 1 };
/** Models that come from a sculpted source instead of a kit. See tools/unity/sculpts.py. */
export const SCULPTED = ['m_fountain', 'm_gargoyle', 'm_knight', 'm_stallfood', 'm_stallcloth', 'm_horsecart'];
export const TREES = ['oak', 'oldoak', 'pine', 'dead', 'sapling', 'rock'];

/** Prototypes by name, and the name for each settlement placement in the order of the world. */
export function prototypes(map: WorldMap): { list: Map<string, Placement>; name: Map<Placement, string> } {
  const list = new Map<string, Placement>(), name = new Map<Placement, string>(), families = new Map<string, { id: number; made: string[]; seen: number }>(), count: Record<string, number> = {};
  for (const p of map.settlements) {
    if (TREES.includes(p.kind)) continue;
    if (SCULPTED.includes(p.kind)) { name.set(p, p.kind); continue; }
    const limit = INDIVIDUALS[p.kind] ?? Infinity, key = `${p.kind}|${JSON.stringify(Object.entries(p.p ?? {}).map(([k, v]) => [k, Math.round(v * 1000) / 1000]).sort())}|${limit === Infinity ? `${p.seed}|${p.tag ?? ''}` : ''}`;
    let f = families.get(key); if (!f) families.set(key, (f = { id: 0, made: [], seen: 0 }));
    if (f.made.length < limit) { const n = (count[p.kind] = (count[p.kind] ?? -1) + 1), id = `${p.kind}_${String(n).padStart(2, '0')}`; f.made.push(id); list.set(id, p); }
    name.set(p, f.made[f.seen++ % f.made.length]);
  }
  return { list, name };
}
