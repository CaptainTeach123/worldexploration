import * as THREE from 'three/webgpu';
import { cameraPosition, dot, exp, float, fog, max, mix, normalize, positionWorld, sin, smoothstep, texture, vec2, vec3, hash, floor, step } from 'three/tsl';
import { clamp, lerp, smoothstep as sstep } from '@tln/shared/math';
import { CSMShadowNode } from 'three/addons/csm/CSMShadowNode.js';
import { env, features, noiseTexture } from './env';
import { skyEnvironment, softShadowFilter } from './skylight';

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
  /** Multiplies ground mist, which warm streets thin out. */
  mistiness: number;
  indoor: number;
  /** 0 in open land, 1 under dense forest. */
  forest: number;
  /** 0 in the lowlands, 1 where rain falls as snow. */
  cold: number;
}
interface Key { top: number; hor: number; sun: number; sunI: number; amb: number; ground: number; ambI: number; fog: number }
/** `ground` is the reflectance of the ground, which throws light back up at walls and under eaves. */
// A pale, sickly day, a dusk the colour of a wound, and a night under a moon too large and too near.
const DAY: Key = { top: 0x5e6b78, hor: 0x8f9695, sun: 0xeed6ae, sunI: 5.2, amb: 0x9fa6a8, ground: 0x5f5a50, ambI: 2.2, fog: 0.0042 };
const DUSK: Key = { top: 0x2b2c40, hor: 0x74505a, sun: 0xff7440, sunI: 3.1, amb: 0x6f6a80, ground: 0x4c3a34, ambI: 1.9, fog: 0.0062 };
const NIGHT: Key = { top: 0x0a1120, hor: 0x1e2c3c, sun: 0x9cbcec, sunI: 2.5, amb: 0x42587c, ground: 0x1f2630, ambI: 2.3, fog: 0.0078 };

/** Sky dome, sun or moon, ambient light and analytic height fog, all driven by one description of the weather. */
export class Atmosphere {
  readonly key = new THREE.DirectionalLight(0xffffff, 3);
  readonly dome: THREE.Mesh;
  exposure = 1;
  /** Brief brightening from lightning, 0..1. */
  flash = 0;
  private readonly a = new THREE.Color();
  private readonly b = new THREE.Color();
  private readonly c = new THREE.Color();
  private readonly right = new THREE.Vector3();
  private readonly up = new THREE.Vector3();

  private readonly csm: CSMShadowNode | null = null;
  private readonly bolt = new THREE.Mesh(new THREE.BufferGeometry().setAttribute('position', new THREE.Float32BufferAttribute([0, 0, 0, 0, 0, 0, 0, 0, 0], 3)), new THREE.MeshBasicMaterial({ color: new THREE.Color(9, 10, 15), side: THREE.DoubleSide, fog: false }));

