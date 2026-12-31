import type { MeshBuilder, V2, V3 } from '@nocturne/engine/renderer/meshBuilder';
import type { Placement } from '@tln/game/world/types';
import { makeRng, noise2, range, type Rng } from '@tln/shared/math';
import { archPath } from '../../../apps/client/src/kit/gothic';
import { lanternHead } from '../../../apps/client/src/kit/house';
import { clay, JUG, linen, metal, slab, TAU, turned, W, type Build } from '../detail/kit/base';
import { doorArch, FLAP, headOf, SHOPS, SILL, windows, type Shop, type Tone3 } from './shops';

/** Painted boards. `k` is the wear of one board. */
export const painted = (b: MeshBuilder, t: Tone3, k = 1): MeshBuilder => b.mat(b.close ? 'board' : 'timber').tint(t[0] * k, t[1] * k, t[2] * k);
const PALE: Tone3 = [2.65, 2.4, 1.88], INK: Tone3 = [0.05, 0.043, 0.04];

/** Takes a box out of a mesh that has just been built. Triangles that reach out of it are cut at its sides, left, right and above. */
function cutOut(b: MeshBuilder, x0: number, x1: number, y1: number, inside: (z: number) => boolean, spare: (mat: string, p: number[][]) => boolean): void {
  type Buf = { p: number[]; n: number[]; u: number[]; c: number[]; s: number[]; i: number[] };
  type Vert = number[]; const N = 12;
  for (const [mat, buf] of (b as unknown as { bufs: Map<string, Buf> }).bufs) {
    const get = (i: number): Vert => [buf.p[i * 3], buf.p[i * 3 + 1], buf.p[i * 3 + 2], buf.n[i * 3], buf.n[i * 3 + 1], buf.n[i * 3 + 2], buf.u[i * 2], buf.u[i * 2 + 1], buf.c[i * 3], buf.c[i * 3 + 1], buf.c[i * 3 + 2], buf.s[i]], keep: number[] = [];
    const add = (v: Vert): number => { const k = buf.p.length / 3; buf.p.push(v[0], v[1], v[2]); buf.n.push(v[3], v[4], v[5]); buf.u.push(v[6], v[7]); buf.c.push(v[8], v[9], v[10]); buf.s.push(v[11]); return k; };
    const clip = (poly: Vert[], axis: number, at: number, side: number): Vert[] => { const out: Vert[] = []; for (let i = 0; i < poly.length; i++) { const a = poly[i], c = poly[(i + 1) % poly.length], da = (a[axis] - at) * side, dc = (c[axis] - at) * side; if (da >= 0) out.push(a); if ((da > 0 && dc < 0) || (da < 0 && dc > 0)) { const t = da / (da - dc); out.push(Array.from({ length: N }, (_, k) => a[k] + (c[k] - a[k]) * t)); } } return out; };
    for (let i = 0; i < buf.i.length; i += 3) {
      const id = [buf.i[i], buf.i[i + 1], buf.i[i + 2]], v = id.map(get), z = (v[0][2] + v[1][2] + v[2][2]) / 3, lo = Math.min(v[0][1], v[1][1], v[2][1]);
      if (!inside(z) || lo >= y1 || v.every((q) => q[0] <= x0) || v.every((q) => q[0] >= x1) || spare(mat, v)) { keep.push(...id); continue; }
      // What is left: beyond the left side, beyond the right side, and between them above.
      const mid = clip(clip(v, 0, x0, 1), 0, x1, -1); for (const part of [clip(v, 0, x0, -1), clip(v, 0, x1, 1), clip(mid, 1, y1, 1)]) if (part.length > 2) { const k = part.map(add); for (let j = 1; j < k.length - 1; j++) keep.push(k[0], k[j], k[j + 1]); }
    }
    buf.i.length = 0; for (const i of keep) buf.i.push(i);
  }
}

/** Pointed openings in a board: the whole width in arches of about 0.75 m. */
function arcade(x0: number, x1: number, y0: number, y1: number): { holes: V2[][]; at: number[]; w: number } {
  const n = Math.max(1, Math.round((x1 - x0) / 0.78)), w = (x1 - x0) / n, at = Array.from({ length: n }, (_, i) => x0 + (i + 0.5) * w);
  return { at, w, holes: at.map((x) => archPath(w - 0.11, y1 - y0, 0.92, 5).map(([a, c]): V2 => [x + a, y0 + c])) };
}

