import type { MeshBuilder } from '@nocturne/engine/renderer/meshBuilder';
import type { Rng } from '@tln/shared/math';

/** Plants that only a farmer notices. Returns false when `sub` is something else. */
export function buildForagePlant(b: MeshBuilder, sub: string, r: Rng): boolean {
  if (sub === 'mushroom') {
    for (let i = 0; i < 6; i++) { const x = (r() - 0.5) * 0.5, z = (r() - 0.5) * 0.5, s = 0.55 + r() * 0.75; b.mat('wax', 0.9).tint(0.62, 0.52, 0.38).lathe(x, z, [[0.032 * s, 0], [0.024 * s, 0.05 * s], [0.02 * s, 0.1 * s]], 9); b.mat('leather', 0.9).tint(0.62, 0.36, 0.18).lathe(x, z, [[0.012 * s, 0.092 * s], [0.07 * s, 0.09 * s], [0.074 * s, 0.108 * s], [0.055 * s, 0.14 * s], [0.026 * s, 0.158 * s], [0, 0.162 * s]], 14); }
  } else if (sub === 'berries') {
    for (let i = 0; i < 9; i++) b.mat('leaf_ivy', 0.8).card((r() - 0.5) * 0.9, 0, (r() - 0.5) * 0.9, 0.7, 0.75, r() * 6, 0.35, [0, -0.3, 0], 0, 0.7);
    b.mat('cloth'); for (let i = 0; i < 46; i++) { const y = 0.15 + r() * 0.5, x = (r() - 0.5) * 0.9, z = (r() - 0.5) * 0.9, ripe = r() < 0.7; b.tint(ripe ? 0.05 : 0.4, ripe ? 0.02 : 0.03, ripe ? 0.07 : 0.05).lathe(x, z, [[0, y], [0.016, y + 0.012], [0.013, y + 0.026], [0, y + 0.034]], 6); }
  } else if (sub === 'turnip') {
    for (let i = 0; i < 3; i++) { const x = (r() - 0.5) * 0.6, z = (r() - 0.5) * 0.6; b.mat('wax', 0.9).tint(0.6, 0.5, 0.5).lathe(x, z, [[0.075, -0.02], [0.07, 0.03], [0.045, 0.06], [0, 0.066]], 12); for (let k = 0; k < 5; k++) b.mat('leaf_fern', 0.9).card(x, 0.03, z, 0.2, 0.42, k * 1.26 + r(), 0.45, [0, 0, 0], 0, 0.5); }
  } else if (sub === 'yarrow') {
    for (let i = 0; i < 9; i++) {
      const x = (r() - 0.5) * 0.55, z = (r() - 0.5) * 0.55, h = 0.4 + r() * 0.3, lx = (r() - 0.5) * 0.1, lz = (r() - 0.5) * 0.1; b.mat('leaf_fern', 0.8).card(x, 0, z, 0.2, 0.3, r() * 6, 0.4, [0, 0, 0], 0, 0.4);
      b.mat('timber', 0.8).tint(0.35, 0.42, 0.2).tube([[x, 0, z], [x + lx * 0.4, h * 0.5, z + lz * 0.4], [x + lx, h, z + lz]], [0.004, 0.004, 0.003], 4);
      b.mat('wax', 0.8).tint(0.8, 0.78, 0.7); for (let k = 0; k < 16; k++) { const a = r() * 6.28, q = Math.sqrt(r()) * 0.07; b.lathe(x + lx + Math.sin(a) * q, z + lz + Math.cos(a) * q, [[0, h - q * 0.15], [0.01, h + 0.006 - q * 0.15], [0, h + 0.012 - q * 0.15]], 5); }
    }
  } else return false;
  return true;
}
