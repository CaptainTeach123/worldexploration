import * as THREE from 'three/webgpu';
import { dot, positionWorld, renderGroup, uniform, uniformArray } from 'three/tsl';
import { env } from './env';

export interface LightSource { x: number; y: number; z: number; r: number; g: number; b: number; intensity: number; radius: number; flicker: number; phase: number; on: boolean; priority?: number; /** Strength of the glow in fog. Lights held close to the camera need less. */ air?: number }

/**
 * Hundreds of flames share a constant number of real lights, so shaders never recompile. The pool
 * serves the sources that matter most, and fades each slot when it changes hands. The same slots
 * feed the airlight pass, which makes every lamp glow through fog.
 */
export class LightPool {
  readonly sources = new Set<LightSource>();
  readonly lights: THREE.PointLight[] = [];
  /** xyz = position, w = radius; and rgb = colour times intensity. */
  readonly posU = uniformArray(Array.from({ length: 16 }, () => new THREE.Vector4()));
  readonly colU = uniformArray(Array.from({ length: 16 }, () => new THREE.Vector4()));
  /** The few lights that matter most to fog around the camera, strongest first. */
  readonly nearPos = uniformArray(Array.from({ length: 4 }, () => new THREE.Vector4()));
  readonly nearCol = uniformArray(Array.from({ length: 4 }, () => new THREE.Vector4()));
  /** Colour times intensity of each light, as the materials read it. */
  private readonly power: THREE.Color[] = [];
  private readonly rank: number[] = [];
  private readonly owner: (LightSource | null)[] = [];
  private readonly fade: number[] = [];
  private timer = 0;
  private want: LightSource[] = [];

  constructor(scene: THREE.Scene, readonly count: number, shadowFirst: boolean) {
    for (let i = 0; i < count; i++) {
      const l = new THREE.PointLight(0xffffff, 0, 16, 1.7);
      if (i === 0 && shadowFirst) { l.castShadow = true; l.shadow.mapSize.set(512, 512); l.shadow.bias = -0.004; l.shadow.normalBias = 0.05; l.shadow.camera.near = 0.35; }
      // A flame has a size. Without it, whoever holds a lantern turns white at arm's length.
      const at = uniform(l.position).setGroup(renderGroup), power = uniform(new THREE.Color()).setGroup(renderGroup), gap = positionWorld.sub(at), d2 = dot(gap, gap);
      (l as unknown as { colorNode: unknown }).colorNode = power.mul(d2.div(d2.add(0.3))); this.power.push(power.value as unknown as THREE.Color);
      this.lights.push(l); this.owner.push(null); this.fade.push(0); scene.add(l);
    }
  }
  add(s: Partial<LightSource> & Pick<LightSource, 'x' | 'y' | 'z'>): LightSource {
    const o: LightSource = { r: 1, g: 0.56, b: 0.2, intensity: 30, radius: 16, flicker: 0.12, phase: Math.random() * 100, on: true, ...s };
    this.sources.add(o);
    return o;
  }
  remove(s: LightSource): void { this.sources.delete(s); const i = this.owner.indexOf(s); if (i >= 0) this.owner[i] = null; }

  update(cam: THREE.Vector3, look: THREE.Vector3, time: number, dt: number): void {
    this.timer -= dt;
    if (this.timer <= 0) {
      this.timer = 0.2;
      const scored: { s: LightSource; v: number }[] = [];
      for (const s of this.sources) {
        if (!s.on) continue;
        const dx = s.x - cam.x, dy = s.y - cam.y, dz = s.z - cam.z, d = Math.hypot(dx, dy, dz);
        if (d > 95) continue;
        const ahead = d < 1 ? 1 : (dx * look.x + dy * look.y + dz * look.z) / d;
        // Lights behind the camera matter only when they are close enough to reach the view.
        scored.push({ s, v: d * (ahead > -0.1 || d < s.radius * 0.7 ? 1 : 3) - (s.priority ?? 0) - (this.owner.includes(s) ? 3 : 0) });
      }
      scored.sort((a, b) => a.v - b.v);
      this.want = scored.slice(0, this.count).map((q) => q.s);
    }
    for (let i = 0; i < this.count; i++) {
      const o = this.owner[i], keep = o && o.on && this.want.includes(o);
      if (!keep) { this.fade[i] -= dt * 4; if (this.fade[i] <= 0 || !o) { this.fade[i] = 0; this.owner[i] = this.want.find((w) => !this.owner.includes(w)) ?? null; } } else this.fade[i] = Math.min(1, this.fade[i] + dt * 4);
      const l = this.lights[i], s = this.owner[i], P = this.posU.array![i] as THREE.Vector4, C = this.colU.array![i] as THREE.Vector4;
      if (!s) { l.intensity = 0; this.power[i].setScalar(0); C.set(0, 0, 0, 0); continue; }
      const t = time * 9 + s.phase, f = 1 - s.flicker * (0.5 + 0.28 * Math.sin(t) + 0.22 * Math.sin(t * 2.7 + 1) * Math.sin(t * 0.37)), k = s.intensity * f * this.fade[i];
      l.position.set(s.x, s.y, s.z); l.color.setRGB(s.r, s.g, s.b); l.intensity = k; l.distance = s.radius; this.power[i].setRGB(s.r * k, s.g * k, s.b * k);
      P.set(s.x, s.y, s.z, s.radius); C.set(s.r * k, s.g * k, s.b * k, s.air ?? 1);
    }
    const p = this.posU.array as THREE.Vector4[], c = this.colU.array as THREE.Vector4[], weight = (i: number): number => (i < this.count ? (c[i].x * (0.4 + 0.6 * c[i].w)) / (30 + (p[i].x - cam.x) ** 2 + (p[i].z - cam.z) ** 2) : 0);
    this.rank.length = 0; for (let i = 0; i < this.count; i++) this.rank.push(i); this.rank.sort((a, b) => weight(b) - weight(a));
    // Light that the surroundings throw on, as if every lamp stood in a room with pale walls.
    let r = 0, g = 0, b = 0; for (let i = 0; i < this.count; i++) { const f = c[i].w > 0 ? Math.min(1, 0.4 + c[i].w) / (55 + (p[i].x - cam.x) ** 2 + (p[i].z - cam.z) ** 2) : 0; r += c[i].x * f; g += c[i].y * f; b += c[i].z * f; }
    (env.ambLamp.value as THREE.Color).setRGB(r * 0.02, g * 0.021, b * 0.024);
    for (let k = 0; k < 4; k++) { const i = this.rank[k] ?? 0; (this.nearPos.array as THREE.Vector4[])[k].copy(p[i]); (this.nearCol.array as THREE.Vector4[])[k].copy(c[i]).multiplyScalar(k < this.count ? 1 : 0); }
  }
  /** Apply immediately, without fades. Used when the camera cuts. */
  settle(cam: THREE.Vector3, look: THREE.Vector3, time: number): void { this.timer = 0; this.owner.fill(null); this.fade.fill(0); for (let i = 0; i < 4; i++) this.update(cam, look, time, 0.5); }
}
