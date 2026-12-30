import type { MeshBuilder, V2 } from '@nocturne/engine/renderer/meshBuilder';
import { makeRng, noise2, range } from '@tln/shared/math';

type Rand = () => number;
/** Wrought iron. The tint pulls the texture's rust back towards brown and black. */
export const iron = (b: MeshBuilder, k = 1): MeshBuilder => b.mat('iron').tint(k * 0.66, k * 0.84, k * 1.02);
export type Tone = [number, number, number];
/** Points of a pointed arch from the left foot over the apex to the right foot. `sharp` above 1 gives a lancet. */
export function archPath(w: number, h: number, sharp = 1, n = 7): V2[] {
  const hw = w / 2, R = w * sharp, cx = R - hw, rise = Math.sqrt(R * R - cx * cx), spring = Math.max(0, h - rise), out: V2[] = [[-hw, 0]];
  const a1 = Math.acos(cx / R);
  for (let i = 0; i <= n; i++) { const a = (i / n) * a1; out.push([cx - R * Math.cos(a), spring + R * Math.sin(a)]); }
  for (let i = n - 1; i >= 0; i--) { const a = (i / n) * a1; out.push([-cx + R * Math.cos(a), spring + R * Math.sin(a)]); }
  out.push([hw, 0]);
  return out;
}
export const shift = (p: V2[], x: number, y: number): V2[] => p.map((q) => [q[0] + x, q[1] + y]);
export const rect = (x0: number, y0: number, x1: number, y1: number): V2[] => [[x0, y0], [x1, y0], [x1, y1], [x0, y1]];
export const circle = (x: number, y: number, r: number, n = 20): V2[] => Array.from({ length: n }, (_, i) => [x + Math.cos((i / n) * 6.2832) * r, y + Math.sin((i / n) * 6.2832) * r]);
/** The same outline pushed outward. Feet of an open path stay on their level. */
export function grow(p: V2[], d: number): V2[] {
  const n = p.length;
  return p.map((q, i) => { const a = p[Math.max(0, i - 1)], b = p[Math.min(n - 1, i + 1)], dx = b[0] - a[0], dy = b[1] - a[1], l = Math.hypot(dx, dy) || 1; return [q[0] - (dy / l) * d, q[1] + (dx / l) * d]; });
}

// --- Masonry ---------------------------------------------------------------------------------------------------------

/** An opening that coursed stone has to stop at: half its width at a height, or a negative number where it is absent. */
export interface Gap { x: number; y0: number; y1: number; half: (y: number) => number }
/** Gap for an arch or any other outline that starts and ends at its feet. `band` is how much surround covers the cut ends of the courses. */
export function gapOf(path: V2[], band = 0.12): Gap {
  let x0 = 1e9, x1 = -1e9, y0 = 1e9, y1 = -1e9; for (const p of path) { x0 = Math.min(x0, p[0]); x1 = Math.max(x1, p[0]); y0 = Math.min(y0, p[1]); y1 = Math.max(y1, p[1]); }
  const cx = (x0 + x1) / 2;
  return { x: cx, y0: y0 - 0.02, y1: y1 + band, half: (y) => { if (y >= y1) return band * 0.8; let h = 0; for (let i = 0; i < path.length - 1; i++) { const a = path[i], b = path[i + 1]; if ((a[1] - y) * (b[1] - y) <= 0 && a[1] !== b[1]) h = Math.max(h, Math.abs(a[0] + ((b[0] - a[0]) * (y - a[1])) / (b[1] - a[1]) - cx)); } return (h || (x1 - x0) / 2) + band; } };
}
const STONES: Tone[] = [[1, 0.98, 0.94], [1.1, 1.04, 0.92], [0.86, 0.89, 0.92], [1.09, 1.0, 0.87], [0.78, 0.77, 0.74], [0.98, 0.94, 0.86]];
/** Colour of one stone: mostly alike, with a few from another bed. */
export function stoneTone(r: Rand, shade = 1, vary = 1): Tone { const t = STONES[Math.floor(r() * r() * STONES.length)], k = shade * (1 + (r() - 0.5) * 0.34 * vary) * (r() < 0.05 ? 0.72 : 1); return [1 + (t[0] - 1) * vary, 1 + (t[1] - 1) * vary, 1 + (t[2] - 1) * vary].map((v) => v * k) as Tone; }

