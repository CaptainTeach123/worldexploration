import type { MeshBuilder, V3 } from '@nocturne/engine/renderer/meshBuilder';
import { makeRng, noise2, range, type Rng } from '@tln/shared/math';

/** detail 1 is the near mesh, 0 the distant one. */
export function buildTree(b: MeshBuilder, kind: string, seed: number, detail: 0 | 1): void {
  const r = makeRng(seed);
  // Trunks darken towards the root, where moss and shade gather.
  b.grimeBase = -0.5;
  if (kind === 'pine') return pine(b, r, detail);
  if (kind === 'sapling') return sapling(b, r, detail);
  broadleaf(b, r, seed, detail, kind);
}

function broadleaf(b: MeshBuilder, r: Rng, seed: number, detail: number, kind: string): void {
  const old = kind === 'oldoak', dead = kind === 'dead', R = old ? 1.35 : dead ? 0.38 : 0.62, H = old ? 6.5 : dead ? 5.5 : range(r, 5.5, 7.5), sides = detail ? (old ? 14 : 10) : 6;
  const tips: { p: V3; d: V3; r: number }[] = [];
  const limb = (p: V3, dir: [number, number, number], len: number, rad: number, depth: number): void => {
    const n = detail ? 6 : 3, path: [number, number, number][] = [[...p]], radii = [rad], d = [...dir] as [number, number, number];
    let q: [number, number, number] = [...p];
    const wig = depth === 0 ? 0.16 : 0.42;
    for (let i = 1; i <= n; i++) {
      d[0] += (r() - 0.5) * wig; d[1] += (r() - 0.5) * wig * 0.7 + (depth > 0 ? 0.05 : 0); d[2] += (r() - 0.5) * wig;
      const l = Math.hypot(...d); q = [q[0] + (d[0] / l) * (len / n), q[1] + (d[1] / l) * (len / n), q[2] + (d[2] / l) * (len / n)];
      path.push([...q]); radii.push(rad * (1 - (i / n) * (depth === 0 ? 0.38 : 0.62)));
      const maxD = detail ? (old ? 3 : 2) : 1;
      if (depth < maxD && i > (depth === 0 ? n * 0.5 : 1)) {
        const k = depth === 0 ? (detail ? 3 : 4) : 1;
        for (let c = 0; c < k; c++) { const a = r() * 6.283, up = depth === 0 ? range(r, 0.15, 0.75) : range(r, -0.2, 0.7), s = depth === 0 ? 1 : 0.85; limb(q, [d[0] / l * 0.35 + Math.sin(a) * s, up, d[2] / l * 0.35 + Math.cos(a) * s], len * range(r, 0.5, 0.78) * (depth === 0 && old ? 1.15 : 1), radii[i] * range(r, 0.42, 0.66), depth + 1); }
      }
      if (depth >= 1 && i >= n - 2) tips.push({ p: [...q], d: [d[0] / l, d[1] / l, d[2] / l], r: radii[i] });
    }
    b.mat('bark', dead ? 0.75 : 0.95);
    b.tube(path, radii, Math.max(4, Math.round(sides * (depth === 0 ? 1 : 0.55))), { cap: true, lump: (i, k) => (depth === 0 ? 0.82 + 0.4 * noise2(k * 0.9, i * 0.5, seed) : 1) });
  };
  // Flared root plate.
  const roots = detail ? (old ? 10 : 6) : 0;
  for (let i = 0; i < roots; i++) { const a = (i / roots) * 6.283 + r() * 0.5, L = R * range(r, 2, old ? 4.4 : 3.2), s = Math.sin(a), c = Math.cos(a), w = (r() - 0.5) * 0.9; b.mat('bark', 0.85).tube([[s * R * 0.35, R * 1.7, c * R * 0.35], [s * R * 0.92, R * 0.75, c * R * 0.92], [s * L * 0.55 + c * w * 0.4, R * 0.2, c * L * 0.55 - s * w * 0.4], [s * L + c * w, -0.22, c * L - s * w]], [R * 0.5, R * 0.42, R * 0.24, R * 0.09], 6); }
  limb([0, -0.35, 0], [range(r, -0.16, 0.16), 1, range(r, -0.16, 0.16)], H, R, 0);
  if (dead) return;
  const step = 1, size = detail ? (old ? 2.0 : 1.6) : 2.7, centre: V3 = [0, H * 0.95, 0];
  let far = 1, topY = 1; for (const t of tips) { far = Math.max(far, Math.hypot(t.p[0], t.p[2])); topY = Math.max(topY, t.p[1]); }
  // Leaves near the trunk or low in the crown see less sky.
  const shade = (p: V3): number => 0.3 + 0.45 * Math.min(1, Math.hypot(p[0], p[2]) / far) + 0.4 * Math.max(0, (p[1] - H * 0.6) / (topY - H * 0.6));
  for (let i = 0; i < tips.length; i += step) { const t = tips[i], n = detail ? (old ? 3 : 4) : 2; for (let k = 0; k < n; k++) { const s = size * range(r, 0.75, 1.3); b.mat('leaf_oak', range(r, 0.7, 1.1) * shade(t.p)).card(t.p[0] + (r() - 0.5) * 1.3, t.p[1] - s * 0.35 + (r() - 0.5) * 1.1, t.p[2] + (r() - 0.5) * 1.3, s, s, r() * 6.283, range(r, -0.9, 0.9), centre, 0.35, 1); } }
  // Ivy climbing the trunk.
  if (detail && (old || r() < 0.5)) { const n = old ? 60 : 24; for (let i = 0; i < n; i++) { const a = r() * 6.283, y = r() * H * 0.85, rr = R * (1.02 - (y / H) * 0.32); b.mat('leaf_ivy', range(r, 0.5, 0.95)).card(Math.sin(a) * rr, y, Math.cos(a) * rr, 0.75, 0.75, a, range(r, -0.35, 0.05), [0, y, 0], 0, 0.12); } }
}

