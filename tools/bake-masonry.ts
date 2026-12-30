/**
 * Bakes the two surfaces that modelled masonry and joinery need: one unbroken piece of tooled stone and one of old oak.
 * The wall textures carry joints of their own, which must not run across a block or beam that is real geometry.
 *   npx tsx tools/bake-masonry.ts
 */
import sharp from 'sharp';
import { clamp, hash2, lerp, smoothstep } from '@tln/shared/math';

const OUT = new URL('../assets/textures/', import.meta.url).pathname;
type RGB = [number, number, number];
const mix = (a: RGB, b: RGB, t: number): RGB => [lerp(a[0], b[0], t), lerp(a[1], b[1], t), lerp(a[2], b[2], t)];
const mul = (a: RGB, k: number): RGB => [a[0] * k, a[1] * k, a[2] * k];
/** Tileable value noise with separate frequencies, so that grain can run one way. */
function pn(x: number, y: number, s: number, px: number, py: number): number {
  const xi = Math.floor(x), yi = Math.floor(y), u = smoothstep(0, 1, x - xi), v = smoothstep(0, 1, y - yi), w = (n: number, p: number): number => ((n % p) + p) % p;
  const a = w(xi, px), b = w(xi + 1, px), c = w(yi, py), d = w(yi + 1, py);
  return lerp(lerp(hash2(a, c, s), hash2(b, c, s), u), lerp(hash2(a, d, s), hash2(b, d, s), u), v);
}
const F = (u: number, v: number, fx: number, fy: number, o: number, s: number): number => { let q = 0, a = 0.5, n = 0; for (let i = 0; i < o; i++) { q += a * pn(u * fx, v * fy, s + i * 13, fx, fy); n += a; fx *= 2; fy *= 2; a *= 0.5; } return q / n; };
/** Distance to scattered points on a torus, with the id of the nearest. */
function spots(u: number, v: number, fx: number, fy: number, s: number): [number, number] {
  const x = u * fx, y = v * fy, xi = Math.floor(x), yi = Math.floor(y); let a = 9, id = 0;
  for (let i = -1; i <= 1; i++) for (let j = -1; j <= 1; j++) { const cx = (((xi + i) % fx) + fx) % fx, cy = (((yi + j) % fy) + fy) % fy, d = Math.hypot(xi + i + 0.2 + hash2(cx, cy, s) * 0.6 - x, yi + j + 0.2 + hash2(cx, cy, s + 1) * 0.6 - y); if (d < a) { a = d; id = hash2(cx, cy, s + 2); } }
  return [a, id];
}