export interface Masonry { x0: number; x1: number; y0: number; y1: number; z: number; gaps?: Gap[]; course?: [number, number]; long?: [number, number]; rough?: boolean; shade?: number; tone?: Tone; joint?: number; proud?: number; /** Limits of the wall at a height, for gables. */ span?: (y: number) => [number, number]; /** Broken top edge: stones that would stand above it are gone. */ top?: (x: number) => number; /** Strength of the colour difference between stones. */ vary?: number; /** Height of the local origin above the street. Courses then grow with height, where small stones would only shimmer and cost triangles. */ lift?: number }
/** Real stones laid in courses over a bed of mortar. Each has its own size, face and colour, and stands a little proud of its joints. */
export function masonry(b: MeshBuilder, r: Rand, o: Masonry): void {
  const [c0, c1] = o.course ?? (o.rough ? [0.15, 0.37] : [0.3, 0.42]), [l0, l1] = o.long ?? (o.rough ? [0.2, 0.74] : [0.45, 0.95]), g = (o.joint ?? (o.rough ? 0.006 : 0.007)), gaps = o.gaps ?? [], proud = o.proud ?? 1;
  if (!b.close) return;
  const lay = (x0: number, x1: number, y0: number, y1: number): void => {
    const w = x1 - x0, h = y1 - y0; if (w < 0.05 || h < 0.05 || (o.top && y1 - h * 0.3 > o.top((x0 + x1) / 2))) return;
    const t = stoneTone(r, o.shade ?? 1, o.vary ?? 1), k = o.tone; b.mat('block').tint(t[0] * (k?.[0] ?? 1), t[1] * (k?.[1] ?? 1), t[2] * (k?.[2] ?? 1)); b.uvShift = [r() * 9, r() * 9];
    const out = o.z + (o.rough ? 0.008 + r() * 0.034 : r() < 0.06 ? 0.001 : 0.008 + r() * 0.013) * proud, m = Math.min(w, h);
    if (o.rough) {
      const j = (): number => r() * m * 0.06, c = (): number => m * (0.07 + r() * 0.17), a = c(), d = c(), e = c(), f = c(), drop = Math.floor(r() * 4);
      const ps: V2[] = [[x0 + g + a, y0 + g + j() * 0.6], [x1 - g - d, y0 + g + j() * 0.6], [x1 - g - j(), y0 + g + d * 0.8], [x1 - g - j(), y1 - g - e], [x1 - g - e, y1 - g - j() * 0.6], [x0 + g + f, y1 - g - j() * 0.6], [x0 + g + j(), y1 - g - f], [x0 + g + j(), y0 + g + a * 0.8]];
      // Two or three corners are knocked off, seldom all four.
      ps.splice([0, 2, 4, 6][drop], 1); if (r() < 0.6) ps.splice([2, 4, 0, 1][drop], 1);
      b.prism(ps, o.z - 0.03, out, Math.min(0.028, m * 0.12), { joint: 0.5, round: 0.34 });
    } else { const j = (): number => (r() - 0.5) * 0.008; b.prism([[x0 + g + j(), y0 + g + j()], [x1 - g + j(), y0 + g + j()], [x1 - g + j(), y1 - g + j()], [x0 + g + j(), y1 - g + j()]], o.z - 0.025, out, 0.02 + r() * 0.012, { joint: 0.45, round: 0.2 }); }
  };
  for (let y = o.y0; y < o.y1 - 0.04;) {
    const big = o.lift === undefined ? 1 : 1 + 0.8 * Math.min(1, Math.max(0, o.lift + y - 4) / 12);
    let h = range(r, c0, c1) * big; if (y + h > o.y1 - c0 * 0.6) h = o.y1 - y;
    const top = y + h, [sx0, sx1] = o.span ? (() => { const a = o.span!(y + 0.02), c = o.span!(top - 0.02); return [Math.max(a[0], c[0]), Math.min(a[1], c[1])]; })() : [o.x0, o.x1];
    // Free stretches between the openings at this height.
    let free: [number, number][] = [[sx0, sx1]];
    for (const q of gaps) { if (top < q.y0 || y > q.y1) continue; const half = q.half(Math.max(q.y0 + 0.03, y)); if (half <= 0) continue; const a = q.x - half, c = q.x + half; free = free.flatMap(([p, s]): [number, number][] => (c <= p || a >= s ? [[p, s]] : [...(a - p > 0.06 ? [[p, a] as [number, number]] : []), ...(s - c > 0.06 ? [[c, s] as [number, number]] : [])])); }
    for (const [p, s] of free) {
      let x = p + 0;
      while (x < s - 0.02) {
        let w = range(r, l0, l1) * big; if (x === p && r() < 0.5) w *= 0.55; if (s - x - w < l0 * 0.6) w = s - x;
        const e = x + w;
        // Rubble is packed: some places take two thin stones instead of one.
        if (o.rough && h > 0.27 && r() < 0.3) { const m = y + h * range(r, 0.38, 0.62); lay(x, e, y, m); lay(x, e, m, top); } else lay(x, e, y, top);
        x = e;
      }
    }
    y = top;
  }
  b.uvShift = [0, 0];
}
/** Bed of mortar behind modelled stones, or the plain textured wall seen from afar. */
export function bed(b: MeshBuilder, far: string, shade: number, outline: V2[], holes: V2[][], z0: number, z1: number, o: { back?: boolean; edges?: boolean } = {}, tone: Tone = [1, 1, 1]): void {
  if (b.close) b.mat('dressed').tint(0.5, 0.47, 0.41); else b.mat(far).tint(shade * tone[0], shade * tone[1], shade * tone[2]);
  b.extrude(outline, holes, z0, b.close ? z1 - 0.012 : z1, o);
}

