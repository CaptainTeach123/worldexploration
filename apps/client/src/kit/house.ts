import type { MeshBuilder, V2, V3 } from '@nocturne/engine/renderer/meshBuilder';
import { makeRng, noise2, range } from '@tln/shared/math';
import type { Placement } from '@tln/game/world/types';
import { archPath, bed, blocks, corbels, gableRoof, grow, hood, iron, masonry, pinnacle, plinth, quoins, rect, reveal, shift, sill, stoneTone, string, tracery, type Gap, type Tone } from './gothic';

type Rand = () => number;
/** Limewash of the region: lime, with a little ochre, oxide, soot or copper stirred in. Nothing here was ever bright. */
const WASH: Tone[] = [[1.12, 1.07, 0.98], [1.06, 0.93, 0.68], [0.98, 0.76, 0.62], [0.9, 0.92, 0.78], [0.84, 0.88, 0.9], [1.0, 0.86, 0.7], [1.18, 1.14, 1.05], [0.8, 0.75, 0.66]];
/** Oil paint gone chalky on doors and shutters, or none at all. */
const PAINT: Tone[] = [[0.62, 0.86, 0.82], [0.84, 0.56, 0.5], [1.2, 0.98, 0.7], [0.66, 0.82, 0.58], [0.62, 0.74, 0.92], [1.05, 1.02, 0.98], [0.62, 0.58, 0.54]];
const ROOF: Tone[] = [[0.86, 0.87, 0.9], [1.2, 0.86, 0.72], [1.0, 0.91, 0.82], [0.76, 0.8, 0.87], [1.32, 0.86, 0.68]];
/** Weathered oak: silver, brown or tarred. */
export const oak = (r: Rand, k = 1): Tone => { const q = (0.62 + r() * 0.34) * k, g = r() * 0.16; return [q, q * (0.96 + g * 0.2), q * (0.9 + g * 0.6)]; };
export const wood = (b: MeshBuilder, t: Tone): MeshBuilder => b.mat(b.close ? 'hewn' : 'timber').tint(...t);
/** The same oak for joinery that lies flat on a wall and need not cast a shadow. */
export const board = (b: MeshBuilder, t: Tone): MeshBuilder => b.mat(b.close ? 'board' : 'timber').tint(...t);

/** Trailing herbs in a plain box. */
function herbs(b: MeshBuilder, x: number, y: number, w: number, z: number, r: Rand): void {
  wood(b, oak(r, 0.9)).box(x, y - 0.34, z + 0.17, w + 0.06, 0.2, 0.24, 0.015); iron(b, 0.7); for (const s of [-1, 1]) b.box(x + s * w * 0.36, y - 0.37, z + 0.15, 0.03, 0.03, 0.28);
  const c = ([[0.34, 0.1, 0.09], [0.4, 0.3, 0.12], [0.5, 0.47, 0.42]] as Tone[])[Math.floor(r() * 3)], n = Math.round(w * 9);
  for (let i = 0; i < n; i++) { const px = x - w / 2 + ((i + r()) / n) * w; b.mat('leaf_ivy', range(r, 0.55, 0.95)).card(px, y - 0.3 + r() * 0.08, z + 0.1 + r() * 0.16, 0.32, 0.34, (r() - 0.5) * 2.4, r() * 1.9 - 0.2, [px, y - 0.7, z - 0.1], 0, 0.3); if (r() < 0.35) { const s = 0.018 + r() * 0.014, fy = y - 0.1 + r() * 0.12, fz = z + 0.16 + r() * 0.18; b.mat('cloth').tint(...c).lathe(px, fz, [[0, fy - s], [s, fy], [0, fy + s * 0.8]], 5); } }
}
/** Faded awning, sagging between its stays, with a frayed hem. */
function awning(b: MeshBuilder, x: number, y: number, w: number, z: number, r: Rand): void {
  const c = ([[0.27, 0.1, 0.075], [0.12, 0.17, 0.18], [0.33, 0.25, 0.12], [0.16, 0.19, 0.12]] as Tone[])[Math.floor(r() * 4)], n = Math.max(4, Math.round(w / 0.3)), D = 1.25, M = b.close ? 5 : 1, plain = r() < 0.4, ph = r() * 9;
  const f = (u: number, v: number): V3 => [x + (u - 0.5) * w, y - 0.5 * v - Math.sin(v * 3.14) * 0.1 - Math.sin(u * 3.14) * 0.1 * v + Math.sin(u * 17 + ph) * 0.018 * v, z + 0.02 + D * v];
  for (let i = 0; i < n; i++) { const u0 = i / n, u1 = (i + 1) / n, k = 0.8 + r() * 0.3, q = i % 2 && !plain ? ([0.46, 0.41, 0.33] as Tone) : c; for (let j = 0; j < M; j++) { const v0 = j / M, v1 = (j + 1) / M, s = k * (1 - v0 * 0.25); b.mat('cloth').tint(q[0] * s, q[1] * s, q[2] * s).quad(f(u0, v1), f(u1, v1), f(u1, v0), f(u0, v0)); } const a = f(u0, 1), e = f(u1, 1), h = 0.14 + r() * 0.1; b.poly([[a[0], a[1] - h * (0.7 + r() * 0.3), a[2] + 0.02], [e[0], e[1] - h, e[2] + 0.02], e, a]); }
  for (const s of [-1, 1]) wood(b, oak(r)).hewn([x + (s * w) / 2, y - 1.05, z], [x + (s * w) / 2, y - 0.52, z + D], 0.055, 0.055, r); wood(b, oak(r)).hewn([x - w / 2 - 0.06, y - 0.53, z + D], [x + w / 2 + 0.06, y - 0.53, z + D], 0.05, 0.05, r);
}

/** Ring, strap hinges and studs. Forged, so no two edges are quite parallel. */
function ironwork(b: MeshBuilder, x: number, w: number, ys: number[], z: number, r: Rand, side: number): void {
  iron(b, 0.62);
  for (const y of ys) {
    const L = w * 0.86, x0 = x - side * (w / 2 - 0.01), X = (t: number): number => x0 + side * L * t, k = 0.034, order = (p: V2[]): V2[] => (side > 0 ? p : [...p].reverse());
    b.prism(order([[X(0), y - k * 1.3], [X(0.82), y - k * 0.6], [X(0.82), y + k * 0.6], [X(0), y + k * 1.3]]), z - 0.004, z + 0.014, 0.005, { sides: true });
    if (!b.close) continue;
    b.prism(order([[X(0.8), y], [X(0.9), y - 0.05], [X(1), y], [X(0.9), y + 0.05]]), z - 0.004, z + 0.012, 0.005, { sides: true });
    for (const q of [-1, 1]) b.tube([[X(0.72), y, z + 0.008], [X(0.8), y + q * 0.06, z + 0.01], [X(0.76), y + q * 0.11, z + 0.01], [X(0.71), y + q * 0.09, z + 0.01]], [0.012, 0.011, 0.01, 0.004], 4);
    for (let i = 0; i < 6; i++) { const cx = X(0.06 + i * 0.15); b.push().move(cx, y, z + 0.012).rotX(Math.PI / 2).lathe(0, 0, [[0.016, 0], [0.012, 0.011], [0, 0.015]], 6).pop(); }
  }
}
/** Planked door in its opening. `top` gives the height of the head at each distance from the middle. */
export function door(b: MeshBuilder, x: number, y: number, w: number, h: number, z: number, top: (x: number) => number, tone: Tone, r: Rand): void {
  if (!b.close) { const n = 6, p: V2[] = [[x - w / 2, y], [x + w / 2, y]]; for (let i = 0; i <= n; i++) { const u = w / 2 - (i * w) / n; p.push([x + u, y + top(u)]); } board(b, [tone[0] * 1.2, tone[1] * 1.2, tone[2] * 1.2]).extrude(p, [], z - 0.05, z, { edges: false, back: false }); return; }
  b.mat('dark').quad([x - w / 2 - 0.1, y, z - 0.05], [x + w / 2 + 0.1, y, z - 0.05], [x + w / 2 + 0.1, y + h, z - 0.05], [x - w / 2 - 0.1, y + h, z - 0.05]);
  const n = Math.max(3, Math.round(w / 0.23)), cut = [-w / 2]; for (let i = 1; i < n; i++) cut.push(-w / 2 + (w * (i + (r() - 0.5) * 0.35)) / n); cut.push(w / 2);
  b.stain = (_x, py) => { const t = (py - y) / h; return (0.62 + 0.38 * Math.min(1, t * 4)) * (1 - 0.18 * t); };
  for (let i = 0; i < n; i++) {
    const a = cut[i] + 0.004, c = cut[i + 1] - 0.004, k = 0.78 + r() * 0.36, m = (a + c) / 2, bare = r() * 0.3, foot = y + 0.012 + r() * r() * 0.05; b.uvShift = [r() * 5, r() * 5];
    // Paint wears off some boards before others.
    board(b, tone.map((v) => (v + (0.95 - v) * bare) * k) as Tone).prism([[x + a, foot], [x + c, foot + (r() - 0.5) * 0.015], [x + c, y + top(c)], [x + m, y + top(m)], [x + a, y + top(a)]], z - 0.04, z + (r() - 0.5) * 0.014, 0.009, { sides: true, joint: 0.35, round: 0.12 });
  }
  b.stain = null; b.uvShift = [0, 0];
  const side = r() < 0.5 ? 1 : -1, hy = y + Math.min(1.05, h * 0.46), hx = x + side * (w / 2 - 0.16), f = z + 0.008;
  ironwork(b, x, w, h > 2.6 ? [y + 0.42, y + h * 0.36, y + h * 0.62] : [y + 0.4, y + h * 0.6], f, r, side);
  iron(b, 0.7).prism([[hx - 0.05, hy - 0.09], [hx + 0.05, hy - 0.09], [hx + 0.06, hy + 0.07], [hx, hy + 0.11], [hx - 0.06, hy + 0.07]], f - 0.004, f + 0.012, 0.004, { sides: true });
  b.tube(Array.from({ length: 11 }, (_, i): V3 => { const a = (i / 10) * 6.2832; return [hx + Math.sin(a) * 0.066, hy - 0.05 + Math.cos(a) * 0.066, f + 0.03 - Math.cos(a) * 0.008]; }), Array(11).fill(0.0095) as number[], 5);
}

