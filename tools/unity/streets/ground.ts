/**
 * Writes World/Terrain/streets.png: what the shader of the ground has to know about the paving of the city, one texel for each
 * quarter of a metre. The land itself stays flat, because feet and rules know nothing of a raised middle.
 *   npx tsx tools/unity/streets/ground.ts
 * Red: the place across a street, 0 at one kerb and 1 at the other. Green: wear, bright where feet and wheels polish the setts and
 * dark where soot falls. Blue: wet above the middle, and below it ground on which no water stands. Alpha: 1 inside of a street.
 */
import sharp from 'sharp';
import { noise2, smoothstep } from '@tln/shared/math';
import { before, front } from '../detail/front';
import { put, WORLD } from '../lib';
import { scene } from '../prototypes';
import { PIERS, SPANS, SWEPT } from './plan';

const N = 1024, SPAN = 256, HALF = 3.4, SIDE = 2.0, { map } = scene(), px = Buffer.alloc(N * N * 4);
const lamps = map.settlements.filter((p) => p.kind === 'lamp' && Math.hypot(p.x, p.z) < 125), doors = SWEPT.map(([x, z]) => { const h = map.settlements.find((p) => p.kind === 'house' && Math.hypot(p.x - x, p.z - z) < 0.6)!; return before(h, front(h).x, 1.9); }), forge = map.settlements.find((p) => p.kind === 'forge')!;
const bump = (d: number, r: number): number => { const t = d / r; return t >= 1 ? 0 : (1 - t * t) ** 2; };
for (let j = 0; j < N; j++) for (let i = 0; i < N; i++) {
  const ux = (i + 0.5) / 4 - SPAN / 2, z = (j + 0.5) / 4 - SPAN / 2, x = -ux;
  // Metres from the middle of the street, in Unity's direction, and how much of a street this is.
  const main = smoothstep(4.5, 3.6, Math.abs(x)) * smoothstep(-119, -116, z) * smoothstep(-26, -29, z), side = smoothstep(4.5, 3.4, Math.abs(z + 3) + 1) * smoothstep(36, 39, Math.abs(x)) * smoothstep(100, 97, Math.abs(x)), street = Math.max(main, side), off = main >= side ? ux : z + 3, along = main >= side ? z : x, half = main >= side ? HALF : SIDE;
  let wear = 0, wet = 0;
  if (street > 0) {
    // Two tracks as far apart as the wheels of a cart. They wander, and give out where the setts were laid anew.
    const lane = Math.abs(Math.abs(off + (noise2(along / 9, 3, 17) - 0.5) * 0.7) - 0.75); wear += 0.62 * bump(lane, 0.34) * smoothstep(0.34, 0.56, noise2(along / 5.5, off > 0 ? 8 : 21, 29)) + 0.22 * (1 - Math.min(1, Math.abs(off) / half)); wet += 0.85 * bump(Math.abs(Math.abs(off) - half), 0.42) * (0.55 + 0.9 * noise2(along / 4, off > 0 ? 2 : 11, 41));
  }
  for (const [dx, dz] of doors) wear += 0.7 * bump(Math.hypot(x - dx, z - dz), 1.7);
  wear -= 0.75 * bump(Math.hypot(x - forge.x + 6, z - forge.z) , 5) * (0.5 + noise2(x, z, 3));
  for (const p of PIERS) wet += 0.8 * bump(Math.hypot(x - p[0] - Math.sin(p[2]) * 1.7, z - p[1] - Math.cos(p[2]) * 1.7), 0.8);
  for (const s of SPANS) if (Math.abs(s.x) < 1 ? Math.abs(x) < HALF : Math.abs(z + 3) < SIDE) wet += 0.7 * bump(Math.abs(Math.abs(s.x) < 1 ? z - s.z : x - s.x), 0.5);
  for (const l of lamps) { const d = Math.hypot(x - l.x, z - l.z); if (d < 1.4) { wear -= 0.55 * bump(d, 0.95); wet = d < 0.7 ? -1 : wet + (-1 - wet) * smoothstep(1.4, 0.7, d); } }
  const o = ((N - 1 - j) * N + i) * 4, b = (v: number): number => Math.round(Math.min(1, Math.max(0, v)) * 255); px[o] = b(0.5 + (off / half) * 0.5 * (street > 0 ? 1 : 0)); px[o + 1] = b(0.5 + wear / 2); px[o + 2] = b(0.5 + Math.max(-1, wet) / 2); px[o + 3] = b(street);
}
const n = put(`${WORLD}Terrain/streets.png`, await sharp(px, { raw: { width: N, height: N, channels: 4 } }).png({ compressionLevel: 9 }).toBuffer()); console.log(`streets.png ${(n / 1024).toFixed(0)} KiB`);
