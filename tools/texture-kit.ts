/**
 * Building blocks for baked surfaces. Everything works on whole tileable fields, and heights are in millimetres,
 * so that relief, wear and dirt can depend on each other the way they do in the world.
 */
import { clamp, hash2, lerp, makeRng, smoothstep, type Rng } from '@tln/shared/math';

export type Field = Float32Array;
export type RGB = [number, number, number];
export const hex = (h: number): RGB => [(h >> 16) & 255, (h >> 8) & 255, h & 255];

/** Width of the surface being painted, in texels, and the size of one texel in millimetres. */
export let N = 1024;
export let MM = 1;
export function canvas(texels: number, metres: number): void { N = texels; MM = (metres * 1000) / texels; }
export const field = (): Field => new Float32Array(N * N);
const w = (i: number): number => i & (N - 1);
/** Wrapped read. Shifting a noise field by a random offset gives every stone its own grain for the cost of one lookup. */
export const at = (f: Field, x: number, y: number): number => f[w(y | 0) * N + w(x | 0)];
/** Reads a field turned to its own angle about a stone's centre, so that no grain runs on from one stone to the next. */
export function turned(f: Field, x: number, y: number, id: number, k: number, span = 6.28318): number {
  const a = (hash2(id, k, 992) - 0.5) * span, c = Math.cos(a), s = Math.sin(a);
  return sample(f, x * c - y * s + hash2(id, k, 993) * N, x * s + y * c + hash2(id, k, 994) * N);
}
export function sample(f: Field, x: number, y: number): number {
  const xi = Math.floor(x), yi = Math.floor(y), u = x - xi, v = y - yi, a = w(yi) * N, b = w(yi + 1) * N, c = w(xi), d = w(xi + 1);
  return lerp(lerp(f[a + c], f[a + d], u), lerp(f[b + c], f[b + d], u), v);
}

