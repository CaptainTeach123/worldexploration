import * as THREE from 'three/webgpu';
import { attribute, cameraPosition, color, float, instanceIndex, mix, normalMap, normalWorldGeometry, positionLocal, positionWorld, sin, smoothstep, texture, uv, vec2, vec3, vertexColor, hash, dot, faceDirection, normalView, roughness, specularF90 } from 'three/tsl';
import { env, noiseTexture } from './env';

/* TSL node types are deep generics that slow the compiler and add little safety here. */
// eslint-disable-next-line @typescript-eslint/no-explicit-any
type N = any;

export interface SurfaceDef {
  /** Texture set name. */
  tex: string;
  /** Size of one texture repeat in metres. */
  tile: number;
  metal?: number;
  normal?: number;
  /** Moss gathering on upward faces, 0..1. */
  moss?: number;
  /** How much rain darkens and glazes the surface, 0..1. */
  porous?: number;
  /** Standing water in low areas of horizontal surfaces, 0..1. */
  puddles?: number;
  rough?: number;
  tint?: number;
  doubleSided?: boolean;
}
export type TextureSource = (name: string) => { c: THREE.Texture; n?: THREE.Texture };

/**
 * Standard material without the mirror-bright grazing edge on rough surfaces. Three reflects ambient
 * light at full strength at grazing angles, but it cannot know that walls block that light, so rough
 * paving would turn white with distance. Glossy surfaces such as puddles keep their true Fresnel edge.
 */
class MatteStandardMaterial extends THREE.MeshStandardNodeMaterial {
  override setupSpecular(): void {
    super.setupSpecular();
    (specularF90 as N).assign(mix(0.12, 1, smoothstep(0.4, 0.12, roughness as N)));
  }
}

/** Decode a two-channel normal and hand it to three's tangent-space path. */
function decodeNormal(n: N, strength: N): N {
  const xy = n.rg.mul(2).sub(1).toVar();
  const z = float(1).sub(dot(xy, xy)).max(0.04).sqrt();
  return normalMap(vec3(n.r, n.g, z.mul(0.5).add(0.5)), vec2(strength, strength) as N);
}

/** Sky seen in still water. Lamps already reflect as highlights, but without this, puddles in daylight are black holes. */
function skyMirror(amount: N): N {
  const v: N = positionWorld.sub(cameraPosition).normalize(), up: N = v.y.negate().max(0.02), f: N = float(1).sub(up).pow(5).mul(0.42).add(0.04);
  const ripple: N = texture(noiseTexture(), positionWorld.xz.mul(0.35).add((env.time as N).mul(0.02))).b.sub(0.5).mul(0.08).mul(env.wet);
  const sky: N = mix(env.horizon as N, env.skyTop as N, smoothstep(0.02, 0.6, up.add(ripple))), s: N = dot(vec3(v.x, v.y.negate(), v.z), env.sunDir as N).max(0);
  return sky.add((env.sunColor as N).mul(s.pow(40).mul(0.5))).mul(f).mul(amount).mul(mix(1, 0.4, env.night as N));
}