/** Leaded casement set back in a timber or stone frame. The wall behind must have the opening. `deep` is how far the glass stands behind the face. */
function casement(b: MeshBuilder, x: number, y: number, w: number, h: number, z: number, lit: number, shutters: boolean, stone: boolean, paint: Tone, r: Rand, deep = 0.13): void {
  const g = z - deep, n = Math.max(1, Math.round(w / 0.55)), t = 0.075;
  b.mat('pane').tint(lit, lit, lit).quad([x - w / 2, y, g], [x + w / 2, y, g], [x + w / 2, y + h, g], [x - w / 2, y + h, g]);
  if (!b.close) { b.mat(stone ? 'ashlar' : 'timber', stone ? 1 : 0.72); for (let i = 0; i <= n; i++) b.box(x - w / 2 + (w * i) / n, y, z - 0.05, i % n ? 0.06 : 0.1, h, 0.12); b.box(x, y + h, z + 0.02, w + 0.24, 0.13, 0.16).box(x, y - 0.12, z + 0.06, w + 0.3, 0.12, 0.26); } else {
    const fr = (): MeshBuilder => (stone ? b.mat('dressed').tint(...stoneTone(r, 1.05, 0.6)) : board(b, oak(r, 0.95)));
    for (let i = 0; i <= n; i++) { const e = i % n === 0, px = x - w / 2 + (w * i) / n + (i === 0 ? t / 2 : i === n ? -t / 2 : 0); if (stone) { b.uvShift = [r(), r()]; fr().box(px, y, g + 0.05, e ? t : 0.07, h, e ? 0.12 : 0.13, 0.022); } else fr().hewn([px, y, g + 0.045], [px, y + h, g + 0.045], e ? t : 0.055, e ? 0.12 : 0.1, r, { rough: 0.006, ends: false, back: false, seg: 1 }); }
    if (stone) fr().box(x, y + h - 0.07, g + 0.05, w, 0.07, 0.12, 0.02).box(x, y + h * 0.62, g + 0.04, w, 0.055, 0.1, 0.02); else { fr().hewn([x - w / 2, y + h - 0.035, g + 0.045], [x + w / 2, y + h - 0.035, g + 0.045], 0.07, 0.11, r, { rough: 0.006, ends: false, back: false, seg: 1 }); fr().hewn([x - w / 2, y + h * 0.63, g + 0.03], [x + w / 2, y + h * 0.63, g + 0.03], 0.05, 0.08, r, { rough: 0.006, ends: false, back: false, seg: 1 }); }
    b.uvShift = [0, 0]; iron(b, 0.55); for (let k = 1; k * 0.36 < h; k++) b.box(x, y + k * 0.36, g + 0.012, w, 0.012, 0.012);
    if (stone) sill(b, x, y, w + 0.3, z, 0.09); else { fr().hewn([x - w / 2 - 0.16, y - 0.055, z + 0.03], [x + w / 2 + 0.16, y - 0.055, z + 0.03], 0.11, 0.2, r); fr().hewn([x - w / 2 - 0.12, y + h + 0.05, z + 0.03], [x + w / 2 + 0.12, y + h + 0.05, z + 0.03], 0.11, 0.13, r); }
  }
  if (shutters) for (const s of [-1, 1]) {
    // Boarded shutters on strap hinges. One in a few has dropped, and some have lost a board.
    if (b.close && r() < 0.08) continue;
    const W = w * 0.5, open = 0.16 + r() * 0.5, sag = r() < 0.18 ? (r() - 0.3) * 0.09 : (r() - 0.5) * 0.015, m = b.close ? Math.max(2, Math.round(W / 0.17)) : 1;
    b.push().move(x + s * (w / 2 + 0.03), y, z + 0.05).rotY(-s * open).rotZ(-s * sag);
    for (let i = 0; i < m; i++) { if (b.close && r() < 0.035) continue; const k = 0.75 + r() * 0.4, a = s * (0.03 + (W * i) / m), c = s * (0.024 + (W * (i + 1)) / m), l = Math.min(a, c), q = Math.max(a, c); b.uvShift = [r() * 5, r() * 5]; board(b, paint.map((v) => (v + (0.95 - v) * r() * 0.35) * k) as Tone).prism([[l + 0.003, r() * 0.02], [q - 0.003, r() * 0.02], [q - 0.003, h - r() * 0.015], [l + 0.003, h - r() * 0.015]], -0.02, 0.012 + r() * 0.006, 0.006, { sides: true, joint: 0.4, round: 0.1 }); }
    b.uvShift = [0, 0]; if (b.close) { board(b, paint.map((v) => v * 0.6) as Tone).quad([s > 0 ? W : -0.03, 0.02, -0.021], [s > 0 ? 0.03 : -W, 0.02, -0.021], [s > 0 ? 0.03 : -W, h - 0.02, -0.021], [s > 0 ? W : -0.03, h - 0.02, -0.021]); iron(b, 0.6); for (const v of [0.2, 0.78]) b.prism(s > 0 ? [[0, h * v - 0.022], [W * 0.9, h * v - 0.012], [W * 0.9, h * v + 0.012], [0, h * v + 0.022]] : [[-W * 0.9, h * v - 0.012], [0, h * v - 0.022], [0, h * v + 0.022], [-W * 0.9, h * v + 0.012]], 0.012, 0.026, 0.004, { sides: true }); }
    b.pop();
  }
}

