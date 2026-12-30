import * as THREE from 'three/webgpu';
import type { Quality } from '@nocturne/engine/renderer/quality';
import { clamp, hash2, noise2, smoothstep } from '@tln/shared/math';
import { CHUNK, type Placement } from '@tln/game/world/types';
import type { WorldMap } from '@tln/game/world/worldMap';
import type { GeometryPool } from './geometry';
import { TILES, type Library } from './library';
import { TUFTS } from '../kit/trees';

const VARIANTS: Record<string, number> = { oak: 4, oldoak: 2, pine: 3, dead: 3, sapling: 2, rock: 4 };
export const isFlora = (kind: string): boolean => kind in VARIANTS;
/** Distant trees are split by compass direction, so that those behind the camera are culled. */
const SECTORS = 4;
type Rgb = readonly [number, number, number];
/** Leaf tints of individual trees: most are dull green, some have turned. */
const TURN: Record<string, readonly Rgb[]> = {
  oak: [[0.86, 0.94, 0.92], [0.72, 0.8, 0.82], [0.94, 0.96, 0.86], [1.08, 0.95, 0.74], [0.78, 0.87, 0.86], [1.12, 0.82, 0.66], [0.84, 0.88, 0.8]], pine: [[1, 1, 1], [0.84, 0.92, 0.96], [1.08, 1.05, 0.9], [0.92, 0.96, 0.9]],
  sapling: [[0.85, 0.92, 0.86], [1.1, 0.94, 0.74], [1.15, 0.8, 0.62]], fern: [[0.8, 0.88, 0.84], [0.68, 0.78, 0.78], [0.9, 0.9, 0.78], [1.12, 0.86, 0.64]], grass: [[0.76, 0.82, 0.78], [0.9, 0.88, 0.76], [1, 0.9, 0.74], [0.68, 0.76, 0.74]], bramble: [[0.8, 0.88, 0.84], [0.95, 0.88, 0.76], [0.66, 0.76, 0.76]], other: [[1, 1, 1], [0.85, 0.88, 0.86], [1.12, 1.06, 0.94]],
};
const WHITE: Rgb = [1, 1, 1];

/** One prototype at one level of detail, drawn many times. Each material part is an InstancedMesh, and all parts share one set of matrices. */
class Pool {
  readonly meshes: THREE.InstancedMesh[] = [];
  n = 0;
  private readonly box = new THREE.Box3();
  private readonly v = new THREE.Vector3();
  constructor(readonly cap: number, private readonly margin: number) {}
  /** Tint reaches leaves only. Wood takes its brightness. */
  put(m: THREE.Matrix4, tint: Rgb = WHITE): void {
    if (this.n >= this.cap || !this.meshes.length) return;
    this.meshes[0].setMatrixAt(this.n, m); this.box.expandByPoint(this.v.setFromMatrixPosition(m));
    const y = 0.4 + 0.2 * (tint[0] + tint[1] + tint[2]);
    for (const q of this.meshes) { const a = q.instanceColor!.array as Float32Array, i = this.n * 3, leaf = q.userData.leaf as boolean; a[i] = leaf ? tint[0] : y; a[i + 1] = leaf ? tint[1] : y; a[i + 2] = leaf ? tint[2] : y; }
    this.n++;
  }
  begin(): void { this.n = 0; this.box.makeEmpty(); }
  commit(): void {
    for (const q of this.meshes) {
      q.count = this.n; q.visible = this.n > 0; if (!this.n) continue;
      this.box.getBoundingSphere(q.boundingSphere!); q.boundingSphere!.radius += this.margin;
      for (const [a, k] of [[q.instanceMatrix, 16], [q.instanceColor!, 3]] as const) { a.clearUpdateRanges(); a.addUpdateRange(0, this.n * k); a.needsUpdate = true; }
    }
  }
}

