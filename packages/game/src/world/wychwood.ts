import type { ItemId } from '@tln/shared/protocol';
import { makeRng, range } from '@tln/shared/math';
import type { Settlement } from './gravehaven';
import type { Terrain } from './terrain';
import { toWorld, type LightSpot, type Placement, type Poi } from './types';

export interface Territory { id: string; creature: 'hound' | 'warden' | 'voice'; x: number; z: number; radius: number }
export interface GatherSpot { x: number; z: number; item: ItemId; n: number }
export interface ClueSpot { id: string; x: number; z: number }

/** Landmarks of the Wychwood, all positioned relative to the road so that they stay reachable. */
export function buildWychwood(t: Terrain): Settlement & { pois: Poi[]; territories: Territory[]; clues: ClueSpot[]; gather: GatherSpot[] } {
  const r = makeRng(4242), out: Placement[] = [], lights: LightSpot[] = [], pois: Poi[] = [], gather: GatherSpot[] = [], clues: ClueSpot[] = [];
  const put = (kind: string, x: number, z: number, yaw = 0, p?: Record<string, number>, scale = 1, dy = 0): void => {
    out.push({ kind, x, y: t.height(x, z) + dy, z, yaw, scale, seed: Math.floor(r() * 1e9), p });
  };
  const poi = (id: string, name: string, s: number, off: number, radius: number): { x: number; z: number; yaw: number; w: (lx: number, lz: number) => [number, number] } => {
    const b = t.road.beside(s, off);
    pois.push({ id, name, x: b.x, z: b.z, radius, s });
    return { ...b, w: (lx, lz) => toWorld(b.x, b.z, b.yaw, lx, lz) };
  };
  const clue = (id: string, p: [number, number]): void => { clues.push({ id, x: p[0], z: p[1] }); };
  const camp = (s: number, off: number): void => {
    const c = poi(`camp${s}`, 'Old campsite', s, off, 9);
    for (let i = 0; i < 3; i++) { const a = 0.6 + i * 2.1; const [x, z] = c.w(Math.sin(a) * 3.4, Math.cos(a) * 3.4); put('log', x, z, c.yaw + a); }
    for (let i = 0; i < 4; i++) { const [x, z] = c.w(range(r, -9, 9), range(r, -10, 6)); gather.push({ x, z, item: 'wood', n: 2 }); }
  };

  // Outskirts: a wayside shrine marks the last ground the city's wards can reach.
  const sh = poi('lastlight', 'Last-Light Shrine', 430, 8, 7);
  put('shrine', sh.x, sh.z, sh.yaw); clue('shrine_rule', sh.w(0, 1.6));
  lights.push({ x: sh.x + Math.sin(sh.yaw) * 0.5, y: t.height(sh.x, sh.z) + 1.7, z: sh.z + Math.cos(sh.yaw) * 0.5, r: 1, g: 0.6, b: 0.25, intensity: 9, radius: 9, kind: 'candle' });
  gather.push({ x: sh.x + 3, z: sh.z + 1, item: 'rowan', n: 2 });

  camp(1050, 17);
  const cot = poi('cottage', "Widow Aske's Cottage", 1480, 27, 15);
  put('cottage', cot.x, cot.z, cot.yaw, { w: 7, d: 6 }); { const [x, z] = cot.w(6, 3); put('well', x, z); } { const [x, z] = cot.w(-6, 2); put('crates', x, z); }
  { const [x, z] = cot.w(5.5, -6); put('grave', x, z, cot.yaw); put('grave', x + 1.4, z, cot.yaw + 0.1); }
  clue('aske_diary', cot.w(1, -1.4)); gather.push({ x: cot.w(-5, 6)[0], z: cot.w(-5, 6)[1], item: 'rowan', n: 3 });

  const wg = poi('wagon', 'Broken Wagon', 2060, 5, 8);
  put('wagon', wg.x, wg.z, wg.yaw + 1.2, { broken: 1 }); { const [x, z] = wg.w(2.5, -1.5); put('crates', x, z, 0.4); } clue('wagon_ledger', wg.w(-1.9, 1.8));
  gather.push({ x: wg.w(3, 2)[0], z: wg.w(3, 2)[1], item: 'wood', n: 3 });
  camp(2360, -16);

  const b = t.bridge;
  out.push({ kind: 'bridge', x: b.x, y: b.y, z: b.z, yaw: b.yaw, scale: 1, seed: 5 });
  pois.push({ id: 'bridge', name: 'Toll Bridge on the Marrow', x: b.x, z: b.z, radius: 26, s: b.s });
  { const p = t.road.beside(b.s - 30, 5.5); put('cross', p.x, p.z, p.yaw, undefined, 1.3); clue('bridge_stone', [p.x + Math.sin(p.yaw) * 1.1, p.z + Math.cos(p.yaw) * 1.1]); }
  camp(b.s + 170, 18);

  const st = poi('stones', 'The Nine Reproaches', 3650, 38, 17);
  for (let i = 0; i < 9; i++) { const a = (i / 9) * Math.PI * 2; const [x, z] = st.w(Math.sin(a) * 10, Math.cos(a) * 10); put('stone', x, z, st.yaw + a, undefined, range(r, 0.75, 1.3)); }
  put('oldoak', st.x, st.z, 0.4, undefined, 1.15); clue('stones_carving', st.w(4.5, 7.4));

  const ch = poi('chapel', 'Chapel of the Unanswered', 4180, 34, 30);
  put('church', ...st0(ch.w(0, 8)), ch.yaw, { naveW: 7, aisleW: 0.6, bays: 4, bay: 5, aisleH: 7, naveH: 7, towerH: 0, towers: 0, ruin: 1, door: 2.6 });
  for (let i = 0; i < 7; i++) { const [x, z] = ch.w(range(r, 8, 18), range(r, -16, 6)); put(i % 3 ? 'grave' : 'cross', x, z, ch.yaw + range(r, -0.3, 0.3)); }
  clue('chapel_record', ch.w(0, -14)); gather.push({ x: ch.w(-3, 0)[0], z: ch.w(-3, 0)[1], item: 'wood', n: 3 }, { x: ch.w(-8, 8)[0], z: ch.w(-8, 8)[1], item: 'rowan', n: 3 });

  const cv = poi('caravan', 'The Caravan Camp', 4880, 24, 16);
  for (const [lx, lz, a] of [[-6, -2, 0.7], [5, -5, 2.2], [1, 6, 1.4]] as const) { const [x, z] = cv.w(lx, lz); put('wagon', x, z, cv.yaw + a, { broken: 1 }); }
  { const [x, z] = cv.w(-1, -7); put('tent', x, z, cv.yaw, { torn: 1 }); } { const [x, z] = cv.w(3.5, 1); put('crates', x, z, 1); } { const [x, z] = cv.w(-3.5, 3); put('log', x, z, 1); }
  clue('caravan_journal', cv.w(0, -0.6)); gather.push({ x: cv.w(4, 4)[0], z: cv.w(4, 4)[1], item: 'wood', n: 4 });
  camp(5450, 15);

  // Wayside ruins and old giants between the landmarks.
  for (let s = 760; s < 5700; s += range(r, 70, 150)) {
    if (pois.some((p) => Math.abs(p.s - s) < 45)) continue;
    const off = range(r, 9, 22) * (r() < 0.5 ? -1 : 1), p = t.road.beside(s, off);
    if (t.riverDist(p.x, p.z) < 26) continue;
    const roll = r();
    if (roll < 0.5) put('oldoak', p.x, p.z, r() * 6, undefined, range(r, 0.8, 1.2));
    else if (roll < 0.8) { put('ruinwall', p.x, p.z, p.yaw + range(r, -0.5, 0.5)); put('ruinwall', p.x + 2.4, p.z - 3, p.yaw + 1.5, undefined, 0.8); }
    else put('cross', p.x, p.z, p.yaw, undefined, 1.2);
    if (r() < 0.55) gather.push({ x: p.x + range(r, -3, 3), z: p.z + range(r, -3, 3), item: r() < 0.75 ? 'wood' : 'rowan', n: 2 });
  }
  // Waymarkers glow faintly at long intervals, so that the road can be followed at night.
  const at = (s: number, off: number): { x: number; z: number } => t.road.beside(s, off);
  const terr = (id: string, creature: Territory['creature'], s: number, off: number, radius: number): Territory => ({ id, creature, ...pickXZ(at(s, off)), radius });
  const territories: Territory[] = [
    terr('hound_edge', 'hound', 1500, 60, 520), terr('hound_marrow', 'hound', 2950, -60, 460), terr('hound_pass', 'hound', 5050, 60, 480),
    // A steady traveller meets nightfall between here and the crag, so the moor must be inhabited.
    terr('hound_moor', 'hound', 5850, -50, 620), terr('hound_crag', 'hound', 6500, 50, 420), terr('voice_moor', 'voice', 6050, 60, 640),
    terr('warden_stones', 'warden', 3650, 45, 210), terr('warden_deep', 'warden', 2250, -70, 170),
    terr('voice_cottage', 'voice', 1750, 60, 380), terr('voice_chapel', 'voice', 4300, 70, 520),
  ];
  return { placements: out, lights, pois, territories, clues, gather };
}
const st0 = (p: [number, number]): [number, number] => p;
const pickXZ = (p: { x: number; z: number }): { x: number; z: number } => ({ x: p.x, z: p.z });