/** Takes the ground floor of a house front away and sets an open shop front of oak in its place. */
export function openShop(b: MeshBuilder, p: Placement, s: Shop): void {
  const Z = s.d / 2, X = s.w / 2 - 0.02, T = s.top, H = headOf(s), r = makeRng(p.seed ^ 0x51a7), dx = s.door.x, dw = s.door.w;
  cutOut(b, -X, X, T, (z) => z > Z - 0.5, (mat, v) => v.every((q) => q[1] < 0.2 && q[2] > Z - 0.34) && !(mat === 'dressed' && v.some((q) => Math.abs(q[0] - dx) < dw / 2 + 0.5) && v.every((q) => q[2] < Z + 0.46)));
  b.push(); b.grimeBase = 0;
  // Two piers of cut stone carry the beam, and a low wall of stone runs between them and the door.
  const stone = (x0: number, x1: number, y0: number, y1: number, z0: number, z1: number, h = 0.31): void => { const rows = Math.max(1, Math.round((y1 - y0) / h)); if (!b.fine) { slab(b, r).box((x0 + x1) / 2, y0, (z0 + z1) / 2, x1 - x0, y1 - y0, z1 - z0); return; } for (let j = 0; j < rows; j++) { const n = Math.max(1, Math.round((x1 - x0) / 0.62)), off = j % 2 ? 0.5 / n : 0; const cut = [0, ...Array.from({ length: n }, (_, i) => (i + 0.5 + off + (r() - 0.5) * 0.16 / n)).map((v) => v / n).filter((v) => v > 0.12 && v < 0.88), 1]; for (let i = 0; i < cut.length - 1; i++) { const a = x0 + (x1 - x0) * cut[i], c = x0 + (x1 - x0) * cut[i + 1], y = y0 + ((y1 - y0) * j) / rows; slab(b, r, range(r, 0.82, 1.04)).box((a + c) / 2, y + 0.003, (z0 + z1) / 2, c - a - 0.008, (y1 - y0) / rows - 0.008, z1 - z0 + r() * 0.016, 0.018, false); } } b.uvShift = [0, 0]; };
  for (const e of [-1, 1]) { stone(e > 0 ? X - 0.5 : -X, e > 0 ? X : -X + 0.5, 0, T, Z - 0.39, Z + 0.04); stone(e > 0 ? X - 0.56 : -X, e > 0 ? X : -X + 0.56, 0, 0.42, Z - 0.39, Z + 0.1); }
  { let x = -X + 0.5; const open: [number, number][] = [...windows(s), [dx - dw / 2 - 0.2, dx + dw / 2 + 0.2]]; open.sort((a, c) => a[0] - c[0]); for (const [a, c] of [...open, [X - 0.5, X] as [number, number]]) { if (a - x > 0.08) stone(x, a, 0, H + 0.14, Z - 0.39, Z - 0.02); x = Math.max(x, c); } }
  const wins = windows(s), beam = (a: V3, c: V3, w: number, d: number, k = 1): MeshBuilder => W(b, r, k).hewn(a, c, w, d, r, { rough: 0.014 });
  for (const [a, c] of wins) {
    stone(a - 0.06, c + 0.06, 0, SILL - 0.1, Z - 0.34, Z - 0.02, 0.26);
    beam([a - 0.06, SILL - 0.05, Z - 0.16], [c + 0.06, SILL - 0.05, Z - 0.16], 0.11, 0.46, 0.9);
    const g = arcade(a, c, SILL, H);
    W(b, r, 0.95).extrude([[a - 0.05, SILL - 0.08], [c + 0.05, SILL - 0.08], [c + 0.05, H + 0.14], [a - 0.05, H + 0.14]], g.holes, Z - 0.22, Z - 0.08);
    // A bench under the flap carries what is not laid out, and stands there at night as well, when the flap is up.
    { const L = c - a - 0.14, m = (a + c) / 2, legs = Math.max(2, Math.round(L / 1.3) + 1); beam([a + 0.08, 0.76, Z + 0.6], [c - 0.08, 0.76, Z + 0.6], 0.08, 0.07, 0.75); for (let i = 0; i < legs; i++) { const x = a + 0.12 + ((c - a - 0.24) * i) / (legs - 1); W(b, r, 0.72).box(x, 0, Z + 0.6, 0.085, 0.76, 0.085, 0.012).box(x, 0.3, Z + 0.34, 0.06, 0.08, 0.5, 0.01, false); } for (let i = 0; i < 3; i++) W(b, r, range(r, 0.8, 1)).box(m, 0.38, Z + 0.17 + i * 0.18, L, 0.03, 0.172, 0.006, false);
      if (b.fine) for (let x = a + 0.42; x < c - 0.35; x += range(r, 0.55, 0.85)) { const k = Math.floor(r() * 3); if (k === 0) { linen(b, range(r, 0.55, 0.75)).lathe(x, Z + 0.34, [[0.14, 0.41], [0.19, 0.46], [0.18, 0.56], [0.06, 0.65], [0.08, 0.69], [0, 0.68]], b.close ? 11 : 6); } else if (k === 1) { W(b, r, 0.9).box(x, 0.41, Z + 0.34, 0.4, 0.2, 0.34, 0.01, false); W(b, r, 1.1).box(x, 0.61, Z + 0.34, 0.42, 0.025, 0.36, 0.005, false); } else { clay(b, r, 0.9); turned(b, x, 0.41, Z + 0.34, 0.26, JUG, b.close ? 11 : 6); } } b.uvShift = [0, 0]; }
    if (b.close) for (const x of [...g.at.map((q) => q - g.w / 2), c]) beam([x, SILL, Z - 0.05], [x, H + 0.1, Z - 0.05], 0.085, 0.07, 0.8);
    if (b.close) for (const h of g.holes) painted(b, s.paint, 0.8).moulding(h, -0.035, Z - 0.09, Z - 0.05, false, false);
  }
  // The doorway: oak posts, a pointed head and a sill that is worn hollow.
  const hole = doorArch(s, b.close ? 8 : 4).map(([x, y]): V2 => [x + dx, y]);
  W(b, r, 0.85).extrude([[dx - dw / 2 - 0.2, 0], ...hole, [dx + dw / 2 + 0.2, 0], [dx + dw / 2 + 0.2, H + 0.14], [dx - dw / 2 - 0.2, H + 0.14]], [], Z - 0.3, Z - 0.03);
  if (b.fine) { painted(b, s.paint, 0.95).moulding(hole, -0.09, Z - 0.04, Z + 0.035); painted(b, s.paint, 0.55).moulding(hole.map(([x, y]): V2 => [dx + (x - dx) * 1.11, y * 1.035]), -0.03, Z - 0.03, Z + 0.06, false, false); }
  for (const e of [-1, 1]) beam([dx + e * (dw / 2 + 0.17), 0.02, Z - 0.05], [dx + e * (dw / 2 + 0.17), H + 0.1, Z - 0.05], 0.15, 0.2, 0.9);
  slab(b, r, 0.95).box(dx, -0.05, Z - 0.17, dw + 0.1, 0.085, 0.52, 0.02); b.uvShift = [0, 0];
  // The beam over all, its painted board, and a row of small pointed drops below it.
  b.grimeBase = null; beam([-X, H + 0.24, Z - 0.12], [X, H + 0.24, Z - 0.12], 0.26, 0.42, 0.8);
  b.stain = (x, y) => 0.8 + 0.35 * noise2(x * 2.2, y * 5, 7) - (y > T - 0.12 ? 0.25 : 0);
  const f0 = H + 0.34, f1 = T - 0.04; painted(b, s.paint).box(0, f0, Z + 0.03, 2 * X - 0.1, f1 - f0, 0.07, 0.012, false); b.stain = null;
  if (b.fine) {
    W(b, r, 0.7).box(0, f1 - 0.02, Z + 0.07, 2 * X, 0.09, 0.2, 0.02, false); W(b, r, 0.7).box(0, f0 - 0.05, Z + 0.055, 2 * X, 0.07, 0.13, 0.02, false);
    const n = Math.round((2 * X) / 0.34), w = (2 * X - 0.12) / n; for (let i = 0; i < n; i++) { const x = -X + 0.06 + (i + 0.5) * w; painted(b, PALE, 0.42).moulding(archPath(w * 0.72, 0.31, 1.05, 3).map(([a, c]): V2 => [x + a, f0 + 0.07 + c]), -0.03, Z + 0.06, Z + 0.085, false, false); if (b.close) metal(b, 0.9).push().move(x, f0 + 0.22, Z + 0.068).rotX(HP).lathe(0, 0, [[0.028, 0], [0.02, 0.014], [0, 0.02]], 6).pop(); }
  }
  // Behind all of it a dark board, so that no light shows between beam and wall.
  b.mat('dark').quad([-X, H + 0.1, Z - 0.37], [X, H + 0.1, Z - 0.37], [X, T + 0.1, Z - 0.37], [-X, T + 0.1, Z - 0.37]);
  b.pop();
}
const HP = Math.PI / 2;

