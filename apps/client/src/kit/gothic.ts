import type { MeshBuilder, V2 } from '@nocturne/engine/renderer/meshBuilder';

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

/** Traceried window filling an arch-shaped opening at (x, y) in a wall whose glass sits at depth z. */
export function tracery(b: MeshBuilder, x: number, y: number, w: number, h: number, z: number, lights: number, lit: number, stained = true): void {
  const arch = shift(archPath(w, h, 1.05), x, y);
  b.mat(stained ? 'stained' : 'pane').tint(lit, lit, lit).extrude(arch, [], z - 0.04, z, { back: true, edges: false });
  b.mat('ashlar', 1.05);
  b.moulding(arch, -0.1, z, z + 0.14);
  const lw = w / lights, sub = h - w * 0.72;
  for (let i = 1; i < lights; i++) b.box(x - w / 2 + i * lw, y, z + 0.06, 0.1, sub, 0.12);
  for (let i = 0; i < lights; i++) b.moulding(shift(archPath(lw, sub + lw * 0.55, 1, 4), x - w / 2 + (i + 0.5) * lw, y), -0.06, z, z + 0.12);
  if (lights > 1) { b.moulding(circle(x, y + h - w * 0.52, w * 0.2, 14), -0.07, z, z + 0.12, true); }
  b.mat('iron', 0.7); for (let k = 1; k * 0.95 < sub; k++) b.box(x, y + k * 0.95, z + 0.02, w, 0.035, 0.035);
}

/** Layered hood mouldings around an opening. */
export function hood(b: MeshBuilder, x: number, y: number, w: number, h: number, z: number, rings: number, step = 0.18): void {
  for (let i = 0; i < rings; i++) b.moulding(shift(archPath(w + i * step * 2, h + i * step * 1.2, 1.05), x, y), step, z, z + 0.1 + (rings - i) * 0.08);
}

/** Crocketed pinnacle: the vertical signature of the region. */
export function pinnacle(b: MeshBuilder, x: number, y: number, z: number, s: number, h: number): void {
  b.mat('ashlar', 0.95).box(x, y, z, s, h * 0.35, s, s * 0.08);
  b.box(x, y + h * 0.35, z, s * 1.25, s * 0.18, s * 1.25, 0.03);
  const y0 = y + h * 0.35 + s * 0.18, H = h * 0.65;
  b.lathe(x, z, [[s * 0.62, y0], [s * 0.05, y0 + H]], 4, false, Math.PI / 4);
  for (let k = 1; k < 5; k++) { const t = k / 5, r = s * 0.44 * (1 - t) + 0.02, c = s * 0.2 * (1 - t * 0.6); for (let q = 0; q < 4; q++) b.box(x + (q % 2 ? 0 : q ? -r : r), y0 + H * t, z + (q % 2 ? (q > 1 ? -r : r) : 0), c, c * 1.1, c, c * 0.3); }
  b.lathe(x, z, [[0.02, y0 + H * 0.95], [s * 0.17, y0 + H + s * 0.08], [s * 0.05, y0 + H + s * 0.2], [s * 0.1, y0 + H + s * 0.3], [0, y0 + H + s * 0.5]], 6);
}

/** Stepped buttress with weathered set-offs. Local +X points away from the wall. */
export function buttress(b: MeshBuilder, h: number, proj: number, w: number): void {
  const steps = 3;
  b.mat('ashlar');
  for (let i = 0; i < steps; i++) {
    const p = proj * (1 - i * 0.27), y0 = (h * i) / steps, hh = h / steps;
    b.box(p / 2, y0, 0, p, hh, w, 0.04);
    const q = proj * (1 - (i + 1) * 0.27);
    if (i < steps - 1) b.poly([[p + 0.05, y0 + hh - 0.1, w / 2 + 0.05], [p + 0.05, y0 + hh - 0.1, -w / 2 - 0.05], [q, y0 + hh + 0.55, -w / 2 - 0.05], [q, y0 + hh + 0.55, w / 2 + 0.05]]).poly([[q, y0 + hh, w / 2], [p, y0 + hh, w / 2], [q, y0 + hh + 0.5, w / 2]]).poly([[p, y0 + hh, -w / 2], [q, y0 + hh, -w / 2], [q, y0 + hh + 0.5, -w / 2]]);
  }
}

