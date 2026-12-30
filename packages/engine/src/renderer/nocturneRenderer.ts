import * as THREE from 'three/webgpu';
import { atan, Break, cross, dFdx, dFdy, dot, exp, float, Fn, getScreenPosition, getViewPosition, If, interleavedGradientNoise, Loop, max, min, mix, mrt, output, pass, rand, renderOutput, rtt, screenCoordinate, screenSize, screenUV, smoothstep, step, texture, uniform, vec2, vec3, vec4 } from 'three/tsl';
import { bloom } from 'three/addons/tsl/display/BloomNode.js';
import { fxaa } from 'three/addons/tsl/display/FXAANode.js';
import { ao } from 'three/addons/tsl/display/GTAONode.js';
import { smaa } from 'three/addons/tsl/display/SMAANode.js';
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
    // Wet ground also writes how strongly it mirrors, and which way it faces, so that the street can be reflected in it.
    // Solid things clear that again where they stand in front, while mist and glows let it through.
    if (q.reflect) { const m = mrt({ output, gloss: Fn((_: unknown, b: N) => vec4(0, 0, 0, b.material.transparent ? 0 : 1))() }); m.setBlendMode('gloss', new THREE.BlendMode(THREE.NormalBlending)); p.setMRT(m); p.getTexture('gloss').type = THREE.UnsignedByteType; }
    // One non-finite pixel becomes a glowing ball once bloom has blurred it, so nothing outside a sane range gets past here.
    const raw: N = min(max((p.getTextureNode() as N).rgb, vec3(0)), vec3(60000)); let c: N = vec4(raw.mul(min(1, float(120).div(max(max(raw.r, raw.g), max(raw.b, 0.001))))), 1);
    const depth: N = p.getTextureNode('depth');
    if (q.ao || q.contact) c = vec4(c.rgb.mul(this.occlusion(c, depth)), 1);
    if (q.reflect) c = this.reflections(c, p.getTextureNode('gloss'), depth);
    if (features.volumetric) c = this.volumetric(c, depth, pool);
    const air: N = this.airlight(depth, pool);
    c = vec4(c.rgb.add(air), 1);
    if (q.shafts) c = vec4(c.rgb.add(this.shafts(depth)), 1);
    if (q.bloom) c = c.add(bloom(c, 0.34, 0.75, 0.95));
    const toned: N = renderOutput(c, THREE.AgXToneMapping, THREE.SRGBColorSpace);
    const graded: N = Fn(() => {
      const v: N = toned.toVar(), g: N = dot(v.rgb, vec3(0.3, 0.59, 0.11)).toVar();
      // Gritty grade: silver left in the print. Greens, blues and ochres drain, while firelight and blood keep their colour.
      const hot: N = smoothstep(0.16, 0.5, v.r.sub(v.b)).mul(smoothstep(0.25, 0.7, v.r)).toVar();
      let r: N = mix(vec3(g), v.rgb, mix(float(0.74), float(1.08), hot));
      r = mix(r, r.mul(r).mul(float(3).sub(r.mul(2))), mix(0.72, 0.5, env.night as N));
      r = r.mul(mix(vec3(0.94, 0.985, 1.035), vec3(1.0, 0.99, 0.955), smoothstep(0.08, 0.6, g)));
      // By night the shadows go to cold slate, so that every flame looks like the last one.
      const cold: N = mix(vec3(g).mul(vec3(0.74, 0.96, 1.26)), r, hot.mul(0.9).add(0.3).max(smoothstep(0.42, 0.72, g)).min(1));
      r = mix(r, cold, (env.night as N).mul(0.8));
      // Bright light keeps the amber of its flame.
      r = mix(r, r.mul(vec3(1.1, 0.96, 0.72)), smoothstep(0.55, 0.95, g).mul(env.night as N).mul(smoothstep(0.03, -0.06, v.b.sub(v.r))));
      return vec4(r.clamp(0, 1), 1);
    })();
    const clean: N = q.smaa ? smaa(graded) : fxaa(graded), smooth: N = q.smaa ? (clean as { getTextureNode(): N }).getTextureNode() : rtt(clean, null, null, { depthBuffer: false });
    const out: N = Fn(() => {
      const r: N = smooth.sample(screenUV).rgb.toVar(), px: N = vec2(1).div(screenSize), g: N = dot(r, vec3(0.3, 0.59, 0.11)).toVar();
      if (q.sharpen > 0) {
        // Contrast-adaptive sharpening gives back the detail that edge smoothing takes, and leaves edges alone that are already hard.
        const a: N = smooth.sample(screenUV.add(px.mul(vec2(1, 0)))).rgb, b: N = smooth.sample(screenUV.sub(px.mul(vec2(1, 0)))).rgb, c: N = smooth.sample(screenUV.add(px.mul(vec2(0, 1)))).rgb, d: N = smooth.sample(screenUV.sub(px.mul(vec2(0, 1)))).rgb;
        const lo: N = min(min(a, b), min(min(c, d), r)), hi: N = max(max(a, b), max(max(c, d), r)), w: N = min(lo, vec3(1).sub(hi)).div(hi.max(0.004)).clamp(0, 1).sqrt().mul(-q.sharpen / 4).mul(float(1).sub(a.add(b).add(c).add(d).mul(0.25).sub(r).abs().div(hi.sub(lo).max(0.004)).clamp(0, 1).mul(0.75)));
        r.assign(a.add(b).add(c).add(d).mul(w).add(r).div(w.mul(4).add(1)).clamp(lo.mul(0.9), hi.mul(1.1)));
      }
      const d: N = screenUV.sub(0.5).length();
      r.mulAssign(float(1).sub(smoothstep(0.4, 0.95, d).mul(0.55)));
      r.assign(mix(r, vec3(g.mul(0.55)), (this.fx.grey as N).mul(0.8)));
      r.assign(mix(r, vec3(0.16, 0.012, 0.008), (this.fx.hurt as N).mul(smoothstep(0.25, 0.75, d))));
      // Film grain, strongest in the middle tones, which also hides the bands that slow gradients leave in dark skies and fog.
      const at: N = screenCoordinate.xy.add((env.time as N).mul(60).floor().mod(64).mul(5.588)), grain: N = rand(at.div(977)).add(rand(at.yx.div(613).add(0.37))).sub(1);
      return vec4(r.mul(float(1).sub(this.fx.fade as N)).add(grain.mul(smoothstep(0, 0.3, g).mul(smoothstep(1, 0.5, g)).mul(6).add(2).div(255))), 1);
    })();
    const pipe = new THREE.RenderPipeline(this.three);
    pipe.outputColorTransform = false;
    pipe.outputNode = out;
    this.pipeline = pipe;
  }

  /** Direction to the sun or moon, and how much of the light it gives, for shadows traced on screen. */
  private readonly keyDir = uniform(new THREE.Vector3(0, 1, 0));
  private readonly keyShare = uniform(0.5);
  /**
   * What the shadow map and the baked sky are too coarse to hold: creases and hollows at two radii, and short
   * shadows traced towards the key light where a foot, a stem or a moulding touches something.
   */
  private occlusion(scene: N, depth: N): N {
    const q = this.quality, gtao = (radius: number, scale: number, res: number, samples: number): N => { const a = ao(depth, null as N, this.camera); a.resolutionScale = res; a.radius.value = radius; a.scale.value = scale; a.thickness.value = radius * 1.4; a.samples.value = samples; return a.getTextureNode(); };
    const small: N = q.ao ? gtao(0.45, 1.15, 0.5, 9) : null, wide: N = q.ao ? gtao(2.6, 0.9, 0.35, 12) : null;
    const project: N = uniform(this.camera.projectionMatrix), unproject: N = uniform(this.camera.projectionMatrixInverse), px: N = vec2(1).div(screenSize);
    const touch: N = q.contact ? rtt(Fn(() => {
      const at = (uv: N): N => getViewPosition(uv, depth.sample(uv).r, unproject), P: N = at(screenUV).toVar(), far: N = P.z.negate().toVar(), STEPS = 10, reach: N = far.mul(0.022).add(0.1).min(0.7), step_: N = (this.keyDir as N).mul(reach.div(STEPS)).toVar(), hit: N = float(0).toVar(), jit: N = interleavedGradientNoise(screenCoordinate.xy).add(0.35);
      const flat: N = cross(dFdx(P) as N, dFdy(P) as N).toVar(), facing: N = dot(flat.mul(mix(float(-1), float(1), step(0, flat.z))).div(flat.length().max(1e-7)), this.keyDir as N).toVar();
      If(far.lessThan(60).and(facing.greaterThan(0.04)), () => {
        Loop(STEPS, ({ i }: { i: N }) => {
          const p: N = P.add(step_.mul(float(i).add(jit))).toVar(), gap: N = at(getScreenPosition(p, project)).z.sub(p.z);
          // Something stands between this point and the light, close enough to be the thing it touches.
          hit.assign(hit.max(smoothstep(reach.mul(0.03).add(far.mul(0.0012)), reach.mul(0.14).add(far.mul(0.0012)), gap).mul(smoothstep(reach.mul(1.1), reach.mul(0.5), gap)).mul(float(1).sub(float(i).div(STEPS).mul(0.6)))));
        });
      });
      return vec4(hit.mul(smoothstep(60, 35, far)).mul(smoothstep(0.04, 0.3, facing)), 0, 0, 1);
    })(), null, null, { depthBuffer: false, type: THREE.UnsignedByteType }) : null;
    return Fn(() => {
      const at = (uv: N): N => getViewPosition(uv, depth.sample(uv).r, unproject), P: N = at(screenUV).toVar(), far: N = P.z.negate().toVar(), out: N = vec3(1).toVar();
      // Fog lies in front of what it hides, and flames are not shaded, so both keep occlusion out.
      const lum: N = dot(scene.rgb, vec3(0.3, 0.6, 0.1)), keep: N = exp(far.mul(env.fogDensity as N).mul(-1.6)).mul(smoothstep(1.6, 0.5, lum)).toVar();
      if (q.ao) {
        // Four taps across the noise pattern of the half-size picture. Light that has bounced in a crease is warmer, so the darkest parts keep a little red.
        const soft = (t: N, k: number): N => { let s: N = t.sample(screenUV).r; for (const [x, y] of [[1, 0.4], [-0.4, 1], [-1, -0.4], [0.4, -1]]) s = s.add(t.sample(screenUV.add(px.mul(vec2(x * k, y * k)))).r); return s.div(5); };
        const o: N = soft(small, 2).mul(mix(1, soft(wide, 4), smoothstep(90, 40, far).mul(0.8))).toVar();
        out.mulAssign(mix(vec3(1), vec3(o.pow(0.86), o.pow(0.94), o), keep));
      }
      if (q.contact) {
        const wash: N = float(0).toVar(); for (let y = -1; y <= 1; y++) for (let x = -1; x <= 1; x++) wash.addAssign(touch.sample(screenUV.add(px.mul(vec2(x, y)))).r);
        out.mulAssign(float(1).sub(wash.div(9).mul(this.keyShare as N).mul(keep)));
      }
      return out;
    })();
  }

  /** Lamps, façades and trunks mirrored in puddles and wet paving, traced through the picture itself. What it cannot find is left to the sky. */
  private reflections(scene: N, gloss: N, depth: N): N {
    const project: N = uniform(this.camera.projectionMatrix), unproject: N = uniform(this.camera.projectionMatrixInverse), toView: N = uniform(this.camera.matrixWorldInverse), STEPS = 22;
    const colour: N = rtt(scene, null, null, { depthBuffer: false, type: THREE.HalfFloatType });
    const traced: N = rtt(Fn(() => {
      const at = (uv: N): N => getViewPosition(uv, depth.sample(uv).r, unproject), g: N = gloss.sample(screenUV).toVar(), out: N = vec4(0).toVar();
      If(g.r.greaterThan(0.012), () => {
        const P: N = at(screenUV).toVar(), nxz: N = g.gb.mul(2).sub(1), n: N = toView.mul(vec4(nxz.x, float(1).sub(dot(nxz, nxz)).max(0.05).sqrt(), nxz.y, 0)).xyz.normalize(), R: N = P.normalize().reflect(n).toVar(), jit: N = interleavedGradientNoise(screenCoordinate.xy).toVar(), found: N = float(0).toVar(), lo: N = float(0).toVar(), hi: N = float(0).toVar();
        const start: N = P.z.negate().mul(0.004).add(0.03), total: N = 46, along = (u: N): N => start.add(u.mul(u).mul(u.mul(0.75).add(0.25)).mul(total));
        Loop(STEPS, ({ i }: { i: N }) => {
          const t: N = along(float(i).add(jit).div(STEPS)).toVar(), q: N = P.add(R.mul(t)).toVar(), uv: N = getScreenPosition(q, project).toVar(), gap: N = at(uv).z.sub(q.z).toVar();
          If(uv.x.lessThan(0).or(uv.x.greaterThan(1)).or(uv.y.lessThan(0)).or(uv.y.greaterThan(1)).or(q.z.greaterThan(-0.1)), () => { Break(); });
          If(gap.greaterThan(0).and(gap.lessThan(t.sub(lo).mul(1.3).add(0.25))), () => { hi.assign(t); found.assign(1); Break(); });
          lo.assign(t);
        });
        If(found.greaterThan(0.5), () => {
          Loop(5, () => { const mid: N = lo.add(hi).mul(0.5).toVar(), q: N = P.add(R.mul(mid)).toVar(); If(at(getScreenPosition(q, project)).z.greaterThan(q.z), () => { hi.assign(mid); }).Else(() => { lo.assign(mid); }); });
          const uv: N = getScreenPosition(P.add(R.mul(hi)), project).toVar(), rim: N = smoothstep(0, 0.09, uv.x).mul(smoothstep(1, 0.91, uv.x)).mul(smoothstep(0, 0.06, uv.y)).mul(smoothstep(1, 0.94, uv.y)).mul(smoothstep(1, 0.7, hi.div(total)));
          out.assign(vec4(colour.sample(uv).rgb.min(vec3(30)), 1).mul(rim));
        });
      });
      return out;
    })(), null, null, { resolutionScale: 0.5, depthBuffer: false, type: THREE.HalfFloatType });
    return Fn(() => {
      const base: N = colour.sample(screenUV).rgb.toVar(), k: N = gloss.sample(screenUV).r.toVar(), sum: N = vec4(0).toVar();
      If(k.greaterThan(0.012), () => {
        // Water is never quite still, so reflections stretch towards the viewer more than sideways.
        const px: N = vec2(1).div(screenSize), all: N = float(0).toVar();
        for (const [x, y, w] of [[0, 0, 1.4], [1.7, 0.6, 1], [-1.7, -0.6, 1], [0.5, 2.6, 1], [-0.5, -2.6, 1], [1.6, 4.4, 0.6], [-1.6, -4.4, 0.6], [-1.9, 3.4, 0.6], [1.9, -3.4, 0.6]]) { const uv: N = screenUV.add(px.mul(vec2(x, y))), on: N = smoothstep(0.004, 0.012, gloss.sample(uv).r).mul(w); sum.addAssign(traced.sample(uv).mul(on)); all.addAssign(on); }
        sum.divAssign(all.max(0.001));
        // The surface already reflects open sky. That part is taken out again where something stands in front of it.
        const lum = (x: N): N => dot(x, vec3(0.3, 0.6, 0.1)), sky: N = lum(mix(env.ambSun as N, env.ambUp as N, 0.4)).mul(k).mul(0.8).div(lum(base).max(0.0001)).min(0.78);
        base.assign(base.mul(float(1).sub(sky.mul(sum.a))).add(sum.rgb.mul(k)));
      });
      return vec4(base, 1);
    })();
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
      const t0: N = min(a, b).max((env.clear as N).add(0.6)).toVar(), t1: N = max(a, b).min(dist).min(150).toVar(), span: N = t1.sub(t0).max(0).toVar();
      const jit: N = interleavedGradientNoise(screenCoordinate.xy), trans: N = float(1).toVar(), sum: N = vec3(0).toVar();
      const cs: N = dot(dir, env.sunDir as N), phase: N = float(0.68).div(float(1.32).sub(cs.mul(1.1)).max(0.05).pow(1.5)).mul(0.5), amb: N = mix(env.horizon as N, env.skyTop as N, 0.5).mul(1.08), sun: N = (env.sunColor as N).mul(phase).mul(0.25).add(vec3(0.5, 0.58, 0.9).mul(env.flash as N).mul(0.12));
      Loop(STEPS, ({ i }: { i: N }) => {
        // Steps lengthen with distance, where detail matters less.
        const u: N = float(i).add(jit).div(STEPS), t: N = t0.add(span.mul(u.mul(u).mul(0.65).add(u.mul(0.35)))), dt: N = span.div(STEPS).mul(u.mul(1.3).add(0.35)), p: N = eye.add(dir.mul(t)).toVar(), h: N = p.y.sub(env.fogBase as N);
        const n1: N = texture(nz, p.xz.mul(0.0115).add(vec2(T.mul(0.0052), T.mul(0.0021))).add(p.y.mul(0.006))).r, n2: N = texture(nz, p.xz.mul(0.046).add(vec2(T.mul(-0.011), T.mul(0.008))).add(p.y.mul(0.03))).g;
        const bank: N = smoothstep(0.43, 0.78, n1.mul(0.72).add(n2.mul(0.34))), low: N = exp(h.max(0).mul(-0.36)).mul(smoothstep(-9, -2, h));
        // Rain hangs in slanting sheets that cross the view.
        const sheet: N = texture(nz, vec2(p.x.add(p.z.mul(0.6)).mul(0.012).add(T.mul(0.03)), p.y.mul(0.012).add(T.mul(0.22)))).r, wet: N = smoothstep(0.42, 0.75, sheet).mul(env.rain as N).mul(0.012);
        // Banks keep their distance: standing inside one shows nothing but a flat veil.
        const sigma: N = bank.mul(low).mul(env.mist as N).mul(smoothstep(3, 26, t.sub(env.clear as N)).mul(0.078).add(0.012)).add(low.mul(env.mist as N).mul(0.0035)).add(wet).mul(float(1).sub(env.indoor as N)), tr: N = exp(sigma.mul(dt).negate());
        // Where a canopy breaks the sun, the gaps stand in the mist as slanting shafts.
        const sd: N = env.sunDir, at: N = p.xz.sub(sd.xz.div(sd.y.max(0.2)).mul(p.y)), gap: N = smoothstep(0.42, 0.6, texture(nz, at.mul(0.034)).r.mul(0.72).add(texture(nz, at.mul(0.13)).r.mul(0.3))), beam: N = mix(1, gap.mul(2.1), (env.canopy as N).mul(1.4).min(1));
        // Lanterns and fires light the banks from within.
        const glow: N = vec3(0).toVar();
        Loop({ start: 0, end: 4, name: 'l', type: 'int' } as N, (q: N) => { const L: N = pool.nearPos.element(q.l), C: N = pool.nearCol.element(q.l), v: N = L.xyz.sub(p), d2: N = dot(v, v); glow.addAssign(C.rgb.mul(C.w.mul(0.75).add(0.25)).div(d2.add(1.4)).mul(smoothstep(L.w.mul(L.w), 0, d2))); });
        // Light dies towards the bottom of a thick bank.
        sum.addAssign(amb.mul(mix(0.5, 1.02, smoothstep(-1, 6, h))).mul(mix(vec3(0.62, 0.7, 0.8), vec3(1), smoothstep(6, 90, t))).add(sun.mul(beam)).add(glow.mul(0.16)).mul(trans).mul(float(1).sub(tr))); trans.mulAssign(tr);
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
        sum.addAssign(C.rgb.mul(C.w).mul(s).mul(smoothstep(P.w, 0, h)).mul(exp(l.length().sub(env.clear as N).max(0).mul(-0.018))));
      });
      return sum.mul((env.fogDensity as N).mul(features.volumetric ? 0.046 : 0.062).mul(mix(1, 0.42, env.over as N)).add(0.00014));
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
    (this.keyDir.value as THREE.Vector3).copy(dir).transformDirection(c.matrixWorldInverse);
    const lum = (k: THREE.Color): number => k.r * 0.3 + k.g * 0.59 + k.b * 0.11, key = lum(env.key.value as THREE.Color) * 0.32; this.keyShare.value = (0.8 * key) / (key + lum(env.ambUp.value as THREE.Color) + 0.02) * (1 - (env.indoor.value as number));
    this.three.toneMappingExposure = exposure;
    if (this.pipeline) this.pipeline.render(); else this.three.render(this.scene, this.camera);
  }
}
