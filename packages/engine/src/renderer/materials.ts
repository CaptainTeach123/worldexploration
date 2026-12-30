import * as THREE from 'three/webgpu';
import { attribute, Break, cameraPosition, color, dFdx, dFdy, diffuseColor, dot, faceDirection, float, Fn, hash, If, Loop, mix, normalMap, normalView, normalWorldGeometry, positionLocal, positionView, positionViewDirection, positionWorld, roughness, sin, smoothstep, specularF90, texture, uv, vec2, vec3, vertexColor } from 'three/tsl';
import { env, features, noiseTexture } from './env';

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
function decodeNormal(n: N, strength: N, add?: N): N {
  // Added relief, such as ripples, keeps its strength where the surface below is flattened by water.
  const read: N = n.rg.mul(2).sub(1).mul(strength), xy: N = (add ? read.add(add) : read).toVar();
  const z = float(1).sub(dot(xy, xy)).max(0.04).sqrt();
  return normalMap(vec3(xy.mul(0.5).add(0.5), z.mul(0.5).add(0.5)));
}

/** Rings spreading from raindrops: two layers of cells, each with its own rhythm. Returns a tangent-space tilt. */
export function ripples(p: N): N {
  const layer = (k: number, seed: number): N => {
    const q: N = p.mul(k).add(seed), c: N = q.floor(), h: N = hash(c.x.mul(127.1).add(c.y.mul(311.7)).add(seed)), t: N = (env.time as N).mul(h.mul(0.5).add(1.1)).add(h.mul(17)).fract();
    const at: N = q.fract().sub(0.5).sub(vec2(h.sub(0.5), h.mul(7.3).fract().sub(0.5)).mul(0.4)), d: N = at.length(), w: N = d.sub(t.mul(0.36)).mul(46);
    return at.div(d.max(0.02)).mul(sin(w.clamp(-4.7, 4.7))).mul(float(1).sub(t).pow(2)).mul(smoothstep(4.7, 1.5, w.abs()));
  };
  return layer(3.1, 0).add(layer(4.7, 13.7)).mul(env.rain as N);
}
/** How much snow lies here: always above the snow line, and below it only after a fall. */
function snowCover(p: N, up: N, ledge = 0): N {
  const nz: N = texture(noiseTexture(), p.xz.mul(0.043)).r, fine: N = texture(noiseTexture(), p.xz.mul(0.37)).b;
  const lies: N = smoothstep(-7, 9, p.y.sub(env.snowLine as N).add(nz.sub(0.5).mul(22))).max(env.snow as N);
  return smoothstep(0.42, 0.74, up.add(fine.sub(0.5).mul(0.5)).add(nz.sub(0.5).mul(0.35)).add(ledge)).mul(smoothstep(0.12, 0.6, lies.add(fine.mul(0.25).mul(lies))));
}
const SNOW: N = vec3(0.56, 0.61, 0.68);