/** Trees, rocks and undergrowth, re-bucketed by distance as the camera moves. */
export class Flora {
  private readonly pools = new Map<string, Pool>();
  private readonly last = new THREE.Vector3(1e9, 0, 0);
  private readonly lastG = new THREE.Vector3(1e9, 0, 0);
  private readonly m = new THREE.Matrix4();
  private readonly q = new THREE.Quaternion();
  private readonly q2 = new THREE.Quaternion();
  private readonly s = new THREE.Vector3();
  private readonly p = new THREE.Vector3();
  private readonly nv = new THREE.Vector3();
  private readonly up = new THREE.Vector3(0, 1, 0);
  private readonly tufts = new Map<number, Plant | null>();
  private readonly cover = new Map<number, Plant | null>();
  private readonly skirts = new Map<number, Plant[]>();

  constructor(private readonly scene: THREE.Object3D, private readonly map: WorldMap, private readonly lib: Library, private readonly geo: GeometryPool, private readonly quality: Quality) {}
  /** How many of n individuals this preset draws. Every individual costs draw calls, so low keeps fewer. */
  private kinds(n: number, tuft = false): number { return this.quality.grassDensity < 0.5 ? Math.min(n, tuft ? 1 : 2) : n; }

  async load(): Promise<void> {
    const make = async (keys: string[], kind: string, seed: number, detail: number, cap: number, cast: boolean, margin: number): Promise<void> => {
      const parts = await this.geo.request({ t: 'proto', kind, seed, detail, tiles: TILES });
      for (const key of keys) {
        const pool = new Pool(cap, margin); let first: THREE.InstancedMesh | null = null;
        for (const g of parts) {
          const im: THREE.InstancedMesh = new THREE.InstancedMesh(g.geo, this.lib.get(g.mat, true), first ? 1 : cap);
          if (first) im.instanceMatrix = first.instanceMatrix; first ??= im;
          im.instanceColor = new THREE.InstancedBufferAttribute(new Float32Array(cap * 3).fill(1), 3); im.boundingSphere = new THREE.Sphere();
          im.userData.leaf = g.mat.startsWith('leaf_'); im.castShadow = cast && g.mat !== 'leaf_beard' && g.mat !== 'leaf_ivy' && g.mat !== 'plaster' && g.mat !== 'timber'; im.receiveShadow = true; im.count = 0; im.visible = false; im.name = key;
          pool.meshes.push(im); this.scene.add(im);
        }
        this.pools.set(key, pool);
      }
    };
    const jobs: Promise<void>[] = [], tall = this.quality.ao;
    for (const [k, n] of Object.entries(VARIANTS)) for (let v = 0; v < this.kinds(n); v++) for (const d of k === 'sapling' || k === 'rock' ? [0, 1, 2] : [0, 1, 2, 3]) jobs.push(make(d < 2 ? [`${k}${v}:${d}`] : Array.from({ length: SECTORS }, (_, s) => `${k}${v}:${d}:${s}`), k, 1000 + v * 77 + k.length, d, k === 'oldoak' ? 40 : d < 2 ? [60, 200][d] : 1100, d < 2, k === 'pine' ? 24 : 17));
    // Undergrowth casts shadows only close to the camera, and only where the budget allows.
    for (const [k, t] of Object.entries(TUFTS)) for (let v = 0; v < this.kinds(t.n, true); v++) for (const d of t.near ? [0] : [0, 1]) jobs.push(make([`tuft_${k}${v}:${d}`], `tuft_${k}`, v + 1, d, d ? 1600 : 900, tall && !d && ['fern', 'grass', 'bramble', 'seedling', 'stump', 'log'].includes(k), 2.5));
    await Promise.all(jobs);
  }

