import * as THREE from 'three/webgpu';
import { makeRng } from '@tln/shared/math';
import { cameraPosition, cos, float, hash, instanceIndex, instancedBufferAttribute, mix, mod, positionGeometry, sin, smoothstep, step, texture, uniform, uv, varying, vec2, vec3, vec4, cameraViewMatrix, cameraProjectionMatrix } from 'three/tsl';
import { env, noiseTexture } from '@nocturne/engine/renderer/env';
import type { LightSpot } from '@tln/game/world/types';

// eslint-disable-next-line @typescript-eslint/no-explicit-any
type N = any;
const quad = (): THREE.PlaneGeometry => new THREE.PlaneGeometry(1, 1);

/** Instanced billboards that face the camera. `upright` keeps them vertical, for flames. */
export function billboard(offset: N, size: N, upright: boolean): N {
  const p: N = positionGeometry, view: N = (cameraViewMatrix as N).mul(vec4(offset, 1));
  if (!upright) return (cameraProjectionMatrix as N).mul(view.add(vec4(p.xy.mul(size), 0, 0)));
  const to: N = cameraPosition.sub(offset), right: N = vec3(to.z, 0, to.x.negate()).normalize();
  return (cameraProjectionMatrix as N).mul((cameraViewMatrix as N).mul(vec4(offset.add(right.mul(p.x.mul(size.x))).add(vec3(0, p.y.add(0.5).mul(size.y), 0)), 1)));
}

/** Animated flames for torches, braziers and campfires. */
export class Flames {
  readonly mesh: THREE.InstancedMesh;
  private readonly data: THREE.InstancedBufferAttribute;
  private n = 0;
  constructor(cap = 128) {
    const g = quad(); this.data = new THREE.InstancedBufferAttribute(new Float32Array(cap * 4), 4); this.data.setUsage(THREE.DynamicDrawUsage);
    const m = new THREE.MeshBasicNodeMaterial({ transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, side: THREE.DoubleSide, fog: false }), d: N = instancedBufferAttribute(this.data, 'vec4');
    m.vertexNode = billboard(d.xyz, vec2(d.w.mul(0.85), d.w.mul(1.7)), true);
    const q: N = uv(), t: N = env.time, ph: N = varying(d.x.mul(3.1).add(d.z.mul(1.7)));
    const n1: N = texture(noiseTexture(), vec2(q.x.mul(0.35).add(ph), q.y.mul(0.3).sub(t.mul(0.55)))).r, n2: N = texture(noiseTexture(), vec2(q.x.mul(0.9).sub(ph), q.y.mul(0.65).sub(t.mul(1.1)))).g;
    const x: N = q.x.sub(0.5).add(n1.sub(0.5).mul(q.y).mul(0.75)), w: N = float(0.34).mul(smoothstep(0, 0.16, q.y)).mul(float(1).sub(q.y).pow(0.75));
    const body: N = smoothstep(w, w.mul(0.25), x.abs().add(n2.sub(0.5).mul(0.17).mul(q.y.add(0.3)))).mul(smoothstep(1, 0.55, q.y.add(n2.mul(0.35))));
    const hot: N = body.mul(float(1.15).sub(q.y));
    m.colorNode = mix(vec3(0.9, 0.13, 0.02), vec3(1, 0.62, 0.2), smoothstep(0.15, 0.85, hot)).mul(body).mul(4.2); m.opacityNode = body;
    this.mesh = new THREE.InstancedMesh(g, m, cap); this.mesh.frustumCulled = false; this.mesh.count = 0; this.mesh.renderOrder = 5;
  }
  begin(): void { this.n = 0; }
  put(x: number, y: number, z: number, s: number): void { if (this.n < this.data.count) this.data.setXYZW(this.n++, x, y, z, s); }
  end(): void { this.mesh.count = this.n; this.data.needsUpdate = true; }
}

