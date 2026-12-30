import * as THREE from 'three/webgpu';
import type { Quality } from '@nocturne/engine/renderer/quality';
import { clamp, hash2 } from '@tln/shared/math';
import { CHUNK, type Placement } from '@tln/game/world/types';
import type { WorldMap } from '@tln/game/world/worldMap';
import type { GeometryPool } from './geometry';
import { TILES, type Library } from './library';

const VARIANTS: Record<string, number> = { oak: 3, oldoak: 2, pine: 2, dead: 2, sapling: 2, rock: 3 };
export const isFlora = (kind: string): boolean => kind in VARIANTS;

/** One prototype at one level of detail, drawn many times. Each material part is an InstancedMesh. */
class Pool {
  readonly meshes: THREE.InstancedMesh[] = [];
  n = 0;
  constructor(readonly cap: number) {}
  put(m: THREE.Matrix4): void { if (this.n < this.cap) { for (const q of this.meshes) q.setMatrixAt(this.n, m); this.n++; } }
  commit(): void { for (const q of this.meshes) { q.count = this.n; q.visible = this.n > 0; q.instanceMatrix.needsUpdate = true; } }
}

/** Trees, rocks and undergrowth, re-bucketed by distance as the camera moves. */
export class Flora {
  private readonly pools = new Map<string, Pool>();
  private readonly last = new THREE.Vector3(1e9, 0, 0);
  private readonly lastG = new THREE.Vector3(1e9, 0, 0);
  private readonly m = new THREE.Matrix4();
  private readonly q = new THREE.Quaternion();
  private readonly s = new THREE.Vector3();
  private readonly p = new THREE.Vector3();
  private readonly up = new THREE.Vector3(0, 1, 0);
  private readonly tufts = new Map<number, Float32Array | null>();

  constructor(private readonly scene: THREE.Object3D, private readonly map: WorldMap, private readonly lib: Library, private readonly geo: GeometryPool, private readonly quality: Quality) {}

  async load(): Promise<void> {
    const make = async (key: string, kind: string, seed: number, detail: 0 | 1, cap: number, cast: boolean): Promise<void> => {
      const pool = new Pool(cap), parts = await this.geo.request({ t: 'proto', kind, seed, detail, tiles: TILES });
      for (const g of parts) {
        const im = new THREE.InstancedMesh(g.geo, this.lib.get(g.mat), cap);
        im.frustumCulled = false; im.castShadow = cast; im.receiveShadow = true; im.count = 0; im.visible = false; im.name = key;
        pool.meshes.push(im); this.scene.add(im);
      }
      this.pools.set(key, pool);
    };
    const jobs: Promise<void>[] = [];
    for (const [k, n] of Object.entries(VARIANTS)) for (let v = 0; v < n; v++) for (const d of [0, 1] as const) jobs.push(make(`${k}${v}${d}`, k, 1000 + v * 77 + k.length * 13, d, d ? 260 : k === 'oldoak' ? 60 : 2200, d === 1));
    for (const t of ['grass', 'fern', 'ivy']) jobs.push(make(`tuft_${t}`, `tuft_${t}`, 1, 1, 5000, false));
    await Promise.all(jobs);
  }

