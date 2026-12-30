import type { MeshBuilder, V2, V3 } from '@nocturne/engine/renderer/meshBuilder';
import { noise2, range, type Rng } from '@tln/shared/math';
import type { Placement } from '@tln/game/world/types';
import { stoneTone } from '../../../../apps/client/src/kit/gothic';
import { oak, wood } from '../../../../apps/client/src/kit/house';

/** Small parts that most things in this kit are made of. The front of everything faces +Z, and wall things hang on z = 0. */
export type Build = (b: MeshBuilder, r: Rng, pl: Placement) => void;
export type Tone = [number, number, number];
export const TAU = Math.PI * 2;
export const W = (b: MeshBuilder, r: Rng, k = 1): MeshBuilder => wood(b, oak(r, k));
export const metal = (b: MeshBuilder, k = 1): MeshBuilder => b.mat('grille').tint(k * 0.62, k * 0.66, k * 0.7);
export const copper = (b: MeshBuilder, k = 1): MeshBuilder => b.mat('grille').tint(k * 1.5, k * 0.86, k * 0.52);
export const slab = (b: MeshBuilder, r: Rng, k = 1): MeshBuilder => { b.uvShift = [r() * 9, r() * 9]; return b.mat('dressed').tint(...stoneTone(r, k, 0.5)); };
export const clay = (b: MeshBuilder, r: Rng, k = 1): MeshBuilder => { const q = range(r, 0.8, 1.1) * k, warm = r(); return b.mat('dressed').tint(1.05 * q, (0.62 + 0.2 * warm) * q, (0.42 + 0.3 * warm) * q); };
export const linen = (b: MeshBuilder, k = 1): MeshBuilder => b.mat('cloth').tint(0.46 * k, 0.43 * k, 0.37 * k);
/** Liquid or glass of a colour: water is 1, 1, 1. */
export const glaze = (b: MeshBuilder, r: number, g: number, c: number): MeshBuilder => b.mat('glaze').tint(r / 3, g / 3, c / 3);
export const bone = (b: MeshBuilder, k = 1): MeshBuilder => b.mat('marble').tint(1.75 * k, 1.6 * k, 1.28 * k);
export const at = (b: MeshBuilder, x: number, y: number, z: number, turn: number, f: () => void): void => { b.push().move(x, y, z).rotY(turn); f(); b.pop(); };
/** Profile scaled to a size and set at a height. */
export const turned = (b: MeshBuilder, x: number, y: number, z: number, s: number, profile: V2[], sides = 12): MeshBuilder => b.lathe(x, z, profile.map(([a, c]): V2 => [a * s, y + c * s]), b.close ? sides : Math.max(6, sides >> 1));

export const JUG: V2[] = [[0.3, 0], [0.42, 0.14], [0.46, 0.36], [0.36, 0.62], [0.2, 0.78], [0.18, 0.9], [0.24, 1], [0.17, 0.98], [0.14, 0.8]];
export const POT: V2[] = [[0.3, 0], [0.46, 0.12], [0.5, 0.4], [0.42, 0.62], [0.46, 0.7], [0.4, 0.69], [0.36, 0.5], [0, 0.42]];
export const BOWL: V2[] = [[0.16, 0], [0.2, 0.05], [0.44, 0.26], [0.5, 0.36], [0.45, 0.35], [0.3, 0.16], [0, 0.12]];

