import type { MeshBuilder, V3 } from '@nocturne/engine/renderer/meshBuilder';
import { clamp, lerp, makeRng, noise2, range, smoothstep, type Rng } from '@tln/shared/math';

/*
 * Every tree is grown once as a skeleton that depends only on its seed, then skinned at one of four
 * levels of detail: 0 underfoot, 1 nearby, 2 middle distance, 3 horizon. Because all levels share the
 * same limbs and sprays, a change of level does not change the silhouette.
 */
type P = [number, number, number];
const add = (a: V3, b: V3, k = 1): P => [a[0] + b[0] * k, a[1] + b[1] * k, a[2] + b[2] * k];
const sub = (a: V3, b: V3): P => [a[0] - b[0], a[1] - b[1], a[2] - b[2]];
const cross = (a: V3, b: V3): P => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
const dot = (a: V3, b: V3): number => a[0] * b[0] + a[1] * b[1] + a[2] * b[2];
const unit = (a: V3): P => { const l = Math.hypot(a[0], a[1], a[2]) || 1; return [a[0] / l, a[1] / l, a[2] / l]; };
const blend = (a: V3, b: V3, t: number): P => [lerp(a[0], b[0], t), lerp(a[1], b[1], t), lerp(a[2], b[2], t)];
/** Any unit vector square to d, turned by a. */
const around = (d: V3, a: number): P => { const x = unit(cross(d, Math.abs(d[1]) > 0.9 ? [1, 0, 0] : [0, 1, 0])), y = cross(d, x); return add([x[0] * Math.cos(a), x[1] * Math.cos(a), x[2] * Math.cos(a)], y, Math.sin(a)); };
type Tone = (t: number, a: number, k: number) => P;

/**
 * Skin over a path. `form` multiplies the radius by position along the path (0..1) and angle, and normals
 * are taken from the finished surface, so that ridges, burls and buttresses catch the light.
 */
export function bole(b: MeshBuilder, path: V3[], radii: number[], sides: number, tone: Tone, o: { form?: (t: number, a: number, y: number) => number; tile?: number; cap?: boolean; uv?: number; steep?: number } = {}): void {
  // Moss grows on faces that look up. `steep` below 1 stands normals up, so that slanting wood stays partly bare.
  const n = path.length, tile = o.tile ?? 1.7, per = Math.max(1, Math.round((radii[Math.min(2, n - 1)] * 6.283) / tile)), pos: P[][] = [], mul: number[][] = [], vs: number[] = [];
  let N1: P = [1, 0, 0], len = o.uv ?? 0;
  for (let i = 0; i < n; i++) {
    const T = unit(sub(path[Math.min(n - 1, i + 1)], path[Math.max(0, i - 1)])); if (!i) N1 = Math.abs(T[1]) > 0.8 ? [1, 0, 0] : [0, 1, 0];
    N1 = unit(add(N1, T, -dot(N1, T))); const B = cross(T, N1), row: P[] = [], mr: number[] = []; if (i) { const q = sub(path[i], path[i - 1]); len += Math.hypot(...q); }
    for (let k = 0; k < sides; k++) { const a = (k / sides) * 6.2832, f = o.form ? o.form(i / (n - 1), a, path[i][1]) : 1, r = radii[i] * f; row.push(add(add(path[i], N1, Math.cos(a) * r), B, Math.sin(a) * r)); mr.push(f); }
    pos.push(row); mul.push(mr); vs.push(len / tile);
  }
  const ids: number[][] = [];
  for (let i = 0; i < n; i++) {
    const row: number[] = [];
    for (let k = 0; k <= sides; k++) {
      const q = k % sides, around_ = sub(pos[i][(q + 1) % sides], pos[i][(q + sides - 1) % sides]), along = sub(pos[Math.min(n - 1, i + 1)][q], pos[Math.max(0, i - 1)][q]);
      b.tint(...tone(i / (n - 1), (q / sides) * 6.2832, mul[i][q])); const nn = unit(cross(around_, along)); if (o.steep !== undefined && nn[1] > 0) nn[1] *= o.steep; row.push(b.point(pos[i][q], unit(nn), (k / sides) * per, vs[i]));
    }
    ids.push(row);
  }
  for (let i = 0; i < n - 1; i++) for (let k = 0; k < sides; k++) { b.face(ids[i][k], ids[i][k + 1], ids[i + 1][k + 1]); b.face(ids[i][k], ids[i + 1][k + 1], ids[i + 1][k]); }
  if (o.cap) { const T = unit(sub(path[n - 1], path[n - 2])); b.tint(0.5, 0.46, 0.4); const c = b.point(add(path[n - 1], T, radii[n - 1] * 0.5), T, 0.5, 0.5); for (let k = 0; k < sides; k++) b.face(ids[n - 1][k], ids[n - 1][k + 1], c); }
}

/** A strip of foliage that starts at p, runs along d and sags. It carries one picture from root to tip. */
function ribbon(b: MeshBuilder, p: V3, d: V3, side: V3, len: number, w: number, o: { segs?: number; sag?: number; curl?: number; normal: (q: V3, face: V3) => P; tone0: P; tone1: P; sway0?: number; sway1?: number; fold?: number }): void {
  const segs = o.segs ?? 1, col = o.fold ? 3 : 2, ids: number[][] = []; let q: P = [...p] as P, dir = unit(d);
  for (let i = 0; i <= segs; i++) {
    const t = i / segs, s = unit(add(side, dir, -dot(side, dir))), face = cross(s, dir), row: number[] = [], tone = blend(o.tone0, o.tone1, t);
    b.tint(...tone);
    for (let c = 0; c < col; c++) { const u = c / (col - 1), x = u - 0.5, lift = o.fold ? Math.abs(x) * 2 * o.fold * w * 0.5 : 0, at = add(add(q, s, x * w), face, lift), nf = o.fold ? unit(add(face, s, -x * 2 * o.fold)) : face; row.push(b.point(at, o.normal(at, nf), u, t, lerp(o.sway0 ?? 0, o.sway1 ?? 1, t))); }
    ids.push(row); q = add(q, dir, len / segs); dir = unit(add(dir, [0, -1, 0], ((o.sag ?? 0) + (o.curl ?? 0) * t) / segs));
  }
  for (let i = 0; i < segs; i++) for (let c = 0; c < col - 1; c++) { b.face(ids[i][c], ids[i][c + 1], ids[i + 1][c + 1]); b.face(ids[i][c], ids[i + 1][c + 1], ids[i + 1][c]); }
}

interface Limb { path: P[]; rad: number[]; depth: number }
interface Spray { p: P; d: P; depth: number; k: number }
interface Skeleton { trunk: Limb; limbs: Limb[]; sprays: Spray[]; centre: P; reach: P }
interface Habit { R: number; H: number; lean: number; limbs: number; first: number; spread: number; rise: number; gnarl: number; droop: number; fork?: boolean; bare?: number; depth: number }

