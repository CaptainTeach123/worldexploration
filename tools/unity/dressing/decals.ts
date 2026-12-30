/**
 * Bakes the marks that lie on the paving: blood, straw, papers, leaves, soot, wax, moss, wheel ruts and claw marks.
 * One atlas of 4 x 4 pictures with alpha. HDRP projects them as decals, all with one material.
 *   npx tsx tools/unity/dressing/decals.ts
 */
import { mkdirSync } from 'node:fs';
import sharp from 'sharp';
import { clamp, fbm2, lerp, makeRng, noise2, smoothstep } from '@tln/shared/math';

const ART = new URL('../../../unity/Assets/LongNight/Art/Textures/Decals/', import.meta.url).pathname, T = 512, N = 4;
type RGB = [number, number, number];
type Px = (u: number, v: number) => [number, number, number, number];
const mix = (a: RGB, b: RGB, t: number): RGB => [lerp(a[0], b[0], t), lerp(a[1], b[1], t), lerp(a[2], b[2], t)];
const S = smoothstep, f1 = (v: number): string => v.toFixed(1), css = (c: RGB): string => `rgb(${c.map((v) => Math.round(clamp(v, 0, 255))).join(',')})`;
/** Fade to nothing at the border of the picture. */
const rim = (u: number, v: number, w = 0.1): number => S(0, w, Math.min(u, v, 1 - u, 1 - v));
const paint = (f: Px): Float32Array => { const d = new Float32Array(T * T * 4); for (let y = 0; y < T; y++) for (let x = 0; x < T; x++) { const p = f((x + 0.5) / T, (y + 0.5) / T); for (let q = 0; q < 4; q++) d[(y * T + x) * 4 + q] = p[q]; } return d; };
const draw = async (body: string): Promise<Float32Array> => { const o = await sharp(Buffer.from(`<svg xmlns="http://www.w3.org/2000/svg" width="${T}" height="${T}" fill="none" stroke-linecap="round" stroke-linejoin="round">${body}</svg>`)).ensureAlpha().raw().toBuffer(), d = new Float32Array(T * T * 4); for (let i = 0; i < T * T; i++) { for (let q = 0; q < 3; q++) d[i * 4 + q] = o[i * 4 + q]; d[i * 4 + 3] = o[i * 4 + 3] / 255; } return d; };

/** Blood: thick and near black in the middle, thin and red at a crusted edge. `field` is above 0 inside. */
const gore = (field: number, u: number, v: number): [number, number, number, number] => { const k = S(0, 0.05, field), deep = S(0.02, 0.28, field), edge = S(0.05, 0.015, field), n = fbm2(u * 30, v * 30, 3, 5); const c = mix(mix([44, 6, 6], [25, 4, 4], deep), [24, 4, 4], edge); return [c[0] * (0.75 + n * 0.5), c[1], c[2], k * lerp(0.72, 0.97, deep) * (0.8 + n * 0.25)]; };
const blobs = (seed: number, n: number, spread: number, big: number): [number, number, number][] => { const r = makeRng(seed); return Array.from({ length: n }, () => { const a = r() * 6.283, d = r() ** 0.8 * spread; return [0.5 + Math.cos(a) * d, 0.5 + Math.sin(a) * d, big * r() ** 3 * (1.1 - d * 1.6) + 0.004]; }); };
const nearest = (list: [number, number, number][], u: number, v: number): number => { let m = -1; for (const [x, y, q] of list) m = Math.max(m, q - Math.hypot(u - x, v - y)); return m; };

const spill = blobs(3, 160, 0.42, 0.07), drip = blobs(9, 70, 0.4, 0.045), pool: [number, number, number][] = [[0.5, 0.5, 0.17], [0.58, 0.42, 0.13], [0.42, 0.58, 0.12], [0.62, 0.56, 0.08]];
const warpX = (u: number, v: number, s: number, k: number): number => u + (fbm2(u * 5 + 3, v * 5, 4, s) - 0.5) * k, warpY = (u: number, v: number, s: number, k: number): number => v + (fbm2(u * 5, v * 5 + 7, 4, s + 9) - 0.5) * k;

