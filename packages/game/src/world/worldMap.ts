import { hash2, makeRng, noise2, range, smoothstep } from '@tln/shared/math';
import { buildAbbey } from './abbey';
import { collidersFor } from './colliders';
import { buildGravehaven, GATE, WALL_R } from './gravehaven';
import { Terrain } from './terrain';
import { CHUNK, chunkKey, type Collider, type LightSpot, type Placement, type Poi } from './types';
import { buildWychwood, type ClueSpot, type GatherSpot, type Territory } from './wychwood';

export type Region = 'gravehaven' | 'outskirts' | 'wychwood' | 'highlands' | 'abbey';

/** Format of scenes saved by Nocturne Studio. */
export interface SceneFile { version: 1; placements: Placement[]; removed?: string[] }

/** The complete static world, evaluated lazily per chunk. Pure data: safe on the headless server. */
export class WorldMap {
  readonly terrain = new Terrain();
  readonly settlements: Placement[];
  readonly lights: LightSpot[];
  readonly pois: Poi[];
  readonly territories: Territory[];
  readonly clues: ClueSpot[];
  readonly gather: GatherSpot[];
  private readonly fixed = new Map<string, Placement[]>();
  private readonly scatterCache = new Map<string, Placement[]>();
  private readonly colliderCache = new Map<string, Collider[]>();

  constructor(scene?: SceneFile) {
    const t = this.terrain;
    const city = buildGravehaven(t.cityY), abbey = buildAbbey(t.abbey.x, t.abbey.z, t.abbeyY), wood = buildWychwood(t);
    const removed = new Set(scene?.removed ?? []);
    this.settlements = [...city.placements, ...abbey.placements, ...wood.placements, ...(scene?.placements ?? [])].filter((p) => !removed.has(placementId(p)));
    this.lights = [...city.lights, ...abbey.lights, ...wood.lights];
    this.pois = [
      { id: 'gravehaven', name: 'Gravehaven', x: 0, z: 0, radius: WALL_R, s: 0 }, ...wood.pois,
      { id: 'abbey', name: "Saint Veyr's Abbey", x: t.abbey.x, z: t.abbey.z, radius: 46, s: t.road.length },
    ];
    this.territories = wood.territories; this.clues = wood.clues; this.gather = wood.gather;
    for (const p of this.settlements) this.file(p);
  }
  private file(p: Placement): void {
    const k = chunkKey(Math.floor(p.x / CHUNK), Math.floor(p.z / CHUNK)), l = this.fixed.get(k);
    if (l) l.push(p); else this.fixed.set(k, [p]);
  }
  /** Used by Nocturne Studio. Caches that depend on placements are dropped. */
  addPlacement(p: Placement): void { this.settlements.push(p); this.file(p); this.scatterCache.clear(); this.colliderCache.clear(); }
  removePlacement(p: Placement): void {
    const i = this.settlements.indexOf(p); if (i >= 0) this.settlements.splice(i, 1);
    for (const l of this.fixed.values()) { const j = l.indexOf(p); if (j >= 0) l.splice(j, 1); }
    this.scatterCache.clear(); this.colliderCache.clear();
  }

  height(x: number, z: number): number { return this.terrain.height(x, z); }

  region(x: number, z: number): Region {
    if (Math.hypot(x, z) < WALL_R + 2) return 'gravehaven';
    if (Math.hypot(x - this.terrain.abbey.x, z - this.terrain.abbey.z) < 48) return 'abbey';
    if (z > -700) return 'outskirts';
    return z > -4150 ? 'wychwood' : 'highlands';
  }
  /** Settlements hold working wards. Creatures never enter them. */
  isSanctuary(x: number, z: number): boolean { const r = this.region(x, z); return r === 'gravehaven' || r === 'abbey'; }
  isInsideWalls(x: number, z: number): boolean { return Math.hypot(x, z) < WALL_R - 1; }

  fixedIn(cx: number, cz: number): readonly Placement[] { return this.fixed.get(chunkKey(cx, cz)) ?? []; }