/** Shared weathering: macro variation, moss on ledges, rain and puddles. */
export function surfaceMaterial(def: SurfaceDef, tex: TextureSource): THREE.MeshStandardNodeMaterial {
  const m = new MatteStandardMaterial();
  const t = tex(def.tex), nz = noiseTexture(), p: N = positionWorld;
  const c: N = texture(t.c, uv()), n: N = texture(t.n!, uv());
  const up: N = normalWorldGeometry.y;
  // Two projections blended by facing keep streaks vertical on walls and patches round on floors.
  const macro: N = mix(texture(nz, p.xy.add(p.zx).mul(0.031)).g, texture(nz, p.xz.mul(0.021)).g, smoothstep(0.4, 0.8, up)).toVar();
  let col: N = c.rgb.mul(vertexColor().rgb).mul(macro.mul(0.75).add(0.62));
  if (def.tint) col = col.mul(color(def.tint));
  let rough: N = n.b.mul(def.rough ?? 1);
  let strength: N = float(def.normal ?? 1);
  if (def.moss) {
    const patch: N = texture(nz, p.xz.mul(0.09).add(p.y.mul(0.13))).r;
    const k: N = smoothstep(0.35, 0.95, up.mul(0.75).add(patch.mul(0.95)).sub(0.22)).mul(def.moss);
    col = mix(col, vec3(0.052, 0.066, 0.02).mul(patch.add(0.5)), k);
    rough = mix(rough, float(0.95), k);
  }
  const damp: N = env.wet.mul(def.porous ?? 0.7);
  col = col.mul(float(1).sub(damp.mul(0.42)));
  rough = rough.mul(float(1).sub(damp.mul(0.42)));
  if (def.puddles) {
    const low: N = texture(nz, p.xz.mul(0.034)).r.add(texture(nz, p.xz.mul(0.13)).r.mul(0.35));
    const k: N = smoothstep(0.86, 0.92, low.add(env.wet.mul(0.17)).sub(c.g.mul(0.35))).mul(smoothstep(0.85, 0.97, up)).mul(def.puddles).toVar();
    rough = mix(rough, float(0.06), k);
    col = mix(col, col.mul(0.3), k);
    strength = strength.mul(float(1).sub(k.mul(0.93)));
    m.emissiveNode = skyMirror(k.mul(0.42));
  }
  m.colorNode = col; m.roughnessNode = rough.clamp(0.05, 1); m.metalnessNode = float(def.metal ?? 0);
  m.normalNode = decodeNormal(n, strength);
  if (def.doubleSided) m.side = THREE.DoubleSide;
  return m;
}

/** Terrain blends grass, leaf litter, mud and rock by slope and by painted vertex weights. */
export function terrainMaterial(tex: TextureSource): THREE.MeshStandardNodeMaterial {
  const m = new MatteStandardMaterial(), nz = noiseTexture(), p: N = positionWorld;
  const w: N = attribute('splat', 'vec4'); // r = track, g = litter, b = cobble, a = unused
  const u: N = p.xz, up: N = normalWorldGeometry.y;
  const s = (name: string, k: number): { c: N; n: N } => { const t = tex(name); return { c: texture(t.c, u.mul(k)), n: texture(t.n!, u.mul(k)) }; };
  const grass = s('grass', 1 / 2.6), litter = s('litter', 1 / 2.8), mud = s('mud', 1 / 3.1), cob = s('cobble', 1 / 2.7), rockT = tex('rock');
  const side: N = vec2(p.x.add(p.z), p.y).mul(1 / 5);
  const rock = { c: texture(rockT.c, side) as N, n: texture(rockT.n!, side) as N };
  const patch: N = texture(nz, u.mul(0.045)).r, fine: N = texture(nz, u.mul(0.31)).r;
  const kl: N = smoothstep(0.35, 0.65, w.g.add(patch.sub(0.5).mul(0.9)).add(fine.sub(0.5).mul(0.5)));
  const km: N = smoothstep(0.3, 0.72, w.r.add(fine.sub(0.5).mul(0.7)).add(patch.sub(0.5).mul(0.5)));
  // Broken paving survives in patches along the old road.
  const kc: N = smoothstep(0.45, 0.62, w.b.add(patch.sub(0.5).mul(1.5)).add(fine.sub(0.5).mul(0.5)));
  const kr: N = smoothstep(0.86, 0.7, up.add(fine.sub(0.5).mul(0.18)));
  // Lift the setts so that each stone reads.
  cob.c = cob.c.mul(1.25);
  const blend = (f: 'c' | 'n'): N => mix(mix(mix(mix(grass[f], litter[f], kl), mud[f], km), cob[f], kc), rock[f], kr);
  const c: N = blend('c').toVar(), n: N = blend('n').toVar();
  const low: N = texture(nz, u.mul(0.027)).g.add(fine.mul(0.22));
  const pud: N = smoothstep(0.872, 0.915, low.add(env.wet.mul(0.17)).add(km.max(kc).mul(0.05)).sub(c.g.mul(0.35))).mul(km.max(kc)).mul(smoothstep(0.96, 0.99, up)).toVar();
  const damp: N = env.wet.mul(0.6);
  m.colorNode = c.rgb.mul(texture(nz, u.mul(0.011)).g.mul(0.9).add(0.5)).mul(float(1).sub(damp.mul(0.45))).mul(float(1).sub(pud.mul(0.6)));
  // Indirect light reflects at grazing angles without occlusion, so open ground is kept matte away from standing water.
  m.roughnessNode = mix(mix(n.b, float(0.97), 0.62).mul(float(1).sub(damp.mul(0.24))), float(0.07), pud).clamp(0.05, 1);
  m.emissiveNode = skyMirror(pud.mul(0.42));
  m.normalNode = decodeNormal(n, float(1.15).mul(float(1).sub(pud.mul(0.92))));
  return m;
}

