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
import { clamp, lerp, makeRng } from '@tln/shared/math';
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
  if (MAT[name]) await bake(name, MAT[name]);
  else if (LEAF[name]) await svg(name, LEAF[name][0](), LEAF[name][1]);
  else throw new Error(`Unknown texture: ${name}`);
  console.log(name, `${(performance.now() - t).toFixed(0)}ms`);
}
