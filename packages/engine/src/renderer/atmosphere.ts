import * as THREE from 'three/webgpu';
import { cameraPosition, dot, exp, float, fog, max, mix, normalize, positionWorld, smoothstep, texture, vec2, vec3, hash, floor, step } from 'three/tsl';
import { clamp, lerp, smoothstep as sstep } from '@tln/shared/math';
import { CSMShadowNode } from 'three/addons/csm/CSMShadowNode.js';
import { env, noiseTexture } from './env';

// eslint-disable-next-line @typescript-eslint/no-explicit-any
type N = any;

export interface AtmosphereInput {
  /** Sine of the sun's elevation. */
  sun: number;
  /** Azimuth progress over the day, 0..1. */
  arc: number;
  /** 0 in full daylight, 1 in deep night. */
  night: number;
  /** 1 at the middle of twilight. */
  dusk: number;
  cloud: number; mist: number; rain: number; storm: number;
  /** Base height for ground fog. */
  baseY: number;
  /** Multiplies fog density: forests are thicker than city streets. */
  regional: number;
  indoor: number;
}
interface Key { top: number; hor: number; sun: number; sunI: number; amb: number; ground: number; ambI: number; fog: number }
const DAY: Key = { top: 0x66798a, hor: 0x9ea399, sun: 0xffd49a, sunI: 5.4, amb: 0xadafa8, ground: 0x75664e, ambI: 1.75, fog: 0.0034 };
const DUSK: Key = { top: 0x35384c, hor: 0x86706a, sun: 0xff9a58, sunI: 2.6, amb: 0x807a88, ground: 0x43362e, ambI: 0.95, fog: 0.0052 };
const NIGHT: Key = { top: 0x06080d, hor: 0x151b20, sun: 0xa6bccf, sunI: 0.6, amb: 0x465463, ground: 0x23221f, ambI: 1.6, fog: 0.007 };

/** Sky dome, sun or moon, ambient light and analytic height fog, all driven by one description of the weather. */
export class Atmosphere {
  readonly key = new THREE.DirectionalLight(0xffffff, 3);
  readonly fill = new THREE.HemisphereLight(0xffffff, 0x444444, 1);
  readonly dome: THREE.Mesh;
  exposure = 1;
  /** Brief brightening from lightning, 0..1. */
  flash = 0;
  private readonly a = new THREE.Color();
  private readonly b = new THREE.Color();
  private readonly right = new THREE.Vector3();
  private readonly up = new THREE.Vector3();

  private readonly csm: CSMShadowNode | null = null;

  constructor(readonly scene: THREE.Scene, shadowMap: number, private readonly range: number, cascades = 1, cascadeFar = 0) {
    const s = this.key.shadow;
    this.key.castShadow = true;
    s.mapSize.set(shadowMap, shadowMap);
    Object.assign(s.camera, { left: -range, right: range, top: range, bottom: -range, near: 1, far: 320 });
    s.bias = -0.0004; s.normalBias = 0.05; s.radius = 2.2;
    if (cascades > 1) {
      s.camera.far = 640;
      this.csm = new CSMShadowNode(this.key, { cascades, maxFar: cascadeFar, mode: 'practical', lightMargin: 160 }); this.csm.fade = true;
      (s as unknown as { shadowNode: unknown }).shadowNode = this.csm;
    }
    scene.add(this.key, this.key.target, this.fill);
    this.dome = new THREE.Mesh(new THREE.SphereGeometry(1, 48, 24), this.skyMaterial());
    this.dome.frustumCulled = false; this.dome.renderOrder = -10; this.dome.scale.setScalar(1800);
    scene.add(this.dome);
    scene.fogNode = this.fogNode();
  }

