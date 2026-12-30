import * as THREE from 'three/webgpu';
import { atan, dot, exp, float, Fn, getViewPosition, interleavedGradientNoise, Loop, max, min, mix, pass, renderOutput, rtt, screenCoordinate, screenSize, screenUV, smoothstep, step, texture, uniform, vec2, vec3, vec4 } from 'three/tsl';
import { bloom } from 'three/addons/tsl/display/BloomNode.js';
import { fxaa } from 'three/addons/tsl/display/FXAANode.js';
import { ao } from 'three/addons/tsl/display/GTAONode.js';
import { env, features, noiseTexture } from './env';
import type { LightPool } from './lightPool';
import type { Quality } from './quality';

// eslint-disable-next-line @typescript-eslint/no-explicit-any
type N = any;

/** Owns the GPU device and the cinematic post chain. WebGPU where available, WebGL2 otherwise. */
export class NocturneRenderer {
  readonly three: THREE.WebGPURenderer;
  readonly scene = new THREE.Scene();
  readonly camera = new THREE.PerspectiveCamera(56, 16 / 9, 0.12, 2400);
  /** Screen effects that gameplay may drive, all 0..1. */
  readonly fx = { hurt: uniform(0), fade: uniform(0), grey: uniform(0) };
  resolutionScale = 1;
  onLens: () => void = () => {};
  private pipeline: THREE.RenderPipeline | null = null;

  constructor(canvas: HTMLCanvasElement, readonly quality: Quality, forceWebGL = false) {
    this.three = new THREE.WebGPURenderer({ canvas, antialias: false, forceWebGL, powerPreference: 'high-performance' });
    this.three.toneMapping = THREE.AgXToneMapping;
    this.three.shadowMap.enabled = true; this.three.shadowMap.type = THREE.PCFShadowMap;
  }
  async init(): Promise<void> { await this.three.init(); this.three.info.autoReset = false; }
  get backend(): 'webgpu' | 'webgl2' { return (this.three.backend as { isWebGPUBackend?: boolean }).isWebGPUBackend ? 'webgpu' : 'webgl2'; }

  buildPipeline(pool: LightPool): void {
    const q = this.quality, p = pass(this.scene, this.camera, { samples: q.samples });
    // One non-finite pixel becomes a glowing ball once bloom has blurred it, so nothing outside a sane range gets past here.
    const raw: N = min(max((p.getTextureNode() as N).rgb, vec3(0)), vec3(60000)); let c: N = vec4(raw.mul(min(1, float(120).div(max(max(raw.r, raw.g), max(raw.b, 0.001))))), 1);
    const depth: N = p.getTextureNode('depth');
    if (q.ao) {
      const a = ao(depth, null as N, this.camera);
      a.resolutionScale = 0.5; a.radius.value = 0.7; a.scale.value = 1.25; a.thickness.value = 1; a.samples.value = 10;
      // Lit fog and flames are bright, so fade occlusion out of highlights.
      const lum: N = dot(c.rgb, vec3(0.3, 0.6, 0.1));
      c = vec4(c.rgb.mul(mix(a.getTextureNode().r, float(1), smoothstep(0.5, 1.6, lum))), 1);
    }
    if (features.volumetric) c = this.volumetric(c, depth, pool);
    const air: N = this.airlight(depth, pool);
    c = vec4(c.rgb.add(air), 1);
    if (q.shafts) c = vec4(c.rgb.add(this.shafts(depth)), 1);
    if (q.bloom) c = c.add(bloom(c, 0.34, 0.75, 0.95));
    const toned: N = renderOutput(c, THREE.AgXToneMapping, THREE.SRGBColorSpace);
    const out: N = Fn(() => {
      const v: N = toned.toVar(), g: N = dot(v.rgb, vec3(0.3, 0.59, 0.11)).toVar();
      // Restrained grade: contrast curve, cool shadows and warm highlights.
      let r: N = mix(vec3(g), v.rgb, 1.26);
      r = mix(r, r.mul(r).mul(float(3).sub(r.mul(2))), 0.42);
      r = r.mul(mix(vec3(0.93, 0.99, 1.07), vec3(1.05, 1.0, 0.93), smoothstep(0.08, 0.6, g)));
      const d: N = screenUV.sub(0.5).length();
      r = r.mul(float(1).sub(smoothstep(0.38, 0.95, d).mul(0.55)));
      r = mix(r, vec3(g.mul(0.55)), (this.fx.grey as N).mul(0.8));
      r = mix(r, vec3(0.16, 0.012, 0.008), (this.fx.hurt as N).mul(smoothstep(0.25, 0.75, d)));
      // Dither away the bands that slow gradients leave in dark skies and fog.
      const g2: N = interleavedGradientNoise(screenCoordinate.xy.add((env.time as N).mul(60).floor().mod(64).mul(5.588)));
      return vec4(r.mul(float(1).sub(this.fx.fade as N)).add(g2.sub(0.5).mul(1.6 / 255)), 1);
    })();
    const pipe = new THREE.RenderPipeline(this.three);
    pipe.outputColorTransform = false;
    pipe.outputNode = fxaa(out);
    this.pipeline = pipe;
  }

