/**
 * Bakes HDRP texture sets: base colour, normal (+Y, as Unity expects), mask (metallic, occlusion, detail, smoothness) and height.
 *   TLN_SOURCE=<folder of raw exports> npx tsx tools/unity/textures.ts [name ...]
 * The painters are those of the browser game, run at two to four times the area. Also writes Art/materials.json.
 */
import { spawn } from 'node:child_process';
import { join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import sharp, { type Sharp } from 'sharp';
import { clamp, fbm2, hash2, lerp, makeRng, smoothstep } from '@tln/shared/math';
import { STYLES } from '../../apps/client/src/characters/cast';
import { SURFACES } from '../surfaces';
import { blur, canvas, MM } from '../texture-kit';
import { FLOWERS } from './dressing/flowers';
import { ART, borrow, put, SOURCE } from './lib';

const DIR = `${ART}Textures/`;
/** Texels along one side. Paving is under the camera all the time. The rest of the budget goes to variety. */
const SIZE: Record<string, number> = { cobble: 4096 };
const size = (n: string): number => SIZE[n] ?? 2048;
type Pix = Buffer | Uint8Array;
const img = (b: Pix, w: number, c: 1 | 3 | 4): Sharp => sharp(b, { raw: { width: w, height: w, channels: c } });
const jpg = async (file: string, s: Sharp, q: number, fine = false): Promise<void> => { put(DIR + file, await s.jpeg({ quality: q, mozjpeg: true, chromaSubsampling: fine ? '4:4:4' : '4:2:0' }).toBuffer()); };
const png = async (file: string, s: Sharp): Promise<void> => { put(DIR + file, await s.png({ compressionLevel: 9, adaptiveFiltering: true }).toBuffer()); };

/** Occlusion and smoothness in 32 steps: nobody sees the difference, and the file is half the size. The channels are kept apart from alpha while shrinking. */
async function mask(file: string, b: Buffer, n: number, to: number): Promise<void> {
  const o = Buffer.alloc(to * to * 4); for (let c = 0; c < 4; c++) { const one = Buffer.alloc(n * n); for (let i = 0; i < n * n; i++) one[i] = b[i * 4 + c]; const s = await img(one, n, 1).resize(to, to, { kernel: 'mitchell' }).toColourspace('b-w').raw().toBuffer(); for (let i = 0; i < to * to; i++) o[i * 4 + c] = Math.round((Math.round((s[i] / 255) * 31) / 31) * 255); }
  await png(file, img(o, to, 4));
}

/** Everything that follows from colour, relief in millimetres and roughness. */
async function surface(name: string, n: number, color: ArrayLike<number>, H: Float32Array, rough: ArrayLike<number>, slope: (i: number, x: number, y: number) => [number, number], metal: number, mm: number): Promise<void> {
  const near = blur(H, Math.max(2, 6 / mm)), wide = blur(blur(H, 26 / mm), 26 / mm), c = Buffer.alloc(n * n * 3), nm = Buffer.alloc(n * n * 3), mk = Buffer.alloc(n * n * 4), hb = Buffer.alloc(n * n);
  // The deepest and highest hundredth part of the texels may clip, so that one crack does not flatten everything else.
  const order = Float32Array.from({ length: 65536 }, (_, i) => H[Math.floor((i * H.length) / 65536 + (i * 977) % 199) % H.length]).sort(), lo = order[330], hi = order[order.length - 330];
  for (let y = 0, i = 0; y < n; y++) for (let x = 0; x < n; x++, i++) {
    const [nx, ny] = slope(i, x, y), l = Math.hypot(nx, ny, 1);
    for (let q = 0; q < 3; q++) c[i * 3 + q] = clamp(color[i * 3 + q], 0, 255);
    nm[i * 3] = ((nx / l) * 0.5 + 0.5) * 255; nm[i * 3 + 1] = ((ny / l) * 0.5 + 0.5) * 255; nm[i * 3 + 2] = ((1 / l) * 0.5 + 0.5) * 255;
    const ao = clamp(1 - clamp((near[i] - H[i]) * 0.09, 0, 0.35) - clamp((wide[i] - H[i]) * 0.045, 0, 0.45), 0.25, 1);
    mk[i * 4] = metal * 255; mk[i * 4 + 1] = ao * 255; mk[i * 4 + 2] = 255; mk[i * 4 + 3] = (1 - clamp(rough[i], 0.05, 1)) * 255; hb[i] = clamp((H[i] - lo) / (hi - lo || 1)) * 255;
  }
  await jpg(`Surfaces/${name}_base.jpg`, img(c, n, 3), 90); await jpg(`Surfaces/${name}_normal.jpg`, img(nm, n, 3).resize(2048, 2048), 86, true);
  await mask(`Surfaces/${name}_mask.png`, mk, n, 1024); await jpg(`Surfaces/${name}_height.jpg`, img(hb, n, 1).resize(1024, 1024, { kernel: 'mitchell' }).toColourspace('b-w'), 90);
  console.log(name, n, `relief ${(hi - lo).toFixed(1)} mm`);
}

const job: Record<string, () => Promise<unknown>> = {};
for (const [name, p] of Object.entries(SURFACES)) job[name] = async () => {
  const n = size(name); canvas(n, p.tile); const s = p.paint(), H = s.h, w = (i: number): number => i & (n - 1), k = s.relief / (2 * MM), near = blur(H, Math.max(2, 5 / MM)), wide = blur(blur(H, 22 / MM), 22 / MM);
  // The same cavity shading and slopes as tools/bake-textures.ts, so that both games show the same stone.
  for (let i = 0; i < n * n; i++) { const cav = clamp(1 + (clamp((H[i] - near[i]) * 0.05, -0.12, 0.05) + clamp((H[i] - wide[i]) * 0.014, -0.17, 0.04)) * s.cavity, 0.55, 1.1); for (let q = 0; q < 3; q++) s.c[i * 3 + q] = clamp(s.c[i * 3 + q] * cav, 18, 225); }
  await surface(name, n, s.c, H, s.r, (_i, x, y) => { let nx = (H[y * n + w(x - 1)] - H[y * n + w(x + 1)]) * k, ny = (H[w(y + 1) * n + x] - H[w(y - 1) * n + x]) * k; const g = 1 / Math.sqrt(1 + (nx * nx + ny * ny) / 3.2); nx *= g; ny *= g; return [nx, ny]; }, name === 'iron' ? 1 : 0, MM);
};
type Fn = (u: number, v: number) => { h: number; c: number[]; r: number };
const stone = borrow('tools/bake-masonry.ts', 'type RGB', '// Blocks are seen', ['dressed', 'hewn'], { clamp, hash2, lerp, smoothstep }) as { dressed: Fn; hewn: Fn };
// `k` and `base` repeat the last lines of tools/bake-masonry.ts: slope for each texel, at the size it was tuned for.
for (const [name, k, base, tile] of [['dressed', 17, 2048, 1.7], ['hewn', 5, 1024, 1.1]] as const) job[name] = async () => {
  const n = 2048, f = n / base, H = new Float32Array(n * n), c = new Float32Array(n * n * 3), q = new Float32Array(n * n), w = (i: number): number => i & (n - 1), R = Math.round((7 * n) / 1024), mm = (tile * 1000) / n; canvas(n, tile);
  for (let i = 0; i < n * n; i++) { const p = stone[name]((i % n) / n, Math.floor(i / n) / n); H[i] = p.h; q[i] = p.r; for (let z = 0; z < 3; z++) c[i * 3 + z] = p.c[z]; }
  for (let y = 0, i = 0; y < n; y++) for (let x = 0; x < n; x++, i++) { const cav = clamp(1 + (H[i] - (H[y * n + w(x + R)] + H[y * n + w(x - R)] + H[w(y + R) * n + x] + H[w(y - R) * n + x]) / 4) * 1.6, 0.5, 1.16); for (let z = 0; z < 3; z++) c[i * 3 + z] = clamp(c[i * 3 + z] * cav, 0, 255); }
  // Heights here have no unit. The slope that the normal uses says how many millimetres one step is worth.
  const rise = 2 * k * f * mm, M = H.map((v) => v * rise);
  await surface(name, n, c, M, q, (_i, x, y) => [-(H[y * n + w(x + 1)] - H[y * n + w(x - 1)]) * k * f, (H[w(y + 1) * n + x] - H[w(y - 1) * n + x]) * k * f], 0, mm);
};

/* Foliage is vector work, so it is simply drawn larger. Two pictures come out: colour with coverage, and the height above the card. */
const BIG = 2, swap = (s: string, pairs: [string, string][]): string => pairs.reduce((t, [a, b]) => { if (!t.includes(a)) throw new Error(`bake-textures.ts has changed: ${a}`); return t.replace(a, b); }, s);
const leaves = borrow('tools/bake-textures.ts', 'type Svg = string', 'const only = process.argv', ['LEAF', 'glass', 'wrapSvg'], {
  clamp, fbm2, lerp, makeRng, smoothstep, sharp, BIG, OUT: '',
  mix: (a: number[], b: number[], t: number) => a.map((v, i) => lerp(v, b[i], t)), mul: (a: number[], k: number) => a.map((v) => v * k), hex: (h: number) => [(h >> 16) & 255, (h >> 8) & 255, h & 255],
  emit: async (name: string, out: Buffer, h: Buffer, S: number): Promise<void> => {
    const n = Buffer.alloc(S * S * 3), at = (x: number, y: number): number => h[(clamp(y, 0, S - 1) * S + clamp(x, 0, S - 1)) * 4] / 255;
    for (let y = 0; y < S; y++) for (let x = 0; x < S; x++) { const nx = (at(x - 1, y) - at(x + 1, y)) * 1.6, ny = (at(x, y + 1) - at(x, y - 1)) * 1.6, l = Math.hypot(nx, ny, 1), i = (y * S + x) * 3; n[i] = ((nx / l) * 0.5 + 0.5) * 255; n[i + 1] = ((ny / l) * 0.5 + 0.5) * 255; n[i + 2] = ((1 / l) * 0.5 + 0.5) * 255; }
    // Texels that show nothing still colour the smaller mip levels, but need no detail of their own.
    await png(`Foliage/${name}_base.png`, img(out, S, 4)); await jpg(`Foliage/${name}_normal.jpg`, img(n, S, 3).resize(1024, 1024), 88, true); console.log(name, S);
  },
}, (s) => swap(s, [
  ['/** Bare twigs, for dead trees', `${FLOWERS}/** Bare twigs, for dead trees`], ['const LEAF: Record<string, () => Promise<unknown>> = {', "const LEAF: Record<string, () => Promise<unknown>> = { leaf_bloom: () => foliage('leaf_bloom', bloom()), leaf_star: () => foliage('leaf_star', starBed()),"],
  ['const S = LS, raw = async', 'const S = LS * BIG, raw = async'], ['sharp(wrapSvg(S, b))', 'sharp(wrapSvg(LS, b, S))'], ['p.blur(blurBy)', 'p.blur(blurBy * BIG)'], ['const wrapSvg = (S: number, body: Svg)', 'const wrapSvg = (S: number, body: Svg, W = S)'], ['width="${S}" height="${S}" viewBox', 'width="${W}" height="${W}" viewBox'],
  ['fbm2(x / 9, y / 9, 3, 5)', 'fbm2(x / BIG / 9, y / BIG / 9, 3, 5)'], ['fbm2(x / 70, y / 70, 2, 9)', 'fbm2(x / BIG / 70, y / BIG / 70, 2, 9)'],
  ['await sharp(out, { raw: { width: S, height: S, channels: 4 } }).webp({ quality: 84, alphaQuality: 90, exact: true, effort: 5 }).toFile(`${OUT}${name}_c.webp`);', 'await emit(name, out, h, S);'],
])) as { LEAF: Record<string, () => Promise<unknown>>; glass: () => string; wrapSvg: (s: number, b: string, w?: number) => Buffer };
for (const name of Object.keys(leaves.LEAF)) if (name !== 'glass') job[name] = leaves.LEAF[name];
job.glass = () => jpg('Surfaces/glass_base.jpg', sharp(leaves.wrapSvg(512, leaves.glass(), 2048)).flatten(), 92);

/* People and sculpted props arrive with one picture of each kind. The grading that the browser game does in its shader is baked in here. */
const io = new NodeIO().registerExtensions(ALL_EXTENSIONS), lin = Float32Array.from({ length: 256 }, (_, i) => { const v = i / 255; return v <= 0.04045 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4; }), srgb = (v: number): number => { const c = clamp(v); return (c <= 0.0031308 ? c * 12.92 : 1.055 * c ** (1 / 2.4) - 0.055) * 255; };
async function pictures(file: string): Promise<{ base: Buffer; normal: Buffer; mr: Buffer; n: number }> {
  const m = (await io.read(join(SOURCE, file))).getRoot().listMaterials()[0], get = async (t: { getImage(): Uint8Array | null } | null): Promise<{ data: Buffer; n: number }> => { const { data, info } = await sharp(t!.getImage()!).removeAlpha().toColourspace('srgb').raw().toBuffer({ resolveWithObject: true }); return { data, n: info.width }; };
  const b = await get(m.getBaseColorTexture()), n = await get(m.getNormalTexture()), q = await get(m.getMetallicRoughnessTexture()); if (n.n !== b.n || q.n !== b.n) throw new Error(`${file}: pictures differ in size`); return { base: b.data, normal: n.data, mr: q.data, n: b.n };
}
/** Highlights roll off instead of clipping where a tone above 1 brightens them. */
const lift = (v: number, k: number): number => { const x = v * k; return x < 0.7 ? x : 0.7 + 0.3 * (1 - Math.exp(-(x - 0.7) / 0.3)); };
async function living(name: string, file: string, tone: number, metal: number, floor: number, kind: 'cloth' | 'hide' | 'bark'): Promise<void> {
  const p = await pictures(file), { n } = p, c = Buffer.alloc(n * n * 3), k = Buffer.alloc(n * n * 4);
  for (let i = 0; i < n * n; i++) {
    const R = lin[p.base[i * 3]], G = lin[p.base[i * 3 + 1]], B = lin[p.base[i * 3 + 2]], top = Math.max(R, G, B), sat = (top - Math.min(R, G, B)) / Math.max(top, 0.02);
    const skin = kind === 'cloth' ? smoothstep(0.16, 0.3, R) * smoothstep(0.2, 0.34, sat) * smoothstep(0.78, 0.6, sat) * smoothstep(0, 0.05, R - G) * smoothstep(-0.01, 0.03, G - B) : 0, M = (p.mr[i * 3 + 2] / 255) * metal, iron = kind === 'cloth' ? M * smoothstep(0.25, 0.1, sat) : M, q = (p.mr[i * 3 + 1] / 255) * floor, rough = clamp(lerp(q, q * 0.62, skin) - iron * 0.55, 0.2, 1);
    c[i * 3] = srgb(lift(R, tone * (1 + 0.03 * skin))); c[i * 3 + 1] = srgb(lift(G, tone * (1 - 0.01 * skin))); c[i * 3 + 2] = srgb(lift(B, tone * (1 - 0.03 * skin)));
    k[i * 4] = iron * 255; k[i * 4 + 1] = 255; k[i * 4 + 2] = (1 - skin) * 255; k[i * 4 + 3] = (1 - rough) * 255;
  }
  await jpg(`Characters/${name}_base.jpg`, img(c, n, 3), 92, true); await jpg(`Characters/${name}_normal.jpg`, img(p.normal, n, 3), 92, true); await mask(`Characters/${name}_mask.png`, k, n, 1024); console.log(name, n);
}
/** The two beasts that the browser game never received. */
const TONES: Record<string, number> = { ...Object.fromEntries(Object.entries(STYLES).map(([k, v]) => [k, v.tone])), marrow: 1.2, saint: 0.9 };
for (const name of Object.keys(TONES)) job[`${name}_body`] = () => living(`${name}_body`, `${name}.rig.glb`, TONES[name], name === 'guard' ? 0.45 : 0.08, 1, name === 'warden' ? 'bark' : 'cloth');
job.hound_hide = () => living('hound_hide', 'hound.low.glb', 0.5, 0, 0.9, 'hide');
export const { SCULPT } = borrow('apps/client/src/view/worldView.ts', 'const SCULPT', '/** Sculpted props arrive', ['SCULPT']) as { SCULPT: Record<string, { height: number; yaw: number; tone: number; colour?: number }> };
for (const [name, d] of Object.entries(SCULPT)) job[name] = async () => {
  const p = await pictures(`props/${name.slice(2)}.low.glb`), { n } = p, c = Buffer.alloc(n * n * 3), k = Buffer.alloc(n * n * 4), keep = d.colour ?? 1;
  for (let i = 0; i < n * n; i++) { const v = [0, 1, 2].map((q) => lin[p.base[i * 3 + q]]), g = v[0] * 0.3 + v[1] * 0.59 + v[2] * 0.11; for (let q = 0; q < 3; q++) c[i * 3 + q] = srgb(lift(lerp(g * [1.04, 1, 0.84][q], v[q], keep), d.tone)); k[i * 4 + 1] = k[i * 4 + 2] = 255; k[i * 4 + 3] = (1 - clamp(0.86 + (p.mr[i * 3 + 1] / 255 - 0.5) * 0.24, 0.6, 1)) * 255; }
  await jpg(`Sculpts/${name}_base.jpg`, img(c, n, 3), 90); await jpg(`Sculpts/${name}_normal.jpg`, img(p.normal, n, 3), 90, true); await mask(`Sculpts/${name}_mask.png`, k, n, 512); console.log(name, n);
};

const only = process.argv.slice(2);
if (only.length) for (const n of only) { if (!job[n]) throw new Error(`Unknown texture ${n}`); await job[n](); }
else {
  if (!SOURCE) throw new Error('Set TLN_SOURCE to the folder of raw character exports');
  // Two at a time: a surface of 4096 texels needs several gigabytes while it is painted.
  const names = Object.keys(job).sort((a, b) => size(b) - size(a)); await Promise.all([0, 1, 2].map(async () => { for (let n = names.shift(); n; n = names.shift()) await new Promise<void>((ok, fail) => { spawn(process.execPath, [...process.execArgv, fileURLToPath(import.meta.url), n!], { stdio: 'inherit' }).on('exit', (c) => (c ? fail(new Error(`${n} failed`)) : ok())); }); }));
}