/** Scales a field to mean 0 and deviation 1, so that thresholds mean the same coverage everywhere. */
export function normalise(f: Field): Field {
  let m = 0, s = 0; for (const v of f) m += v; m /= f.length;
  for (const v of f) s += (v - m) ** 2; s = Math.sqrt(s / f.length) || 1;
  for (let i = 0; i < f.length; i++) f[i] = (f[i] - m) / s;
  return f;
}
export interface NoiseOpt { gain?: number; ridge?: boolean; billow?: boolean; wx?: Field; wy?: Field; amp?: number; raw?: boolean }
/** Tileable gradient noise in standard units. fx and fy are integer base frequencies; wx and wy displace the lookup by amp texels. */
export function noise(fx: number, fy: number, oct: number, seed: number, o: NoiseOpt = {}): Field {
  fx = Math.round(fx); fy = Math.round(fy);
  const out = field(), warp = !!(o.wx || o.wy), k = o.amp ?? 1;
  let a = 1;
  for (let q = 0; q < oct && Math.max(fx, fy) <= N; q++, fx *= 2, fy *= 2, a *= o.gain ?? 0.5) {
    const g = new Float32Array(fx * fy * 2), F = fx, G = fy;
    for (let j = 0; j < fy; j++) for (let i = 0; i < fx; i++) { const t = hash2(i, j, seed + q * 31) * 6.28318; g[(j * fx + i) * 2] = Math.cos(t); g[(j * fx + i) * 2 + 1] = Math.sin(t); }
    // Octaves on one shared lattice all vanish at its nodes, which shows as a woven grid. A shift for each octave hides it.
    const jx = hash2(q, 5, seed), jy = hash2(q, 6, seed);
    const one = (x: number, y: number): number => {
      x += jx; y += jy; const xi = Math.floor(x), yi = Math.floor(y), u = x - xi, v = y - yi, x0 = ((xi % F) + F) % F, x1 = (x0 + 1) % F, y0 = (((yi % G) + G) % G) * F, y1 = ((((yi + 1) % G) + G) % G) * F;
      const p = (c: number, dx: number, dy: number): number => g[c * 2] * dx + g[c * 2 + 1] * dy, s = u * u * u * (u * (u * 6 - 15) + 10), t = v * v * v * (v * (v * 6 - 15) + 10);
      return lerp(lerp(p(y0 + x0, u, v), p(y0 + x1, u - 1, v), s), lerp(p(y1 + x0, u, v - 1), p(y1 + x1, u - 1, v - 1), s), t);
    };
    const put = (i: number, v: number): void => { out[i] += a * (o.ridge ? 1 - Math.abs(v) * 2 : o.billow ? Math.abs(v) * 2 : v); };
    if (warp) { for (let y = 0, i = 0; y < N; y++) for (let x = 0; x < N; x++, i++) put(i, one(((x + (o.wx ? o.wx[i] * k : 0)) / N) * F, ((y + (o.wy ? o.wy[i] * k : 0)) / N) * G)); continue; }
    // Without a warp every row shares its column weights, which is several times faster.
    const X0 = new Int32Array(N), X1 = new Int32Array(N), U = new Float32Array(N), SU = new Float32Array(N);
    for (let x = 0; x < N; x++) { const q = (x / N) * F + jx, i = Math.floor(q), u = q - i; X0[x] = (i % F) * 2; X1[x] = ((i + 1) % F) * 2; U[x] = u; SU[x] = u * u * u * (u * (u * 6 - 15) + 10); }
    for (let y = 0, i = 0; y < N; y++) {
      const q = (y / N) * G + jy, j = Math.floor(q), v = q - j, t = v * v * v * (v * (v * 6 - 15) + 10), r0 = (j % G) * F * 2, r1 = ((j + 1) % G) * F * 2;
      for (let x = 0; x < N; x++, i++) {
        const u = U[x], s = SU[x], A = r0 + X0[x], B = r0 + X1[x], C = r1 + X0[x], D = r1 + X1[x];
        const top = g[A] * u + g[A + 1] * v, tr = g[B] * (u - 1) + g[B + 1] * v, bl = g[C] * u + g[C + 1] * (v - 1), br = g[D] * (u - 1) + g[D + 1] * (v - 1), p = top + (tr - top) * s, z = p + (bl + (br - bl) * s - p) * t;
        out[i] += a * (o.ridge ? 1 - Math.abs(z) * 2 : o.billow ? Math.abs(z) * 2 : z);
      }
    }
  }
  return o.raw ? out : normalise(out);
}

/** Grain without the lattice look of gradient noise: softened white noise, in standard units. */
export function speck(size: number, seed: number): Field {
  const f = field(), o = field(), r = makeRng(seed); for (let i = 0; i < f.length; i++) f[i] = r();
  // One box blur leaves square, cloth-like grain, so each pass is a round kernel instead.
  const tent = (g: Field): Field => { const q = field(); each((i, x, y) => { q[i] = at(g, x, y) * 4 + (at(g, x - 1, y) + at(g, x + 1, y) + at(g, x, y - 1) + at(g, x, y + 1)) * 2 + at(g, x - 1, y - 1) + at(g, x + 1, y - 1) + at(g, x - 1, y + 1) + at(g, x + 1, y + 1); }); return normalise(q); };
  let a = tent(f); for (let k = 1; k < size; k++) a = tent(a); let b = a; for (let k = 0; k < size * 3; k++) b = tent(b); for (let i = 0; i < f.length; i++) o[i] = a[i] * 0.75 + b[i] * 0.65;
  return normalise(o);
}
export function blur(src: Field, r: number, ry = r): Field {
  let a = src;
  for (const [rad, sx] of [[Math.round(r), true], [Math.round(ry), false]] as const) {
    if (rad < 1) continue;
    const o = field(), n = 2 * rad + 1;
    for (let j = 0; j < N; j++) {
      const p = (i: number): number => (sx ? a[j * N + w(i)] : a[w(i) * N + j]);
      let s = 0; for (let k = -rad; k <= rad; k++) s += p(k);
      for (let i = 0; i < N; i++) { o[sx ? j * N + i : i * N + j] = s / n; s += p(i + rad + 1) - p(i - rad); }
    }
    a = o;
  }
  return a === src ? src.slice() : a;
}