function straw(seed: number, n: number, wet: number): string {
  const r = makeRng(seed); let s = '';
  for (let i = 0; i < n; i++) { const d = 205 * Math.sqrt(r()) * (r() < 0.8 ? 0.8 : 1.12), a = r() * 6.283, x = 256 + Math.cos(a) * d, y = 256 + Math.sin(a) * d, t = (r() - 0.5) * 2.4 + (Math.floor(r() * 2) * 1.2), L = 26 + r() * 66, bx = (r() - 0.5) * 18, k = (0.35 + (i / n) * 0.75) * (1 - wet * 0.55), c: RGB = [138 * k, (122 - wet * 14) * k, (84 - wet * 18) * k], x1 = clamp(x + Math.cos(t) * L, 8, 504), y1 = clamp(y + Math.sin(t) * L, 8, 504); s += `<path d="M${f1(x + 1.5)} ${f1(y + 2)}Q${f1((x + x1) / 2 + bx + 1.5)} ${f1((y + y1) / 2 + 2)} ${f1(x1 + 1.5)} ${f1(y1 + 2)}" stroke="#0a0806" stroke-opacity=".5" stroke-width="3.4"/><path d="M${f1(x)} ${f1(y)}Q${f1((x + x1) / 2 + bx)} ${f1((y + y1) / 2)} ${f1(x1)} ${f1(y1)}" stroke="${css(c)}" stroke-width="${f1(1.8 + r() * 1.7)}"/>`; }
  return s;
}
/** Loose sheets: notices, prayers and tallies. The writing is only ruled strokes. */
function papers(seed: number, n: number): string {
  const r = makeRng(seed); let s = '';
  for (let i = 0; i < n; i++) {
    const w = 46 + r() * 26, h = w * (1.25 + r() * 0.25), x = 60 + r() * 392, y = 60 + r() * 392, a = r() * 360, k = 0.62 + r() * 0.34, c: RGB = [150 * k, 146 * k, 130 * k], fold = r(); let t = '';
    const j = (): number => (r() - 0.5) * 7, tear = r() < 0.5 ? `L${f1(w * 0.2)} ${f1(h / 2 - 14)}L${f1(w * 0.05)} ${f1(h / 2 + 3)}` : '';
    for (let q = 0; q < 9; q++) { const yy = -h / 2 + 12 + q * (h - 22) / 9; if (r() < 0.12) continue; t += `<path d="M${f1(-w / 2 + 7)} ${f1(yy)}h${f1((w - 14) * (0.55 + r() * 0.45))}" stroke="#1c1814" stroke-opacity=".62" stroke-width="${q === 0 ? 4 : 1.7}" stroke-dasharray="${f1(4 + r() * 8)} ${f1(2.5)}"/>`; }
    if (r() < 0.45) t += `<circle cx="${f1((r() - 0.5) * w * 0.6)}" cy="${f1(h / 2 - 12)}" r="6" fill="#4a0d0b"/>`;
    s += `<g transform="translate(${f1(x)} ${f1(y)}) rotate(${f1(a)})"><path d="M${f1(-w / 2 + 3)} ${f1(-h / 2 + 5)}h${f1(w)}v${f1(h)}h${f1(-w)}Z" fill="#050505" fill-opacity=".5"/><path d="M${f1(-w / 2 + j())} ${f1(-h / 2 + j())}L${f1(w / 2 + j())} ${f1(-h / 2 + j())}L${f1(w / 2 + j())} ${f1(h / 2 + j())}${tear}L${f1(-w / 2 + j())} ${f1(h / 2 + j())}Z" fill="${css(c)}"/>${t}<path d="M${f1(-w / 2)} ${f1(-h * 0.1 + fold * 18)}h${f1(w)}v${f1(h * 0.3)}h${f1(-w)}Z" fill="#000" fill-opacity=".16"/></g>`;
  }
  return s;
}
function leaves(seed: number, n: number, at: (r: () => number) => [number, number], size: number, cols: RGB[]): string {
  const r = makeRng(seed); let s = '';
  for (let i = 0; i < n; i++) { const [x, y] = at(r), L = size * (0.6 + r() * 0.8), w = L * (0.22 + r() * 0.16), a = r() * 360, k = 0.42 + (i / n) * 0.7, c = cols[Math.floor(r() * cols.length)].map((v) => v * k) as RGB, b = (r() - 0.5) * L * 0.3; if (x < 30 || y < 30 || x > 482 || y > 482) continue; s += `<g transform="translate(${f1(x)} ${f1(y)}) rotate(${f1(a)})"><path d="M${f1(-L / 2 + 2)} 3Q${f1(b)} ${f1(-w + 3)} ${f1(L / 2 + 2)} 3Q${f1(b)} ${f1(w + 3)} ${f1(-L / 2 + 2)} 3Z" fill="#030303" fill-opacity=".55"/><path d="M${f1(-L / 2)} 0Q${f1(b)} ${f1(-w)} ${f1(L / 2)} 0Q${f1(b)} ${f1(w)} ${f1(-L / 2)} 0Z" fill="${css(c)}"/><path d="M${f1(-L / 2)} 0Q${f1(b)} ${f1(-w)} ${f1(L / 2)} 0" fill="${css(c.map((v) => v * 1.16) as RGB)}"/><path d="M${f1(-L / 2 - 5)} 0L${f1(L / 2)} 0" stroke="#100c08" stroke-opacity=".6" stroke-width="1.4"/></g>`; }
  return s;
}
const DEAD: RGB[] = [[58, 48, 38], [44, 37, 31], [68, 58, 46], [56, 53, 50], [62, 42, 34]], PETAL: RGB[] = [[232, 232, 226], [206, 216, 232], [214, 210, 204]];

