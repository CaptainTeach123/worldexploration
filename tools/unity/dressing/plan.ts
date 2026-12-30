import { npcDefs } from '@tln/game/settlements/npcs';
import { buildForage } from '@tln/game/world/forage';
import { toWorld, type Collider, type LightSpot, type Placement } from '@tln/game/world/types';
import { placementId, WorldMap } from '@tln/game/world/worldMap';
import { makeRng, pick, range } from '@tln/shared/math';
import { level } from './level';
import { solidsFor } from './solids';

/*
 * What a plague left behind, laid over the world of the browser game without changing it: statues, coffins, carts,
 * shrines, railings, gardens of white flowers, and the dirt of all of it. Everything solid is tested against what
 * already stands, against people, doors and the way through, and is left out where there is no room.
 */

/** Pictures of the ground atlas, in the order of tools/unity/dressing/decals.ts. */
const MARKS = ['pool', 'drag', 'spatter', 'damp', 'straw', 'strawwet', 'papers', 'leaves', 'fewleaves', 'moss', 'ruts', 'claws', 'petals', 'wax', 'burnt', 'water'] as const;
export type MarkName = (typeof MARKS)[number];
export interface Mark { i: number; x: number; y: number; z: number; yaw: number; w: number; l: number }
export interface Dressing { removed: string[]; solid: Placement[]; flat: Placement[]; marks: Mark[]; lights: LightSpot[]; refused: number; tools: Tools }
/** How the dressing finds room, for the detail pass that is laid over it (tools/unity/detail). */
export interface Tools { base: WorldMap; free: (c: Collider, m: number) => boolean; hit: (x: number, z: number, m: number) => boolean; inWay: (x: number, z: number, r: number) => boolean; block: (c: Collider) => void; mark: (n: MarkName, x: number, z: number, w: number, l?: number, yaw?: number) => void; ground: (x: number, z: number) => number }

/** Open earth inside the walls, as [x0, x1, z0, z1] in the browser's space: burial grounds and gardens, without paving. */
const YARDS = [[22, 56, 31, 78], [19, 62, -100, -47], [-62, -19, -100, -47], [-56, -20, 30, 80]] as const;
export const yard = (x: number, z: number, m = 0): boolean => Math.hypot(x, z) < 104 && YARDS.some(([a, b, c, d]) => x > a + m && x < b - m && z > c + m && z < d - m);

const HP = Math.PI / 2, TAU = Math.PI * 2;
/** Rows of houses that stood inside other houses, flower boxes and washing from happier days. */
const gone = (p: Placement): boolean => {
  const turned = Math.abs(Math.abs(p.yaw) - Math.PI) < 0.2, city = Math.hypot(p.x, p.z) < 118;
  if (!city) return false;
  if (p.kind === 'planter' || p.kind === 'laundry') return true;
  if (p.kind === 'house' && turned && p.z < -36 && p.z > -40.5) return true;
  if (p.kind === 'house' && Math.abs(p.x - 28.8) < 0.3 && p.z < -36) return true;
  return !['house', 'lamp', 'garland'].includes(p.kind) && Math.abs(p.z + 42.7) < 0.35 && Math.abs(p.x) > 16;
};

/**
 * Taken away once everything has its place, so that it moves nothing else: two houses that stood in the town wall with what
 * leaned on them, one of each two loose things that stood in one another, and three ruined walls with an oak in them.
 */
const LATE: [kind: string, x: number, z: number][] = [['house', -41.5, 105.1], ['house', 41.3, 105.5], ['woodpile', -45.2, 99.3], ['m_clutter', 4.7, -43.5], ['crates', 4.7, -42], ['m_clutter', 46.5, 0.3], ['crates', 74.2, 0.3], ['m_clutter', 40.8, -6.3], ['m_clutter', -4.7, -84.3], ['bench', 10.2, 99.3], ['bench', 4.7, -92.7], ['bench', -64.3, 0.3], ['barrel', -48.5, 0.3], ['grave', 48, 60.1],
  ['m_clutter', -45, -33.3], ['barrel', 4.4, -86], ['m_clutter', -4.7, -73.5], ['m_clutter', 4.7, -35.7], ['m_clutter', 26.2, -27.3], ['crates', 4.2, -43], ['ruinwall', -292.6, -715.9], ['ruinwall', -269.1, -1519.8], ['ruinwall', 29.3, -3385.5]];
/** Ground that a thing covers where that is more than its solids: x0, x1, z0, z1. */
const COVERS: Record<string, [number, number, number, number]> = { crosses: [-0.45, 0.45, -0.4, 1.9], deadcart: [-1, 1, -1.2, 2.45], fallen: [-1.4, 1.2, -1.9, 2.2], lychlamp: [-0.35, 0.35, -0.35, 0.35], barricade: [-1.4, 1.4, -0.6, 0.65], coffins: [-0.8, 0.8, -1.1, 1.2], tent: [-1.3, 1.3, -1.5, 1.5], wagon: [-2, 2, -2, 3], statue: [-0.8, 0.8, -0.8, 0.8] };
const TURNED = new Set(['coffins', 'deadcart', 'fallen', 'barricade']);
/** Lowest and highest ground under a thing. */
export function under(p: Placement, ground: (x: number, z: number) => number): [number, number] {
  const k = p.scale, n = p.p?.n ?? 1, c = COVERS[p.kind], wide = p.kind === 'crosses' ? (n - 1) * 0.525 : 0, at: [number, number][] = [];
  const sweep = (x: number, z: number, yaw: number, a: number, b: number, e: number, f: number): void => { const u = Math.max(2, Math.ceil((b - a) / 0.2)), v = Math.max(2, Math.ceil((f - e) / 0.2)); for (let i = 0; i <= u; i++) for (let j = 0; j <= v; j++) at.push(toWorld(x, z, yaw, a + ((b - a) * i) / u, e + ((f - e) * j) / v)); };
  if (c) sweep(p.x, p.z, p.yaw, (c[0] - wide) * k, (c[1] + wide) * k, c[2] * k, c[3] * k); else for (const s of solidsFor(p)) if (s.t === 'cyl') sweep(s.x, s.z, 0, -s.r, s.r, -s.r, s.r); else sweep(s.x, s.z, s.yaw, -s.hx, s.hx, -s.hz, s.hz);
  const y = at.map(([x, z]) => ground(x, z)); return at.length ? [Math.min(...y), Math.max(...y)] : [p.y, p.y];
}