  private skyColour(dir: N): N {
    const h: N = dir.y.max(0);
    const base: N = mix(env.horizon as N, env.skyTop as N, smoothstep(0, 0.55, h.add(0.02)).pow(0.7));
    const s: N = max(dot(dir, env.sunDir as N), 0);
    return base.add((env.sunColor as N).mul(s.pow(6).mul(0.09).add(s.pow(60).mul(0.25))).mul(float(1).sub((env.cloud as N).mul(0.55))));
  }
  private skyMaterial(): THREE.MeshBasicNodeMaterial {
    const m = new THREE.MeshBasicNodeMaterial({ side: THREE.BackSide, depthWrite: false, fog: false });
    const dir: N = normalize(positionWorld.sub(cameraPosition)).toVar(), nz = noiseTexture();
    let c: N = this.skyColour(dir);
    const s: N = dot(dir, env.sunDir as N);
    // Stars, hidden by cloud.
    const g: N = dir.xz.div(dir.y.abs().add(0.25)).mul(130), cellId: N = floor(g), r: N = hash(cellId.x.mul(157.1).add(cellId.y.mul(311.7)));
    const star: N = step(0.987, r).mul(smoothstep(0.32, 0.05, g.fract().sub(0.5).length())).mul(r.sub(0.987).mul(70));
    c = c.add(vec3(0.8, 0.88, 1).mul(star).mul(env.night as N).mul(smoothstep(0.05, 0.3, dir.y)));
    // Sun or moon disc.
    const disc: N = smoothstep(0.99955, 0.9997, s), crater: N = texture(nz, dir.xy.mul(9)).r.mul(0.7).add(0.5);
    c = mix(c, (env.sunColor as N).mul(mix(float(6), crater.mul(2.6), env.night as N)), disc);
    // Two sheets of cloud, lit from the key light side.
    const q: N = dir.xz.div(dir.y.max(0.04).add(0.12)), t: N = (env.time as N).mul(0.0022);
    const n1: N = texture(nz, q.mul(0.09).add(vec2(t, t.mul(0.4)))).r, n2: N = texture(nz, q.mul(0.27).sub(vec2(t.mul(1.7), 0))).g;
    const d: N = n1.mul(0.7).add(n2.mul(0.34)), cover: N = smoothstep(float(0.78).sub((env.cloud as N).mul(0.5)), float(0.98).sub((env.cloud as N).mul(0.42)), d).mul(smoothstep(-0.02, 0.12, dir.y)).toVar();
    const shade: N = mix(env.horizon as N, env.skyTop as N, 0.35).mul(mix(1.15, 0.62, d)).add((env.sunColor as N).mul(s.max(0).pow(5).mul(0.2)));
    c = mix(c, shade, cover.mul(0.93));
    m.colorNode = mix(env.horizon as N, c, smoothstep(-0.03, 0.14, dir.y));
    return m;
  }
  private fogNode(): N {
    const v: N = positionWorld.sub(cameraPosition), len: N = v.length().toVar(), dir: N = v.div(len.max(0.001)), k: N = env.fogFalloff;
    // Closed-form integral of exponential height fog along the view ray.
    const y0: N = exp(cameraPosition.y.sub(env.fogBase as N).mul(k).negate().clamp(-4, 3));
    // Keep the slope away from zero, where the integral divides by it.
    const dy: N = mix(float(-1), float(1), step(0, dir.y)).mul(dir.y.abs().max(0.004)).mul(k), slope: N = float(1).sub(exp(dy.mul(len).negate().clamp(-20, 6))).div(dy);
    const haze: N = y0.mul(slope).mul(env.fogDensity as N);
    // Drifting ground mist.
    const nz: N = texture(noiseTexture(), positionWorld.xz.mul(0.012).add(vec2((env.time as N).mul(0.006), (env.time as N).mul(0.003)))).r;
    const low: N = smoothstep(7, 0, positionWorld.y.sub(env.fogBase as N)).mul(smoothstep(4, 45, len)).mul(smoothstep(0.34, 0.72, nz)).mul(env.mist as N).mul(0.55);
    const f: N = float(1).sub(exp(haze.negate())).max(low).clamp(0, 1);
    const s: N = max(dot(dir, env.sunDir as N), 0);
    return fog((env.horizon as N).add((env.sunColor as N).mul(s.pow(5)).mul(0.11)), f);
  }

