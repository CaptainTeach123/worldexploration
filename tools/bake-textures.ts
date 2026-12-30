/**
 * Bakes every surface of the game from code: original, tileable PBR sets.
 *   <name>_c.webp  sRGB albedo with cavity shading
 *   <name>_n.webp  RG = tangent normal, B = roughness
 *   cobble_h_c.webp  height, for relief on paving
 * Foliage uses <name>_c.webp with alpha. Run with: npm run bake [-- name name]
 */
import { spawn } from 'node:child_process';
import { mkdirSync } from 'node:fs';
import { availableParallelism } from 'node:os';
import { fileURLToPath } from 'node:url';
import sharp from 'sharp';
import { clamp, fbm2, hash2, lerp, makeRng, smoothstep } from '@tln/shared/math';

const N = 1024, OUT = new URL('../assets/textures/', import.meta.url).pathname;
mkdirSync(OUT, { recursive: true });
type RGB = [number, number, number];
interface Px { h: number; c: RGB; r: number }
type Fn = (u: number, v: number) => Px;
const mix = (a: RGB, b: RGB, t: number): RGB => [lerp(a[0], b[0], t), lerp(a[1], b[1], t), lerp(a[2], b[2], t)];
const mul = (a: RGB, k: number): RGB => [a[0] * k, a[1] * k, a[2] * k];
const hex = (h: number): RGB => [(h >> 16) & 255, (h >> 8) & 255, h & 255];
/** Tileable fbm. u and v are in 0..1, f is the integer base frequency. */
const F = (u: number, v: number, f: number, o: number, s: number): number => fbm2(u * f, v * f, o, s, f);
const F2 = (u: number, v: number, fx: number, fy: number, o: number, s: number): number => {
  let sum = 0, a = 0.5, n = 0;
  for (let i = 0; i < o; i++) { sum += a * pn(u * fx, v * fy, s + i * 13, fx, fy); n += a; fx *= 2; fy *= 2; a *= 0.5; }
  return sum / n;
};
function pn(x: number, y: number, s: number, px: number, py: number): number {
  const xi = Math.floor(x), yi = Math.floor(y), u = smoothstep(0, 1, x - xi), v = smoothstep(0, 1, y - yi);
  const w = (n: number, p: number): number => ((n % p) + p) % p;
  const a = w(xi, px), b = w(xi + 1, px), c = w(yi, py), d = w(yi + 1, py);
  return lerp(lerp(hash2(a, c, s), hash2(b, c, s), u), lerp(hash2(a, d, s), hash2(b, d, s), u), v);
}
/** Tileable Worley noise: nearest distance, second nearest, and cell id. */
function cell(u: number, v: number, fx: number, fy: number, s: number, jit = 0.85): { a: number; b: number; id: number } {
  const x = u * fx, y = v * fy, xi = Math.floor(x), yi = Math.floor(y);
  let a = 9, b = 9, id = 0;
  for (let i = -1; i <= 1; i++) for (let j = -1; j <= 1; j++) {
    const cx = (((xi + i) % fx) + fx) % fx, cy = (((yi + j) % fy) + fy) % fy;
    const px = xi + i + 0.5 + (hash2(cx, cy, s) - 0.5) * jit, py = yi + j + 0.5 + (hash2(cx, cy, s + 1) - 0.5) * jit;
    const d = Math.hypot(px - x, py - y);
    if (d < a) { b = a; a = d; id = hash2(cx, cy, s + 2); } else if (d < b) b = d;
  }
  return { a, b, id };
}
/** Running-bond blocks with random joints. Returns distance to the edge in units of a course. */
function blocks(u: number, v: number, rows: number, cols: number, s: number, wob: number): { e: number; id: number; id2: number; fx: number; fy: number } {
  const wv = v + (F(u, v, 8, 3, s + 5) - 0.5) * wob, y = wv * rows, ri = ((Math.floor(y) % rows) + rows) % rows, fy = y - Math.floor(y);
  const x = (u + (F(u, v, 8, 3, s + 9) - 0.5) * wob + hash2(ri, 3, s)) * cols, xi = Math.floor(x);
  const j = (k: number): number => k + (hash2(((k % cols) + cols) % cols, ri, s + 4) - 0.5) * 0.55;
  let i = xi; if (x < j(xi)) i--; else if (x >= j(xi + 1)) i++;
  const x0 = j(i), x1 = j(i + 1), fx = (x - x0) / (x1 - x0), asp = rows / cols;
  return { e: Math.min((x - x0) * asp, (x1 - x) * asp, fy, 1 - fy), id: hash2(((i % cols) + cols) % cols, ri, s + 7), id2: hash2(((i % cols) + cols) % cols, ri, s + 8), fx, fy };
}