  update(c: THREE.Vector3, force = false): void {
    if (force || Math.hypot(c.x - this.last.x, c.z - this.last.z) > 4) { this.last.copy(c); this.trees(c); }
    if (force || Math.hypot(c.x - this.lastG.x, c.z - this.lastG.z) > 2) { this.lastG.copy(c); this.ground(c); }
  }
  /** Every tree or rock within R, from chunks and from settlements. */
  private *around(c: THREE.Vector3, R: number): Generator<Placement> {
    const n = Math.ceil(R / CHUNK), cx = Math.floor(c.x / CHUNK), cz = Math.floor(c.z / CHUNK);
    for (let i = -n; i <= n; i++) for (let j = -n; j <= n; j++) {
      if (Math.hypot(Math.max(0, Math.abs(i) - 1), Math.max(0, Math.abs(j) - 1)) * CHUNK > R) continue;
      yield* this.map.scatter(cx + i, cz + j);
      for (const t of this.map.fixedIn(cx + i, cz + j)) if (isFlora(t.kind)) yield t;
    }
  }
  private trees(c: THREE.Vector3): void {
    for (const [k, p] of this.pools) if (!k.startsWith('tuft')) p.begin();
    const R = this.quality.treeRadius, D = this.quality.treeDetail;
    for (const t of this.around(c, R)) {
      const d = Math.hypot(t.x - c.x, t.z - c.z);
      if (d > R) continue;
      const big = t.kind === 'oldoak' ? 1.8 : 1, lod = d < D * 0.42 * big ? 0 : d < D * big ? 1 : d < D * 2.7 * big ? 2 : 3, sector = Math.floor(((Math.atan2(t.x - c.x, t.z - c.z) + Math.PI) / (Math.PI * 2)) * SECTORS) % SECTORS;
      const pool = this.pools.get(`${t.kind}${t.seed % this.kinds(VARIANTS[t.kind])}:${lod}${lod > 1 ? `:${sector}` : ''}`);
      if (!pool) continue;
      // Shrink into the ground near the limit, so that trees never pop.
      const k = t.scale * (1 - 0.6 * clamp((d - R * 0.88) / (R * 0.12))), tints = TURN[t.kind === 'oldoak' ? 'oak' : t.kind] ?? TURN.other;
      pool.put(this.m.compose(this.p.set(t.x, t.y, t.z), this.q.setFromAxisAngle(this.up, t.yaw), this.s.set(k, k * (0.9 + ((t.seed >> 5) % 20) / 80), k)), tints[(t.seed >> 9) % tints.length]);
    }
    for (const [k, p] of this.pools) if (!k.startsWith('tuft')) p.commit();
  }