/**
 * Seats everything on ground that slopes: no corner may hang in the air, so a thing goes down to the lowest ground under it.
 * A row of graves is laid one by one, and what would vanish into the hill is left out.
 */
function settle(d: Dressing, again: (now: WorldMap, solid: Placement[]) => void): Dressing {
  const { base } = d.tools;
  const height = (x: number, z: number): number => base.height(x, z), most: Record<string, number> = { crosses: 0.55, coffins: 0.24, bed: 0.2, lowwall: 0.42, barricade: 0.42, deadcart: 0.42, fallen: 0.42, rail: 0.36, chainrow: 0.3, kneeler: 0.2, vigil: 0.2, bier: 0.3 };
  const spots = d.solid.map((p) => ({ x: p.x, z: p.z, r: Math.max(0.3, ...solidsFor(p).map((c) => Math.hypot(c.x - p.x, c.z - p.z) + (c.t === 'cyl' ? c.r : Math.hypot(c.hx, c.hz)))) }));
  const late = base.settlements.filter((p) => LATE.some(([k, x, z]) => p.kind === k && Math.hypot(p.x - x, p.z - z) < 0.6)); if (late.length !== LATE.length) throw new Error(`Expected ${LATE.length} things to take away, found ${late.length}`);
  const solid = d.solid.flatMap((p) => {
    if (p.kind !== 'crosses' || p.p!.n < 2 || Math.hypot(p.x, p.z) < 118) return [p];
    const [a, b] = under(p, height); if (b - a < 0.1) return [p];
    return Array.from({ length: p.p!.n }, (_, i): Placement => { const [x, z] = toWorld(p.x, p.z, p.yaw, (i - (p.p!.n - 1) / 2) * 1.05 * p.scale, 0); return { ...p, x, z, seed: (p.seed + i * 7919) % 1e9, p: { n: 1 } }; });
  }).flatMap((p) => {
    if (p.kind === 'dead') { const t = d.solid.find((q) => q.kind === 'terrace' && q.x === p.x && q.z === p.z); return [t && Math.hypot(p.x, p.z) > 118 ? { ...p, y: p.y - (t.y - under(t, height)[0]) } : p]; }
    if (Math.hypot(p.x, p.z) < 118) return [p];
    // Long things lie along the slope and not down it, where there is room to turn them.
    let [a, b] = under(p, height), yaw = p.yaw; const max = (most[p.kind] ?? 0.5) * p.scale;
    if (TURNED.has(p.kind) && b - a > max * 0.6) for (const t of [15, -15, 30, -30, 45, -45, 60, -60, 75, -75, 90]) {
      const q = { ...p, yaw: p.yaw + (t * Math.PI) / 180 }, [e, f] = under(q, height), c = COVERS[p.kind];
      const clear = [c[0], 0, c[1]].every((lx) => [c[2], 0, c[3]].every((lz) => { const [x, z] = toWorld(p.x, p.z, q.yaw, lx * p.scale, lz * p.scale); return (base.terrain.road.nearest(x, z)?.d ?? 99) > 2.8 && !spots.some((o) => (o.x !== p.x || o.z !== p.z) && Math.hypot(o.x - x, o.z - z) < o.r + 0.15); }));
      if (clear && f - e < b - a - 0.03) { [a, b, yaw] = [e, f, q.yaw]; if (b - a < max * 0.6) break; }
    }
    return b - a > max ? [] : [{ ...p, yaw, y: Math.min(p.y, a - (p.kind === 'statue' ? 0.06 : 0.03)) }];
  });
  const flat = d.flat.map((p) => (p.kind === 'court' && Math.hypot(p.x, p.z) > 118 ? { ...p, y: p.y - 0.1 } : p));
  const removed = [...d.removed, ...late.map(placementId)], now = level(new WorldMap({ version: 1, placements: [], removed })); again(now, solid);
  return { ...d, removed, solid, flat, tools: { ...d.tools, base: now } };
}