/** Separate blocks set along a path: jambs, voussoirs and the edges of gables. Alternate stones run further into the wall. */
export function blocks(b: MeshBuilder, r: Rand, path: V2[], band: number, z0: number, z1: number, o: { len?: number; tie?: number; bevel?: number; shade?: number; flat?: boolean } = {}): void {
  if (!b.close) { b.mat('ashlar', o.shade ?? 1).moulding(path, band, z0, z1); return; }
  const cum = [0]; for (let i = 1; i < path.length; i++) cum.push(cum[i - 1] + Math.hypot(path[i][0] - path[i - 1][0], path[i][1] - path[i - 1][1]));
  const L = cum[cum.length - 1], off = grow(path, 1).map((q, i): V2 => [q[0] - path[i][0], q[1] - path[i][1]]), n = Math.max(2, Math.round(L / (o.len ?? 0.32))), at = (s: number): { p: V2; d: V2 } => { let i = 1; while (i < cum.length - 1 && cum[i] < s) i++; const k = (s - cum[i - 1]) / (cum[i] - cum[i - 1] || 1), a = path[i - 1], c = path[i], u = off[i - 1], v = off[i]; return { p: [a[0] + (c[0] - a[0]) * k, a[1] + (c[1] - a[1]) * k], d: [u[0] + (v[0] - u[0]) * k, u[1] + (v[1] - u[1]) * k] }; };
  const cut = [0]; for (let i = 1; i < n; i++) cut.push((L * (i + (r() - 0.5) * 0.35)) / n); cut.push(L);
  for (let i = 0; i < n; i++) {
    const s0 = cut[i] + 0.004, s1 = cut[i + 1] - 0.004, w = band * (i % 2 ? 1 + (o.tie ?? 0) : 1) * (0.96 + r() * 0.08), S = [s0, ...cum.filter((c) => c > s0 + 0.03 && c < s1 - 0.03), s1].map(at), t = stoneTone(r, o.shade ?? 1.05, 0.7);
    b.mat('block').tint(...t); b.uvShift = [r() * 9, r() * 9];
    b.prism([...S.map((q): V2 => q.p).reverse(), ...S.map((q): V2 => [q.p[0] + q.d[0] * w, q.p[1] + q.d[1] * w])].reverse(), z0, z1 + (r() - 0.5) * 0.012, o.bevel ?? 0.018, { sides: !o.flat, joint: 0.45, round: 0.12 });
  }
  b.uvShift = [0, 0];
}
/** Underside of an arch: one dressed stone after another through the thickness of the wall, with dark joints between. The path must run as `archPath` does. */
export function soffit(b: MeshBuilder, r: Rand, path: V2[], z0: number, z1: number, len = 0.42, shade = 1): void {
  if (!b.close) return;
  const q = grow(path, -0.006), top = grow(path, -0.018); b.mat('block', 0.32).loft(q, z1, q, z0, 1, 1);
  const cum = [0]; for (let i = 1; i < top.length; i++) cum.push(cum[i - 1] + Math.hypot(top[i][0] - top[i - 1][0], top[i][1] - top[i - 1][1]));
  const L = cum[cum.length - 1], n = Math.max(2, Math.round(L / len)), at = (s: number): V2 => { let i = 1; while (i < cum.length - 1 && cum[i] < s) i++; const k = (s - cum[i - 1]) / (cum[i] - cum[i - 1] || 1), a = top[i - 1], c = top[i]; return [a[0] + (c[0] - a[0]) * k, a[1] + (c[1] - a[1]) * k]; };
  for (let i = 0; i < n; i++) { const s0 = (L * i) / n + 0.005, s1 = (L * (i + 1)) / n - 0.005, run = [s0, ...cum.filter((c) => c > s0 + 0.03 && c < s1 - 0.03), s1].map(at), m = z0 + (z1 - z0) * range(r, 0.35, 0.65); for (const [a, c] of [[z0, m - 0.005], [m + 0.005, z1]]) { b.uvShift = [r() * 9, r() * 9]; b.mat('block').tint(...stoneTone(r, shade, 0.65)).loft(run, c, run, a, 1, 1); } }
  b.uvShift = [0, 0];
}
/** Long-and-short work at a corner. Local X runs along the wall and the corner stands at (x, z). `s` is the side the wall ends on. */
export function quoins(b: MeshBuilder, r: Rand, x: number, z: number, y0: number, y1: number, s: number, o: { h?: number; w?: number; d?: number; shade?: number } = {}): void {
  const H = o.h ?? 0.42, W = o.w ?? 0.58, D = o.d ?? 0.34, n = Math.max(1, Math.round((y1 - y0) / H)), h = (y1 - y0) / n;
  for (let i = 0; i < n; i++) { const w = (i % 2 ? W * 0.62 : W) * (0.94 + r() * 0.12), d = (i % 2 ? D * 1.35 : D), p = 0.012 + r() * 0.022, q = stoneTone(r, o.shade ?? 1.08, 0.7); b.mat(b.close ? 'block' : 'ashlar').tint(...q); b.uvShift = [r() * 9, r() * 9]; const a = x + s * p, c = x - s * (w - p), ya = y0 + i * h + 0.004, yb = ya + h - 0.008; if (b.close) b.prism([[Math.min(a, c), ya], [Math.max(a, c), ya], [Math.max(a, c), yb], [Math.min(a, c), yb]], z + p - d, z + p, 0.022, { sides: true, joint: 0.9, round: 0.12 }); else b.box((a + c) / 2, ya, z + p - d / 2, w, h - 0.008, d); }
  b.uvShift = [0, 0];
}
const STRING: V2[] = [[0, 0], [0.03, 0.07], [0.07, 0.115], [0.125, 0.13], [0.15, 0.12], [0.24, 0]];
/** Moulded string course along local X: a throated underside and a weathered top that sheds water. */
export function string(b: MeshBuilder, x0: number, x1: number, y: number, z: number, k = 1): void {
  b.mat(b.close ? 'block' : 'ashlar', 1.06);
  if (!b.close) { b.quad([x0, y, z + 0.1 * k], [x1, y, z + 0.1 * k], [x1, y + 0.18 * k, z + 0.1 * k], [x0, y + 0.18 * k, z + 0.1 * k]).quad([x0, y + 0.18 * k, z + 0.1 * k], [x1, y + 0.18 * k, z + 0.1 * k], [x1, y + 0.24 * k, z], [x0, y + 0.24 * k, z]); return; }
  b.sweep([[x0, y], [x1, y]], STRING.map(([d, q]) => [d * k, z + q * k]));
}
/** Projecting foot of a wall with a sloped top. */
export function plinth(b: MeshBuilder, r: Rand, x0: number, x1: number, z: number, h = 0.5, out = 0.07, gaps: [number, number][] = []): void {
  let a = x0; const runs: [number, number][] = []; for (const g of [...gaps].sort((p, q) => p[0] - q[0])) { if (g[0] > a) runs.push([a, g[0]]); a = Math.max(a, g[1]); } if (a < x1) runs.push([a, x1]);
  for (const [p, q] of runs) {
    if (!b.close) { b.mat('ashlar', 0.9).box((p + q) / 2, 0, z + out / 2, q - p, h, out); continue; }
    const n = Math.max(1, Math.round((q - p) / 0.85)); let x = p;
    for (let i = 0; i < n; i++) { const e = i === n - 1 ? q : p + ((q - p) * (i + 1 + (r() - 0.5) * 0.3)) / n, t = stoneTone(r, 0.92, 0.8), o = out + (r() - 0.5) * 0.012, H = h + (r() - 0.5) * 0.02, x0_ = x + 0.004, x1_ = e - 0.004; b.uvShift = [r() * 9, r() * 9]; b.mat('block').tint(...t); b.prism([[x0_, 0], [x1_, 0], [x1_, H], [x0_, H]], z - 0.02, z + o, 0.016, { sides: true, joint: 0.5 }); b.quad([x0_, H - 0.004, z + o - 0.016], [x1_, H - 0.004, z + o - 0.016], [x1_, H + out * 1.1, z], [x0_, H + out * 1.1, z]); x = e; }
  }
  b.uvShift = [0, 0];
}

