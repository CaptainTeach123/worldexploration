/**
 * Bakes every surface of the game from code: original, tileable PBR sets.
 *   <name>_c.webp  sRGB albedo, no painted light
 *   <name>_n.webp  RG = tangent normal, B = roughness
 *   cobble_h_c.webp  height, for relief on paving
 * Foliage uses <name>_c.webp with alpha. Run with: npm run bake [-- name name]
 */
import { spawn } from 'node:child_process';
import { mkdirSync, writeFileSync } from 'node:fs';
import { availableParallelism } from 'node:os';
import { fileURLToPath } from 'node:url';
import sharp from 'sharp';
import { clamp, fbm2, hash2, lerp, makeRng, smoothstep } from '@tln/shared/math';
import { SURFACES as MAT, type Painter } from './surfaces';
import { blur, canvas, MM } from './texture-kit';

const OUT = new URL('../assets/textures/', import.meta.url).pathname;
mkdirSync(OUT, { recursive: true });
type RGB = [number, number, number];
const mix = (a: RGB, b: RGB, t: number): RGB => [lerp(a[0], b[0], t), lerp(a[1], b[1], t), lerp(a[2], b[2], t)];
const mul = (a: RGB, k: number): RGB => [a[0] * k, a[1] * k, a[2] * k];
const hex = (h: number): RGB => [(h >> 16) & 255, (h >> 8) & 255, h & 255];

/** Paints one surface, then derives the normal and the faint cavity shading from its relief. BAKE_PREVIEW=dir also writes a lit picture. */
async function bake(name: string, p: Painter): Promise<void> {
  canvas(p.size, p.tile);
  const n = p.size, s = p.paint(), H = s.h, w = (i: number): number => i & (n - 1), near = blur(H, Math.max(2, 5 / MM)), wide = blur(blur(H, 22 / MM), 22 / MM);
  const c = Buffer.alloc(n * n * 3), nm = Buffer.alloc(n * n * 3), lit = Buffer.alloc(n * n * 3), k = s.relief / (2 * MM);
  for (let y = 0, i = 0; y < n; y++) for (let x = 0; x < n; x++, i++) {
    let nx = (H[y * n + w(x - 1)] - H[y * n + w(x + 1)]) * k, ny = (H[w(y + 1) * n + x] - H[w(y - 1) * n + x]) * k;
    // Overhangs would saturate the map, so steep slopes level off.
    const g = 1 / Math.sqrt(1 + (nx * nx + ny * ny) / 3.2); nx *= g; ny *= g; const l = Math.hypot(nx, ny, 1);
    const cav = clamp(1 + (clamp((H[i] - near[i]) * 0.05, -0.12, 0.05) + clamp((H[i] - wide[i]) * 0.014, -0.17, 0.04)) * s.cavity, 0.55, 1.1), sun = Math.max(0, (nx * -0.55 + ny * 0.5 + 0.67) / l);
    for (let q = 0; q < 3; q++) { const v = clamp(s.c[i * 3 + q] * cav, 18, 225); c[i * 3 + q] = v; lit[i * 3 + q] = clamp(((v / 255) ** 2.2 * (sun * 1.7 + 0.35)) ** (1 / 2.2) * 255, 0, 255); }
    nm[i * 3] = (nx / l * 0.5 + 0.5) * 255; nm[i * 3 + 1] = (ny / l * 0.5 + 0.5) * 255; nm[i * 3 + 2] = clamp(s.r[i], 0.05, 1) * 255;
  }
  const raw = { raw: { width: n, height: n, channels: 3 as const } };
  if (name === 'cobble') {
    // Relief is marched in nine coarse steps, so it must be free of cliffs and grit.
    const f = blur(blur(H, 9 / MM), 9 / MM); let lo = 1e9, hi = -1e9; for (const v of f) { lo = Math.min(lo, v); hi = Math.max(hi, v); }
    await sharp(Buffer.from(Uint8Array.from(f, (v) => ((v - lo) / (hi - lo)) * 255)), { raw: { width: n, height: n, channels: 1 } }).resize(512, 512).webp({ quality: 92 }).toFile(`${OUT}${name}_h_c.webp`);
  }
  // Downloads are budgeted by area: quality gives way until the file fits.
  const save = async (buf: Buffer, file: string, kb: number): Promise<void> => { for (let q = 88; ; q -= 5) { const o = await sharp(buf, raw).webp({ quality: q, smartSubsample: q > 60, effort: 5 }).toBuffer(); if (o.length < kb * 1024 || q < 45) { writeFileSync(OUT + file, o); console.log(`  ${file} q${q} ${(o.length / 1024).toFixed(0)} KB`); return; } } };
  await save(c, `${name}_c.webp`, p.kb?.[0] ?? (n > 1024 ? 620 : 190)); await save(nm, `${name}_n.webp`, p.kb?.[1] ?? (n > 1024 ? 860 : 340));
  if (process.env.BAKE_PREVIEW) await sharp(lit, raw).png().toFile(`${process.env.BAKE_PREVIEW}/${name}.png`);
}