function pine(b: MeshBuilder, r: Rng, detail: number): void {
  const H = range(r, 13, 18), R = 0.36; b.mat('bark', 0.8).tube([[0, -0.3, 0], [0, H * 0.4, 0.05], [0.05, H, 0]], [R * 1.25, R * 0.8, 0.04], detail ? 8 : 5);
  if (detail) for (let i = 0; i < 9; i++) { const a = r() * 6.283, y = range(r, 1.6, H * 0.28); b.tube([[0, y, 0], [Math.sin(a) * 0.9, y - 0.1, Math.cos(a) * 0.9]], [0.05, 0.015], 4); }
  const tiers = detail ? 15 : 8; for (let i = 0; i < tiers; i++) { const t = i / tiers, y = H * (0.24 + t * 0.74), L = (1 - t) ** 0.8 * 3.6 + 0.6, n = detail ? 6 : 4; for (let k = 0; k < n; k++) { const a = (k / n) * 6.283 + i * 1.1 + r() * 0.5; b.mat('leaf_pine', 0.55 + t * 0.45 + r() * 0.12).card(0, y, 0, L * 0.85, L, a, 1.75 + r() * 0.25, [0, y - 2, 0], 0, 0.7); } }
  b.mat('leaf_pine', 1).card(0, H - 1, 0, 1, 1.7, 0, 0, [0, H - 3, 0], 0, 0.6).card(0, H - 1, 0, 1, 1.7, 1.57, 0, [0, H - 3, 0], 0, 0.6);
}
function sapling(b: MeshBuilder, r: Rng, detail: number): void {
  const n = detail ? 5 : 2; for (let i = 0; i < n; i++) { const a = r() * 6.283, h = range(r, 1.6, 3.2), x = Math.sin(a) * 0.5, z = Math.cos(a) * 0.5; b.mat('bark', 0.8).tube([[x * 0.2, -0.1, z * 0.2], [x, h * 0.55, z], [x * 1.6, h, z * 1.6]], [0.045, 0.03, 0.008], 4); for (let k = 0; k < (detail ? 4 : 2); k++) b.mat('leaf_oak', range(r, 0.6, 1)).card(x * (1 + k * 0.18), h * (0.4 + k * 0.17), z * (1 + k * 0.18), 1.15, 1.15, r() * 6, range(r, -0.6, 0.6), [0, h * 0.4, 0], 0.2, 0.9); }
}

/** Undergrowth tufts, instanced around the player. */
export function buildTuft(b: MeshBuilder, kind: 'grass' | 'fern' | 'ivy'): void {
  if (kind === 'grass') for (let i = 0; i < 3; i++) b.mat('leaf_grass', 0.95).card(0, -0.05, 0, 0.95, 0.62, (i * Math.PI) / 3, 0, [0, -1.2, 0], 0, 1);
  else if (kind === 'fern') for (let i = 0; i < 7; i++) { const a = (i / 7) * 6.283; b.mat('leaf_fern', 0.55 + (i % 3) * 0.14).card(Math.sin(a) * 0.05, 0.02, Math.cos(a) * 0.05, 0.5, 0.95, a, 0.7 + (i % 3) * 0.24, [0, -0.8, 0], 0, 0.8); }
  else for (let i = 0; i < 5; i++) b.mat('leaf_ivy', 0.8).card((i % 3) * 0.25 - 0.25, 0.02, (i % 2) * 0.3 - 0.15, 0.7, 0.7, i * 1.3, 1.25, [0, -1, 0], 0, 0.2);
}