// --- Openings --------------------------------------------------------------------------------------------------------

/** Traceried window filling an arch-shaped opening at (x, y) in a wall whose glass sits at depth z. */
export function tracery(b: MeshBuilder, x: number, y: number, w: number, h: number, z: number, lights: number, lit: number, stained = true): void {
  const small = w < 1.6, arch = shift(archPath(w, h, 1.05, small ? 6 : 8), x, y), stone = b.close ? 'block' : 'ashlar', fx = Math.min(1, w / 1.6);
  // The inner face of a window that is already glazed passes a negative light.
  if (lit >= 0) b.mat(stained ? 'stained' : 'pane').tint(lit, lit, lit).extrude(arch, [], z - 0.04, z, { back: true, edges: false });
  b.mat(stone, 1.05);
  b.moulding(arch, -0.1 * fx, z, z + 0.14, false, !b.close);
  const lw = w / lights, sub = h - w * 0.72, m = 0.1 * fx;
  for (let i = 1; i < lights; i++) { const mx = x - w / 2 + i * lw; if (b.close) b.sweep([[mx, y], [mx, y + sub]], [[-m / 2, z], [-m * 0.42, z + 0.05], [-m * 0.14, z + 0.13], [m * 0.14, z + 0.13], [m * 0.42, z + 0.05], [m / 2, z]]); else b.box(mx, y, z + 0.06, m, sub, 0.12); }
  for (let i = 0; i < lights; i++) b.moulding(shift(archPath(lw, sub + lw * 0.55, 1, 4), x - w / 2 + (i + 0.5) * lw, y), -0.06 * fx, z, z + 0.12, false, !small);
  if (lights > 1) { const cy = y + h - w * 0.52, R = w * 0.2; b.moulding(circle(x, cy, R, 16), -0.07 * fx, z, z + 0.12, true, !small); if (b.close && w > 1.4) for (let k = 0; k < 4; k++) { const a = k * 1.5708 + 0.785; b.moulding(circle(x + Math.cos(a) * R * 0.45, cy + Math.sin(a) * R * 0.45, R * 0.42, 8), -0.05 * fx, z, z + 0.08, true); } }
  iron(b, 0.7); for (let k = 1; k * 0.95 < sub; k++) b.box(x, y + k * 0.95, z + 0.02, w, 0.035, 0.035);
}

