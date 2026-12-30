import type { MeshBuilder, V3 } from '@nocturne/engine/renderer/meshBuilder';
import type { Rng } from '@tln/shared/math';

/** Blackened iron that casts a shadow, unlike the small ironwork on walls. */
export const spike = (b: MeshBuilder, k = 1): MeshBuilder => b.mat('grille').tint(k * 0.5, k * 0.56, k * 0.64);
/** Chain hanging between two points. Seen from near by, every link is a ring. */
export function chain(b: MeshBuilder, p: V3, q: V3, sag: number, size = 0.075): void {
  const at = (t: number): V3 => [p[0] + (q[0] - p[0]) * t, p[1] + (q[1] - p[1]) * t - sag * 4 * t * (1 - t), p[2] + (q[2] - p[2]) * t], L = Math.hypot(q[0] - p[0], q[1] - p[1], q[2] - p[2]) + sag * sag * 2.4, n = Math.max(3, Math.round(L / (size * 1.3)));
  if (!b.close) { const m = 6; spike(b).tube(Array.from({ length: m + 1 }, (_, i) => at(i / m)), Array(m + 1).fill(size * 0.26) as number[], 4); return; }
  spike(b, 1.2);
  for (let i = 0; i < n; i++) {
    const a = at(i / n), c = at((i + 1) / n), d: V3 = [c[0] - a[0], c[1] - a[1], c[2] - a[2]], l = Math.hypot(...d) || 1, u: V3 = [d[0] / l, d[1] / l, d[2] / l], w: V3 = i % 2 ? [0, 1, 0] : [-u[2] || 0.01, 0, u[0]], m: V3 = [(a[0] + c[0]) / 2, (a[1] + c[1]) / 2, (a[2] + c[2]) / 2];
    b.tube(Array.from({ length: 7 }, (_, k): V3 => { const g = (k / 6) * 6.2832, x = Math.cos(g) * size * 0.88, y = Math.sin(g) * size * 0.46; return [m[0] + u[0] * x + w[0] * y, m[1] + u[1] * x + w[1] * y, m[2] + u[2] * x + w[2] * y]; }), Array(7).fill(size * 0.16) as number[], 4);
  }
}
/** Row of iron pickets with leaf-shaped points, scrolls between the rails and a taller standard every couple of metres. */
export function pickets(b: MeshBuilder, r: Rng, x0: number, x1: number, h: number, z = 0): void {
  const n = Math.max(1, Math.round((x1 - x0) / 0.155)), L = x1 - x0; spike(b, 1.1).box((x0 + x1) / 2, 0.16, z, L, 0.05, 0.045).box((x0 + x1) / 2, h * 0.74, z, L, 0.05, 0.045);
  for (let i = 0; i <= n; i++) {
    const x = x0 + (L * i) / n, post = i % 13 === 0 || i === n, lost = !post && r() < 0.035, t = r() < 0.07 ? (r() - 0.5) * 0.2 : (r() - 0.5) * 0.012, H = post ? h * 1.16 : h; if (lost) continue;
    spike(b, post ? 1.25 : 1).beam([x, 0, z], [x, H * 0.86, z + t], post ? 0.05 : 0.026);
    b.lathe(x, z + t, post ? [[0.03, H * 0.84], [0.062, H * 0.87], [0.03, H * 0.9], [0.066, H * 0.96], [0.02, H * 1.06], [0, H * 1.16]] : [[0.012, H * 0.84], [0.04, H * 0.89], [0.024, H * 0.94], [0, H * 1.02]], 4, false);
    if (b.close && !post && i % 2) b.tube(Array.from({ length: 6 }, (_, k): V3 => { const g = (k / 5) * 4.4; return [x + 0.07 + Math.sin(g) * 0.05, h * 0.74 - 0.12 + Math.cos(g) * 0.075 * (1 - k * 0.09), z]; }), Array(6).fill(0.008) as number[], 4);
  }
}
