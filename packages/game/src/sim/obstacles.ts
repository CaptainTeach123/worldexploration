import type { WorldMap } from '../world/worldMap';
import { CHUNK, type Collider } from '../world/types';

/** Cheap 2D obstacle queries for creatures, townsfolk and path-finding. */
export class Obstacles {
  private readonly cells = new Map<number, Collider[]>();
  private static readonly C = 8;
  constructor(private readonly map: WorldMap) {}
  private cell(ix: number, iz: number): Collider[] {
    const k = ix * 65537 + iz, hit = this.cells.get(k);
    if (hit) return hit;
    const C = Obstacles.C, x0 = ix * C, z0 = iz * C, out: Collider[] = [];
    const cx0 = Math.floor((x0 - 26) / CHUNK), cx1 = Math.floor((x0 + C + 26) / CHUNK), cz0 = Math.floor((z0 - 26) / CHUNK), cz1 = Math.floor((z0 + C + 26) / CHUNK);
    for (let cx = cx0; cx <= cx1; cx++) for (let cz = cz0; cz <= cz1; cz++) for (const c of this.map.colliders(cx, cz)) {
      const r = (c.t === 'cyl' ? c.r : Math.hypot(c.hx, c.hz)) + 2.5;
      if (c.x + r > x0 && c.x - r < x0 + C && c.z + r > z0 && c.z - r < z0 + C && !this.isFloor(c)) out.push(c);
    }
    if (this.cells.size > 6000) this.cells.clear();
    this.cells.set(k, out);
    return out;
  }
  private isFloor(c: Collider): boolean { return c.t === 'box' && c.hy < 0.4 && c.hz > 10; }

  blocked(x: number, z: number, r: number): boolean {
    for (const c of this.cell(Math.floor(x / Obstacles.C), Math.floor(z / Obstacles.C))) {
      if (c.t === 'cyl') { if ((x - c.x) ** 2 + (z - c.z) ** 2 < (c.r + r) ** 2) return true; continue; }
      const s = Math.sin(c.yaw), k = Math.cos(c.yaw), dx = x - c.x, dz = z - c.z;
      if (Math.abs(dx * k - dz * s) < c.hx + r && Math.abs(dx * s + dz * k) < c.hz + r) return true;
    }
    return this.map.terrain.riverDist(x, z) < 8 && !this.onBridge(x, z);
  }
  onBridge(x: number, z: number): boolean {
    const b = this.map.terrain.bridge, s = Math.sin(b.yaw), c = Math.cos(b.yaw), dx = x - b.x, dz = z - b.z;
    return Math.abs(dx * c - dz * s) < 3.6 && Math.abs(dx * s + dz * c) < 24;
  }
  ground(x: number, z: number): number { return this.onBridge(x, z) ? this.map.terrain.bridge.y : this.map.height(x, z); }
  /** Line of sight against trunks and walls. */
  clear(ax: number, az: number, bx: number, bz: number): boolean {
    const d = Math.hypot(bx - ax, bz - az), n = Math.ceil(d / 1.2);
    for (let i = 1; i < n; i++) if (this.blocked(ax + (bx - ax) * i / n, az + (bz - az) * i / n, 0)) return false;
    return true;
  }
}