/** The picture on sign and awning: few large shapes, laid in the plane z = 0 around the middle, about 1 across. Each shape is drawn by `cut`. */
export function symbol(key: string, cut: (p: V2[]) => void, ring: (x: number, y: number, R: number, t: number, a0?: number, a1?: number) => void, line: (p: V2[], t: number) => void): void {
  const disc = (x: number, y: number, R: number, n = 14): V2[] => Array.from({ length: n }, (_, i): V2 => [x + Math.cos((i / n) * TAU) * R, y + Math.sin((i / n) * TAU) * R]);
  switch (key) {
    // A pretzel, as large as the board.
    case 'baker': line([[-0.2, -0.36], [-0.12, -0.16], [0.02, 0.02], [0.2, 0.22], [0.34, 0.24], [0.42, 0.08], [0.37, -0.14], [0.22, -0.29], [0, -0.35], [-0.22, -0.29], [-0.37, -0.14], [-0.42, 0.08], [-0.34, 0.24], [-0.2, 0.22], [-0.02, 0.02], [0.12, -0.16], [0.2, -0.36]], 0.062); break;
    case 'apothecary': cut([[-0.2, -0.34], [0.2, -0.34], [0.14, -0.26], [0.3, 0.1], [-0.3, 0.1], [-0.14, -0.26]]); cut([[-0.36, 0.1], [0.36, 0.1], [0.36, 0.18], [-0.36, 0.18]]); cut([[0.02, 0.18], [0.12, 0.18], [0.34, 0.42], [0.25, 0.47]]); break;
    case 'tavern': cut([[-0.13, -0.05], [0.13, -0.05], [0.17, 0.27], [-0.17, 0.27]]); cut([[-0.22, 0.29], [0.22, 0.29], [0, 0.44]]); ring(0, 0.45, 0.05, 0.022); for (const y of [-0.17, -0.32]) for (const x of [-0.3, -0.1, 0.1, 0.3]) ring(x, y - 0.07, 0.1, 0.03, -HP * 0.9, HP * 0.9); break;
    case 'smith': cut([[-0.42, 0.18], [-0.1, 0.06], [-0.1, -0.12], [0.12, -0.12], [0.12, 0.06], [0.34, 0.1], [0.34, 0.24], [-0.3, 0.24]]); cut([[-0.24, -0.34], [0.26, -0.34], [0.12, -0.12], [-0.1, -0.12]]); break;
    case 'pawnbroker': cut([[-0.03, -0.3], [0.03, -0.3], [0.03, 0.38], [-0.03, 0.38]]); cut([[-0.36, 0.22], [0.36, 0.22], [0.36, 0.28], [-0.36, 0.28]]); cut([[-0.18, -0.36], [0.18, -0.36], [0.1, -0.28], [-0.1, -0.28]]); for (const e of [-1, 1]) { cut([[e * 0.32 - 0.13, -0.02], [e * 0.32, -0.1], [e * 0.32 + 0.13, -0.02]]); for (const q of [-1, 1]) cut(((l: V2[]) => (q > 0 ? l : l))([[e * 0.32 - 0.008, 0.24], [e * 0.32 + q * 0.13 - 0.008, -0.02], [e * 0.32 + q * 0.13 + 0.012, -0.02], [e * 0.32 + 0.012, 0.24]])); } break;
    case 'merchant': cut([[-0.3, -0.34], [0.3, -0.34], [0.36, -0.12], [0.26, 0.1], [0.1, 0.2], [-0.1, 0.2], [-0.26, 0.1], [-0.36, -0.12]]); cut([[-0.08, 0.2], [0.08, 0.2], [0.2, 0.42], [0, 0.36], [-0.2, 0.42]]); break;
    default: cut([[-0.1, -0.36], [0.1, -0.36], [0.1, 0.1], [-0.1, 0.1]]); cut([[-0.24, -0.42], [0.24, -0.42], [0.24, -0.35], [-0.24, -0.35]]); cut([[-0.09, 0.2], [0, 0.13], [0.09, 0.2], [0.07, 0.3], [0, 0.46], [-0.07, 0.3]]); cut(disc(0, 0, 0.001, 3)); break;
  }
}
const ccw = (p: V2[]): V2[] => (p.reduce((s, a, i) => { const c = p[(i + 1) % p.length]; return s + a[0] * c[1] - c[0] * a[1]; }, 0) < 0 ? [...p].reverse() : p);