/** Voronoi cells with the exact distance to the border, in texels. Raising ys measures height in longer units, which draws cells out vertically. */
export function cells(fx: number, fy: number, seed: number, jit: number, o: { wx?: Field; wy?: Field; amp?: number; round?: number; ys?: number } = {}): { e: Field; d: Field; id: Int32Array; x: Field; y: Field } {
  const e = field(), d = field(), id = new Int32Array(N * N), X = field(), Y = field(), sx = N / fx, ys = o.ys ?? 1, sy = N / fy / ys, k = o.amp ?? 1, r = o.round ?? 0;
  const px = new Float32Array(25), py = new Float32Array(25), pi = new Int32Array(25);
  for (let y = 0, i = 0; y < N; y++) for (let x = 0; x < N; x++, i++) {
    const ax = x + (o.wx ? o.wx[i] * k : 0), ay = (y + (o.wy ? o.wy[i] * k : 0)) / ys, xi = Math.floor(ax / sx), yi = Math.floor(ay / sy);
    let best = 1e9, b = 0, n = 0;
    for (let q = -2; q <= 2; q++) for (let p = -2; p <= 2; p++, n++) {
      const cx = (((xi + p) % fx) + fx) % fx, cy = (((yi + q) % fy) + fy) % fy;
      px[n] = (xi + p + 0.5 + (hash2(cx, cy, seed) - 0.5) * jit) * sx - ax; py[n] = (yi + q + 0.5 + (hash2(cx, cy, seed + 1) - 0.5) * jit) * sy - ay; pi[n] = cy * fx + cx;
      const t = px[n] * px[n] + py[n] * py[n]; if (t < best) { best = t; b = n; }
    }
    let m = 1e9, s = 0;
    for (n = 0; n < 25; n++) { if (n === b) continue; const vx = px[n] - px[b], vy = py[n] - py[b], l = Math.hypot(vx, vy), t = ((px[n] + px[b]) * vx + (py[n] + py[b]) * vy) / (2 * l); if (t < m) m = t; if (r) s += Math.exp(-t / r); }
    e[i] = r ? -r * Math.log(s) : m; d[i] = Math.sqrt(best); id[i] = pi[b]; X[i] = -px[b]; Y[i] = -py[b];
  }
  return { e, d, id, x: X, y: Y };
}

/** Broken stone: the upper envelope of randomly tilted planes, so faces meet in crisp creases and never in steps. In standard units. */
export function crags(fx: number, fy: number, seed: number, wx: Field, wy: Field, amp: number): Field {
  const o = field(), sx = N / fx, sy = N / fy;
  for (let y = 0, i = 0; y < N; y++) for (let x = 0; x < N; x++, i++) {
    const ax = (x + wx[i] * amp) / sx, ay = (y + wy[i] * amp) / sy, xi = Math.floor(ax), yi = Math.floor(ay); let m = -1e9;
    for (let q = -2; q <= 2; q++) for (let p = -2; p <= 2; p++) {
      const cx = (((xi + p) % fx) + fx) % fx, cy = (((yi + q) % fy) + fy) % fy, dx = ax - (xi + p + hash2(cx, cy, seed)), dy = ay - (yi + q + hash2(cx, cy, seed + 1));
      // Each plane falls away from its own centre, which keeps far planes from winning.
      const h = hash2(cx, cy, seed + 2) * 0.9 + dx * (hash2(cx, cy, seed + 3) - 0.5) * 0.9 + dy * (hash2(cx, cy, seed + 4) - 0.5) * 0.9 - Math.max(Math.abs(dx + dy * 0.4), Math.abs(dy - dx * 0.4)) * 0.9; if (h > m) m = h;
    }
    o[i] = m;
  }
  return normalise(o);
}