/** Tallow at one moment of its life: 0 fresh, 1 half burnt, 2 a stump that has run over, 3 out with a black wick, 4 fallen. */
export function candle(b: MeshBuilder, r: Rng, x: number, y: number, z: number, state: number, k = 1): void {
  const R = range(r, 0.016, 0.026) * k, h = ([0.24, 0.15, 0.055, 0.1, 0.17][state] ?? 0.15) * range(r, 0.85, 1.15) * k, q = r() * 9;
  if (state === 4) { b.push().move(x, y + R, z).rotY(r() * TAU).rotZ(Math.PI / 2); b.mat('wax', 0.72).lathe(0, 0, [[R, 0], [R * 0.95, h], [0, h + 0.003]], 7).pop(); b.mat('wax', 0.7).lathe(x, z, [[R * 3, y + 0.002], [R * 1.8, y + 0.006], [0, y + 0.007]], 9); return; }
  // Runs of wax down the side, and a foot of what has run already.
  b.mat('wax', state === 3 ? 0.66 : 0.95).lathe(x, z, state === 2 ? [[R * 3.4, y], [R * 2.6, y + 0.012], [R * 1.5, y + h * 0.6], [R * 1.35, y + h], [R * 0.7, y + h * 0.8], [0, y + h * 0.72]] : [[R * 1.8, y], [R * 1.1, y + 0.012], [R, y + h * 0.5], [R * 1.04, y + h], [R * 0.6, y + h - 0.006], [0, y + h - 0.008]], b.close ? 9 : 5);
  if (b.close) for (let i = 0; i < 3; i++) { const a = q + i * 2.1, d = h * range(r, 0.25, 0.8); b.tube([[x + Math.sin(a) * R, y + h, z + Math.cos(a) * R], [x + Math.sin(a) * R * 1.12, y + h - d * 0.6, z + Math.cos(a) * R * 1.12], [x + Math.sin(a) * R * 1.05, y + h - d, z + Math.cos(a) * R * 1.05]], [R * 0.16, R * 0.24, R * 0.3], 4); }
  b.mat('dark').beam([x, y + h - 0.01, z], [x, y + h + 0.016, z], 0.004);
  if (state < 3) b.mat('flame').lathe(x, z, [[0.003, y + h + 0.012], [0.012 * k, y + h + 0.034], [0.007 * k, y + h + 0.062], [0, y + h + 0.1 * k]], 6);
}
/** A clutch of candles in mixed states on a skin of old wax. `lit` is the share that still burns. */
export function clutch(b: MeshBuilder, r: Rng, x: number, y: number, z: number, n: number, spread: number, lit = 0.7): void {
  b.mat('wax', 0.6).lathe(x, z, [[spread * 1.05, y + 0.001], [spread * 0.8, y + 0.008], [spread * 0.3, y + 0.014], [0, y + 0.015]], b.close ? 14 : 7);
  for (let i = 0; i < n; i++) { const a = i * 2.4 + r(), d = spread * Math.sqrt((i + 0.3) / n) * 0.92; candle(b, r, x + Math.sin(a) * d, y, z + Math.cos(a) * d, r() < lit ? Math.floor(r() * 3) : r() < 0.75 ? 3 : 4); }
}
/** Cloth hanging from an edge between two points, with folds that deepen towards the hem. `mat` may be one that the wind moves. */
export function hung(b: MeshBuilder, r: Rng, mat: string, tone: Tone, x0: number, x1: number, y: number, z: number, drop: number, o: { folds?: number; deep?: number; ragged?: number; sag?: number } = {}): void {
  const n = b.close ? 9 : 4, m = b.close ? 7 : 3, ph = r() * 9, deep = o.deep ?? 0.05, folds = o.folds ?? 5, w = x1 - x0;
  const f = (u: number, v: number): V3 => [x0 + u * w + Math.sin(v * 5 + ph) * 0.012 * v, y - Math.sin(u * Math.PI) * (o.sag ?? 0.03) - v * drop * (1 - (v > 0.99 ? (o.ragged ?? 0.04) * noise2(u * 9 + ph, ph, 3) : 0)), z + (Math.sin(u * folds * 3.1 + v * 1.6 + ph) * deep + Math.sin(u * folds * 7 + ph) * deep * 0.25) * (0.35 + 0.65 * v)];
  const ids: number[][] = [];
  b.mat(mat);
  for (let j = 0; j <= m; j++) { const row: number[] = []; for (let i = 0; i <= n; i++) { const u = i / n, v = j / m, p = f(u, v), a = f(Math.min(1, u + 0.02), v), c = f(Math.max(0, u - 0.02), v), dx = a[0] - c[0], dz = a[2] - c[2], l = Math.hypot(dx, dz) || 1, k = (0.72 + 0.42 * (0.5 + 0.5 * (p[2] - z) / (deep || 1))) * (0.86 + 0.24 * noise2(u * 6 + ph, v * 6, 4)) * (1 - 0.22 * v); b.tint(tone[0] * k, tone[1] * k, tone[2] * k); row.push(b.point(p, [-dz / l, 0.1, dx / l], (u * w) / 1, (v * drop) / 1, v * v)); } ids.push(row); }
  for (let j = 0; j < m; j++) for (let i = 0; i < n; i++) b.face(ids[j + 1][i], ids[j + 1][i + 1], ids[j][i + 1]).face(ids[j + 1][i], ids[j][i + 1], ids[j][i]);
}
/** Wicker: a dark hollow with stakes and woven rings. */
export function basket(b: MeshBuilder, r: Rng, x: number, y: number, z: number, R: number, h: number): void {
  const k = range(r, 0.75, 1.1), T: Tone = [0.98 * k, 0.72 * k, 0.44 * k]; b.push().move(x, y, z).rotY(r() * 6);
  b.mat('dark').lathe(0, 0, [[R * 0.8, 0.02], [R * 0.95, h * 0.94], [R * 0.91, h * 0.94], [R * 0.8, h * 0.4], [0, h * 0.4]], 10);
  if (!b.close) { b.mat('timber').tint(...T).lathe(0, 0, [[R * 0.8, 0], [R, h * 0.55], [R * 0.98, h], [R * 0.9, h], [R * 0.8, h * 0.4]], 9).pop(); return; }
  b.mat('hewn').tint(...T); const n = 12; for (let i = 0; i < n; i++) { const a = (i / n) * TAU; b.beam([Math.sin(a) * R * 0.83, 0, Math.cos(a) * R * 0.83], [Math.sin(a) * R, h, Math.cos(a) * R], 0.014); }
  const rows = Math.max(3, Math.round(h / 0.045)); for (let j = 0; j <= rows; j++) { const t = j / rows, q = R * (0.83 + 0.17 * Math.min(1, t * 1.6)), e = j === rows ? 0.016 : 0.012; b.tint(T[0] * range(r, 0.8, 1.15), T[1], T[2]); b.tube(Array.from({ length: 13 }, (_, i): V3 => { const a = (i / 12) * TAU, d = q + ((i + j) % 2 ? 0.006 : -0.006); return [Math.sin(a) * d, h * t, Math.cos(a) * d]; }), Array(13).fill(e) as number[], 4); }
  b.pop();
}
export function bucket(b: MeshBuilder, r: Rng, x: number, y: number, z: number, s: number, fill?: 'water' | 'blood' | 'lime'): void {
  const n = b.close ? 12 : 7; W(b, r, 1).lathe(x, z, [[0.13 * s, y], [0.17 * s, y + 0.3 * s]], n); b.lathe(x, z, [[0.17 * s, y + 0.3 * s], [0.155 * s, y + 0.3 * s], [0.12 * s, y + 0.04]], n); metal(b, 0.9); for (const t of [0.06, 0.22]) { const R = (0.13 + t * 0.133) * s + 0.004; b.lathe(x, z, [[R, y + t * s], [R + 0.002, y + (t + 0.03) * s]], n); }
  if (b.close) b.tube(Array.from({ length: 7 }, (_, i): V3 => { const a = (i / 6) * Math.PI; return [x + Math.cos(a) * 0.165 * s, y + (0.27 + Math.sin(a) * 0.16) * s, z + 0.05 * Math.sin(a) * s]; }), Array(7).fill(0.006) as number[], 4);
  if (fill === 'lime') b.mat('dressed', 1.9); else if (fill) glaze(b, ...(fill === 'blood' ? ([6, 0.5, 0.4] as Tone) : ([1, 1, 1] as Tone))); else b.mat('dark'); b.lathe(x, z, [[0.148 * s, y + (fill ? 0.23 : 0.05) * s], [0, y + (fill ? 0.23 : 0.05) * s]], n);
}
/** Rope laid in a loose coil. */
export function coil(b: MeshBuilder, r: Rng, x: number, y: number, z: number, R: number, turns = 4): void {
  const n = b.close ? turns * 10 : turns * 5; linen(b, 0.62).tube(Array.from({ length: n + 1 }, (_, i): V3 => { const t = i / n, a = t * turns * TAU, d = R * (0.92 + 0.16 * noise2(t * 14, R * 9, 5)); return [x + Math.sin(a) * d, y + 0.018 + t * 0.03 * turns + 0.01 * Math.sin(a * 2.3), z + Math.cos(a) * d]; }), Array(n + 1).fill(0.016) as number[], b.close ? 5 : 3);
}
export function loaf(b: MeshBuilder, r: Rng, x: number, y: number, z: number, s: number): void { const k = range(r, 0.8, 1.2); b.mat('dressed').tint(1.15 * k, 0.66 * k, 0.32 * k); b.push().move(x, y, z).rotY(r() * 6).scale(1.35, 0.8, 1).lathe(0, 0, [[s * 0.8, 0], [s, s * 0.35], [s * 0.75, s * 0.8], [0, s]], b.close ? 10 : 6).pop(); }
export function skull(b: MeshBuilder, r: Rng, x: number, y: number, z: number, s: number, turn: number): void {
  b.push().move(x, y, z).rotY(turn).rotX((r() - 0.5) * 0.5).rotZ((r() - 0.5) * 0.5); const k = range(r, 0.7, 1); bone(b, k); b.push().scale(0.86, 1, 1.1).lathe(0, 0, [[0.05 * s, 0], [0.085 * s, 0.03 * s], [0.095 * s, 0.09 * s], [0.07 * s, 0.15 * s], [0, 0.175 * s]], b.close ? 12 : 7).pop();
  b.box(0, -0.045 * s, 0.06 * s, 0.09 * s, 0.075 * s, 0.075 * s, 0.018 * s, false); b.mat('dark'); for (const e of [-1, 1]) b.push().move(e * 0.036 * s, 0.062 * s, 0.098 * s).rotX(Math.PI / 2).lathe(0, 0, [[0.024 * s, -0.01], [0.02 * s, 0.006 * s], [0, 0.006 * s]], 6).pop(); b.pop();
}
/** A long bone with two knuckles at each end. */
export function shank(b: MeshBuilder, r: Rng, p: V3, turn: number, l: number): void { b.push().move(...p).rotY(turn); bone(b, range(r, 0.65, 1)).tube([[-l / 2, 0.02, 0], [-l * 0.36, 0.018, 0], [0, 0.022, 0.012], [l * 0.36, 0.018, 0], [l / 2, 0.02, 0]], [0.026, 0.014, 0.012, 0.014, 0.028], b.close ? 6 : 4, { cap: true }).pop(); }
