import type { LightSpot, Placement } from '@tln/game/world/types';
import { placementId } from '@tln/game/world/worldMap';
import type { Detail } from '../detail/plan';
import { before, front } from '../detail/front';
import { HOMES, LANTERN, SHAFTS } from './kit';

/*
 * The streets of the city, laid over the dressing and the detail once both are done: bridges that cross them, stairs and piers
 * that stand out of the fronts, bays, saints on the corners, and what goes to make room. Nothing here draws from the chance of
 * the passes before it, so that nothing else moves. Positions are those of the browser game: north is -z, east is +x.
 */

/** What lay there before this pass took something away. Meshes are handed out in this order, so that nothing that stays gets another one. */
export const ORDER: { solid: Placement[]; flat: Placement[] } = { solid: [], flat: [] };

/** Kinds of ./kit.ts and how far each level of detail is drawn. */
export const STREET_KINDS: Record<string, { ends: [number, number, number] }> = {
  span: { ends: [48, 110, 400] }, stair: { ends: [48, 110, 500] }, pier: { ends: [40, 90, 260] }, oriel: { ends: [44, 100, 300] }, corner: { ends: [36, 80, 220] }, ironarm: { ends: [30, 70, 130] },
  turret: { ends: [60, 140, 750] }, sluice: { ends: [30, 70, 120] }, gateway: { ends: [44, 100, 300] }, teeth: { ends: [44, 100, 260] }, lid: { ends: [400, 700, 750] },
};

const HP = Math.PI / 2;
/** Along the main street (x = 0, z from -118 to -28), and along both side streets (z = -3, |x| from 40 to 98). */
const inMain = (x: number, z: number): boolean => Math.abs(x) < 5.4 && z > -118 && z < -26, inSide = (x: number, z: number): boolean => Math.abs(z + 3) < 4.2 && Math.abs(x) > 34 && Math.abs(x) < 100;

/** The seven that cross a street: which one, where, and the chain with its light that it takes the place of. */
export const SPANS: { v: number; x: number; z: number; chain: [x: number, z: number] | null }[] = [
  { v: 0, x: 0, z: -98.6, chain: [0, -101] }, { v: 1, x: 0, z: -83.2, chain: [0, -80] }, { v: 2, x: 0, z: -50.8, chain: [0, -52] }, { v: 3, x: 0, z: -35, chain: [0, -33] },
  { v: 4, x: 56.2, z: -2.97, chain: [47, -3] }, { v: 5, x: 81.9, z: -2.97, chain: [81, -3] }, { v: 6, x: -49.1, z: -2.97, chain: [-47, -3] }, { v: 7, x: -80.4, z: -2.97, chain: [-81, -3] },
];
/** Stairs against the fronts, by the way that they look. `n` 1 carries a saint. */
const STAIRS: [x: number, z: number, yaw: number, n: number][] = [[4.6, -98.5, -HP, 1], [4.6, -50.8, -HP, 1], [56.3, 0.3, Math.PI, 1], [-63.6, 0.3, Math.PI, 1], [-79.6, 0.3, Math.PI, 0]];
/** Piers where two houses meet. The first of each street stand in the far row, the others look at them. */
export const PIERS: [x: number, z: number, yaw: number][] = [
  [5.45, -73.1, -HP], [5.45, -42.8, -HP], [-5.45, -74.2, HP], [-5.45, -43.25, HP],
  [64.1, 1.05, Math.PI], [90.6, 1.05, Math.PI], [-56.75, 1.05, Math.PI], [-70.9, 1.05, Math.PI], [-88.55, 1.05, Math.PI], [73.45, -7.0, 0], [90.7, -7.0, 0], [-58.1, -7.0, 0], [-89.75, -7.0, 0],
];
const ORIELS: [x: number, z: number][] = [[10, -78], [10.6, -46.8], [10.7, -38.9], [-84, 6.4], [-60.1, 5.9], [78.1, 5.7], [60.2, 5.9]];
const CORNERS: [x: number, z: number, yaw: number][] = [[5.95, -27.45, -0.5], [-5.95, -27.45, 0.5], [26.45, 3.45, -2.2], [39.35, 0.5, -2.6], [-39.4, 0.5, 2.6]];
/** Gates of iron where the side streets leave the square. */
export const GATES: [x: number, z: number][] = [[31, -3], [-31, -3]];
/** Shops have signs and awnings of their own, so no iron reaches out of them. */
const SHOPS: [x: number, z: number][] = [[-32.5, 11], [-33, -17], [10.7, -38.9], [10.3, -69.6], [-53, 6.5], [68.7, 6.5], [32.5, 11]];

