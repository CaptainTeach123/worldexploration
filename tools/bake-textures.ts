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

/* Foliage is drawn as vector shapes, then rasterised, which gives crisp alpha edges. Every shape is drawn twice:
 * once in colour and once as a grey height, from which contact shadows between overlapping leaves are derived. */
type Svg = string;
type P2 = [number, number];
const LS = 1024;
const rgb = (c: RGB): string => `rgb(${c.map((v) => Math.round(clamp(v, 0, 255))).join(',')})`;
const f1 = (v: number): string => v.toFixed(1);
const poly = (ps: P2[]): string => `M${ps.map((p) => `${f1(p[0])} ${f1(p[1])}`).join('L')}`;
class Sheet {
  col = ''; hgt = ''; private g = 0;
  constructor(readonly r: () => number) {}
  /** h is height above the card, 0..1. */
  stroke(ps: P2[], w: number, c: RGB, h: number, w1 = w): void {
    // Tapered strokes are outlines, so that twigs thin towards their tips.
    const n = ps.length, L: P2[] = [], R: P2[] = [];
    ps.forEach((p, i) => { const a = ps[Math.max(0, i - 1)], b = ps[Math.min(n - 1, i + 1)], l = Math.hypot(b[0] - a[0], b[1] - a[1]) || 1, k = lerp(w, w1, i / (n - 1)) / 2, nx = (-(b[1] - a[1]) / l) * k, ny = ((b[0] - a[0]) / l) * k; L.push([p[0] + nx, p[1] + ny]); R.unshift([p[0] - nx, p[1] - ny]); });
    const d = `${poly([...L, ...R])}Z`, id = `g${this.g++}`, a = ps[0], b = ps[n - 1], dx = b[0] - a[0], dy = b[1] - a[1], l = Math.hypot(dx, dy) || 1, k = Math.max(w, w1) / 2;
    if (w > 5) { this.col += `<linearGradient id="${id}" gradientUnits="userSpaceOnUse" x1="${f1(a[0] + (dy / l) * k)}" y1="${f1(a[1] - (dx / l) * k)}" x2="${f1(a[0] - (dy / l) * k)}" y2="${f1(a[1] + (dx / l) * k)}"><stop offset="0" stop-color="${rgb(mul(c, 1.35))}"/><stop offset="1" stop-color="${rgb(mul(c, 0.55))}"/></linearGradient><path d="${d}" fill="url(#${id})"/>`; }
    else this.col += `<path d="${d}" fill="${rgb(c)}"/>`;
    this.hgt += `<path d="${d}" fill="${rgb([h * 255, h * 255, h * 255])}"/>`;
  }
  /**
   * One leaf with two unequally lit halves, midrib, side veins and blotches. `edge` gives half the width of the blade at t in 0..1.
   * `bend` curves the midrib and `thin` foreshortens the blade, as if it were turned away.
   */
  leaf(x: number, y: number, ang: number, L: number, edge: (t: number) => number, c: RGB, h: number, o: { bend?: number; thin?: number; veins?: number; blotch?: RGB; stalk?: number; lod?: boolean } = {}): void {
    const { bend = 0, thin = 1, veins = 5, stalk = 0.12 } = o, r = this.r, N = o.lod ? 9 : 34, mid = (t: number): P2 => { const a = ang + bend * (t - 0.3), q = L * t; return [x + Math.cos(a) * q, y + Math.sin(a) * q]; };
    const at = (t: number, w: number): P2 => { const m = mid(stalk + t * (1 - stalk)), a = ang + bend * t + Math.PI / 2; return [m[0] + Math.cos(a) * w * L * thin, m[1] + Math.sin(a) * w * L * thin]; };
    const side = (s: number): P2[] => Array.from({ length: N + 1 }, (_, i) => at(i / N, s * edge(i / N))), rib = Array.from({ length: 9 }, (_, i) => at(i / 8, 0)), lit = 0.86 + r() * 0.2;
    const tone = (s: number): RGB => mul(c, s * Math.sin(ang) > 0 ? lit * 0.8 : lit * 1.16);
    if (stalk > 0.02) this.stroke([mid(0), mid(stalk)], Math.max(2, L * 0.02), mul(mix(c, hex(0x5a4426), 0.6), 0.8), h - 0.02);
    for (const s of [-1, 1]) {
      const ps = [...side(s), ...rib.slice().reverse()], cc = tone(s), tip = at(1, 0), base = at(0, 0), id = `g${this.g++}`;
      this.col += `<linearGradient id="${id}" gradientUnits="userSpaceOnUse" x1="${f1(base[0])}" y1="${f1(base[1])}" x2="${f1(tip[0])}" y2="${f1(tip[1])}"><stop offset="0" stop-color="${rgb(mul(cc, 0.8))}"/><stop offset="0.55" stop-color="${rgb(cc)}"/><stop offset="1" stop-color="${rgb(o.blotch ? mix(cc, o.blotch, 0.55) : mul(cc, 1.12))}"/></linearGradient><path d="${poly(ps)}Z" fill="url(#${id})"${o.lod ? '' : ` stroke="${rgb(mul(mix(cc, hex(0x6a4a20), 0.35), 0.72))}" stroke-width="1.6"`}/>`;
      this.hgt += `<path d="${poly(ps)}Z" fill="${rgb([h * 255, h * 255, h * 255])}"/>`;
      if (!o.lod) for (let v = 1; v <= veins; v++) { const t = v / (veins + 1), a = at(t * 0.92, 0), b = at(Math.min(1, t * 0.92 + 0.13), s * edge(Math.min(1, t * 0.92 + 0.1)) * 0.82); this.col += `<path d="M${f1(a[0])} ${f1(a[1])}L${f1(b[0])} ${f1(b[1])}" stroke="${rgb(mix(mul(cc, 1.45), [150, 150, 90], 0.12))}" stroke-width="${f1(Math.max(1, L * 0.009))}" opacity="0.6"/>`; }
      if (o.blotch && !o.lod) for (let k = 0; k < 3; k++) { const t = 0.2 + r() * 0.7, q = at(t, s * edge(t) * r() * 0.75); this.col += `<ellipse cx="${f1(q[0])}" cy="${f1(q[1])}" rx="${f1(L * (0.015 + r() * 0.03))}" ry="${f1(L * (0.012 + r() * 0.025))}" fill="${rgb(mul(o.blotch, 0.8))}" opacity="0.6"/>`; }
    }
    if (!o.lod) { this.col += `<path d="${poly(rib)}" stroke="${rgb(mix(mul(c, 1.6), [160, 150, 100], 0.2))}" stroke-width="${f1(Math.max(1.3, L * 0.014))}" opacity="0.8"/>`; }
  }
}
/** Blade outlines: half width along the leaf, relative to its length. */
const OAK = (seed: number) => (t: number): number => 0.27 * Math.sin(Math.PI * Math.pow(t, 0.78)) ** 0.62 * (0.56 + 0.44 * Math.sqrt(Math.abs(Math.sin(t * Math.PI * 4.1 + seed * 0.5)))) + 0.004;
const OVATE = (w: number, teeth = 0) => (t: number): number => w * Math.sin(Math.PI * Math.pow(t, 0.62)) ** 0.85 * (teeth ? 1 - 0.13 * ((t * teeth) % 1) : 1) + 0.002;
const IVY = (t: number): number => (t < 0.1 ? 0.2 * (t / 0.1) ** 0.5 : t < 0.36 ? 0.2 + 0.26 * Math.sin(((t - 0.1) / 0.26) * 1.57) : t < 0.5 ? 0.46 - 0.24 * ((t - 0.36) / 0.14) : 0.22 * (1 - (t - 0.5) / 0.5) ** 0.75) + 0.002;