  /** Call when the camera's lens or aspect changes. */
  lensChanged(): void { this.csm?.updateFrustums(); }
  update(i: AtmosphereInput, focus: THREE.Vector3, time: number, dt: number): void {
    const n = clamp(i.night), d = clamp(i.dusk), kd = (1 - d);
    const mixKey = (k: keyof Key): number => lerp(lerp(DAY[k], NIGHT[k], n), DUSK[k], d);
    const col = (k: 'top' | 'hor' | 'sun' | 'amb' | 'ground', out: THREE.Color): THREE.Color => out.setHex(DAY[k]).lerp(this.b.setHex(NIGHT[k]), n).lerp(this.b.setHex(DUSK[k]), d);
    const gloom = Math.max(i.cloud * 0.5, i.rain * 0.75), u = env;
    this.flash = Math.max(0, this.flash - dt * 3.5);
    u.time.value = time; u.wind.value = 0.28 + i.rain * 0.45 + i.storm * 0.8; u.night.value = n; u.cloud.value = i.cloud;
    col('top', u.skyTop.value).multiplyScalar(1 - gloom * 0.35);
    col('hor', u.horizon.value).lerp(this.a.setHex(n > 0.5 ? 0x121a22 : 0x878d8d), gloom * 0.6 * kd);
    if (this.flash > 0) { this.a.setRGB(0.5, 0.58, 0.75); u.horizon.value.lerp(this.a, this.flash * 0.6); u.skyTop.value.lerp(this.a, this.flash * 0.4); }

    // The key light is the sun by day and the moon by night. They swap while both are faint.
    const moon = i.sun < 0.02, e = moon ? 0.5 + 0.2 * Math.sin(i.arc * 6) : Math.max(0.09, i.sun), az = moon ? -0.95 : lerp(-0.25, -2.75, i.arc);
    const ce = Math.sqrt(1 - Math.min(0.95, e * 0.88) ** 2);
    u.sunDir.value.set(Math.cos(az) * ce, Math.min(0.95, e * 0.88), Math.sin(az) * ce).normalize();
    col('sun', this.key.color);
    const swap = moon ? sstep(0.0, 0.16, -i.sun + 0.02) : sstep(0.0, 0.1, i.sun);
    this.key.intensity = (mixKey('sunI') * (1 - gloom * 0.55) * (0.12 + 0.88 * swap) + this.flash * 5) * (1 - i.indoor * 0.35);
    u.sunColor.value.copy(this.key.color).multiplyScalar(Math.min(1.4, this.key.intensity * 0.5));
    col('amb', this.fill.color); col('ground', this.fill.groundColor);
    this.fill.intensity = mixKey('ambI') * (1 + gloom * 0.12) * (1 - i.indoor * 0.35) + this.flash * 2;

    u.fogDensity.value = mixKey('fog') * i.regional * (1 + i.mist * 1.25 + i.rain * 0.7) * (1 - i.indoor * 0.8);
    u.fogBase.value = lerp(u.fogBase.value, i.baseY, 1 - Math.exp(-dt * 1.5));
    u.mist.value = clamp(0.02 + n * 0.5 + d * 0.38 + i.mist * 0.45) * (1 - i.indoor);
    u.windows.value = lerp(0.16, 2.0, clamp(n + d * 0.85));
    this.exposure = lerp(this.exposure, lerp(lerp(1.42, 1.6, n), 1.4, d) * (1 + i.indoor * lerp(0.7, 0.15, n)), 1 - Math.exp(-dt * 1.2));

    // Snap the shadow frustum to whole texels, so that shadows do not crawl as the camera moves.
    const s = this.key.shadow, texel = (this.range * 2) / s.mapSize.x, dir = u.sunDir.value;
    this.right.set(dir.z, 0, -dir.x).normalize(); this.up.crossVectors(dir, this.right);
    const q = this.key.target.position.copy(focus), r = q.dot(this.right), w = q.dot(this.up);
    q.addScaledVector(this.right, Math.round(r / texel) * texel - r).addScaledVector(this.up, Math.round(w / texel) * texel - w);
    this.key.position.copy(q).addScaledVector(dir, 150);
    this.key.target.updateMatrixWorld();
  }
}
