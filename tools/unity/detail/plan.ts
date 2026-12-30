import type { Collider, Placement } from '@tln/game/world/types';
import { CHUNK, toWorld } from '@tln/game/world/types';
import { placementId } from '@tln/game/world/worldMap';
import { makeRng, pick, range } from '@tln/shared/math';
import { dress, under, type Dressing, type MarkName } from '../dressing/plan';
import { solidsFor } from '../dressing/solids';
import { before, front } from './front';
import { TRADES } from './kit/street';
import { OPEN } from './open';
import { DETAIL_KINDS } from './solids';
import { STORIES, type Part, type Story } from './stories';

/*
 * The detail pass, laid over the dressing in the same way that the dressing is laid over the world of the browser game:
 * hand-made scenes first (./stories.ts), then what every household, street and stretch of road leaves behind by rule.
 * Everything is deterministic, everything solid is tested against what stands there, and nothing narrows a way below 3 m.
 */

/** Pictures of the wall atlas, in the order of ./walls.ts. */
export const WALL_MARKS = ['run', 'rise', 'soot', 'moss', 'rust', 'cross', 'hands', 'tally', 'crack', 'bill', 'claw', 'wax', 'lime', 'spray', 'lichen', 'splash'] as const;
export type WallMark = (typeof WALL_MARKS)[number];
/** A mark on a wall. `yaw` is the way the wall faces, and `y` the middle of the picture. */
export interface Wall { i: number; x: number; y: number; z: number; yaw: number; w: number; h: number }
/** Something that moves by itself. See ./life.ts. */
export interface Living { kind: 'smoke' | 'drip' | 'moth' | 'eddy' | 'candle' | 'runnel' | 'fly' | 'steam'; x: number; y: number; z: number; yaw: number; size: number }
/** `lean` is the slope of the ground under each thing that lies on it, rising along x and z. What stands as a solid goes down to the lowest ground instead. */
export interface Detail extends Dressing { lean: Map<Placement, [number, number]>; walls: Wall[]; living: Living[]; told: { story: Story; x: number; z: number; missing: string[] }[]; count: Record<string, number> }

const TAU = Math.PI * 2, HP = Math.PI / 2;
let made: Detail | null = null;