/** Sky seen in still water. Lamps already reflect as highlights, but without this, puddles in daylight are black holes. */
export function skyMirror(amount: N): N {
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
  let strength: N = float(def.normal ?? 1), tilt: N = null;
  // A second, finer reading of the same relief keeps masonry crisp at arm's length.
  if (features.detail && !def.doubleSided) tilt = (texture(t.n!, uv().mul(3.7).add(0.37)) as N).rg.mul(2).sub(1).mul(0.38).mul(smoothstep(14, 3, positionView.z.abs()));
  if (def.moss) {
    const patch: N = texture(nz, p.xz.mul(0.09).add(p.y.mul(0.13))).r;
    const k: N = smoothstep(0.35, 0.95, up.mul(0.75).add(patch.mul(0.95)).sub(0.22)).mul(def.moss);
    col = mix(col, vec3(0.052, 0.066, 0.02).mul(patch.add(0.5)), k);
    rough = mix(rough, float(0.95), k);
  }
  const damp: N = env.wet.mul(def.porous ?? 0.7);
  col = col.mul(float(1).sub(damp.mul(0.42)));
  rough = rough.mul(float(1).sub(damp.mul(0.42)));
  if (!def.doubleSided) {
    // Water runs down walls in rivulets while it rains, and leaves them glossy.
    const side: N = p.x.add(p.z), run: N = texture(nz, vec2(side.mul(0.42), p.y.mul(0.035).add((env.time as N).mul(0.075)))).b.mul(0.6).add(texture(nz, vec2(side.mul(0.11), p.y.mul(0.02))).r.mul(0.5)), k: N = smoothstep(0.52, 0.68, run).mul(smoothstep(0.6, 0.2, up.abs())).mul(env.rain as N).toVar();
    rough = mix(rough, float(0.2), k.mul(0.8)); col = col.mul(float(1).sub(k.mul(0.32)));
  }
  if (def.puddles) {
    const low: N = texture(nz, p.xz.mul(0.034)).r.add(texture(nz, p.xz.mul(0.13)).r.mul(0.35));
    const k: N = smoothstep(0.86, 0.92, low.add(env.wet.mul(0.17)).sub(c.g.mul(0.35))).mul(smoothstep(0.85, 0.97, up)).mul(def.puddles).toVar();
    rough = mix(rough, float(0.06), k);
    col = mix(col, col.mul(0.3), k);
    strength = strength.mul(float(1).sub(k.mul(0.93)));
    m.emissiveNode = skyMirror(k.mul(0.42));
    const drops: N = ripples(p.xz).mul(k).mul(0.42); tilt = tilt ? tilt.mul(float(1).sub(k)).add(drops) : drops;
  }
  if (!def.doubleSided) { const sn: N = snowCover(p, up).toVar(); col = mix(col, SNOW, sn) as N; rough = mix(rough, float(0.82), sn); strength = strength.mul(float(1).sub(sn.mul(0.7))); if (m.emissiveNode) m.emissiveNode = (m.emissiveNode as N).mul(float(1).sub(sn)); }
  m.colorNode = col; m.roughnessNode = rough.clamp(0.05, 1); m.metalnessNode = float(def.metal ?? 0);
  m.normalNode = decodeNormal(n, strength, tilt);
  if (def.doubleSided) m.side = THREE.DoubleSide;
  return m;
}