/** Sandstone dressed with a chisel, then left in the rain for three centuries. Contrast stays low and fine: each block in a wall takes its own tint, and strong blotches would read as holes. */
const dressed = (u: number, v: number): { h: number; c: RGB; r: number } => {
  const big = F(u, v, 3, 3, 4, 11), mid = F(u, v, 11, 11, 5, 12), fine = F(u, v, 120, 120, 3, 13), grain = pn(u * 700, v * 700, 26, 700, 700), warp = (F(u, v, 5, 5, 3, 14) - 0.5) * 0.09;
  // Chisel strokes: slanted, uneven in depth, and worn away in places.
  const tool = Math.abs((((u * 42 + v * 42 + warp * 95) % 1) + 1) % 1 - 0.5) * 2, keep = smoothstep(0.4, 0.62, F(u, v, 5, 5, 3, 15)) * (0.4 + 0.6 * F(u, v, 40, 12, 2, 23));
  // Weathered-out grains: small round hollows of many sizes, gathered in the softer beds.
  const [pd, pid] = spots(u, v, 64, 64, 16), soft = smoothstep(0.46, 0.68, F(u, v, 6, 4, 4, 24)), pit = pid < 0.42 * soft ? smoothstep(0.1 + pid * 0.5, 0.02, pd) : 0;
  const scoop = smoothstep(0.58, 0.8, F(u, v, 7, 7, 5, 17)), spall = smoothstep(0.7, 0.73, F(u, v, 8, 8, 6, 18)), lichen = smoothstep(0.62, 0.7, F(u, v, 14, 14, 6, 20)) * smoothstep(0.45, 0.62, F(u, v, 3, 3, 2, 19)), bedding = F(u, v, 3, 34, 3, 25);
  let c = mix([122, 116, 104], [145, 138, 122], smoothstep(0.3, 0.7, big)); c = mix(c, [116, 118, 113], smoothstep(0.45, 0.75, F(u, v, 4, 4, 4, 21)) * 0.6);
  c = mul(c, 0.66 + mid * 0.3 + fine * 0.22 + (grain - 0.5) * 0.2 + (bedding - 0.5) * 0.14 - smoothstep(0.84, 0.95, grain) * 0.16 + smoothstep(0.86, 0.96, pn(u * 480, v * 480, 27, 480, 480)) * 0.14); c = mix(c, [80, 76, 67], smoothstep(0.5, 0.78, F(u, v, 7, 2, 5, 22)) * 0.4);
  c = mix(c, [158, 155, 138], lichen * (0.25 + fine * 0.35)); c = mul(c, (1 - pit * 0.3) * (1 - spall * 0.08));
  return { h: mid * 0.5 + big * 0.3 + fine * 0.14 + grain * 0.022 + bedding * 0.08 + tool * 0.055 * keep - pit * 0.05 - scoop * 0.24 - spall * 0.05 + lichen * 0.02, c, r: 0.86 + fine * 0.12 };
};
/** Oak squared with an adze, silvered where the weather reaches it. Grain runs along v. */
const hewn = (u: number, v: number): { h: number; c: RGB; r: number } => {
  const [kd, kid] = spots(u, v, 5, 3, 31), knot = kid > 0.62 ? smoothstep(0.34, 0.02, kd * 1.15) : 0;
  const uu = u + (F(u, v, 3, 2, 3, 32) - 0.5) * 0.05 + knot * 0.012, g = F(uu, v, 90, 3, 4, 33), wide = F(uu, v, 16, 2, 4, 34), ring = Math.abs(((wide * 11) % 1) - 0.5) * 2;
  const check = smoothstep(0.73, 0.79, F(uu, v, 26, 2, 3, 35)) * smoothstep(0.4, 0.6, F(u, v, 6, 4, 2, 36)), adze = Math.abs(((v * 9 + F(u, v, 6, 4, 2, 37) * 2.2) % 1) - 0.5) * 2, worm = spots(u, v, 60, 60, 38), hole = smoothstep(0.2, 0.1, worm[0]) * (worm[1] > 0.985 ? 1 : 0);
  let c = mix([66, 53, 40], [104, 88, 69], clamp(g * 0.65 + ring * 0.25)); c = mix(c, [112, 107, 97], smoothstep(0.4, 0.72, F(u, v, 5, 3, 4, 39)) * 0.62);
  c = mix(c, [44, 37, 30], smoothstep(0.5, 0.75, F(u, v, 8, 2, 4, 40)) * 0.5); c = mul(c, 0.7 + g * 0.42); c = mix(c, [30, 22, 16], knot * 0.75); c = mix(c, [16, 12, 9], Math.max(check, hole));
  return { h: g * 0.3 + ring * 0.08 + adze * 0.16 - check * 0.5 + knot * 0.12 - hole * 0.4, c, r: 0.8 + g * 0.16 };
};

// Blocks are seen from arm's length, so stone gets twice the resolution of oak. `k` is the slope of the relief per texel.
for (const [name, fn, k, N] of [['dressed', dressed, 17, 2048], ['hewn', hewn, 5, 1024]] as const) {
  const wrap = (i: number): number => i & (N - 1), R = Math.round((7 * N) / 1024);
  const H = new Float32Array(N * N), P = Array.from({ length: N * N }, (_, i) => { const p = fn((i % N) / N, Math.floor(i / N) / N); H[i] = p.h; return p; }), c = Buffer.alloc(N * N * 3), n = Buffer.alloc(N * N * 3);
  for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
    const i = y * N + x, h = (dx: number, dy: number): number => H[wrap(y + dy) * N + wrap(x + dx)], nx = -(h(1, 0) - h(-1, 0)) * k, ny = (h(0, 1) - h(0, -1)) * k, l = Math.hypot(nx, ny, 1), cav = clamp(1 + (H[i] - (h(R, 0) + h(-R, 0) + h(0, R) + h(0, -R)) / 4) * 1.6, 0.5, 1.16);
    for (let q = 0; q < 3; q++) c[i * 3 + q] = clamp(P[i].c[q] * cav, 0, 255);
    n[i * 3] = ((nx / l) * 0.5 + 0.5) * 255; n[i * 3 + 1] = ((ny / l) * 0.5 + 0.5) * 255; n[i * 3 + 2] = clamp(P[i].r) * 255;
  }
  const raw = { raw: { width: N, height: N, channels: 3 as const } };
  await sharp(c, raw).webp({ quality: 82 }).toFile(`${OUT}${name}_c.webp`); await sharp(n, raw).webp({ quality: 86, smartSubsample: true }).toFile(`${OUT}${name}_n.webp`);
  console.log(name, 'baked');
}