/** A convex stone: corners in texels, wound either way. */
export interface Stone { p: [number, number][]; round: number }
/** Rasterises stones onto the torus. d is the depth inside the outline in texels, and x, y are measured from the stone's centre. */
export function stones(list: Stone[], wx: Field, wy: Field, amp: number, reach = 12): { d: Field; id: Int32Array; x: Field; y: Field } {
  const D = field().fill(-1e3), id = new Int32Array(N * N), X = field(), Y = field(), pad = reach + amp * 3;
  list.forEach((s, k) => {
    let cx = 0, cy = 0; for (const p of s.p) { cx += p[0] / s.p.length; cy += p[1] / s.p.length; }
    const ed = s.p.map((p, i) => { const q = s.p[(i + 1) % s.p.length]; let nx = q[1] - p[1], ny = p[0] - q[0]; const l = Math.hypot(nx, ny) || 1; nx /= l; ny /= l; let c = nx * p[0] + ny * p[1]; if (nx * cx + ny * cy > c) { nx = -nx; ny = -ny; c = -c; } return [nx, ny, c] as const; });
    const xs = s.p.map((p) => p[0]), ys = s.p.map((p) => p[1]);
    for (let y = Math.floor(Math.min(...ys) - pad); y <= Math.max(...ys) + pad; y++) for (let x = Math.floor(Math.min(...xs) - pad); x <= Math.max(...xs) + pad; x++) {
      const i = w(y) * N + w(x), ax = x + wx[i] * amp, ay = y + wy[i] * amp; let t = 0, m = 1e9;
      for (const q of ed) { const v = q[2] - q[0] * ax - q[1] * ay; if (v < m) m = v; t += Math.exp(-v / s.round); }
      const v = m < -reach * 3 ? m : -s.round * Math.log(t);
      if (v > D[i]) { D[i] = v; id[i] = k; X[i] = ax - cx; Y[i] = ay - cy; }
    }
  });
  return { d: D, id, x: X, y: Y };
}
/** Courses of blocks. Heights and lengths vary, and no two rows share a joint pattern. Sizes are fractions of the tile. */
export function courses(rows: number, vary: number, wMin: number, wMax: number, joint: number, skew: number, round: number, seed: number): Stone[] {
  const r = makeRng(seed), hs = Array.from({ length: rows }, () => 1 + (r() - 0.5) * vary), sum = hs.reduce((a, b) => a + b, 0), out: Stone[] = [], j = joint / 2;
  let y = 0;
  for (const h of hs) {
    const H = (h / sum) * N, xs: number[] = []; let x = 0;
    while (x < 1) { xs.push(x); x += lerp(wMin, wMax, r()); }
    if (1 - xs[xs.length - 1] < wMin * 0.8) xs.pop();
    const off = r() * N, sk = (): number => (r() - 0.5) * skew;
    for (let i = 0; i < xs.length; i++) { const a = xs[i] * N + off, b = (i + 1 < xs.length ? xs[i + 1] : 1) * N + off; out.push({ p: [[a + j + sk(), y + j + sk()], [b - j + sk(), y + j + sk()], [b - j + sk(), y + H - j + sk()], [a + j + sk(), y + H - j + sk()]], round }); }
    y += H;
  }
  return out;
}
/** Uncoursed rubble: large stones are set first, then smaller ones fill what is left. Neighbours share jittered corners. */
export function rubbleLayout(gx: number, gy: number, sizes: [number, number, number][], joint: number, jit: number, round: number, seed: number): Stone[] {
  const r = makeRng(seed), used = new Uint8Array(gx * gy), out: Stone[] = [], ux = N / gx, uy = N / gy;
  const cor = (i: number, j: number): [number, number] => { const a = ((i % gx) + gx) % gx, b = ((j % gy) + gy) % gy; return [(i + (hash2(a, b, seed) - 0.5) * jit) * ux, (j + (hash2(a, b, seed + 1) - 0.5) * jit) * uy]; };
  const put = (x: number, y: number, a: number, b: number): boolean => {
    for (let q = 0; q < b; q++) for (let p = 0; p < a; p++) if (used[((y + q) % gy) * gx + ((x + p) % gx)]) return false;
    for (let q = 0; q < b; q++) for (let p = 0; p < a; p++) used[((y + q) % gy) * gx + ((x + p) % gx)] = 1;
    const c = [cor(x, y), cor(x + a, y), cor(x + a, y + b), cor(x, y + b)], pts: [number, number][] = [], mx = (c[0][0] + c[2][0]) / 2, my = (c[0][1] + c[2][1]) / 2;
    const inn = (p: [number, number]): [number, number] => [p[0] - Math.sign(p[0] - mx) * joint / 2, p[1] - Math.sign(p[1] - my) * joint / 2];
    c.forEach((p, i) => {
      // Some corners are knocked off, so that outlines have four to seven sides.
      const pr = c[(i + 3) % 4], nx = c[(i + 1) % 4];
      if (r() < 0.5 && a * b > 1) { const t = 0.12 + r() * 0.22, u = 0.12 + r() * 0.22; pts.push(inn([lerp(p[0], pr[0], t), lerp(p[1], pr[1], t)]), inn([lerp(p[0], nx[0], u), lerp(p[1], nx[1], u)])); } else pts.push(inn(p));
    });
    out.push({ p: pts, round: round * (0.7 + r() * 0.9) }); return true;
  };
  for (const [a, b, tries] of sizes) for (let k = 0; k < tries; k++) put(Math.floor(r() * gx), Math.floor(r() * gy), a, b);
  for (let y = 0; y < gy; y++) for (let x = 0; x < gx; x++) { if (used[y * gx + x]) continue; if (!(r() < 0.75 && put(x, y, 2, 1)) && !(r() < 0.5 && put(x, y, 1, 2))) put(x, y, 1, 1); }
  return out;
}