/* Foliage is drawn as vector shapes, then rasterised, which gives crisp alpha edges. */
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
/** Leaded stained glass. Used as both albedo and emissive. Each quarry is mouth-blown: uneven, streaked and seeded with bubbles, with soot along the lead. */
function glass(): Svg {
  const r = makeRng(77), S = 512, W = 64, H = 512 / 6; let s = `<rect width="${S}" height="${S}" fill="#0b0a09"/>`, lead = '';
  const cols = [0x8a5a1e, 0xa8772c, 0x6b3a1a, 0x8c7a4a, 0x7a2118, 0x24405a, 0x47603c, 0xb08c48], pane = Array.from({ length: 12 * 8 }, () => ({ c: mul(hex(cols[Math.floor(r() * r() * cols.length)]), 0.7 + r() * 0.5), a: r() * 180, k: r() }));
  for (let y = 0; y <= 12; y++) for (let x = 0; x <= 8; x++) {
    const p = pane[(y % 12) * 8 + (x % 8)], cx = x * W + (y % 2 ? W / 2 : 0), cy = (y * H) / 2, id = `g${y}_${x}`, d = `M${cx} ${cy - H / 2}L${cx + W / 2} ${cy}L${cx} ${cy + H / 2}L${cx - W / 2} ${cy}Z`;
    // The first column shows both edges of its panes, so that the tile wraps.
    for (const o of x === 8 ? [0] : [0, y % 2 && x === 7 ? -S : 0]) {
      s += `<g transform="translate(${o} 0)"><linearGradient id="${id}" gradientTransform="rotate(${p.a} .5 .5)"><stop offset="0" stop-color="${rgb(mul(p.c, 0.62))}"/><stop offset=".35" stop-color="${rgb(p.c)}"/><stop offset=".6" stop-color="${rgb(mul(p.c, 1.22))}"/><stop offset="1" stop-color="${rgb(mul(p.c, 0.78))}"/></linearGradient><path d="${d}" fill="url(#${id})"/><path d="${d}" stroke="#0a0806" stroke-opacity=".34" stroke-width="13"/><path d="${d}" stroke="#0a0806" stroke-opacity=".4" stroke-width="8"/></g>`;
      lead += `<g transform="translate(${o} 0)"><path d="${d}" stroke="#15130f" stroke-width="4.6"/><path d="${d}" stroke="#4a4740" stroke-width="1.1"/></g>`;
    }
    for (let q = 0; q < 4; q++) { const t = (((x * 7 + y * 13 + q * 29) % 17) / 17 - 0.5) * 30, u = (((x * 11 + y * 5 + q * 23) % 13) / 13 - 0.5) * 34; if (x < 8 && y < 12 && y) s += `<ellipse cx="${cx + t}" cy="${cy + u}" rx="${0.8 + p.k}" ry="${1.2 + p.k * 1.6}" fill="${rgb(mul(p.c, 1.5))}" fill-opacity=".55"/>`; }
  }
  return s + lead;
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
  if (MAT[name]) await bake(name, MAT[name]);
  else if (LEAF[name]) await LEAF[name]();
  else throw new Error(`Unknown texture: ${name}`);
  console.log(name, `${(performance.now() - t).toFixed(0)}ms`);
}