  private plant(kind: string, x: number, z: number, roll: number, scale: number): Plant {
    const t = this.map.terrain, y = t.height(x, z), e = 0.5, tints = TURN[kind] ?? TURN.other, i = Math.floor(roll * 9973);
    return { key: `tuft_${kind}${i % this.kinds(TUFTS[kind].n, true)}`, near: !!TUFTS[kind].near, x, y, z, yaw: roll * 40, s: scale, nx: TUFTS[kind].flat ? (t.height(x - e, z) - t.height(x + e, z)) / (2 * e) : 0, nz: TUFTS[kind].flat ? (t.height(x, z - e) - t.height(x, z + e)) / (2 * e) : 0, tint: tints[(i >> 3) % tints.length] };
  }
  /** Whether wild plants may grow here, and how close the road is (0..1). */
  private wild(x: number, z: number, edge: number): number | null {
    const t = this.map.terrain, rd = t.road.nearest(x, z), inside = Math.hypot(x, z) < 121 || Math.hypot(x - t.abbey.x, z - t.abbey.z) < 34, yard = x > 24 && x < 54 && z > 32 && z < 78;
    if ((inside && !yard) || (rd && rd.d < edge) || t.riverDist(x, z) <= 8 || t.slope(x, z) >= 0.9) return null;
    return rd ? clamp(1 - (rd.d - 3) / 9) : 0;
  }
  /** Tall undergrowth. Slow noise gathers each kind into drifts and leaves clearings between them. */
  private tuft(ix: number, iz: number, C: number): Plant | null {
    const k = ix * 262144 + iz, hit = this.tufts.get(k);
    if (hit !== undefined) return hit;
    const x = (ix + hash2(ix, iz, 1)) * C, z = (iz + hash2(ix, iz, 2)) * C, roll = hash2(ix, iz, 3), pick = hash2(ix, iz, 4), verge = this.wild(x, z, 2.7 + roll);
    let out: Plant | null = null;
    if (verge !== null) {
      const f = this.map.forest(x, z), a = noise2(x / 6.5, z / 6.5, 31), b = noise2(x / 9, z / 9, 47), d = noise2(x / 3.2, z / 3.2, 59), sc = 0.7 + hash2(ix, iz, 6) * 0.65;
      const fern = smoothstep(0.5, 0.78, a + (d - 0.5) * 0.35) * f, bramble = smoothstep(0.6, 0.76, b) * (0.35 + f), grass = Math.max(verge * 0.75, 0.62 - f * 0.55) * smoothstep(0.2, 0.55, d + verge * 0.4);
      if (pick < fern * 0.62) out = this.plant('fern', x, z, roll, sc * (0.6 + a * 0.5));
      else if (pick < fern * 0.62 + bramble * 0.27 * smoothstep(0.25, 0.5, d)) out = this.plant('bramble', x, z, roll, sc * (0.45 + b * 0.35 + hash2(ix, iz, 9) * 0.35));
      else if (pick < fern * 0.62 + bramble * 0.27 * smoothstep(0.25, 0.5, d) + grass) out = this.plant('grass', x, z, roll, sc * 1.05);
      else if (pick > 0.985 - f * 0.015) out = this.plant('seedling', x, z, roll, sc * 1.15);
      else if (pick > 0.9 - f * 0.05 && b < 0.45) out = this.plant('ivy', x, z, roll, sc);
      // Logs are up to 4 m long, so they start well clear of the road.
      else if (pick > 0.87 && f > 0.3 && roll < 0.1 && this.wild(x, z, 6.5) !== null) out = this.plant(roll < 0.055 ? 'log' : 'stump', x, z, hash2(ix, iz, 8), 0.8 + pick * 0.3);
    }
    if (this.tufts.size > 60000) this.tufts.clear();
    this.tufts.set(k, out);
    return out;
  }
  /** What lies on the ground between the taller plants: seen only from nearby. */
  private litter(ix: number, iz: number, C: number): Plant | null {
    const k = ix * 262144 + iz, hit = this.cover.get(k);
    if (hit !== undefined) return hit;
    const x = (ix + hash2(ix, iz, 11)) * C, z = (iz + hash2(ix, iz, 12)) * C, roll = hash2(ix, iz, 13), pick = hash2(ix, iz, 14), verge = this.wild(x, z, 2.2 + roll);
    let out: Plant | null = null;
    if (verge !== null) {
      const f = this.map.forest(x, z), m = noise2(x / 4, z / 4, 71), lit = clamp(f * 1.1) * 0.5, sc = 0.6 + hash2(ix, iz, 16) * 0.7;
      if (pick < lit) out = this.plant('litter', x, z, roll, sc);
      else if (pick < lit + 0.2) out = this.plant('grass', x, z, roll, sc * (0.32 + (1 - f) * 0.25));
      else if (pick < lit + 0.26) out = this.plant('stick', x, z, roll, sc);
      else if (pick < lit + 0.3) out = this.plant('stone', x, z, roll, sc);
      else if (pick < lit + 0.3 + smoothstep(0.5, 0.75, m) * 0.16) out = this.plant('cushion', x, z, roll, sc);
      else if (pick > 0.985) out = this.plant('shroom', x, z, roll, 0.9 + sc * 0.5);
    }
    if (this.cover.size > 30000) this.cover.clear();
    this.cover.set(k, out);
    return out;
  }
  /** Leaves drifted against a trunk, with moss, ferns and mushrooms between its roots. */
  private skirt(t: Placement): Plant[] {
    const id = Math.floor(t.x * 8) * 1048576 + Math.floor(t.z * 8), hit = this.skirts.get(id);
    if (hit) return hit;
    const out: Plant[] = [], R = ({ oak: 0.75, oldoak: 1.6, pine: 0.45, dead: 0.5, rock: 1.15 } as Record<string, number>)[t.kind];
    if (R) for (let i = 0, n = t.kind === 'oldoak' ? 22 : 10; i < n; i++) {
      const h = (s: number): number => hash2(t.seed & 0xffffff, i, s), a = h(1) * 6.283, d = R * t.scale * (1.15 + h(2) * 1.1), x = t.x + Math.sin(a) * d, z = t.z + Math.cos(a) * d, q = h(3);
      if (this.wild(x, z, 3.2) === null) continue;
      out.push(q < 0.45 ? this.plant('litter', x, z, h(4), 0.75 + h(5) * 0.6) : q < 0.62 ? this.plant('cushion', x, z, h(4), 0.8 + h(5) * 0.7) : q < 0.76 ? this.plant('fern', x, z, h(4), 0.45 + h(5) * 0.45) : q < 0.85 ? this.plant('grass', x, z, h(4), 0.5 + h(5) * 0.4) : q < 0.93 ? this.plant('shroom', x, z, h(4), 1 + h(5)) : this.plant('stick', x, z, h(4), 0.7 + h(5) * 0.5));
    }
    if (this.skirts.size > 4000) this.skirts.clear();
    this.skirts.set(id, out);
    return out;
  }
  private ground(c: THREE.Vector3): void {
    const Q = this.quality, R = Q.grassRadius, near = R * 0.36, small = R * 0.42;
    for (const [k, p] of this.pools) if (k.startsWith('tuft')) p.begin();
    const put = (g: Plant, reach: number): void => {
      const d = Math.hypot(g.x - c.x, g.z - c.z), s = g.s * (1 - clamp((d - reach * 0.7) / (reach * 0.3)));
      if (s < 0.08) return;
      this.q.setFromAxisAngle(this.up, g.yaw); if (g.nx || g.nz) this.q.premultiply(this.q2.setFromUnitVectors(this.up, this.nv.set(g.nx, 1, g.nz).normalize()));
      this.pools.get(`${g.key}:${g.near || d < near ? 0 : 1}`)?.put(this.m.compose(this.p.set(g.x, g.y, g.z), this.q, this.s.setScalar(s)), g.tint);
    };
    const sweep = (C: number, reach: number, at: (ix: number, iz: number, C: number) => Plant | null): void => {
      const n = Math.ceil(reach / C), cx = Math.floor(c.x / C), cz = Math.floor(c.z / C);
      for (let i = -n; i <= n; i++) for (let j = -n; j <= n; j++) { if (Math.hypot(i, j) * C > reach) continue; const g = at.call(this, cx + i, cz + j, C); if (g) put(g, reach); }
    };
    sweep(0.86 / Math.sqrt(Q.grassDensity), R, this.tuft); sweep(0.72 / Math.sqrt(Q.grassDensity), small, this.litter);
    for (const t of this.around(c, small + 6)) if (Math.hypot(t.x - c.x, t.z - c.z) < small + 4) for (const g of this.skirt(t)) put(g, small + 2);
    for (const [k, p] of this.pools) if (k.startsWith('tuft')) p.commit();
  }
  counts(): Record<string, number> { return Object.fromEntries([...this.pools].map(([k, p]) => [k, p.n])); }
}
/** One plant on the ground. nx and nz tilt flat ones with the slope. */
interface Plant { key: string; near: boolean; x: number; y: number; z: number; yaw: number; s: number; nx: number; nz: number; tint: Rgb }
