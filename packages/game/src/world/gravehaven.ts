import { makeRng, pick, range } from '@tln/shared/math';
import type { LightSpot, Placement } from './types';
import { toWorld } from './types';

export const GATE = { x: 0, z: -118 };
export const SPAWN = { x: 0, z: -22, yaw: 0 };
export const WALL_R = 118;

export interface Settlement { placements: Placement[]; lights: LightSpot[] }

export const lampLight = (x: number, y: number, z: number): LightSpot => ({ x, y, z, r: 1, g: 0.56, b: 0.2, intensity: 28, radius: 17, kind: 'lamp' });

const STREET = ['barrel', 'crates', 'planter', 'planter', 'woodpile', 'sacks', 'bench', 'm_clutter'] as const;

/** Handcrafted plan of the city. Procedure only fills in variation along each street front. */
export function buildGravehaven(y: number): Settlement {
  const r = makeRng(7331), out: Placement[] = [], lights: LightSpot[] = [];
  const put = (kind: string, x: number, z: number, yaw = 0, p?: Record<string, number>, tag?: string, scale = 1): void => {
    out.push({ kind, x, y, z, yaw, scale, seed: Math.floor(r() * 1e9), p, tag });
  };
  const lamp = (x: number, z: number, yaw = 0): void => { put('lamp', x, z, yaw); const [lx, lz] = toWorld(x, z, yaw, 0, 0); lights.push(lampLight(lx, y + 3.75, lz)); };

  /** Fill a street front between two points with houses that face `yaw`. */
  const row = (x0: number, z0: number, x1: number, z1: number, yaw: number, floors: [number, number], grand = 0): void => {
    const len = Math.hypot(x1 - x0, z1 - z0), ux = (x1 - x0) / len, uz = (z1 - z0) / len;
    const n = Math.max(1, Math.round(len / 8.2)), widths: number[] = [];
    let total = 0;
    for (let i = 0; i < n; i++) { const w = range(r, 0.82, 1.25); widths.push(w); total += w; }
    let t = 0;
    for (const f of widths) {
      const w = (f / total) * len, d = range(r, 9, 11), mid = t + w / 2;
      const cx = x0 + ux * mid - Math.sin(yaw) * d / 2, cz = z0 + uz * mid - Math.cos(yaw) * d / 2;
      put('house', cx, cz, yaw, { w: w - 0.02, d, floors: Math.floor(range(r, floors[0], floors[1] + 0.999)), style: Math.floor(r() * 4), grand });
      // Things left at the foot of the wall, clear of the doorway.
      const fx = Math.sin(yaw), fz = Math.cos(yaw);
      for (const e of [-1, 1]) if (r() < 0.62) { const along = mid + e * (w / 2 - 0.75); put(pick(r, STREET), x0 + ux * along + fx * 0.72, z0 + uz * along + fz * 0.72, yaw + range(r, -0.12, 0.12), undefined, undefined, range(r, 0.88, 1.05)); }
      t += w;
    }
  };

  // The cathedral closes the view from the gate.
  put('church', 0, 26, Math.PI, { naveW: 12, aisleW: 5.5, bays: 8, bay: 6, aisleH: 10, naveH: 25, towerH: 40, towers: 2 }, 'Cathedral of the Lamp Unfailing');
  for (const s of [-1, 1]) for (let i = 0; i < 4; i++) lights.push({ x: s * 5.2, y: y + 2.2, z: 40 + i * 12, r: 1, g: 0.62, b: 0.28, intensity: 15, radius: 14, kind: 'candle' });
  lights.push({ x: 0, y: y + 3, z: 76, r: 1, g: 0.66, b: 0.32, intensity: 30, radius: 18, kind: 'candle' });

  // Main street from gate to square.
  const HP = Math.PI / 2;
  row(-5.4, -108, -5.4, -66, HP, [3, 4]); row(-5.4, -58, -5.4, -28, HP, [3, 4], 1);
  row(5.4, -108, 5.4, -66, -HP, [3, 4]); row(5.4, -58, 5.4, -28, -HP, [3, 4], 1);
  put('archway', 0, -62, 0, { w: 10.8, h: 6.5 });
  // Square. The three trades the expedition needs are placed by hand.
  row(-17, -28, -27, -28, 0, [3, 3], 1); row(27, -28, 17, -28, 0, [3, 3], 1);
  put('house', -33, -17, HP, { w: 15, d: 12, floors: 3, style: 1, grand: 1 }, 'The Drowned Lantern');
  put('forge', 32.5, -17, -HP, { w: 13, d: 11 }, 'Harrow Smithy');
  lights.push({ x: 35.5, y: y + 1.9, z: -18.6, r: 1, g: 0.38, b: 0.1, intensity: 46, radius: 15, kind: 'forge' });
  put('house', -32.5, 11, HP, { w: 14, d: 11, floors: 3, style: 2, grand: 1 }, 'Apothecary');
  put('house', 32.5, 11, -HP, { w: 14, d: 11, floors: 4, style: 0, grand: 1 }, 'Guild of Wardens');
  // Side streets east and west.
  for (const s of [-1, 1]) {
    row(s * 40, -7, s * 98, -7, 0, [2, 3]); row(s * 98, 1, s * 40, 1, Math.PI, [2, 3]);
    row(s * 17, -42, s * 60, -42, Math.PI, [2, 3]); row(s * 60, -34, s * 28, -34, 0, [2, 3]);
    for (let i = 0; i < 4; i++) lamp(s * (46 + i * 14), i % 2 ? -5.9 : -0.1);
    put('barrel', s * 41, -6); put('crates', s * 64, 0.1);
  }
  // Behind the cathedral, houses against the wall.
  row(-46, 100, 46, 100, Math.PI, [2, 3]);
  row(-60, 88, -60, 28, HP, [2, 3]); row(60, 28, 60, 88, -HP, [2, 3]);

  // Cemetery on the east flank and an old tree on the west.
  for (let i = 0; i < 46; i++) {
    const gx = 26 + (i % 8) * 3.7 + range(r, -0.5, 0.5), gz = 34 + Math.floor(i / 8) * 6.5 + range(r, -0.7, 0.7);
    const kind = r() < 0.18 ? 'cross' : r() < 0.12 ? 'tomb' : 'grave';
    put(kind, gx, gz, range(r, -0.14, 0.14) + Math.PI / 2 * (kind === 'tomb' ? 0 : 0), undefined, undefined, range(r, 0.85, 1.25));
  }
  for (let i = 0; i < 6; i++) put('fence', 24 + 2.6 + i * 5.2, 30, 0, { len: 5.2 });
  put('oak', 41, 72, 1, undefined, undefined, 0.8); put('dead', 28, 74, 2, undefined, undefined, 0.9);
  put('oak', -40, 48, 0.6, undefined, undefined, 0.95); put('dead', -33, 72, 0.6);
  put('bench', -34, 40, 0.8); put('well', -44, 34);
  lamp(-28, 36); lamp(26, 33); lamp(-28, 62); lamp(48, 60);

  // Market square furniture.
  put('m_fountain', 0, -3, Math.PI); put('plaza', 0, -3);
  put('well', 15, -20);
  const stalls: [number, number, number][] = [[-14, -19, 2.2], [-18, -10, 1.3], [-17, 3, 1.7], [15, 6, -1.8], [18, -6, -1.5], [-10, 12, 2.7], [11, 13, -2.6], [-8, -20.5, 2.75]];
  stalls.forEach(([x, z, a], i) => put(i % 3 === 0 ? 'm_stallfood' : i % 3 === 1 ? 'm_stallcloth' : 'stall', x, z, a));
  for (const [x, z] of [[-21, -23], [21, -23], [-21, 17], [21, 17], [-8, -12], [8, -12], [-8, 7], [8, 7]] as const) lamp(x, z);
  for (const [x, z] of [[-25, -10], [-24.5, -12], [24, 4], [22, 19], [-23, 5], [11, -25], [-12, -26]] as const) put(pick(r, ['barrel', 'crates']), x, z, r() * 3);
  put('m_horsecart', 20.5, -13, 0.5); put('m_horsecart', -4, -34, 0.1); put('brazier', -5.5, 20); put('brazier', 5.5, 20);
  for (const s of [-1, 1]) lights.push({ x: s * 5.5, y: y + 1.7, z: 20, r: 1, g: 0.5, b: 0.16, intensity: 26, radius: 14, kind: 'torch' });

  // Street lamps.
  for (let i = 0; i < 6; i++) lamp(i % 2 ? 4.1 : -4.1, -104 + i * 14.5);
  for (const s of [-1, 1]) { put('barrel', s * 4.4, -90 + s * 4); put('crates', s * 4.2, -48 + s * 5, 0.3); }

  // Fortifications.
  put('gatehouse', GATE.x, GATE.z, Math.PI);
  for (const s of [-1, 1]) lights.push({ x: s * 3, y: y + 3.4, z: GATE.z - 5, r: 1, g: 0.5, b: 0.16, intensity: 30, radius: 16, kind: 'torch' });
  const N = 14;
  for (let i = 0; i < N; i++) {
    const a0 = (i / N) * Math.PI * 2 + Math.PI / N, a1 = ((i + 1) / N) * Math.PI * 2 + Math.PI / N;
    const cR = WALL_R / Math.cos(Math.PI / N);
    // The segment at -Z holds the gatehouse and is split around it.
    const p0 = [Math.sin(a0) * cR, Math.cos(a0) * cR], p1 = [Math.sin(a1) * cR, Math.cos(a1) * cR];
    const mx = (p0[0] + p1[0]) / 2, mz = (p0[1] + p1[1]) / 2, yaw = Math.atan2(mx, mz), len = Math.hypot(p1[0] - p0[0], p1[1] - p0[1]);
    if (mz < -100 && Math.abs(mx) < 5) {
      const seg = len / 2 - 9.4;
      for (const s of [-1, 1]) put('wall', s * (9.4 + seg / 2), mz, yaw, { len: seg });
    } else put('wall', mx, mz, yaw, { len });
    put('tower', p0[0], p0[1], yaw, { r: 4.2, h: 15 });
  }
  // Mark walls that no neighbour covers, so that they are finished like a front instead of left blank.
  const houses = out.filter((h) => h.kind === 'house' || h.kind === 'forge');
  const covered = (x: number, z: number, self: Placement): boolean => houses.some((h) => { if (h === self) return false; const dx = x - h.x, dz = z - h.z, s = Math.sin(h.yaw), c = Math.cos(h.yaw); return Math.abs(dx * c - dz * s) < h.p!.w / 2 && Math.abs(dx * s + dz * c) < h.p!.d / 2; });
  for (const h of houses) if (h.kind === 'house') for (const [key, lx, lz] of [['left', -h.p!.w / 2 - 0.7, h.p!.d * 0.2], ['right', h.p!.w / 2 + 0.7, h.p!.d * 0.2], ['rear', 0, -h.p!.d / 2 - 0.7]] as const) { const [x, z] = toWorld(h.x, h.z, h.yaw, lx, lz); if (!covered(x, z, h)) h.p![key] = 1; }
  // Lines strung over the streets. Each carries one real light, so that they pool on the paving below.
  const string = (kind: string, x: number, z: number, yaw: number, len: number, h = 6.4, lamps = 3): void => { put(kind, x, z, yaw, { len, h, lamps }); if (kind === 'garland') lights.push({ x, y: y + h - len * 0.09 - 0.8, z, r: 1, g: 0.58, b: 0.24, intensity: 15, radius: 13, kind: 'lamp' }); };
  for (const [i, z] of [-101, -91, -80, -70, -52, -43, -33].entries()) string('garland', 0, z, i % 2 ? 0.1 : -0.12, 11, 6.2 + (i % 3) * 0.5);
  for (const s of [-1, 1]) { string('garland', s * 12, -10, s * 0.6, 21, 5.6, 5); string('garland', s * 12, 5, s * -0.6, 21, 5.6, 5); for (let i = 0; i < 3; i++) { string('garland', s * (47 + i * 17), -3, Math.PI / 2, 8.2, 5.8, 2); string('laundry', s * (55 + i * 17), -3, Math.PI / 2, 7.6); } }
  // Stone company for the great buildings.
  for (const s of [-1, 1]) { put('m_knight', s * 4.6, 23.2, Math.PI); put('m_knight', s * 4.5, -110.5, s > 0 ? -Math.PI / 2 : Math.PI / 2); for (const x of [5.4, 12.1]) for (const h of [11.2, 25.2]) out.push({ kind: 'm_gargoyle', x: s * x, y: y + h, z: 25.9, yaw: Math.PI, scale: 1, seed: 1 }); for (const [q, z] of [[Math.PI, -122.2], [0, -113.8]] as const) out.push({ kind: 'm_gargoyle', x: s * 4.4, y: y + 12.4, z, yaw: q, scale: 0.9, seed: 1 }); }
  // Guild and garrison colours.
  for (const s of [-1, 1]) { put('banner', s * 4.6, GATE.z + 4.35, 0, { h: 4.4 }); put('banner', s * 26.3, 7.4, s > 0 ? -Math.PI / 2 : Math.PI / 2, { h: 3.4 }); put('banner', s * 8.9, 25.6, Math.PI, { h: 6 }); }
  return { placements: out, lights };
}