type Hole = [number, number, number, number];
/** Plaster between timbers: lumpy, streaked below the sills, sooty under the eaves, and fallen away in places to show brick. */
function daub(b: MeshBuilder, x0: number, x1: number, y: number, h: number, z: number, wins: Hole[], wash: Tone, seed: number, depth = 0.25): void {
  b.mat('plaster').tint(...wash); const s = seed % 977;
  b.stain = (x, yy) => { const t = (yy - y) / h; let k = 1 - 0.3 * Math.max(0, (t - 0.72) / 0.28) - 0.22 * Math.max(0, 1 - t / 0.2); for (const [wx, wy, ww] of wins) if (yy < wy && Math.abs(x - wx) < ww * 0.62) k *= 0.8 + 0.2 * Math.min(1, (wy - yy) / 0.8); return k * (0.82 + 0.3 * noise2(x * 0.8 + s, yy * 0.35 + s, 3)); };
  b.sheet(x0, y, x1, y + h, z, wins.map(([x, yy, w, c]) => [x - w / 2, yy, x + w / 2, yy + c] as const), 0.42, (x, yy) => (noise2(x * 1.3 + s, yy * 1.3 + 9, 5) - 0.5) * 0.034 + (noise2(x * 4.1 + s, yy * 4.1 + 9, 6) - 0.5) * 0.008, depth); b.stain = null;
}
/** Exposed framing: hewn posts and rails, curved braces and pegs. Every stick is a little different. */
function framing(b: MeshBuilder, x0: number, x1: number, y: number, h: number, z: number, layout: Rand, wins: Hole[], r: Rand): void {
  const w = x1 - x0, mid = (x0 + x1) / 2, f = z + 0.012, posts: number[] = [], n = Math.max(3, Math.round(w / 0.95)), braces = [layout() < 0.85, layout() < 0.85], lean = [layout(), layout()];
  for (let i = 0; i <= n; i++) { const x = x0 + 0.1 + ((w - 0.2) * i) / n; if (!wins.some(([hx, , hw]) => Math.abs(x - hx) < hw / 2 + 0.05)) posts.push(x); }
  if (!b.close) { b.mat('timber', 0.78); for (const yy of [y, y + h - 0.2]) b.box(mid, yy, z + 0.03, w, 0.2, 0.1); for (const x of posts) b.box(x, y + 0.1, z + 0.03, 0.15, h - 0.2, 0.08); [-1, 1].forEach((s, i) => { if (braces[i]) b.beam([mid + s * (w / 2 - 0.15), y + 0.25, z + 0.03], [mid + s * (w / 2 - 0.95 - lean[i] * 0.3), y + h - 0.3, z + 0.03], 0.13, 0.07); }); return; }
  const peg = (x: number, yy: number, d: number): void => { b.push().move(x, yy, f + d).rotX(Math.PI / 2); board(b, oak(r, 1.25)).lathe(0, 0, [[0.014, -0.02], [0.012, 0.016 + r() * 0.012], [0, 0.03]], 5); b.pop(); };
  for (const x of posts) { const edge = x === posts[0] || x === posts[posts.length - 1], k = edge ? 0.2 : range(r, 0.12, 0.165); board(b, oak(r)).hewn([x + (r() - 0.5) * 0.03, y + 0.14, f], [x + (r() - 0.5) * 0.03, y + h - 0.14, f], k, 0.1, r, { ends: false, back: false, rough: 0.018 }); for (const yy of [y + 0.1, y + h - 0.1]) peg(x + (r() - 0.5) * 0.04, yy, 0.085); }
  // Rails run between the posts, at sill height and again above the windows.
  const line = wins.length ? [wins[0][1] - 0.14, wins[0][1] + wins[0][3] + 0.13] : [y + h * 0.5], stops = [...posts]; for (const yy of line) for (let i = 0; i < stops.length - 1; i++) { const a = stops[i] + 0.06, c = stops[i + 1] - 0.06; if (r() < 0.14 && !wins.some(([hx, , hw]) => hx + hw / 2 > a && hx - hw / 2 < c)) continue; board(b, oak(r)).hewn([a, yy + (r() - 0.5) * 0.04, f - 0.01], [c, yy + (r() - 0.5) * 0.04, f - 0.01], range(r, 0.1, 0.14), 0.09, r, { ends: false, back: false, seg: 1 }); }
  [-1, 1].forEach((s, i) => { if (braces[i]) board(b, oak(r)).hewn([mid + s * (w / 2 - 0.15), y + 0.3, f - 0.004], [mid + s * (w / 2 - 0.95 - lean[i] * 0.3), y + h - 0.24, f - 0.004], 0.16, 0.085, r, { ends: false, back: false, bow: [s * 0.13, 0.06, 0] }); });
  board(b, oak(r)).hewn([x0 - 0.02, y + 0.1, f + 0.012], [x1 + 0.02, y + 0.1, f + 0.012], 0.22, 0.13, r, { rough: 0.02 }); board(b, oak(r)).hewn([x0 - 0.02, y + h - 0.1, f + 0.008], [x1 + 0.02, y + h - 0.1, f + 0.008], 0.2, 0.12, r, { rough: 0.02 });
  // Where the daub has gone, the panel shows its brick nogging.
  for (let i = 0; i < posts.length - 1; i++) if (r() < 0.13) { const a = posts[i] + 0.07, c = posts[i + 1] - 0.07, yy = y + 0.2, top = Math.min(line[0] - 0.07, y + h - 0.25); if (c - a < 1.3 && top - yy > 0.3) masonry(b, r, { x0: a, x1: c, y0: yy, y1: top, z: z + 0.012, course: [0.068, 0.08], long: [0.17, 0.25], tone: [1.0, 0.66, 0.5], shade: 0.95, joint: 0.006, proud: 0.7 }); }
}
/** Ivy: stems that climb and branch, carrying leaf masses that stand off the wall and catch light on their upper side. */
export function ivy(b: MeshBuilder, x: number, z: number, H: number, spread: number, r: Rand, step?: { y: number; out: number }): void {
  const at = (y: number): number => z + (step && y > step.y ? step.out : 0), stems = b.close ? 5 : 2;
  for (let s = 0; s < stems; s++) {
    let px = x + (r() - 0.5) * spread * 0.5, y = 0; const top = H * range(r, 0.55, 1), lean = (r() - 0.5) * 0.5, path: V3[] = [], rad: number[] = [], wob = r() * 9;
    while (y < top) { path.push([px, y, at(y) + 0.035]); rad.push(0.03 * (1 - y / top) + 0.007); const st = range(r, 0.3, 0.5); y += st; px += lean * st + Math.sin(y * 2 + wob) * 0.09; }
    if (b.close && path.length > 1) b.mat('bark', 0.8).tube(path, rad, 5);
    for (const [qx, qy] of path) for (let k = 0; k < (b.close ? 2 : 1); k++) {
      // One clump: cards fan out of a hidden centre, dark within and light at the crown.
      const grow_ = (1 - (qy / (H * 1.15)) * 0.55), R = range(r, 0.24, 0.44) * grow_, cx = qx + (r() - 0.5) * 0.6 * grow_, cy = qy + (r() - 0.5) * 0.35 + 0.1, cz = at(cy) + 0.04 + R * 0.25, m = b.close ? 8 : 4;
      for (let i = 0; i < m; i++) { const a = r() * 6.2832, e = Math.sqrt(r()) * R, up = Math.cos(a), dep = Math.sqrt(Math.max(0, 1 - (e / R) ** 2)) * R * 0.75, sz = range(r, 0.34, 0.52) * (b.close ? 1 : 1.5); b.mat('leaf_ivy', (0.5 + 0.35 * (dep / R) + 0.22 * up) * range(r, 0.85, 1.1)).card(cx + Math.sin(a) * e, cy + up * e + sz * 0.3, cz + dep, sz, sz, (r() - 0.5) * 1.5 + Math.sin(a) * 0.5, Math.PI + 0.25 + (r() - 0.3) * 0.75, [cx, cy - R * 0.5, at(cy) - R * 0.7], 0, 0.1); }
    }
  }
}
/** Pavement of separate flags with a kerb of uneven stones, some sunk, chipped or missing. Local z runs from the wall to the street. */
function pavement(b: MeshBuilder, w: number, z: number, r: Rand): void {
  if (!b.close) { b.mat('flag', 0.95).box(0, -0.03, z + 0.8, w, 0.1, 1.6); b.mat('ashlar', 0.95).box(0, -0.03, z + 1.66, w, 0.14, 0.24); return; }
  b.mat('block').tint(0.34, 0.31, 0.25).quad([-w / 2, 0.028, z + 1.78], [w / 2, 0.028, z + 1.78], [w / 2, 0.028, z - 0.3], [-w / 2, 0.028, z - 0.3]);
  const flat = (x0: number, x1: number, za: number, zb: number, h: number, t: Tone, bev: number, base = -0.05): void => { b.uvShift = [r() * 9, r() * 9]; b.mat('block').tint(...t); const j = (): number => (r() - 0.5) * 0.014, ps: V2[] = [[x0 + j(), -zb + j()], [x1 + j(), -zb + j()], [x1 + j(), -za + j()], [x0 + j(), -za + j()]]; if (r() < 0.22) { const k = Math.floor(r() * 4), p = ps[k], a = ps[(k + 3) % 4], c = ps[(k + 1) % 4], m = range(r, 0.12, 0.3); ps.splice(k, 1, [p[0] + (a[0] - p[0]) * m, p[1] + (a[1] - p[1]) * m], [p[0] + (c[0] - p[0]) * m, p[1] + (c[1] - p[1]) * m]); } b.push().move((x0 + x1) / 2, h, (za + zb) / 2).rotX((r() - 0.5) * 0.02).rotZ((r() - 0.5) * 0.02).move(-(x0 + x1) / 2, 0, -(za + zb) / 2).rotX(-Math.PI / 2).prism(ps, base, 0, bev, { sides: true, joint: 0.5, round: 0.12 }).pop(); };
  let za = z + 0.02; for (let k = 0; k < 3; k++) { const zb = k === 2 ? z + 1.55 : za + range(r, 0.42, 0.6); for (let x = -w / 2; x < w / 2 - 0.02;) { let e = x + range(r, 0.5, 1.05); if (w / 2 - e < 0.35) e = w / 2; const t = stoneTone(r, 0.92); if (r() < 0.05) { flat(x + 0.01, (x + e) / 2 - 0.02, za + 0.01, zb - 0.02, 0.052, t, 0.012); flat((x + e) / 2 + 0.02, e - 0.01, za + 0.03, zb - 0.01, 0.045, t, 0.012); } else flat(x + 0.009, e - 0.009, za + 0.009, zb - 0.009, 0.062 + r() * 0.014, t, 0.012); x = e; } za = zb; }
  for (let x = -w / 2; x < w / 2 - 0.02;) { let e = x + range(r, 0.45, 1.15); if (w / 2 - e < 0.3) e = w / 2; const t = stoneTone(r, 0.98), u = r(); if (u < 0.06) { for (let i = 0; i < 4; i++) { const c = range(r, x + 0.08, e - 0.08), q = range(r, 0.05, 0.11); flat(c - q, c + q, z + 1.6 + r() * 0.12, z + 1.7 + r() * 0.16, 0.03 + r() * 0.03, t, 0.012); } } else flat(x + 0.008, e - 0.008, z + 1.56 + r() * 0.012, z + 1.79 + (r() - 0.5) * 0.045, u < 0.2 ? 0.075 : range(r, 0.105, 0.135), t, 0.026, -0.16); x = e; }
  b.uvShift = [0, 0];
}
/** Step hollowed by feet. */
function step(b: MeshBuilder, x: number, y: number, z: number, w: number, h: number, d: number, r: Rand, worn = 0.03): void {
  if (!b.close) { b.mat('ashlar').box(x, y, z + d / 2, w, h, d); return; }
  const n = 8, f = (i: number): [number, number] => { const t = i / n, q = Math.sin(t * Math.PI); return [x - w / 2 + w * t, y + h - worn * q * q]; }; b.mat('dressed').tint(...stoneTone(r, 1.05, 0.6)); b.uvShift = [r() * 9, r() * 9];
  for (let i = 0; i < n; i++) { const [a, ya] = f(i), [c, yc] = f(i + 1), zf = z + d, e = 0.025; b.quad([a, ya, zf - e], [c, yc, zf - e], [c, yc, z - 0.4], [a, ya, z - 0.4]).quad([a, ya - e, zf], [c, yc - e, zf], [c, yc, zf - e], [a, ya, zf - e]).quad([a, y - 0.05, zf], [c, y - 0.05, zf], [c, yc - e, zf], [a, ya - e, zf]); }
  for (const s of [-1, 1]) { const X = x + (s * w) / 2; if (s > 0) b.quad([X, y - 0.05, z + d], [X, y - 0.05, z - 0.1], [X, y + h, z - 0.1], [X, y + h - 0.025, z + d]); else b.quad([X, y - 0.05, z - 0.1], [X, y - 0.05, z + d], [X, y + h - 0.025, z + d], [X, y + h, z - 0.1]); } b.uvShift = [0, 0];
}
/** Hanging board on a scrolled bracket. The emblem is carved, not painted. */
function sign(b: MeshBuilder, x: number, y: number, z: number, kind: number, r: Rand, k = 1): void {
  const L = 1.15 * k; iron(b, 0.7).beam([x, y, z - 0.05], [x, y, z + L], 0.035); b.box(x, y - 0.42, z + 0.01, 0.07, 0.62, 0.025);
  if (b.close) { b.tube(Array.from({ length: 12 }, (_, i): V3 => { const t = i / 11, a = t * 4.6; return [x, y - 0.36 + t * 0.3 + Math.sin(a) * 0.06, z + 0.03 + t * L * 0.62]; }), Array.from({ length: 12 }, () => 0.013), 5); b.tube(Array.from({ length: 9 }, (_, i): V3 => { const a = (i / 8) * 5; return [x, y + 0.06 + Math.sin(a) * 0.05 * (1 - i / 11), z + L - 0.02 + Math.cos(a) * 0.05 * (1 - i / 11) - 0.05]; }), Array(9).fill(0.01) as number[], 4); }
  const w = 0.74 * k, h = 0.66 * k, cz = z + L * 0.56, t = y - 0.12 - h; iron(b, 0.7); for (const q of [-1, 1]) b.box(x, y - 0.13, cz + q * w * 0.36, 0.014, 0.14, 0.014);
  b.push().move(x, t, cz).rotY(Math.PI / 2).rotZ((r() - 0.5) * 0.05); const n = b.close ? 3 : 1; for (let i = 0; i < n; i++) { b.uvShift = [r() * 5, r() * 5]; for (const q of [0, Math.PI]) { b.push().rotY(q); wood(b, oak(r, 1.05)).prism([[-w / 2, (h * i) / n + 0.003], [w / 2, (h * i) / n + 0.003], [w / 2 - (i === n - 1 ? 0.05 : 0), (h * (i + 1)) / n - 0.003], [-w / 2 + (i === n - 1 ? 0.05 : 0), (h * (i + 1)) / n - 0.003]], 0, 0.028, 0.007, { sides: true }); b.pop(); } } b.uvShift = [0, 0];
  if (b.close) for (const q of [0, Math.PI]) {
    b.push().rotY(q).move(0, h / 2, 0.03); iron(b, 1.1);
    if (kind === 0) { b.lathe(0, 0, [[0.02, -0.17], [0.1, -0.13], [0.115, 0.04], [0.05, 0.13], [0.03, 0.2]], 6, false); b.moulding(circle(0, 0.21, 0.04), -0.014, 0, 0.02, true); } // Lantern
    else if (kind === 1) { b.lathe(0, 0, [[0.09, -0.17], [0.05, -0.12], [0.15, 0.08], [0.17, 0.09]], 8); b.beam([0.02, 0, 0.02], [0.13, 0.24, 0.03], 0.03); } // Mortar and pestle
    else if (kind === 2) { b.prism([[-0.16, 0.16], [-0.16, -0.02], [-0.09, -0.15], [0, -0.21], [0.09, -0.15], [0.16, -0.02], [0.16, 0.16]], 0, 0.03, 0.012, { sides: true }); b.mat('cloth').tint(0.3, 0.07, 0.05).prism([[-0.03, -0.17], [0.03, -0.17], [0.03, 0.14], [-0.03, 0.14]], 0.03, 0.036, 0.004); } // Shield
    else if (kind === 3) { wood(b, oak(r, 1.5)).prism([[-0.2, -0.04], [-0.12, -0.12], [0.12, -0.12], [0.2, -0.04], [0.16, 0.07], [0.06, 0.12], [-0.06, 0.12], [-0.16, 0.07]], 0, 0.045, 0.03, { sides: true }); } // Loaf
    else { b.tube(Array.from({ length: 9 }, (_, i): V3 => { const a = 0.6 + (i / 8) * 5.1; return [Math.sin(a) * 0.13, -Math.cos(a) * 0.15, 0.014]; }), [0.012, 0.022, 0.026, 0.028, 0.03, 0.028, 0.026, 0.022, 0.012], 5); } // Horseshoe
    b.pop();
  }
  b.pop();
}
export const circle = (x: number, y: number, r: number): V2[] => Array.from({ length: 10 }, (_, i) => [x + Math.cos(i * 0.6283) * r, y + Math.sin(i * 0.6283) * r]);
/** Lead downpipe with a hopper head, strapped to the wall. */
function downpipe(b: MeshBuilder, x: number, y: number, z: number, r: Rand): void {
  if (!b.close) { iron(b, 0.8).box(x, 0.2, z + 0.07, 0.1, y - 0.2, 0.09); return; }
  b.mat('dressed').tint(0.5, 0.53, 0.57).box(x, y, z + 0.13, 0.27, 0.24, 0.24, 0.03, false).box(x, y - 0.13, z + 0.1, 0.17, 0.14, 0.16, 0.03, false); for (let q = 0.24; q < y - 0.13;) { const e = Math.min(y - 0.12, q + 1.7 + r() * 0.2); b.box(x + (r() - 0.5) * 0.012, q, z + 0.075, 0.095, e - q, 0.085, 0.02); b.box(x, e - 0.09, z + 0.06, 0.17, 0.06, 0.1, 0.008); q = e; } b.tube([[x, 0.3, z + 0.075], [x, 0.17, z + 0.1], [x, 0.12, z + 0.22]], [0.06, 0.06, 0.055], 6, { cap: true });
}
/** Chimney of coursed stone with an oversailing cap, tarred by its own smoke. */
function stack(b: MeshBuilder, x: number, z: number, y0: number, y1: number, w: number, d: number, base: string, r: Rand, pots: number): void {
  if (!b.close) { b.mat(base, 0.75).box(x, y0, z, w, y1 - y0, d).box(x, y1, z, w + 0.2, 0.2, d + 0.2); } else {
    b.stain = (_x, py) => 1 - 0.6 * Math.max(0, (py - (y1 - 1.4)) / 2); b.mat('dressed').tint(0.44, 0.41, 0.36).box(x, y0, z, w - 0.03, y1 - y0, d - 0.03); const n = Math.max(1, Math.round((y1 - y0) / 0.27)), h = (y1 - y0) / n, brick: Tone = r() < 0.5 ? [0.92, 0.7, 0.58] : [1, 1, 1];
    for (let i = 0; i < n; i++) for (const s of [-1, 1]) { const c = (i + (s > 0 ? 1 : 0)) % 2 ? 0.36 : 0.62, y = y0 + i * h + 0.005, cut = -w / 2 + w * c, tone = (): Tone => { const t = stoneTone(r, 0.92); return [t[0] * brick[0], t[1] * brick[1], t[2] * brick[2]]; }; b.uvShift = [r() * 9, r() * 9]; b.mat('dressed').tint(...tone()).box(x + (-w / 2 + cut) / 2, y, z + s * d * 0.26, w * c - 0.01, h - 0.01, d * 0.5); b.tint(...tone()).box(x + (cut + w / 2) / 2, y, z + s * d * 0.26, w * (1 - c) - 0.01, h - 0.01, d * 0.5); }
    b.uvShift = [0, 0]; b.mat('dressed', 0.9).box(x, y1 - 0.36, z, w + 0.12, 0.1, d + 0.12, 0.03, false).box(x, y1, z, w + 0.16, 0.1, d + 0.16, 0.03, false).box(x, y1 + 0.1, z, w + 0.28, 0.13, d + 0.28, 0.05, false); b.stain = null;
  }
  for (let i = 0; i < pots; i++) { const px = x + (i - (pots - 1) / 2) * 0.42, h = 0.5 + r() * 0.35, y = y1 + 0.2; b.mat(b.close ? 'dressed' : 'slate').tint(0.72, 0.46, 0.34); b.push().move(px, y, z).rotZ((r() - 0.5) * 0.09).lathe(0, 0, [[0.16, 0], [0.125, h * 0.2], [0.115, h * 0.78], [0.155, h * 0.84], [0.15, h], [0.1, h], [0.09, h * 0.6]], 9); b.mat('dark').lathe(0, 0, [[0.1, h * 0.7], [0, h * 0.7]], 6); b.pop(); }
}

