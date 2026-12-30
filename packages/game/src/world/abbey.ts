import { makeRng, range } from '@tln/shared/math';
import { lampLight, type Settlement } from './gravehaven';
import type { LightSpot, Placement } from './types';

/** Saint Veyr's Abbey on its crag. (ax, az) is the centre of the plateau, and the road arrives from the south. */
export function buildAbbey(ax: number, az: number, y: number): Settlement {
  const r = makeRng(9182), out: Placement[] = [], lights: LightSpot[] = [];
  const put = (kind: string, x: number, z: number, yaw = 0, p?: Record<string, number>, tag?: string, scale = 1): void => {
    out.push({ kind, x: ax + x, y, z: az + z, yaw, scale, seed: Math.floor(r() * 1e9), p, tag });
  };
  const lamp = (x: number, z: number): void => { put('lamp', x, z); lights.push(lampLight(ax + x, y + 3.75, az + z)); };
  put('church', 0, 6, 0, { naveW: 10, aisleW: 4, bays: 5, bay: 6, aisleH: 8, naveH: 20, towerH: 34, towers: 2, door: 3 }, "Saint Veyr's");
  for (const s of [-1, 1]) for (let i = 0; i < 2; i++) lights.push({ x: ax + s * 4, y: y + 2.2, z: az - 8 - i * 13, r: 1, g: 0.62, b: 0.28, intensity: 15, radius: 13, kind: 'candle' });
  put('house', -26, -2, Math.PI / 2, { w: 16, d: 9, floors: 2, style: 0, grand: 0, left: 1, right: 1, rear: 1 }, 'Refectory');
  put('house', 26, -4, -Math.PI / 2, { w: 14, d: 9, floors: 3, style: 0, grand: 0, left: 1, right: 1, rear: 1 }, 'Infirmary');
  put('house', -22, 18, Math.PI / 2 + 0.3, { w: 9, d: 8, floors: 2, style: 1, grand: 0, left: 1, right: 1, rear: 1 });
  put('archway', 0, 40, 0, { w: 6.4, h: 5.5 });
  put('wall', -14.5, 40, 0, { len: 22, h: 5 }); put('wall', 14.5, 40, 0, { len: 22, h: 5 });
  put('tower', -26, 40, 0, { r: 3.4, h: 12 }); put('tower', 26, 40, 0, { r: 3.4, h: 12 });
  put('well', 9, 22); put('monument', 0, 21, 0, undefined, undefined, 0.7);
  lamp(-5, 34); lamp(5, 34); lamp(-12, 12); lamp(12, 12);
  for (const s of [-1, 1]) { put('brazier', s * 3.4, 10); lights.push({ x: ax + s * 3.4, y: y + 1.7, z: az + 10, r: 1, g: 0.5, b: 0.16, intensity: 26, radius: 14, kind: 'torch' }); }
  for (let i = 0; i < 12; i++) put(i % 5 ? 'grave' : 'cross', 17 + (i % 3) * 3, 14 + Math.floor(i / 3) * 4, range(r, -0.1, 0.1));
  put('pine', -36, 22, 0, undefined, undefined, 0.8); put('pine', 36, 14, 0, undefined, undefined, 0.9); put('dead', 30, 28);
  return { placements: out, lights };
}
