import * as THREE from 'three/webgpu';
import { atan, dot, exp, float, Fn, getViewPosition, interleavedGradientNoise, Loop, mix, pass, renderOutput, screenCoordinate, screenUV, smoothstep, uniform, vec2, vec3, vec4 } from 'three/tsl';
import { bloom } from 'three/addons/tsl/display/BloomNode.js';
import { fxaa } from 'three/addons/tsl/display/FXAANode.js';
import { ao } from 'three/addons/tsl/display/GTAONode.js';
import { env } from './env';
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
    let c: N = p.getTextureNode();
    const depth: N = p.getTextureNode('depth');
    if (q.ao) {
      const a = ao(depth, null as N, this.camera);
      a.resolutionScale = 0.5; a.radius.value = 0.7; a.scale.value = 1.25; a.thickness.value = 1; a.samples.value = 10;
      // Lit fog and flames are bright, so fade occlusion out of highlights.
      const lum: N = dot(c.rgb, vec3(0.3, 0.6, 0.1));
      c = vec4(c.rgb.mul(mix(a.getTextureNode().r, float(1), smoothstep(0.5, 1.6, lum))), 1);
    }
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
      return vec4(r.mul(float(1).sub(this.fx.fade as N)), 1);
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
      const step: N = (at as N).sub(screenUV).div(STEPS).mul(0.92), jit: N = interleavedGradientNoise(screenCoordinate.xy), p: N = screenUV.add(step.mul(jit)).toVar(), sum: N = float(0).toVar(), w: N = float(1).toVar();
      Loop(STEPS, () => {
        const inside: N = smoothstep(0, 0.03, p.x).mul(smoothstep(1, 0.97, p.x)).mul(smoothstep(0, 0.03, p.y)).mul(smoothstep(1, 0.97, p.y));
        sum.addAssign(smoothstep(0.9990, 0.9999, depth.sample(p).r).mul(w).mul(inside)); w.mulAssign(0.95); p.addAssign(step);
      });
      const near: N = smoothstep(0.95, 0, (at as N).sub(screenUV).mul(vec2(1.6, 1)).length());
      return (env.sunColor as N).mul(sum.div(STEPS)).mul(near.mul(near)).mul(power);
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
      return sum.mul((env.fogDensity as N).mul(0.062).add(0.00016));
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