export function detailed(): Detail {
  if (made) return made;
  const d = dress(), { base, free, hit, inWay, block, mark, ground } = d.tools, t = base.terrain, q = makeRng(41203);
  const walls: Wall[] = [], living: Living[] = [], told: Detail['told'] = [], count: Record<string, number> = {}, small: [number, number, number][] = [], cells = new Map<string, [number, number, number][]>();
  const seed = (): number => Math.floor(q() * 1e9), key = (x: number, z: number): string => `${Math.floor(x / 4)},${Math.floor(z / 4)}`;
  const crowded = (x: number, z: number, r: number): boolean => { for (let i = -1; i <= 1; i++) for (let j = -1; j <= 1; j++) for (const [a, b, k] of cells.get(`${Math.floor(x / 4) + i},${Math.floor(z / 4) + j}`) ?? []) if ((a - x) ** 2 + (b - z) ** 2 < (k + r) ** 2) return true; return false; };
  const keepFree = (x: number, z: number, r: number): void => { const k = key(x, z), l = cells.get(k); if (l) l.push([x, z, r]); else cells.set(k, [[x, z, r]]); small.push([x, z, r]); };
  // Things of the dressing that have no solid, but that something else must not stand in.
  for (const p of d.flat) if (['mend', 'rosette', 'roots'].includes(p.kind)) keepFree(p.x, p.z, 0.35);
  /** People come and go through their own doors, so the step before each stays free of anything solid. */
  const steps = base.settlements.filter((h) => h.kind === 'house').map((h) => before(h, front(h).x, 1.15)), onStep = (c: Collider): boolean => { const R = c.t === 'cyl' ? c.r : Math.hypot(c.hx, c.hz); return steps.some(([x, z]) => { if (Math.hypot(x - c.x, z - c.z) > R + 1.5) return false; if (c.t === 'cyl') return true; const s = Math.sin(c.yaw), k = Math.cos(c.yaw), dx = x - c.x, dz = z - c.z; return Math.abs(dx * k - dz * s) < c.hx + 1.4 && Math.abs(dx * s + dz * k) < c.hz + 1.4; }); };
  /** Slope over the footprint of a thing, in metres. Nothing is set down where one side would hang in the air. */
  const tilt = (x: number, z: number, r: number): number => { const h = [0, 1, 2, 3].map((i) => ground(x + Math.sin(i * HP) * r, z + Math.cos(i * HP) * r)); return Math.max(...h) - Math.min(...h); };
  const lean: Detail['lean'] = new Map();
  /** The pavement before a house lies 2 cm above the street. */
  const fronts = base.settlements.filter((h) => h.kind === 'house'), paved = (x: number, z: number): number => (fronts.some((h) => { const dx = x - h.x, dz = z - h.z; if (Math.abs(dx) + Math.abs(dz) > 16) return false; const s = Math.sin(h.yaw), c = Math.cos(h.yaw), out = dx * s + dz * c - h.p!.d / 2; return Math.abs(dx * c - dz * s) < h.p!.w / 2 && out > 0 && out < 1.55; }) ? 0.02 : 0);
  /** Lays a small thing on the ground: along its slope, and so low that no side of it hangs in the air. */
  const rest = (p: Placement, r: number): Placement => {
    const e = Math.max(0.45, r * 0.8), gx = (ground(p.x + e, p.z) - ground(p.x - e, p.z)) / (2 * e), gz = (ground(p.x, p.z + e) - ground(p.x, p.z - e)) / (2 * e), y = ground(p.x, p.z);
    let low = 0; for (let i = 0; i < 8; i++) { const dx = Math.sin(i * 0.7854) * e, dz = Math.cos(i * 0.7854) * e; low = Math.min(low, ground(p.x + dx, p.z + dz) - y - gx * dx - gz * dz); }
    if (Math.hypot(gx, gz) > 0.01) lean.set(p, [gx, gz]); p.y = y + Math.max(low, -0.08) + paved(p.x, p.z) + 0.008; return p;
  };
  const add = (p: Placement, into: Placement[]): void => { into.push(p); count[p.kind] = (count[p.kind] ?? 0) + 1; };

  /** Low solid things that would vanish into a slope. */
  const LOWLY = new Set(['chattel', 'coldcamp', 'barrow', 'mortar']);
  const woods = new Map<string, readonly Placement[]>();
  /** Whether a trunk or a rock of the wild wood stands there. */
  const grown = (x: number, z: number, r: number): boolean => { if (Math.hypot(x, z) < 170) return false; const cx = Math.floor(x / CHUNK), cz = Math.floor(z / CHUNK); for (let i = -1; i <= 1; i++) for (let j = -1; j <= 1; j++) { const k = `${cx + i},${cz + j}`; const l = woods.get(k) ?? base.scatter(cx + i, cz + j); woods.set(k, l); if (l.some((t) => t.kind !== 'sapling' && Math.hypot(t.x - x, t.z - z) < ({ oak: 0.95, oldoak: 2, pine: 0.5, dead: 0.55, rock: 1.05 }[t.kind] ?? 0.5) * t.scale + r)) return true; } return false; };
  /** Sets a thing on the ground where it has room. `need` 0 lets small things of one scene stand close together. */
  const put = (kind: string, x: number, z: number, yaw: number, p?: Record<string, number>, o: { scale?: number; near?: number; steep?: number } = {}): boolean => {
    const k = DETAIL_KINDS[kind], R = k.room * (o.scale ?? 1); if (grown(x, z, R * 0.6)) return false;
    const pl: Placement = { kind, x, y: ground(x, z), z, yaw, scale: o.scale ?? 1, seed: seed(), p }, own = solidsFor(pl);
    if (tilt(x, z, Math.max(0.3, R * 0.8)) > (o.steep ?? 0.16) + R * 0.1 || crowded(x, z, R * (o.near ?? 1))) return false;
    if (own.length) { if (!own.every((c) => free(c, 0.08) && !onStep(c))) return false; const ring = [0, 1, 2, 3, 4, 5, 6, 7].map((i) => ground(x + Math.sin(i * 0.7854) * R * 0.9, z + Math.cos(i * 0.7854) * R * 0.9)), [a, b] = under(pl, ground), lo = Math.min(a, ...ring), hi = Math.max(b, ...ring); if (hi - lo > (LOWLY.has(kind) ? 0.14 : 0.3)) return false; if (hi - lo > 0.01) pl.y = Math.min(pl.y, lo - 0.02); own.forEach(block); add(pl, d.solid); }
    else { for (let i = 0; i < 9; i++) { const a = (i / 8) * TAU, e = i < 8 ? R * 0.85 : 0; if (hit(x + Math.sin(a) * e, z + Math.cos(a) * e, kind === 'clutch' ? 0.12 : 0.05)) return false; } if (inWay(x, z, R * 0.6)) return false;
      // Where the ground breaks under a small thing, one half of it would hang or sink.
      rest(pl, R); if (pl.y < ground(x, z) - 0.055) { lean.delete(pl); return false; } add(pl, d.flat); }
    keepFree(x, z, R); return true;
  };
  /** Hangs a thing on a wall or in the air. */
  const hang = (kind: string, x: number, y: number, z: number, yaw: number, p?: Record<string, number>, scale = 1): void => add({ kind, x, y, z, yaw, scale, seed: seed(), p }, d.flat);
  const wall = (n: WallMark, x: number, y: number, z: number, yaw: number, w: number, h: number): void => { walls.push({ i: WALL_MARKS.indexOf(n), x, y, z, yaw, w, h }); };
  const live = (kind: Living['kind'], x: number, y: number, z: number, yaw = 0, size = 1): void => { living.push({ kind, x, y, z, yaw, size }); };
  const glow = (x: number, z: number, h: number, k = 1): void => { d.lights.push({ x, y: ground(x, z) + h, z, r: 1, g: 0.55, b: 0.2, intensity: 5 * k, radius: 6, kind: 'candle' }); };

  for (const p of d.flat) if (['slabs', 'court'].includes(p.kind) && Math.hypot(p.x, p.z) > 118) { rest(p, p.kind === 'court' ? 3.5 : 1.6); p.y += p.kind === 'court' ? 0.05 : 0.02; }

  // --- Scenes ----------------------------------------------------------------------------------------------------------
  for (const s of STORIES) {
    const b = s.s === undefined ? { x: s.x!, z: s.z!, yaw: s.yaw ?? 0 } : t.road.beside(s.s, s.off!), missing: string[] = [];
    // A scene may move a little along its wall or its verge to find room, but it stays whole.
    const spots: [number, number][] = [[0, 0]]; for (let i = 1; i <= 18; i++) for (const e of [1, -1]) for (const o of [0, 0.3, -0.25]) spots.push([e * i * 0.45, o]);
    const fits = ([ox, oz]: [number, number]): number => { let n = 0; for (const part of s.parts ?? []) { const [x, z] = toWorld(b.x, b.z, b.yaw, part[1] + ox, part[2] + oz), k = DETAIL_KINDS[part[0]], own = solidsFor({ kind: part[0], x, y: ground(x, z), z, yaw: b.yaw + (part[3] ?? 0), scale: 1, seed: 1, p: { v: part[4] ?? 0 } }); if (crowded(x, z, 0.1) || tilt(x, z, Math.max(0.3, k.room * 0.8)) > 0.3 || (own.length ? !own.every((c) => free(c, 0.08) && !onStep(c)) : inWay(x, z, k.room * 0.6) || Array.from({ length: 9 }, (_, i) => { const a = (i / 8) * TAU, e = i < 8 ? k.room * 0.85 : 0; return hit(x + Math.sin(a) * e, z + Math.cos(a) * e, 0.05); }).some(Boolean))) n++; } return n; };
    let best = spots[0], least = 99; for (const o of spots) { const n = fits(o); if (n < least) { least = n; best = o; } if (!n) break; }
    const to = (dx: number, dz: number): [number, number] => toWorld(b.x, b.z, b.yaw, dx + best[0], dz + best[1]);
    for (const [kind, dx, dz, turn, v, more] of (s.parts ?? []) as Part[]) { const [x, z] = to(dx, dz); if (!put(kind, x, z, b.yaw + (turn ?? 0), { v: v ?? 0, ...(more?.r ? { r: more.r } : {}) }, { scale: more?.s, near: 0.15, steep: 0.3 })) missing.push(kind); if (kind === 'vermin' || (kind === 'bones' && v !== 2)) live('fly', x, ground(x, z) + 0.2, z); }
    for (const [n, dx, dz, w, l, turn] of s.stains ?? []) { const [x, z] = to(dx, dz); mark(n as MarkName, x, z, w, l ?? w, b.yaw + (turn ?? q() * TAU)); }
    for (const [dx, dz, h] of s.glow ?? []) { const [x, z] = to(dx, dz); glow(x, z, h); live('candle', x, ground(x, z) + h - 0.1, z); }
    const [x, z] = to(0, 0); told.push({ story: s, x, z, missing });
  }

  // --- Every front in the city ------------------------------------------------------------------------------------------
  // One household lives behind each door, and what lies before it follows from who they are.
  const HOUSEHOLDS = ['trade', 'trade', 'trade', 'family', 'family', 'mourning', 'sick', 'sick', 'fled', 'poor', 'poor', 'careful'] as const, houses = base.settlements.filter((h) => h.kind === 'house');
  let trade = 0;
  for (const h of houses) {
    const f = front(h), open = OPEN[placementId(h)], abbey = h.z < -4000, kind = h.tag ? 'careful' : open === 'sickroom' ? 'sick' : open === 'stripped' ? 'fled' : open === 'workshop' ? 'trade' : abbey ? 'careful' : pick(q, HOUSEHOLDS), y0 = h.y, P = (lx: number, off: number): [number, number] => before(h, lx, off);
    const facing = (lx: number, y: number, off: number, n: WallMark, w: number, hh: number): void => { const [x, z] = P(lx, off); wall(n, x, y0 + y, z, h.yaw, w, hh); };
    const clear = (lx: number, room: number): boolean => Math.abs(lx - f.x) > f.w / 2 + room, end = f.half - 0.55, away = f.x > 0 ? -1 : 1;
    const stand = (k: string, lx: number, off: number, turn = 0, p?: Record<string, number>): boolean => { for (let i = 0; i < 15; i++) { const l = lx + (i % 2 ? 1 : -1) * Math.ceil(i / 2) * 0.55; if (Math.abs(l) > f.half - 0.2 || !clear(l, 0.15 + DETAIL_KINDS[k].room * 0.5)) continue; const [x, z] = P(l, off); if (put(k, x, z, h.yaw + turn, p)) return true; } return false; };

    // What water does to a wall: damp that rises, streaks below sills and at the ends of eaves, soot above the door lantern.
    for (let x = -f.half + 1; x < f.half - 0.6; x += range(q, 1.7, 2.6)) if (clear(x, 0.5) && q() < 0.75) facing(x, 0.55, 0.02, q() < 0.7 ? 'rise' : 'splash', range(q, 1.6, 2.6), range(q, 0.9, 1.5));
    for (const w of f.windows) if (q() < 0.8) facing(w.x + (q() - 0.5) * 0.5, 0.62, 0.02, 'run', range(q, 0.7, 1.3), range(q, 0.8, 1.05));
    for (let i = 0; i < f.windows.length + 1; i++) { const lx = range(q, -end, end); facing(lx, f.ground + range(q, 0.3, 0.8), f.out + 0.04, q() < 0.6 ? 'run' : 'lichen', range(q, 0.8, 1.6), range(q, 0.8, 1.2)); }
    if (q() < 0.45) facing(range(q, -end, end), range(q, 1.5, f.ground - 0.8), 0.02, 'crack', range(q, 1, 1.9), range(q, 1.2, 2)); if (q() < 0.3) facing(range(q, -end, end), range(q, 1, 2.2), 0.02, 'lime', range(q, 0.9, 1.7), range(q, 0.8, 1.4)); if (q() < 0.35) facing(away * end, range(q, 0.5, 1.4), 0.03, 'moss', range(q, 0.9, 1.6), range(q, 1.1, 2));

    // Rain: a pipe at the end that faces away from the door, and a drain or a wet run below it.
    if (!abbey && q() < 0.62) { const lx = away * (f.half - 0.32), butt = q() < 0.4 ? 1 : 0, [x, z] = P(lx, 0.02); if (!hit(...P(lx, butt ? 0.42 : 0.3), butt ? 0.3 : 0.12)) { hang('downpipe', x, y0 + 0.05, z, h.yaw, { h: f.ground - 0.25, v: butt }); if (butt) keepFree(...P(lx, 0.42), 0.36); const [dx, dz] = P(lx, 0.36); live('runnel', dx, y0 + (butt ? 0.9 : 0.12), dz, h.yaw, butt ? 0.5 : 1); if (!butt) { const [gx, gz] = P(lx, 1.55); if (!put('drain', gx, gz, h.yaw)) mark('water', gx, gz, 1.5); facing(lx, 0.9, 0.02, 'moss', 0.8, 1.6); } } }
    for (let i = 0; i < 2; i++) { const [x, z] = P(range(q, -end, end), f.out * (f.eaves > 5 ? 2 : 1) + 0.42); if (q() < 0.5) live('drip', x, y0 + f.eaves - 0.15, z); }
    if (q() < 0.4) { const [x, z] = P(range(q, -end, end), f.out + 0.02); hang('nest', x, y0 + f.ground + 2.85, z, h.yaw, { v: 1 }); }
    for (const e of [-1, 1]) if (q() < 0.4) { const [x, z] = P(f.x + e * (f.w / 2 - 0.02), -0.26); hang('web', x, y0 + f.h * 0.72, z, h.yaw + (e > 0 ? Math.PI : 0), { v: 0, s: 0.5 }); }

    // Trades hang a sign where it can be read along the street.
    if (kind === 'trade' || h.tag) {
      const v = h.tag?.includes('Lantern') ? 7 : h.tag?.includes('Apoth') ? 2 : h.tag?.includes('Guild') ? 11 : open === 'workshop' ? 8 : [0, 3, 4, 5, 6, 9, 10, 1, 11, 7][trade++ % 10], lx = Math.max(-end, Math.min(end, f.x + away * (f.w / 2 + 0.75))), y = y0 + Math.min(f.ground - 0.5, 3.3), [x, z] = P(lx, 0.02), [sx, sz] = P(lx, 0.72);
      // Turned a quarter, so that it hangs across the pavement.
      hang('bracket', x, y, z, h.yaw); hang('sign', sx, y, sz, h.yaw + HP, { v });
      if (!h.tag) { const side = f.windows.length ? f.windows[0].x : away * end; if (!stand('goods', side, 0.62, 0, { v })) stand('bushel', side, 0.5, 0, { v: v % 5 }); if (v === 8) stand('coffinwork', -away * (end - 0.8), 1, 0); }
      if (TRADES[v] === 'alehouse' || TRADES[v] === 'fishmonger') { const [hx, hz] = P(lx + away * 0.8, 0.45); if (Math.abs(lx + away * 0.8) < end) { hang('hanger', hx, y0 + 2.75, hz, h.yaw, { v: 3 }); hang('bracket', ...((): [number, number, number] => { const [a, c] = P(lx + away * 0.8, -0.25); return [a, y0 + 2.75, c]; })(), h.yaw); } }
    }
    if (kind === 'sick') { const e = f.x + f.w / 2 + 1.15 > f.half ? -1 : 1; if (open) facing(f.x + e * (f.w / 2 + 0.72), 1.75, 0.02, 'cross', 0.8, 0.8); else facing(f.x + 0.02, 1.55, -0.28, 'cross', 0.95, 0.95); facing(f.x - e * (f.w / 2 + 0.6), 1.3, 0.03, 'hands', 0.7, 0.8); stand('offering', f.x + away * (f.w / 2 + 0.6), 0.45, 0, { v: Math.floor(q() * 5) }); if (q() < 0.5) stand('vermin', range(q, -end, end), 0.7, q() * 6, { v: 0 }); }
    if (kind === 'fled') { facing(f.x - f.w / 2 - 0.4, 1.4, 0.03, 'tally', 0.8, 0.7); stand('chattel', range(q, -end, end), 0.75, range(q, -0.4, 0.4), { v: Math.floor(q() * 5) }); if (q() < 0.6) stand('dropped', range(q, -end, end), 1, q() * 6, { v: [0, 4, 5][Math.floor(q() * 3)] }); }
    if (kind === 'mourning') { stand('clutch', f.x + away * (f.w / 2 + 0.35), 0.35, 0, { v: Math.floor(q() * 3) }); stand('offering', f.x - away * (f.w / 2 + 0.6), 0.4, 0, { v: 1 + Math.floor(q() * 2) }); facing(f.x + away * (f.w / 2 + 0.4), 0.5, 0.02, 'wax', 0.7, 0.7); }
    if (kind === 'family') { stand('shoes', f.x + away * (f.w / 2 + 0.45), 0.24, 0, { v: 1 + Math.floor(q() * 3) }); if (q() < 0.7) stand('toy', range(q, -end, end), 0.8, q() * 6, { v: Math.floor(q() * 3) }); facing(f.x - away * (f.w / 2 + 0.55), 0.95, 0.03, 'tally', 0.7, 0.6); }
    if (kind === 'poor') { stand('barrow', range(q, -end, end), 0.95, HP + range(q, -0.2, 0.2), { v: Math.floor(q() * 3) }); stand('rubbish', away * (end - 0.4), 0.7, q() * 6, { v: h.p!.style === 0 ? 0 : 1 }); }
    if (kind !== 'fled' && q() < 0.7) stand('tools', q() < 0.5 ? away * (end - 0.3) : range(q, -end, end), 0.03, 0, { v: Math.floor(q() * 5) });
    if (q() < 0.35) { const lx = range(q, -end, end); if (clear(lx, 0.7) && !f.windows.some((w) => Math.abs(w.x - lx) < w.w / 2 + 0.6)) { const [x, z] = P(lx, 0.02); hang('board', x, y0 + 1.15, z, h.yaw, { v: Math.floor(q() * 3) }); } } else if (q() < 0.4) facing(range(q, -end, end), 1.5, 0.03, 'bill', 0.7, 0.8);
    if (!f.windows.length || q() < 0.35) { const lx = away * (end - 0.1), [x, z] = P(lx, 0.45), [a, c] = P(lx, -0.27); if (!(kind === 'trade' || h.tag)) { hang('bracket', a, y0 + 2.7, c, h.yaw); hang('hanger', x, y0 + 2.7, z, h.yaw, { v: [0, 1, 2, 4][Math.floor(q() * 4)] }); } }
    if (q() < 0.13 && f.half > 3.6) { const lx = -away * (end - 0.6), hgt = f.ground - 0.2; if (clear(lx, 0.4) && !hit(...P(lx, hgt * 0.26), 0.25)) { const [x, z] = P(lx, 0.02); hang('ladder', x, y0 + 0.05, z, h.yaw, { h: hgt }); keepFree(...P(lx, 0.7), 0.5); } }
    if (q() < 0.22) stand('hitch', range(q, -end, end), 1.55);
  }
  // --- What gathers round things ------------------------------------------------------------------------------------------
  // Nothing that people care about, fear or use stands alone for long. Each kind draws its own small company.
  const COMPANY: Record<string, { most: number; share: number; of: [string, number[]][] }> = {
    statue: { most: 2, share: 0.75, of: [['clutch', [0, 1, 2]], ['offering', [0, 1, 2, 4]], ['clutch', [1]]] }, vigil: { most: 2, share: 0.7, of: [['clutch', [0, 1]], ['offering', [0, 1, 2, 3]], ['toy', [1]]] }, shrine: { most: 3, share: 0.95, of: [['offering', [0, 1, 4]], ['clutch', [0, 1, 2]], ['exvoto', [0]], ['bones', [2]]] },
    lychlamp: { most: 2, share: 0.6, of: [['offering', [1, 4]], ['clutch', [1]], ['dropped', [0, 5]], ['shoes', [0]]] }, cairn: { most: 2, share: 0.7, of: [['bones', [1, 2, 4]], ['offering', [3]], ['clutch', [1]]] }, crosses: { most: 1, share: 0.5, of: [['clutch', [1]], ['shoes', [0, 1]], ['toy', [1]], ['offering', [1]]] }, grave: { most: 1, share: 0.4, of: [['clutch', [0, 1]], ['offering', [1, 2]], ['web', []]] }, tomb: { most: 2, share: 0.8, of: [['clutch', [2]], ['offering', [0]]] }, cross: { most: 1, share: 0.5, of: [['clutch', [1]], ['offering', [1]]] },
    coffins: { most: 2, share: 0.75, of: [['shoes', [0, 1]], ['clutch', [0, 1]], ['tools', [1]], ['offering', [1, 2]], ['dropped', [3]]] }, bier: { most: 2, share: 0.7, of: [['clutch', [0]], ['shoes', [0]], ['offering', [1]]] }, deadcart: { most: 2, share: 0.85, of: [['shoes', [0, 1, 2]], ['dropped', [3, 4]], ['vermin', [0]], ['bones', [1, 4]]] }, carriage: { most: 3, share: 1, of: [['chattel', [0]], ['dropped', [4]], ['shoes', [0]]] }, kneeler: { most: 1, share: 0.6, of: [['clutch', [1]], ['shoes', [0]], ['offering', [1]]] },
    gibbet: { most: 2, share: 0.9, of: [['bones', [1, 4]], ['vermin', [1]], ['nest', [0]], ['shoes', [0]]] }, wheelpole: { most: 1, share: 0.7, of: [['bones', [1, 4]], ['vermin', [1]]] }, barricade: { most: 2, share: 0.6, of: [['dropped', [0, 2, 3]], ['rubbish', [0]], ['bones', [0]]] }, fallen: { most: 2, share: 0.7, of: [['nest', [0]], ['rubbish', [0]], ['web', []]] }, lowwall: { most: 1, share: 0.45, of: [['rubbish', [0]], ['nest', [2]], ['bones', [1]], ['web', []]] }, ruinwall: { most: 1, share: 0.7, of: [['rubbish', [0]], ['nest', [0, 2]], ['bones', [0]]] },
    well: { most: 2, share: 1, of: [['tools', [3]], ['dropped', [3]], ['shoes', [0]]] }, cistern: { most: 2, share: 1, of: [['tools', [3]], ['vermin', [2]]] }, m_stallfood: { most: 3, share: 1, of: [['bushel', [0, 1, 3]], ['dropped', [4]], ['vermin', [0]]] }, m_stallcloth: { most: 2, share: 1, of: [['bushel', [3]], ['chattel', [3]], ['shoes', [2]]] }, stall: { most: 2, share: 1, of: [['bushel', [0, 1]], ['goods', [5]], ['barrow', [1]]] }, monument: { most: 3, share: 1, of: [['offering', [0, 3]], ['clutch', [2]], ['bones', [2]]] }, obelisk: { most: 3, share: 1, of: [['offering', [0]], ['clutch', [2]], ['clutch', [1]]] },
    barrel: { most: 1, share: 0.5, of: [['bushel', [2, 4]], ['vermin', [0]], ['tools', [0]]] }, crates: { most: 1, share: 0.5, of: [['dropped', [3, 4]], ['vermin', [0]], ['web', []]] }, m_clutter: { most: 1, share: 0.5, of: [['nest', [2]], ['dropped', [1, 3]], ['shoes', [0]]] }, woodpile: { most: 1, share: 0.8, of: [['tools', [2]], ['nest', [2]], ['web', []]] }, brazier: { most: 2, share: 0.9, of: [['meal', [0]], ['tools', [2]], ['shoes', [0]]] }, bench: { most: 1, share: 0.6, of: [['dropped', [0, 5]], ['shoes', [0]], ['toy', [0]]] }, urn: { most: 1, share: 0.5, of: [['clutch', [0, 1]], ['offering', [1]]] }, cage: { most: 1, share: 0.7, of: [['bones', [1, 4]], ['vermin', [0]]] }, log: { most: 1, share: 0.6, of: [['nest', [0]], ['web', []], ['bones', [1]]] }, m_horsecart: { most: 2, share: 1, of: [['bushel', [0]], ['tools', [4]]] }, wagon: { most: 2, share: 1, of: [['dropped', [3, 4]], ['bones', [1]], ['shoes', [1]]] }, tent: { most: 2, share: 1, of: [['shoes', [1]], ['chattel', [3]]] },
  };
  for (const p of [...base.settlements, ...d.solid.slice()]) {
    const c = COMPANY[p.kind]; if (!c) continue; const own = solidsFor(p).filter((s) => s.y - (s.t === 'cyl' ? s.hh : s.hy) < p.y + 1.2);
    let left = 0; for (let i = 0; i < c.most; i++) if (q() < c.share) left++;
    for (let t0 = 0; t0 < 14 && left > 0 && own.length; t0++) {
      const [kind, vs] = c.of[Math.floor(q() * c.of.length)], s = own[Math.floor(q() * own.length)], front0 = t0 < 8 ? range(q, -1.1, 1.1) : q() * TAU, a = p.yaw + front0;
      // Just outside of the thing, on the side that people come from first.
      const rim = s.t === 'cyl' ? s.r : ((): number => { const l = a - s.yaw, x = Math.abs(Math.sin(l)), z = Math.abs(Math.cos(l)); return Math.min(s.hx / Math.max(x, 1e-3), s.hz / Math.max(z, 1e-3)); })();
      if (kind === 'web') { hang('web', s.x + Math.sin(a) * (rim + 0.1), p.y + range(q, 0.35, 0.6), s.z + Math.cos(a) * (rim + 0.1), a, { v: 1, s: 0.6 }); left--; continue; }
      const off = rim + DETAIL_KINDS[kind].room * 0.95 + range(q, 0.04, 0.3); if (put(kind, s.x + Math.sin(a) * off, s.z + Math.cos(a) * off, a + range(q, -0.35, 0.35), { v: vs[Math.floor(q() * vs.length)] }, { steep: 0.26, near: 0.8 })) left--;
    }
  }
  // The paving itself: small losses wherever many people pass.
  for (let i = 0; i < 150; i++) { const a = q() * TAU, e = range(q, 6, 26), sq = i < 60, x = sq ? Math.sin(a) * e : (i % 2 ? 1 : -1) * range(q, 28, 96), z = sq ? -3 + Math.cos(a) * e : -3 + (q() < 0.5 ? -1 : 1) * range(q, 1.6, 2.6), k = q(); if (k < 0.2) put('drain', x, z, Math.round(q() * 4) * HP); else if (k < 0.36) put('dropped', x, z, q() * TAU, { v: Math.floor(q() * 6) }); else if (k < 0.48) put('shoes', x, z, q() * TAU, { v: 0 }); else if (k < 0.6) put('vermin', x, z, q() * TAU, { v: Math.floor(q() * 2) }); else if (k < 0.7) put('toy', x, z, q() * TAU, { v: Math.floor(q() * 3) }); else if (k < 0.85) put('clutch', x, z, 0, { v: Math.floor(q() * 2) }); else put('hitch', x, z, Math.round(q() * 4) * HP); }

  // --- Yards and halting places ---------------------------------------------------------------------------------------------
  // Open ground where people work or wait. The middle stays free, and things gather in loose heaps with bare stone between them.
  const YARD: [string, number[]][] = [['bushel', [0, 1, 2]], ['barrow', [0, 1, 2]], ['rubbish', [0]], ['drain', [0]], ['hitch', [0]], ['clutch', [1]], ['shoes', [0, 1]], ['dropped', [0, 3, 4]], ['offering', [0, 1, 4]], ['chattel', [3, 4]], ['tools', [2]], ['nest', [2]], ['bones', [1]]];
  const CAMP: [string, number[]][] = [['shoes', [0, 1, 2]], ['dropped', [0, 2, 3, 4, 5]], ['bones', [0, 1, 4]], ['chattel', [0, 1, 2, 3, 4]], ['toy', [0, 1, 2]], ['bushel', [0, 1]], ['vermin', [0, 1]], ['nest', [2]], ['rubbish', [0]], ['clutch', [1]]];
  const heap = (cx: number, cz: number, near: number, far: number, heaps: number, of: [string, number[]][], stains: MarkName[]): void => {
    for (let h = 0; h < heaps; h++) {
      const a = (h + q() * 0.7) * (TAU / heaps), e = range(q, near, far), x = cx + Math.sin(a) * e, z = cz + Math.cos(a) * e; if (hit(x, z, 0.4)) continue;
      for (let i = 0; i < 4; i++) { const [k, vs] = pick(q, of), b = q() * TAU, w = i ? range(q, 0.8, 2.1) : 0; put(k, x + Math.sin(b) * w, z + Math.cos(b) * w, q() * TAU, { v: pick(q, vs) }, { steep: 0.3, near: 0.8 }); }
      for (let i = 0; i < 2; i++) mark(pick(q, stains), x + range(q, -1.4, 1.4), z + range(q, -1.4, 1.4), range(q, 1.6, 3.4)); if (q() < 0.35) live('eddy', x, ground(x, z), z);
    }
  };
  heap(t.abbey.x, t.abbey.z + 16, 7, 14, 7, YARD, ['straw', 'damp', 'leaves', 'ruts', 'water']); heap(t.abbey.x, t.abbey.z + 14, 17, 31, 17, YARD, ['straw', 'damp', 'leaves', 'ruts', 'water', 'papers', 'moss']);
  heap(0, 99, 14, 40, 9, YARD, ['damp', 'straw', 'moss', 'fewleaves']);
  for (const p of base.pois) if (p.id !== 'gravehaven' && p.id !== 'abbey') heap(p.x, p.z, 4, Math.min(16, p.radius), p.radius > 12 ? 7 : 4, CAMP, p.id === 'caravan' ? ['pool', 'drag', 'spatter', 'papers', 'straw', 'claws'] : ['straw', 'fewleaves', 'damp', 'moss', 'papers']);

  // Washing across the streets where two fronts face each other. It hangs above every head.
  for (const a of houses) for (const c of houses.slice(houses.indexOf(a) + 1)) {
    const fa = Math.sin(a.yaw - c.yaw - Math.PI), dx = c.x - a.x, dz = c.z - a.z; if (Math.abs(fa) > 0.05 || Math.cos(a.yaw - c.yaw) > 0) continue;
    const s = Math.sin(a.yaw), k = Math.cos(a.yaw), along = dx * k - dz * s, apart = dx * s + dz * k - a.p!.d / 2 - c.p!.d / 2; if (apart < 4 || apart > 13 || Math.abs(along) > 1.4 || a.p!.floors < 2 || c.p!.floors < 2 || q() < 0.42) continue;
    const len = Math.round((apart - 0.9) * 2) / 2, [x, z] = toWorld(a.x, a.z, a.yaw, along / 2, a.p!.d / 2 + apart / 2); hang('washing', x, a.y + 6.0, z, a.yaw + HP, { len });
  }

  // --- Small life in fixed places ----------------------------------------------------------------------------------------
  for (const l of [...base.lights, ...d.lights]) if (l.kind === 'lamp') live('moth', l.x, l.y, l.z); else if (l.kind === 'candle' && q() < 0.3) live('moth', l.x, l.y + 0.2, l.z, 0, 0.5);
  for (const p of [...base.settlements, ...d.solid]) {
    if (p.kind === 'brazier') live('smoke', p.x, p.y + 1.15, p.z, 0, 0.45);
    if (p.kind === 'deadcart' || p.kind === 'gibbet' || (p.kind === 'coffins' && q() < 0.35)) live('fly', p.x, p.y + 0.9, p.z);
    if (p.kind === 'm_fountain' || p.kind === 'well' || p.kind === 'cistern') live('drip', p.x, p.y + 1.6, p.z, 0, 2);
  }
  for (let i = 0; i < 18; i++) { const a = q() * TAU, e = range(q, 7, 24), x = Math.sin(a) * e, z = -3 + Math.cos(a) * e; if (!hit(x, z, 0.3)) live('eddy', x, ground(x, z), z, q() * TAU); }

  // --- The road ---------------------------------------------------------------------------------------------------------
  // Between the scenes, each stretch keeps small things from whoever passed: more near the town, fewer and stranger further out.
  const last = t.road.length, near = STORIES.filter((s) => s.s !== undefined).map((s) => s.s!);
  for (let s = 140; s < last - 80; s += range(q, 7, 15)) {
    if (Math.abs(s - t.bridge.s) < 30 || near.some((n) => Math.abs(n - s) < 11)) continue;
    const side = q() < 0.5 ? -1 : 1, b = t.road.beside(s, side * range(q, 3.7, 5.3)), wild = s > 700 && s < last - 700, k = q(), turn = q() * TAU; if (t.riverDist(b.x, b.z) < 20) continue;
    if (k < 0.13) put('bones', b.x, b.z, turn, { v: pick(q, wild ? [0, 1, 1, 3, 4] : [0, 1]) }, { steep: 0.26 }); else if (k < 0.24) put('dropped', b.x, b.z, turn, { v: pick(q, [0, 2, 3, 4, 5]) }, { steep: 0.26 }); else if (k < 0.33) put('shoes', b.x, b.z, b.yaw, { v: 0 }, { steep: 0.26 }); else if (k < 0.43) put('offering', b.x, b.z, b.yaw, { v: Math.floor(q() * 5) }, { steep: 0.26 });
    else if (k < 0.5) put('chattel', b.x, b.z, turn, { v: Math.floor(q() * 5) }, { steep: 0.26 }); else if (k < 0.57) put('nest', b.x, b.z, turn, { v: 0 }, { steep: 0.26 }); else if (k < 0.66) put('rubbish', b.x, b.z, turn, { v: 0 }, { steep: 0.26 }); else if (k < 0.71) { if (put('clutch', b.x, b.z, turn, { v: 1 }, { steep: 0.26 })) mark('wax', b.x, b.z, 0.9); } else if (k < 0.75) put('toy', b.x, b.z, turn, { v: Math.floor(q() * 4) }, { steep: 0.26 }); else if (k < 0.8) put('vermin', b.x, b.z, turn, { v: 1 }, { steep: 0.26 });
    if (q() < 0.4) live('eddy', b.x, ground(b.x, b.z), b.z, turn);
    if (q() < 0.3) { const w = t.road.beside(s + 3, side * range(q, 4.4, 6)); if (!hit(w.x, w.z, 0.2)) hang('web', w.x, ground(w.x, w.z) + 0.22, w.z, turn, { v: 2, s: range(q, 0.5, 0.9) < 0.7 ? 0.6 : 0.85 }); }
  }
  made = { ...d, lean, walls, living, told, count }; return made;
}
