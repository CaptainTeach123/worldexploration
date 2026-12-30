import * as THREE from 'three/webgpu';
import { Assets } from '@nocturne/engine/assets/assets';
import { Atmosphere } from '@nocturne/engine/renderer/atmosphere';
import { LightPool } from '@nocturne/engine/renderer/lightPool';
import { env, features } from '@nocturne/engine/renderer/env';
import { NocturneRenderer } from '@nocturne/engine/renderer/nocturneRenderer';
import { QUALITY, type Preset, type Quality } from '@nocturne/engine/renderer/quality';
import { clamp, smoothstep } from '@tln/shared/math';
import type { Weather } from '@tln/shared/protocol';
import { daylightAt, sunHeight } from '@tln/game/sim/clock';
import { CHUNK } from '@tln/game/world/types';
import type { WorldMap } from '@tln/game/world/worldMap';
import { Library } from './library';
import { OpenSky } from './openSky';
import { WorldView } from './worldView';

export interface SkyState { t: number; duskAt: number; nightAt: number; weather: Weather; wet: number; gate: boolean }
const WEATHER: Record<Weather, { cloud: number; mist: number; rain: number; storm: number }> = {
  clear: { cloud: 0.25, mist: 0.05, rain: 0, storm: 0 }, overcast: { cloud: 0.72, mist: 0.15, rain: 0, storm: 0 }, mist: { cloud: 0.6, mist: 1, rain: 0, storm: 0 }, rain: { cloud: 0.95, mist: 0.35, rain: 0.7, storm: 0 }, storm: { cloud: 1, mist: 0.3, rain: 1, storm: 1 },
};

/** Renderer, sky, lights and world bound together. The game, the studio and the visual tests all share it. */
export class Stage {
  readonly renderer: NocturneRenderer;
  readonly assets: Assets;
  readonly lib: Library;
  readonly quality: Quality;
  readonly pool: LightPool;
  readonly sky: Atmosphere;
  readonly world: WorldView;
  time = 0;
  /** Smoothed weather, so that conditions change gradually. */
  readonly now = { ...WEATHER.overcast };
  onThunder: (metres: number) => void = () => {};
  private readonly look = new THREE.Vector3();
  private bolt = 9;

  constructor(canvas: HTMLCanvasElement, readonly map: WorldMap, preset: Preset, o: { webgl?: boolean; overhead?: boolean } = {}) {
    // From above only the ground near the player is seen: no far cascades, no relief that needs a close eye, and a much smaller world.
    this.quality = o.overhead ? { ...QUALITY[preset], cascades: 1, shadowRange: 38, parallax: false, detail: preset !== 'low', shafts: false, treeRadius: 90, buildingDetail: preset === 'low' ? 40 : preset === 'medium' ? 59 : QUALITY[preset].buildingDetail, propRadius: 75 } : QUALITY[preset]; const q = this.quality;
    Object.assign(features, { overhead: !!o.overhead, parallax: q.parallax, detail: q.detail, volumetric: q.volumeSteps > 0, volumeSteps: q.volumeSteps, reliefSteps: q.reliefSteps, softShadow: q.softShadow, reflect: q.reflect });
    this.assets = new Assets('assets/', preset === 'low' ? 2 : preset === 'medium' ? 4 : 8, q.textureMax);
    this.lib = new Library(this.assets);
    this.renderer = new NocturneRenderer(canvas, this.quality, o.webgl);
    const { scene } = this.renderer;
    this.pool = new LightPool(scene, this.quality.lights, this.quality.lanternShadow);
    this.sky = new Atmosphere(scene, this.quality.shadowMap, this.quality.shadowRange, this.quality.cascades, this.quality.cascadeFar);
    this.renderer.onLens = () => this.sky.lensChanged();
    this.world = new WorldView(scene, map, this.lib, this.pool, this.quality, o.overhead ? 190 : 640);
  }
  async init(): Promise<void> {
    await this.renderer.init();
    this.renderer.buildPipeline(this.pool);
    // Everything is fetched before play, so that no surface turns up bare later.
    this.lib.preload();
    await Promise.all([this.world.load(), this.assets.ready()]);
  }
  get night(): number { return env.night.value as number; }

