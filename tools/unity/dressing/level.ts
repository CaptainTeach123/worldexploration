import type { WorldMap } from '@tln/game/world/worldMap';

/**
 * Ground that was levelled before somebody built on it. The browser game sets two buildings on a slope, so that their floor lies up
 * to 1.3 m off the land. Rules/World/Levelled.cs repeats these numbers: middle, turn, height, half sizes, and the metres in which the
 * cut runs out into the hill.
 */
export const LEVELLED: { x: number; z: number; yaw: number; y: number; hx: number; hz: number; soft: number }[] = [
  // The hermit's cottage.
  { x: 338.0341, z: -1055.8227, yaw: -2.0007, y: 27.2029, hx: 7.5, hz: 7, soft: 4.5 },
  // The ruined chapel.
  { x: 33.807, z: -2899.3931, yaw: -0.2557, y: 41.0662, hx: 6.4, hz: 15.2, soft: 5 },
];

const smooth = (t: number): number => t * t * (3 - 2 * t);
export function levelled(x: number, z: number, h: number): number {
  for (const p of LEVELLED) {
    const dx = x - p.x, dz = z - p.z, R = p.hx + p.hz + p.soft; if (Math.abs(dx) > R || Math.abs(dz) > R) continue;
    const s = Math.sin(p.yaw), c = Math.cos(p.yaw), ox = Math.max(0, Math.abs(dx * c - dz * s) - p.hx), oz = Math.max(0, Math.abs(dx * s + dz * c) - p.hz), d = Math.sqrt(ox * ox + oz * oz);
    if (d < p.soft) h = p.y + (h - p.y) * smooth(d / p.soft);
  }
  return h;
}
/** Gives a world the levelled ground of the Unity version. What the old game set on the slope goes up or down with it, and the last `added` things do not. */
export function level(map: WorldMap, added = 0): WorldMap {
  const bare = map.terrain; map.height = (x, z) => levelled(x, z, bare.height(x, z));
  for (const p of [...map.settlements.slice(0, map.settlements.length - added), ...map.lights]) { const h = bare.height(p.x, p.z); p.y += levelled(p.x, p.z, h) - h; }
  return map;
}