/** Soft halos around every lamp. They pierce fog, so a city can be seen long before its walls. */
export function lampHalos(lights: readonly LightSpot[]): THREE.InstancedMesh {
  const L = lights.filter((l) => l.kind !== 'forge'), a = new THREE.InstancedBufferAttribute(new Float32Array(L.length * 4), 4);
  L.forEach((l, i) => a.setXYZW(i, l.x, l.y, l.z, l.kind === 'candle' ? 0.35 : 1));
  const m = new THREE.MeshBasicNodeMaterial({ transparent: true, depthWrite: false, blending: THREE.AdditiveBlending, fog: false }), d: N = instancedBufferAttribute(a, 'vec4');
  const dist: N = varying(cameraPosition.sub(d.xyz).length()), size: N = float(1.5).add(dist.mul(0.012).min(6)).mul(d.w), r: N = uv().sub(0.5).length().mul(2);
  m.vertexNode = billboard(d.xyz, vec2(size, size), false);
  const fall: N = smoothstep(1, 0, r).pow(3.2);
  m.colorNode = vec3(1, 0.5, 0.17).mul(fall).mul(0.5).mul((env.windows as N).div(2)).mul(dist.mul(-0.0028).exp()).mul(smoothstep(1.5, 9, dist)); m.opacityNode = fall;
  const mesh = new THREE.InstancedMesh(quad(), m, L.length); mesh.frustumCulled = false; mesh.renderOrder = 6; mesh.name = 'halos';
  return mesh;
}

/** Chimney smoke. Each source emits a looping column of puffs, animated on the GPU. */
export class Smoke {
  readonly mesh: THREE.InstancedMesh;
  private readonly a: THREE.InstancedBufferAttribute;
  private static readonly PUFFS = 9;
  constructor(private readonly cap = 60) {
    this.a = new THREE.InstancedBufferAttribute(new Float32Array(cap * Smoke.PUFFS * 4), 4);
    const m = new THREE.MeshBasicNodeMaterial({ transparent: true, depthWrite: false }), d: N = instancedBufferAttribute(this.a, 'vec4'), t: N = (env.time as N).mul(0.05).add(d.w).fract(), w: N = env.wind;
    const drift: N = vec3(t.mul(t).mul(7).add(sin(t.mul(9).add(d.w.mul(40))).mul(0.5)), t.mul(7.5), t.mul(t).mul(3)), at: N = d.xyz.add(vec3(drift.x.mul(w.add(0.4)), drift.y, drift.z.mul(w.add(0.4))));
    m.vertexNode = billboard(at, vec2(t.mul(3.6).add(0.55), t.mul(3.6).add(0.55)), false);
    const k: N = varying(t), ph: N = varying(d.w), n: N = texture(noiseTexture(), uv().mul(0.32).add(vec2(ph.mul(7), ph.mul(3).sub(k.mul(0.3))))).r, soft: N = smoothstep(0.5, 0.12, uv().sub(0.5).length());
    m.colorNode = mix(vec3(0.3, 0.29, 0.28), env.horizon as N, k.mul(0.6).add(0.25)).mul(mix(1, 0.75, env.night as N)); m.opacityNode = soft.mul(smoothstep(0.28, 0.72, n)).mul(smoothstep(0, 0.12, k)).mul(float(1).sub(k)).mul(0.5);
    this.mesh = new THREE.InstancedMesh(quad(), m, cap * Smoke.PUFFS); this.mesh.frustumCulled = false; this.mesh.count = 0; this.mesh.renderOrder = 4;
  }
  set(sources: readonly { x: number; y: number; z: number }[]): void { let n = 0; for (const [i, s] of sources.slice(0, this.cap).entries()) for (let k = 0; k < Smoke.PUFFS; k++) this.a.setXYZW(n++, s.x, s.y, s.z, k / Smoke.PUFFS + ((i * 0.37) % 1) / Smoke.PUFFS); this.mesh.count = n; this.a.needsUpdate = true; }
}