  constructor(readonly scene: THREE.Scene, shadowMap: number, private readonly range: number, cascades = 1, cascadeFar = 0) {
    const s = this.key.shadow;
    this.key.castShadow = true;
    s.mapSize.set(shadowMap, shadowMap);
    Object.assign(s.camera, { left: -range, right: range, top: range, bottom: -range, near: 1, far: 320 });
    s.bias = -0.0004; s.normalBias = 0.05; s.radius = 2.2;
    if (features.softShadow) (s as unknown as { filterNode: unknown }).filterNode = softShadowFilter;
    // Cloud shadows sweep over the land, and a canopy breaks the light into moving dapples. Both live
    // in the light itself, so every material receives them.
    const nz = noiseTexture(), w: N = positionWorld, sd: N = env.sunDir, at: N = w.xz.sub(sd.xz.div(sd.y.max(0.2)).mul(w.y)), tm: N = env.time;
    const cl: N = smoothstep(0.4, 0.58, texture(nz, at.mul(0.0019).add(vec2(tm.mul(0.0021), tm.mul(0.0009)))).r), sway: N = vec2(sin(tm.mul(0.7)), sin(tm.mul(0.9).add(1))).mul(0.006).mul(env.wind);
    const leaf: N = smoothstep(0.4, 0.62, texture(nz, at.mul(0.034).add(sway)).r.mul(0.7).add(texture(nz, at.mul(0.13).sub(sway.mul(2))).r.mul(0.32)));
    (this.key as unknown as { colorNode: unknown }).colorNode = (env.key as N).mul(mix(1, cl.mul(0.86).add(0.14), env.cloudShadow as N)).mul(mix(1, leaf, env.canopy as N));
    if (cascades > 1 && !features.overhead) {
      s.camera.far = 640;
      this.csm = new CSMShadowNode(this.key, { cascades, maxFar: cascadeFar, mode: 'practical', lightMargin: 160 }); this.csm.fade = true;
      (s as unknown as { shadowNode: unknown }).shadowNode = this.csm;
    }
    scene.add(this.key, this.key.target); scene.environmentNode = skyEnvironment();
    this.dome = new THREE.Mesh(new THREE.SphereGeometry(1, 48, 24), this.skyMaterial());
    this.dome.frustumCulled = false; this.dome.renderOrder = -10; this.dome.scale.setScalar(1800);
    this.bolt.frustumCulled = false; this.bolt.visible = false; scene.add(this.dome, this.bolt);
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
    const disc: N = mix(smoothstep(0.99955, 0.9997, s), smoothstep(0.9972, 0.9975, s), env.night as N), crater: N = texture(nz, dir.xy.mul(9)).r.mul(0.7).add(0.5);
    c = mix(c, (env.sunColor as N).mul(mix(float(6), crater.mul(1.7), env.night as N)), disc);
    // Haze around the moon, and the faint band of the galaxy.
    c = c.add((env.sunColor as N).mul(smoothstep(0.972, 1, s).pow(2)).mul(0.5).mul(env.night as N));
    const band: N = smoothstep(0.34, 0, dir.dot(vec3(0.52, 0.42, -0.74)).abs()).mul(texture(nz, dir.xz.mul(0.8).add(dir.y)).g.mul(1.4).sub(0.35).max(0));
    c = c.add(vec3(0.028, 0.034, 0.05).mul(band).mul(env.night as N).mul(smoothstep(0.1, 0.4, dir.y)));
    // Clouds: three octaves on a curved layer, lit by comparing density towards the light.
    const q: N = dir.xz.div(dir.y.max(0.03).add(0.14)).toVar(), t: N = (env.time as N).mul(0.0024).mul((env.wind as N).add(0.5)), sun: N = (env.sunDir as N).xz.mul(0.16);
    const field = (o: N): N => texture(nz, o.mul(0.07).add(vec2(t, t.mul(0.4)))).r.mul(0.6).add(texture(nz, o.mul(0.21).add(vec2(t.mul(1.8), t.mul(-0.5)))).g.mul(0.3)).add(texture(nz, o.mul(0.68).sub(vec2(t.mul(2.6), t))).r.mul(0.15));
    const d: N = field(q).toVar(), lo: N = float(0.68).sub((env.cloud as N).mul(0.42)), cover: N = smoothstep(lo, lo.add(0.2), d).mul(smoothstep(-0.01, 0.1, dir.y)).toVar();
    const lit: N = d.sub(field(q.add(sun))).mul(3.4).add(0.5).clamp(0, 1), thick: N = smoothstep(lo.add(0.08), lo.add(0.42), d);
    const base: N = mix(env.horizon as N, env.skyTop as N, 0.42), belly: N = base.mul(mix(0.95, 0.42, thick.mul((env.cloud as N).mul(0.7).add(0.3))));
    let cl: N = belly.add((env.sunColor as N).mul(lit.mul(0.2).add(0.02)).mul(float(1).sub(thick.mul(0.75))));
    // Thin edges in front of the light glow.
    cl = cl.add((env.sunColor as N).mul(s.max(0).pow(9)).mul(float(1).sub(thick)).mul(0.55));
    // Sheet lightning shows the inside of the cloud nearest the strike.
    cl = cl.add(vec3(0.24, 0.28, 0.46).mul(env.flash as N).mul(smoothstep(-0.2, 0.95, dot(dir, env.flashDir as N)).pow(3)).mul(d.mul(2.6)));
    c = mix(c, cl, cover.mul(0.96));
    m.colorNode = mix(this.skyColour(vec3(dir.x, dir.y.max(0.015), dir.z).normalize()), c, smoothstep(-0.02, 0.13, dir.y));
    return m;
  }
  private fogNode(): N {
    const v: N = positionWorld.sub(cameraPosition), whole: N = v.length(), dir: N = v.div(whole.max(0.001)), k: N = env.fogFalloff;
    // Seen from above, the air between the lens and the scene is left out, as if the eye stood close by.
    const len: N = whole.sub(env.clear as N).max(0).toVar(), eyeY: N = cameraPosition.y.add(dir.y.mul(env.clear as N));
    // Closed-form integral of exponential height fog along the view ray.
    const y0: N = exp(eyeY.sub(env.fogBase as N).mul(k).negate().clamp(-4, 3));
    // Keep the slope away from zero, where the integral divides by it.
    const dy: N = mix(float(-1), float(1), step(0, dir.y)).mul(dir.y.abs().max(0.004)).mul(k), slope: N = float(1).sub(exp(dy.mul(len).negate().clamp(-20, 6))).div(dy);
    // The first few metres stay clear, so that whatever stands close keeps its darkest darks and the layers behind it read as layers.
    const thick: N = y0.mul(slope).mul(env.fogDensity as N), haze: N = thick.mul(thick).div(thick.add(0.16));
    let f: N = float(1).sub(exp(haze.negate()));
    if (!features.volumetric) {
      // Cheap stand-in for the volumetric pass: mist painted on whatever lies behind it.
      const nz: N = texture(noiseTexture(), positionWorld.xz.mul(0.012).add(vec2((env.time as N).mul(0.006), (env.time as N).mul(0.003)))).r;
      f = f.max(smoothstep(7, 0, positionWorld.y.sub(env.fogBase as N)).mul(smoothstep(4, 45, len)).mul(smoothstep(0.34, 0.72, nz)).mul(env.mist as N).mul(0.55));
    }
    // The limit of sight. What moves beyond it is heard before it is seen.
    const gone: N = smoothstep((env.sight as N).mul(0.55), env.sight as N, positionWorld.xz.sub((env.focus as N).xz).length()).mul(env.over as N).toVar();
    // Distance takes the colour of the sky behind it, so hills and towers sink into the right part of the horizon.
    const far: N = this.skyColour(vec3(dir.x, dir.y.max(0.02), dir.z).normalize()), s: N = max(dot(dir, env.sunDir as N), 0);
    // Air close by is lit from fewer sides than air far off: near veils are dark and cool, distant ones pale.
    const veil: N = mix(vec3(0.55, 0.6, 0.66), vec3(1), smoothstep(8, 170, len).max(mix(0.35, 0, env.canopy as N)));
    const murk: N = mix(float(1), mix(float(0.5), float(0.16), env.night as N), gone);
    f = f.max(gone.mul(0.97));
    return fog(far.mul(veil).mul(murk).add((env.sunColor as N).mul(s.pow(4)).mul(0.07)).add(vec3(0.3, 0.36, 0.55).mul(env.flash as N).mul(0.09)), f.clamp(0, 1));
  }