  update(c: THREE.Vector3, force = false): void {
    if (force || Math.hypot(c.x - this.last.x, c.z - this.last.z) > 5) { this.last.copy(c); this.trees(c); }
    if (force || Math.hypot(c.x - this.lastG.x, c.z - this.lastG.z) > 2.5) { this.lastG.copy(c); this.ground(c); }
  }
  private trees(c: THREE.Vector3): void {
    for (const [k, p] of this.pools) if (!k.startsWith('tuft')) p.n = 0;
    const R = this.quality.treeRadius, D = this.quality.treeDetail, n = Math.ceil(R / CHUNK), cx = Math.floor(c.x / CHUNK), cz = Math.floor(c.z / CHUNK);
    const put = (t: Placement): void => {
      const d = Math.hypot(t.x - c.x, t.z - c.z);
      if (d > R) return;
      const v = t.seed % VARIANTS[t.kind], pool = this.pools.get(`${t.kind}${v}${d < D * (t.kind === 'oldoak' ? 1.8 : 1) ? 1 : 0}`);
      if (!pool) return;
      // Shrink into the ground near the limit, so that trees never pop.
      const k = t.scale * (1 - 0.6 * clamp((d - R * 0.88) / (R * 0.12)));
      pool.put(this.m.compose(this.p.set(t.x, t.y, t.z), this.q.setFromAxisAngle(this.up, t.yaw), this.s.set(k, k * (0.9 + ((t.seed >> 5) % 20) / 80), k)));
    };
    for (let i = -n; i <= n; i++) for (let j = -n; j <= n; j++) {
      if (Math.hypot(Math.max(0, Math.abs(i) - 1), Math.max(0, Math.abs(j) - 1)) * CHUNK > R) continue;
      for (const t of this.map.scatter(cx + i, cz + j)) put(t);
      for (const t of this.map.fixedIn(cx + i, cz + j)) if (isFlora(t.kind)) put(t);
    }
    for (const [k, p] of this.pools) if (!k.startsWith('tuft')) p.commit();
  }
  /** Undergrowth cell: x, y, z, yaw, scale, type. Null where nothing grows. */
  private tuft(ix: number, iz: number, C: number): Float32Array | null {
    const k = ix * 262144 + iz, hit = this.tufts.get(k);
    if (hit !== undefined) return hit;
    const x = (ix + hash2(ix, iz, 1)) * C, z = (iz + hash2(ix, iz, 2)) * C, t = this.map.terrain;
    let out: Float32Array | null = null;
    const rd = t.road.nearest(x, z), f = this.map.forest(x, z), roll = hash2(ix, iz, 3);
    const inside = Math.hypot(x, z) < 121 || Math.hypot(x - t.abbey.x, z - t.abbey.z) < 34, yard = x > 24 && x < 54 && z > 32 && z < 78;
    if ((!inside || yard) && !(rd && rd.d < 2.7 + roll) && t.riverDist(x, z) > 8 && t.slope(x, z) < 0.9) {
      const verge = rd ? clamp(1 - (rd.d - 3) / 9) : 0, type = hash2(ix, iz, 4) < 0.16 + f * 0.62 ? (hash2(ix, iz, 5) < 0.75 ? 1 : 2) : 0;
      if (roll < 0.5 + verge * 0.4) out = new Float32Array([x, t.height(x, z), z, roll * 40, 0.65 + hash2(ix, iz, 6) * 0.85, type]);
    }
    if (this.tufts.size > 60000) this.tufts.clear();
    this.tufts.set(k, out);
    return out;
  }
  private ground(c: THREE.Vector3): void {
    const R = this.quality.grassRadius, C = 0.98 / Math.sqrt(this.quality.grassDensity), n = Math.ceil(R / C), cx = Math.floor(c.x / C), cz = Math.floor(c.z / C), pools = ['grass', 'fern', 'ivy'].map((t) => this.pools.get(`tuft_${t}`));
    if (!pools[0]) return;
    for (const p of pools) p!.n = 0;
    for (let i = -n; i <= n; i++) for (let j = -n; j <= n; j++) {
      const d = Math.hypot(i, j) * C;
      if (d > R) continue;
      const g = this.tuft(cx + i, cz + j, C);
      if (!g) continue;
      const s = g[4] * (1 - clamp((d - R * 0.7) / (R * 0.3)));
      if (s > 0.08) pools[g[5]]!.put(this.m.compose(this.p.set(g[0], g[1], g[2]), this.q.setFromAxisAngle(this.up, g[3]), this.s.setScalar(s)));
    }
    for (const p of pools) p!.commit();
  }
  counts(): Record<string, number> { return Object.fromEntries([...this.pools].map(([k, p]) => [k, p.n])); }
}