function grow(r: Rng, h: Habit): Skeleton {
  const limbs: Limb[] = [], sprays: Spray[] = [];
  const branch = (p: P, dir: V3, len: number, rad: number, depth: number, bare: boolean): void => {
    const n = depth === 1 ? 9 : depth === 2 ? 6 : 4, path: P[] = [p], rs = [rad], wig = h.gnarl * (depth === 1 ? 0.34 : 0.5); let d = unit(dir), q = p, turn = r() * 6.283;
    const kids: (() => void)[] = [], stop = bare && r() < 0.6 ? Math.ceil(n * range(r, 0.45, 0.85)) : n;
    for (let i = 1; i <= stop; i++) {
      const t = i / n;
      // Boughs sag under their own weight, then lift towards the light at their ends.
      d = unit(add(add(d, [(r() - 0.5) * wig, (r() - 0.5) * wig * 0.8, (r() - 0.5) * wig]), [0, 1, 0], depth === 1 ? (t < 0.45 ? -h.droop : h.droop * 1.5) : 0.05 - h.droop * 0.25));
      // Nothing solid hangs where people walk: a limb that sinks towards head height turns up again.
      if (q[1] < 3.6 && d[1] < (3.2 - q[1]) * 0.7) d = unit([d[0], (3.2 - q[1]) * 0.7, d[2]]);
      q = add(q, d, (len / n) * range(r, 0.85, 1.15)); path.push(q); rs.push(rad * (1 - t * (depth === 1 ? 0.72 : 0.8)) + 0.006);
      if (depth < h.depth && i > 1) for (let c = depth === 1 && i % 2 === 0 ? 2 : 1; c > 0; c--) {
        if (r() < (depth === 1 ? 0.16 : 0.36)) continue;
        turn += 2.4 + (r() - 0.5) * 0.8; const a = range(r, 0.6, 1.1), out = around(d, turn); out[1] = out[1] * 0.6 + 0.16; const dd = unit(add([d[0] * Math.cos(a), d[1] * Math.cos(a), d[2] * Math.cos(a)], unit(out), Math.sin(a))), from = q, k = rs[i] * range(r, 0.45, 0.7), l = len * range(r, 0.3, 0.52) * (1.15 - t * 0.4);
        kids.push(() => branch(from, dd, l, Math.max(0.01, k), depth + 1, bare));
      }
      if (!bare && depth >= 2 && t > 0.7) sprays.push({ p: q, d, depth, k: r() });
      else if (bare && depth >= 2 && t > 0.7) sprays.push({ p: q, d, depth: -1, k: r() });
    }
    // A snapped limb ends in a torn, off-centre wedge, never in a sawn face.
    if (stop < n) { const e = rs[stop], s = around(d, len * 97); path.push(add(add(q, d, e * 1.1), s, e * 0.25), add(add(q, d, e * 2.4), s, e * 0.62)); rs.push(e * 0.62, e * 0.1); }
    limbs.push({ path, rad: rs, depth });
    for (const k of kids) k();
  };
  const n = 15, path: P[] = [], rad: number[] = [], la = r() * 6.283, s1 = r() * 99; let x = 0, z = 0;
  for (let i = 0; i <= n; i++) {
    const t = i / n, y = -0.45 + t * (h.H + 0.45), bend = h.R * 0.75; path.push([x, y, z]); rad.push(h.R * (1 - 0.52 * Math.max(0, t) ** 1.25));
    x = Math.sin(la) * h.lean * h.H * t * t + (noise2(t * 4.5, s1, 3) - 0.5) * 2 * bend * smoothstep(0.12, 0.5, t); z = Math.cos(la) * h.lean * h.H * t * t + (noise2(t * 4.5, s1, 5) - 0.5) * 2 * bend * smoothstep(0.12, 0.5, t);
  }
  const trunk: Limb = { path, rad, depth: 0 };
  let a = r() * 6.283;
  for (let i = 0; i < h.limbs; i++) {
    const t = lerp(h.first, 0.97, Math.pow(i / Math.max(1, h.limbs - 1), 0.85)), f = t * n, k = Math.min(n - 1, Math.floor(f)), p = blend(path[k], path[k + 1], f - k); a += 2.4 + (r() - 0.5) * 0.9;
    const up = h.rise * range(r, 0.4, 1.1) + t * t * 0.55, bare = r() < (h.bare ?? 0) + (i === 0 ? 0.25 : 0);
    branch(p, [Math.sin(a), up, Math.cos(a)], h.spread * range(r, 0.72, 1.12) * (1.12 - t * 0.35), Math.min(rad[k] * 0.74, h.R * range(r, 0.34, 0.52)), 1, bare);
  }
  // The leader divides at the top instead of ending in a blunt pole.
  const lead = path[n], ld = unit(sub(path[n], path[n - 1]));
  for (let i = 0; i < 3; i++) { a += 2.1 + r() * 0.5; branch(lead, add(ld, [Math.sin(a), 0, Math.cos(a)], h.fork ? 0.75 : range(r, 0.3, 0.6)), h.spread * range(r, 0.62, 0.9), rad[n] * range(r, 0.66, 0.9), 1, r() < (h.bare ?? 0)); }
  const lo: P = [1e9, 1e9, 1e9], hi: P = [-1e9, -1e9, -1e9]; for (const s of sprays) for (let q = 0; q < 3; q++) { lo[q] = Math.min(lo[q], s.p[q]); hi[q] = Math.max(hi[q], s.p[q]); }
  const centre = blend(lo, hi, 0.5), reach = sub(hi, centre);
  return { trunk, limbs, sprays, centre, reach: [Math.max(1, reach[0]), Math.max(1, reach[1]), Math.max(1, reach[2])] };
}