/** A wandering path of n points. */
const wander = (r: () => number, x: number, y: number, a: number, len: number, n: number, wig: number, pull = 0): { ps: P2[]; a: number[] } => { const ps: P2[] = [[x, y]], as = [a]; for (let i = 0; i < n; i++) { a += (r() - 0.5) * wig + pull; x += (Math.cos(a) * len) / n; y += (Math.sin(a) * len) / n; ps.push([x, y]); as.push(a); } return { ps, a: as }; };
const UP = -Math.PI / 2, WOOD: RGB = [58, 47, 36];
const autumn = (r: () => number, cols: number[], k: number): RGB => { const i = Math.min(cols.length - 1, Math.floor(r() * cols.length)), j = Math.min(cols.length - 1, Math.floor(r() * cols.length)); return mul(mix(hex(cols[i]), hex(cols[j]), r() * 0.6), k); };
const OAKS = [0x47502a, 0x555c2c, 0x3b4524, 0x6a6630, 0x4d5629, 0x7d6a32];

/** One twig with leaves gathered at its shoots. Card for crowns seen from nearby. */
function oakTwig(): Sheet {
  const r = makeRng(31), s = new Sheet(r), leaves: [number, number, number, number, number][] = [];
  const shoot = (x: number, y: number, a: number, len: number, w: number, d: number): void => {
    const q = wander(r, x, y, a, len, 6, 0.5); s.stroke(q.ps, w, mul(WOOD, 0.8 + r() * 0.4), 0.25, w * 0.4);
    const end = q.ps[6];
    if (d > 0) for (let i = 1; i < 6; i++) if (d > 1 || r() < 0.75) shoot(q.ps[i][0], q.ps[i][1], q.a[i] + (i % 2 ? 1 : -1) * (0.55 + r() * 0.5), len * (0.36 + r() * 0.24), w * 0.5, d - 1);
    // Oak leaves crowd in whorls at the end of each shoot.
    const n = 5 + Math.floor(r() * 3); for (let i = 0; i < n; i++) leaves.push([end[0], end[1], q.a[6] + (i / (n - 1) - 0.5) * 3.3 + (r() - 0.5) * 0.4, 92 + r() * 58, r()]);
    if (d < 2) for (let i = 2; i < 6; i++) if (r() < 0.55) leaves.push([q.ps[i][0], q.ps[i][1], q.a[i] + (r() < 0.5 ? 1 : -1) * (0.6 + r() * 0.8), 70 + r() * 50, r() * 0.6]);
  };
  shoot(LS / 2, LS - 2, UP, LS * 0.64, 15, 2);
  leaves.sort((a, b) => a[4] - b[4]);
  for (const [x, y, a, L, z] of leaves) { const m = 34, ex = x + Math.cos(a) * L, ey = y + Math.sin(a) * L; if (Math.min(x, y, ex, ey, LS - x, LS - ex) < m || Math.max(y, ey) > LS - 34) continue; const old = r() < 0.16; s.leaf(x, y, a, L, OAK(r() * 1.2), old ? autumn(r, [0x7d5a2a, 0x6b4722, 0x8a7434], 0.6 + z * 0.5) : autumn(r, OAKS, 0.55 + z * 0.55), 0.3 + z * 0.7, { bend: (r() - 0.5) * 0.9, thin: 0.55 + r() * 0.5, blotch: r() < 0.5 ? hex(0x7a5826) : undefined }); }
  return s;
}
/** A whole bough carrying hundreds of small leaves in separate sprays, so that distant crowns keep a fine grain and gaps. */
function oakBough(): Sheet {
  const r = makeRng(47), s = new Sheet(r), leaves: [number, number, number, number, number][] = [];
  const limb = (x: number, y: number, a: number, len: number, w: number, d: number): void => {
    const q = wander(r, x, y, a, len, 7, 0.55, a > UP ? -0.02 : 0.02); s.stroke(q.ps, w, mul(WOOD, 0.75 + r() * 0.3), 0.2, w * 0.35);
    if (d > 0) { for (let i = 1; i < 8; i++) if (r() < 0.93) limb(q.ps[i][0], q.ps[i][1], q.a[i] + (i % 2 ? 1 : -1) * (0.5 + r() * 0.6), len * (0.3 + r() * 0.2) * (d > 1 ? 1.1 : 1), w * 0.45, d - 1); }
    else { const e = q.ps[7], n = 17 + Math.floor(r() * 12), sh = r(); for (let i = 0; i < n; i++) { const t = i < 4 ? 7 : 3 + Math.floor(r() * 5), p = i < 4 ? e : q.ps[t]; leaves.push([p[0] + (r() - 0.5) * 52, p[1] + (r() - 0.5) * 52, q.a[t] + (r() - 0.5) * 3.2, 25 + r() * 17, clamp(sh * 0.5 + r() * 0.5)]); } }
  };
  limb(LS / 2, LS - 2, UP, LS * 0.72, 16, 2);
  leaves.sort((a, b) => a[4] - b[4]);
  for (const [x, y, a, L, z] of leaves) { if (x < 34 || x > LS - 34 || y < 34 || y > LS - 24) continue; s.leaf(x, y, a, L, OVATE(0.3 + r() * 0.08), r() < 0.1 ? autumn(r, [0x7d5a2a, 0x8a7434], 0.6 + z * 0.5) : autumn(r, OAKS, 0.5 + z * 0.6), 0.25 + z * 0.75, { thin: 0.55 + r() * 0.5, stalk: 0, lod: true }); }
  return s;
}
/** Spruce spray: a drooping axis whose side shoots branch again into thin needled twigs, with sky between them. */
function pineSpray(): Sheet {
  const r = makeRng(5), s = new Sheet(r);
  const needles = (ps: P2[], as: number[], len: number, h: number, k: number): void => {
    for (let i = 0; i < ps.length - 1; i++) { const a = ps[i], b = ps[i + 1], n = Math.max(1, Math.round(Math.hypot(b[0] - a[0], b[1] - a[1]) / 3)); for (let j = 0; j < n; j++) for (const q of [-1, 1]) { const t = j / n, u = (i + t) / (ps.length - 1), x = lerp(a[0], b[0], t), y = lerp(a[1], b[1], t), na = as[i] + q * (0.5 + r() * 0.6), nl = len * (1 - u * 0.45) * (0.6 + r() * 0.6), top = r(); s.stroke([[x, y], [x + Math.cos(na) * nl * 0.6, y + Math.sin(na) * nl * 0.6], [x + Math.cos(na + q * -0.2) * nl, y + Math.sin(na + q * -0.2) * nl]], 3.6, mul(mix(hex(0x262f20), hex(0x566040), top), k * (0.7 + 0.5 * top) * (0.8 + u * 0.45)), h + top * 0.12, 1.4); } }
  };
  const axis = wander(r, LS / 2, LS - 2, UP, LS * 0.94, 30, 0.1), side: [P2, number, number, number][] = [];
  for (let i = 2; i < 30; i++) for (const q of [-1, 1]) if ((i + (q > 0 ? 1 : 0)) % 2 && r() < 0.9) { const t = i / 30; side.push([axis.ps[i], axis.a[i] + q * (0.78 + r() * 0.42), LS * 0.5 * (1 - t) ** 0.7 * (0.5 + r() * 0.62) * smoothstep(-0.05, 0.16, t) + 18, q]); }
  side.sort(() => r() - 0.5);
  side.forEach(([p, a, len, q], i) => {
    const z = i / side.length, k = 0.58 + z * 0.52, n = Math.max(3, Math.round(len / 27)), b = wander(r, p[0], p[1], a, len, n, 0.2, q * -0.03);
    s.stroke(b.ps, 5, mul(WOOD, 0.8), 0.2 + z * 0.4, 1.8);
    for (let j = 1; j < n; j++) for (const w of [-1, 1]) if ((j + (w > 0 ? 1 : 0)) % 2 && r() < 0.88) { const l = len * (0.2 + r() * 0.24) * (1 - j / n) ** 0.7 + 13, c = wander(r, b.ps[j][0], b.ps[j][1], b.a[j] + w * (0.65 + r() * 0.35), l, 3, 0.25); s.stroke(c.ps, 2.6, mul(WOOD, 0.8), 0.2 + z * 0.4, 1.4); needles(c.ps, c.a, 15, 0.2 + z * 0.4, k); }
    needles(b.ps, b.a, 17, 0.3 + z * 0.4, k);
  });
  s.stroke(axis.ps, 11, mul(WOOD, 1), 0.85, 3); needles(axis.ps.slice(10), axis.a.slice(10), 18, 0.85, 1);
  return s;
}
/** Bracken frond: pinnae that carry their own rows of leaflets and curl at the tips. */
function fernFrond(): Sheet {
  const r = makeRng(9), s = new Sheet(r), n = 10, stem: RGB = hex(0x5d5a2c), axis = wander(r, LS / 2, LS - 2, UP, LS * 0.96, n + 4, 0.05);
  for (let i = 1; i < n + 4; i++) {
    const t = i / (n + 4), L = LS * 0.47 * (1 - t) ** 0.75 * smoothstep(-0.12, 0.2, t) * (0.9 + r() * 0.18), dry = r() < 0.12;
    for (const q of [-1, 1]) {
      if (L < 12 || r() < 0.03) continue;
      const base = dry && r() < 0.5 ? hex(0x7a6a30) : mix(hex(0x364426), hex(0x5c6838), t * 0.6 + r() * 0.4), k = 0.78 + r() * 0.35, m = Math.max(4, Math.round(L / 15)), p = wander(r, axis.ps[i][0], axis.ps[i][1], axis.a[i] + q * (1.36 - t * 0.35), L, m, 0.07, q * -0.022);
      s.stroke(p.ps, 4.5, mul(mix(base, stem, 0.5), 0.9), 0.4, 1.4);
      for (let j = 0; j <= m; j++) { const u = j / m, l = L * 0.075 * (1 - u) ** 0.6 * (0.8 + r() * 0.35) + 11; for (const v of [-1, 1]) s.leaf(p.ps[j][0], p.ps[j][1], p.a[j] + v * (1.12 - u * 0.4), l, OVATE(0.21), mul(base, k * (0.86 + r() * 0.3) * (v * q > 0 ? 0.86 : 1.08)), 0.5 + r() * 0.35, { bend: v * -0.35, stalk: 0, lod: true }); }
    }
  }
  s.stroke(axis.ps, 9, stem, 1, 2.5);
  return s;
}
/** Meadow grass: broad and hair-thin blades, dead straw, arched tips and a few seed heads. */
function grassTuft(): Sheet {
  const r = makeRng(12), s = new Sheet(r), n = 135;
  for (let i = 0; i < n; i++) {
    const z = i / n, x = LS * (0.5 + (r() - 0.5) * 0.7), out = (x - LS / 2) / LS, h = LS * (0.28 + 0.68 * r() ** 0.8) * (1 - Math.abs(out) * 0.7) * (1.06 - z * 0.22), w = r() < 0.25 ? 3.5 + r() * 3 : 8 + r() * 11, dead = r() < 0.27;
    const c = mul(dead ? mix(hex(0x7d704c), hex(0x5f533a), r()) : mix(hex(0x363f24), hex(0x68703f), r()), 0.6 + z * 0.5), N = 9, ps: P2[] = [], arch = out * 1.5 + (r() - 0.5) * 1.1, flop = r() < 0.18 ? 1.8 : 1;
    let a = UP + arch * 0.22, px = x, py = LS + 4; for (let k = 0; k <= N; k++) { ps.push([px, py]); a += (arch * flop * (0.25 + (k / N) * 1.3)) / N; px += (Math.cos(a) * h) / N; py += (Math.sin(a) * h) / N; }
    const L: P2[] = [], R: P2[] = [], M: P2[] = []; ps.forEach((p, k) => { const t = k / N, q = ps[Math.min(N, k + 1)], o = ps[Math.max(0, k - 1)], l = Math.hypot(q[0] - o[0], q[1] - o[1]) || 1, ww = (w / 2) * (t < 0.3 ? 0.7 + t : 1) * (1 - t ** 2.4) + 0.5, nx = -(q[1] - o[1]) / l, ny = (q[0] - o[0]) / l; L.push([p[0] + nx * ww, p[1] + ny * ww]); R.unshift([p[0] - nx * ww, p[1] - ny * ww]); M.push(p); });
    const id = `b${i}`, y1 = Math.min(...ps.map((p) => p[1])); s.col += `<linearGradient id="${id}" gradientUnits="userSpaceOnUse" x1="0" y1="${LS}" x2="0" y2="${f1(y1)}"><stop offset="0" stop-color="${rgb(mul(c, 0.42))}"/><stop offset="0.45" stop-color="${rgb(c)}"/><stop offset="1" stop-color="${rgb(mix(mul(c, 1.25), hex(0x9a8a52), 0.35))}"/></linearGradient><path d="${poly([...L, ...R])}Z" fill="url(#${id})"/><path d="${poly([...L, ...M.slice().reverse()])}Z" fill="#000" opacity="0.2"/>`;
    s.hgt += `<path d="${poly([...L, ...R])}Z" fill="${rgb([60 + z * 190, 60 + z * 190, 60 + z * 190])}"/>`;
    if (r() < 0.07 && h > LS * 0.5) { const e = ps[N]; for (let k = 0; k < 14; k++) s.leaf(e[0] - Math.cos(a) * k * 6, e[1] - Math.sin(a) * k * 6, a + (k % 2 ? 0.3 : -0.3), 15, OVATE(0.2), mul(hex(0x7d6c46), 0.8 + r() * 0.3), 1, { stalk: 0, lod: true }); }
  }
  return s;
}
/** Ivy runners: lobed leaves lying over each other along two or three stems. */
function ivyMat(): Sheet {
  const r = makeRng(8), s = new Sheet(r), leaves: [number, number, number, number, number][] = [];
  for (let i = 0; i < 6; i++) { const q = wander(r, LS * (0.32 + r() * 0.36), LS - 4, UP + (i - 2.5) * 0.17, LS * (0.7 + r() * 0.24), 15, 0.36, (2.5 - i) * 0.015); s.stroke(q.ps, 9, hex(0x4a3c2a), 0.1, 3); q.ps.forEach((p, k) => { if (k) for (let j = 0; j < 2; j++) leaves.push([p[0], p[1], q.a[k] + (r() - 0.5) * 3.6, 92 + r() * 66 - k * 3, r()]); }); }
  leaves.sort((a, b) => a[4] - b[4]);
  for (const [x, y, a, L, z] of leaves) { const ex = x + Math.cos(a) * L * 1.1, ey = y + Math.sin(a) * L * 1.1; if (Math.min(ex, ey, LS - ex, LS - ey) < 24) continue; s.leaf(x, y, a, L, IVY, mul(mix(hex(0x2a3620), hex(0x4c5a33), r()), 0.6 + z * 0.55), 0.2 + z * 0.8, { bend: (r() - 0.5) * 0.5, thin: 0.75 + r() * 0.35, veins: 3, stalk: 0.2, blotch: r() < 0.12 ? hex(0x7a6a2c) : undefined }); }
  return s;
}
/** Bramble cane: thorned red stems, toothed leaves in threes and a few late berries. */
function brambleCane(): Sheet {
  const r = makeRng(21), s = new Sheet(r), leaves: [number, number, number, number, number][] = [];
  for (let i = 0; i < 4; i++) {
    const q = wander(r, LS * (0.4 + i * 0.07), LS - 2, UP + (i - 1.5) * 0.3, LS * (0.6 + r() * 0.24), 13, 0.24, (i - 1.5) * 0.03); s.stroke(q.ps, 11, mix(hex(0x5c2f28), hex(0x4b4a26), r()), 0.3, 4);
    for (let k = 1; k < 26; k++) { const j = k >> 1, p = q.ps[j], sd = k % 2 ? 1 : -1, a = q.a[j] + sd * 1.9; s.stroke([p, [p[0] + Math.cos(a) * 17, p[1] + Math.sin(a) * 17]], 5, hex(0x7a4a38), 0.35, 0.8); }
    q.ps.forEach((p, k) => { if (k < 2 || Math.min(p[0], LS - p[0]) < 70) return; const sd = k % 2 ? 1 : -1, a = q.a[k] + sd * (0.7 + r() * 0.6), e: P2 = [p[0] + Math.cos(a) * 46, p[1] + Math.sin(a) * 46], z = r(), L = 95 + r() * 55; s.stroke([p, e], 4, hex(0x5a4a2a), 0.4, 3); for (const o of [-0.95, 0.95, 0]) leaves.push([e[0], e[1], a + o, o ? L * 0.82 : L, clamp(z * 0.8 + (o ? 0 : 0.2))]); });
  }
  leaves.sort((a, b) => a[4] - b[4]);
  for (const [x, y, a, L, z] of leaves) { const ex = x + Math.cos(a) * L, ey = y + Math.sin(a) * L; if (Math.min(ex, ey, LS - ex, LS - ey) < 16) continue; s.leaf(x, y, a, L, OVATE(0.3, 9), mul(r() < 0.2 ? mix(hex(0x5a3626), hex(0x6a5230), r()) : mix(hex(0x333e22), hex(0x5a6636), r()), 0.6 + z * 0.55), 0.4 + z * 0.6, { bend: (r() - 0.5) * 0.7, thin: 0.7 + r() * 0.4, stalk: 0.06, veins: 6, blotch: r() < 0.4 ? hex(0x6e3c22) : undefined }); }
  for (let i = 0; i < 7; i++) { const l = leaves[Math.floor(r() * leaves.length)]; for (let k = 0; k < 9; k++) { const x = l[0] + (r() - 0.5) * 24, y = l[1] + (r() - 0.5) * 24; s.col += `<circle cx="${f1(x)}" cy="${f1(y)}" r="7" fill="${rgb([34 + r() * 30, 16, 26])}"/><circle cx="${f1(x - 2)}" cy="${f1(y - 2.5)}" r="1.8" fill="#a090a0"/>`; s.hgt += `<circle cx="${f1(x)}" cy="${f1(y)}" r="7" fill="#fff"/>`; } }
  return s;
}
/** Bare twigs, for dead trees and for the fine ends of branches. */
function bareTwigs(): Sheet {
  const r = makeRng(64), s = new Sheet(r);
  const tw = (x: number, y: number, a: number, len: number, w: number, d: number): void => {
    const n = d > 1 ? 9 : 5, q = wander(r, x, y, a, len, n, 0.62); if (q.ps.some((p) => p[0] < 12 || p[0] > LS - 12 || p[1] < 12)) { if (len > 60) tw(x, y, lerp(a, Math.atan2(LS * 0.45 - y, LS * 0.5 - x), 0.4), len * 0.72, w, d); return; } s.stroke(q.ps, w, mul(mix(hex(0x4a4034), hex(0x6a6252), r()), 0.75 + r() * 0.4), 0.3 + r() * 0.6, Math.max(3.2, w * 0.35));
    if (d > 0) for (let i = 1; i <= n; i++) if (r() < 0.85) tw(q.ps[i][0], q.ps[i][1], q.a[i] + (r() < 0.5 ? 1 : -1) * (0.4 + r() * 0.75), len * (0.26 + r() * 0.3) * (1.1 - (i / n) * 0.35), Math.max(4.4, w * 0.56), d - 1);
  };
  tw(LS / 2, LS - 2, UP, LS * 0.72, 25, 3);
  return s;
}
/** Fallen leaves lying loose, for the forest floor. */
function fallen(): Sheet {
  const r = makeRng(77), s = new Sheet(r), n = 125;
  for (let i = 0; i < n; i++) { const z = i / n, a = r() * 6.283, rad = LS * 0.47 * r() ** 0.6, x = LS / 2 + Math.cos(a) * rad, y = LS / 2 + Math.sin(a) * rad, t = r() * 6.283, L = 70 + r() * 62; if (Math.min(x, y, LS - x, LS - y) < 20 || Math.min(x + Math.cos(t) * L, y + Math.sin(t) * L, LS - x - Math.cos(t) * L, LS - y - Math.sin(t) * L) < 14) continue; s.leaf(x, y, t, L, r() < 0.7 ? OAK(r() * 1.2) : OVATE(0.3), autumn(r, [0x6b4a28, 0x54381f, 0x7d5c30, 0x5f4c34, 0x7a4522, 0x857040], 0.55 + z * 0.55), 0.15 + z * 0.85, { bend: (r() - 0.5) * 1.3, thin: 0.5 + r() * 0.55, blotch: hex(0x33241a) }); }
  for (let i = 0; i < 7; i++) { const q = wander(r, LS * (0.15 + r() * 0.7), LS * (0.15 + r() * 0.7), r() * 6.283, 130 + r() * 130, 5, 0.6); if (q.ps.every((p) => Math.min(p[0], p[1], LS - p[0], LS - p[1]) > 12)) s.stroke(q.ps, 8, mul(WOOD, 0.9 + r() * 0.4), 0.9, 3); }
  return s;
}
/** Beard lichen that hangs from old boughs. Drawn upside down: the root of the card is the branch. */
function beard(): Sheet {
  const r = makeRng(90), s = new Sheet(r);
  for (let i = 0; i < 150; i++) { const x = LS * (0.5 + (r() - 0.5) * 0.74), len = LS * (0.25 + 0.7 * r() ** 1.6) * (1 - Math.abs(x / LS - 0.5) * 0.9), q = wander(r, x, LS - 1, UP, len, 12, 0.3), c = mul(mix(hex(0x5c6450), hex(0x868a70), r()), 0.6 + (i / 150) * 0.5); s.stroke(q.ps, 5, c, 0.2 + (i / 150) * 0.7, 1.8); for (let k = 2; k < 12; k++) if (r() < 0.7) { const b = wander(r, q.ps[k][0], q.ps[k][1], q.a[k] + (r() - 0.5) * 1.5, 24 + r() * 40, 3, 0.5); s.stroke(b.ps, 3, c, 0.3 + (i / 150) * 0.6, 1.2); } }
  return s;
}
/** Leaded stained glass. Used as both albedo and emissive. */
function glass(): Svg {
  const r = makeRng(77), S = 512; let s = `<rect width="${S}" height="${S}" fill="#0b0a09"/>`;
  const cols = [0x8a5a1e, 0xa8772c, 0x6b3a1a, 0x8c7a4a, 0x7a2118, 0x24405a, 0x47603c, 0xb08c48];
  for (let y = -1; y < 13; y++) for (let x = -1; x < 9; x++) { const cx = x * 64 + (y % 2 ? 32 : 0) + 32, cy = y * 42; s += `<path d="M${cx} ${cy - 40}L${cx + 30} ${cy}L${cx} ${cy + 40}L${cx - 30} ${cy}Z" fill="${rgb(mul(hex(cols[Math.floor(r() * r() * cols.length)]), 0.8 + r() * 0.5))}"/>`; }
  return s;
}
const wrapSvg = (S: number, body: Svg): Buffer => Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="${S}" height="${S}" viewBox="0 0 ${S} ${S}" fill="none" stroke-linecap="round">${body}</svg>`);
/** Fill transparent texels from their surroundings at every scale, so that mipmaps never pull in a fringe. */
function bleed(d: Float32Array, S: number): void {
  const L: { S: number; d: Float32Array }[] = [{ S, d }];
  while (L[L.length - 1].S > 1) { const a = L[L.length - 1], n = a.S >> 1, o = new Float32Array(n * n * 4); for (let y = 0; y < n; y++) for (let x = 0; x < n; x++) { let w = 0; const c = [0, 0, 0]; for (const [i, j] of [[0, 0], [1, 0], [0, 1], [1, 1]]) { const q = ((y * 2 + j) * a.S + x * 2 + i) * 4, k = a.d[q + 3]; w += k; for (let m = 0; m < 3; m++) c[m] += a.d[q + m] * k; } const q = (y * n + x) * 4; for (let m = 0; m < 3; m++) o[q + m] = w ? c[m] / w : 0; o[q + 3] = w / 4; } L.push({ S: n, d: o }); }
  for (let l = L.length - 2; l >= 0; l--) { const a = L[l], b = L[l + 1]; for (let y = 0; y < a.S; y++) for (let x = 0; x < a.S; x++) { const q = (y * a.S + x) * 4, p = ((y >> 1) * b.S + (x >> 1)) * 4, k = Math.min(1, a.d[q + 3] * 3); for (let m = 0; m < 3; m++) a.d[q + m] = lerp(b.d[p + m], a.d[q + m], k); } }
}
async function foliage(name: string, s: Sheet): Promise<void> {
  const S = LS, raw = async (b: Svg, blurBy = 0): Promise<Buffer> => { let p = sharp(wrapSvg(S, b)).ensureAlpha(); if (blurBy) p = p.blur(blurBy); return p.raw().toBuffer(); };
  const [c, h, near, wide] = await Promise.all([raw(s.col), raw(s.hgt), raw(`<rect width="${S}" height="${S}" fill="#000"/>${s.hgt}`, 5), raw(`<rect width="${S}" height="${S}" fill="#000"/>${s.hgt}`, 18)]), d = new Float32Array(S * S * 4);
  for (let y = 0; y < S; y++) for (let x = 0; x < S; x++) {
    const i = (y * S + x) * 4, a = c[i + 3] / 255, H = h[i] / 255;
    // Leaves below others are shaded, and grain breaks up the flat vector fills.
    const occ = clamp(1 - clamp((near[i] / 255 - H) * 1.5) * 0.75 - clamp((wide[i] / 255 - H) * 1.2) * 0.45, 0.3, 1) * (0.86 + 0.28 * fbm2(x / 9, y / 9, 3, 5)) * (0.88 + 0.24 * fbm2(x / 70, y / 70, 2, 9));
    for (let m = 0; m < 3; m++) d[i + m] = c[i + m] * occ; d[i + 3] = a;
  }
  bleed(d, S);
  const out = Buffer.alloc(S * S * 4); for (let i = 0; i < S * S; i++) { for (let m = 0; m < 3; m++) out[i * 4 + m] = clamp(d[i * 4 + m], 0, 255); out[i * 4 + 3] = clamp(d[i * 4 + 3]) * 255; }
  await sharp(out, { raw: { width: S, height: S, channels: 4 } }).webp({ quality: 84, alphaQuality: 90, exact: true, effort: 5 }).toFile(`${OUT}${name}_c.webp`);
}

const LEAF: Record<string, () => Promise<unknown>> = {
  leaf_oak: () => foliage('leaf_oak', oakTwig()), leaf_bough: () => foliage('leaf_bough', oakBough()), leaf_ivy: () => foliage('leaf_ivy', ivyMat()), leaf_pine: () => foliage('leaf_pine', pineSpray()), leaf_fern: () => foliage('leaf_fern', fernFrond()),
  leaf_grass: () => foliage('leaf_grass', grassTuft()), leaf_bramble: () => foliage('leaf_bramble', brambleCane()), leaf_twig: () => foliage('leaf_twig', bareTwigs()), leaf_litter: () => foliage('leaf_litter', fallen()), leaf_beard: () => foliage('leaf_beard', beard()),
  glass: () => sharp(wrapSvg(512, glass())).webp({ quality: 85 }).toFile(`${OUT}glass_c.webp`),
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
  else if (LEAF[name]) await LEAF[name]();
  else throw new Error(`Unknown texture: ${name}`);
  console.log(name, `${(performance.now() - t).toFixed(0)}ms`);
}
