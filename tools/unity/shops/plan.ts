import type { Placement } from '@tln/game/world/types';
import { toWorld } from '@tln/game/world/types';
import { placementId } from '@tln/game/world/worldMap';
import type { Detail } from '../detail/plan';
import { STREET_KINDS } from '../streets/plan';
import { headOf, SHOPS, windows } from './shops';

/**
 * Sign posts in the open: for the two shops that show the camera their back, and for the smithy, whose roof is lifted so far round it that
 * no sign could hang there whole. `to` is the end of a line of flags.
 */
const POSTS: { v: number; x: number; z: number; to?: [number, number] }[] = [{ v: 1, x: -23.4, z: 11.6, to: [-26.9, 10.2] }, { v: 2, x: -23.4, z: -21.6, to: [-26.9, -17.6] }, { v: 3, x: 24.1, z: -9.0 }];

/**
 * Lays the shops over the finished scene: takes away what stood before their fronts, and hangs up their signs and awnings. Draws no
 * numbers from anybody's stream of chance, so everything else stays where it was.
 */
export function shops(d: Detail, houses: readonly Placement[]): Detail {
  const gone = new Set<Placement>(), removed: string[] = [], walls = new Set<Detail['walls'][number]>(), lost = new Set<Detail['living'][number]>();
  SHOPS.forEach((s, v) => {
    const h = houses.find((p) => (p.kind === 'house' || p.kind === 'forge') && placementId(p) === s.house); if (!h) throw new Error(`No house ${s.house} for the ${s.key}`);
    if (Math.abs(h.p!.w - s.w) > 0.001 || Math.abs(h.p!.d - s.d) > 0.001) throw new Error(`${s.key}: the house measures ${h.p!.w} by ${h.p!.d}`);
    const sn = Math.sin(h.yaw), c = Math.cos(h.yaw), D = s.d / 2, local = (x: number, z: number): [number, number] => { const dx = x - h.x, dz = z - h.z; return [dx * c - dz * sn, dx * sn + dz * c - D]; };
    const before = (x: number, z: number, y: number, side = 0, reach = 2.1): boolean => { const [lx, out] = local(x, z); return Math.abs(lx) < s.w / 2 + side && out > -0.6 && out < reach && y - h.y < 3.75; };
    // Lamps of the street stay, and so does everything that belongs to the paving, and the stone of tools/unity/streets: its piers stand where two houses meet, and its bays above.
    if (!s.open) for (const p of [...d.solid, ...d.flat]) if (before(p.x, p.z, p.y) && !['lamp', 'gutter', 'garland', 'washing', 'kerb'].includes(p.kind) && !(p.kind in STREET_KINDS)) gone.add(p);
    if (!s.open) for (const p of houses) if (p !== h && p.kind !== 'house' && p.kind !== 'lamp' && before(p.x, p.z, p.y)) removed.push(placementId(p));
    if (!s.open) for (const w of d.walls) if (before(w.x, w.z, w.y, 0, 0.5)) walls.add(w);
    if (!s.open) for (const l of d.living) if (['drip', 'runnel', 'fly'].includes(l.kind) && before(l.x, l.z, l.y)) lost.add(l);
    const at = (lx: number, lz: number): { x: number; z: number } => { const [x, z] = toWorld(h.x, h.z, h.yaw, lx, lz); return { x, z }; }, thing = (kind: string, lx: number, y: number, lz: number, p: Record<string, number>, turn = 0): void => { d.flat.push({ kind, ...at(lx, lz), y: h.y + y, yaw: h.yaw + turn, scale: 1, seed: 900 + v, p }); };
    const [x0, x1, z0, z1] = s.room;
    // Where no neighbour leans on the house its eaves reach out, and are cut together with it.
    thing('shoproom', 0, 0, 0, { v, x0, x1, z0, z1, h: s.h, w: s.w, d: s.d, ...(h.p!.left ? { left: 1 } : {}), ...(h.p!.right ? { right: 1 } : {}), ...(s.open ? { x1: x0 } : {}), wood: ['tavern', 'pawnbroker', 'merchant'].includes(s.key) ? 1 : 0 });
    if (s.open) return;
    // The arm of the sign hangs beside the door, on the side away from the window.
    const wide = windows(s).sort((a, b) => b[1] - b[0] - a[1] + a[0])[0] ?? [s.door.x - 9, s.door.x - 8], mid = (wide[0] + wide[1]) / 2, side = s.door.x > mid ? 1 : -1, sx = s.sign ?? Math.max(-s.w / 2 + 0.3, Math.min(s.w / 2 - 0.3, s.door.x + side * (s.door.w / 2 + 0.36)));
    thing('shopsign', sx, 3.55, D + 0.06, { v }); { const q = at(sx, D + 1.95); d.lights.push({ ...q, y: h.y + 3.05, r: 1, g: 0.62, b: 0.28, intensity: 7, radius: 7, kind: 'lamp' }); }
    for (const [a, b] of windows(s)) thing('shopawning', (a + b) / 2, headOf(s) + 0.42, D + 0.1, { v, w: Math.round((b - a + 0.2) * 100) / 100 });
  });
  for (const { v, x, z, to } of POSTS) {
    const h = houses.find((p) => placementId(p) === SHOPS[v].house)!; d.solid.push({ kind: 'shoppost', x, y: h.y, z, yaw: 0, scale: 1, seed: 950 + v, p: { v, turn: -Math.PI / 4 } }); d.lights.push({ x, y: h.y + 3.8, z, r: 1, g: 0.62, b: 0.28, intensity: 8, radius: 8, kind: 'lamp' });
    if (!to) continue;
    // Flags lead from the post to the door.
    const len = Math.hypot(to[0] - x, to[1] - z); d.flat.push({ kind: 'shopflags', x: (x + to[0]) / 2, y: h.y + 3.3, z: (z + to[1]) / 2, yaw: Math.atan2(-(to[1] - z), to[0] - x), scale: 1, seed: 960 + v, p: { v, len: Math.round(len * 100) / 100, rise: 0.1 } });
  }
  const keep = <T,>(l: T[], out: Set<T>): void => { const k = l.filter((q) => !out.has(q)); l.length = 0; l.push(...k); };
  keep(d.solid, gone); keep(d.flat, gone); keep(d.walls, walls); keep(d.living, lost); d.removed.push(...removed.filter((id) => !d.removed.includes(id)));
  return d;
}