const MOSS: P = [0.62, 0.98, 0.3];
/** Fluted, twisted trunk with buttresses, burls and a hollow. Returns the angles at which roots leave it. */
function trunkSkin(b: MeshBuilder, r: Rng, L: Limb, R: number, lod: number, shade: P, old: number): number[] {
  const roots: { a: number; w: number; k: number }[] = [], nr = 4 + Math.floor(r() * 3) + (old > 1 ? 2 : 0), a0 = r() * 6.283; for (let i = 0; i < nr; i++) roots.push({ a: a0 + ((i + (r() - 0.5) * 0.6) / nr) * 6.283, w: range(r, 9, 26), k: range(r, 0.6, 1.5) });
  const ph = [r() * 6.3, r() * 6.3, r() * 6.3, r() * 6.3], twist = (r() - 0.5) * 0.55, seed = Math.floor(r() * 900), mossy = r() * 6.283;
  const bumps = Array.from({ length: 5 + old * 2 }, () => ({ a: r() * 6.283, y: range(r, 0.9, 4.6), s: range(r, 0.16, 0.34) * (0.7 + R * 0.5), k: r() < 0.3 ? -0.3 : range(r, 0.12, 0.3) }));
  const wrap = (d: number): number => Math.atan2(Math.sin(d), Math.cos(d));
  const form = (_t: number, a: number, y: number): number => {
    const q = a + twist * y, yy = Math.max(0, y); let f = 1 + 0.075 * Math.cos(2 * q + ph[0]) + 0.065 * Math.cos(3 * q + ph[1]) + 0.05 * Math.cos(5 * q + ph[2] + y * 0.3) + 0.03 * Math.cos(9 * q + ph[3]);
    if (lod < 2) f += (noise2(a * 3.2 + 40, y * 1.4, seed) - 0.5) * 0.12 * smoothstep(0, 0.4, Math.min(a, 6.283 - a)) + (noise2(y * 3, 7, seed) - 0.5) * 0.05;
    const S = Math.min(R, 0.62 + R * 0.2), fl = Math.exp(-yy / (S * 0.95)), slow = Math.exp(-yy / (S * 2.6)); let but = 0; for (const o of roots) but += o.k * Math.max(0, Math.cos(wrap(q - o.a))) ** o.w * (fl * 1.15 + slow * 0.26) * (S / R) ** 0.8;
    f += fl * 0.04 + but - slow * 0.1;
    // Deep furrows, wandering as they climb, that read as old bark at arm's length.
    if (lod === 0) f += (Math.abs(noise2(a * 4.6 + 20 + noise2(y * 1.3, 3, seed) * 1.6, y * 0.55, seed + 5) * 2 - 1) - 0.42) * 0.09 * smoothstep(0, 0.3, Math.min(a, 6.283 - a)); for (const u of bumps) { const da = wrap(a - u.a) * R, dy = y - u.y, g = Math.exp(-(da * da + dy * dy) / (u.s * u.s)); f += u.k * g; }
    return f;
  };
  const hollow = (a: number, y: number): number => { let k = 1; for (const u of bumps) if (u.k < 0) { const da = wrap(a - u.a) * R, dy = y - u.y; k *= 1 - 0.8 * Math.exp(-(da * da + dy * dy) / (u.s * u.s * 0.45)); } return k; };
  // More rings near the ground, where the shape changes fastest and eyes come closest.
  const rings = [34, 14, 6, 3][lod], sides = [54, 18, 7, 4][lod], n = L.path.length - 1, path: P[] = [], rad: number[] = [];
  for (let i = 0; i <= rings; i++) { const f = Math.pow(i / rings, lod < 2 ? 1.55 : 1.2) * n, k = Math.min(n - 1, Math.floor(f)); path.push(blend(L.path[k], L.path[k + 1], f - k)); rad.push(lerp(L.rad[k], L.rad[k + 1], f - k)); }
  b.mat('bark');
  bole(b, path, rad, sides, (t, a, f) => {
    const y = path[Math.round(t * rings)][1], damp = clamp(0.08 + 0.42 * Math.cos(a - mossy) + 0.45 * Math.exp(-Math.max(0, y) / 0.7) - y * 0.05 + (noise2(a * 2.4, y * 1.8, seed + 9) - 0.5) * 1.7);
    const k = clamp(0.76 + (f - 0.94) * 1.9, 0.38, 1.3) * hollow(a, y) * (0.5 + 0.5 * smoothstep(-0.15, 1.1, y)); const c = blend(shade, MOSS, damp * 0.55); return [c[0] * k, c[1] * k, c[2] * k];
  }, { form, steep: 0.42 });
  if (lod < 2) for (const o of roots) {
    const a = o.a - twist * 0.1, wob = range(r, -0.5, 0.5), len = R * range(r, 2.1, 3.6) * (0.7 + o.k * 0.4), k = o.k * Math.min(R, 0.8) * 0.36, pts: P[] = [], rs: number[] = [], m = lod ? 5 : 9;
    // bole() measures angles from +x towards -z for an upright path.
    const dir = (q: number): P => [Math.cos(q), 0, -Math.sin(q)];
    for (let i = 0; i <= m; i++) { const t = i / m, q = a + wob * t * t + Math.sin(t * 7 + o.w) * 0.09 * t, d = R * 0.75 + len * t, y = Math.min(R, 0.8) * 0.62 * (1 - t) ** 3.2 + 0.02 - 0.24 * t * t + (lod ? 0 : 0.035 * Math.sin(t * 9 + o.w)); pts.push([dir(q)[0] * d, y, dir(q)[2] * d]); rs.push(k * (1 - t) ** 0.8 + 0.025); }
    bole(b, pts, rs, lod ? 5 : 9, (t, q) => { const c = blend(shade, MOSS, 0.6 * clamp(0.4 * Math.cos(q) + (noise2(t * 5, q, seed + 3) - 0.5) * 1.4)), s = 0.66 - t * 0.14; return [c[0] * s, c[1] * s, c[2] * s]; }, { steep: 0.35, form: (t, q) => 1 + (noise2(q * 2, t * 6, seed) - 0.5) * 0.55 });
  }
  return roots.map((o) => o.a);
}
/** Round off the corners of a path by passing a curve through its points. */
function supple(path: P[], rad: number[], k: number): { path: P[]; rad: number[] } {
  const out: P[] = [], rs: number[] = [], n = path.length - 1, at = (i: number): P => path[Math.min(n, Math.max(0, i))];
  for (let i = 0; i < n; i++) for (let j = 0; j < k; j++) { const t = j / k, a = at(i - 1), b = at(i), c = at(i + 1), d = at(i + 2), f = (q: 0 | 1 | 2): number => 0.5 * (2 * b[q] + (c[q] - a[q]) * t + (2 * a[q] - 5 * b[q] + 4 * c[q] - d[q]) * t * t + (3 * b[q] - a[q] - 3 * c[q] + d[q]) * t * t * t); out.push([f(0), f(1), f(2)]); rs.push(lerp(rad[i], rad[i + 1], t)); }
  out.push(path[n]); rs.push(rad[n]); return { path: out, rad: rs };
}
function limbSkin(b: MeshBuilder, limbs: Limb[], lod: number, shade: P, seed: number): void {
  const maxD = [3, 2, 2, 1][lod], sides = [[0, 12, 6, 3], [0, 7, 3, 3], [0, 5, 3], [0, 3]][lod], twigEvery = [1, 2, 3, 5][lod];
  b.mat('bark');
  limbs.forEach((l, q) => {
    if (l.depth > maxD || (lod === 3 && q % 2) || (lod === 2 && l.depth === 2 && q % 2)) return;
    const every = lod === 0 && l.depth === 3 ? 2 : twigEvery, fine = lod === 0 ? (l.depth === 1 ? 3 : l.rad[0] > 0.07 ? 2 : 0) : lod === 1 && l.depth === 1 ? 2 : 0, { path, rad } = fine > 1 ? supple(l.path, l.rad, fine) : { path: l.path.filter((_, i) => i % every === 0 || i === l.path.length - 1), rad: l.rad.filter((_, i) => i % every === 0 || i === l.rad.length - 1) };
    // A collar where the limb leaves its parent, and a swollen, fluted look further out.
    if (lod < 2 && l.depth === 1) rad[0] *= 1.25;
    const swell = lod === 0 && l.depth < 3 ? { steep: 0.7, form: (t: number, a: number): number => 1 + (noise2(a * 1.7 + q, t * 7, seed + q) - 0.5) * 0.42 * smoothstep(0, 0.6, Math.min(a, 6.283 - a) + 0.2), cap: true } : { cap: lod === 0 };
    bole(b, path, rad, sides[l.depth], (_t, a) => { const m = l.depth < 3 ? clamp(Math.cos(a) * 0.7 - 0.05) * 0.75 : 0, c = blend(shade, MOSS, m), k = l.depth === 1 ? 0.88 : 0.76; return [c[0] * k, c[1] * k, c[2] * k]; }, swell);
  });
}

