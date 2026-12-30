import { makeRng, range } from '@tln/shared/math';
import type { ItemId } from '@tln/shared/protocol';
import type { Obstacles } from '../sim/obstacles';
import type { GatherSpot } from './wychwood';
import type { WorldMap } from './worldMap';

/** Moves a spot out of any trunk, rock or wall it landed in, to the nearest open ground. Always gives the same answer for the same spot. */
export function openGround(o: Obstacles, x: number, z: number): { x: number; z: number } {
  if (!o.blocked(x, z, 0.35)) return { x, z };
  for (let r = 0.5; r <= 6; r += 0.5) for (let i = 0; i < 12; i++) {
    const a = (i / 12) * Math.PI * 2, nx = x + Math.sin(a) * r, nz = z + Math.cos(a) * r;
    if (!o.blocked(nx, nz, 0.35)) return { x: nx, z: nz };
  }
  return { x, z };
}

/** Food and herbs along the way. Deterministic, with its own random sequence so that it moves nothing else. */
export function buildForage(m: WorldMap): GatherSpot[] {
  const r = makeRng(90210), out: GatherSpot[] = [], road = m.terrain.road;
  for (let s = 160; s < road.length - 140; s += range(r, 26, 58)) {
    const p = road.beside(s, range(r, 5, 17) * (r() < 0.5 ? -1 : 1));
    if (m.isSanctuary(p.x, p.z) || m.terrain.riverDist(p.x, p.z) < 14 || m.terrain.slope(p.x, p.z) > 0.6) continue;
    const wood = m.forest(p.x, p.z) > 0.45, q = r();
    const item: ItemId = wood ? (q < 0.5 ? 'mushroom' : q < 0.72 ? 'berries' : 'yarrow') : q < 0.36 ? 'yarrow' : q < 0.76 ? 'turnip' : 'berries';
    out.push({ x: p.x, z: p.z, item, n: 1 + Math.floor(r() * 2) });
  }
  return out;
}