export function buildHouse(b: MeshBuilder, pl: Placement): void {
  // `r` lays out the house and is read the same way at every level of detail. `q` only roughens it.
  const p = pl.p!, r = makeRng(pl.seed), q = makeRng(pl.seed ^ 0x5f3759), { w, d } = p, floors = p.floors, stone = p.style === 0, grand = !!p.grand, gh = grand ? 4.2 : 3.5, fh = 3.05, Z = d / 2;
  const tone = range(r, 0.8, 1.04), wash = WASH[Math.floor(r() * WASH.length)], pl0: Tone = [wash[0] * tone, wash[1] * tone, wash[2] * tone], roof = ROOF[Math.floor(r() * ROOF.length)], trade = !!pl.tag || r() < (grand ? 0.6 : 0.3), paint = PAINT[Math.floor(r() * PAINT.length)];
  const lit = (): number => (r() < (pl.tag ? 0.95 : 0.62) ? range(r, 0.55, 1.25) : 0.02), wallTone = stoneTone(r, 1, 0.8), wallShade = range(r, 0.86, 1.06);
  b.grimeBase = 0;

  // Ground floor of masonry with a deep arched door.
  const doorX = w > 6.5 ? range(r, -1, 1) * (w / 2 - 2.3) : -w / 2 + 1.5, dw = grand ? 1.7 : 1.25, dh = grand ? 3 : 2.45, fine = b.close, ashlar = stone || grand, base = ashlar ? 'ashlar' : 'rubble';
  const slots: number[] = []; for (let x = -w / 2 + 1.35; x < w / 2 - 1; x += 2.1) if (Math.abs(x - doorX) > dw / 2 + 0.95) slots.push(x);
  const ww = grand ? 1.2 : 1, wh = grand ? 2.1 : 1.35, sy = 1.05, doorIn = shift(archPath(dw, dh, 1.02), doorX, 0.02), splay = fine ? 0.09 : 0, arched = grand || stone;
  const winIn = slots.map((x) => (arched ? shift(archPath(ww, wh, 1.02, 5), x, sy) : ([[x - ww / 2, sy], [x - ww / 2, sy + wh], [x + ww / 2, sy + wh], [x + ww / 2, sy]] as V2[])));
  bed(b, base, wallShade, rect(-w / 2, 0, w / 2, gh), [doorIn, ...winIn].map((h) => (fine ? grow(h, splay) : h)), Z - 0.42, Z, {}, wallTone);
  const gaps: Gap[] = [reveal(b, q, doorIn, Z, 0.36, { splay, band: 0.24, proud: 0.045, roll: true, len: 0.36, tie: 0.35 })];
  winIn.forEach((h, i) => {
    const x = slots[i]; if (arched) { gaps.push(reveal(b, q, h, Z, 0.24, { splay, band: 0.17, roll: grand })); tracery(b, x, sy, ww, wh, Z - 0.24, 2, lit(), false); if (fine) sill(b, x, sy, ww + 0.42, Z, 0.1); hood(b, x, sy, ww + splay * 2 + 0.34, wh + splay + 0.2, Z, 1, 0.1); } else {
      if (fine) { b.mat('block', 0.95).loft(grow(h, splay), Z, h, Z - 0.24, 0.9, 0.4); for (const s of [-1, 1]) { const jx = x + s * (ww / 2 + 0.07), n = 4; for (let k = 0; k < n; k++) { const t = k % 2 ? 0.34 : 0.2, a = s > 0 ? jx : jx - t; b.uvShift = [q() * 9, q() * 9]; b.mat('block').tint(...stoneTone(q, 1.06, 0.7)).prism([[a, sy + (wh * k) / n + 0.004], [a + t, sy + (wh * k) / n + 0.004], [a + t, sy + (wh * (k + 1)) / n - 0.004], [a, sy + (wh * (k + 1)) / n - 0.004]], Z - 0.03, Z + 0.026 + q() * 0.012, 0.018, { sides: true, joint: 0.45, round: 0.12 }); } } b.uvShift = [0, 0];
        // Oak lintel under a relieving arch of thin stones.
        wood(b, oak(q)).hewn([x - ww / 2 - 0.3, sy + wh + 0.12, Z - 0.02], [x + ww / 2 + 0.3, sy + wh + 0.12, Z - 0.02], 0.22, 0.14, q, { rough: 0.02 }); const arc: V2[] = Array.from({ length: 9 }, (_, k) => { const a = -0.72 + (k / 8) * 1.44, R = (ww / 2 + 0.3) / Math.sin(0.72); return [x + Math.sin(a) * R, sy + wh + 0.25 + (Math.cos(a) - Math.cos(0.72)) * R]; }); blocks(b, q, arc, 0.2, Z - 0.03, Z + 0.03, { len: 0.13, bevel: 0.014, shade: 0.98 }); gaps.push({ x, y0: sy - 0.12, y1: sy + wh + 0.62, half: (y) => (y < sy + wh ? ww / 2 + 0.22 : y < sy + wh + 0.22 ? ww / 2 + 0.29 : Math.max(0.05, (ww / 2 + 0.36) * (1 - (y - sy - wh - 0.22) / 0.5))) }); }
      casement(b, x, sy, ww, wh, Z, lit(), r() < 0.5, true, paint, q, 0.2);
    }
  });
  const sideWall = (s: number): void => { b.push().rotY((s * Math.PI) / 2).extrude(rect(-Z, 0, Z, gh), [], w / 2 - 0.4, w / 2, { back: false, edges: false }).pop(); };
  if (!fine) b.mat(base).tint(wallShade * wallTone[0], wallShade * wallTone[1], wallShade * wallTone[2]); else b.mat('dressed').tint(0.5, 0.47, 0.41);
  if (!(p.right && fine)) sideWall(1); if (!(p.left && fine)) sideWall(-1); if (!(p.rear && fine)) b.push().rotY(Math.PI).extrude(rect(-w / 2, 0, w / 2, gh), [], Z - 0.4, Z, { back: false, edges: false }).pop();
  masonry(b, q, { x0: -w / 2 + 0.3, x1: w / 2 - 0.3, y0: 0.5, y1: gh, z: Z, gaps, rough: !ashlar, shade: wallShade, tone: wallTone });
  plinth(b, q, -w / 2, w / 2, Z, 0.5, 0.07, [[doorX - dw / 2 - splay - 0.2, doorX + dw / 2 + splay + 0.2]]); for (const s of [-1, 1]) quoins(b, q, (s * w) / 2, Z, 0.5, gh, s, { w: 0.56 });
  hood(b, doorX, 0, dw + 0.66, dh + 0.42, Z, 1, 0.13);
  const spring = dh - dw * 0.88; door(b, doorX, 0.14, dw, dh, Z - 0.3, (x) => { const R = dw * 1.02, cx = R - dw / 2, k = R * R - (Math.abs(x) + cx) ** 2; return Math.max(0.2, spring + 0.015 + Math.sqrt(Math.max(0, k)) - 0.12); }, paint, q);
  pavement(b, w, Z, q); step(b, doorX, 0.05, Z - 0.02, dw + 0.7, 0.13, 0.42, q);
  if (!grand && fine && q() < 0.5) { iron(b, 0.6); const gx = doorX + (q() < 0.5 ? -1 : 1) * 1.5; if (Math.abs(gx) < w / 2 - 0.4) for (let i = 0; i < 6; i++) b.box(gx - 0.2 + i * 0.08, 0.055, Z + 1.36, 0.022, 0.03, 0.36); }

  if (trade && slots.length) { const a = Math.min(...slots) - ww, c = Math.max(...slots) + ww, one = r() < 0.5; for (const x of one && slots.every((v) => v > doorX || v < doorX) && Math.abs(c - a) < 5 && !(a < doorX && c > doorX) ? [(a + c) / 2] : slots) awning(b, x, 1.05 + wh + 0.66, slots.length > 1 && x === (a + c) / 2 ? c - a : ww + 0.5, Z + 0.03, q); }
  if (r() < 0.55 || pl.tag) for (const s of [-1, 1]) if (r() < 0.75) wallLantern(b, doorX + s * (dw / 2 + 0.52), 2.15, Z + 0.02);
  const vine = r(), vs = r() < 0.5 ? -1 : 1, vh = range(r, 3, gh + 4.5), out0 = stone ? 0.02 : 0.36;
  if (vine < 0.32) ivy(b, vs * (w / 2 - 0.75), Z, vh, 1.7, q, { y: gh, out: out0 });

  // Upper floors project over the street.
  let y = gh, z = Z; const uw = w;
  for (let f = 1; f < floors; f++) {
    const timber = !stone, out = timber ? 0.34 : 0; z += out;
    if (timber) {
      const bt = (): MeshBuilder => wood(b, oak(q, 0.9));
      for (let x = -uw / 2 + 0.3; x < uw / 2; x += 0.55) { if (fine) bt().hewn([x + (q() - 0.5) * 0.05, y - 0.1, z - 0.8], [x + (q() - 0.5) * 0.05, y - 0.1, z + 0.12 + q() * 0.05], 0.14 + q() * 0.03, 0.17, q, { rough: 0.02 }); else b.mat('timber', 0.62).box(x, y - 0.18, z - 0.35, 0.16, 0.2, 1.0); }
      for (const x of [-uw / 2 + 0.2, 0, uw / 2 - 0.2]) { if (fine) { bt().hewn([x, y - 1.0, z - out + 0.03], [x, y - 0.14, z - 0.02], 0.17, 0.19, q, { bow: [0, -0.1, -0.03], rough: 0.02 }); bt().hewn([x, y - 1.25, z - out + 0.04], [x, y - 0.1, z - out + 0.04], 0.2, 0.09, q); } else b.mat('timber', 0.62).beam([x, y - 0.95, z - out - 0.02], [x, y - 0.12, z - 0.02], 0.15, 0.17); }
      b.mat(fine ? 'hewn' : 'timber', 0.4).quad([-uw / 2, y, z - 1], [uw / 2, y, z - 1], [uw / 2, y, z], [-uw / 2, y, z]);
    } else string(b, -uw / 2 - 0.02, uw / 2 + 0.02, y - 0.12, z);
    const n = Math.max(1, Math.floor(uw / 2.35)), cw = 1.12, ch = 1.45, wins: Hole[] = [], aw = cw * 0.85, ah = ch + 0.35;
    for (let i = 0; i < n; i++) wins.push([-uw / 2 + ((i + 0.5) * uw) / n, y + 0.85, cw, ch]);
    const oriel = !stone && f === 1 && uw > 6 && r() < 0.5 ? Math.floor(r() * n) : -1;
    if (stone) {
      const holes = wins.map(([x, yy]) => shift(archPath(aw, ah, 1.02, 5), x, yy - 0.1)); bed(b, 'ashlar', wallShade, rect(-uw / 2, y, uw / 2, y + fh), holes.map((h) => (fine ? grow(h, 0.07) : h)), z - 0.3, z, { edges: false }, wallTone);
      masonry(b, q, { x0: -uw / 2 + 0.28, x1: uw / 2 - 0.28, y0: y + 0.12, y1: y + fh, z, gaps: holes.map((h) => reveal(b, q, h, z, 0.22, { splay: 0.07, band: 0.15 })), course: [0.34, 0.47], long: [0.5, 1.05], shade: wallShade, tone: wallTone }); for (const s of [-1, 1]) quoins(b, q, (s * uw) / 2, z, y + 0.12, y + fh, s, { w: 0.52 });
    } else daub(b, -uw / 2, uw / 2, y, fh, z, wins, pl0, pl.seed + f);
    for (const s of [-1, 1]) { if (fine && (s > 0 ? p.right : p.left)) continue; if (stone) b.mat(fine ? 'dressed' : 'ashlar').tint(fine ? 0.6 : wallShade, fine ? 0.57 : wallShade, fine ? 0.5 : wallShade); else b.mat('plaster').tint(...pl0); b.push().rotY((s * Math.PI) / 2).extrude(rect(s > 0 ? -z : -Z, y, s > 0 ? Z : z, y + fh), [], uw / 2 - 0.3, uw / 2, { back: false, edges: false }).pop(); }
    if (!(fine && p.rear)) b.push().rotY(Math.PI).extrude(rect(-uw / 2, y, uw / 2, y + fh), [], Z - 0.3, Z, { back: false, edges: false }).pop();
    if (timber) framing(b, -uw / 2, uw / 2, y, fh, z, r, wins, q);
    wins.forEach(([x, yy, a, c], i) => {
      if (stone) { tracery(b, x, yy - 0.1, aw, ah, z - 0.22, 2, lit(), false); if (fine) sill(b, x, yy - 0.1, aw + 0.36, z, 0.09); hood(b, x, yy - 0.1, aw + 0.44, ah + 0.25, z, 1, 0.09); } else if (i === oriel) {
        const o = 0.62, l = lit(), W = a / 2 + 0.25, m = (): MeshBuilder => wood(b, oak(q, 0.95));
        m().box(x, yy - 0.42, z + o / 2, W * 2 + 0.06, 0.42, o - 0.04, 0.03, false); if (fine) { const k = 7; for (let j = 0; j < k; j++) { b.uvShift = [q() * 5, q() * 5]; const x0 = x - W + (j * W * 2) / k; m().prism([[x0 + 0.004, yy - 0.42], [x0 + (W * 2) / k - 0.004, yy - 0.42], [x0 + (W * 2) / k - 0.004, yy - 0.05], [x0 + 0.004, yy - 0.05]], z + o - 0.03, z + o + 0.012, 0.01, { sides: true, joint: 0.4 }); } b.uvShift = [0, 0]; }
        m().hewn([x - W - 0.08, yy - 0.46, z + o - 0.02], [x + W + 0.08, yy - 0.46, z + o - 0.02], 0.13, 0.14, q); m().box(x, yy + c, z + o / 2, W * 2 + 0.2, 0.14, o + 0.1, 0.02, false); for (const s of [-1, 1]) m().hewn([x + s * (W - 0.1), yy - 1.15, z + 0.02], [x + s * (W - 0.1), yy - 0.45, z + o - 0.1], 0.13, 0.13, q, fine ? { bow: [0, -0.09, 0] } : {});
        casement(b, x, yy, W * 2 - 0.1, c, z + o, l, false, false, paint, q, 0.06); for (const s of [-1, 1]) { b.push().move(x + s * W, 0, z + o / 2).rotY((s * Math.PI) / 2); casement(b, 0, yy, o - 0.1, c, 0, l, false, false, paint, q, 0.05); b.pop(); }
        const t = yy + c + 0.12, S = (u: number, v: number, h = 0): V3 => [x + (u - 0.5) * 2 * (W + 0.15 - v * (0.15 + W * 0.4)), t + v * 0.73 + h * 0.6, z + (o + 0.15) * (1 - v) + h]; const rows = fine ? 4 : 1; for (let k = 0; k < rows; k++) { const v0 = k / rows, v1 = (k + 1) / rows, h = fine ? 0.025 : 0; b.mat('slate').tint(...roof).quad(S(0, v0, h), S(1, v0, h), S(1, v1), S(0, v1)); if (fine) b.tint(roof[0] * 0.5, roof[1] * 0.5, roof[2] * 0.5).quad(S(0, v0, -0.01), S(1, v0, -0.01), S(1, v0, h), S(0, v0, h)); }
        b.mat('slate').tint(...roof).poly([[x - W - 0.15, t, z], [x - W - 0.15, t, z + o + 0.15], [x - W * 0.6, t + 0.73, z]]).poly([[x + W + 0.15, t, z + o + 0.15], [x + W + 0.15, t, z], [x + W * 0.6, t + 0.73, z]]);
      } else casement(b, x, yy, a, c, z, lit(), r() < 0.65, false, paint, q);
      if (i !== oriel && r() < 0.13) herbs(b, x, yy, a, z, q);
    });
    if (grand && f === 1 && r() < 0.6) {
      const bw = uw * 0.6; b.mat(fine ? 'dressed' : 'ashlar').box(0, y + 0.02, z + 0.45, bw, 0.16, 0.95, 0.04, false); corbels(b, -bw / 2, bw / 2, y + 0.02, z, 0.8, 1.7); iron(b, 0.62).box(0, y + 1.0, z + 0.88, bw, 0.05, 0.06, 0.012).box(0, y + 0.25, z + 0.88, bw, 0.03, 0.03);
      for (let x = -bw / 2, i = 0; x <= bw / 2 + 0.01; x += 0.17, i++) { if (fine && i % 4 === 0) b.lathe(x, z + 0.88, [[0.028, y + 0.18], [0.028, y + 1.05], [0.05, y + 1.1], [0, y + 1.2]], 6); else if (fine) b.tube([[x, y + 0.2, z + 0.88], [x, y + 0.42, z + 0.92], [x, y + 0.66, z + 0.88], [x, y + 1.0, z + 0.88]], [0.012, 0.013, 0.012, 0.011], 4); else b.box(x, y + 0.18, z + 0.88, 0.028, 0.85, 0.028); }
    }
    y += fh;
  }

  // Freestanding buildings are finished on every side.
  for (const [on, a, half, span] of [[p.right, Math.PI / 2, w / 2, d], [p.left, -Math.PI / 2, w / 2, d], [p.rear, Math.PI, Z, w]] as const) {
    if (!on) continue;
    b.push().rotY(a); const n = Math.max(1, Math.floor(span / 2.6)), xs = Array.from({ length: n }, (_, i) => -span / 2 + ((i + 0.5) * span) / n), low = xs.map((x) => (ashlar ? shift(archPath(0.95, 1.6, 1.02, 5), x, 1.1) : ([[x - 0.52, 1.1], [x - 0.52, 2.5], [x + 0.52, 2.5], [x + 0.52, 1.1]] as V2[])));
    // The jetties stand further out than this wall, so the upper walls run past its corner on the street side.
    const ext = (f: number): [number, number] => { const o = stone ? 0 : 0.34 * f; return a > 3 ? [-span / 2, span / 2] : a > 0 ? [-span / 2 - o, span / 2] : [-span / 2, span / 2 + o]; };
    if (fine) { bed(b, base, wallShade, rect(-span / 2, 0, span / 2, gh), low.map((h) => grow(h, 0.07)), half - 0.4, half, { edges: false }, wallTone); masonry(b, q, { x0: -span / 2 + 0.28, x1: span / 2 - 0.28, y0: 0.5, y1: gh, z: half, gaps: low.map((h) => reveal(b, q, h, half, 0.22, { splay: 0.07, band: 0.16 })), rough: !ashlar, shade: wallShade, tone: wallTone }); for (const s of [-1, 1]) quoins(b, q, (s * span) / 2, half, 0.5, gh, s); }
    xs.forEach((x) => { const l = lit(), sh = r() < 0.4, k = fine ? 0 : 0.14; if (ashlar) { tracery(b, x, 1.1, 0.95, 1.6, half - (fine ? 0.22 : -0.02), 2, l, false); hood(b, x, 1.1, 1.4, 1.85, half, 1, 0.1); if (fine) sill(b, x, 1.1, 1.3, half); } else casement(b, x, 1.1, 1.04, 1.4, half + k, l, sh, false, paint, q, 0.13); });
    for (let f = 1; f < floors; f++) {
      const yy = gh + (f - 1) * fh, [e0, e1] = ext(f), wins = xs.map((x): Hole => [x, yy + 0.85, 1.05, 1.4]), sets = xs.map(() => [lit(), r()] as const);
      if (stone) { const holes = xs.map((x) => shift(archPath(0.95, 1.6, 1.02, 5), x, yy + 0.75)); if (fine) { bed(b, 'ashlar', wallShade, rect(e0, yy, e1, yy + fh), holes.map((h) => grow(h, 0.07)), half - 0.3, half, { edges: false }, wallTone); masonry(b, q, { x0: e0 + 0.28, x1: e1 - 0.28, y0: yy + 0.12, y1: yy + fh, z: half, gaps: holes.map((h) => reveal(b, q, h, half, 0.22, { splay: 0.07, band: 0.15 })), course: [0.34, 0.47], long: [0.5, 1.05], shade: wallShade, tone: wallTone }); for (const s of [-1, 1]) quoins(b, q, s > 0 ? e1 : e0, half, yy + 0.12, yy + fh, s); } string(b, e0, e1, yy - 0.12, half); xs.forEach((x, i) => { tracery(b, x, yy + 0.75, 0.95, 1.6, half - (fine ? 0.22 : -0.02), 2, sets[i][0], false); hood(b, x, yy + 0.75, 1.4, 1.85, half, 1, 0.1); if (fine) sill(b, x, yy + 0.75, 1.3, half); }); } else {
        if (fine) daub(b, e0, e1, yy, fh, half, wins, pl0, pl.seed + f * 7 + Math.round(a * 10)); framing(b, e0, e1, yy, fh, half, r, wins, q); wins.forEach(([x, wy, a0, c], i) => casement(b, x, wy, a0, c, half + (fine ? 0 : 0.14), sets[i][0], sets[i][1] < 0.4, false, paint, q));
      }
    }
    plinth(b, q, -span / 2, span / 2, half); b.pop();
  }

  // Roof with a decorated gable to the street.
  const rise = uw * range(r, 0.78, 1.0), gd = Z + z, gz = (z - Z) / 2, gx = uw * 0.13, gy = y + rise * 0.22, gf = gd / 2, gl = lit();
  b.push().move(0, 0, gz);
  const gable: V2[] = [[-uw / 2, y], [uw / 2, y], [0, y + rise]], span = (yy: number): [number, number] => { const h = (uw / 2) * (1 - (yy - y) / rise); return [-h, h]; };
  if (stone) {
    const gwIn = shift(archPath(gx * 1.7, gx * 2.5, 1.02, 6), 0, gy); bed(b, 'ashlar', wallShade, gable, [fine ? grow(gwIn, 0.08) : gwIn], gf - 0.25, gf, { edges: false }, wallTone); masonry(b, q, { x0: 0, x1: 0, y0: y + 0.12, y1: y + rise - 0.5, z: gf, gaps: [reveal(b, q, gwIn, gf, 0.2, { splay: 0.08, band: 0.18, roll: true })], span, shade: wallShade, tone: wallTone }); tracery(b, 0, gy, gx * 1.7, gx * 2.5, gf - 0.2, 3, gl, false); hood(b, 0, gy, gx * 1.7 + 0.52, gx * 2.5 + 0.36, gf, 1, 0.12); if (fine) sill(b, 0, gy, gx * 1.7 + 0.5, gf); string(b, -uw / 2, uw / 2, y - 0.12, gf);
  } else {
    b.mat('plaster').tint(...pl0); b.stain = (_x, yy) => 0.72 + 0.28 * Math.min(1, (y + rise - yy) / rise * 1.4); b.extrude(gable, [rect(-gx, gy, gx, gy + gx * 2.3)], gf - 0.25, gf, { edges: false }); b.stain = null; casement(b, 0, gy, gx * 2, gx * 2.3, gf, gl, false, false, paint, q);
    const g = gf + 0.02, m = (k = 1): MeshBuilder => wood(b, oak(q, k)); m().hewn([0, gy + gx * 2.3 + 0.1, g], [0, y + rise - 0.2, g], 0.17, 0.1, q); for (const s of [-1, 1]) { m().hewn([s * uw * 0.3, y, g], [s * uw * 0.3, y + rise * 0.38, g], 0.15, 0.09, q); m().hewn([s * uw * 0.44, y + 0.1, g - 0.004], [s * uw * 0.2, y + rise * 0.55, g - 0.004], 0.14, 0.08, q, fine ? { bow: [s * 0.12, 0.05, 0] } : {}); } m().hewn([-uw / 2, y + 0.05, g + 0.01], [uw / 2, y + 0.05, g + 0.01], 0.22, 0.13, q); m().hewn([-uw * 0.2, y + rise * 0.6, g + 0.004], [uw * 0.2, y + rise * 0.6, g + 0.004], 0.16, 0.1, q);
  }
  if (stone) b.mat(fine ? 'dressed' : 'ashlar', 0.9); else b.mat('plaster').tint(...pl0); b.push().rotY(Math.PI).extrude(gable, [], gf - 0.25, gf, { back: false, edges: false }).pop();
  if (stone) { const n = 6; for (const s of [-1, 1]) for (let i = 0; i < n; i++) { const x = s * (uw / 2) * (1 - (i + 0.5) / n), h = rise / n + 0.4, sw = uw / 2 / n + 0.16, yy = y + (rise * i) / n; b.uvShift = [q() * 9, q() * 9]; b.mat(fine ? 'dressed' : 'ashlar').tint(...stoneTone(q, 1, 0.6)).box(x, yy, gf - 0.1, sw, h * 0.5 - 0.005, 0.42, 0.025); b.tint(...stoneTone(q, 1, 0.6)).box(x, yy + h * 0.5, gf - 0.1, sw, h * 0.5, 0.41, 0.025); b.mat(fine ? 'dressed' : 'ashlar', 1.06).box(x + s * 0.02, yy + h, gf - 0.1, sw + 0.1, 0.09, 0.54, 0.035, false); } b.uvShift = [0, 0]; pinnacle(b, 0, y + rise, gf - 0.1, 0.36, 1.7); }
  gableRoof(b, uw, gd, y, rise, stone ? 0.08 : 0.42, 'slate', true, roof, pl.seed);
  // Water leaves the valley between two roofs through a spout over the street, or down a lead pipe.
  if (fine) for (const s of [-1, 1]) if (q() < 0.4) { const sx = s * (uw / 2 - 0.05); if (stone) gargoyleSpout(b, sx - s * 0.2, y - 0.42, gf); else { wood(b, oak(q)).hewn([sx, y - 0.26, gf - 0.5], [sx, y - 0.34, gf + 0.95], 0.17, 0.13, q); b.mat('dark').quad([sx - 0.05, y - 0.266, gf + 0.93], [sx + 0.05, y - 0.266, gf + 0.93], [sx + 0.05, y - 0.19, gf - 0.2], [sx - 0.05, y - 0.19, gf - 0.2]); } }
  const cx = (r() < 0.5 ? -1 : 1) * uw * 0.27, ch = y + rise * range(r, 0.95, 1.25), cz = -gd * range(r, 0.05, 0.3); stack(b, cx, cz, y - 0.4, ch, 0.95, 0.75, base, q, r() < 0.6 ? 2 : 1); if (r() < 0.6) b.mark('smoke', cx, ch + 0.9, cz);
  // Dormers.
  if (r() < 0.65) for (const s of [-1, 1]) {
    if (r() < 0.4) continue; const t = 0.3, dx = s * (uw / 2) * (1 - t), dy = y + rise * t; b.push().move(dx, dy, range(r, -0.1, 0.2) * gd).rotY((s * Math.PI) / 2); if (stone) b.mat(fine ? 'dressed' : 'ashlar', 0.8); else b.mat('plaster').tint(...pl0); b.box(0, -0.5, -0.4, 1.3, 1.75, 1.5); casement(b, 0, 0.1, 0.8, 0.95, 0.37, lit(), false, stone, paint, q, 0.01);
    if (!stone && fine) for (const e of [-1, 1]) wood(b, oak(q)).hewn([e * 0.6, -0.4, 0.36], [e * 0.6, 1.25, 0.36], 0.12, 0.08, q); b.push().move(0, 0, -0.55); gableRoof(b, 1.35, 1.8, 1.24, 1.05, 0.14, 'slate', false, roof, pl.seed + 3); wood(b, oak(q)).extrude([[-0.67, 1.24], [0.67, 1.24], [0, 2.25]], [], 0.8, 0.9); b.pop(); b.pop();
  }
  b.pop();
  if (stone && fine && q() < 0.7) downpipe(b, 0.18 - w / 2, y - 0.6, Z + 0.035, q);
  const hang = r(); if (pl.tag || (trade && hang < 0.75)) { const sx = doorX + (doorX > w / 2 - 1.9 ? -1 : 1) * (dw / 2 + 0.95); sign(b, sx, gh - 0.42, Z, pl.tag ? (pl.tag.includes('Lantern') ? 0 : pl.tag.includes('Apoth') ? 1 : 2) : Math.floor(hang * 40) % 5, q, pl.tag ? 1.2 : 0.95); }
  if (pl.tag) for (const s of [-1, 1]) wallLantern(b, doorX + s * (dw / 2 + 0.56), 2.3, Z + 0.02);
  b.grimeBase = null; b.uvShift = [0, 0];
}
/** A plain stone spout for private houses: the beasts belong to the church. */
function gargoyleSpout(b: MeshBuilder, x: number, y: number, z: number): void { b.mat('dressed', 0.85).box(x, y - 0.16, z + 0.12, 0.3, 0.14, 0.34, 0.03, false).box(x, y, z + 0.32, 0.22, 0.16, 0.9, 0.03, false); b.mat('dark').box(x, y + 0.1, z + 0.35, 0.1, 0.065, 0.85); }