function broadleaf(b: MeshBuilder, r: Rng, seed: number, lod: number, kind: string, v: number): void {
  const old = kind === 'oldoak';
  // Hand-picked habits: a spreading oak, a tall forest oak, a half-dead one and a leaning forked one.
  const h: Habit = old ? [{ R: 1.28, H: 6.6, lean: 0.03, limbs: 8, first: 0.42, spread: 7.4, rise: 0.42, gnarl: 1.25, droop: 0.1, fork: true, bare: 0.12, depth: 3 }, { R: 1.4, H: 5.4, lean: 0.08, limbs: 7, first: 0.5, spread: 7.8, rise: 0.3, gnarl: 1.5, droop: 0.12, fork: true, bare: 0.3, depth: 3 }][v % 2]
    : [{ R: 0.64, H: 7.6, lean: 0.02, limbs: 8, first: 0.42, spread: 4.9, rise: 0.4, gnarl: 1, droop: 0.07, depth: 3 }, { R: 0.56, H: 9.6, lean: 0.03, limbs: 9, first: 0.45, spread: 4.1, rise: 0.62, gnarl: 0.85, droop: 0.05, depth: 3 }, { R: 0.68, H: 7, lean: 0.05, limbs: 8, first: 0.38, spread: 4.8, rise: 0.3, gnarl: 1.35, droop: 0.1, bare: 0.4, depth: 3 }, { R: 0.6, H: 6.4, lean: 0.1, limbs: 7, first: 0.5, spread: 5, rise: 0.45, gnarl: 1.15, droop: 0.08, fork: true, depth: 3 }][v % 4];
  const s = grow(r, h), q = makeRng(seed + 5), shade: P = [1.02, 0.97, 0.9];
  trunkSkin(b, makeRng(seed + 1), s.trunk, h.R, lod, shade, old ? 2 : 0); limbSkin(b, s.limbs, lod, shade, seed);
  // Heart of the crown sits low, so that light falls from above and the underside stays dark.
  const c: P = [s.centre[0], s.centre[1] - s.reach[1] * 0.45, s.centre[2]];
  const depth = (p: V3): number => Math.hypot((p[0] - s.centre[0]) / s.reach[0], ((p[1] - s.centre[1]) / s.reach[1]) * 0.95, (p[2] - s.centre[2]) / s.reach[2]);
  const normal = (p: V3, face: V3): P => { const out = unit(sub(p, c)), f = dot(face, out) < 0 ? -1 : 1; return unit(add(add(out, face, 0.85 * f), [0, 1, 0], 0.2)); };
  const ends = s.sprays.filter((p) => p.depth === 3 || p.depth === 2), dead = s.sprays.filter((p) => p.depth < 0), stride = [1, 2, 5, 26][lod], bough = lod > 0;
  const size = [1.1, 1.5, 2.15, 3.9][lod] * (old ? 1.12 : 1);
  ends.forEach((e, i) => {
    // Whole patches are missing from the crown, so that sky and branches show through it.
    if (i % stride || noise2(e.p[0] * 0.62 + 40, e.p[2] * 0.62 + e.p[1] * 0.83, seed + 21) * 0.7 + noise2(e.p[0] * 1.5 + 60, e.p[2] * 1.5 + e.p[1] * 1.7, seed + 22) * 0.3 < 0.455) { q(); return; }
    const cards = lod === 0 ? (e.k < 0.35 ? 2 : 1) : lod === 3 ? 2 : 1;
    for (let k = 0; k < cards; k++) {
      const out = unit(sub(e.p, s.centre)), d = unit(add(add(e.d, out, 0.45), [(q() - 0.5) * 1.3, (q() - 0.5) * 0.7 + 0.12, (q() - 0.5) * 1.3])), flat = unit(cross(d, [0, 1, 0])), side = unit(add(flat, cross(d, flat), (q() - 0.5) * (lod > 1 ? 2.6 : 1.7)));
      const L = size * (0.72 + e.k * 0.6), g = clamp(depth(e.p)), low = clamp((e.p[1] - s.centre[1]) / s.reach[1] * 0.5 + 0.5), sh = (0.26 + 0.8 * g ** 1.7) * (0.72 + 0.38 * low) * (0.62 + 0.62 * ((e.k * 7.31 + k * 0.37) % 1)), warm = noise2(e.p[0] * 0.55 + 9, e.p[2] * 0.55 + e.p[1] * 0.4, seed);
      const col: P = blend([0.92, 1, 0.94], [1.15, 0.95, 0.76], smoothstep(0.55, 0.8, warm)), t0: P = [col[0] * sh * 0.62, col[1] * sh * 0.62, col[2] * sh * 0.62], t1: P = [col[0] * sh * 1.12, col[1] * sh * 1.12, col[2] * sh * 1.12];
      // The start of a card is a bare twig, so it reaches back inside its branch.
      b.mat(bough ? 'leaf_bough' : 'leaf_oak'); ribbon(b, add(e.p, d, -L * (bough ? 0.3 : 0.14)), d, side, L, L * (bough ? 1.1 : 1), { segs: lod < 2 ? 2 : 1, sag: 0.45, normal, tone0: t0, tone1: t1, sway0: 0.25, sway1: 1 });
    }
  });
  if (lod < 2) dead.forEach((e, i) => { if (i % (lod ? 3 : 1)) return; const d = unit(add(e.d, [(q() - 0.5) * 0.8, q() * 0.3, (q() - 0.5) * 0.8])); b.mat('leaf_twig'); ribbon(b, add(e.p, d, -0.1), d, around(d, q() * 6.3), lod ? 1.7 : 1.25, lod ? 1.4 : 1, { segs: 1, normal, tone0: [0.7, 0.68, 0.64], tone1: [0.85, 0.82, 0.78], sway0: 0.1, sway1: 0.6 }); });
  if (lod < 2) lichen(b, q, s.limbs, lod, old ? 22 : 9);
  if (lod < 2 && (old || v % 2 === 0)) ivy(b, q, s.trunk, h.R, lod, old ? 70 : 34);
}
/** Beards of lichen under old, level boughs. */
function lichen(b: MeshBuilder, r: Rng, limbs: Limb[], lod: number, n: number): void {
  const at = limbs.filter((l) => l.depth === 1 || l.depth === 2); if (!at.length) return;
  for (let i = 0; i < n; i++) { const l = at[Math.floor(r() * at.length)], k = 1 + Math.floor(r() * (l.path.length - 2)), p = l.path[k], L = range(r, 0.45, 1.15), a = r() * 6.283, w = range(r, 0.4, 0.8); if (lod && i % 2) continue; b.mat('leaf_beard'); ribbon(b, [p[0], p[1] - l.rad[k] * 0.4, p[2]], [0.02, -1, 0.02], [Math.sin(a), 0, Math.cos(a)], L, w, { segs: 1, normal: (_q, f) => unit([f[0], 0.6, f[2]]), tone0: [0.6, 0.6, 0.55], tone1: [0.95, 0.95, 0.85], sway0: 0, sway1: 1 }); }
}
/** Ivy that climbs one side of a trunk and thins out as it rises. */
function ivy(b: MeshBuilder, r: Rng, t: Limb, R: number, lod: number, n: number): void {
  const a0 = r() * 6.283;
  for (let i = 0; i < n; i++) {
    const u = r() ** 1.5, a = a0 + (r() - 0.5) * 2.6 * (1.25 - u), f = u * (t.path.length - 3) + 0.6, k = Math.floor(f), p = blend(t.path[k], t.path[k + 1], f - k), w = range(r, 0.5, 0.95), sh = range(r, 0.55, 0.95); if (lod && i % 2) continue;
    const rr = t.rad[k] * (1.03 + 0.35 * Math.exp(-Math.max(0, p[1]) / R)), out: P = [Math.sin(a), 0, Math.cos(a)], s: P = unit([Math.cos(a), (r() - 0.5) * 0.7, -Math.sin(a)]);
    b.mat('leaf_ivy'); ribbon(b, [p[0] + out[0] * rr, Math.max(-0.1, p[1]), p[2] + out[2] * rr], [out[0] * 0.12, 1, out[2] * 0.12], s, w * (lod ? 1.4 : 1.1), w * (lod ? 1.35 : 1), { segs: 1, normal: (_q, fc) => unit(add(out, fc, 0.3)), tone0: [sh, sh, sh], tone1: [sh * 1.15, sh * 1.15, sh], sway0: 0, sway1: 0.15 });
  }
}

function deadTree(b: MeshBuilder, r: Rng, seed: number, lod: number, v: number): void {
  const h: Habit = [{ R: 0.42, H: 6.4, lean: 0.05, limbs: 8, first: 0.35, spread: 3.7, rise: 0.35, gnarl: 1.75, droop: 0.05, bare: 1, depth: 3 }, { R: 0.46, H: 4.6, lean: 0.12, limbs: 6, first: 0.45, spread: 4.1, rise: 0.15, gnarl: 2, droop: 0.12, bare: 1, fork: true, depth: 3 }, { R: 0.4, H: 8.2, lean: 0.03, limbs: 9, first: 0.3, spread: 2.7, rise: 0.1, gnarl: 1.5, droop: 0.02, bare: 1, depth: 3 }][v % 3];
  const s = grow(r, h), q = makeRng(seed + 5), shade: P = [0.86, 0.87, 0.92]; trunkSkin(b, makeRng(seed + 1), s.trunk, h.R, lod, shade, 1); limbSkin(b, s.limbs, lod, shade, seed);
  const every = [1, 2, 7, 16][lod], L = [1.15, 1.6, 2.4, 3.4][lod];
  s.sprays.forEach((e, i) => { if (i % every) return; const d = unit(add(e.d, [(q() - 0.5) * 0.9, (q() - 0.5) * 0.5, (q() - 0.5) * 0.9])), k = range(q, 0.65, 0.95); b.mat('leaf_twig'); ribbon(b, add(e.p, d, -0.12), d, around(d, q() * 6.3), L * range(q, 0.75, 1.25), L * 0.8, { segs: lod ? 1 : 2, sag: 0.25, normal: (p, f) => unit(add(unit(sub(p, s.centre)), f, 0.4)), tone0: [k, k, k * 0.96], tone1: [k * 1.1, k * 1.08, k], sway0: 0.05, sway1: 0.5 }); });
  if (lod < 2) lichen(b, q, s.limbs, lod, 16);
}