const MAT: Record<string, { fn: Fn; n: number }> = {
  ashlar: { n: 5, fn: (u, v) => {
    const b = blocks(u, v, 10, 5, 1, 0.012), f = F(u, v, 24, 5, 3), big = F(u, v, 4, 4, 8);
    const chip = smoothstep(0.55, 0.75, F(u, v, 14, 4, 21)) * 0.1, edge = smoothstep(0.015, 0.11 + chip, b.e);
    const pit = smoothstep(0.66, 0.8, F(u, v, 48, 3, 31));
    const h = edge * (0.62 + b.id * 0.2 + (b.id2 - 0.5) * 0.3 * (b.fx - 0.5)) + f * 0.2 - pit * 0.16;
    let c = mix(hex(0x6f6a60), hex(0x8b8475), b.id); c = mix(c, hex(0x5d6060), b.id2 * 0.6);
    c = mul(c, 0.72 + f * 0.5); c = mix(c, hex(0x35332e), smoothstep(0.52, 0.78, big) * 0.55);
    c = mix(hex(0x3a372f), c, edge); c = mix(c, hex(0x9a978a), smoothstep(0.7, 0.8, F(u, v, 10, 5, 41)) * 0.35);
    return { h, c, r: 0.82 + (1 - f) * 0.14 };
  } },
  rubble: { n: 7, fn: (u, v) => {
    const w = 0.03, uu = u + (F(u, v, 6, 3, 2) - 0.5) * w, vv = v + (F(u, v, 6, 3, 4) - 0.5) * w;
    const k = cell(uu, vv, 7, 13, 5, 0.75), gap = smoothstep(0.03, 0.2, k.b - k.a), f = F(u, v, 28, 5, 6);
    const h = gap * (0.6 + 0.35 * k.id + 0.2 * (1 - k.a)) + f * 0.25;
    let c = mix(hex(0x5c584f), hex(0x857d6e), k.id); c = mix(c, hex(0x4e5553), hash2(k.id * 9999, 1) * 0.6);
    c = mix(hex(0x2f2c26), mul(c, 0.65 + f * 0.6), gap); c = mix(c, hex(0x47502f), smoothstep(0.55, 0.72, F(u, v, 5, 5, 9)) * 0.4);
    return { h, c, r: 0.9 };
  } },
  cobble: { n: 9, fn: (u, v) => {
    const w = 0.02, uu = u + (F(u, v, 8, 3, 2) - 0.5) * w, vv = v + (F(u, v, 8, 3, 4) - 0.5) * w;
    const k = cell(uu + (Math.floor(vv * 14) % 2) * (0.5 / 11), vv, 11, 14, 15, 0.42), gap = smoothstep(0.02, 0.26, k.b - k.a), f = F(u, v, 40, 4, 6);
    const dome = Math.sqrt(clamp(1 - k.a * k.a * 1.7)), h = gap * (0.35 + 0.5 * dome + 0.22 * k.id) + f * 0.12;
    let c = mix(hex(0x4a4742), hex(0x6d675d), k.id); c = mix(c, hex(0x44494c), hash2(k.id * 9999, 2) * 0.7);
    c = mix(hex(0x211e19), mul(c, 0.7 + f * 0.55), gap); c = mix(c, hex(0x39402a), (1 - gap) * smoothstep(0.45, 0.65, F(u, v, 4, 4, 77)) * 0.8);
    return { h, c, r: lerp(0.88, 0.5 + f * 0.25, gap) };
  } },
  flag: { n: 5, fn: (u, v) => {
    const b = blocks(u, v, 5, 4, 51, 0.016), f = F(u, v, 24, 5, 53), edge = smoothstep(0.01, 0.05, b.e), crack = smoothstep(0.012, 0, Math.abs(F(u, v, 5, 5, 57) - 0.5)) * (b.id > 0.5 ? 1 : 0);
    let c = mix(hex(0x5a564e), hex(0x7a7468), b.id); c = mul(c, 0.7 + f * 0.55); c = mix(hex(0x24211c), c, edge * (1 - crack * 0.7));
    return { h: edge * (0.7 + b.id * 0.18) + f * 0.12 - crack * 0.25, c, r: 0.55 + f * 0.35 };
  } },
  slate: { n: 7, fn: (u, v) => {
    const rows = 14, cols = 10, y = v * rows, ri = Math.floor(y) % rows, fy = 1 - (y - Math.floor(y)), x = u * cols + (ri % 2) * 0.5, ci = ((Math.floor(x) % cols) + cols) % cols, fx = x - Math.floor(x);
    const id = hash2(ci, ri, 61), id2 = hash2(ci, ri, 62), f = F2(u, v, 20, 60, 4, 63), slip = id2 > 0.93 ? 0.25 : 0;
    const side = smoothstep(0, 0.06, Math.min(fx, 1 - fx)), low = smoothstep(0, 0.05 + id * 0.06, fy - slip);
    const h = side * low * (1.0 - fy * 0.75 + id * 0.12) + f * 0.12;
    let c = mix(hex(0x33363a), hex(0x4c4a48), id); c = mix(c, hex(0x50443a), id2 * 0.45); c = mul(c, 0.65 + f * 0.65);
    c = mix(c, hex(0x3c4429), smoothstep(0.55, 0.7, F(u, v, 5, 5, 67)) * 0.55); c = mix(hex(0x141312), c, side * low);
    return { h, c, r: 0.62 + f * 0.25 };
  } },
  timber: { n: 5, fn: (u, v) => {
    const cols = 5, x = u * cols, ci = Math.floor(x) % cols, fx = x - Math.floor(x), id = hash2(ci, 1, 71), vv = v + id;
    const g = F2(u, vv, 60, 3, 5, 72 + ci), ring = Math.abs(((F2(u, vv, 5, 2, 3, 79) * 9) % 1) - 0.5) * 2, gap = smoothstep(0, 0.045, Math.min(fx, 1 - fx));
    const split = smoothstep(0.7, 0.76, F2(u, vv, 40, 2, 3, 83));
    let c = mix(hex(0x33261b), hex(0x54412e), id * 0.5 + g * 0.55); c = mix(c, hex(0x5d564b), smoothstep(0.5, 0.7, F(u, v, 5, 4, 85)) * 0.45);
    c = mul(c, 0.68 + ring * 0.14 + g * 0.45); c = mix(hex(0x0d0a07), c, gap * (1 - split * 0.75));
    return { h: gap * (0.65 + id * 0.15) + g * 0.28 - split * 0.35, c, r: 0.76 + g * 0.2 };
  } },
  plaster: { n: 4, fn: (u, v) => {
    const f = F(u, v, 10, 6, 91), fine = F(u, v, 60, 3, 92), fall = smoothstep(0.66, 0.7, F(u, v, 7, 6, 93)) * 0.8, stain = F2(u, v, 14, 2, 4, 94), crack = smoothstep(0.01, 0, Math.abs(F(u, v, 6, 5, 95) - 0.52));
    let c = mix(hex(0x8d8069), hex(0xa79a80), f); c = mix(c, hex(0x5a5041), smoothstep(0.45, 0.75, stain) * 0.6); c = mul(c, 0.86 + fine * 0.25);
    c = mix(c, hex(0x2c261f), crack * 0.6); c = mix(c, mul(hex(0x716250), 0.7 + fine * 0.6), fall);
    return { h: 0.7 + f * 0.2 + fine * 0.06 - fall * 0.32 - crack * 0.15, c, r: 0.92 };
  } },
  bark: { n: 9, fn: (u, v) => {
    const wu = u + (F2(u, v, 4, 3, 3, 101) - 0.5) * 0.14, r1 = Math.abs(F2(wu, v, 12, 3, 4, 102) * 2 - 1), r2 = Math.abs(F2(wu, v, 26, 7, 4, 103) * 2 - 1), f = F(u, v, 50, 3, 104);
    const h = clamp(Math.pow(r1, 0.6) * 0.85 + r2 * 0.4) * 0.85 + f * 0.12;
    let c = mix(hex(0x18140f), hex(0x4c4337), clamp(h * 1.15)); c = mix(c, hex(0x5a5c50), smoothstep(0.56, 0.7, F(u, v, 5, 5, 105)) * 0.45 * h);
    c = mix(c, hex(0x3d4a22), smoothstep(0.5, 0.68, F(u, v, 3, 5, 106)) * 0.6);
    return { h, c, r: 0.94 };
  } },
  litter: { n: 7, fn: (u, v) => {
    let h = F(u, v, 9, 6, 111) * 0.45, c = mix(hex(0x231c14), hex(0x3a2f22), F(u, v, 14, 5, 112));
    for (let l = 0; l < 5; l++) {
      const a = l * 1.3, uu = u + (F(u, v, 5, 2, 120 + l) - 0.5) * 0.1, k = cell(uu, v, 15 + l * 4, 15 + l * 4, 130 + l * 5, 1), an = k.id * 6.28 + a;
      const leaf = smoothstep(0.36 + 0.12 * Math.sin(an * 3), 0.2, k.a);
      if (hash2(k.id * 99999, l) < 0.72) { const lc = mix(hex(0x4a3520), k.id < 0.3 ? hex(0x6a4a26) : hex(0x39301f), k.id); c = mix(c, mul(lc, 0.65 + 0.6 * (1 - k.a)), leaf * 0.9); h = lerp(h, 0.4 + l * 0.1 + (0.4 - k.a) * 0.3, leaf); }
    }
    return { h, c, r: 0.88 };
  } },
  mud: { n: 6, fn: (u, v) => {
    const f = F(u, v, 7, 6, 141), k = cell(u + (f - 0.5) * 0.05, v, 26, 26, 142, 1), peb = smoothstep(0.34, 0.16, k.a) * (k.id > 0.55 ? 1 : 0), fine = F(u, v, 60, 3, 143);
    let c = mix(hex(0x2c241a), hex(0x4b3f30), f); c = mul(c, 0.8 + fine * 0.4); c = mix(c, mix(hex(0x3f3a31), hex(0x5a5448), k.id), peb * 0.6);
    return { h: f * 0.65 + peb * 0.28 + fine * 0.08, c, r: lerp(0.62, 0.9, smoothstep(0.35, 0.6, f)) };
  } },
  grass: { n: 6, fn: (u, v) => {
    const f = F(u, v, 8, 5, 151), b1 = F2(u + (F(u, v, 6, 2, 152) - 0.5) * 0.12, v, 90, 22, 3, 153), b2 = F2(u, v + (F(u, v, 5, 2, 154) - 0.5) * 0.15, 26, 80, 3, 155), h = Math.max(b1, b2);
    let c = mix(hex(0x1d2412), hex(0x55602f), clamp((h - 0.35) * 2)); c = mix(c, hex(0x5f5631), smoothstep(0.5, 0.75, f) * 0.6); c = mix(c, hex(0x2c2417), smoothstep(0.42, 0.28, f) * 0.6);
    return { h, c, r: 0.92 };
  } },
  rock: { n: 9, fn: (u, v) => {
    const w = (F(u, v, 5, 5, 161) - 0.5) * 0.25, st = F2(u + w * 0.2, v + w, 3, 16, 5, 162), k = cell(u + w * 0.5, v + w * 0.4, 5, 7, 163, 1), f = F(u, v, 30, 5, 164), fr = smoothstep(0, 0.09, k.b - k.a);
    const h = st * 0.5 + k.id * 0.28 * fr + f * 0.22 + fr * 0.12;
    let c = mix(hex(0x3f3e3b), hex(0x716b60), clamp(st * 0.8 + k.id * 0.35)); c = mul(c, 0.62 + f * 0.65); c = mix(hex(0x1c1b18), c, 0.35 + fr * 0.65);
    c = mix(c, hex(0x7c8067), smoothstep(0.62, 0.7, F(u, v, 9, 5, 166)) * 0.45);
    return { h, c, r: 0.9 };
  } },
  iron: { n: 3, fn: (u, v) => {
    const f = F(u, v, 12, 6, 171), ham = cell(u, v, 18, 18, 172, 1), rust = smoothstep(0.52, 0.68, F(u, v, 7, 6, 173));
    let c = mix(hex(0x26262a), hex(0x3e3d40), f); c = mix(c, mix(hex(0x3b2114), hex(0x6b3a1c), F(u, v, 40, 3, 174)), rust);
    return { h: 0.5 + ham.a * 0.25 + rust * 0.12 * F(u, v, 50, 3, 175), c, r: lerp(0.42 + f * 0.2, 0.92, rust) };
  } },
  cloth: { n: 4, fn: (u, v) => {
    const t = 128, x = u * t, y = v * t, warp = Math.sin(x * Math.PI * 2) * 0.5 + 0.5, weft = Math.sin(y * Math.PI * 2) * 0.5 + 0.5, chk = (Math.floor(x) + Math.floor(y)) % 2, f = F(u, v, 8, 5, 181);
    const h = (chk ? warp : weft) * 0.35 + f * 0.6;
    return { h, c: mul([168, 164, 158], 0.62 + f * 0.45 + h * 0.15), r: 0.95 };
  } },
  leather: { n: 5, fn: (u, v) => {
    const k = cell(u, v, 46, 46, 191, 1), f = F(u, v, 7, 6, 192), cr = smoothstep(0.02, 0.0, Math.abs(F(u, v, 9, 4, 193) - 0.5)), g = smoothstep(0, 0.25, k.b - k.a);
    return { h: g * 0.4 + f * 0.4 - cr * 0.25, c: mul([150, 138, 124], (0.5 + f * 0.65) * (0.75 + g * 0.25) * (1 - cr * 0.35)), r: lerp(0.5, 0.82, f) };
  } },
};

