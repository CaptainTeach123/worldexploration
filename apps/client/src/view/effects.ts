import * as THREE from 'three/webgpu';
import { cameraPosition, float, instancedBufferAttribute, mix, mod, positionGeometry, sin, smoothstep, texture, uv, varying, vec2, vec3, vec4, cameraViewMatrix, cameraProjectionMatrix } from 'three/tsl';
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
  m.colorNode = vec3(1, 0.5, 0.17).mul(fall).mul(0.5).mul((env.windows as N).div(2.6)).mul(dist.mul(-0.0028).exp()).mul(smoothstep(1.5, 9, dist)); m.opacityNode = fall;
  const mesh = new THREE.InstancedMesh(quad(), m, L.length); mesh.frustumCulled = false; mesh.renderOrder = 6; mesh.name = 'halos';
  return mesh;
}

/** Rain and drifting motes share one wrapping volume that follows the camera, animated entirely on the GPU. */
export class Precipitation {
  readonly rain: THREE.InstancedMesh;
  readonly motes: THREE.InstancedMesh;
  constructor() {
    const make = (count: number, box: number, streak: boolean): THREE.InstancedMesh => {
      const a = new THREE.InstancedBufferAttribute(new Float32Array(count * 4), 4);
      for (let i = 0; i < count; i++) a.setXYZW(i, Math.random() * box, Math.random() * box, Math.random() * box, Math.random());
      const m = new THREE.MeshBasicNodeMaterial({ transparent: true, depthWrite: false, fog: false, blending: streak ? THREE.NormalBlending : THREE.AdditiveBlending }), d: N = instancedBufferAttribute(a, 'vec4'), t: N = env.time;
      const vel: N = streak ? vec3((env.wind as N).mul(3), float(-15).sub(d.w.mul(5)), (env.wind as N).mul(1.2)) : vec3(sin(t.mul(0.21).add(d.w.mul(30))).mul(0.02).add(0.14), 0.035, 0.05);
      const base: N = d.xyz.add(vel.mul(t)), p: N = mod(base.sub(cameraPosition).add(box / 2), box).sub(box / 2).add(cameraPosition);
      if (streak) { const near: N = varying(smoothstep(1.2, 4, p.sub(cameraPosition).length())); m.vertexNode = billboard(p, vec2(0.009, 0.5), true); m.colorNode = mix(vec3(0.42, 0.47, 0.52), vec3(0.2, 0.25, 0.32), env.night as N); m.opacityNode = smoothstep(0.5, 0, uv().y.sub(0.5).abs()).mul(near).mul(0.3); } else { m.vertexNode = billboard(p, vec2(0.028, 0.028), false); m.colorNode = (env.sunColor as N).mul(0.35); m.opacityNode = smoothstep(0.5, 0.1, uv().sub(0.5).length()).mul(sin(t.mul(0.8).add(d.w.mul(40))).mul(0.4).add(0.5)); }
      const mesh = new THREE.InstancedMesh(quad(), m, count); mesh.frustumCulled = false; mesh.renderOrder = 8;
      return mesh;
    };
    this.rain = make(2600, 26, true); this.motes = make(500, 22, false); this.rain.visible = false;
  }
  set(rain: number): void { this.rain.visible = rain > 0.03; this.rain.count = Math.floor(2600 * Math.min(1, rain)); this.motes.visible = rain < 0.3; }
}