export function wallLantern(b: MeshBuilder, x: number, y: number, z: number): void {
  iron(b, 0.7).beam([x, y + 0.47, z - 0.04], [x, y + 0.47, z + 0.34], 0.028); if (b.close) { b.box(x, y + 0.2, z + 0.01, 0.055, 0.36, 0.02, 0.005); b.tube([[x, y + 0.24, z + 0.02], [x, y + 0.27, z + 0.13], [x, y + 0.36, z + 0.2], [x, y + 0.46, z + 0.24]], [0.011, 0.011, 0.01, 0.009], 5); b.lathe(x, z + 0.32, [[0.008, y + 0.4], [0.02, y + 0.43], [0.008, y + 0.47]], 5); } lanternHead(b, x, y - 0.14, z + 0.32, 0.75);
}
/** Glazed iron lantern head, hanging or standing. */
export function lanternHead(b: MeshBuilder, x: number, y: number, z: number, s: number): void {
  iron(b, 0.62).box(x, y, z, 0.3 * s, 0.045 * s, 0.3 * s, 0.012 * s, false).lathe(x, z, [[0.24 * s, y + 0.44 * s], [0.15 * s, y + 0.52 * s], [0.07 * s, y + 0.62 * s], [0.075 * s, y + 0.66 * s], [0.03 * s, y + 0.7 * s], [0.02 * s, y + 0.76 * s]], 4, false, Math.PI / 4);
  for (const a of [-1, 1]) for (const c of [-1, 1]) b.box(x + a * 0.13 * s, y, z + c * 0.13 * s, 0.022 * s, 0.45 * s, 0.022 * s);
  if (b.close) for (let q = 0; q < 4; q++) { b.push().move(x, y, z).rotY((q * Math.PI) / 2).box(0, 0.2 * s, 0.13 * s, 0.26 * s, 0.012 * s, 0.01 * s).box(0, 0.42 * s, 0.13 * s, 0.28 * s, 0.03 * s, 0.03 * s).pop(); }
  // From afar the whole lamp glows. Close up it is a fat tallow candle with a flame.
  if (!b.close) { b.mat('flame').tint(0.55, 0.55, 0.55).lathe(x, z, [[0.1 * s, y + 0.08 * s], [0.115 * s, y + 0.2 * s], [0.09 * s, y + 0.38 * s]], 6); return; }
  b.mat('wax').lathe(x, z, [[0.075 * s, y + 0.045 * s], [0.06 * s, y + 0.06 * s], [0.05 * s, y + 0.15 * s], [0.03 * s, y + 0.16 * s], [0, y + 0.155 * s]], 8);
  b.mat('flame').tint(0.9, 0.9, 0.9).lathe(x, z, [[0.01 * s, y + 0.16 * s], [0.028 * s, y + 0.19 * s], [0.035 * s, y + 0.22 * s], [0.027 * s, y + 0.27 * s], [0.011 * s, y + 0.33 * s], [0, y + 0.375 * s]], 9);
}