/** The twelve doors through which most people go. The setts before them are hollow and pale. */
export const SWEPT: [x: number, z: number][] = [...SHOPS.slice(0, 6), [32.5, 11], [10, -78], [10.9, -103.3], [-10.8, -103.4], [51.8, 6], [60.2, 5.9]];

/** What may be taken away when something large needs its place. Paving, lamps and buildings never go. */
const LOOSE = new Set('barrel crates sacks m_clutter bench woodpile urn vigil coffins chattel hitch goods bushel barrow rubbish shoes toy offering clutch bones vermin dropped tools drain nest web meal oilcan physician cage bier planter'.split(' '));
/** Things that are fixed to a wall, and go only where stone is set against that wall. */
const FIXED = new Set(['downpipe', 'board', 'ladder', 'tools']);
const near = (a: number, b: number): boolean => Math.abs(a - b) < 0.6;

export function streets(d: Detail): Detail {
  if (HOMES.length) return d; ORDER.solid.push(...d.solid); ORDER.flat.push(...d.flat);
  const { base, ground } = d.tools, houses = base.settlements.filter((p) => p.kind === 'house' && Math.hypot(p.x, p.z) < 125), found = (x: number, z: number): Placement => { const h = houses.find((p) => near(p.x, x) && near(p.z, z)); if (!h) throw new Error(`No house at ${x}, ${z}`); return h; };
  const taken: string[] = [];
  /** Takes away every loose thing, or every one of a kind, for which `where` holds, together with the light and the life that belong to it. */
  const clear = (where: (p: Placement) => boolean, kinds: { has(k: string): boolean } = LOOSE): number => {
    const gone: Placement[] = [], keep = (p: Placement): boolean => { if (!kinds.has(p.kind) || !where(p)) return true; gone.push(p); return false; };
    for (const p of base.settlements) if (!keep(p)) d.removed.push(placementId(p));
    for (const list of [d.solid, d.flat]) { const kept = list.filter(keep); list.length = 0; list.push(...kept); }
    // Things that hang share a place with what stands below them, so only what is low has a flame of its own.
    for (const p of gone) { taken.push(`${p.kind} ${p.x.toFixed(1)}, ${p.z.toFixed(1)}`); if (['garland', 'washing', 'nest', 'web', 'wheelway', 'mend', 'slabs'].includes(p.kind)) continue; const here = (q: { x: number; y: number; z: number }): boolean => Math.hypot(q.x - p.x, q.z - p.z) < 0.55 && q.y - p.y < 1.5; for (const list of [d.lights, d.living] as { x: number; y: number; z: number }[][]) { const kept = list.filter((q) => !here(q)); list.length = 0; for (const q of kept) list.push(q as never); } }
    return gone.length;
  };
  const solid = (kind: string, x: number, z: number, yaw: number, seed: number, p?: Record<string, number>): void => { d.solid.push({ kind, x, y: ground(x, z), z, yaw, scale: 1, seed, p }); };
  const flat = (kind: string, x: number, y: number, z: number, yaw: number, seed: number, p?: Record<string, number>): void => { d.flat.push({ kind, x, y: ground(x, z) + y, z, yaw, scale: 1, seed, p }); };
  const glow = (x: number, y: number, z: number): void => { d.lights.push({ x, y: ground(x, z) + y, z, r: 1, g: 0.55, b: 0.2, intensity: 5, radius: 6, kind: 'candle' }); };

  // --- What goes ---------------------------------------------------------------------------------------------------------
  // Two lines of plank down the middle, patches that nobody could explain, and gravestones in the road.
  clear(() => true, new Set(['wheelway'])); clear((p) => inMain(p.x, p.z) || inSide(p.x, p.z), new Set(['mend'])); clear((p) => near(p.x, 0) && near(p.z, -37.6), new Set(['slabs']));
  for (const s of SPANS) if (s.chain) { const [x, z] = s.chain; if (clear((p) => near(p.x, x) && near(p.z, z), new Set(['garland'])) !== 1) throw new Error(`No chain at ${x}, ${z}`); }
  // Washing would hang inside of the bridges.
  for (const s of SPANS) clear((p) => (Math.abs(s.x) < 1 ? inMain(p.x, p.z) && Math.abs(p.z - s.z) < 4.6 : inSide(p.x, p.z) && Math.abs(p.x - s.x) < 4.6), new Set(['washing']));
  for (const [x, z] of STAIRS) { clear((p) => Math.hypot(p.x - x, p.z - z) < 1.95); clear((p) => Math.hypot(p.x - x, p.z - z) < 1.75, FIXED); } for (const [x, z, yaw] of PIERS) clear((p) => Math.hypot(p.x - x - Math.sin(yaw) * 0.5, p.z - z - Math.cos(yaw) * 0.5) < 1.25); for (const [x, z] of PIERS) clear((p) => Math.hypot(p.x - x, p.z - z) < 1.05, FIXED); for (const [x, z] of CORNERS) clear((p) => Math.hypot(p.x - x, p.z - z) < 1.1);

  for (const [x, z] of GATES) for (const e of [-3.6, 3.6]) clear((p) => Math.hypot(p.x - x, p.z - z - e) < 0.95);

  // Room for the shafts that carry them.
  for (const s of SPANS) for (const e of [-1, 1]) for (const f of [-1, 1]) { const k = f * SHAFTS[s.v][0], [x, z] = Math.abs(s.x) < 1 ? [e * 5.37, s.z + k] : [s.x + k, s.z + e * 3.95], at = (r: number) => (p: Placement): boolean => Math.hypot(p.x - x, p.z - z) < r; clear(at(0.7), FIXED); clear(at(0.55)); }
  // The water below spouts and bridges is in World/Terrain/streets.png, so that the setts show through it.
  // --- Across ------------------------------------------------------------------------------------------------------------
  for (const s of SPANS) {
    const main = Math.abs(s.x) < 1, yaw = main ? 0 : HP; flat('span', s.x, 0, s.z, yaw, 40 + s.v, { v: s.v, len: main ? 10.9 : 8.05 }); flat('sluice', s.x, 0, s.z, yaw, 7, { len: main ? 6.4 : 3.6 });
  }
  flat('teeth', 0, 0.02, -62, 0, 3);
  // --- Out of the fronts -----------------------------------------------------------------------------------------------------
  STAIRS.forEach(([x, z, yaw, n], i) => { solid('stair', x, z, yaw, 11 + (i % 2), { n }); if (n) { const s = Math.sin(yaw), c = Math.cos(yaw); glow(x + s * 1.5, 2.5, z + c * 1.5); d.tools.mark('wax', x + s * 1.75, z + c * 1.75, 0.9); } });
  PIERS.forEach(([x, z, yaw], i) => { solid('pier', x, z, yaw, 21 + (i % 2)); });
  for (const [x, z, yaw] of CORNERS) { solid('corner', x, z, yaw, 31); glow(x + Math.sin(yaw) * 0.4, 2.55, z + Math.cos(yaw) * 0.4); d.tools.mark('wax', x + Math.sin(yaw) * 0.7, z + Math.cos(yaw) * 0.7, 1.2); }
  for (const [x, z] of GATES) { solid('gateway', x, z, HP, 91, { len: 8 }); glow(x, LANTERN + 0.35, z); }
  const bays = new Map<Placement, number>();
  for (const [x, z] of ORIELS) {
    // Over the window that is furthest from the door, unless stairs or a bridge are in the way there.
    const h = found(x, z), f = front(h), reach = (lx: number): number => Math.max(-f.half + 1.3, Math.min(f.half - 1.3, lx)), room = (lx: number): number => { const [a, c] = before(h, lx, 0); return Math.min(...STAIRS.map((s) => Math.hypot(s[0] - a, s[1] - c) - 2.75), ...SPANS.map((s) => (inMain(s.x, s.z) === inMain(a < 0 ? a + 1 : a - 1, c) ? (Math.abs(s.x) < 1 ? Math.abs(s.z - c) : Math.abs(s.x - a)) - 2.5 : 9))); };
    const places = [...[...f.windows].sort((a, b) => Math.abs(b.x - f.x) - Math.abs(a.x - f.x)).map((w) => reach(w.x)), reach(-f.x), 0, reach(9), reach(-9)], lx = places.find((q) => room(q) > 0) ?? places.sort((a, b) => room(b) - room(a))[0], [ox, oz] = before(h, lx, 0); bays.set(h, lx);
    if (process.env.STREETS_LOG) console.log(`oriel ${x}, ${z}: ${lx.toFixed(2)}, room ${room(lx).toFixed(2)}`);
    flat('oriel', ox, h.y - ground(ox, oz), oz, h.yaw, 51, { d: Math.round((0.9 + f.out) * 100) / 100 });
  }
  // Iron over the pavement, one arm for each front of the far rows, at the end that is free.
  let arm = 0; const hung = d.flat.filter((p) => ['bracket', 'downpipe', 'ladder', 'board'].includes(p.kind)), busy = [...STAIRS, ...PIERS] as [number, number, number, number?][];
  for (const h of houses) {
    const far = (inMain(4.3, h.z) && near(Math.sin(h.yaw), -1) && h.x > 0 && h.x < 13) || (h.z > 4 && h.z < 8 && Math.abs(h.x) > 40 && Math.cos(h.yaw) < 0); if (!far || SHOPS.some(([x, z]) => near(h.x, x) && near(h.z, z))) continue;
    const f = front(h), free = [f.half - 0.75, -f.half + 0.75, f.half - 1.5, -f.half + 1.5].filter((lx) => { const [x, z] = before(h, lx, 0); return Math.abs(lx - f.x) > f.w / 2 + 0.6 && !hung.some((p) => Math.hypot(p.x - x, p.z - z) < 1.1) && !busy.some((p) => Math.hypot(p[0] - x, p[1] - z) < 1.9) && !SPANS.some((s) => Math.hypot(s.x - x, s.z - z) < 6 && (Math.abs(s.x) < 1 ? Math.abs(s.z - z) : Math.abs(s.x - x)) < 1.7) && !(bays.has(h) && Math.abs(bays.get(h)! - lx) < 1.9); })[0];
    if (free === undefined) continue; const v = [0, 2, 1, 0, 3][arm++ % 5], [x, z] = before(h, free, 0.01); flat('ironarm', x, h.y - ground(x, z), z, h.yaw, 61, { v }); if (!v) { const [lx, lz] = before(h, free, 1.25); glow(lx, 2.65, lz); }
  }
  // Two spires on the roofs of the near row, which nobody sees and which cross the street as shadows in the afternoon.
  for (const z of [-83, -43]) flat('turret', -7.4, 0, z, 0, 71, { y: 11 });

  // --- Underfoot -----------------------------------------------------------------------------------------------------------
  for (const [x, z] of [[-3.2, -36.4], [-2.9, -31.6], [44.6, -4.2], [-86.4, -1.9]]) d.tools.mark('straw', x, z, 2.6);

  // --- The lid over the houses that the cutaway sinks ----------------------------------------------------------------------
  for (const h of houses) HOMES.push({ x: h.x, z: h.z, yaw: h.yaw, w: h.p!.w, d: h.p!.d, left: !!h.p!.left, right: !!h.p!.right });
  d.flat.push({ kind: 'lid', x: 0, y: houses[0].y, z: 0, yaw: 0, scale: 1, seed: 5 });
  if (process.env.STREETS_LOG) console.log(taken.join('\n'));
  return d;
}

/** The light of a chain that went burns in the lantern of the bridge that came. The game without the picture keeps it where it was. */
export function relit<T extends LightSpot | { x: number; y: number; z: number }>(l: T, floor: number): T {
  if (l.y - floor < 3.4) return l; const s = SPANS.find((q) => q.chain && near(q.chain[0], l.x) && near(q.chain[1], l.z)); return s ? { ...l, x: s.x, y: floor + LANTERN + 0.35, z: s.z } : l;
}