/** Mixes colours in place. One instance per bake keeps millions of texels free of garbage. */
export class Ink {
  r = 0; g = 0; b = 0;
  set(c: RGB): this { this.r = c[0]; this.g = c[1]; this.b = c[2]; return this; }
  mix(c: RGB, t: number): this { t = clamp(t); this.r += (c[0] - this.r) * t; this.g += (c[1] - this.g) * t; this.b += (c[2] - this.b) * t; return this; }
  mul(k: number): this { this.r *= k; this.g *= k; this.b *= k; return this; }
  /** Moves hue between warm (positive) and cool. */
  warm(k: number): this { this.r *= 1 + k; this.b *= 1 - k; return this; }
}
export class Surface {
  h = field(); r = field(); c = new Float32Array(N * N * 3);
  /** Slope multiplier for the normal map, and the depth of cavity shading. */
  relief = 1; cavity = 1;
  put(i: number, h: number, ink: Ink, rough: number): void { this.h[i] = h; this.r[i] = rough; this.c[i * 3] = ink.r; this.c[i * 3 + 1] = ink.g; this.c[i * 3 + 2] = ink.b; }
}
export const each = (f: (i: number, x: number, y: number) => void): void => { for (let y = 0, i = 0; y < N; y++) for (let x = 0; x < N; x++, i++) f(i, x, y); };