export function buildForge(b: MeshBuilder, pl: Placement): void {
  const w = pl.p!.w, d = pl.p!.d, r = makeRng(pl.seed), q = makeRng(pl.seed ^ 77), X = w / 2, fine = b.close;
  b.grimeBase = 0;
  bed(b, 'rubble', 1, rect(-X, 0, X, 5.2), [], -d / 2, -d / 2 + 0.5); masonry(b, q, { x0: -X + 0.5, x1: X - 0.5, y0: 0, y1: 5.2, z: -d / 2 + 0.5, rough: true, shade: 0.8 }); b.push().rotY(Math.PI); masonry(b, q, { x0: -X, x1: X, y0: 0, y1: 5.2, z: d / 2, rough: true }); b.pop();
  for (const s of [-1, 1]) { const x0 = s > 0 ? -d / 2 : -d / 2, x1 = s > 0 ? d / 2 : 0; b.push().rotY((s * Math.PI) / 2); bed(b, 'rubble', 1, rect(x0, 0, x1, 5.2), [], X - 0.5, X); masonry(b, q, { x0, x1, y0: 0, y1: 5.2, z: X, rough: true }); b.push().rotY(Math.PI).move(0, 0, -2 * X + 0.5); masonry(b, q, { x0: -x1, x1: -x0, y0: 0, y1: 5.2, z: X, rough: true, shade: 0.8 }); b.pop(); b.pop(); }
  b.mat('flag', 0.7).quad([-X, 0.05, d / 2], [X, 0.05, d / 2], [X, 0.05, -d / 2], [-X, 0.05, -d / 2]);
  const m = (k = 1): MeshBuilder => wood(b, oak(q, k)); for (let i = 0; i < 4; i++) { const x = -X + 0.3 + ((w - 0.6) * i) / 3, zf = d / 2 - 0.3; m().hewn([x, 0.3, zf], [x, 4.75, zf], 0.32, 0.32, q, { rough: 0.03 }); b.mat(fine ? 'dressed' : 'ashlar').box(x, 0, zf, 0.52, 0.3, 0.52, 0.05); for (const s of [-1, 1]) if ((i > 0 || s > 0) && (i < 3 || s < 0)) m().hewn([x, 3.5, zf], [x + s * 0.95, 4.72, zf], 0.19, 0.17, q, fine ? { bow: [-s * 0.12, 0.1, 0] } : {}); } m().hewn([-X, 4.88, d / 2 - 0.3], [X, 4.88, d / 2 - 0.3], 0.36, 0.4, q, { rough: 0.03 }); m().hewn([-X, 5.02, 0], [X, 5.02, 0], 0.28, 0.3, q, { rough: 0.03 });
  gableRoof(b, w, d, 5.2, 5.2, 0.6, 'slate', true, [1, 1, 1], pl.seed); if (fine) { b.mat('dark').extrude([[-X, 5.2], [X, 5.2], [0, 10.4]], [rect(-0.7, 6.2, 0.7, 8)], d / 2 - 0.25, d / 2 - 0.05); for (let x = -X + 0.1; x < X - 0.1;) { const e = Math.min(X, x + range(q, 0.2, 0.34)), H = (v: number): number => 5.2 + 5.2 * (1 - Math.abs(v) / X), hole = e > -0.7 && x < 0.7; b.uvShift = [q() * 5, q() * 5]; for (const [a, c] of hole ? [[5.2, 6.15], [8.05, 99]] : [[5.2, 99]]) { const t0 = Math.min(c, H(x)), t1 = Math.min(c, H(e)); if (Math.min(t0, t1) > a + 0.05) m(0.95).prism([[x + 0.005, a - q() * 0.06], [e - 0.005, a - q() * 0.06], [e - 0.005, t1], [x + 0.005, t0]], d / 2 - 0.06, d / 2 + q() * 0.015, 0.01, { sides: true, joint: 0.4 }); } x = e; } b.uvShift = [0, 0]; for (const s of [-1, 1]) m().hewn([s * 0.75, 6.1, d / 2 + 0.03], [s * 0.75, 8.1, d / 2 + 0.03], 0.14, 0.1, q); for (const yy of [6.1, 8.1]) m().hewn([-0.95, yy, d / 2 + 0.035], [0.95, yy, d / 2 + 0.035], 0.14, 0.11, q); } else b.mat('timber', 0.75).extrude([[-X, 5.2], [X, 5.2], [0, 10.4]], [rect(-0.7, 6.2, 0.7, 8)], d / 2 - 0.25, d / 2);
  // Hearth and hood.
  const S = fine ? 'dressed' : 'ashlar', hz = -d / 2 + 1.8; if (fine) { b.mat(S, 0.5).box(-1.5, 0, hz, 2.52, 1.1, 1.72); for (let k = 0; k < 3; k++) for (const s of [-1, 1]) { let x = -2.8; while (x < -0.21) { const e = Math.min(-0.2, x + range(q, 0.4, 0.8)); b.mat(S).tint(...stoneTone(q, 0.75)); b.uvShift = [q() * 9, q() * 9]; b.box((x + e) / 2, k * 0.36, hz + s * 0.72, e - x - 0.012, 0.35, 0.36, 0.03); x = e; } } b.uvShift = [0, 0]; b.mat(S, 0.8).box(-1.5, 1.08, hz, 2.75, 0.13, 1.95, 0.04, false); } else b.mat(S, 0.75).box(-1.5, 0, hz, 2.6, 1.15, 1.8);
  b.mat(S, 0.6); b.poly([[-2.9, 2.5, -d / 2 + 2.8], [-0.1, 2.5, -d / 2 + 2.8], [-0.9, 5, -d / 2 + 1.4], [-2.1, 5, -d / 2 + 1.4]]).poly([[-2.9, 2.5, -d / 2 + 0.5], [-2.9, 2.5, -d / 2 + 2.8], [-2.1, 5, -d / 2 + 1.4], [-2.1, 5, -d / 2 + 0.5]]).poly([[-0.1, 2.5, -d / 2 + 2.8], [-0.1, 2.5, -d / 2 + 0.5], [-0.9, 5, -d / 2 + 0.5], [-0.9, 5, -d / 2 + 1.4]]); m().hewn([-3, 2.5, -d / 2 + 2.82], [0, 2.5, -d / 2 + 2.82], 0.24, 0.2, q); stack(b, -1.5, -d / 2 + 0.95, 4.8, 12.3, 1.3, 1.1, 'ashlar', q, 0); b.mark('smoke', -1.5, 12.6, -d / 2 + 0.95);
  b.mat('ember'); for (let i = 0; i < 26; i++) b.box(-1.5 + (r() - 0.5) * 1.8, 1.16, hz + (r() - 0.5) * 1.1, 0.16, 0.1 + r() * 0.1, 0.16, 0.03);
  // Anvil on its stump, racks and quench barrel.
  b.mat('bark', 0.8).lathe(1.4, 0.5, [[0.38, 0], [0.33, 0.12], [0.32, 0.55]], 11); wood(b, [1.3, 1.2, 1.05]).lathe(1.4, 0.5, [[0.32, 0.55], [0, 0.56]], 11, false); iron(b).box(1.4, 0.56, 0.5, 0.3, 0.1, 0.4, 0.04).box(1.4, 0.64, 0.5, 0.17, 0.2, 0.24, 0.03).box(1.4, 0.8, 0.5, 0.26, 0.17, 0.62, 0.02, false); b.tube([[1.4, 0.89, 0.78], [1.4, 0.92, 1.02], [1.4, 0.96, 1.2]], [0.11, 0.07, 0.01], 9);
  barrel(b, 0.4, -1.4, 0, 0.9, q); for (const [yy, t] of [[1.14, 0.35], [2.04, 0.2]] as const) m().hewn([2.2, yy, -d / 2 + 0.7], [5.4, yy, -d / 2 + 0.7], 0.08, t, q); b.mat('steel'); for (let i = 0; i < 7; i++) { const x = 2.5 + i * 0.42; b.box(x, 1.2, -d / 2 + 0.72, 0.055, 1.05, 0.015); b.mat('leather', 0.6).box(x, 2.25, -d / 2 + 0.72, 0.045, 0.22, 0.045); b.mat('steel').box(x, 2.23, -d / 2 + 0.72, 0.24, 0.04, 0.05); }
  wallLantern(b, -X + 0.35, 2.6, d / 2); sign(b, X - 0.5, 4.5, d / 2 - 0.1, 4, q, 1.1); b.grimeBase = null;
}
/** Barrel of separate staves held by riveted hoops. Weathered oak, grey where rain stands and brown where hands have been. */
export function barrel(b: MeshBuilder, x: number, z: number, y: number, h: number, r: Rand = makeRng(Math.round(x * 91 + z * 57 + 9)), o: { lid?: boolean } = {}): void {
  const R = h * 0.36, base = 0.62 + r() * 0.28, warm = r(), belly = (t: number): number => R * (0.8 + 0.2 * Math.sin(Math.min(1, Math.max(0, t)) * Math.PI)); b.push().move(x, y, z).rotY(r() * 6);
  const T = (k: number): Tone => [base * k, base * k * (0.93 + 0.04 * (1 - warm)), base * k * (0.84 + 0.12 * (1 - warm))];
  if (!b.close) { b.mat('timber').tint(...T(1.25)).lathe(0, 0, [[R * 0.82, 0], [R, h * 0.4], [R, h * 0.6], [R * 0.82, h]], 14); b.lathe(0, 0, [[R * 0.78, h - 0.05], [0, h - 0.05]], 14, false); iron(b, 0.7); for (const t of [0.14, 0.32, 0.68, 0.86]) { const g = belly(t) + 0.01; b.lathe(0, 0, [[g, h * t - 0.022], [g, h * t + 0.022]], 14); } b.pop(); return; }
  const n = 15, rows = [0, 0.2, 0.5, 0.8, 1]; let a = 0; const cut: number[] = [0]; for (let i = 0; i < n; i++) { a += 0.75 + r() * 0.5; cut.push(a); }
  for (let i = 0; i < n; i++) {
    const a0 = (cut[i] / a) * 6.2832, a1 = (cut[i + 1] / a) * 6.2832, g = 0.012, k = 0.78 + r() * 0.42, d = (r() - 0.5) * 0.008, top = h - r() * 0.012; b.uvShift = [r() * 5, r() * 5]; b.mat('board').tint(...T(k));
    const pt = (an: number, t: number, e: number): V3 => { const q = belly(t) + d + e; return [Math.sin(an) * q, Math.min(top, h * t), Math.cos(an) * q]; }, m = (a0 + a1) / 2;
    for (let j = 0; j < 4; j++) { const t0 = rows[j], t1 = rows[j + 1], uv = (u: number, t: number): V2 => [u * 0.14, (t * h) / 1.1]; b.quad(pt(a0 + g, t0, 0), pt(m, t0, 0.004), pt(m, t1, 0.004), pt(a0 + g, t1, 0), [uv(0, t0), uv(0.5, t0), uv(0.5, t1), uv(0, t1)]).quad(pt(m, t0, 0.004), pt(a1 - g, t0, 0), pt(a1 - g, t1, 0), pt(m, t1, 0.004), [uv(0.5, t0), uv(1, t0), uv(1, t1), uv(0.5, t1)]); }
    const ri = belly(1) - 0.028, o0: V3 = [Math.sin(a0 + g) * ri, top, Math.cos(a0 + g) * ri], o1: V3 = [Math.sin(a1 - g) * ri, top, Math.cos(a1 - g) * ri]; b.tint(...T(k * 1.25)).quad(pt(a0 + g, 1, 0), pt(a1 - g, 1, 0), o1, o0); b.tint(...T(0.5)).quad(o0, o1, [o1[0], h - 0.07, o1[2]], [o0[0], h - 0.07, o0[2]]);
  }
  b.uvShift = [0, 0]; b.mat('dark').lathe(0, 0, rows.map((t): V2 => [belly(t) - 0.012, h * t * 0.985]), 12);
  if (o.lid ?? true) { b.push().move(0, h - 0.065, 0).rotX(-Math.PI / 2); const m = 5, Q = belly(1) - 0.02; for (let i = 0; i < m; i++) { const x0 = -Q + (2 * Q * i) / m + 0.003, x1 = -Q + (2 * Q * (i + 1)) / m - 0.003, c = (v: number): number => Math.sqrt(Math.max(0.0004, Q * Q - v * v)); b.uvShift = [r() * 5, r() * 5]; b.mat('board').tint(...T(0.85 + r() * 0.35)).prism([[x0, -c(x0)], [x1, -c(x1)], [x1, c(x1)], [x0, c(x0)]], -0.02, r() * 0.004, 0.004, { sides: true, joint: 0.4 }); } b.pop(); b.uvShift = [0, 0]; } else b.mat('dark').lathe(0, 0, [[belly(0.9), h * 0.86], [0, h * 0.86]], 12);
  iron(b, 0.66); for (const t of [0.06, 0.2, 0.36, 0.64, 0.8, 0.93]) { const g0 = belly(t - 0.022) + 0.009, g1 = belly(t + 0.022) + 0.009, y0 = h * t - 0.019 + (r() - 0.5) * 0.01; b.lathe(0, 0, [[g0 - 0.01, y0], [g0, y0], [g1, y0 + 0.038], [g1 - 0.01, y0 + 0.038]], 15, true); const an = r() * 6.28; b.push().rotY(an).box(0, y0 + 0.006, g1 + 0.003, 0.07, 0.026, 0.01, 0.003).pop(); }
  b.pop();
}