export function dress(): Dressing {
  const bare = new WorldMap(), removed = [...new Set(bare.settlements.filter(gone).map(placementId))], base = level(new WorldMap({ version: 1, placements: [], removed })), t = base.terrain;
  const q = makeRng(90125), solid: Placement[] = [], flat: Placement[] = [], marks: Mark[] = [], lights: LightSpot[] = []; let refused = 0;

  // --- Room ---------------------------------------------------------------------------------------------------------
  const cells = new Map<number, Collider[]>(), C = 16, key = (x: number, z: number): number => Math.floor(x / C) * 100003 + Math.floor(z / C);
  const block = (c: Collider): void => { const R = c.t === 'cyl' ? c.r : Math.hypot(c.hx, c.hz); for (let x = Math.floor((c.x - R - 1) / C); x <= Math.floor((c.x + R + 1) / C); x++) for (let z = Math.floor((c.z - R - 1) / C); z <= Math.floor((c.z + R + 1) / C); z++) { const k = x * 100003 + z, l = cells.get(k); if (l) l.push(c); else cells.set(k, [c]); } };
  const hit = (x: number, z: number, m: number): boolean => (cells.get(key(x, z)) ?? []).some((c) => { const dx = x - c.x, dz = z - c.z; if (c.t === 'cyl') return dx * dx + dz * dz < (c.r + m) ** 2; const s = Math.sin(c.yaw), k = Math.cos(c.yaw); return Math.abs(dx * k - dz * s) < c.hx + m && Math.abs(dx * s + dz * k) < c.hz + m; });
  for (const p of base.settlements) for (const c of solidsFor(p)) block(c);
  const keep: [number, number, number][] = [[0, -60, 4.5], ...npcDefs(base).map((n): [number, number, number] => [n.x, n.z, n.roam ? 1.6 : 2.2]), ...base.clues.map((c): [number, number, number] => [c.x, c.z, 2.4]), ...base.gather.map((g): [number, number, number] => [g.x, g.z, 1]), ...buildForage(base).map((g): [number, number, number] => [g.x, g.z, 1])];
  // Nobody can be locked in: every door keeps its step free.
  for (const h of base.settlements) if (h.kind === 'house' || h.kind === 'cottage') { const [x, z] = toWorld(h.x, h.z, h.yaw, 0, h.p!.d / 2 + 0.9); keep.push([x, z, 1.15]); }
  const inWay = (x: number, z: number, r: number): boolean => {
    if (Math.abs(x) < 1.75 + r && z > -126 && z < -24) return true;
    if (Math.abs(x) < 3 + r && z > 10 && z < 30) return true;
    if (Math.abs(x) > 26 && Math.abs(x) < 96 && Math.abs(z + 3) < 1.15 + r) return true;
    if (Math.abs(x) < 104 && Math.hypot(x, z) > 120) { const d = t.road.nearest(x, z)?.d ?? 99; if (d < 2.6 + r) return true; } else if (Math.hypot(x, z) > 120 && (t.road.nearest(x, z)?.d ?? 99) < 2.6 + r) return true;
    return keep.some(([a, b, k]) => (a - x) ** 2 + (b - z) ** 2 < (k + r) ** 2);
  };
  const free = (c: Collider, m: number): boolean => {
    if (c.t === 'cyl') { if (inWay(c.x, c.z, c.r) || hit(c.x, c.z, c.r + m)) return false; for (let i = 0; i < 12; i++) if (hit(c.x + Math.sin((i / 12) * TAU) * c.r, c.z + Math.cos((i / 12) * TAU) * c.r, m)) return false; return true; }
    const nx = Math.ceil(c.hx / 0.3), nz = Math.ceil(c.hz / 0.3); for (let i = -nx; i <= nx; i++) for (let j = -nz; j <= nz; j++) { const [x, z] = toWorld(c.x, c.z, c.yaw, (i / nx) * c.hx, (j / nz) * c.hz); if (hit(x, z, m) || inWay(x, z, 0.05)) return false; } return true;
  };

  // --- Placing ------------------------------------------------------------------------------------------------------
  const ground = (x: number, z: number): number => base.height(x, z), seed = (): number => Math.floor(q() * 1e9);
  const make = (kind: string, x: number, z: number, yaw: number, p?: Record<string, number>, scale = 1, dy = 0): Placement => ({ kind, x, y: ground(x, z) + dy, z, yaw, scale, seed: seed(), p });
  /** Places a solid thing where it has room, and says whether it had. */
  const put = (kind: string, x: number, z: number, yaw = 0, p?: Record<string, number>, scale = 1): boolean => {
    const pl = make(kind, x, z, yaw, p, scale), own = solidsFor(pl);
    if (!own.length) { flat.push(pl); return true; }
    if (!own.every((c) => free(c, 0.12))) { refused++; return false; }
    own.forEach(block); solid.push(pl); return true;
  };
  const lay = (kind: string, x: number, z: number, yaw = 0, p?: Record<string, number>, scale = 1, dy = 0): void => { if (!hit(x, z, 0.25)) flat.push(make(kind, x, z, yaw, p, scale, dy)); };
  const mark = (n: MarkName, x: number, z: number, w: number, l = w, yaw = q() * TAU): void => { marks.push({ i: MARKS.indexOf(n), x, y: ground(x, z), z, yaw, w, l }); };
  const glow = (x: number, z: number, h: number, k = 1): void => { lights.push({ x, y: ground(x, z) + h, z, r: 1, g: 0.55, b: 0.2, intensity: 6 * k, radius: 7, kind: 'candle' }); };
  const flowers = (x: number, z: number, R: number, n: number): void => { for (let i = 0; i < n; i++) { const a = q() * TAU, d = R * Math.sqrt(q()), fx = x + Math.cos(a) * d, fz = z + Math.sin(a) * d; if (!hit(fx, fz, 0.1) && !(Math.hypot(fx, fz) > 120 && (t.road.nearest(fx, fz)?.d ?? 99) < 3)) lay('flowers', fx, fz, q() * TAU, { v: Math.floor(q() * 4) }, range(q, 0.75, 1.2)); } };
  const vigil = (x: number, z: number, yaw: number): void => { if (!put('vigil', x, z, yaw)) return; const s = Math.sin(yaw), c = Math.cos(yaw); mark('wax', x + s * 0.4, z + c * 0.4, 0.9); mark('petals', x + s * 0.7, z + c * 0.7, 1.9); glow(x + s * 0.25, z + c * 0.25, 0.62); };
  const statue = (x: number, z: number, yaw: number, pose: number, scale = 1): boolean => { if (!put('statue', x, z, yaw, { pose }, scale)) return false; if (pose === 2) glow(x + Math.sin(yaw) * 0.5, z + Math.cos(yaw) * 0.5, 2.5 * scale, 1.3); mark('moss', x + 0.3, z - 0.2, 2.6); return true; };
  const grove = (x: number, z: number, yaw: number, w: number, d: number, h: number, tree = 0.62): void => { if (!put('terrace', x, z, yaw, { w, d, h })) return; if (tree) solid.push({ ...make('dead', x, z, q() * 6, undefined, tree), y: ground(x, z) + h - 0.05 }); mark('leaves', x + d * 0.5, z + d * 0.5, 2.6); };
  const dirt = (n: number, spot: () => [number, number], kinds: MarkName[], lo: number, hi: number): void => { for (let i = 0; i < n; i++) { const [x, z] = spot(); mark(pick(q, kinds), x, z, range(q, lo, hi)); } };
  /** Metres along the main street, from -112 on, that are laid with something else. */
  const INLAID = [[62.3, 65.7], [72.6, 76.3]];
  /** Paving furniture along a street from a to b: gutters on both sides, wheel stones down the middle, and years of dirt. */
  const street = (ax: number, az: number, bx: number, bz: number, half: number, way: boolean): void => {
    const len = Math.hypot(bx - ax, bz - az), ux = (bx - ax) / len, uz = (bz - az) / len, yaw = Math.atan2(-uz, ux);
    for (let s = 4; s < len; s += 8) { for (const e of [-1, 1]) lay('gutter', ax + ux * s - uz * half * e, az + uz * s + ux * half * e, yaw, { len: 8, red: q() < 0.35 ? 1 : 0 }); if (!way) continue;
      // The wheel stones end where a rosette or a row of slabs lies in the street.
      const own = make('wheelway', ax + ux * s, az + uz * s, yaw, { len: 8 }); let from = s - 4;
      for (const [a, b] of [...INLAID, [s + 4, s + 4]]) { const to = Math.min(s + 4, Math.max(from, a)), len = Math.round((to - from) * 10) / 10; if (len > 0.8) flat.push({ ...own, x: ax + ux * (from + len / 2), z: az + uz * (from + len / 2), p: { len } }); from = Math.max(from, Math.min(b, s + 4), to); }
    }
    for (let s = 7; s < len - 3; s += range(q, 9, 17)) { const o = (q() < 0.5 ? -1 : 1) * half * range(q, 0.5, 0.62); const turn = q() * 6, r = q() < 0.5 ? 0.7 : 0.95; if (!way || !INLAID.some(([a, b]) => s > a - 1 && s < b + 1)) lay('mend', ax + ux * s - uz * o, az + uz * s + ux * o, turn, { r }); }
    for (let s = 2; s < len; s += range(q, 3.2, 5.6)) { const o = range(q, -half, half) * 0.8; mark(pick(q, ['damp', 'damp', 'water', 'water', 'moss', 'fewleaves', 'leaves', 'straw', 'papers', 'spatter', 'fewleaves'] as MarkName[]), ax + ux * s - uz * o, az + uz * s + ux * o, range(q, 1.4, 3.4)); }
  };

  // --- Gravehaven: every front ---------------------------------------------------------------------------------------
  for (const h of base.settlements) {
    if (h.kind !== 'house' || Math.hypot(h.x, h.z) > 118) continue;
    const w = h.p!.w, d = h.p!.d, at = (lx: number, off: number): [number, number] => toWorld(h.x, h.z, h.yaw, lx, d / 2 + off), sick = !h.p!.grand && q() < 0.24;
    for (const e of [-1, 1]) {
      if (q() > 0.8) continue;
      const kind = pick(q, ['terrace', 'terrace', 'terrace', 'terrace', 'urn', 'coffins', 'vigil', 'vigil'] as const);
      if (kind === 'terrace') { const len = 1.7 + Math.floor(q() * 3) * 0.4, [x, z] = at(e * (w / 2 - len / 2 - 0.15), 0.74); if (len < w / 2 - 1.1) put('terrace', x, z, h.yaw, { w: len, d: 1.2, h: 0.42 + Math.floor(q() * 3) * 0.15 }); }
      else if (kind === 'vigil') { const [x, z] = at(e * (w / 2 - 0.8), 0.42); vigil(x, z, h.yaw); }
      else { const [x, z] = at(e * (w / 2 - 0.95), kind === 'coffins' ? 0.98 : 0.72); put(kind, x, z, kind === 'coffins' ? h.yaw + HP : h.yaw, kind === 'coffins' ? { n: 2 } : undefined, kind === 'coffins' ? 0.9 : 1); }
    }
    if (sick) { const [x, z] = at(0, 2.2); mark('strawwet', x, z, range(q, 3, 4.2), range(q, 2, 2.8), h.yaw); if (q() < 0.6) { const [a, b] = at(range(q, -1, 1), 3.6); mark('drag', a, b, 1.5, range(q, 3, 5), h.yaw + range(q, -0.5, 0.5)); } }
    else if (q() < 0.5) { const [x, z] = at(range(q, -2, 2), range(q, 1.6, 3)); mark(pick(q, ['straw', 'papers', 'fewleaves', 'leaves', 'moss'] as MarkName[]), x, z, range(q, 1.6, 2.8)); }
  }

  // --- The main street -----------------------------------------------------------------------------------------------
  street(0, -112, 0, -28, 3.36, true);
  put('barricade', -3.3, -105.5, 0.12, { w: 2.5 }); put('barricade', 3.4, -103, -0.3, { w: 2.5 }); put('notice', 4.45, -101.4, -HP); put('deadcart', -3.05, -98.4, 0.06, { n: 4 }); mark('drag', -1.6, -102, 1.6, 6, 0.2); mark('papers', 3.2, -101, 2.6); mark('papers', 2.4, -96, 2.4); mark('strawwet', -2.4, -99, 3.6, 4.4, 0.1);
  statue(3.05, -92.6, -HP, 3); vigil(2.55, -90.9, -HP); put('chainrow', 3, -88.4, HP, { len: 4 }); put('wheelpole', -3.05, -91.2); mark('spatter', -2.8, -91.2, 2.4); mark('burnt', -1.2, -86, 2.8); put('censer', -2.95, -85.6);
  // The joiner cannot keep up, so his work stands in the road.
  put('coffins', 3.0, -85, 0.08, { n: 4 }); put('coffins', 3.05, -81.7, -0.12, { n: 3 }); put('bier', 2.9, -78.6, 0.1); mark('straw', 2, -82, 3.4); mark('pool', 1.2, -79.6, 1.9); mark('drag', 0.7, -76.4, 1.5, 6, -0.16);
  put('carriage', -3.1, -70.2, 0.05); mark('drag', -0.6, -72.4, 1.4, 4.6, 0.8); mark('pool', 0.4, -70.7, 2.3); mark('spatter', -0.2, -73.2, 2.6); mark('claws', 1.5, -71.2, 1.5); mark('papers', -0.7, -75.6, 2.6); mark('damp', 2, -73.6, 4.2);
  statue(3.0, -73.8, -HP, 0); vigil(2.6, -75.5, -HP); put('rail', 3.3, -69.7, HP, { len: 3.4 }); mark('moss', 2.6, -70.6, 3); mark('leaves', 3.1, -75.4, 2.4);
  put('cistern', 3.15, -53.2); mark('water', 0.9, -52.2, 3.2); mark('moss', 2.4, -51.4, 3.4); for (const [z, a, k] of [[-56.6, 0, 1], [-52.4, 0.7, 1], [-49.6, 2.2, 1.1]] as const) put('cage', -3.1, z, a, undefined, k); statue(-2.95, -45.4, HP, 1); vigil(-2.5, -43.8, HP); put('chainrow', -3, -47.4, HP, { len: 2 });
  put('deadcart', 3.1, -43, Math.PI + 0.1, { n: 3 }); mark('drag', 1, -39.8, 1.5, 6.6, 0.3); mark('strawwet', 2.6, -43, 3.4); lay('slabs', 0, -37.6, 0, { n: 3 }); statue(3.05, -31.4, -HP, 2); statue(-3.05, -30.4, HP, 4); mark('petals', 0, -34, 3.4); lay('rosette', 0, -48, 0, { r: 1.5 }, 1, 0.035);

  // --- The square ----------------------------------------------------------------------------------------------------
  // The fountain stands in a ring of mourners. Chains join them in pairs and leave the four ways open.
  for (let i = 0; i < 8; i++) { const a = (i + 0.5) * (Math.PI / 4), x = Math.sin(a) * 10.4, z = -3 + Math.cos(a) * 10.4; if (i % 2) put('urn', x, z, a, undefined, 1.1); else statue(x, z, a + Math.PI, [0, 2, 3, 1][i >> 1]); if (i % 2 === 0) { const m = a + Math.PI / 8; put('chainrow', Math.sin(m) * 9.62, -3 + Math.cos(m) * 9.62, m, { len: 5.6 }); } }
  for (let i = 0; i < 5; i++) { const a = i * 1.2566 + 0.5; vigil(Math.sin(a) * 3.75, -3 + Math.cos(a) * 3.75, a); }
  for (const [x, z, a, w, d, h, k] of [[-18.4, -21.4, 0.05, 6, 3, 0.74, 0.74], [18, -22.4, -0.06, 6, 3, 0.7, 0.68], [-18.4, 20.8, 0, 6, 3, 0.8, 0.7], [17.6, 21, 0, 6, 3, 0.72, 0.76], [-23, -2.6, HP, 6, 2.4, 0.6, 0.7]] as const) grove(x, z, a, w, d, h, k);
  put('obelisk', -8.2, -21.6, 0.2); lay('slabs', 0, -19.4, 0, { n: 5 }); lay('slabs', 0, -17, 0, { n: 5 });
  for (const s of [-1, 1]) { for (const z of [-24, -16]) lay('gutter', s * 3.36, z, HP, { len: 8, red: s < 0 ? 1 : 0 }); for (const e of [-1, 1]) for (const x of [13.6, 21.6]) lay('gutter', s * x, -3 + e * 2, 0, { len: 8, red: s < 0 ? 1 : 0 }); }
  for (const [x, z, R] of [[-7.4, -15.6, 0.95], [-15.6, -9.6, 0.95], [12.8, -16.2, 0.95], [9.6, -13.6, 0.7], [-12.8, 11.8, 0.95], [13.4, 11.4, 0.95], [6.2, 12.6, 0.7], [-6.6, 13, 0.95], [23.6, -2.6, 0.95]] as const) lay('mend', x, z, q() * 6, { r: R });
  put('wheelpole', 8.6, -21.4); put('notice', -12.9, -11.6, 0.8); put('bed', -13, -23.8, 0.05, { w: 3.4, d: 1.4 }); statue(-4.6, -23.6, 0.5, 4); put('lowwall', 11.6, -24.6, 0.05, { len: 4 });
  mark('drag', -5.4, -14.4, 1.6, 7, 1.1); mark('pool', -7.7, -13.2, 2.4); mark('papers', -3.8, -13.6, 2.8); mark('leaves', -12.4, -18.4, 3.2); mark('damp', -5, -17, 5); mark('moss', -8.8, -17.2, 4); mark('straw', -10.8, -13.8, 3); mark('water', -2.2, -12.9, 3.2);
  // West side: the biers wait for a priest. East side: what the sick had touched was burned.
  for (let i = 0; i < 3; i++) put('bier', -23.4 + i * 2.1, 6.4, 0.05 - i * 0.06); put('coffins', -24, 3.4, 0.3, { n: 4 }); if (put('kneeler', -21.3, 9.4, Math.PI)) glow(-21.3, 9.2, 0.7, 1.4); mark('petals', -21, 6, 3.4); mark('strawwet', -21.6, 6.6, 5, 3.6, 0.1);
  mark('burnt', 20, 1.2, 6.4); mark('burnt', 21.4, 3, 4); if (put('brazier', 20.4, 1.4)) lights.push({ x: 20.4, y: t.cityY + 1.7, z: 1.4, r: 1, g: 0.5, b: 0.16, intensity: 24, radius: 13, kind: 'torch' }); put('deadcart', 22.4, 5.6, 2.4, { n: 2 }); put('coffins', 23.6, 0.4, 0.5, { n: 3 }); put('barricade', 18.6, 4.6, 0.9, { w: 2.5 }); put('carriage', 14.6, -21.8, 1.9);
  lay('rosette', 0, 14.6, 0, { r: 2.7 }); for (const s of [-1, 1]) { put('rail', s * 10.6, 20.4, 0, { len: 6 }); lay('slabs', s * 4.2, 16.6, 0, { n: 3 }); put('urn', s * 7, 19.2); vigil(s * 6.9, 23.6, Math.PI); mark('petals', s * 2, 18.4, 3); put('bed', s * 10.6, 22.6, 0, { w: 5, d: 1.4 }); }
  dirt(46, () => { const a = q() * TAU, d = range(q, 5, 24); return [Math.sin(a) * d, -3 + Math.cos(a) * d]; }, ['damp', 'damp', 'water', 'water', 'moss', 'moss', 'fewleaves', 'leaves', 'straw', 'papers', 'spatter', 'fewleaves'], 1.8, 4.4);

  // --- The cathedral: the dead who could not be buried in time wait in the aisles ---------------------------------------
  const nave = (kind: string, x: number, z: number, a: number, p?: Record<string, number>): boolean => { const n = solid.length, ok = put(kind, x, z, a, p); if (ok && solid.length > n) solid[n].y += 0.045; return ok; };
  lay('rosette', 0, 59, 0, { r: 1.35 }, 1, 0.05); for (let i = 0; i < 4; i++) lay('slabs', 0, 36.4 + i * 5.6, 0, { n: 2 }, 1, 0.055);
  for (const s of [-1, 1]) for (let i = 0; i < 7; i++) { const z = 37 + i * 6; if (i % 3 === 2) { if (nave('kneeler', s * 9.3, z, -s * HP)) glow(s * 9.1, z, 0.7); } else nave(i % 2 ? 'coffins' : 'bier', s * 8.8, z, q() * 0.3, i % 2 ? { n: 3 } : undefined); }
  for (const [n, x, z, w, l, a] of [['drag', 0.2, 38, 1.7, 7, 0.05], ['drag', 0.6, 45, 1.5, 6, -0.12], ['pool', 2.6, 49, 2.4, 2.4, 1], ['petals', -0.4, 43, 3, 3, 0], ['papers', -1.6, 53, 2.6, 2.6, 2], ['wax', -5, 40, 1.6, 1.6, 0], ['wax', 5, 52, 1.8, 1.8, 1], ['straw', 6.8, 40, 3, 3, 1], ['spatter', -2.2, 46.5, 2.4, 2.4, 0]] as const) mark(n, x, z, w, l, a);

  // --- Side streets, each closed by a landmark --------------------------------------------------------------------------
  for (const s of [-1, 1]) { street(s * 28, -3, s * 98, -3, 2, false); grove(s * 102.6, -3, HP, 5, 2.6, 0.8, 0.8); statue(s * 100, -3, -s * HP, s > 0 ? 3 : 0, 1.15); vigil(s * 99, -0.9, -s * HP); }
  for (const [k, x, z, a, n] of [['coffins', 43.6, -5.1, HP, 3], ['coffins', 57, -0.9, HP, 4], ['bier', 70.6, -5.2, HP, 0], ['coffins', 84.6, -0.9, HP, 3], ['deadcart', -44.4, -5.2, HP, 2], ['deadcart', -57.4, -0.85, -HP, 4], ['deadcart', -81.6, -0.85, HP, 0]] as const) put(k, x, z, a, n || k === 'deadcart' ? { n } : undefined);
  put('cage', 65.6, -0.9); put('censer', 78, -5); put('wheelpole', -63.2, -5.1); put('censer', -50.6, -0.9);
  mark('straw', 57.6, -2.6, 4, 2.6, HP); mark('drag', 49, -3.2, 1.5, 7, HP); mark('pool', 53.4, -3.6, 2); mark('strawwet', -57, -2.7, 4.6, 3, HP); mark('drag', -52, -3.1, 1.5, 6, HP);

  // --- Burial ground, paupers' field, cloister garth and physic garden ----------------------------------------------------
  statue(36.5, 50.6, Math.PI, 3, 1.35); for (let i = 0; i < 24; i++) { const x = range(q, 24, 54), z = range(q, 33, 76), k = q(); if (k < 0.3) statue(x, z, range(q, -0.2, 0.2), Math.floor(q() * 5), 0.8); else if (k < 0.75) put('bed', x, z, 0, { w: 0.9, d: 1.5 }); else if (put('kneeler', x, z, 0, undefined, 0.6)) glow(x, z, 0.5); }
  for (const p of base.settlements) if ((p.kind === 'grave' || p.kind === 'cross' || p.kind === 'tomb') && Math.hypot(p.x, p.z) < 118 && q() < 0.7) flowers(p.x, p.z + 0.9, 0.8, 3 + Math.floor(q() * 5));
  for (let i = 0; i < 6; i++) for (let j = 0; j < 7; j++) {
    const x = 25 + i * 6.3 + range(q, -0.6, 0.6), z = -94 + j * 6.7 + range(q, -0.7, 0.7), k = q(); if (!yard(x, z, 2) || (i === 3 && j === 3)) continue;
    if (k < 0.56) put('crosses', x, z, range(q, -0.15, 0.15), { n: 3 + Math.floor(q() * 2) }); else if (k < 0.7) put('dead', x, z, q() * 6, undefined, range(q, 0.7, 1.05)); else if (k < 0.8) put('coffins', x, z, q() * 3, { n: 2 }); else if (k < 0.87) put('cairn', x, z, q() * 6, undefined, 0.8); else if (k < 0.93) put('deadcart', x, z, q() * 6, { n: 4 });
    if (q() < 0.55) flowers(x, z + 1, 1.7, 7); if (q() < 0.3) mark('leaves', x + 1, z - 1, range(q, 2, 3.4));
  }
  put('fallen', 43.9, -73.9, 0.6); put('yardgate', 40, -47, 0, { w: 2.8 }); put('yardgate', -40, -47, 0, { w: 2.8 }); for (const c of [40, -40]) for (const s of [-1, 1]) for (let i = 0; i < 3; i++) put('rail', c + s * (4.8 + i * 5.7), -47, 0, { len: 5.4 });
  for (let i = 0; i < 4; i++) for (let j = 0; j < 4; j++) { const x = -27 - i * 8.6, z = -90 + j * 10.8; if (!yard(x, z, 3)) continue; if ((i + j) % 3 === 2) { put('lowwall', x, z, HP * (j % 2), { len: 5.6 }); put('dead', x + 2.4, z + 2, q() * 6, undefined, range(q, 0.75, 1)); } else grove(x, z, 0, 6, 3, 0.5 + 0.15 * Math.floor(q() * 3), (i * 3 + j) % 4 === 0 ? 0.7 : 0); flowers(x, z + 3, 2.2, 8); }
  put('cistern', -40, -73.6); statue(-31.4, -84.4, 0.6, 1); statue(-48.6, -63, 2.4, 4);
  put('cistern', -38, 54); for (const [x, z, a] of [[-46.2, 54, HP], [-29.8, 54, HP], [-38, 62.2, 0], [-38, 44.8, 0]] as const) grove(x, z, a, 6, 2.4, 0.66, 0); for (const [x, z] of [[-45.6, 61.6], [-30.4, 61.6], [-45.6, 46.4], [-30.4, 46.4]] as const) put('dead', x, z, q() * 6, undefined, 0.85); lay('court', -38, 54, 0, { w: 11, d: 11 }); statue(-38, 73, Math.PI, 2, 1.2); put('obelisk', -38, 36.4); put('fallen', -28, 68, 0.7); for (let i = 0; i < 5; i++) put('rail', -51.8 + i * 6.4, 31, 0, { len: 5.4 }); flowers(-38, 54, 12, 60);
  dirt(26, () => { const s = q() < 0.5 ? -1 : 1; return [s * range(q, 24, 56), q() < 0.5 ? range(q, 34, 76) : range(q, -96, -50)]; }, ['leaves', 'fewleaves', 'moss', 'damp', 'water'], 2, 4);

  // --- The road: warnings, graves and offerings on the verges, and years of wear between them ------------------------------
  const end = t.road.length, close = (s: number, m: number): boolean => base.pois.some((p) => Math.abs(p.s - s) < m), river = (x: number, z: number): boolean => t.riverDist(x, z) < 22;
  const set = (kind: string, s: number, off: number, turn = 0, p?: Record<string, number>, scale = 1): { x: number; z: number; yaw: number } | null => { const b = t.road.beside(s, off); return !river(b.x, b.z) && put(kind, b.x, b.z, b.yaw + turn, p, scale) ? b : null; };
  const trace = (n: MarkName, s: number, off: number, w: number, l = w, turn = q() * TAU): void => { const b = t.road.beside(s, off || 0.01); if (!river(b.x, b.z)) mark(n, b.x, b.z, w, l, b.yaw + turn); };
  const shine = (b: { x: number; z: number; yaw: number } | null, fwd: number, h: number, lamp: boolean): void => { if (!b) return; const x = b.x + Math.sin(b.yaw) * fwd, z = b.z + Math.cos(b.yaw) * fwd; if (lamp) lights.push({ x, y: ground(b.x, b.z) + h, z, r: 1, g: 0.56, b: 0.2, intensity: 16, radius: 13, kind: 'lamp' }); else glow(x, z, h, 1.2); };
  let turn = 0;
  for (let s = 150; s < end - 90; s += range(q, 11, 21)) {
    if (Math.abs(s - t.bridge.s) < 40 || close(s, 8)) continue;
    const side = q() < 0.5 ? -1 : 1, tame = s < 640 || s > end - 700, k = q(), o = side * range(q, 4.7, 5.8), b = t.road.beside(s, side * 5.6); if (q() < 0.5) flowers(b.x, b.z, 2.6, 9);
    if (turn++ % 5 === 0) { shine(set('lychlamp', s, side * 4.3, range(q, -0.3, 0.3)), 0.62, 1.95, true); if (q() < 0.6) set('crosses', s + 4.5, o, range(q, -0.2, 0.2), { n: 3 }); continue; }
    if (k < (tame ? 0.26 : 0.1)) { const p = t.road.beside(s, o); if (!river(p.x, p.z)) statue(p.x, p.z, p.yaw + range(q, -0.3, 0.3), Math.floor(q() * 5)); set('lowwall', s + 4.4, side * 5, range(q, -0.08, 0.08), { len: 4 }); trace('petals', s, side * 3.6, 2); }
    else if (k < 0.24) set('crosses', s, o + side * 0.4, range(q, -0.25, 0.25), { n: 3 + Math.floor(q() * 2) });
    else if (k < 0.34) { set('gibbet', s, side * 5.6, range(q, -0.4, 0.4)); trace('spatter', s, side * 4, 1.9); trace('damp', s, side * 4, 3); }
    else if (k < 0.45) { shine(set('cairn', s, o, range(q, -0.4, 0.4)), 0.7, 0.8, false); trace('spatter', s + 1, side * 3.4, 1.6); }
    else if (k < 0.52) { set('fallen', s, side * 6.2, range(q, -0.6, 0.6)); trace('moss', s, side * 3.6, 3); }
    else if (k < 0.6) { shine(set('shrine', s, side * 5.6, range(q, -0.15, 0.15), undefined, 0.86), 0.5, 1.5, false); trace('wax', s, side * 4.3, 1); trace('petals', s + 0.6, side * 4, 2); }
    else if (k < 0.67) { set('wheelpole', s, o, 0); set('barricade', s + 3.6, side * 5, range(q, -0.4, 0.4), { w: 2.5 }); }
    else if (k < 0.74) { set('deadcart', s, side * 5.6, range(q, 0.9, 2.2), { n: [0, 2, 3, 4][Math.floor(q() * 4)] }); trace('drag', s + 3, side * 1.6, 1.5, 6, range(q, 1.2, 1.9)); trace('pool', s + 1, side * 3.4, 1.9); }
    else if (k < 0.86) { set('lowwall', s, side * 5, range(q, -0.12, 0.12), { len: pick(q, [4, 5.6]) }); const p = t.road.beside(s + 5.4, side * 5.2); if (!river(p.x, p.z)) statue(p.x, p.z, p.yaw + range(q, -0.4, 0.4), Math.floor(q() * 5), 0.9); }
    else { set('coffins', s, side * 5, range(q, 0.8, 2.2), { n: 2 }); trace('straw', s, side * 3.8, 2.4); }
  }
  for (const side of [-1, 1]) for (let s = 124; s < end - 60; s += range(q, 3, 8)) { if (Math.abs(s - t.bridge.s) < 30 || close(s, 5)) continue; const b = t.road.beside(s, side * range(q, 3.35, 3.6)); lay('kerb', b.x, b.z, b.yaw + HP * 0 + range(q, -0.05, 0.05), { len: 2.4 }); s += 2.4; }
  // Roots break the paving where the wood is old, and every stretch keeps the marks of whatever used it last.
  for (let s = 128; s < end - 60; s += range(q, 4, 8)) {
    if (Math.abs(s - t.bridge.s) < 30) continue;
    const { z } = t.road.at(s), wood = z < -620 && z > -4400, side = q() < 0.5 ? -1 : 1, k = q(), along = HP + range(q, -0.12, 0.12);
    if (wood && q() < 0.36) { const b = t.road.beside(s, side * range(q, 3.3, 4.3)); lay('roots', b.x, b.z, b.yaw + range(q, -0.5, 0.5), { l: pick(q, [2.8, 3.8]) }); }
    // The shader draws the ruts of the road itself, all along it, from Terrain/way_*.png.
    if (k < 0.3) { range(q, 0.1, 0.8); range(q, 6, 9); } else if (k < 0.5) trace(wood ? 'leaves' : 'fewleaves', s, side * range(q, 1.6, 3.4), range(q, 1.8, 3)); else if (k < 0.62) trace('moss', s, side * range(q, 0.4, 3), range(q, 2, 3.6)); else if (k < 0.76) trace('water', s, side * range(q, 0.3, 2.2), range(q, 1.8, 3.6)); else if (k < 0.84) trace('damp', s, side * range(q, 0, 2), range(q, 2.4, 4)); else if (k < 0.89) trace('claws', s, side * range(q, 0.4, 2), range(q, 1.2, 1.9)); else if (k < 0.93) { trace('drag', s, side * range(q, 0.3, 1.6), 1.4, range(q, 4, 7), along + side * 0.4); trace('pool', s + 2.5, side * 1.4, 1.7); } else trace('papers', s, side * 1.6, 2.4);
  }

  // --- Saint Veyr's -------------------------------------------------------------------------------------------------------
  const ax = t.abbey.x, az = t.abbey.z; lay('court', ax, az + 14, 0, { w: 7, d: 9 });
  for (const s of [-1, 1]) { put('rail', ax + s * 7.6, az + 26, HP, { len: 5.4 }); put('bed', ax + s * 9.2, az + 26.4, 0, { w: 1.7, d: 5 }); put('urn', ax + s * 4.6, az + 37); }
  for (const [x, z, a, k, c] of [[-5.6, 22.6, HP, 0, 1.15], [5.4, 22.4, -HP, 2, 1.15], [-5.8, 29.2, HP, 3, 1.15], [5.8, 30, -HP, 1, 1.15], [19.4, 31.6, Math.PI, 3, 1.3], [-12.6, 24.6, 0.8, 4, 1]] as const) statue(ax + x, az + z, a, k, c);
  grove(ax - 13.6, az + 30.6, 0, 6, 3, 0.65, 0.7); put('lowwall', ax + 12.6, az + 36, 0, { len: 5.6 }); put('cage', ax - 9.4, az + 20.6); put('coffins', ax - 15.8, az + 11.6, 0.4, { n: 3 }); put('coffins', ax - 13.6, az + 8.8, 1.8, { n: 2 }); put('bier', ax + 9.4, az + 9.6, 0.2); put('censer', ax + 4.6, az + 17.4); put('fallen', ax + 13, az + 24.4, -0.8);
  for (const [x, z, a] of [[-4.4, 12.4, 0], [7.6, 12.4, 0], [14.8, 21.8, -0.4]] as const) vigil(ax + x, az + z, a);
  for (const [n, x, z, w, l, a] of [['drag', 0.6, 19, 1.5, 8, 0.1], ['pool', 1.4, 24.4, 2, 2, 0], ['petals', 0, 31, 3, 3, 0], ['wax', -4.4, 13, 1.2, 1.2, 0], ['water', -2.6, 26, 3, 3, 1], ['damp', 3, 27, 4, 4, 0], ['papers', 2.6, 13.6, 2.4, 2.4, 1]] as const) mark(n, ax + x, az + z, w, l, a);
  // --- Under the city gate ------------------------------------------------------------------------------------------------
  // The gatehouse has four lanterns. The browser version lights only the two outside.
  // Last of all, so that nothing before it gets other random numbers.
  for (const s of [-1, 1]) { lights.push({ x: s * 3.75, y: t.cityY + 3.25, z: -112.95, r: 1, g: 0.5, b: 0.16, intensity: 26, radius: 15, kind: 'torch' }); }

  return settle({ removed, solid, flat, marks, lights, refused, tools: { base, free, hit, inWay, block, mark, ground } }, (now, things) => {
    // Whatever is laid over the dressing later finds room among the things as they stand now.
    cells.clear();
    for (const p of [...now.settlements, ...things]) {
      for (const c of solidsFor(p)) { block(c); if (p.kind === 'church' && c.t === 'box') block({ ...c, hx: c.hx + 0.45, hz: c.hz + 0.45 }); }
      // A mound of earth or a fallen shaft reaches past its solid.
      const k = COVERS[p.kind]; if (!k) continue; const wide = p.kind === 'crosses' ? ((p.p!.n ?? 1) - 1) * 0.525 : 0, [x, z] = toWorld(p.x, p.z, p.yaw, ((k[0] + k[1]) / 2) * p.scale, ((k[2] + k[3]) / 2) * p.scale); block({ t: 'box', x, y: p.y + 0.2, z, hx: ((k[1] - k[0]) / 2 + wide) * p.scale, hy: 0.2, hz: ((k[3] - k[2]) / 2) * p.scale, yaw: p.yaw });
    }
  });
}