/** Row by row from the top left. The order is mirrored in tools/unity/dressing/plan.ts. */
const TILES: (() => Float32Array | Promise<Float32Array>)[] = [
  () => paint((u, v) => { const x = warpX(u, v, 11, 0.2), y = warpY(u, v, 11, 0.2); let m = 0; for (const [a, b, q] of pool) m += Math.exp(-(((x - a) ** 2 + (y - b) ** 2) / (q * q))); return gore(Math.max(m * 0.32 - 0.16, nearest(drip, u, v) * 4), u, v).map((c, i) => (i === 3 ? c * rim(u, v) : c)) as [number, number, number, number]; }), // 0 pool
  () => paint((u, v) => { const x = Math.abs(u - 0.5 - Math.sin(v * 5) * 0.045 - (noise2(v * 7, 2, 4) - 0.5) * 0.06), w = 0.15 + 0.05 * Math.sin(v * 9 + 1), streak = fbm2(u * 26, v * 2.2, 4, 21), gap = fbm2(u * 6, v * 3, 3, 27), m = (w - x) * 1.4 + (streak - 0.52) * 0.55 + (gap - 0.5) * 0.28; const g = gore(m, u, v), film = S(0.26, 0.08, x) * (0.2 + 0.35 * streak); if (film > g[3]) { g[0] = 34; g[1] = 6; g[2] = 6; g[3] = film; } return [g[0], g[1], g[2], g[3] * S(0, 0.3, v + (streak - 0.5) * 0.5) * S(1, 0.72, v + (gap - 0.5) * 0.4) * rim(u, v, 0.08) * (0.55 + 0.45 * S(0.35, 0.65, streak)) * (0.5 + 0.5 * S(0.3, 0.55, gap))]; }), // 1 dragged
  () => paint((u, v) => { const g = gore(nearest(spill, u + (noise2(u * 14, v * 14, 6) - 0.5) * 0.03, v + (noise2(u * 14 + 5, v * 14, 7) - 0.5) * 0.03) * 5, u, v); g[3] *= rim(u, v, 0.04); return g; }), // 2 spatter
  () => paint((u, v) => { const d = Math.hypot(u - 0.5, v - 0.5), n = fbm2(u * 4, v * 4, 5, 31), m = S(0.5, 0.18, d + (n - 0.5) * 0.55); return [15, 15, 17, m * 0.72 * (0.7 + 0.5 * fbm2(u * 22, v * 22, 3, 33))]; }), // 3 old damp
  () => draw(straw(41, 190, 0.35)), // 4 straw, thin
  () => draw(`${straw(47, 620, 0.75)}`), // 5 straw, trodden
  () => draw(papers(53, 6)), // 6 papers
  () => draw(leaves(59, 520, (r) => { const a = r() * 6.283, d = 215 * r() ** 0.55; return [256 + Math.cos(a) * d, 256 + Math.sin(a) * d]; }, 23, DEAD)), // 7 leaves, drifted
  () => draw(leaves(61, 46, (r) => [40 + r() * 432, 40 + r() * 432], 24, DEAD)), // 8 leaves, few
  () => paint((u, v) => { const n = fbm2(u * 5, v * 5, 5, 71), f = fbm2(u * 48, v * 48, 3, 73), d = Math.hypot(u - 0.5, v - 0.5), m = S(0.5, 0.62, n + (0.3 - d) * 1.1 + (f - 0.5) * 0.3); const c = mix([20, 26, 16], [58, 66, 38], f * f * 1.5); return [...c, m * rim(u, v, 0.06)] as [number, number, number, number]; }), // 9 moss
  () => paint((u, v) => { const w = (c: number): number => Math.abs(u - c - (noise2(v * 4, c * 9, 5) - 0.5) * 0.03), r1 = Math.min(w(0.24), w(0.76)), n = fbm2(u * 20, v * 6, 4, 81), m = S(0.1, 0.03, r1 + (n - 0.5) * 0.07); return [30 + n * 16, 26 + n * 13, 21 + n * 10, m * 0.8 * S(0, 0.05, v) * S(1, 0.95, v)]; }), // 10 ruts
  () => paint((u, v) => { let m = 0; for (let i = 0; i < 4; i++) { const t = (v - 0.12 - i * 0.03) / (0.7 - Math.abs(i - 1.4) * 0.07); if (t < 0 || t > 1) continue; const x = 0.27 + i * 0.155 + Math.sin(t * 2.2) * 0.07 + (noise2(v * 40, i * 5, 3) - 0.5) * 0.012, w = 0.021 * Math.sin(Math.PI * Math.min(1, t * 1.25) ** 0.6) + 0.003; m = Math.max(m, S(w, w * 0.45, Math.abs(u - x))); } const pale = fbm2(u * 60, v * 9, 2, 91); return [22 + pale * 60, 21 + pale * 56, 22 + pale * 52, m * 0.95]; }), // 11 claw marks
  () => draw(leaves(97, 120, (r) => { const a = r() * 6.283, d = 210 * r() ** 0.7; return [256 + Math.cos(a) * d, 256 + Math.sin(a) * d]; }, 17, PETAL)), // 12 petals
  () => paint((u, v) => { const l = blobs(101, 26, 0.3, 0.11), q = nearest(l, warpX(u, v, 3, 0.05), warpY(u, v, 3, 0.05)), k = S(0, 0.012, q), h = S(0, 0.05, q); return [150 + h * 60, 138 + h * 56, 112 + h * 50, k * 0.95]; }), // 13 wax
  () => paint((u, v) => { const d = Math.hypot(u - 0.5, v - 0.5), n = fbm2(u * 7, v * 7, 5, 111), f = fbm2(u * 60, v * 60, 2, 113), m = S(0.4, 0.1, d + (n - 0.5) * 0.3), ash = S(0.56, 0.7, f) * S(0.3, 0.05, d); return [10 + ash * 90, 9 + ash * 88, 9 + ash * 86, m * 0.93]; }), // 14 burnt
  () => paint((u, v) => { const d = Math.hypot(u - 0.5, v - 0.5), n = fbm2(u * 4 + 4, v * 4, 4, 121), m = S(0.35, 0.31, d + (n - 0.5) * 0.4); return [8, 9, 11, m * (0.5 + 0.35 * fbm2(u * 9, v * 9, 3, 123))]; }), // 15 standing water
];