/** Lichen: colonies that spread as uneven discs, dense where the mask is high. Returns 0..1, with paler centres above 1. */
export function lichen(count: number, rMin: number, rMax: number, mask: Field, cut: number, seed: number): Field {
  const out = field(), r = makeRng(seed), rag = noise(64, 64, 4, seed + 5);
  for (let k = 0, t = 0; k < count && t < count * 40; t++) {
    const cx = r() * N, cy = r() * N; if (at(mask, cx, cy) < cut + r() * 0.8) continue; k++;
    const R = (rMin + (rMax - rMin) * r() ** 3) / MM, ox = r() * N, oy = r() * N;
    for (let y = Math.floor(-R * 1.6); y <= R * 1.6; y++) for (let x = Math.floor(-R * 1.6); x <= R * 1.6; x++) {
      const px = Math.floor(cx + x), py = Math.floor(cy + y), n = at(rag, px + ox, py + oy), q = Math.hypot(x, y) / R + n * 0.22, i = w(py) * N + w(px);
      const v = smoothstep(1.02, 0.86, q) * (0.72 + 0.5 * smoothstep(0.55, 0.95, q) - 0.25 * smoothstep(0.4, 1.4, n)); if (v > out[i]) out[i] = v;
    }
  }
  return out;
}
/** Thin wandering cracks along the zero line of a noise. A second mask breaks the line up, so that it seldom closes into a loop. */
export function cracks(f: number, seed: number, width: number, cut: number, maskF = 3): Field {
  const n = noise(f, f, 5, seed, { gain: 0.46 }), m = noise(maskF, maskF, 3, seed + 9), k = noise(f, f, 2, seed + 13), o = field();
  each((i, x, y) => { const g = Math.hypot(at(n, x + 1, y) - at(n, x - 1, y), at(n, x, y + 1) - at(n, x, y - 1)) / 2 + 1e-4; o[i] = smoothstep(width, width * 0.3, Math.abs(n[i]) / g) * smoothstep(cut, cut + 0.5, m[i]) * smoothstep(-0.5, 0.4, k[i]); });
  return o;
}

/** Scattered pieces: leaves, twigs, blades and pebbles, each laid on top of what is already there. */
export interface Piece { x: number; y: number; a: number; hx: number; hy: number }
export function scatter(s: Surface, p: Piece, lift: number, draw: (u: number, v: number, i: number, ink: Ink) => { a: number; h: number; r: number } | null, ink: Ink, sink = 1.5): void {
  const c = Math.cos(p.a), n = Math.sin(p.a), bx = Math.abs(c) * p.hx + Math.abs(n) * p.hy + 1, by = Math.abs(n) * p.hx + Math.abs(c) * p.hy + 1;
  // A piece rests on the average of the ground under it, not on its highest point.
  let base = 0, top = -1e9; for (let k = 0; k < 9; k++) { const u = ((k % 3) - 1) * p.hx * 0.6, v = (Math.floor(k / 3) - 1) * p.hy * 0.6, h = at(s.h, Math.round(p.x + u * c - v * n), Math.round(p.y + u * n + v * c)); base += h / 9; if (h > top) top = h; }
  base = lerp(base, top, 0.35) + lift;
  for (let y = Math.floor(-by); y <= by; y++) for (let x = Math.floor(-bx); x <= bx; x++) {
    const px = Math.floor(p.x + x), py = Math.floor(p.y + y), dx = px - p.x, dy = py - p.y, u = dx * c + dy * n, v = -dx * n + dy * c;
    if (Math.abs(u) > p.hx || Math.abs(v) > p.hy) continue;
    const i = w(py) * N + w(px), q = draw(u, v, i, ink); if (!q || q.a <= 0) continue;
    const h = base + q.h; if (h < s.h[i] - sink) continue;
    const a = clamp(q.a); s.h[i] = lerp(s.h[i], Math.max(h, s.h[i] - 0.2), a); s.r[i] = lerp(s.r[i], q.r, a);
    s.c[i * 3] = lerp(s.c[i * 3], ink.r, a); s.c[i * 3 + 1] = lerp(s.c[i * 3 + 1], ink.g, a); s.c[i * 3 + 2] = lerp(s.c[i * 3 + 2], ink.b, a);
  }
}
export { clamp, hash2, lerp, makeRng, smoothstep, type Rng };
