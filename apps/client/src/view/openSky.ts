import { CHUNK, type Collider } from '@tln/game/world/types';

const CELL = 1.25, REACH = 34, STEPS = [1.4, 3, 5.5, 9.5, 16, 26], AZ = 8;
const DIRS = Array.from({ length: AZ }, (_, i) => [Math.cos(((i + 0.5) / AZ) * Math.PI * 2), Math.sin(((i + 0.5) / AZ) * Math.PI * 2)] as const);

/**
 * Heights of everything solid around one chunk, on a coarse grid. Marching across it towards eight points
 * of the compass tells how much sky a wall or a paving stone can see, which is what makes a lane darker than a square.
 */
export class OpenSky {
  private readonly n = Math.ceil((CHUNK + REACH * 2) / CELL);
  private readonly top = new Float32Array(this.n * this.n).fill(-1e6);
  constructor(private readonly x0: number, private readonly z0: number, solids: readonly Collider[]) {
    this.x0 -= REACH; this.z0 -= REACH;
    for (const c of solids) {
      if (c.t !== 'box' || c.hy < 1.2) { if (c.t !== 'cyl' || c.r < 2) continue; }
      const hx = c.t === 'box' ? c.hx : c.r, hz = c.t === 'box' ? c.hz : c.r, hy = c.t === 'box' ? c.hy : c.hh, yaw = c.t === 'box' ? c.yaw : 0, s = Math.sin(yaw), k = Math.cos(yaw), R = Math.hypot(hx, hz);
      // Colliders of tall houses end below the eaves, so their roofs are added here.
      const h = c.y + hy + (hy > 4 && Math.min(hx, hz) > 2 ? 2 : 0);
      const i0 = Math.max(0, Math.floor((c.x - R - this.x0) / CELL)), i1 = Math.min(this.n - 1, Math.ceil((c.x + R - this.x0) / CELL)), j0 = Math.max(0, Math.floor((c.z - R - this.z0) / CELL)), j1 = Math.min(this.n - 1, Math.ceil((c.z + R - this.z0) / CELL));
      for (let j = j0; j <= j1; j++) for (let i = i0; i <= i1; i++) {
        const dx = this.x0 + (i + 0.5) * CELL - c.x, dz = this.z0 + (j + 0.5) * CELL - c.z, g = j * this.n + i;
        if (Math.abs(dx * k - dz * s) < Math.max(hx, CELL * 0.5) && Math.abs(dx * s + dz * k) < Math.max(hz, CELL * 0.5) && h > this.top[g]) this.top[g] = h;
      }
    }
  }
  private at(x: number, z: number): number { const i = Math.floor((x - this.x0) / CELL), j = Math.floor((z - this.z0) / CELL); return i < 0 || j < 0 || i >= this.n || j >= this.n ? -1e6 : this.top[j * this.n + i]; }

  /** Share of the sky, 0..1, weighted by the direction that the surface faces. */
  see(x: number, y: number, z: number, nx: number, ny: number, nz: number): number {
    const flat = Math.hypot(nx, nz), sx = x + nx * 0.9, sz = z + nz * 0.9, sy = y + Math.max(0, ny) * 0.2;
    let sum = 0, all = 0;
    for (const [ax, az] of DIRS) {
      const w = Math.max(0.03, nx * ax + nz * az) * flat + Math.max(0.05, ny);
      let s = 0;
      for (const d of STEPS) { const h = (this.at(sx + ax * d, sz + az * d) - sy) / d; if (h > s) s = h; }
      sum += w / (1 + s * s); all += w;
    }
    // Recesses, arcades and rooms have something solid right above or in front.
    return (sum / all) * (this.at(sx, sz) > sy + 0.6 ? 0.5 : 1);
  }
}