  /** Call when the camera's lens or aspect changes. */
  lensChanged(): void { this.csm?.updateFrustums(); }
  /** A forked bolt on the horizon, with light from its own direction. Returns its distance in metres. */
  strike(from: THREE.Vector3, rng: () => number = Math.random, bearing = rng() * Math.PI * 2): number {
    const a = bearing, d = 260 + rng() * 520, x = from.x + Math.sin(a) * d, z = from.z + Math.cos(a) * d, top = from.y + 330, pts: number[] = [];
    const fork = (x0: number, y0: number, z0: number, w: number, y1: number, depth: number): void => {
      const n = Math.max(3, Math.round((y0 - y1) / 16)); let px = x0, py = y0, pz = z0;
      for (let k = 1; k <= n; k++) {
        const qx = px + (rng() - 0.5) * 20, qy = y0 + ((y1 - y0) * k) / n, qz = pz + (rng() - 0.5) * 20, sx = Math.cos(a) * w, sz = -Math.sin(a) * w;
        pts.push(px - sx, py, pz - sz, px + sx, py, pz + sz, qx + sx, qy, qz + sz, px - sx, py, pz - sz, qx + sx, qy, qz + sz, qx - sx, qy, qz - sz);
        if (depth < 2 && rng() < 0.22) fork(qx, qy, qz, w * 0.5, Math.max(y1, qy - 40 - rng() * 90), depth + 1);
        px = qx; py = qy; pz = qz;
      }
    };
    fork(x, top, z, 0.9 + d / 700, from.y - 20, 0);
    this.bolt.geometry.dispose(); this.bolt.geometry = new THREE.BufferGeometry().setAttribute('position', new THREE.Float32BufferAttribute(pts, 3)); this.bolt.visible = true;
    env.flashDir.value.set(Math.sin(a), 0.32, Math.cos(a)).normalize(); this.flash = 1;
    return d;
  }
  update(i: AtmosphereInput, focus: THREE.Vector3, time: number, dt: number): void {
    const n = clamp(i.night), d = clamp(i.dusk), kd = (1 - d);
    const mixKey = (k: keyof Key): number => lerp(lerp(DAY[k], NIGHT[k], n), DUSK[k], d);
    const col = (k: 'top' | 'hor' | 'sun' | 'amb' | 'ground', out: THREE.Color): THREE.Color => out.setHex(DAY[k]).lerp(this.b.setHex(NIGHT[k]), n).lerp(this.b.setHex(DUSK[k]), d);
    const gloom = Math.max(i.cloud * 0.5, i.rain * 0.75), overcast = clamp(sstep(0.4, 1, i.cloud) * 0.8 + i.mist * 0.35 + i.rain * 0.3), u = env;
    this.flash = Math.max(0, this.flash - (dt > 50 ? 0 : dt) * 3.2); this.bolt.visible = this.flash > 0.45;
    u.time.value = time; u.wind.value = 0.28 + i.rain * 0.45 + i.storm * 0.8; u.night.value = n; u.cloud.value = i.cloud;
    col('top', u.skyTop.value).multiplyScalar(1 - gloom * 0.42);
    col('hor', u.horizon.value).lerp(this.a.setHex(n > 0.5 ? 0x10161c : 0x7c868b), gloom * 0.85 * (0.35 + 0.65 * kd));
    // A low sun reddens the horizon and itself, also on mornings that are past twilight.
    const low = (1 - n) * (1 - d) * (1 - sstep(0.08, 0.5, i.sun)) * (i.sun > 0 ? 1 : 0) * (1 - i.rain * 0.8);
    u.horizon.value.lerp(this.a.setHex(0xc0a184), low * 0.6);
    if (this.flash > 0) { this.a.setRGB(0.5, 0.58, 0.75); u.horizon.value.lerp(this.a, this.flash * 0.16); u.skyTop.value.lerp(this.a, this.flash * 0.12); }

    // The key light is the sun by day and the moon by night. They swap while both are faint.
    const moon = i.sun < 0.02, e = moon ? 0.5 + 0.2 * Math.sin(i.arc * 6) : Math.max(0.09, i.sun), az = moon ? -0.95 : lerp(-0.25, -2.75, i.arc);
    const ce = Math.sqrt(1 - Math.min(0.95, e * 0.88) ** 2);
    u.sunDir.value.set(Math.cos(az) * ce, Math.min(0.95, e * 0.88), Math.sin(az) * ce).normalize();
    // Cloud and rain filter the warmth out of the light.
    col('sun', this.key.color).lerp(this.a.setHex(n > 0.5 ? 0x8d9aa8 : 0xb9c0c4), clamp(Math.max(gloom * 1.15 - 0.22, overcast * 1.05)) * (1 - d * 0.88) * (1 - low * 0.75)).lerp(this.a.setHex(0xffa45e), low * 0.55);
    const swap = moon ? sstep(0.0, 0.16, -i.sun + 0.02) : sstep(0.0, 0.1, i.sun);
    this.key.intensity = (mixKey('sunI') * (1 - gloom * 0.4) * (1 - overcast * 0.45) * (0.12 + 0.88 * swap) + this.flash * 2.2) * (1 - i.indoor * 0.35);
    u.key.value.copy(this.key.color).multiplyScalar(this.key.intensity);
    u.sunColor.value.copy(this.key.color).multiplyScalar(Math.min(1.4, this.key.intensity * 0.5));
    // Ambient light: a cool zenith, a horizon that is warm towards the sun and blue away from it, and light thrown back by the ground.
    const lum = (c: THREE.Color): number => c.r * 0.3 + c.g * 0.59 + c.b * 0.11, tinted = (out: THREE.Color, hue: THREE.Color, k: number): THREE.Color => { const l = lum(out); this.c.copy(hue).multiplyScalar(l / Math.max(1e-4, lum(hue))); return out.lerp(this.c, k); };
    const ambient = (mixKey('ambI') * (1 + overcast * 0.6) * (1 - i.indoor * 0.35) + this.flash * 0.7) / Math.PI, clear = 1 - overcast;
    tinted(col('amb', u.ambUp.value).multiplyScalar(ambient), u.skyTop.value, 0.32);
    tinted(u.ambSun.value.copy(u.ambUp.value), this.key.color, 0.55 * (0.4 + 0.6 * clear)).multiplyScalar(1 + 0.5 * clear * (1 - n));
    tinted(u.ambAway.value.copy(u.ambUp.value), u.skyTop.value, 0.35).multiplyScalar(0.62);
    col('ground', u.ambGround.value).multiply(this.c.copy(this.key.color).multiplyScalar((this.key.intensity * u.sunDir.value.y * 0.75) / Math.PI).add(u.ambUp.value));
    u.penumbra.value = lerp(0.016, 0.042, overcast);

    u.fogDensity.value = mixKey('fog') * i.regional * (1 + i.mist * 0.95 + i.rain * 0.7) * (1 - i.indoor * 0.8);
    u.fogBase.value = lerp(u.fogBase.value, i.baseY, 1 - Math.exp(-dt * 1.5));
    // Fog breathes over minutes, so that no two looks down the same road are alike.
    const breath = 1 + 0.3 * Math.sin(time * 0.021) * Math.sin(time * 0.0077 + 2);
    u.mist.value = clamp((0.05 + n * 0.55 + d * 0.5 + i.mist * 0.75 + i.rain * 0.12) * breath * i.mistiness, 0, 1.4) * (1 - i.indoor); u.fogDensity.value *= breath * (u.over.value ? 0.62 : 1); u.mist.value *= u.over.value ? 0.6 : 1;
    u.rain.value = i.rain * (1 - i.cold) * (1 - i.indoor); u.indoor.value = i.indoor; u.flash.value = this.flash;
    u.snow.value += (clamp(i.cold * (0.35 + i.rain)) - u.snow.value) * (dt > 50 ? 1 : 1 - Math.exp(-dt * 0.02));
    // Broken cloud throws distinct shadows. A clear sky has none, and full overcast has only one.
    u.cloudShadow.value = clamp(1 - Math.abs(i.cloud - 0.45) * 2.1) * (1 - i.indoor) * 0.85; u.canopy.value = i.forest * 0.62 * (1 - i.indoor);
    u.windows.value = lerp(0.16, 2.0, clamp(n + d * 0.85));
    this.exposure = lerp(this.exposure, lerp(lerp(1.42, 1.6, n), 1.4, d) * (1 + i.indoor * lerp(0.7, 0.15, n)) * (1 + 0.5 * (1 - i.indoor) * (1 - n * 0.6) * clamp(1 - (u.shelter.value as number) * 1.15)), 1 - Math.exp(-dt * 1.2));

    // Snap the shadow frustum to whole texels, so that shadows do not crawl as the camera moves.
    const s = this.key.shadow, texel = (this.range * 2) / s.mapSize.x, dir = u.sunDir.value;
    this.right.set(dir.z, 0, -dir.x).normalize(); this.up.crossVectors(dir, this.right);
    const q = this.key.target.position.copy(focus), r = q.dot(this.right), w = q.dot(this.up);
    q.addScaledVector(this.right, Math.round(r / texel) * texel - r).addScaledVector(this.up, Math.round(w / texel) * texel - w);
    this.key.position.copy(q).addScaledVector(dir, 150);
    this.key.target.updateMatrixWorld();
  }
}