/** Height of a broken outline above a point along the wall. */
export function skyline(outline: readonly V2[]): (x: number) => number { return (x) => { let h = 0; for (let i = 0; i < outline.length; i++) { const a = outline[i], c = outline[(i + 1) % outline.length]; if (a[0] !== c[0] && (a[0] - x) * (c[0] - x) <= 0) h = Math.max(h, a[1] + ((c[1] - a[1]) * (x - a[0])) / (c[0] - a[0])); } return h; }; }
/** Moulded hood over an opening: a bold outer drip, and `rings` of rolls and hollows stepping in to the edge. */
export function hood(b: MeshBuilder, x: number, y: number, w: number, h: number, z: number, rings: number, step = 0.18): void {
  b.mat(b.close ? 'block' : 'ashlar', 1.02);
  for (let i = 0; i < rings; i++) b.moulding(shift(archPath(w + i * step * 2, h + i * step * 1.2, 1.05, w < 1.5 ? 6 : 8), x, y), step * (i === rings - 1 ? 0.62 : 0.94), z - 0.02, z + 0.07 + (i === rings - 1 ? 0.06 : (rings - 1 - i) * 0.015));
}
/** Splayed stone reveal: the opening is wider at the face than at the glass. Returns the gap for the courses around it. */
export function reveal(b: MeshBuilder, r: Rand, inner: V2[], z: number, depth: number, o: { splay?: number; band?: number; proud?: number; roll?: boolean; tie?: number; len?: number } = {}): Gap {
  const outer = grow(inner, o.splay ?? 0.09), band = o.band ?? 0.17;
  if (b.close) {
    b.mat('block', 0.98).loft(outer, z + 0.004, inner, z - depth, 0.95, 0.42);
    blocks(b, r, outer, band, z - 0.03, z + (o.proud ?? 0.028), { tie: o.tie ?? 0.45, len: o.len, flat: (o.proud ?? 0) < 0.04 });
    if (o.roll) { b.mat('block', 1.08); b.tube(grow(inner, (o.splay ?? 0.09) * 0.55).map((p) => [p[0], p[1], z - depth * 0.4] as const), inner.map(() => 0.032), 6); }
  }
  return gapOf(outer, band * 0.7);
}
/** Sill with a weathered top and a drip, reaching past the jambs. */
export function sill(b: MeshBuilder, x: number, y: number, w: number, z: number, out = 0.1, h = 0.13): void {
  b.mat(b.close ? 'dressed' : 'ashlar', 1.08);
  if (!b.close) { b.box(x, y - h, z + out / 2 - 0.05, w, h, out + 0.1); return; }
  const X = w / 2, p: V2[] = [[z - 0.02, y - h], [z + out - 0.03, y - h], [z + out, y - h + 0.03], [z + out - 0.006, y - 0.035], [z - 0.3, y + 0.03]];
  for (let i = 0; i < p.length - 1; i++) b.quad([x - X, p[i][1], p[i][0]], [x + X, p[i][1], p[i][0]], [x + X, p[i + 1][1], p[i + 1][0]], [x - X, p[i + 1][1], p[i + 1][0]]);
  for (const s of [-1, 1]) { const e = p.map((q) => [x + s * X, q[1], q[0]] as const); b.poly(s > 0 ? [e[0], ...e.slice(1).reverse()].reverse() : [e[0], ...e.slice(1)].reverse()); }
}

// --- Ornament --------------------------------------------------------------------------------------------------------

/** Crocketed pinnacle: the vertical signature of the region. */
export function pinnacle(b: MeshBuilder, x: number, y: number, z: number, s: number, h: number): void {
  const m = b.close ? 'dressed' : 'ashlar', big = b.close && s > 0.5;
  b.mat(m, 0.95).box(x, y, z, s, h * 0.35, s, s * 0.08);
  if (big) for (let q = 0; q < 4; q++) { b.push().move(x, y, z).rotY((q * Math.PI) / 2); b.moulding(shift(archPath(s * 0.6, h * 0.27, 1, 3), 0, h * 0.03), -s * 0.07, s / 2 - 0.01, s / 2 + 0.05); b.moulding([[-s * 0.5, h * 0.33], [0, h * 0.35 + s * 0.62], [s * 0.5, h * 0.33]], s * 0.1, s * 0.4, s * 0.66); b.pop(); }
  b.box(x, y + h * 0.35, z, s * 1.25, s * 0.18, s * 1.25, 0.03);
  const y0 = y + h * 0.35 + s * 0.18, H = h * 0.65;
  b.lathe(x, z, [[s * 0.62, y0], [s * 0.05, y0 + H]], 4, false, Math.PI / 4);
  for (let k = 1; k < 6; k++) {
    const t = k / 6, e = s * 0.62 * (1 - t) + s * 0.05 * t, c = s * 0.2 * (1 - t * 0.55);
    // Crockets sit on the arrises, each a leaf that curls up and away.
    if (b.close) b.mat('block', 0.95); for (let q = 0; q < 4; q++) { const a = Math.PI / 4 + (q * Math.PI) / 2, sx = Math.sin(a), cz = Math.cos(a); if (b.close) b.tube([[x + sx * (e - c * 0.3), y0 + H * t - c * 0.5, z + cz * (e - c * 0.3)], [x + sx * (e + c * 0.55), y0 + H * t, z + cz * (e + c * 0.55)], [x + sx * (e + c * 0.75), y0 + H * t + c * 0.6, z + cz * (e + c * 0.75)], [x + sx * (e + c * 0.3), y0 + H * t + c * 0.75, z + cz * (e + c * 0.3)]], [c * 0.3, c * 0.42, c * 0.3, c * 0.1], 4); else b.box(x + sx * e, y0 + H * t, z + cz * e, c, c * 1.1, c); }
  }
  b.lathe(x, z, [[0.02, y0 + H * 0.95], [s * 0.17, y0 + H + s * 0.08], [s * 0.05, y0 + H + s * 0.2], [s * 0.1, y0 + H + s * 0.3], [0, y0 + H + s * 0.5]], 6);
}

