import * as THREE from 'three/webgpu';
import { dot, float, mix, texture, uv, vec3 } from 'three/tsl';
import { env, features } from '@nocturne/engine/renderer/env';
import { ChunkStreamer } from '@nocturne/engine/world/chunkStreamer';
import type { LightPool, LightSource } from '@nocturne/engine/renderer/lightPool';
import type { Quality } from '@nocturne/engine/renderer/quality';
import { GATE } from '@tln/game/world/gravehaven';
import { CHUNK, type LightSpot } from '@tln/game/world/types';
import type { WorldMap } from '@tln/game/world/worldMap';
import { Crows, Drift, Flames, lampHalos, Precipitation, Smoke, Splashes } from './effects';
import { Flora, isFlora } from './flora';
import { GeometryPool } from './geometry';
import { opens, TILES, type Library } from './library';

const FLICKER: Record<LightSpot['kind'], number> = { lamp: 0.07, torch: 0.3, candle: 0.2, forge: 0.35, window: 0 };

/** Height in metres, turn that brings the front to +Z, brightness, and how much of its painted colour each sculpted prop keeps. */
const SCULPT: Record<string, { height: number; yaw: number; tone: number; colour?: number }> = { m_fountain: { height: 6.6, yaw: 0, tone: 1.6 }, m_gargoyle: { height: 1.5, yaw: 0, tone: 1.8 }, m_knight: { height: 3.3, yaw: 0, tone: 1.4 }, m_stallfood: { height: 2.9, yaw: 0, tone: 0.66, colour: 0.34 }, m_stallcloth: { height: 2.9, yaw: 0, tone: 0.85, colour: 0.5 }, m_horsecart: { height: 2.2, yaw: 0, tone: 0.9, colour: 0.6 } };
/** Sculpted props arrive in clean, bright paint. Mute it towards old oak and undyed cloth, and let rain darken it like everything else. */
function age(src: THREE.MeshStandardMaterial, tone: number, colour: number): THREE.MeshStandardNodeMaterial {
  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  type N = any;
  const m = new THREE.MeshStandardNodeMaterial({ map: src.map, normalMap: src.normalMap, roughness: 0.94, metalness: 0 }); m.normalScale.copy(src.normalScale); m.side = src.side;
  const c: N = src.map ? (texture(src.map, uv()) as N).rgb : vec3(src.color.r, src.color.g, src.color.b), grey: N = dot(c, vec3(0.3, 0.59, 0.11)).mul(vec3(1.04, 1, 0.84));
  m.colorNode = mix(grey, c, colour).mul(tone).mul(float(1).sub((env.wet as N).mul(0.3))); m.roughnessNode = float(0.94).sub((env.wet as N).mul(0.3)); return m;
}

/** The visible world: terrain, settlements, flora, water and flames, streamed around a focus point. */
export class WorldView {
  readonly root = new THREE.Group();
  readonly geo = new GeometryPool();
  readonly flora: Flora;
  readonly flames = new Flames();
  readonly sky = new Precipitation();
  readonly smoke = new Smoke();
  readonly crows = new Crows();
  readonly drift = new Drift();
  readonly splashes = new Splashes();
  private readonly chimneys = new Map<string, { x: number; y: number; z: number }[]>();
  /** Extra flames for this frame, such as campfires. */
  readonly fires: { x: number; y: number; z: number; s: number }[] = [];
  private readonly terrain: ChunkStreamer;
  private readonly statics: ChunkStreamer;
  private readonly groups = new Map<string, THREE.Group>();
  private readonly lod = new Map<string, number>();
  private readonly lamps: { l: LightSpot; s: LightSource }[] = [];
  private readonly torches: { x: number; y: number; z: number; s: number }[] = [];
  private gate: THREE.Group | null = null;
  private gateY = 6.4;