/** Alpha-tested leaves with wind and a cheap translucency term. Works with InstancedMesh. */
export function foliageMaterial(name: string, tex: TextureSource, o: { sway: number; bend?: boolean; tint?: number; cutoff?: number }): THREE.MeshStandardNodeMaterial {
  const m = new MatteStandardMaterial({ side: THREE.DoubleSide });
  const t = tex(name), c: N = texture(t.c, uv()), seed: N = hash(instanceIndex);
  const vary: N = seed.mul(0.5).add(0.72);
  m.colorNode = c.rgb.mul(vertexColor().rgb).mul(vary).mul(color(o.tint ?? 0xffffff));
  m.opacityNode = c.a; m.alphaTest = o.cutoff ?? 0.42;
  m.roughnessNode = float(0.86).sub(env.wet.mul(0.34)); m.metalnessNode = float(0);
  // Undo the back-face flip: leaves are lit by the shape of the crown rather than by each card.
  m.normalNode = normalView.mul(faceDirection as N);
  const thin: N = smoothstep(0.2, 1, dot(positionWorld.sub(cameraPosition).normalize(), env.sunDir as N).max(0));
  m.emissiveNode = c.rgb.mul(vertexColor().rgb).mul(env.sunColor as N).mul(thin.mul(0.12));
  // Vertex colour alpha is unavailable, so sway weight travels in its own attribute.
  const k: N = attribute('sway', 'float'), ph: N = seed.mul(20);
  const gust: N = sin((env.time as N).mul(1.3).add(ph).add(positionLocal.x.mul(0.4))).mul(0.6).add(sin((env.time as N).mul(3.7).add(ph.mul(1.7)).add(positionLocal.z.mul(1.3))).mul(0.3));
  m.positionNode = positionLocal.add(vec3(gust, gust.mul(0.25), gust.mul(0.7)).mul(k).mul(env.wind as N).mul(o.sway));
  return m;
}

/** Leaded windows. Vertex colour red is how brightly the room behind is lit. */
export function paneMaterial(tex: TextureSource, stained: boolean): THREE.MeshStandardNodeMaterial {
  const m = new THREE.MeshStandardNodeMaterial(), lit: N = vertexColor().r;
  let glass: N;
  if (stained) glass = (texture(tex('glass').c, uv()) as N).rgb;
  else {
    const q: N = uv().mul(5), d: N = vec2(q.x.add(q.y), q.x.sub(q.y)).fract().sub(0.5).abs();
    glass = mix(vec3(0.95, 0.43, 0.12), vec3(0.03, 0.02, 0.015), smoothstep(0.42, 0.47, d.x.max(d.y))).mul(texture(noiseTexture(), uv().mul(0.3)).r.mul(1.5).add(0.12));
  }
  m.colorNode = glass.mul(stained ? 0.35 : 0.12); m.roughnessNode = float(0.16); m.metalnessNode = float(0);
  m.emissiveNode = glass.mul(lit).mul(env.windows as N);
  return m;
}