  update(s: SkyState, focus: THREE.Vector3, dt: number, cut = false): void {
    this.time += dt;
    const w = WEATHER[s.weather], k = cut ? 1 : 1 - Math.exp(-dt * 0.12), n = this.now;
    n.cloud += (w.cloud - n.cloud) * k; n.mist += (w.mist - n.mist) * k; n.rain += (w.rain - n.rain) * k; n.storm += (w.storm - n.storm) * k;
    const light = daylightAt(s.t, s.duskAt, s.nightAt), dusk = smoothstep(s.duskAt - 0.05, s.duskAt + 0.02, s.t) * (1 - smoothstep(s.nightAt - 0.035, s.nightAt, s.t)) + Math.max(0, 1 - s.t / 0.035) * 0.55 + smoothstep(0.985, 1, s.t) * 0.55;
    const night = clamp(1 - light - dusk * 0.35), region = this.map.region(focus.x, focus.z), cam = this.renderer.camera;
    if (n.storm > 0.5 && (this.bolt -= dt) < 0) { this.bolt = 6 + Math.random() * 16; this.onThunder(this.sky.strike(cam.position)); }
    env.wet.value = Math.max(s.wet, 0.66 * night); (env.focus.value as THREE.Vector3).copy(focus);
    this.shelter(focus, cut ? 1 : 1 - Math.exp(-dt * 1.5));
    const inside = this.indoor(focus), { terrain } = this.map, forest = clamp(this.map.forest(focus.x, focus.z) * 1.15 - 0.1) * (region === 'gravehaven' || region === 'abbey' ? 0 : 1);
    // Rain turns to snow as the road climbs towards the abbey.
    const cold = smoothstep(84, 104, focus.y), wetSky = Math.max(n.rain, 0), above = terrain.height(focus.x, focus.z);
    this.sky.update({ sun: sunHeight(s.t, s.nightAt), arc: clamp(s.t / s.nightAt), night, dusk: clamp(dusk), ...n, baseY: above - 1, mistiness: region === 'gravehaven' ? 0.55 : region === 'abbey' ? 0.7 : 1, forest, cold, regional: region === 'gravehaven' ? 0.75 : region === 'wychwood' ? 1.25 : region === 'abbey' ? 0.6 : 1, indoor: inside }, focus, this.time, cut ? 100 : dt);
    this.sky.dome.position.copy(cam.position);
    cam.getWorldDirection(this.look);
    this.world.update(focus, { dt: cut ? 100 : dt, lampsLit: light < 0.62 || n.rain > 0.5, rain: wetSky * (1 - inside) * (1 - cold), snow: (wetSky + 0.16) * cold * (1 - inside), leaves: forest * (0.45 + n.storm * 0.5) * (1 - cold), flies: forest * clamp(dusk + night * 0.6) * (n.rain > 0.2 ? 0 : 1) * (1 - cold), time: this.time, gateOpen: s.gate, day: s.t < s.duskAt - 0.01 && s.t > 0.02, budget: cut ? 1000 : 6 });
    // Sight shrinks at night and in bad weather. Above ground lamps matter by distance from the player, not from the lens.
    const above_ = env.over.value === 1; if (!above_) (env.centre.value as THREE.Vector3).copy(cam.position);
    const sight = (46 - night * 17 - n.mist * 9 - n.storm * 5) * (region === 'gravehaven' ? 1.15 : 1); env.sight.value += (sight - (env.sight.value as number)) * (cut ? 1 : 1 - Math.exp(-dt * 0.5));
    if (above_) this.look.set(0, 0, 0);
    const eye = above_ ? focus : cam.position;
    if (cut) this.pool.settle(eye, this.look, this.time); else this.pool.update(eye, this.look, this.time, dt);
  }
  /** Share of open sky around the player, for people and loose props, which carry no baked value. */
  private shelter(p: THREE.Vector3, k: number): void {
    const cx = Math.floor(p.x / CHUNK), cz = Math.floor(p.z / CHUNK), key = `${cx},${cz}`;
    if (key !== this.openKey) { this.openKey = key; this.open = new OpenSky(cx * CHUNK, cz * CHUNK, [-1, 0, 1].flatMap((i) => [-1, 0, 1].flatMap((j) => this.map.colliders(cx + i, cz + j)))); }
    const v = Math.max(0.25, this.open!.see(p.x, p.y + 1, p.z, 0, 1, 0)) * (1 - 0.3 * this.map.forest(p.x, p.z));
    env.shelter.value += (v - (env.shelter.value as number)) * k;
  }
  private open: OpenSky | null = null;
  private openKey = '';
  /** 1 inside a roofed church. */
  indoor(p: THREE.Vector3): number {
    for (const c of this.map.settlements) if (c.kind === 'church' && !(c.p?.ruin)) { const dx = p.x - c.x, dz = p.z - c.z, s = Math.sin(c.yaw), k = Math.cos(c.yaw), lx = dx * k - dz * s, lz = dx * s + dz * k, half = (c.p!.naveW / 2 + c.p!.aisleW); if (Math.abs(lx) < half && lz < 0 && lz > -(c.p!.bays * 6 + 8)) return smoothstep(0, 5, -lz); }
    return 0;
  }
  private frameNo = 0;
  render(): void {
    // Redrawing the shadows is a second pass over the scene. Phones do it every few frames.
    const s = this.sky.key.shadow, n = this.quality.shadowEvery;
    if (n > 1) { s.autoUpdate = false; if (this.frameNo++ % n === 0) s.needsUpdate = true; }
    this.renderer.render(this.sky.exposure);
  }
}
