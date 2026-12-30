/**
 * Bakes the two surfaces that modelled masonry and joinery need: one unbroken piece of tooled stone and one of old oak.
 * The wall textures carry joints of their own, which must not run across a block or beam that is real geometry.
 *   npx tsx tools/bake-masonry.ts
 */
import sharp from 'sharp';
import { clamp, hash2, lerp, smoothstep } from '@tln/shared/math';

const N = 1024, OUT = new URL('../assets/textures/', import.meta.url).pathname;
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

/** Sandstone dressed with a chisel, then left in the rain for three centuries. */
const dressed = (u: number, v: number): { h: number; c: RGB; r: number } => {
  const big = F(u, v, 3, 3, 5, 11), mid = F(u, v, 9, 9, 5, 12), fine = F(u, v, 90, 90, 3, 13), warp = (F(u, v, 5, 5, 3, 14) - 0.5) * 0.09;
  const tool = Math.abs((((u * 34 + v * 34 + warp * 95) % 1) + 1) % 1 - 0.5) * 2, keep = smoothstep(0.42, 0.62, F(u, v, 5, 5, 3, 15));
  const pit = smoothstep(0.66, 0.78, F(u, v, 70, 60, 3, 16)) * smoothstep(0.4, 0.6, F(u, v, 5, 5, 3, 24)), scoop = smoothstep(0.62, 0.82, F(u, v, 6, 6, 4, 17));
  const vein = smoothstep(0.01, 0, Math.abs(F(u, v, 3, 3, 6, 18) - 0.5)) * smoothstep(0.56, 0.72, F(u, v, 5, 5, 2, 19));
  const lichen = smoothstep(0.66, 0.74, F(u, v, 11, 11, 5, 20)) * (0.5 + fine * 0.7);
  let c = mix([92, 89, 82], [122, 115, 101], smoothstep(0.3, 0.7, big)); c = mix(c, [84, 88, 87], smoothstep(0.45, 0.75, F(u, v, 4, 4, 4, 21)) * 0.7);
  c = mul(c, 0.56 + mid * 0.44 + fine * 0.42); c = mix(c, [54, 51, 45], smoothstep(0.5, 0.78, F(u, v, 7, 2, 5, 22)) * 0.5);
  c = mix(c, [150, 146, 128], lichen * 0.42); c = mul(c, 1 - pit * 0.5 - vein * 0.45);
  return { h: mid * 0.5 + big * 0.35 + fine * 0.12 + tool * 0.05 * keep - pit * 0.22 - scoop * 0.2 - vein * 0.18 + lichen * 0.03, c, r: 0.86 + fine * 0.12 };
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

const wrap = (i: number): number => i & (N - 1);
for (const [name, fn, k] of [['dressed', dressed, 7], ['hewn', hewn, 5]] as const) {
  const H = new Float32Array(N * N), P = Array.from({ length: N * N }, (_, i) => { const p = fn((i % N) / N, Math.floor(i / N) / N); H[i] = p.h; return p; }), c = Buffer.alloc(N * N * 3), n = Buffer.alloc(N * N * 3);
  for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
    const i = y * N + x, h = (dx: number, dy: number): number => H[wrap(y + dy) * N + wrap(x + dx)], nx = -(h(1, 0) - h(-1, 0)) * k, ny = (h(0, 1) - h(0, -1)) * k, l = Math.hypot(nx, ny, 1), cav = clamp(1 + (H[i] - (h(7, 0) + h(-7, 0) + h(0, 7) + h(0, -7)) / 4) * 1.6, 0.5, 1.16);
    for (let q = 0; q < 3; q++) c[i * 3 + q] = clamp(P[i].c[q] * cav, 0, 255);
    n[i * 3] = ((nx / l) * 0.5 + 0.5) * 255; n[i * 3 + 1] = ((ny / l) * 0.5 + 0.5) * 255; n[i * 3 + 2] = clamp(P[i].r) * 255;
  }
  const raw = { raw: { width: N, height: N, channels: 3 as const } };
  await sharp(c, raw).webp({ quality: 82 }).toFile(`${OUT}${name}_c.webp`); await sharp(n, raw).webp({ quality: 86, smartSubsample: true }).toFile(`${OUT}${name}_n.webp`);
  console.log(name, 'baked');
}