/** A smooth line through points. */
function smooth(p: V2[], per: number): V2[] { const out: V2[] = []; for (let i = 0; i < p.length - 1; i++) { const a = p[Math.max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Math.min(p.length - 1, i + 2)]; for (let k = 0; k < per; k++) { const t = k / per, q = (j: 0 | 1): number => 0.5 * (2 * b[j] + (c[j] - a[j]) * t + (2 * a[j] - 5 * b[j] + 4 * c[j] - d[j]) * t * t + (3 * b[j] - a[j] - 3 * c[j] + d[j]) * t * t * t); out.push([q(0), q(1)]); } } out.push(p[p.length - 1]); return out; }

/** One face of a board with its symbol, in the plane z = 0, middle at the origin, seen from +z. */
function face(b: MeshBuilder, r: Rng, s: Shop, size: number): void {
  const w = size / 2, n = b.close ? 5 : 1; b.stain = (x, y) => (0.84 + 0.3 * noise2(x * 5 + s.w, y * 5, 3)) * (y < -w * 0.8 ? 0.8 : 1);
  for (let i = 0; i < n; i++) { const k = range(r, 0.92, 1.06); b.uvShift = [r() * 5, r() * 5]; b.mat('plaster').tint(1.5 * k, 1.36 * k, 1.06 * k).box(-w + ((i + 0.5) * size) / n, -w, -0.02, size / n - 0.006, size, 0.04, 0.006, false); } b.uvShift = [0, 0]; b.stain = null;
  painted(b, s.paint, 0.75); for (const e of [-1, 1]) { b.box(e * (w + 0.015), -w - 0.03, 0, 0.07, size + 0.06, 0.09, 0.014, false); b.box(0, e * (w + 0.015) - 0.035, 0, size, 0.07, 0.085, 0.014, false); }
  const ink = (): MeshBuilder => b.mat('hewn').tint(...INK);
  symbol(s.key, (p) => { ink().extrude(ccw(p.map(([x, y]): V2 => [x * size, y * size])), [], 0.018, 0.04, { back: false }); }, (x, y, R, t, a0 = 0, a1 = TAU) => { const m = b.close ? 20 : 9; ink().tube(Array.from({ length: m + 1 }, (_, i): V3 => { const a = a0 + ((a1 - a0) * i) / m; return [(x + Math.sin(a) * R) * size, (y + Math.cos(a) * R) * size, 0.026]; }), Array(m + 1).fill(t * size) as number[], b.close ? 7 : 4, { cap: true, flat: 0.45 }); }, (p, t) => { const q = smooth(p, b.close ? 4 : 2); ink().tube(q.map(([x, y]): V3 => [x * size, y * size, 0.026]), q.map(() => t * size), b.close ? 7 : 4, { cap: true, flat: 0.45 }); });
}