  /** Tree density in 0..1. */
  forest(x: number, z: number): number {
    const edge = smoothstep(-560, -900, z) * (1 - smoothstep(-4250, -4620, z) * 0.75);
    return edge * (0.45 + 0.75 * noise2(x / 60, z / 60, 91)) + 0.05;
  }

  /** Trees, rocks and undergrowth. Deterministic for each chunk. */
  scatter(cx: number, cz: number): readonly Placement[] {
    const key = chunkKey(cx, cz), hit = this.scatterCache.get(key);
    if (hit) return hit;
    const out: Placement[] = [], r = makeRng(Math.floor(hash2(cx, cz, 99) * 2 ** 32)), t = this.terrain;
    const cell = 5.4, n = Math.floor(CHUNK / cell);
    for (let i = 0; i < n; i++) for (let j = 0; j < n; j++) {
      const x = cx * CHUNK + (i + 0.15 + r() * 0.7) * cell, z = cz * CHUNK + (j + 0.15 + r() * 0.7) * cell;
      const roll = r(), sub = r(), yaw = r() * 6.283, sc = range(r, 0.78, 1.25), seed = Math.floor(r() * 1e9);
      const dens = this.forest(x, z);
      if (roll > dens * 0.62 + 0.03) continue;
      if (Math.hypot(x, z) < 178) continue;
      if (Math.hypot(x - t.abbey.x, z - t.abbey.z) < 66) continue;
      const rd = t.road.nearest(x, z);
      if (rd && rd.d < 6.2) continue;
      if (t.riverDist(x, z) < 15) continue;
      if (this.pois.some((p) => p.id !== 'bridge' && (p.x - x) ** 2 + (p.z - z) ** 2 < (p.radius * 0.8) ** 2)) continue;
      if (this.nearFixed(x, z, 3.6)) continue;
      const y = t.height(x, z), slope = t.slope(x, z);
      const high = smoothstep(-3300, -4500, z);
      let kind: string;
      if (slope > 0.95 || sub > 0.93) kind = 'rock';
      else if (sub < 0.16) kind = 'dead';
      else if (sub < 0.16 + 0.2 + high * 0.55) kind = 'pine';
      else if (sub < 0.8) kind = 'oak';
      else kind = 'sapling';
      out.push({ kind, x, y: y - 0.12, z, yaw, scale: kind === 'rock' ? sc * 1.1 : sc, seed });
    }
    this.scatterCache.set(key, out);
    if (this.scatterCache.size > 3000) this.scatterCache.delete(this.scatterCache.keys().next().value!);
    return out;
  }

  private nearFixed(x: number, z: number, d: number): boolean {
    const cx = Math.floor(x / CHUNK), cz = Math.floor(z / CHUNK);
    for (let i = -1; i <= 1; i++) for (let j = -1; j <= 1; j++) for (const p of this.fixedIn(cx + i, cz + j)) {
      const rr = d + (p.p?.len ?? p.p?.w ?? (p.kind === 'oldoak' ? 5 : 0)) * 0.5;
      if ((p.x - x) ** 2 + (p.z - z) ** 2 < rr * rr) return true;
    }
    return false;
  }

  colliders(cx: number, cz: number): readonly Collider[] {
    const key = chunkKey(cx, cz), hit = this.colliderCache.get(key);
    if (hit) return hit;
    const out = [...this.fixedIn(cx, cz), ...this.scatter(cx, cz)].flatMap(collidersFor);
    this.colliderCache.set(key, out);
    if (this.colliderCache.size > 2000) this.colliderCache.delete(this.colliderCache.keys().next().value!);
    return out;
  }

  /** The closed portcullis, added and removed by the gate schedule. */
  gateCollider(): Collider { return { t: 'box', x: GATE.x, y: this.terrain.cityY + 4, z: GATE.z, hx: 2.8, hy: 4, hz: 0.3, yaw: 0 }; }
}

export const placementId = (p: Placement): string => `${p.kind}@${p.x.toFixed(1)},${p.z.toFixed(1)}`;