/** Terrain blends grass, leaf litter, mud and rock by slope and by painted vertex weights. */
export function terrainMaterial(tex: TextureSource): THREE.MeshStandardNodeMaterial {
  const m = new MatteStandardMaterial(), nz = noiseTexture(), p: N = positionWorld;
  const w: N = attribute('splat', 'vec4'); // r = track, g = litter, b = cobble, a = open sky
  const u: N = p.xz, up: N = normalWorldGeometry.y;
  const s = (name: string, k: number): { c: N; n: N } => { const t = tex(name); return { c: texture(t.c, u.mul(k)), n: texture(t.n!, u.mul(k)) }; };
  const grass = s('grass', 1 / 2.6), litter = s('litter', 1 / 2.8), mud = s('mud', 1 / 3.1), cob = s('cobble', 1 / 2.7), lift: { d: N } = { d: float(0) }, rockT = tex('rock');
  const side: N = vec2(p.x.add(p.z), p.y).mul(1 / 5);
  const rock = { c: texture(rockT.c, side) as N, n: texture(rockT.n!, side) as N };
  const patch: N = texture(nz, u.mul(0.045)).r, fine: N = texture(nz, u.mul(0.31)).r;
  const kl: N = smoothstep(0.35, 0.65, w.g.add(patch.sub(0.5).mul(0.9)).add(fine.sub(0.5).mul(0.5)));
  const km: N = smoothstep(0.3, 0.72, w.r.add(fine.sub(0.5).mul(0.7)).add(patch.sub(0.5).mul(0.5)));
  // Broken paving survives in patches along the old road.
  const kc: N = smoothstep(0.45, 0.62, w.b.add(patch.sub(0.5).mul(1.5)).add(fine.sub(0.5).mul(0.5)));
  const kr: N = smoothstep(0.86, 0.7, up.add(fine.sub(0.5).mul(0.18)));
  if (features.parallax) {
    // March the view ray into a height map, so that setts stand proud and hide the joints behind them.
    const h = tex('cobble_h').c, k = 1 / 2.7, base: N = u.mul(k), near: N = smoothstep(16, 6, positionView.z.abs()), depth = 0.05 * k;
    const marched: N = Fn(() => {
      const v: N = cameraPosition.sub(p).normalize(), slide: N = v.xz.div(v.y.max(0.22)).mul(depth).mul(near).negate(), at: N = base.toVar(), layer: N = float(1).toVar(), STEPS = 9;
      Loop(STEPS, () => { const here: N = (texture(h, at) as N).level(0).r; If(here.greaterThanEqual(layer), () => { Break(); }); layer.subAssign(1 / STEPS); at.addAssign(slide.div(STEPS)); });
      return vec3(at, layer);
    })().toVar();
    const ct = tex('cobble'); cob.c = texture(ct.c, marched.xy); cob.n = texture(ct.n!, marched.xy); lift.d = float(1).sub(marched.z).mul(near);
  }
  // Lift the setts so that each stone reads.
  cob.c = cob.c.mul(1.25).mul(float(1).sub(lift.d.mul(0.55)));
  const blend = (f: 'c' | 'n'): N => mix(mix(mix(mix(grass[f], litter[f], kl), mud[f], km), cob[f], kc), rock[f], kr);
  const c: N = blend('c').toVar(), n: N = blend('n').toVar();
  const low: N = texture(nz, u.mul(0.027)).g.add(fine.mul(0.22));
  const pud: N = smoothstep(0.872, 0.915, low.add(env.wet.mul(0.135)).add(km.max(kc).mul(0.05)).sub(c.g.mul(0.35))).mul(km.max(kc)).mul(smoothstep(0.96, 0.99, up)).toVar();
  const damp: N = env.wet.mul(0.6), open: N = w.a.toVar(), sn: N = snowCover(p, up).mul(mix(0.35, 1, open)).mul(float(1).sub(km.max(kc).mul(0.62))).toVar();
  // Ambient light is only as strong as the piece of sky that each point can see.
  m.aoNode = open;
  const ground: N = c.rgb.mul(mix(0.68, 1, open)).mul(texture(nz, u.mul(0.011)).g.mul(0.9).add(0.5)).mul(float(1).sub(damp.mul(0.45))).mul(float(1).sub(pud.mul(0.6)));
  m.colorNode = mix(ground, SNOW.mul(mix(0.7, 1, open)), sn);
  // Indirect light reflects at grazing angles without occlusion, so open ground is kept matte away from standing water.
  m.roughnessNode = mix(mix(n.b, float(0.97), 0.62).mul(float(1).sub(damp.mul(0.24))), float(0.07), pud).max(sn.mul(0.8)).clamp(0.05, 1);
  m.emissiveNode = skyMirror(pud.mul(0.42).mul(open).mul(float(1).sub(sn)));
  m.normalNode = decodeNormal(n, float(1.15).mul(float(1).sub(pud.mul(0.92))).mul(float(1).sub(sn.mul(0.65))), ripples(u).mul(pud.add(km.max(kc).mul(0.1))).mul(0.42));
  return m;
}