const wrap = (i: number): number => i & (N - 1);
function blur(src: Float32Array, r: number): Float32Array {
  let a = src; const w = 2 * r + 1;
  for (const [sx, sy] of [[1, 0], [0, 1]]) {
    const o = new Float32Array(N * N);
    for (let j = 0; j < N; j++) {
      const at = (i: number): number => sx ? a[j * N + wrap(i)] : a[wrap(i) * N + j];
      let s = 0; for (let k = -r; k <= r; k++) s += at(k);
      for (let i = 0; i < N; i++) { o[sx ? j * N + i : i * N + j] = s / w; s += at(i + r + 1) - at(i - r); }
    }
    a = o; void sy;
  }
  return a;
}
async function bake(name: string, fn: Fn, strength: number): Promise<void> {
  const H = new Float32Array(N * N), C = new Float32Array(N * N * 3), R = new Float32Array(N * N);
  for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) { const i = y * N + x, p = fn(x / N, y / N); H[i] = p.h; R[i] = p.r; C[i * 3] = p.c[0]; C[i * 3 + 1] = p.c[1]; C[i * 3 + 2] = p.c[2]; }
  const wide = blur(H, 9), c = Buffer.alloc(N * N * 3), n = Buffer.alloc(N * N * 3);
  for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
    const i = y * N + x, h = (dx: number, dy: number): number => H[wrap(y + dy) * N + wrap(x + dx)];
    const nx = -(h(1, 0) - h(-1, 0)) * strength, ny = (h(0, 1) - h(0, -1)) * strength, l = Math.hypot(nx, ny, 1);
    const cav = clamp(1 + (H[i] - wide[i]) * 1.5, 0.42, 1.14);
    for (let k = 0; k < 3; k++) c[i * 3 + k] = clamp(C[i * 3 + k] * cav, 0, 255);
    n[i * 3] = (nx / l * 0.5 + 0.5) * 255; n[i * 3 + 1] = (ny / l * 0.5 + 0.5) * 255; n[i * 3 + 2] = clamp(R[i]) * 255;
  }
  if (name === 'cobble') { let lo = 9, hi = -9; for (const v of H) { lo = Math.min(lo, v); hi = Math.max(hi, v); } await sharp(Buffer.from(Uint8Array.from(H, (v) => ((v - lo) / (hi - lo)) * 255)), { raw: { width: N, height: N, channels: 1 } }).resize(512, 512).webp({ quality: 88 }).toFile(`${OUT}${name}_h_c.webp`); }
  const raw = { raw: { width: N, height: N, channels: 3 as const } };
  await sharp(c, raw).webp({ quality: 82 }).toFile(`${OUT}${name}_c.webp`);
  await sharp(n, raw).webp({ quality: 86, smartSubsample: true }).toFile(`${OUT}${name}_n.webp`);
}