/** Pierced parapet along local X. */
export function parapet(b: MeshBuilder, x0: number, x1: number, y: number, z: number, h = 0.9): void {
  const n = Math.max(1, Math.round((x1 - x0) / 0.95)), s = (x1 - x0) / n;
  b.mat('ashlar').box((x0 + x1) / 2, y, z, x1 - x0, 0.16, 0.34).box((x0 + x1) / 2, y + h - 0.16, z, x1 - x0, 0.16, 0.36, 0.04);
  for (let i = 0; i < n; i++) { const x = x0 + (i + 0.5) * s; b.moulding(shift(archPath(s * 0.8, h - 0.34, 1, 3), x, y + 0.16), -0.09, z - 0.08, z + 0.08); b.box(x - s / 2, y + 0.16, z, 0.13, h - 0.32, 0.2); }
}

/** Gable roof along local Z with ridge crest and eaves. */
export function gableRoof(b: MeshBuilder, w: number, d: number, y: number, rise: number, over = 0.4, mat = 'slate', crest = true, tint: readonly [number, number, number] = [1, 1, 1]): void {
  const X = w / 2 + over, Z = d / 2 + over, drop = (rise / (w / 2)) * over, t = 0.14;
  b.mat(mat).tint(...tint);
  const len = Math.hypot(X, rise + drop), T = 2.8, k = (z: number, u: number): V2 => [z / T, u / T];
  for (const s of [-1, 1]) {
    const e = [s * X, y - drop, 0] as const, a: [number, number, number][] = [[e[0], e[1], Z], [e[0], e[1], -Z], [0, y + rise, -Z], [0, y + rise, Z]];
    const uv: V2[] = [k(-Z * s, 0), k(Z * s, 0), k(Z * s, len), k(-Z * s, len)];
    // A slight sag along the ridge keeps old roofs from looking machined.
    if (s > 0) b.quad(a[0], a[1], a[2], a[3], uv); else b.quad(a[1], a[0], a[3], a[2], [uv[1], uv[0], uv[3], uv[2]]);
  }
  b.mat('timber', 0.6);
  for (const s of [-1, 1]) for (const z of [Z, -Z]) b.beam([s * X, y - drop - t, z], [0, y + rise - t, z], 0.12, 0.22);
  for (const s of [-1, 1]) { b.quad([s * X, y - drop - t, s * Z], [s * X, y - drop - t, -s * Z], [s * X, y - drop, -s * Z], [s * X, y - drop, s * Z]); b.quad([s * X, y - drop - 0.02, -s * Z], [s * X, y - drop - 0.02, s * Z], [0, y + rise - 0.05, s * Z], [0, y + rise - 0.05, -s * Z]); }
  if (crest) { b.mat('slate').tint(tint[0] * 0.7, tint[1] * 0.7, tint[2] * 0.7); const n = Math.round((2 * Z) / 0.55); for (let i = 0; i < n; i++) b.box(0, y + rise - 0.09, -Z + (i + 0.5) * ((2 * Z) / n), 0.3, 0.2, (2 * Z) / n - 0.03, 0.06); }
}

/** Hooded, weeping figure on a plinth. */
export function mourner(b: MeshBuilder, x: number, y: number, z: number, s: number, yaw: number): void {
  b.push().move(x, y, z).rotY(yaw).scale(s);
  b.mat('ashlar', 0.9);
  b.lathe(0, 0, [[0.46, 0], [0.42, 0.25], [0.36, 0.7], [0.3, 1.05], [0.31, 1.3], [0.27, 1.47], [0.13, 1.56]], 11);
  for (let i = 0; i < 9; i++) { const a = -1.9 + i * 0.475 + 1.57; b.tube([[Math.cos(a) * 0.3, 1.2, Math.sin(a) * 0.26], [Math.cos(a) * 0.38, 0.6, Math.sin(a) * 0.36], [Math.cos(a) * 0.47, 0.02, Math.sin(a) * 0.45]], [0.03, 0.05, 0.07], 5); }
  b.tube([[0, 1.45, -0.05], [0, 1.62, -0.02], [0, 1.78, 0.04], [0, 1.86, 0.13], [0, 1.8, 0.24]], [0.15, 0.19, 0.2, 0.15, 0.05], 9, { cap: true });
  for (const q of [-1, 1]) b.tube([[q * 0.27, 1.38, 0], [q * 0.32, 1.12, 0.14], [q * 0.12, 1.12, 0.34], [q * 0.03, 1.3, 0.36]], [0.1, 0.1, 0.08, 0.05], 7, { cap: true });
  b.pop();
}