/** Crows wheel over the towers and the road by day. They are gone at dusk, which is the first warning. */
export class Crows {
  readonly mesh: THREE.InstancedMesh;
  private readonly centre = uniform(new THREE.Vector3());
  constructor(count = 26) {
    const g = new THREE.BufferGeometry(), v = [0, 0, 0.24, 0, 0, -0.2, 0.62, 0, -0.08, 0, 0, 0.24, -0.62, 0, -0.08, 0, 0, -0.2, 0, 0.02, 0.34, 0.07, 0, -0.3, -0.07, 0, -0.3];
    g.setAttribute('position', new THREE.Float32BufferAttribute(v, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(v.map((_, i) => (i % 3 === 1 ? 1 : 0)), 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(new Float32Array(18), 2));
    const m = new THREE.MeshBasicNodeMaterial({ color: 0x0b0b0d, side: THREE.DoubleSide }), id: N = hash(instanceIndex), id2: N = hash(instanceIndex.add(91)), t: N = env.time, p: N = positionGeometry;
    const R: N = id.mul(24).add(14), sp: N = float(5.2).div(R).mul(id2.mul(0.5).add(0.8)), a: N = t.mul(sp).add(id.mul(50)), fl: N = sin(t.mul(id2.mul(4).add(9)).add(id.mul(30))).mul(smoothstep(-0.3, 0.5, sin(t.mul(0.5).add(id.mul(20)))));
    const wing: N = vec3(p.x, p.y.add(p.x.abs().mul(fl.mul(0.65).add(0.18))), p.z), s: N = sin(a), c: N = cos(a);
    // Fly along the tangent of the circle, banked inward.
    const bank: N = wing.y.add(wing.x.mul(0.35)), x: N = wing.x.mul(c).add(wing.z.mul(s).negate()), z: N = wing.x.mul(s).add(wing.z.mul(c));
    m.positionNode = (this.centre as N).add(vec3(c.mul(R).add(x), bank.add(id2.mul(13)).add(sin(a.mul(2.3)).mul(1.6)), s.mul(R).add(z)));
    this.mesh = new THREE.InstancedMesh(g, m, count); this.mesh.frustumCulled = false; for (let i = 0; i < count; i++) this.mesh.setMatrixAt(i, new THREE.Matrix4());
  }
  update(focus: THREE.Vector3, day: boolean, dt: number): void { this.mesh.visible = day; const c = this.centre.value, city = Math.hypot(focus.x, focus.z) < 170, x = city ? 0 : focus.x, y = city ? focus.y + 50 : focus.y + 27, z = city ? 34 : focus.z - 25, k = c.lengthSq() === 0 || Math.hypot(x - c.x, z - c.z) > 260 ? 1 : 1 - Math.exp(-dt * 0.15); c.x += (x - c.x) * k; c.y += (y - c.y) * k; c.z += (z - c.z) * k; }
}

/** Snow, falling leaves and fireflies: more wrapping volumes, each with its own way of moving. */
export class Drift {
  readonly group = new THREE.Group();
  private readonly sets: Record<'snow' | 'leaves' | 'flies', THREE.InstancedMesh>;
  readonly light = uniform(1);
  constructor() {
    // Seeded, so that the same camera always gives the same picture.
    const rnd = makeRng(977);
    const make = (count: number, box: number, kind: 'snow' | 'leaves' | 'flies'): THREE.InstancedMesh => {
      const a = new THREE.InstancedBufferAttribute(new Float32Array(count * 4), 4); for (let i = 0; i < count; i++) a.setXYZW(i, rnd() * box, rnd() * box, rnd() * box, rnd());
      const m = new THREE.MeshBasicNodeMaterial({ transparent: true, depthWrite: false, fog: kind !== 'flies', side: THREE.DoubleSide, blending: kind === 'flies' ? THREE.AdditiveBlending : THREE.NormalBlending }), d: N = instancedBufferAttribute(a, 'vec4'), t: N = env.time, w: N = env.wind, id: N = d.w, H = kind === 'flies' ? 3.2 : box;
      const wave = (f: number, k: number): N => sin(t.mul(id.mul(f).add(f)).add(id.mul(k)));
      const vel: N = kind === 'snow' ? vec3(t.mul(w.mul(2.6).add(0.25)), t.mul(id.mul(-0.7).sub(0.9)), t.mul(w.mul(1.1))) : kind === 'leaves' ? vec3(t.mul(w.mul(3.2)), t.mul(id.mul(-0.5).sub(0.55)), t.mul(w.mul(1.4))) : vec3(0);
      const amp = kind === 'snow' ? 0.35 : kind === 'leaves' ? 0.6 : 1.3, wob: N = vec3(wave(0.6, 40), wave(0.5, 70).mul(kind === 'flies' ? 0.4 : 0.15), wave(0.45, 90)).mul(amp);
      // Fireflies stay near the ground around the walker. The rest fill a box around the camera.
      const mid: N = kind === 'flies' ? vec3((env.centre as N).x, (env.fogBase as N).add(2.4), (env.centre as N).z) : env.centre, size: N = vec3(box, H, box), p: N = mod(d.xyz.mul(vec3(1, H / box, 1)).add(vel).add(wob).sub(mid).add(size.mul(0.5)), size).sub(size.mul(0.5)).add(mid);
      const near: N = varying(smoothstep(kind === 'flies' ? 2.5 : 0.5, kind === 'flies' ? 5 : 1.6, p.sub(cameraPosition).length()).mul(smoothstep(box * 0.5, box * 0.36, p.sub(env.centre as N).length())));
      if (kind === 'snow') { const s: N = id.mul(0.022).add(0.014); m.vertexNode = billboard(p, vec2(s, s), false); m.colorNode = mix(env.horizon as N, env.skyTop as N, 0.2).mul(1.5).add((env.sunColor as N).mul(0.22)); m.opacityNode = smoothstep(0.5, 0.1, uv().sub(0.5).length()).mul(near).mul(0.9); }
      else if (kind === 'leaves') {
        const spin: N = t.mul(id.mul(3).add(1.5)).add(id.mul(60)), q: N = positionGeometry.mul(0.11), c: N = cos(spin), s: N = sin(spin), e: N = sin(spin.mul(0.63)).mul(0.9), x: N = q.x.mul(c), yy: N = q.y.mul(e), zz: N = q.x.mul(s).add(q.y.mul(cos(spin.mul(0.63))));
        m.positionNode = p.add(vec3(x, yy, zz)); const g: N = uv().sub(0.5), shape: N = g.x.abs().mul(2.6).add(g.y.mul(g.y).mul(3.8));
        m.colorNode = mix(vec3(0.24, 0.1, 0.025), vec3(0.2, 0.16, 0.04), varying(id) as N).mul((env.horizon as N).mul(1.6).add((env.sunColor as N).mul(1.1))); m.opacityNode = smoothstep(0.92, 0.8, shape).mul(near);
      } else { m.vertexNode = billboard(p, vec2(0.075, 0.075), false); const blink: N = varying(smoothstep(0.35, 1, sin(t.mul(id.mul(0.9).add(0.7)).add(id.mul(80))))); m.colorNode = vec3(0.75, 1, 0.28).mul(smoothstep(0.5, 0, uv().sub(0.5).length()).pow(2)).mul(blink).mul(3.4); m.opacityNode = near.mul(blink); }
      const mesh = new THREE.InstancedMesh(quad(), m, count); for (let i = 0; i < count; i++) mesh.setMatrixAt(i, new THREE.Matrix4()); mesh.frustumCulled = false; mesh.renderOrder = 8; mesh.visible = false; mesh.name = kind; this.group.add(mesh);
      return mesh;
    };
    this.sets = { snow: make(2400, 20, 'snow'), leaves: make(150, 26, 'leaves'), flies: make(110, 30, 'flies') };
  }
  set(k: 'snow' | 'leaves' | 'flies', amount: number): void { const m = this.sets[k], full = k === 'snow' ? 2400 : k === 'leaves' ? 150 : 110; m.count = Math.floor(full * Math.min(1, amount)); m.visible = m.count > 0; }
}

/** Seeded, so that the same camera always gives the same picture. */
const rnd = makeRng(4111);

/** Crowns of water where drops strike the ground near the camera. */
export class Splashes {
  readonly mesh: THREE.InstancedMesh;
  private readonly a: THREE.InstancedBufferAttribute; private i = 0; private owed = 0;
  constructor(private readonly cap = 360) {
    this.a = new THREE.InstancedBufferAttribute(new Float32Array(cap * 4).fill(-99), 4); this.a.setUsage(THREE.DynamicDrawUsage);
    const m = new THREE.MeshBasicNodeMaterial({ transparent: true, depthWrite: false }), d: N = instancedBufferAttribute(this.a, 'vec4'), t: N = varying((env.time as N).sub(d.w).div(0.24)), q: N = uv();
    m.vertexNode = billboard(d.xyz, vec2(0.085, 0.06), true);
    // A burst that opens outward and thins, over a bright foot.
    const x: N = q.x.sub(0.5).mul(2).abs(), edge: N = t.mul(0.75).add(0.12), wall: N = smoothstep(0.22, 0, x.sub(edge.mul(q.y.mul(0.6).add(0.5))).abs()).mul(smoothstep(t.mul(1.6).min(1), 0, q.y)), body: N = wall.mul(0.7).add(smoothstep(edge, 0, x).mul(smoothstep(0.16, 0, q.y)).mul(0.7));
    m.colorNode = mix(vec3(0.55, 0.6, 0.65), vec3(0.26, 0.31, 0.38), env.night as N); m.opacityNode = body.mul(step(t, 1)).mul(step(0, t)).mul(float(1).sub(t)).mul(0.6);
    this.mesh = new THREE.InstancedMesh(quad(), m, cap); this.mesh.frustumCulled = false; this.mesh.renderOrder = 7; this.mesh.visible = false;
  }
  update(c: THREE.Vector3, rain: number, time: number, dt: number, ground: (x: number, z: number) => number): void {
    this.mesh.visible = rain > 0.05; if (!this.mesh.visible) return;
    this.owed = Math.min(80, this.owed + rain * 1100 * dt);
    while (this.owed > 1) { this.owed--; const a = rnd() * 6.283, r = Math.sqrt(rnd()) * 13 + 0.6, x = c.x + Math.sin(a) * r, z = c.z + Math.cos(a) * r; this.a.setXYZW(this.i, x, ground(x, z) + 0.012, z, time - rnd() * dt); this.i = (this.i + 1) % this.cap; }
    this.a.needsUpdate = true;
  }
}

/** Rain and drifting motes share one wrapping volume that follows the camera, animated entirely on the GPU. */
export class Precipitation {
  readonly rain: THREE.InstancedMesh;
  readonly motes: THREE.InstancedMesh;
  constructor() {
    const make = (count: number, box: number, streak: boolean): THREE.InstancedMesh => {
      const a = new THREE.InstancedBufferAttribute(new Float32Array(count * 4), 4);
      for (let i = 0; i < count; i++) a.setXYZW(i, rnd() * box, rnd() * box, rnd() * box, rnd());
      const m = new THREE.MeshBasicNodeMaterial({ transparent: true, depthWrite: false, fog: false, blending: streak ? THREE.NormalBlending : THREE.AdditiveBlending }), d: N = instancedBufferAttribute(a, 'vec4'), t: N = env.time;
      const vel: N = streak ? vec3((env.wind as N).mul(5.5), float(-15).sub(d.w.mul(5)), (env.wind as N).mul(2.2)) : vec3(sin(t.mul(0.21).add(d.w.mul(30))).mul(0.02).add(0.14), 0.035, 0.05);
      const base: N = d.xyz.add(vel.mul(t)), p: N = mod(base.sub(env.centre as N).add(box / 2), box).sub(box / 2).add(env.centre as N);
      if (streak) { const near: N = varying(smoothstep(1.2, 4, p.sub(cameraPosition).length())); const lean: N = vec3((env.wind as N).mul(5.5), -17, (env.wind as N).mul(2.2)).normalize().mul(positionGeometry.y.mul(-0.62)), to: N = cameraPosition.sub(p), side: N = vec3(to.z, 0, to.x.negate()).normalize().mul(positionGeometry.x.mul(mix(0.009, 0.018, env.over as N))); m.vertexNode = (cameraProjectionMatrix as N).mul((cameraViewMatrix as N).mul(vec4(p.add(lean).add(side), 1))); m.colorNode = mix(vec3(0.42, 0.47, 0.52), vec3(0.2, 0.25, 0.32), env.night as N); m.opacityNode = smoothstep(0.5, 0, uv().y.sub(0.5).abs()).mul(near).mul(0.3); } else { m.vertexNode = billboard(p, vec2(0.028, 0.028), false); m.colorNode = (env.sunColor as N).mul(0.35); m.opacityNode = smoothstep(0.5, 0.1, uv().sub(0.5).length()).mul(sin(t.mul(0.8).add(d.w.mul(40))).mul(0.4).add(0.5)); }
      const mesh = new THREE.InstancedMesh(quad(), m, count); mesh.frustumCulled = false; mesh.renderOrder = 8;
      return mesh;
    };
    this.rain = make(2600, 26, true); this.motes = make(500, 22, false); this.rain.visible = false;
  }
  set(rain: number): void { this.rain.visible = rain > 0.03; this.rain.count = Math.floor(2600 * Math.min(1, rain)); this.motes.visible = rain < 0.3; }
}