/* Foliage is drawn as vector shapes, then rasterised, which gives crisp alpha edges. */
type Svg = string;
const rgb = (c: RGB): string => `rgb(${c.map((v) => Math.round(v)).join(',')})`;
function leafCluster(seed: number, a: number, b: number, shape: 'oak' | 'small', n: number): Svg {
  const r = makeRng(seed), S = 512; let s = '';
  const twig = (x: number, y: number, ang: number, len: number, d: number): void => {
    const x2 = x + Math.cos(ang) * len, y2 = y + Math.sin(ang) * len;
    s += `<path d="M${x} ${y}L${x2} ${y2}" stroke="#2a2117" stroke-width="${d * 2.2 + 1}" stroke-linecap="round"/>`;
    if (d > 0) for (let i = 0; i < 4; i++) twig(lerp(x, x2, 0.3 + i * 0.23), lerp(y, y2, 0.3 + i * 0.23), ang + (i % 2 ? 1 : -1) * (0.45 + r() * 0.6), len * (0.5 + r() * 0.25), d - 1);
  };
  twig(S / 2, S - 4, -Math.PI / 2, S * 0.5, 2);
  for (let i = 0; i < n; i++) {
    const ang = r() * 6.283, lobe = 0.62 + 0.38 * Math.sin(ang * 5 + seed) * Math.sin(ang * 3 + 1), rad = Math.sqrt(r()) * S * 0.46 * lobe, x = S / 2 + Math.cos(ang) * rad, y = S * 0.46 + Math.sin(ang) * rad * 0.98, L = (shape === 'oak' ? 34 : 22) * (0.7 + r() * 0.6);
    const c = mul(mix(hex(a), hex(b), r()), 0.38 + 0.8 * (i / n)), t = (Math.atan2(y - S * 0.7, x - S / 2) * 57.3) + 90 + (r() - 0.5) * 110;
    const d = shape === 'oak' ? `M0 ${L * 0.6}C${L * 0.2} ${L * 0.3} ${L * 0.5} ${L * 0.3} ${L * 0.3} 0C${L * 0.6} ${-L * 0.1} ${L * 0.4} ${-L * 0.45} ${L * 0.2} ${-L * 0.4}C${L * 0.25} ${-L * 0.7} ${-L * 0.25} ${-L * 0.7} ${-L * 0.2} ${-L * 0.4}C${-L * 0.4} ${-L * 0.45} ${-L * 0.6} ${-L * 0.1} ${-L * 0.3} 0C${-L * 0.5} ${L * 0.3} ${-L * 0.2} ${L * 0.3} 0 ${L * 0.6}Z`
      : `M0 ${L * 0.6}C${L * 0.6} ${L * 0.2} ${L * 0.45} ${-L * 0.4} 0 ${-L * 0.7}C${-L * 0.45} ${-L * 0.4} ${-L * 0.6} ${L * 0.2} 0 ${L * 0.6}Z`;
    s += `<g transform="translate(${x} ${y}) rotate(${t})"><path d="${d}" fill="${rgb(c)}"/><path d="M0 ${L * 0.6}L0 ${-L * 0.45}" stroke="${rgb(mul(c, 0.6))}" stroke-width="1.6"/></g>`;
  }
  return s;
}
function pineSprig(): Svg {
  const r = makeRng(5), S = 512; let s = '';
  const br = (x: number, y: number, ang: number, len: number, d: number): void => {
    const steps = Math.floor(len / 5);
    for (let i = 0; i < steps; i++) { const t = i / steps, px = x + Math.cos(ang) * len * t, py = y + Math.sin(ang) * len * t; for (const q of [-1, 1]) { const na = ang + q * (0.75 + r() * 0.5), nl = (d ? 20 : 27) * (1 - t * 0.45) * (0.7 + r() * 0.5); s += `<path d="M${px} ${py}l${Math.cos(na) * nl} ${Math.sin(na) * nl}" stroke="${rgb(mul(mix(hex(0x1c2a1c), hex(0x44573a), r()), 0.7 + t * 0.5))}" stroke-width="3.2" stroke-linecap="round"/>`; } }
    s += `<path d="M${x} ${y}l${Math.cos(ang) * len} ${Math.sin(ang) * len}" stroke="#2b2218" stroke-width="${4 - d * 1.5}"/>`;
    if (!d) for (let i = 1; i < 10; i++) for (const q of [-1, 1]) br(x + Math.cos(ang) * len * i * 0.095, y + Math.sin(ang) * len * i * 0.095, ang + q * (0.75 + r() * 0.2), len * (0.52 - i * 0.04) * (0.85 + r() * 0.3), 1);
  };
  br(S / 2, S - 6, -Math.PI / 2, S * 0.92, 0);
  return s;
}
function fern(): Svg {
  const S = 512; let s = ''; const r = makeRng(9), n = 24;
  for (let i = 0; i < n; i++) {
    const t = i / n, y = S - 30 - t * (S - 50), L = Math.sin(Math.PI * Math.pow(t * 0.92 + 0.08, 0.65)) * S * 0.44 + 5, W = 9 * (1 - t * 0.55);
    // Each pinna is a comb of separate leaflets, so light passes between them.
    for (const q of [-1, 1]) { const c = mul(mix(hex(0x1f2c15), hex(0x5a6b30), t * 0.7 + r() * 0.3), 0.7 + r() * 0.45), m = Math.max(3, Math.round(L / 11)), lift = 34; s += `<path d="M${S / 2} ${y}L${S / 2 + q * L} ${y - lift}" stroke="${rgb(mul(c, 0.6))}" stroke-width="2"/>`; for (let k = 0; k < m; k++) { const u = (k + 0.6) / m, x = S / 2 + q * L * u, yy = y - lift * u, l = W * (1.25 - u); for (const v of [-1, 1]) s += `<ellipse cx="${x + q * 2}" cy="${yy + v * l * 0.55}" rx="${3.4}" ry="${l * 0.62}" transform="rotate(${q * v * -24} ${x} ${yy})" fill="${rgb(mul(c, 0.85 + 0.3 * r()))}"/>`; } }
  }
  return s + `<path d="M${S / 2} ${S}L${S / 2} 26" stroke="#3a3a1c" stroke-width="4"/>`;
}
function tuft(): Svg {
  const S = 512; let s = ''; const r = makeRng(12);
  for (let i = 0; i < 95; i++) { const x = S / 2 + (r() - 0.5) * S * 0.62, lean = (x - S / 2) * 0.55 + (r() - 0.5) * 130, h = S * (0.35 + r() * 0.6), w = 4 + r() * 5, c = mul(mix(hex(0x2b331a), hex(0x747443), r()), 0.65 + r() * 0.45); s += `<path d="M${x - w} ${S}Q${x} ${S - h * 0.55} ${x + lean} ${S - h}Q${x + w} ${S - h * 0.5} ${x + w} ${S}Z" fill="${rgb(c)}"/>`; }
  return s;
}
/** Leaded stained glass. Used as both albedo and emissive. */
function glass(): Svg {
  const r = makeRng(77), S = 512; let s = `<rect width="${S}" height="${S}" fill="#0b0a09"/>`;
  const cols = [0x8a5a1e, 0xa8772c, 0x6b3a1a, 0x8c7a4a, 0x7a2118, 0x24405a, 0x47603c, 0xb08c48];
  for (let y = -1; y < 13; y++) for (let x = -1; x < 9; x++) { const cx = x * 64 + (y % 2 ? 32 : 0) + 32, cy = y * 42; s += `<path d="M${cx} ${cy - 40}L${cx + 30} ${cy}L${cx} ${cy + 40}L${cx - 30} ${cy}Z" fill="${rgb(mul(hex(cols[Math.floor(r() * r() * cols.length)]), 0.8 + r() * 0.5))}"/>`; }
  return s;
}
async function svg(name: string, body: Svg, alpha: boolean): Promise<void> {
  const S = 512, src = Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="${S}" height="${S}" viewBox="0 0 512 512" fill="none">${body}</svg>`);
  if (!alpha) { await sharp(src).webp({ quality: 85 }).toFile(`${OUT}${name}_c.webp`); return; }
  const { data } = await sharp(src).ensureAlpha().raw().toBuffer({ resolveWithObject: true });
  // Bleed colour outward so that mipmaps do not pull in black fringes.
  let cur = Buffer.from(data);
  for (let pass = 0; pass < 24; pass++) { const nx = Buffer.from(cur); for (let i = 0; i < S * S; i++) if (cur[i * 4 + 3] < 8 && !cur[i * 4] && !cur[i * 4 + 1]) { const x = i % S, y = (i / S) | 0; for (const j of [x ? i - 1 : i, x < S - 1 ? i + 1 : i, y ? i - S : i, y < S - 1 ? i + S : i]) if (cur[j * 4 + 1]) { nx[i * 4] = cur[j * 4]; nx[i * 4 + 1] = cur[j * 4 + 1]; nx[i * 4 + 2] = cur[j * 4 + 2]; break; } } cur = nx; }
  for (let i = 0; i < S * S; i++) if (!cur[i * 4 + 1]) { cur[i * 4] = 40; cur[i * 4 + 1] = 46; cur[i * 4 + 2] = 26; }
  await sharp(cur, { raw: { width: S, height: S, channels: 4 } }).webp({ quality: 88, alphaQuality: 90, exact: true }).toFile(`${OUT}${name}_c.webp`);
}

const LEAF: Record<string, [() => Svg, boolean]> = {
  leaf_oak: [() => leafCluster(3, 0x2c3a1a, 0x66692c, 'oak', 105), true], leaf_ivy: [() => leafCluster(8, 0x1f2e18, 0x40572a, 'small', 150), true],
  leaf_pine: [pineSprig, true], leaf_fern: [fern, true], leaf_grass: [tuft, true], glass: [glass, false],
};
const only = process.argv.slice(2);
if (only.length === 0) {
  // Each material is independent, so share them out between one process per core.
  const names = [...Object.keys(MAT), ...Object.keys(LEAF)], jobs = Math.max(1, availableParallelism());
  const run = (list: string[]): Promise<void> => new Promise((ok, fail) => {
    spawn(process.execPath, [...process.execArgv, fileURLToPath(import.meta.url), ...list], { stdio: 'inherit' }).on('exit', (c) => (c ? fail(new Error(`bake failed: ${list.join(' ')}`)) : ok()));
  });
  await Promise.all(Array.from({ length: jobs }, (_, k) => run(names.filter((_n, q) => q % jobs === k))).values());
} else for (const name of only) {
  const t = performance.now();
  if (MAT[name]) await bake(name, MAT[name].fn, MAT[name].n);
  else if (LEAF[name]) await svg(name, LEAF[name][0](), LEAF[name][1]);
  else throw new Error(`Unknown texture: ${name}`);
  console.log(name, `${(performance.now() - t).toFixed(0)}ms`);
}