function pine(b: MeshBuilder, r: Rng, seed: number, lod: number, v: number): void {
  // A full spruce, a thin ragged one, and an old one that is dying from the bottom up.
  const h = [{ H: 17, first: 0.17, L: 3.7, gap: 0.1, bare: 0.16 }, { H: 19.5, first: 0.3, L: 2.7, gap: 0.26, bare: 0.32 }, { H: 14.5, first: 0.26, L: 3.9, gap: 0.3, bare: 0.36 }][v % 3], R = 0.36, n = 12, path: P[] = [], rad: number[] = [], ph = r() * 9;
  for (let i = 0; i <= n; i++) { const t = i / n; path.push([Math.sin(t * 3.1 + ph) * 0.22 * t, -0.4 + t * (h.H + 0.4), Math.cos(t * 2.3 + ph) * 0.2 * t]); rad.push(R * (1 - t * 0.93)); }
  const trunk: Limb = { path, rad, depth: 0 }, shade: P = [1.02, 0.92, 0.84]; trunkSkin(b, makeRng(seed + 1), trunk, R, lod, shade, 0);
  const at = (y: number): P => { const f = clamp((y + 0.4) / (h.H + 0.4)) * n, k = Math.min(n - 1, Math.floor(f)); return blend(path[k], path[k + 1], f - k); };
  // Dead, snapped lower branches.
  for (let i = 0; i < 26; i++) { const a = r() * 6.283, y = range(r, 2.1, Math.max(3.4, h.H * h.bare)), L = range(r, 0.25, 1.5), p = at(y), dy = range(r, -0.6, 0.02), tw = r(); if (lod > 1 || (lod && i % 2)) continue; const e: P = [p[0] + Math.sin(a) * L, y + dy * L, p[2] + Math.cos(a) * L]; bole(b.mat('bark'), [p, blend(p, e, 0.5), e], [0.03, 0.02, 0.006], lod ? 3 : 5, () => [0.95, 0.9, 0.84], { cap: true }); if (tw < 0.5 && L > 0.6) { b.mat('leaf_twig'); const d = unit(sub(e, p)); ribbon(b, blend(p, e, 0.6), d, around(d, tw * 12), 1, 0.8, { normal: (_p, f) => [f[0], f[1], f[2]], tone0: [0.7, 0.68, 0.62], tone1: [0.8, 0.78, 0.7], sway1: 0.4 }); } }
  const whorls = Math.round(h.H * 1.55), droopy = range(r, 0.8, 1.2), keep = [1, 1, 2, 3][lod], widen = [1, 1.12, 1.5, 2.1][lod]; let count = 0;
  for (let i = 0; i < whorls; i++) {
    const t = i / whorls, y0 = h.H * lerp(h.first, 0.975, t), m = 5 + Math.floor(r() * 2), a0 = r() * 6.283;
    for (let k = 0; k < m; k++) {
      const a = a0 + ((k + (r() - 0.5) * 0.7) / m) * 6.283, gone = r(), lk = range(r, 0.62, 1.18), jy = (r() - 0.5) * 0.5, tone = r(), spin = r();
      if (gone < h.gap * (1 - t * 0.6) || count++ % keep) continue;
      const L = ((1 - t) ** 0.72 * h.L * (0.72 + 0.28 * smoothstep(0, 0.22, t)) + 0.42) * lk * (0.8 + 0.4 * noise2(Math.sin(a) * 1.4 + 5, Math.cos(a) * 1.4 + t * 3, seed)), p = at(y0 + jy), rise = lerp(-0.22, 0.75, t ** 1.3) * droopy, d = unit([Math.sin(a), rise, Math.cos(a)]), side: P = unit([Math.cos(a), (spin - 0.5) * 0.7, -Math.sin(a)]);
      const sh = (0.5 + t * 0.42) * (0.85 + tone * 0.3), normal = (q: V3, f: V3): P => { const o = unit([q[0], 0, q[2]]); return unit(add(add([0, 0.75, 0], o, 0.75), f, f[1] < 0 ? -0.35 : 0.35)); }, warm: P = [1 + tone * 0.12, 1, 0.94];
      const T0: P = [warm[0] * sh * 0.34, warm[1] * sh * 0.34, warm[2] * sh * 0.34], T1: P = [warm[0] * sh * 1.2, warm[1] * sh * 1.2, warm[2] * sh * 1.2];
      const sag = lerp(0.75, 0.1, t) * droopy;
      // The wood follows the same sagging curve as the needles it carries.
      if (lod === 0) { const w = [add(p, d, L * 0.02)]; let q = d; for (let s = 0; s < 4; s++) { w.push(add(w[s], q, L * 0.21)); q = unit(add(q, [0, -1, 0], (sag - (sag * 1.5 * s) / 4) / 4)); } bole(b.mat('bark'), w, [1, 0.8, 0.6, 0.4, 0.15].map((k) => k * (0.012 + L * 0.0085)), 5, (_u, an) => { const k = 0.42 + 0.14 * Math.cos(an); return [k, k * 0.9, k * 0.8]; }, { steep: 0.12, form: (u, an) => 1 + (noise2(an * 2, u * 14, seed + i) - 0.5) * 0.5 }); }
      b.mat('leaf_pine'); ribbon(b, add(p, d, L * 0.06), d, side, L, L * 0.72 * widen, { segs: lod ? (lod > 1 ? 1 : 2) : 4, sag, curl: -sag * 1.5, normal, tone0: T0, tone1: T1, sway0: 0, sway1: 0.55 });
      // Side shoots hang from the bough like fringes and give it thickness.
      const fringe = lod === 0 ? 3 : lod === 1 && L > 1.2 ? 1 : 0;
      for (let f = 0; f < fringe; f++) { const u = 0.32 + f * 0.24 + spin * 0.08, q = add(add(p, d, L * u), [0, -1, 0], sag * L * u * u * 0.42), s = f % 2 ? 1 : -1, dd = unit([d[0] * 0.75 + side[0] * s * 0.6, -0.42, d[2] * 0.75 + side[2] * s * 0.6]), l = L * (0.52 - f * 0.07), g = 0.5 + u * 0.55; ribbon(b, q, dd, unit(add(side, [0, 1, 0], s * 0.8)), l, l * 0.75, { segs: 1, normal, tone0: [T1[0] * g * 0.55, T1[1] * g * 0.55, T1[2] * g * 0.55], tone1: [T1[0] * g, T1[1] * g, T1[2] * g], sway0: 0.2, sway1: 0.7 }); }
    }
  }
  const top = at(h.H - 0.9); for (let k = 0; k < (lod > 1 ? 1 : 3); k++) { b.mat('leaf_pine'); ribbon(b, top, [0.03, 1, 0.02], [Math.sin(k * 1.05), 0, Math.cos(k * 1.05)], 1.5, 0.75, { normal: (q) => unit([q[0], 0.5, q[2]]), tone0: [0.8, 0.8, 0.75], tone1: [1.1, 1.1, 1], sway1: 0.4 }); }
  if (lod < 2 && v % 3 === 2) for (let i = 0; i < 26; i++) { const a = r() * 6.283, y = range(r, h.H * 0.2, h.H * 0.7), d = range(r, 0.5, 1.9), p = at(y); b.mat('leaf_beard'); ribbon(b, [p[0] + Math.sin(a) * d, y - d * 0.3, p[2] + Math.cos(a) * d], [0, -1, 0], [Math.cos(a), 0, Math.sin(a)], range(r, 0.4, 0.95), 0.5, { normal: () => [Math.sin(a) * 0.8, 0.6, Math.cos(a) * 0.8], tone0: [0.6, 0.6, 0.55], tone1: [0.9, 0.9, 0.8], sway1: 1 }); }
}