/** Stepped buttress with weathered set-offs. Local +X points away from the wall. */
export function buttress(b: MeshBuilder, h: number, proj: number, w: number, seed = 1): void {
  const steps = 3, r = makeRng(seed + Math.round(h * 97)), m = b.close ? 'dressed' : 'ashlar';
  for (let i = 0; i < steps; i++) {
    const p = proj * (1 - i * 0.27), y0 = (h * i) / steps, hh = h / steps, q = proj * (1 - (i + 1) * 0.27);
    if (b.close) {
      // Coursed blocks, alternately one stone and two, so that every arris is a real edge.
      const n = Math.max(2, Math.round(hh / 0.46)), ch = hh / n;
      for (let k = 0; k < n; k++) { const e = (r() - 0.5) * 0.016, f = (r() - 0.5) * 0.016; b.uvShift = [r() * 9, r() * 9]; b.mat(m).tint(...stoneTone(r, 0.98)); const y = y0 + k * ch + 0.004; if (k % 2 && p > 0.9) { const c = p * range(r, 0.42, 0.6); b.box(c / 2, y, f, c - 0.008, ch - 0.008, w + e, 0.022); b.mat(m).tint(...stoneTone(r, 0.98)); b.box((c + p) / 2 + 0.005, y, e, p - c, ch - 0.008, w + f, 0.022); } else b.box(p / 2 + e / 2, y, f, p + e, ch - 0.008, w + e, 0.022); }
      b.uvShift = [0, 0];
      if (!i) { b.mat(m, 0.95).box(p / 2 + 0.05, 0, 0, p + 0.1, 0.62, w + 0.2, 0.05); b.box(p / 2 + 0.03, 0.62, 0, p + 0.06, 0.12, w + 0.12, 0.06); }
    } else b.mat(m).box(p / 2, y0, 0, p, hh, w, 0.04);
    if (i < steps - 1) {
      b.mat(m, 1.05).poly([[p + 0.07, y0 + hh - 0.02, w / 2 + 0.05], [p + 0.07, y0 + hh - 0.02, -w / 2 - 0.05], [q, y0 + hh + 0.55, -w / 2 - 0.05], [q, y0 + hh + 0.55, w / 2 + 0.05]]).poly([[q, y0 + hh, w / 2 + 0.05], [p + 0.07, y0 + hh - 0.02, w / 2 + 0.05], [q, y0 + hh + 0.55, w / 2 + 0.05]]).poly([[p + 0.07, y0 + hh - 0.02, -w / 2 - 0.05], [q, y0 + hh, -w / 2 - 0.05], [q, y0 + hh + 0.55, -w / 2 - 0.05]]);
      b.box((p + q) / 2, y0 + hh - 0.14, 0, p - q + 0.16, 0.13, w + 0.12, 0.05, false);
    }
  }
}