/** A leaf is thin: light that strikes the far side comes through warmer and greener, most strongly towards the source. */
class ThinLeafLighting extends (THREE as N).PhysicalLightingModel {
  direct(input: N, builder: N): void {
    super.direct(input, builder);
    const L: N = input.lightDirection, through: N = dot(positionViewDirection as N, L.negate()).max(0).pow(5).mul(0.85).add(dot(normalView as N, L.negate()).max(0).mul(0.42));
    input.reflectedLight.directDiffuse.addAssign((diffuseColor as N).rgb.mul(vec3(1.35, 1.2, 0.45)).mul(input.lightColor).mul(through.mul(0.318)));
  }
}
class LeafMaterial extends MatteStandardMaterial { override setupLightingModel(): N { return new ThinLeafLighting(); } }

/** Alpha-tested leaves with wind and light passing through. Works with InstancedMesh, whose instance colour tints each plant. */
export function foliageMaterial(name: string, tex: TextureSource, o: { sway: number; bend?: boolean; tint?: number; cutoff?: number }): THREE.MeshStandardNodeMaterial {
  const m = new LeafMaterial({ side: THREE.DoubleSide });
  // Reading slightly finer levels than usual keeps the gaps between leaves open. Multisampled coverage hides the shimmer.
  const t = tex(name), c: N = (texture(t.c, uv()) as N).bias(-0.6), at: N = positionWorld;
  const vary: N = (texture(noiseTexture(), at.xz.mul(0.13).add(at.y.mul(0.09))) as N).r.mul(0.5).add(0.75);
  const sn: N = snowCover(at, normalWorldGeometry.y, 0.28).mul(0.85).toVar();
  m.colorNode = mix(c.rgb.mul(vertexColor().rgb).mul(vary).mul(color(o.tint ?? 0xffffff)).mul(float(1).sub((env.wet as N).mul(0.2))), SNOW, sn);
  // Averaging alpha down the mip chain fattens dense sprays into solid plates and erases thin twigs. These factors, measured from the baked cards, keep the share of each card that is covered the same at every level.
  const px: N = uv().mul(1024), level: N = dFdx(px).length().max(0.01).mul(dFdy(px).length().max(0.01)).log2().mul(0.5).sub(0.6).clamp(0, 7);
  m.opacityNode = c.a.mul(name === 'leaf_twig' ? smoothstep(2, 6, level).mul(0.5).add(1) : float(1).sub(smoothstep(0, 2.2, level).mul(name === 'leaf_pine' ? 0.27 : 0.15))); m.alphaTest = o.cutoff ?? 0.42; m.alphaToCoverage = true;
  m.roughnessNode = float(0.8).sub(env.wet.mul(0.34)); m.metalnessNode = float(0);
  // Undo the back-face flip: leaves are lit by the shape of the crown rather than by each card.
  m.normalNode = normalView.mul(faceDirection as N);
  // Vertex colour alpha is unavailable, so sway weight travels in its own attribute.
  // Gusts cross the land as moving fronts, so that a wood bows in waves instead of trembling in place.
  // positionLocal already holds the placed instance, so phase follows the ground and survives re-bucketing.
  const front: N = (texture(noiseTexture(), positionLocal.xz.mul(0.009).sub(vec2((env.time as N).mul(0.045), (env.time as N).mul(0.018)))) as N).level(0).r, push: N = smoothstep(0.4, 0.72, front).mul(1.7).add(0.35);
  const k: N = attribute('sway', 'float'), T: N = env.time;
  const gust: N = sin(T.mul(1.3).add(positionLocal.x.mul(0.4)).add(positionLocal.z.mul(0.23))).mul(0.6).add(sin(T.mul(3.7).add(positionLocal.z.mul(1.3)).add(positionLocal.y.mul(0.9))).mul(0.3)), flutter: N = sin(T.mul(9).add(positionLocal.x.mul(3.1)).add(positionLocal.y.mul(4.3))).mul(0.07);
  m.positionNode = positionLocal.add(vec3(gust.add(push.sub(0.35).mul(1.1)), gust.mul(0.25).sub(push.mul(0.12)).add(flutter), gust.mul(0.7).add(push.sub(0.35).mul(0.45))).mul(push).mul(k).mul(env.wind as N).mul(o.sway));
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