const d = new Uint8ClampedArray(T * T * N * N * 4), W = T * N;
for (let t = 0; t < TILES.length; t++) {
  const p = await TILES[t](), ox = (t % N) * T, oy = Math.floor(t / N) * T, sum = [0, 0, 0]; let w = 0;
  for (let i = 0; i < T * T; i++) { const a = p[i * 4 + 3]; w += a; for (let q = 0; q < 3; q++) sum[q] += p[i * 4 + q] * a; }
  // Clear texels take the mean colour of the picture, so that small copies have no fringe.
  for (let y = 0; y < T; y++) for (let x = 0; x < T; x++) { const i = (y * T + x) * 4, o = ((oy + y) * W + ox + x) * 4, a = clamp(p[i + 3]), k = Math.min(1, a * 4), edge = S(1, 9, Math.min(x, y, T - 1 - x, T - 1 - y)); for (let q = 0; q < 3; q++) d[o + q] = lerp(sum[q] / (w || 1), p[i + q], k); d[o + 3] = a * 255 * edge; }
}
mkdirSync(ART, { recursive: true });
await sharp(Buffer.from(d.buffer), { raw: { width: W, height: W, channels: 4 } }).png({ compressionLevel: 9 }).toFile(`${ART}ground_base.png`);
console.log('decals baked');