  private readonly sun = { at: uniform(new THREE.Vector2()), power: uniform(0) };
  private readonly v = new THREE.Vector3();
  /** Shafts of light: open sky smeared outward from the sun or moon, so that trunks and towers cut through it. */
  private shafts(depth: N): N {
    const { at, power } = this.sun, STEPS = 26;
    return Fn(() => {
      const stride: N = (at as N).sub(screenUV).div(STEPS).mul(0.92), jit: N = interleavedGradientNoise(screenCoordinate.xy), p: N = screenUV.add(stride.mul(jit)).toVar(), sum: N = float(0).toVar(), w: N = float(1).toVar();
      Loop(STEPS, () => {
        const inside: N = smoothstep(0, 0.03, p.x).mul(smoothstep(1, 0.97, p.x)).mul(smoothstep(0, 0.03, p.y)).mul(smoothstep(1, 0.97, p.y));
        sum.addAssign(smoothstep(0.9990, 0.9999, depth.sample(p).r).mul(w).mul(inside)); w.mulAssign(0.95); p.addAssign(stride);
      });
      const near: N = smoothstep(0.95, 0, (at as N).sub(screenUV).mul(vec2(1.6, 1)).length());
      return (env.sunColor as N).mul(sum.div(STEPS)).mul(near.mul(near)).mul(power);
    })();
  }

  /**
   * Drifting banks of ground mist and curtains of rain, marched at half resolution through a slab
   * above the ground and blended back with regard to depth, so that edges stay crisp.
   */
  private volumetric(scene: N, depth: N, pool: LightPool): N {
    const eye: N = uniform(this.camera.position), toWorld: N = uniform(this.camera.matrixWorld), unproject: N = uniform(this.camera.projectionMatrixInverse), nz = noiseTexture(), STEPS = features.volumeSteps, T: N = env.time;
    const march: N = Fn(() => {
      const view: N = getViewPosition(screenUV, depth.sample(screenUV).r, unproject), dist: N = view.length().toVar(), dir: N = toWorld.mul(vec4(view.div(dist.max(0.001)), 0)).xyz.normalize().toVar();
      // Clip the ray to the layer that holds mist.
      const lo: N = (env.fogBase as N).sub(9), hi: N = (env.fogBase as N).add(15), iy: N = float(1).div(mix(float(-1), float(1), step(0, dir.y)).mul(dir.y.abs().max(0.0006))), a: N = lo.sub(eye.y).mul(iy), b: N = hi.sub(eye.y).mul(iy);
      const t0: N = min(a, b).max(0.6).toVar(), t1: N = max(a, b).min(dist).min(150).toVar(), span: N = t1.sub(t0).max(0).toVar();
      const jit: N = interleavedGradientNoise(screenCoordinate.xy), trans: N = float(1).toVar(), sum: N = vec3(0).toVar();
      const cs: N = dot(dir, env.sunDir as N), phase: N = float(0.68).div(float(1.32).sub(cs.mul(1.1)).max(0.05).pow(1.5)).mul(0.5), amb: N = mix(env.horizon as N, env.skyTop as N, 0.5).mul(1.08), sun: N = (env.sunColor as N).mul(phase).mul(0.25).add(vec3(0.5, 0.58, 0.9).mul(env.flash as N).mul(0.12));
      Loop(STEPS, ({ i }: { i: N }) => {
        // Steps lengthen with distance, where detail matters less.
        const u: N = float(i).add(jit).div(STEPS), t: N = t0.add(span.mul(u.mul(u).mul(0.65).add(u.mul(0.35)))), dt: N = span.div(STEPS).mul(u.mul(1.3).add(0.35)), p: N = eye.add(dir.mul(t)).toVar(), h: N = p.y.sub(env.fogBase as N);
        const n1: N = texture(nz, p.xz.mul(0.0115).add(vec2(T.mul(0.0052), T.mul(0.0021))).add(p.y.mul(0.006))).r, n2: N = texture(nz, p.xz.mul(0.046).add(vec2(T.mul(-0.011), T.mul(0.008))).add(p.y.mul(0.03))).g;
        const bank: N = smoothstep(0.43, 0.78, n1.mul(0.72).add(n2.mul(0.34))), low: N = exp(h.max(0).mul(-0.36)).mul(smoothstep(-9, -2, h));
        // Rain hangs in slanting sheets that cross the view.
        const sheet: N = texture(nz, vec2(p.x.add(p.z.mul(0.6)).mul(0.012).add(T.mul(0.03)), p.y.mul(0.012).add(T.mul(0.22)))).r, wet: N = smoothstep(0.42, 0.75, sheet).mul(env.rain as N).mul(0.012);
        const sigma: N = bank.mul(low).mul(env.mist as N).mul(0.085).add(low.mul(env.mist as N).mul(0.0035)).add(wet).mul(float(1).sub(env.indoor as N)), tr: N = exp(sigma.mul(dt).negate());
        // Where a canopy breaks the sun, the gaps stand in the mist as slanting shafts.
        const sd: N = env.sunDir, at: N = p.xz.sub(sd.xz.div(sd.y.max(0.2)).mul(p.y)), gap: N = smoothstep(0.42, 0.6, texture(nz, at.mul(0.034)).r.mul(0.72).add(texture(nz, at.mul(0.13)).r.mul(0.3))), beam: N = mix(1, gap.mul(2.1), (env.canopy as N).mul(1.4).min(1));
        // Lanterns and fires light the banks from within.
        const glow: N = vec3(0).toVar();
        Loop({ start: 0, end: 4, name: 'l', type: 'int' } as N, (q: N) => { const L: N = pool.nearPos.element(q.l), C: N = pool.nearCol.element(q.l), v: N = L.xyz.sub(p), d2: N = dot(v, v); glow.addAssign(C.rgb.mul(C.w.mul(0.75).add(0.25)).div(d2.add(1.4)).mul(smoothstep(L.w.mul(L.w), 0, d2))); });
        // Light dies towards the bottom of a thick bank.
        sum.addAssign(amb.mul(mix(0.62, 1.08, smoothstep(-1, 6, h))).add(sun.mul(beam)).add(glow.mul(0.16)).mul(trans).mul(float(1).sub(tr))); trans.mulAssign(tr);
      });
      return vec4(sum, trans);
    })();
    const half: N = rtt(march, null, null, { resolutionScale: 0.5, depthBuffer: false, type: THREE.HalfFloatType });
    return Fn(() => {
      const px: N = vec2(1).div(screenSize).mul(1.6), z = (o: N): N => getViewPosition(screenUV.add(o), depth.sample(screenUV.add(o)).r, unproject).z, z0: N = z(vec2(0)).toVar(), acc: N = half.sample(screenUV).toVar(), w: N = float(1).toVar();
      for (const [x, y] of [[-1, -1], [1, -1], [-1, 1], [1, 1], [0, 1.9], [0, -1.9], [1.9, 0], [-1.9, 0]]) { const o: N = px.mul(vec2(x, y)), k: N = exp(z(o).sub(z0).abs().div(z0.abs().mul(0.05).add(0.15)).negate()); acc.addAssign(half.sample(screenUV.add(o)).mul(k)); w.addAssign(k); }
      const v: N = acc.div(w);
      return vec4(scene.rgb.mul(v.a).add(v.rgb), 1);
    })();
  }