  constructor(readonly scene: THREE.Scene, readonly map: WorldMap, readonly lib: Library, readonly pool: LightPool, private readonly quality: Quality, viewRadius = 640) {
    scene.add(this.root);
    this.flora = new Flora(this.root, map, lib, this.geo, quality);
    this.terrain = new ChunkStreamer(CHUNK, viewRadius, (cx, cz, key) => this.loadTerrain(cx, cz, key, this.want(cx, cz)), (key) => { this.drop(`t${key}`); this.lod.delete(key); });
    this.statics = new ChunkStreamer(CHUNK, viewRadius * 1.15, (cx, cz, key) => this.loadStatics(cx, cz, key), (key) => { this.drop(`s${key}`); this.fine.delete(key); });
    for (const l of map.lights) this.lamps.push({ l, s: pool.add({ ...l, flicker: FLICKER[l.kind] }) });
    for (const p of map.settlements) { if (p.kind === 'brazier') this.torches.push({ x: p.x, y: p.y + 0.95, z: p.z, s: 0.85 }); }
    this.root.add(this.flames.mesh, lampHalos(map.lights), this.sky.rain, this.sky.motes, this.smoke.mesh, this.crows.mesh, this.drift.group, this.splashes.mesh, this.river());
  }
  async load(): Promise<void> {
    await Promise.all([this.flora.load(), this.sculptures()]);
    const g = new THREE.Group(), parts = await this.geo.request({ t: 'proto', kind: 'portcullis', seed: 1, detail: 1, tiles: TILES });
    for (const p of parts) { const m = new THREE.Mesh(p.geo, this.lib.get(p.mat)); m.castShadow = true; g.add(m); }
    g.position.set(GATE.x, this.map.terrain.cityY, GATE.z); this.root.add(g); this.gate = g;
  }
  private readonly focus = new THREE.Vector3();
  /** Ground detail. Changes happen far enough away to go unseen, and a chunk never loses detail until it is well behind. */
  private want(cx: number, cz: number, have = 0): number { const d = Math.hypot((cx + 0.5) * CHUNK - this.focus.x, (cz + 0.5) * CHUNK - this.focus.z); return d < 200 + (have >= 32 ? 70 : 0) ? 32 : d < 400 + (have >= 16 ? 70 : 0) ? 16 : 8; }
  /** Sculpted props: each model is loaded once and drawn as one instanced mesh for the whole world. */
  private async sculptures(): Promise<void> {
    await Promise.all(Object.entries(SCULPT).map(async ([kind, d]) => {
      const list = this.map.settlements.filter((p) => p.kind === kind); if (!list.length) return;
      const g = await this.lib.assets.model(`models/${kind}.glb`), src: THREE.Mesh[] = []; g.scene.updateMatrixWorld(true); g.scene.traverse((o) => { if (o instanceof THREE.Mesh) src.push(o); });
      const box = new THREE.Box3().setFromObject(g.scene), k = d.height / (box.max.y - box.min.y), fit = new THREE.Matrix4().makeRotationY(d.yaw).multiply(new THREE.Matrix4().makeScale(k, k, k)).multiply(new THREE.Matrix4().makeTranslation(-(box.min.x + box.max.x) / 2, -box.min.y, -(box.min.z + box.max.z) / 2)), m = new THREE.Matrix4(), q = new THREE.Quaternion(), up = new THREE.Vector3(0, 1, 0);
      for (const s of src) { const im = new THREE.InstancedMesh(s.geometry, age(s.material as THREE.MeshStandardMaterial, d.tone, d.colour ?? 1), list.length); if (features.overhead) opens(im.material as THREE.Material); im.castShadow = im.receiveShadow = true; im.name = kind; const at = list.map((p) => ({ x: p.x, z: p.z, m: m.compose(new THREE.Vector3(p.x, p.y, p.z), q.setFromAxisAngle(up, p.yaw), new THREE.Vector3(p.scale, p.scale, p.scale)).multiply(fit).multiply(s.matrixWorld).clone() })); at.forEach((a, i) => im.setMatrixAt(i, a.m)); im.computeBoundingSphere(); this.sculpted.push({ im, at, far: Math.min(d.height * 46, this.quality.propRadius) }); this.root.add(im); }
    }));
  }
  private readonly sculpted: { im: THREE.InstancedMesh; far: number; at: { x: number; z: number; m: THREE.Matrix4 }[] }[] = [];
  private readonly sculptedFor = new THREE.Vector3(1e9, 0, 0);
  /** Instances cannot be culled one by one, so only those near enough to matter are drawn at all. The bounding sphere still covers every one. */
  private cullSculptures(c: THREE.Vector3): void {
    if (!this.sculpted.length || Math.hypot(c.x - this.sculptedFor.x, c.z - this.sculptedFor.z) < 10) return;
    this.sculptedFor.copy(c);
    for (const { im, at, far } of this.sculpted) { let n = 0; for (const a of at) if (Math.hypot(a.x - c.x, a.z - c.z) < far) im.setMatrixAt(n++, a.m); im.count = n; im.visible = n > 0; im.instanceMatrix.needsUpdate = true; }
  }
  private emit(): void { const c = this.focus; this.smoke.set([...this.chimneys.values()].flat().sort((a, b) => Math.hypot(a.x - c.x, a.z - c.z) - Math.hypot(b.x - c.x, b.z - c.z))); }
  private drop(key: string): void { if (this.chimneys.delete(key)) this.emit(); const g = this.groups.get(key); if (!g) return; this.root.remove(g); g.traverse((o) => { if (o instanceof THREE.Mesh) o.geometry.dispose(); }); this.groups.delete(key); }
  private loadTerrain(cx: number, cz: number, key: string, n: number): void {
    this.lod.set(key, n);
    void this.geo.request({ t: 'terrain', cx, cz, n }).then((parts) => {
      if (this.lod.get(key) !== n) { parts.forEach((p) => p.geo.dispose()); return; }
      this.drop(`t${key}`);
      const g = new THREE.Group(), m = new THREE.Mesh(parts[0].geo, this.lib.get('terrain')); m.receiveShadow = true; m.position.set(cx * CHUNK, 0, cz * CHUNK); g.add(m); this.groups.set(`t${key}`, g); this.root.add(g);
    });
  }
  private readonly fine = new Map<string, 0 | 1 | 2>();
  /** Every stone is modelled in the few chunks around the camera, chamfers a little further out, and flat walls beyond. A chunk keeps its detail for a few metres more, so that pacing on a border rebuilds nothing. */
  private wantFine(cx: number, cz: number, have = 0): 0 | 1 | 2 { const d = Math.hypot((cx + 0.5) * CHUNK - this.focus.x, (cz + 0.5) * CHUNK - this.focus.z), R = this.quality.buildingDetail, near = R < 60 ? 0 : Math.max(46, R * 0.46); return d < near + (have > 1 ? 8 : 0) ? 2 : d < R + (have ? 8 : 0) ? 1 : 0; }
  private loadStatics(cx: number, cz: number, key: string): void {
    const list = this.map.fixedIn(cx, cz).filter((p) => !isFlora(p.kind) && !(p.kind in SCULPT));
    if (!list.length) return;
    const ox = (cx + 0.5) * CHUNK, oz = (cz + 0.5) * CHUNK, fine = this.wantFine(cx, cz); this.fine.set(key, fine);
    void this.geo.request({ t: 'static', ox, oz, fine, list: [...list], tiles: TILES }).then((parts) => {
      if (!this.statics.loaded.has(key) || this.fine.get(key) !== fine) { parts.forEach((p) => p.geo.dispose()); return; }
      this.drop(`s${key}`);
      const g = new THREE.Group();
      for (const p of parts) { const m = new THREE.Mesh(p.geo, this.lib.get(p.mat, true)); m.castShadow = !['flame', 'wax', 'ember', 'pane', 'stained', 'leaf_ivy', 'iron', 'flag', 'beam', 'block', 'board'].includes(p.mat.replace('!', '')); m.receiveShadow = true; m.position.set(ox, 0, oz); g.add(m); }
      this.groups.set(`s${key}`, g); this.root.add(g);
      if (parts.marks.length) { this.chimneys.set(`s${key}`, parts.marks.map((m) => ({ x: m.x + ox, y: m.y, z: m.z + oz }))); this.emit(); }
    });
  }
  /** Rebuild the static geometry of one chunk after an edit. */
  rebuild(cx: number, cz: number): void { const key = `${cx},${cz}`; if (!this.statics.loaded.has(key)) return; this.loadStatics(cx, cz, key); }
  private river(): THREE.Mesh {
    const pos: number[] = [], idx: number[] = [], t = this.map.terrain;
    for (let i = 0; i <= 200; i++) { const x = -1000 + i * 10, z = t.riverLine(x); pos.push(x, t.riverY, z - 15, x, t.riverY, z + 15); if (i) { const a = (i - 1) * 2; idx.push(a, a + 1, a + 2, a + 1, a + 3, a + 2); } }
    const g = new THREE.BufferGeometry(); g.setAttribute('position', new THREE.Float32BufferAttribute(pos, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(pos.map((_, i) => (i % 3 === 1 ? 1 : 0)), 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(Array.from({ length: pos.length / 3 }, (_, i) => [i >> 1, i % 2]).flat(), 2)); g.setIndex(idx);
    const m = new THREE.Mesh(g, this.lib.get('water')); m.receiveShadow = true; m.frustumCulled = false;
    return m;
  }
  /** Work not finished yet. The loading screen and visual tests wait for zero. */
  get pending(): number { return this.geo.pending + this.backlog; }
  private backlog = 1;

  update(c: THREE.Vector3, o: { dt: number; lampsLit: boolean; rain: number; gateOpen: boolean; day: boolean; snow: number; leaves: number; flies: number; time: number; budget?: number }): void {
    this.focus.copy(c);
    const budget = o.budget ?? 6;
    this.backlog = this.geo.pending > 24 ? this.backlog : this.terrain.update([c], budget) + this.statics.update([c], budget);
    if (this.geo.pending < 12) { let n = 0; for (const [key, e] of this.terrain.loaded) { const w = this.want(e.cx, e.cz, this.lod.get(key)); if (w !== this.lod.get(key)) { this.loadTerrain(e.cx, e.cz, key, w); if (++n >= 4) break; } } for (const [key, f] of this.fine) { const c = this.statics.loaded.get(key); if (c && f !== this.wantFine(c.cx, c.cz, f)) { this.loadStatics(c.cx, c.cz, key); if (++n >= 6) break; } } }
    this.flora.update(c); this.cullSculptures(c);
    for (const { l, s } of this.lamps) s.on = l.kind === 'candle' || l.kind === 'forge' || l.kind === 'torch' || o.lampsLit;
    this.flames.begin();
    for (const t of this.torches) if ((t.x - c.x) ** 2 + (t.z - c.z) ** 2 < 180 ** 2) this.flames.put(t.x, t.y, t.z, t.s);
    for (const f of this.fires) this.flames.put(f.x, f.y, f.z, f.s);
    this.flames.end();
    this.drift.set('snow', o.snow); this.drift.set('leaves', o.leaves); this.drift.set('flies', o.flies); this.splashes.update(c, o.rain, o.time, o.dt > 1 ? 0.3 : o.dt, (x, z) => this.map.height(x, z));
    this.sky.set(o.rain); this.crows.update(c, o.day && o.rain < 0.3, o.dt);
    const ty = o.gateOpen ? 6.4 : 0;
    this.gateY += Math.max(-o.dt * 2.6, Math.min(o.dt * 1.2, ty - this.gateY));
    if (this.gate) this.gate.position.y = this.map.terrain.cityY + this.gateY;
  }
}