export const FRONTS: Record<string, Build> = {
  /** Sign on an iron arm: two boards that lean together above, so that whoever looks down on the street reads them. Hinge at the origin on the wall, the arm along +z. */
  shopsign: (b, r, p) => {
    const s = SHOPS[p.p!.v], L = 2.1, m = 1.35, size = 1.0;
    metal(b, 0.75).box(0, -0.5, 0.015, 0.1, 0.86, 0.035, 0.008, false).beam([0, 0.06, 0], [0, 0.06, L], 0.045, 0.05);
    b.tube(Array.from({ length: 11 }, (_, i): V3 => { const t = i / 10; return [0, -0.46 + 0.5 * t ** 0.55, 0.02 + 0.62 * t ** 1.6]; }), Array(11).fill(0.017) as number[], 6);
    if (b.close) { for (const [cy, cz, R] of [[-0.14, 0.2, 0.11], [0.2, 0.34, 0.1], [0.2, 0.72, 0.08], [0.18, 1.7, 0.08]] as const) b.tube(Array.from({ length: 14 }, (_, i): V3 => { const a = i * 0.5 + 0.6, q = R * (1 - i * 0.055); return [0, cy + Math.cos(a) * q, cz + Math.sin(a) * q]; }), Array(14).fill(0.011) as number[], 5, { cap: true }); for (let i = 0; i < 4; i++) b.lathe(0, 0.5 + i * 0.42, [[0.016, 0.08], [0.022, 0.12], [0, 0.24]], 5); }
    for (const e of [-1, 1]) b.beam([0, 0.05, m + e * 0.34], [0, -0.07, m + e * 0.34], 0.02);
    for (const e of [0, 1]) { b.push().move(0, -0.09, m).rotY(e ? -HP : HP).rotX(-0.2).move(0, -size / 2, 0.035); face(b, r, s, size); b.pop(); }
    painted(b, s.paint, 0.6).box(0, -0.12, m, 0.12, 0.06, size + 0.14, 0.014, false);
    lanternHead(b, 0, -0.62, L - 0.06, 0.8); metal(b, 0.75).beam([0, 0.05, L - 0.06], [0, -0.03, L - 0.06], 0.02);
  },
  /** A gallows in the open for a shop that shows the camera its back. The board is turned to whoever comes from the square and from the street. */
  shoppost: (b, r, p) => {
    const s = SHOPS[p.p!.v]; b.grimeBase = 0; for (let i = 0; i < 4; i++) b.push().rotY((i * Math.PI) / 2).move(0.2, 0, 0).rotZ(0.3).box(0, 0, 0, 0.12, 0.42, 0.14, 0.02, false).pop(); slab(b, r, 0.9).box(0, -0.02, 0, 0.52, 0.16, 0.52, 0.04); b.uvShift = [0, 0]; W(b, r, 0.75).hewn([0, 0, 0], [0, 3.45, 0], 0.17, 0.17, r, { rough: 0.012 }); b.grimeBase = null;
    b.push().rotY(p.p!.turn ?? 0); W(b, r, 0.8).hewn([0, 3.28, -0.35], [0, 3.28, 1.55], 0.13, 0.13, r).hewn([0, 2.62, 0.05], [0, 3.24, 0.7], 0.09, 0.09, r); for (const e of [-1, 1]) metal(b, 0.75).beam([0, 3.22, 0.85 + e * 0.34], [0, 3.02, 0.85 + e * 0.34], 0.022);
    for (const e of [0, 1]) { b.push().move(0, 3.02, 0.85).rotY(e ? -HP : HP).rotX(-0.2).move(0, -0.5, 0.035); face(b, r, s, 1.0); b.pop(); } painted(b, s.paint, 0.6).box(0, 2.99, 0.85, 0.12, 0.06, 1.14, 0.014, false); b.pop();
    lanternHead(b, 0, 3.45, 0, 0.95); metal(b, 0.75).box(0, 3.4, 0, 0.24, 0.06, 0.24, 0.01, false);
  },
  /** Small flags in the colour of the shop on a line, from the post to the front of the house. Its ends are at x = -len / 2 and len / 2, `rise` higher at the second. */
  shopflags: (b, r, p) => {
    const s = SHOPS[p.p!.v], L = p.p!.len, up = p.p!.rise ?? 0, y = (t: number): number => up * t - 0.3 * 4 * t * (1 - t) * 0.6; b.mat('cloth').tint(0.2, 0.18, 0.15).tube(Array.from({ length: 9 }, (_, i): V3 => [-L / 2 + (L * i) / 8, y(i / 8), 0]), Array(9).fill(0.009) as number[], 4);
    const n = Math.round(L / 0.42); for (let i = 0; i < n; i++) { const t = (i + 0.5) / n, x = (t - 0.5) * L, k = range(r, 0.8, 1.15), c: Tone3 = i % 2 ? [0.6, 0.56, 0.46] : s.cloth, h = range(r, 0.3, 0.4); b.mat('linen').tint(c[0] * k, c[1] * k, c[2] * k); const ids = [[-0.14, 0], [0.14, 0], [0, -h]].map(([a, c2], j) => b.point([x + a, y(t) + c2, j === 2 ? (r() - 0.5) * 0.1 : 0], [0, 0.15, 1], a + 0.5, 1 + c2, j === 2 ? 1 : 0)); b.face(ids[2], ids[1], ids[0]); }
  },
  /** An awning over the window, with the sign of the shop painted on its top. Middle of its upper edge at the origin. */
  shopawning: (b, r, p) => {
    const s = SHOPS[p.p!.v], w = p.p!.w, D = 1.12, drop = 0.6, n = Math.max(3, Math.round(w / 0.42)), M = b.close ? 6 : 2, ph = r() * 9, S = 3;
    const f = (u: number, v: number): V3 => [(u - 0.5) * w, -drop * v - Math.sin(v * Math.PI) * 0.07 - Math.sin(u * n * Math.PI) ** 2 * 0.03 * v, 0.02 + D * v];
    const quad = (u0: number, u1: number, v0: number, v1: number, t: Tone3, k: number, lift = 0): void => { const q = ([a, y, z]: V3): V3 => [a, y + lift, z + lift * 0.5]; b.mat('cloth').tint(t[0] * k, t[1] * k, t[2] * k).quad(q(f(u0, v1)), q(f(u1, v1)), q(f(u1, v0)), q(f(u0, v0))); };
    const m = n * (b.close ? S : 1); for (let i = 0; i < m; i++) for (let j = 0; j < M; j++) { const band = Math.floor((i / m) * n), t = s.stripe && band % 2 ? s.stripe : s.cloth, k = (0.86 + 0.3 * noise2(i * 0.5 + ph, j * 0.7, 5)) * (0.93 + 0.1 * Math.cos(((i + 0.5) / m) * n * TAU)); quad(i / m, (i + 1) / m, j / M, (j + 1) / M, t, k); }
    // A hem cut in tongues.
    for (let i = 0; i < n; i++) { const a = f(i / n, 1), c = f((i + 1) / n, 1), h = 0.2 + r() * 0.03, t = s.stripe && i % 2 ? s.stripe : s.cloth, x = (a[0] + c[0]) / 2, y = Math.min(a[1], c[1]) + 0.01; b.mat('cloth').tint(t[0] * 0.8, t[1] * 0.8, t[2] * 0.8).poly([[a[0] + 0.008, y - h * 0.6, a[2] + 0.02], [x, y - h, a[2] + 0.025], [c[0] - 0.008, y - h * 0.6, c[2] + 0.02], c, a]); }
    // The sign lies in the slope of the cloth, dark on a pale round.
    if (b.fine) {
      const g = Math.min(0.92, D * 0.9), at = (x: number, y: number, l: number): V3 => { const v = 0.52 - (y * g) / Math.hypot(D, drop), q = f(0.5 + (x * g) / w, v); return [q[0], q[1] + l + 0.03, q[2] + l * 0.5]; }, flat = (q: V2[], l: number): void => { b.poly(ccw(q).map(([x, y]) => at(x, y, l))); };
      const pale: Tone3 = s.stripe ? [0.62, 0.57, 0.46] : [0.66, 0.6, 0.48]; b.mat('cloth').tint(...pale); flat(Array.from({ length: 18 }, (_, i): V2 => [Math.cos((i / 18) * TAU) * 0.56, Math.sin((i / 18) * TAU) * 0.52]), 0.012); b.mat('cloth').tint(0.03, 0.026, 0.024);
      symbol(s.key, (q) => flat(q, 0.022), (x, y, R, t, a0 = 0, a1 = TAU) => { const c = 14; for (let i = 0; i < c; i++) { const a = a0 + ((a1 - a0) * i) / c, e = a0 + ((a1 - a0) * (i + 1)) / c, P = (A: number, K: number): V2 => [x + Math.sin(A) * K, y + Math.cos(A) * K]; flat([P(a, R - t), P(e, R - t), P(e, R + t), P(a, R + t)], 0.022); } }, (p, t) => { const q = smooth(p, 3); for (let i = 0; i < q.length - 1; i++) { const [ax, ay] = q[i], [cx, cy] = q[i + 1], l = Math.hypot(cx - ax, cy - ay) || 1, nx = (-(cy - ay) / l) * t, ny = ((cx - ax) / l) * t, ex = ((cx - ax) / l) * t * 0.35, ey = ((cy - ay) / l) * t * 0.35; flat([[ax - nx - ex, ay - ny - ey], [cx - nx + ex, cy - ny + ey], [cx + nx + ex, cy + ny + ey], [ax + nx - ex, ay + ny - ey]], 0.022 + (i % 2) * 0.002); } });
    }
    for (const e of [-1, 1]) W(b, r, 0.9).hewn([(e * (w - 0.08)) / 2, -1.0, 0], [(e * (w - 0.08)) / 2, -drop - 0.03, D - 0.02], 0.055, 0.055, r); W(b, r, 0.9).hewn([-w / 2 - 0.05, -drop - 0.03, D], [w / 2 + 0.05, -drop - 0.03, D], 0.055, 0.055, r); W(b, r, 0.8).box(0, -0.05, 0.03, w, 0.08, 0.06, 0.01, false);
  },
};