function sapling(b: MeshBuilder, r: Rng, lod: number, size = 1): void {
  const n = 3 + Math.floor(r() * 3);
  for (let i = 0; i < n; i++) {
    const a = r() * 6.283, h = range(r, 1.7, 3.3) * size, out = range(r, 0.15, 0.5) * size, path: P[] = [[Math.sin(a) * 0.12 * size, -0.1, Math.cos(a) * 0.12 * size]]; let d: P = unit([Math.sin(a) * out, 1, Math.cos(a) * out]);
    for (let k = 1; k <= 5; k++) { d = unit(add(d, [(r() - 0.5) * 0.35, 0, (r() - 0.5) * 0.35])); path.push(add(path[k - 1], d, h / 5)); }
    if (lod < 3) bole(b.mat('bark'), lod > 1 ? [path[0], path[3], path[5]] : path, lod > 1 ? [0.035, 0.02, 0.005] : [0.04, 0.033, 0.027, 0.02, 0.013, 0.006].map((q) => q * size * (size < 1 ? 0.62 : 1)), lod ? 3 : 6, () => [0.85, 0.8, 0.72]);
    for (let k = 1; k <= 5; k++) for (let c = 0; c < 2; c++) {
      const q = r() * 6.283, u = r(), s = range(r, 0.6, 0.95) * size * (lod > 1 ? 1.5 : 1), g = range(r, 0.62, 1) * (0.6 + k * 0.1); if (lod > 1 && (k + c + i) % (lod > 2 ? 4 : 2)) continue;
      const dd = unit([Math.sin(q), 0.35 + u * 0.5, Math.cos(q)]); b.mat('leaf_oak'); ribbon(b, path[k], dd, unit(add([Math.cos(q), 0, -Math.sin(q)], [0, 1, 0], (u - 0.5) * 0.9)), s, s, { segs: lod ? 1 : 2, sag: 0.7, normal: (p, f) => unit(add(add([0, 0.8, 0], unit([p[0], 0.2, p[2]]), 0.7), f, f[1] < 0 ? -0.4 : 0.4)), tone0: [g * 0.7, g * 0.7, g * 0.65], tone1: [g * 1.15, g * 1.05, g * 0.85], sway0: 0.2, sway1: 0.9 });
    }
  }
}

export function buildTree(b: MeshBuilder, kind: string, seed: number, lod: number): void {
  const r = makeRng(seed), v = Math.max(0, Math.floor((seed - 1000) / 77));
  if (kind === 'pine') pine(b, r, seed, lod, v); else if (kind === 'sapling') sapling(b, r, lod); else if (kind === 'dead') deadTree(b, r, seed, lod, v); else broadleaf(b, r, seed, lod, kind, v);
}

/** Broken bedrock: a ball cut by random planes, split along strata and worn at the edges. */
export function boulder(b: MeshBuilder, r: Rng, at: V3, s: number, level: number, squash: number): void {
  const T = (1 + Math.sqrt(5)) / 2; let vs: P[] = ([[-1, T, 0], [1, T, 0], [-1, -T, 0], [1, -T, 0], [0, -1, T], [0, 1, T], [0, -1, -T], [0, 1, -T], [T, 0, -1], [T, 0, 1], [-T, 0, -1], [-T, 0, 1]] as P[]).map(unit), fs = [[0, 11, 5], [0, 5, 1], [0, 1, 7], [0, 7, 10], [0, 10, 11], [1, 5, 9], [5, 11, 4], [11, 10, 2], [10, 7, 6], [7, 1, 8], [3, 9, 4], [3, 4, 2], [3, 2, 6], [3, 6, 8], [3, 8, 9], [4, 9, 5], [2, 4, 11], [6, 2, 10], [8, 6, 7], [9, 8, 1]];
  const cuts = Array.from({ length: 12 }, () => ({ n: unit([r() * 2 - 1, r() * 1.7 - 0.6, r() * 2 - 1]), h: range(r, 0.62, 0.95) })), seed = Math.floor(r() * 900), tilt = unit([r() - 0.5, 1.6, r() - 0.5]);
  for (let l = 0; l < level; l++) { const mid = new Map<number, number>(), m = (i: number, j: number): number => { const k = Math.min(i, j) * 65536 + Math.max(i, j); let q = mid.get(k); if (q === undefined) { q = vs.length; vs.push(unit(blend(vs[i], vs[j], 0.5))); mid.set(k, q); } return q; }; fs = fs.flatMap(([i, j, k]) => { const p = m(i, j), q = m(j, k), w = m(k, i); return [[i, p, w], [j, q, p], [k, w, q], [p, q, w]]; }); }
  vs = vs.map((d) => {
    let k = 1.12; for (const c of cuts) { const q = dot(d, c.n); if (q > 0.05) k = Math.min(k, c.h / q); }
    // Weathering eats into softer beds, which leaves ledges for moss.
    const bed = dot(d, tilt) * k * 5 + noise2(d[0] * 2 + 5, d[2] * 2 + 5, seed) * 1.6, step = smoothstep(0.1, 0.4, bed - Math.floor(bed)); k *= 0.93 + 0.05 * step + (noise2(d[0] * 5 + 9, d[1] * 5 + d[2] * 4 + 9, seed + 2) - 0.5) * 0.12 + (level > 2 ? (noise2(d[0] * 14 + 30, d[1] * 14 + d[2] * 11 + 30, seed + 3) - 0.5) * 0.04 : 0);
    return [d[0] * k * s, d[1] * k * s * squash, d[2] * k * s];
  });
  const ns: P[] = vs.map((): P => [0, 0, 0]), fn = fs.map(([i, j, k]) => cross(sub(vs[j], vs[i]), sub(vs[k], vs[i]))); fs.forEach((f, q) => f.forEach((i) => { ns[i] = add(ns[i], fn[q]); }));
  b.mat('boulder');
  fs.forEach((f, q) => {
    const fc = unit(fn[q]), ax = Math.abs(fc[0]), ay = Math.abs(fc[1]), az = Math.abs(fc[2]);
    const id = f.map((i) => { const p = vs[i], w = add(p, at), n = unit(blend(unit(ns[i]), fc, level > 2 ? 0.45 : 0.25)), wear = clamp(0.62 + (p[1] / (s * squash)) * 0.32, 0.38, 1), m = smoothstep(0.52, 0.8, n[1] * 0.8 + (noise2(w[0] * 1.9 + 50, w[2] * 1.9 + 50, seed + 7) - 0.5) * 1 + (noise2(w[0] * 6 + 50, w[2] * 6 + w[1] * 5 + 50, seed + 8) - 0.5) * 0.7) * 0.85, pale = 0.85 + 0.5 * smoothstep(0.55, 0.7, noise2(w[0] * 3 + 70, w[2] * 3 + w[1] * 3 + 70, seed + 9)), c: P = blend([wear * pale * 1.06, wear * pale * 1.04, wear * pale * 1.02], [0.46 * wear, 0.62 * wear, 0.22 * wear], m); n[1] *= n[1] > 0 ? 0.75 : 1; b.tint(...c); return ay > ax && ay > az ? b.point(w, n, w[0] / 2.6, -w[2] / 2.6) : ax > az ? b.point(w, n, w[2] / 2.6, w[1] / 2.6) : b.point(w, n, w[0] / 2.6, w[1] / 2.6); });
    b.face(id[0], id[1], id[2]);
  });
}
export function buildRock(b: MeshBuilder, seed: number, lod: number): void {
  const r = makeRng(seed), lv = [3, 2, 1, 0][lod]; boulder(b, r, [0, range(r, 0.22, 0.42), 0], range(r, 0.98, 1.15), lv, range(r, 0.72, 1.05));
  // Fallen pieces lie around the parent block.
  const n = 3 + Math.floor(r() * 3); for (let i = 0; i < n; i++) { const a = r() * 6.283, s = range(r, 0.16, 0.46), d = 0.85 + s * range(r, 0.5, 1.3), q = makeRng(seed + i * 31); if (lod < 2) boulder(b, q, [Math.sin(a) * d, s * 0.3, Math.cos(a) * d], s, lod ? 1 : 2, range(q, 0.6, 0.95)); }
}