  /** Light scattered towards the eye by fog around each lamp: a closed-form integral, with no ray marching. */
  private airlight(depth: N, pool: LightPool): N {
    // In a post pass the built-in camera nodes describe the full-screen quad, so bind the scene camera explicitly.
    const eye: N = uniform(this.camera.position), toWorld: N = uniform(this.camera.matrixWorld), unproject: N = uniform(this.camera.projectionMatrixInverse);
    return Fn(() => {
      const view: N = getViewPosition(screenUV, depth.r, unproject), dist: N = view.length().toVar();
      const dir: N = toWorld.mul(vec4(view.div(dist.max(0.001)), 0)).xyz.normalize().toVar();
      const sum: N = vec3(0).toVar();
      Loop(pool.count, ({ i }: { i: N }) => {
        const P: N = pool.posU.element(i), C: N = pool.colU.element(i);
        const l: N = P.xyz.sub(eye), b: N = dot(l, dir), h: N = dot(l, l).sub(b.mul(b)).max(0).add(0.22).sqrt().toVar();
        const s: N = atan(dist.sub(b).div(h)).add(atan(b.div(h))).div(h);
        sum.addAssign(C.rgb.mul(C.w).mul(s).mul(smoothstep(P.w, 0, h)).mul(exp(l.length().mul(-0.018))));
      });
      return sum.mul((env.fogDensity as N).mul(features.volumetric ? 0.046 : 0.062).add(0.00014));
    })();
  }

  setSize(w: number, h: number): void {
    const q = this.quality;
    this.three.setPixelRatio(Math.min(devicePixelRatio, 2) * Math.min(1, q.pixelRatio) * this.resolutionScale * (q.pixelRatio > 1 ? Math.min(1, q.pixelRatio / devicePixelRatio + 0.4) : 1));
    this.three.setSize(w, h);
    this.camera.aspect = w / h; this.camera.updateProjectionMatrix(); this.onLens();
  }
  render(exposure: number): void {
    this.three.info.reset();
    const c = this.camera, dir = env.sunDir.value as THREE.Vector3, facing = this.v.set(0, 0, -1).transformDirection(c.matrixWorld).dot(dir);
    this.v.copy(dir).multiplyScalar(500).add(c.position).project(c); this.sun.at.value.set(this.v.x * 0.5 + 0.5, 0.5 - this.v.y * 0.5);
    this.sun.power.value = Math.max(0, Math.min(1, (facing - 0.15) * 2)) * Math.min(1, (env.fogDensity.value as number) * 95) * 1.1;
    this.three.toneMappingExposure = exposure;
    if (this.pipeline) this.pipeline.render(); else this.three.render(this.scene, this.camera);
  }
}
