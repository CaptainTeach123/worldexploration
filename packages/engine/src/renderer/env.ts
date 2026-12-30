import * as THREE from 'three/webgpu';
import { fbm2 } from '@tln/shared/math';
import { renderGroup, uniform } from 'three/tsl';

/** Uniforms shared by every material. The atmosphere system writes them once per frame. */
export const env = {
  time: uniform(0),
  wet: uniform(0.3),
  wind: uniform(0.35),
  night: uniform(0),
  /** Brightness of windows and stained glass. */
  windows: uniform(0),
  sunDir: uniform(new THREE.Vector3(0.4, 0.7, 0.3)),
  sunColor: uniform(new THREE.Color(1, 0.95, 0.85)),
  skyTop: uniform(new THREE.Color(0.2, 0.3, 0.5)),
  horizon: uniform(new THREE.Color(0.6, 0.65, 0.7)),
  fogDensity: uniform(0.006),
  fogBase: uniform(20),
  fogFalloff: uniform(0.045),
  mist: uniform(0.3),
  /** Rain reaching the ground here, 0..1. */
  rain: uniform(0),
  /** Fresh snow lying below the permanent snow line, 0..1. */
  snow: uniform(0),
  /** World height above which snow always lies. */
  snowLine: uniform(104),
  /** Lightning, 0..1, and the direction it came from. */
  flash: uniform(0),
  flashDir: uniform(new THREE.Vector3(0, 0.3, 1)),
  /** Colour times intensity of the sun or moon, before cloud shadow. */
  key: uniform(new THREE.Color(1, 1, 1)),
  /** Strength of drifting cloud shadows, and of light broken up by a canopy overhead. */
  cloudShadow: uniform(0),
  canopy: uniform(0),
  /** Average radiance of the overhead sky, of the horizon towards and away from the sun, and of the lit ground. */
  ambUp: uniform(new THREE.Color(0.2, 0.22, 0.25)),
  ambSun: uniform(new THREE.Color(0.2, 0.18, 0.16)),
  ambAway: uniform(new THREE.Color(0.12, 0.14, 0.17)),
  ambGround: uniform(new THREE.Color(0.08, 0.07, 0.06)),
  /** Average glow of the lamps around the camera, which walls and puddles in the lamplight throw on. */
  ambLamp: uniform(new THREE.Color(0, 0, 0)),
  /** Share of open sky around the player. Things without baked visibility, such as people, use this. */
  shelter: uniform(1),
  /** Width of a shadow's edge in metres for each metre between the caster and the surface. */
  penumbra: uniform(0.02),
  indoor: uniform(0),
  /** 1 while the camera looks down from above, the metres of clear air between lens and subject, and how far the subject can see before the dark closes in. */
  over: uniform(0),
  clear: uniform(0),
  sight: uniform(60),
  /** Middle of the volume that holds rain, snow and drifting specks: the lens, or the subject when seen from above. */
  centre: uniform(new THREE.Vector3()),
  cloud: uniform(0.6),
  /** Position of the local player, used to bend undergrowth. */
  focus: uniform(new THREE.Vector3()),
};

// One block for the whole frame. Kept per object, these values would go stale on plain imported materials, which three only refreshes when it sees them change.
for (const u of Object.values(env)) (u as unknown as { setGroup(g: unknown): void }).setGroup(renderGroup);

/** Shading features that are compiled in or out. Set once, before any material is built. */
export const features = { overhead: false, parallax: false, detail: false, volumetric: false, volumeSteps: 12, reliefSteps: 0, softShadow: false, reflect: false };

let noiseTex: THREE.DataTexture | null = null;
/** Tileable noise: R is fbm, G a second fbm, B fine detail. Far cheaper than evaluating noise per pixel. */
export function noiseTexture(): THREE.DataTexture {
  if (noiseTex) return noiseTex;
  const N = 256, d = new Uint8Array(N * N * 4);
  for (let y = 0; y < N; y++) for (let x = 0; x < N; x++) {
    const u = x / N, v = y / N, i = (y * N + x) * 4;
    d[i] = fbm2(u * 6, v * 6, 5, 3, 6) * 255; d[i + 1] = fbm2(u * 4, v * 4, 5, 40, 4) * 255; d[i + 2] = fbm2(u * 32, v * 32, 3, 90, 32) * 255; d[i + 3] = 255;
  }
  noiseTex = new THREE.DataTexture(d, N, N, THREE.RGBAFormat);
  noiseTex.wrapS = noiseTex.wrapT = THREE.RepeatWrapping;
  noiseTex.minFilter = THREE.LinearMipmapLinearFilter; noiseTex.magFilter = THREE.LinearFilter; noiseTex.generateMipmaps = true; noiseTex.needsUpdate = true;
  return noiseTex;
}