/** Pierced parapet along local X. */
export function parapet(b: MeshBuilder, x0: number, x1: number, y: number, z: number, h = 0.9): void {
  const n = Math.max(1, Math.round((x1 - x0) / 0.95)), s = (x1 - x0) / n;
  b.mat(b.close ? 'block' : 'ashlar').box((x0 + x1) / 2, y, z, x1 - x0, 0.16, 0.34, 0.04).box((x0 + x1) / 2, y + h - 0.16, z, x1 - x0, 0.16, 0.36, 0.05);
  for (let i = 0; i < n; i++) { const x = x0 + (i + 0.5) * s; b.moulding(shift(archPath(s * 0.8, h - 0.34, 1, 3), x, y + 0.16), -0.09, z - 0.08, z + 0.08); b.box(x - s / 2, y + 0.16, z, 0.13, h - 0.32, 0.2, 0.02); }
}
/** Row of small carved corbels under a string or parapet. */
export function corbels(b: MeshBuilder, x0: number, x1: number, y: number, z: number, step = 0.75, k = 1): void {
  if (!b.close) return;
  const n = Math.max(1, Math.round((x1 - x0) / step)); b.mat('block', 0.95);
  for (let i = 0; i < n; i++) { const x = x0 + ((i + 0.5) * (x1 - x0)) / n, w = 0.13 * k, p: V2[] = [[z, y - 0.36 * k], [z + 0.07 * k, y - 0.3 * k], [z + 0.12 * k, y - 0.17 * k], [z + 0.26 * k, y - 0.1 * k], [z + 0.27 * k, y]]; for (let j = 0; j < p.length - 1; j++) b.quad([x - w, p[j][1], p[j][0]], [x + w, p[j][1], p[j][0]], [x + w, p[j + 1][1], p[j + 1][0]], [x - w, p[j + 1][1], p[j + 1][0]]); b.poly([...p.map((q) => [x + w, q[1], q[0]] as const), [x + w, y, z] as const].reverse()).poly([...p.map((q) => [x - w, q[1], q[0]] as const), [x - w, y, z] as const]); }
}
/** Water spout in the form of a crouching beast. Local +Z points away from the wall. */
export function gargoyle(b: MeshBuilder, x: number, y: number, z: number, s = 1): void {
  if (!b.close) { b.mat('ashlar', 0.8).box(x, y, z + 0.5 * s, 0.24 * s, 0.28 * s, s); return; }
  b.push().move(x, y, z).scale(s); b.mat('dressed', 0.82);
  b.tube([[0, 0.02, -0.15], [0, 0.06, 0.2], [0, 0.12, 0.55], [0, 0.24, 0.86], [0, 0.25, 1.08], [0, 0.17, 1.26]], [0.19, 0.2, 0.17, 0.13, 0.15, 0.07], 7, { cap: true });
  b.tube([[0, 0.12, 0.98], [0, 0.07, 1.12], [0, 0.03, 1.2]], [0.07, 0.055, 0.03], 5, { cap: true });
  for (const q of [-1, 1]) { b.tube([[q * 0.08, 0.32, 1.0], [q * 0.13, 0.46, 0.92], [q * 0.12, 0.54, 0.82]], [0.045, 0.03, 0.006], 4); b.tube([[q * 0.15, 0.1, 0.22], [q * 0.25, 0.02, 0.42], [q * 0.17, -0.1, 0.5], [q * 0.17, -0.14, 0.62]], [0.09, 0.075, 0.05, 0.04], 5, { cap: true }); b.poly([[q * 0.1, 0.22, 0.1], [q * 0.32, 0.52, -0.05], [q * 0.12, 0.2, 0.55]].slice(0, 3) as [number, number, number][]).poly([[q * 0.12, 0.2, 0.55], [q * 0.32, 0.52, -0.05], [q * 0.1, 0.22, 0.1]]); }
  b.pop();
}

// --- Roofs -----------------------------------------------------------------------------------------------------------

/** How far an old roof has settled at a point along its ridge, and how it waves. `t` runs 0..1 along the ridge, `u` 0..1 from eaves to ridge. */
const settle = (seed: number, len: number, t: number, u: number): number => -Math.sin(t * Math.PI) * Math.min(0.3, len * 0.02) * (0.25 + u * 0.75) - (noise2(t * len * 0.33 + (seed % 89), u * 2.2, seed % 1013) - 0.5) * 0.13 * Math.sin(Math.min(1, t * 6, (1 - t) * 6) * 1.5708);