/** Parts of a front that move: made once for each shop, and hung by the game. Leaves have their hinge at x = 0, flaps along y = 0. */
export function movingParts(s: Shop): Record<string, (b: MeshBuilder) => void> {
  if (s.open) return {};
  const Z = 0, wins = windows(s), H = headOf(s), half = s.door.w / 2 - 0.012, arch = doorArch(s, 8), top = (x: number): number => { for (let i = 0; i < arch.length - 1; i++) { const [a, ya] = arch[i], [c, yc] = arch[i + 1]; if ((x - a) * (x - c) <= 0 && Math.abs(c - a) > 1e-6) return ya + ((yc - ya) * (x - a)) / (c - a) - 0.02; } return s.door.h * 0.6; };
  // `side` 1 hangs at the left end of the opening and reaches to +x.
  const leaf = (side: number) => (b: MeshBuilder): void => {
    const r = makeRng(77 + side * 9 + s.key.length), n = 4;
    for (let i = 0; i < n; i++) { const a = (half * i) / n + 0.003, c = (half * (i + 1)) / n - 0.003, X = (q: number): number => side * q, Y = (q: number): number => Math.max(0.5, top(side * (q - s.door.w / 2))); const P: V2[] = [[X(a), 0.04], [X(c), 0.04], [X(c), Y(c)], [X(a), Y(a)]], k = range(r, 0.82, 1.08), Q = ccw(P); b.uvShift = [r() * 5, r() * 5]; painted(b, s.paint, k).prism(Q, -0.03, 0.03, 0.008, { sides: true, joint: 0.5 }); b.push().rotY(Math.PI); painted(b, s.paint, k * 0.8).prism(ccw(P.map(([x, y]): V2 => [-x, y])), 0, 0.03, 0.008); b.pop(); }
    b.uvShift = [0, 0]; metal(b, 0.7); for (const y of [0.42, 1.55]) { b.box((side * half) / 2, y, 0.035, half * 0.9, 0.06, 0.014, 0.004, false).box((side * half) / 2, y, -0.035, half * 0.9, 0.06, 0.014, 0.004, false); if (b.close) for (let i = 0; i < 5; i++) b.push().move(side * half * (0.12 + i * 0.18), y + 0.03, 0.04).rotX(HP).lathe(0, 0, [[0.02, 0], [0.014, 0.012], [0, 0.017]], 6).pop(); }
    b.tube(Array.from({ length: 11 }, (_, i): V3 => { const a = (i / 10) * TAU; return [side * (half - 0.12) + Math.sin(a) * 0.07, 1.02 + Math.cos(a) * 0.07, 0.055]; }), Array(11).fill(0.011) as number[], 5);
  };
  // Lying flat when open: the lower one is a counter towards the street, the upper one a small roof. The outside is painted.
  const flap = (deep: number) => (b: MeshBuilder): void => {
    const r = makeRng(31 + s.key.length); for (const [a, c] of wins) { const n = Math.max(2, Math.round((c - a) / 0.5)); for (let i = 0; i < n; i++) { b.uvShift = [r() * 5, r() * 5]; painted(b, s.paint, range(r, 0.72, 0.95)).box(a + ((i + 0.5) * (c - a)) / n, -0.035, Z + deep / 2, (c - a) / n - 0.008, 0.035, deep, 0.007, false); } b.uvShift = [0, 0]; metal(b, 0.7); for (let i = 0; i < n; i += 2) b.box(a + ((i + 0.5) * (c - a)) / n, -0.048, deep / 2, 0.055, 0.014, deep * 0.9, 0.003, false); W(b, r, 0.7).box((a + c) / 2, -0.075, deep - 0.05, c - a, 0.04, 0.06, 0.006, false); }
  };
  // The wheel of the chandler, about its axle.
  const wheel = (b: MeshBuilder): void => { const r = makeRng(8); W(b, r, 0.9).lathe(0, 0, [[0.09, -0.08], [0.1, 0], [0.06, 0.06]], 10); for (let i = 0; i < 6; i++) { b.push().rotY((i * TAU) / 6); W(b, r, 1).beam([0, 0, 0.05], [0, 0.03, 0.44], 0.035); W(b, r, 1.1).beam([-0.19, 0.0, 0.42], [0.19, 0.0, 0.42], 0.022); const n = b.close ? 7 : 4; for (let k = 0; k < n; k++) { const x = -0.165 + (k * 0.33) / (n - 1), h = 0.34; b.mat('wax', 0.92).lathe(x, 0.42, [[0, -0.06 - h], [0.015, -0.055 - h], [0.016, -0.06 - h * 0.6], [0.011, -0.07], [0, -0.06]], b.close ? 6 : 4); } b.pop(); } };
  // Scales with something in one pan already, about the hook that they hang from.
  const scales = (b: MeshBuilder): void => { const r = makeRng(12); metal(b, 0.9).beam([0, 0, 0], [0, -0.45, 0], 0.014).beam([-0.4, -0.47, 0], [0.4, -0.43, 0], 0.022); for (const [x, y] of [[-0.4, -1.13], [0.4, -1.03]] as const) { for (let i = 0; i < 3; i++) metal(b, 0.8).beam([x, y + 0.63, 0], [x + Math.sin(i * 2.1) * 0.15, y, Math.cos(i * 2.1) * 0.15], 0.005); b.mat('steel').tint(1.05, 0.62, 0.36).lathe(x, 0, [[0.03, y - 0.04], [0.16, y], [0.155, y + 0.006], [0, y - 0.03]], 14); } b.mat('dressed').tint(2.2, 1.6, 0.6); for (let i = 0; i < 9; i++) b.lathe(-0.4 + range(r, -0.07, 0.07), range(r, -0.07, 0.07), [[0.013, -1.15 + i * 0.002], [0.013, -1.144 + i * 0.002], [0, -1.143 + i * 0.002]], 7); };
  /** A lantern on a chain, about its hook. */
  const lamp = (b: MeshBuilder): void => { const n = b.close ? 6 : 1; for (let i = 0; i < n; i++) metal(b, 0.8).push().move(0, -0.045 - i * 0.06, 0).rotY(i * HP).box(0, -0.036, 0, 0.034, 0.066, 0.009, 0.004).pop(); lanternHead(b, 0, -1.0, 0, 0.86); };
  const tall = H - SILL; return { ...(s.key === 'chandler' ? { shopwheel: wheel } : {}), ...(s.key === 'pawnbroker' ? { shopscales: scales } : {}), ...(s.key === 'baker' ? { shoplamp: lamp } : {}), [`shopleaf_${s.key}_l`]: leaf(1), [`shopleaf_${s.key}_r`]: leaf(-1), [`shoplow_${s.key}`]: flap(FLAP), [`shophigh_${s.key}`]: flap(tall - FLAP + 0.02) };
}