/** Kinds of undergrowth and how many different individuals each has. `flat` ones follow the slope of the ground. */
export const TUFTS: Record<string, { n: number; flat?: boolean; near?: boolean }> = { grass: { n: 3 }, fern: { n: 3 }, bramble: { n: 2 }, ivy: { n: 1, flat: true }, seedling: { n: 2 }, litter: { n: 2, flat: true, near: true }, stick: { n: 2, flat: true, near: true }, shroom: { n: 2, near: true }, stone: { n: 2, near: true }, cushion: { n: 2, flat: true, near: true }, stump: { n: 2 }, log: { n: 2, flat: true }, bloom: { n: 2 }, reed: { n: 2 } };
const lawn = (_p: V3, f: V3): P => { const s = f[1] < 0 ? -0.35 : 0.35; return unit([f[0] * s, 0.9 + f[1] * s, f[2] * s]); };
const grey = (k: number): P => [k, k, k];

export function buildTuft(b: MeshBuilder, kind: string, seed: number, lod: number): void {
  const r = makeRng(seed * 131 + kind.length * 7), dir = (a: number, y: number): P => unit([Math.sin(a), y, Math.cos(a)]), side = (a: number, k = 0): P => unit([Math.cos(a), k, -Math.sin(a)]);
  if (kind === 'grass') {
    const n = lod ? 3 : 7; for (let i = 0; i < n; i++) { const a = (i / n) * 3.1416 + r() * 0.5, o = lod ? 0 : 0.2, x = (r() - 0.5) * o * 2, z = (r() - 0.5) * o * 2, h = range(r, 0.34, 0.72), q = r() * 6.283; b.mat('leaf_grass'); ribbon(b, [x, -0.04, z], dir(q, 4), side(a), h, h * range(r, 1.1, 1.6), { segs: lod ? 1 : 2, sag: -0.1, curl: 0.35, normal: lawn, tone0: grey(0.62), tone1: grey(range(r, 0.95, 1.15)), sway1: 1 }); }
  } else if (kind === 'fern') {
    const n = lod ? 7 : 12; for (let i = 0; i < n; i++) {
      const a = (i / n) * 6.283 * 2.0 + r() * 0.7, inner = i / n, L = range(r, 0.72, 1.08) * (1 - inner * 0.22), rise = lerp(0.95, 2.6, inner) * range(r, 0.8, 1.2), old = i < 2 && r() < 0.8, k = old ? 0.9 : 0.66 + inner * 0.4;
      b.mat('leaf_fern'); ribbon(b, [Math.sin(a) * 0.05, 0, Math.cos(a) * 0.05], old ? dir(a, 0.55) : dir(a, rise), side(a, (r() - 0.5) * 0.45), L, L * range(r, 0.46, 0.58), { segs: lod ? 2 : 5, sag: old ? 0.9 : 0.95, curl: 0.75, fold: lod ? 0 : 0.3, normal: lawn, tone0: grey(k * 0.42), tone1: old ? [1.35, 0.92, 0.66] : [k * 1.18, k * 1.12, k], sway1: 0.9 });
    }
  } else if (kind === 'bramble') {
    const n = lod ? 5 : 12; for (let i = 0; i < n; i++) { const a = (i / n) * 6.283 * 2 + r(), L = range(r, 0.62, 1.05), k = range(r, 0.62, 1); b.mat('leaf_bramble'); ribbon(b, [Math.sin(a) * 0.1, -0.05, Math.cos(a) * 0.1], dir(a, range(r, 0.8, 2)), side(a, (r() - 0.5) * 1.1), L, L * 0.85, { segs: lod ? 2 : 4, sag: 1, curl: 1.1, normal: lawn, tone0: grey(k * 0.4), tone1: grey(k * 1.1), sway1: 0.7 }); }
    if (!lod) for (let i = 0; i < 4; i++) { const a = r() * 6.283, L = range(r, 0.8, 1.4), h = range(r, 0.4, 0.7), p: P[] = Array.from({ length: 11 }, (_, k) => { const t = k / 10; return [Math.sin(a + t * 0.5) * L * t, h * 4 * t * (1 - t) * 0.95 + 0.02, Math.cos(a + t * 0.5) * L * t]; }); bole(b.mat('bark'), p, p.map((_, k) => 0.0058 * (1 - k * 0.07)), 4, () => [2.4, 1.6, 1.3]); }
  } else if (kind === 'ivy') {
    const n = lod ? 4 : 9; for (let i = 0; i < n; i++) { const a = i * 2.4 + r() * 0.5, L = range(r, 0.6, 1), k = range(r, 0.6, 1); b.mat('leaf_ivy'); ribbon(b, [Math.sin(a) * 0.12 * (i % 3), 0.03 + r() * 0.05, Math.cos(a) * 0.12 * (i % 3)], dir(a, range(r, 0.12, 0.4)), side(a, (r() - 0.5) * 0.3), L, L * 0.85, { segs: lod ? 1 : 3, sag: 0.4, curl: 0.2, normal: lawn, tone0: grey(k * 0.7), tone1: grey(k * 1.1), sway1: 0.15 }); }
  } else if (kind === 'bloom') {
    // White star flowers over strap leaves: a few sprays for height, and open flowers lying flat to the sky, where a camera above sees them.
    const n = lod ? 3 : 6; for (let i = 0; i < n; i++) { const a = (i / n) * 6.283 + r() * 0.6, L = range(r, 0.42, 0.66), k = range(r, 0.75, 1.05); b.mat('leaf_bloom'); ribbon(b, [Math.sin(a) * 0.06, -0.03, Math.cos(a) * 0.06], dir(a, range(r, 1.1, 2.2)), side(a, (r() - 0.5) * 0.4), L, L * 1.05, { segs: lod ? 1 : 3, sag: 0.3, curl: 0.5, normal: lawn, tone0: grey(k * 0.45), tone1: grey(k * 1.25), sway1: 0.5 }); }
    for (let i = 0; i < (lod ? 1 : 2); i++) { const a = r() * 6.283, s = range(r, 0.5, 0.72); b.mat('leaf_star'); ribbon(b, [-Math.sin(a) * s * 0.5, 0.2 + i * 0.09, -Math.cos(a) * s * 0.5], dir(a, 0.04 + r() * 0.12), side(a, (r() - 0.5) * 0.3), s, s, { segs: lod ? 1 : 2, sag: 0.25, normal: lawn, tone0: grey(1.05), tone1: grey(1.2), sway0: 0.3, sway1: 0.4 }); }
  } else if (kind === 'reed') {
    // Tall dead grass, bleached and bent by the wind.
    const n = lod ? 4 : 9; for (let i = 0; i < n; i++) { const a = (i / n) * 3.1416 + r() * 0.5, q = r() * 6.283, h = range(r, 0.6, 1.15), k = range(r, 0.85, 1.25); b.mat('leaf_grass'); ribbon(b, [(r() - 0.5) * 0.4, -0.04, (r() - 0.5) * 0.4], dir(q, 3.2), side(a), h, h * range(r, 0.55, 0.85), { segs: lod ? 1 : 3, sag: 0.1, curl: 0.8, normal: lawn, tone0: grey(0.5), tone1: [1.7 * k, 1.42 * k, 1.12 * k], sway1: 1 }); }
  } else if (kind === 'seedling') sapling(b, r, lod ? 2 : 0, 0.36);
  else if (kind === 'litter') {
    for (let i = 0; i < 3; i++) { const a = r() * 6.283, s = range(r, 0.75, 1.15), p: P = [(r() - 0.5) * 0.5 - Math.sin(a) * s * 0.5, 0.025 + i * 0.014, (r() - 0.5) * 0.5 - Math.cos(a) * s * 0.5]; b.mat('leaf_litter'); ribbon(b, p, dir(a, 0.05), side(a, (r() - 0.5) * 0.06), s, s, { segs: 2, sag: 0.1, normal: () => [0, 1, 0], tone0: blend([0.5, 0.47, 0.44], [0.86, 0.8, 0.7], r()), tone1: blend([0.58, 0.53, 0.48], [0.95, 0.88, 0.76], r()), sway0: 0, sway1: 0.001 }); }
  } else if (kind === 'stick') {
    for (let i = 0; i < 2; i++) { const a = r() * 6.283, L = range(r, 0.7, 1.7), rad = range(r, 0.016, 0.04), x = (r() - 0.5) * 0.6, z = (r() - 0.5) * 0.6, p: P[] = Array.from({ length: 6 }, (_, k) => [x + Math.sin(a) * L * (k / 5 - 0.5) + (r() - 0.5) * 0.08, rad * 0.8 + 0.015 + r() * 0.03, z + Math.cos(a) * L * (k / 5 - 0.5) + (r() - 0.5) * 0.08]); bole(b.mat('bark'), p, [1, 0.95, 0.85, 0.7, 0.55, 0.3].map((q) => q * rad), 5, (_t, q) => (Math.cos(q) > 0.3 ? [0.85, 1.05, 0.62] : [0.95, 0.88, 0.78]), { cap: true }); b.mat('leaf_twig'); ribbon(b, p[3], dir(a + 0.3, 0.14), side(a + 0.3, 0.12), L * 0.55, L * 0.45, { normal: lawn, tone0: grey(0.7), tone1: grey(0.8), sway1: 0.001 }); }
  } else if (kind === 'shroom') {
    const n = 5 + Math.floor(r() * 5), c: P = seed % 2 ? [0.62, 0.36, 0.2] : [0.72, 0.6, 0.44]; for (let i = 0; i < n; i++) { const x = (r() - 0.5) * 0.36, z = (r() - 0.5) * 0.36, h = range(r, 0.035, 0.09), w = h * range(r, 0.4, 0.65); b.mat('plaster').tint(0.72, 0.64, 0.5).lathe(x, z, [[h * 0.13, -0.02], [h * 0.09, h * 0.6], [h * 0.1, h * 0.92]], 6); b.tint(...c).lathe(x, z, [[w * 0.95, h * 0.8], [w, h * 0.86], [w * 0.82, h * 1.05], [w * 0.4, h * 1.2], [0, h * 1.23]], 9).tint(c[0] * 0.4, c[1] * 0.36, c[2] * 0.3).lathe(x, z, [[h * 0.08, h * 0.92], [w * 0.95, h * 0.8]], 9); }
  } else if (kind === 'stone') { const n = 3; for (let i = 0; i < n; i++) { const s = range(r, 0.07, 0.24); boulder(b, r, [(r() - 0.5) * 0.8, s * 0.2, (r() - 0.5) * 0.8], s, 1, range(r, 0.6, 0.9)); } }
  else if (kind === 'cushion') {
    for (let i = 0; i < 9; i++) { const o = r() * 0.42, oa = r() * 6.283, x = Math.sin(oa) * o, z = Math.cos(oa) * o, w = range(r, 0.07, 0.24) * (1.15 - o), h = w * range(r, 0.32, 0.5); bole(b.mat('thatch'), [[x, -0.03, z], [x, h * 0.45, z], [x, h * 0.85, z], [x, h, z]], [w, w * 0.9, w * 0.52, 0.004], 9, (t) => [lerp(0.2, 0.52, t), lerp(0.28, 0.66, t), lerp(0.1, 0.22, t)], { tile: 0.7, form: (_t, a) => 1 + 0.16 * Math.cos(a * 2 + i) + 0.1 * Math.cos(a * 3 + i * 2) }); }
  } else if (kind === 'stump') {
    const R = range(r, 0.26, 0.38), h = range(r, 0.32, 0.6), L: Limb = { path: Array.from({ length: 5 }, (_, i) => [0, -0.3 + ((h + 0.3) * i) / 4, 0]), rad: [1, 1, 0.97, 0.94, 0.92].map((k) => k * R), depth: 0 }, s = Math.floor(r() * 99);
    trunkSkin(b, r, L, R, lod ? 2 : 1, [0.95, 0.92, 0.84], 0);
    // Rotten heart with a ragged rim.
    bole(b.mat('timber'), [[0, h - 0.02, 0], [0, h + 0.05, 0], [0, h - 0.06, 0], [0, h - 0.1, 0]], [R * 0.98, R * 0.8, R * 0.45, 0.01], lod ? 7 : 16, (t) => (t < 0.5 ? [1.1, 1, 0.85] : [0.4, 0.36, 0.3]), { tile: 0.9, form: (t, a) => 1 + (noise2(a * 3 + 3, t * 4, s) - 0.5) * 0.35 });
  } else if (kind === 'log') {
    const R = range(r, 0.2, 0.27), len = range(r, 3, 4.4), n = lod ? 5 : 20, s = Math.floor(r() * 99), path: P[] = Array.from({ length: n + 1 }, (_, i) => { const t = i / n - 0.5; return [t * len, R * 0.52 + Math.sin(t * 5) * 0.03, Math.sin(t * 3 + s) * 0.12]; }), rad = path.map((_, i) => R * (1.1 - (i / n) * 0.4));
    bole(b.mat('bark'), path, rad, lod ? 7 : 24, (t, a) => { const m = 0.75 * smoothstep(0.1, 1, Math.cos(a) + (noise2(t * 9, a * 1.5, s) - 0.5) * 1.6), c = blend([0.85, 0.8, 0.72], [0.66, 1.02, 0.32], m), k = 0.55 + 0.45 * smoothstep(-0.9, 0.3, Math.cos(a)); return [c[0] * k, c[1] * k, c[2] * k]; }, { steep: 0.7, form: (t, a) => 1 + (Math.abs(noise2(a * 3.4, t * 4, s + 4) * 2 - 1) - 0.4) * 0.16 + (noise2(a * 1.6, t * 13, s) - 0.5) * 0.5 * smoothstep(0, 0.6, Math.min(a, 6.283 - a) + 0.15) });
    for (const [i, q] of [[0, -1], [n, 1]] as const) { const c = path[i]; bole(b.mat('timber'), [c, [c[0] + q * 0.03, c[1], c[2]], [c[0] - q * 0.12, c[1], c[2]]], [rad[i] * 1.0, rad[i] * 0.74, 0.01], lod ? 7 : 12, (t) => (t < 0.6 ? [0.85, 0.76, 0.62] : grey(0.28)), { tile: 0.9 }); }
    if (!lod) { for (let i = 0; i < 4; i++) { const k = 2 + Math.floor(r() * (n - 3)), a = range(r, -1.4, 1.4), L = range(r, 0.06, 0.3), p = path[k], e: P = [p[0] + 0.9 * L, p[1] + Math.cos(a) * (L + R), p[2] + Math.sin(a) * (L + R)]; bole(b.mat('bark'), [p, blend(p, e, 0.6), e], [0.06, 0.045, 0.03], 6, () => [0.8, 0.76, 0.66], { cap: true }); } for (let i = 0; i < 6; i++) { const x = (r() - 0.5) * len * 0.8, w = range(r, 0.07, 0.13); b.mat('plaster').tint(0.85, 0.66, 0.45).push().move(x, R * range(r, 0.5, 0.9), R * 0.9).scale(1, 0.35, 0.9).lathe(0, 0, [[w, -0.1], [w * 0.9, 0], [w * 0.4, 0.06], [0, 0.07]], 9).pop(); } }
  }
}