/** Gable roof along local Z with stepped slate courses, sagging ridge, ridge tiles, bargeboards and eaves. */
export function gableRoof(b: MeshBuilder, w: number, d: number, y: number, rise: number, over = 0.4, mat = 'slate', crest = true, tint: readonly [number, number, number] = [1, 1, 1], seed = 5): void {
  const X = w / 2 + over, Z = d / 2 + over, drop = (rise / (w / 2)) * over, len = Math.hypot(X, rise + drop), T = 2.8, r = makeRng(seed), nx = (rise + drop) / len, ny = X / len;
  const segs = b.fine ? Math.max(2, Math.round((2 * Z) / (b.close ? 1.1 : 2.4))) : 2, rows = b.fine ? Math.max(2, Math.round(len / (b.close ? 0.4 : 0.8))) : 1, lip = b.fine ? 0.034 : 0;
  /** A point on the slope of side `s`: `u` up the slope, `t` along the ridge, `h` above the surface. */
  const P = (s: number, u: number, t: number, h: number): [number, number, number] => [s * (X * (1 - u) + nx * h), y - drop + (rise + drop) * u + ny * h + settle(seed, 2 * Z, t, u), -Z + 2 * Z * t];
  for (const s of [-1, 1]) for (let k = 0; k < rows; k++) for (let i = 0; i < segs; i++) {
    const u0 = k / rows, u1 = (k + 1) / rows, t0 = i / segs, t1 = (i + 1) / segs, slip = !k && b.fine ? (r() - 0.4) * 0.05 : 0, shade = 0.9 + r() * 0.2, h = lip * (0.7 + r() * 0.6);
    b.mat(mat).tint(tint[0] * shade, tint[1] * shade, tint[2] * shade);
    const a = P(s, u0 - slip / len, t0, h), c = P(s, u0 - slip / len, t1, h), e = P(s, u1, t1, 0), g = P(s, u1, t0, 0), uv = (t: number, u: number): V2 => [((t - 0.5) * 2 * Z * -s) / T, (u * len) / T];
    if (s > 0) b.quad(c, a, g, e, [uv(t1, u0), uv(t0, u0), uv(t0, u1), uv(t1, u1)]); else b.quad(a, c, e, g, [uv(t0, u0), uv(t1, u0), uv(t1, u1), uv(t0, u1)]);
    if (b.fine) { const q = P(s, u0 - slip / len, t0, k ? -0.004 : -0.05), v = P(s, u0 - slip / len, t1, k ? -0.004 : -0.05); b.tint(tint[0] * 0.5, tint[1] * 0.5, tint[2] * 0.5); if (s > 0) b.quad(v, q, a, c); else b.quad(q, v, c, a); }
  }
  if (b.close) {
    // Slates that have slipped, tilted or gone. The gap shows dark boarding.
    const n = Math.round((len * Z) / 7); for (let i = 0; i < n; i++) { const s = r() < 0.5 ? -1 : 1, u = range(r, 0.04, 0.9), t = range(r, 0.05, 0.95), sw = 0.11 + r() * 0.05, sh = 0.17, gone = r() < 0.4; if (gone) b.mat('hewn', 0.12); else { const q = range(r, 0.75, 1.35); b.mat(mat).tint(tint[0] * q, tint[1] * q, tint[2] * q); } b.push(); const c = P(s, u, t, lip * 1.1 + 0.006); b.move(...c).rotY(s > 0 ? Math.PI / 2 : -Math.PI / 2).rotX(-Math.atan2(X, rise + drop)).rotZ(gone ? 0 : (r() - 0.5) * 0.7); b.uvShift = [r(), 0.02]; b.prism([[-sw, -sh], [sw * (gone ? 1 : 0.4 + r() * 0.6), -sh * (0.8 + r() * 0.3)], [sw, sh], [-sw, sh]], -0.02, gone ? 0.001 : 0.016, 0.004, { sides: !gone }); b.uvShift = [0, 0]; b.pop(); }
  }
  // Underside of the eaves, then the timbers that carry the edge.
  b.mat(b.close ? 'hewn' : 'timber', 0.4); for (const s of [-1, 1]) { const a = P(s, 0, 0, -0.06), c = P(s, 0, 1, -0.06), e = P(s, 1, 1, -0.06), g = P(s, 1, 0, -0.06); if (s > 0) b.quad(a, c, e, g); else b.quad(c, a, g, e); }
  if (over > 0.1) for (const s of [-1, 1]) for (const t of [0, 1]) { b.mat(b.close ? 'hewn' : 'timber', 0.72); const a = P(s, 0, t, -0.13), c = P(s, 1, t, -0.13); a[2] += t ? 0.02 : -0.02; c[2] = a[2]; b.hewn(a, c, Math.min(0.22, 0.07 + w * 0.045), Math.min(0.07, 0.04 + w * 0.01), r, { rough: 0.016 }); }
  if (b.close) for (const s of [-1, 1]) { const n = Math.max(2, Math.round((2 * Z) / 0.8)); for (let i = 0; i < n; i++) { const t = (i + 0.5) / n; b.mat('hewn', 0.62).beam(P(s, 0.005, t, -0.11), P(s, Math.min(0.9, (over + 0.25) / X), t, -0.11), 0.1, 0.11); } }
  if (crest) { const n = Math.max(1, Math.round((2 * Z) / 0.45)); for (let i = 0; i < (b.close ? n : 1); i++) { const t0 = b.close ? i / n : 0, t1 = b.close ? (i + 1.12) / n : 1, q = 0.66 + r() * 0.3, h = b.close ? (r() - 0.5) * 0.02 : 0, a = P(1, 1, t0, 0), c = P(1, 1, Math.min(1, t1), 0); if (b.close && r() < 0.04) continue; b.mat('slate').tint(tint[0] * q, tint[1] * q, tint[2] * q); if (b.close) b.tube([[0, a[1] - 0.05 + h, a[2]], [0, c[1] - 0.035 + h, c[2]]], [0.135, 0.15], 6, { cap: true }); else b.box(0, a[1] - 0.1, 0, 0.26, 0.2, 2 * Z); } }
}

/** Hooded, weeping figure on a plinth. */
export function mourner(b: MeshBuilder, x: number, y: number, z: number, s: number, yaw: number): void {
  b.push().move(x, y, z).rotY(yaw).scale(s);
  b.mat(b.close ? 'dressed' : 'ashlar', 0.9);
  b.lathe(0, 0, [[0.46, 0], [0.42, 0.25], [0.36, 0.7], [0.3, 1.05], [0.31, 1.3], [0.27, 1.47], [0.13, 1.56]], 11);
  for (let i = 0; i < 9; i++) { const a = -1.9 + i * 0.475 + 1.57; b.tube([[Math.cos(a) * 0.3, 1.2, Math.sin(a) * 0.26], [Math.cos(a) * 0.38, 0.6, Math.sin(a) * 0.36], [Math.cos(a) * 0.47, 0.02, Math.sin(a) * 0.45]], [0.03, 0.05, 0.07], 5); }
  b.tube([[0, 1.45, -0.05], [0, 1.62, -0.02], [0, 1.78, 0.04], [0, 1.86, 0.13], [0, 1.8, 0.24]], [0.15, 0.19, 0.2, 0.15, 0.05], 9, { cap: true });
  for (const q of [-1, 1]) b.tube([[q * 0.27, 1.38, 0], [q * 0.32, 1.12, 0.14], [q * 0.12, 1.12, 0.34], [q * 0.03, 1.3, 0.36]], [0.1, 0.1, 0.08, 0.05], 7, { cap: true });
  b.pop();
}
