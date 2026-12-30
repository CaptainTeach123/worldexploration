import * as THREE from 'three/webgpu';
import { attribute, Break, cameraPosition, color, dFdx, dFdy, diffuseColor, dot, faceDirection, float, Fn, hash, If, Loop, mix, mrt, normalMap, normalView, normalWorld, normalWorldGeometry, positionLocal, positionView, positionViewDirection, positionWorld, roughness, sin, smoothstep, specularF90, step, texture, uv, vec2, vec3, vec4, vertexColor } from 'three/tsl';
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
  /** A surface without courses or joints, whose repetition can be hidden by blending in a second, shifted reading. */
  loose?: boolean;
  /** Texture set whose relief gives the fine grain close up. Coursed masonry needs one without courses, or small bricks appear on big ones. */
  grain?: string;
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
    (specularF90 as N).assign(mix(0.2, 1, smoothstep(0.5, 0.14, roughness as N)));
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

/** How strongly a wet surface mirrors, and which way it faces, for the pass that traces reflections through the picture. */
export function wetGloss(film: N, normal: N = normalWorld as N): ReturnType<typeof mrt> {
  const facing: N = normal.dot(positionWorld.sub(cameraPosition).negate().normalize()).clamp(0, 1);
  return mrt({ gloss: vec4((float(1).sub(facing).pow(4.4).mul(0.9).add(0.07).mul(film).mul(1.25) as N).clamp(0, 1), normal.x.mul(0.5).add(0.5), normal.z.mul(0.5).add(0.5), 1) });
}

/** Weight `k` of a layer, decided by which of the two stands higher: stones poke out of mud, and mud lies in the joints. */
const byHeight = (k: N, over: N, under: N): N => smoothstep(0.4, 0.6, k.add(over.sub(under).mul(k.mul(float(1).sub(k))).mul(2.6)));
/** Slow drift of hue between cold and warm, which no texture of a few metres can hold. */
const drift = (k: N, amount = 1): N => mix(vec3(1), mix(vec3(0.91, 0.97, 1.05), vec3(1.1, 1.01, 0.88), k), amount);

/**
 * Relief for a level surface: the view ray is marched into a height map and the last step refined by the
 * secant through its two ends, then a second short march towards the sun lets each stone shade its neighbour.
 * Returns the shifted coordinates, the height that was hit, and the sunlight that arrives there.
 */
function reliefFloor(h: THREE.Texture, base: N, depth: number, near: N): N {
  const STEPS = features.reliefSteps, texels: N = dFdx(base).length().max(dFdy(base).length()).mul(512).max(1).log2().toVar(), lod: N = texels.mul(0.7);
  return Fn(() => {
    const read = (at: N): N => (texture(h, at) as N).level(lod).r;
    const v: N = cameraPosition.sub(positionWorld).normalize(), move: N = v.xz.div(v.y.max(0.16)).mul(depth).mul(near).div(STEPS).negate().toVar(), at: N = base.toVar(), ray: N = float(1).toVar(), here: N = read(at).toVar(), before: N = float(0).toVar();
    Loop(STEPS, () => { If(here.greaterThanEqual(ray), () => { Break(); }); before.assign(ray.sub(here)); ray.subAssign(1 / STEPS); at.addAssign(move); here.assign(read(at)); });
    // Twice, because stone edges are too steep for one straight line.
    const back: N = here.sub(ray).max(0).toVar(), t: N = back.div(back.add(before).max(0.0001)).toVar();
    const mid: N = at.sub(move.mul(t)).toVar(), midRay: N = ray.add(t.div(STEPS)).toVar(), miss: N = read(mid).sub(midRay).toVar();
    If(miss.greaterThan(0), () => { t.assign(mix(t, float(1), miss.div(miss.add(before).max(0.0001)))); }).Else(() => { t.mulAssign(back.div(back.sub(miss).max(0.0001))); });
    at.subAssign(move.mul(t)); ray.addAssign(t.div(STEPS));
    const sun: N = env.sunDir, SHADE = 6, side: N = sun.xz.div(sun.y.max(0.2)).mul(depth).mul(0.75 / SHADE).toVar(), dark: N = float(0).toVar();
    If(near.greaterThan(0.02), () => { Loop(SHADE, ({ i }: { i: N }) => { const k: N = float(i).add(1); dark.assign(dark.max(read(at.add(side.mul(k))).sub(ray).sub(k.mul(0.75 / SHADE)).sub(0.02).mul(float(1.15).sub(k.div(SHADE))))); }); });
    return vec4(at, ray, float(1).sub(dark.mul(4.5).clamp(0, 0.85).mul(near)));
  })().toVar();
}

/**
 * Opens whatever stands between a camera high above and the person it follows. Each point is traced on along
 * the view ray to the ground, and is cut when it would land near that person, stands above head height and is
 * on the camera's side. Inside a church, everything above the piers is lifted off. The shadows stay whole.
 */
export function cutaway(): { keep: N; shadow: N } {
  const F: N = env.focus, p: N = positionWorld, v: N = p.sub(cameraPosition), t: N = F.y.sub(cameraPosition.y).div(v.y.min(-0.05)), ground: N = cameraPosition.xz.add(v.xz.mul(t)).sub(F.xz);
  const back: N = cameraPosition.xz.sub(F.xz).normalize(), side: N = p.xz.sub(F.xz).dot(back), up: N = p.y.sub(F.y), grain: N = hash(p.x.mul(31.7).floor().add(p.y.mul(37.1).floor().mul(57)).add(p.z.mul(33.9).floor().mul(113)));
  // A ragged, wide edge reads as mist eating into the wall rather than as a hole punched through it.
  const torn: N = texture(noiseTexture(), p.xz.add(p.y.mul(0.7)).mul(0.09)).r.sub(0.5).mul(9), hole: N = smoothstep(13, 7, ground.length().add(torn)).mul(smoothstep(-0.4, 0.5, side)).mul(smoothstep(1.5, 1.9, up)), roof: N = smoothstep(4.3, 4.6, up).mul(step(0.4, env.indoor as N)).mul(smoothstep(46, 40, p.xz.sub(F.xz).length()));
  return { keep: hole.max(roof).mul(env.over as N).lessThan(grain.mul(0.96).add(0.02)), shadow: float(1).greaterThan(0) };
}

/** Shared weathering: macro variation, stains, moss on ledges, rain and puddles. */
export function surfaceMaterial(def: SurfaceDef, tex: TextureSource): THREE.MeshStandardNodeMaterial {
  const m = new MatteStandardMaterial();
  const t = tex(def.tex), nz = noiseTexture(), p: N = positionWorld, near: N = smoothstep(13, 3, positionView.z.abs());
  let c: N = texture(t.c, uv()), n: N = texture(t.n!, uv());
  const up: N = normalWorldGeometry.y, side: N = p.x.add(p.z), steep: N = smoothstep(0.6, 0.2, up.abs());
  // Two projections blended by facing keep streaks vertical on walls and patches round on floors.
  const floor: N = smoothstep(0.4, 0.8, up), macro: N = mix(texture(nz, p.xy.add(p.zx).mul(0.031)).g, texture(nz, p.xz.mul(0.021)).g, floor).toVar();
  if (def.loose && features.detail) {
    const k: N = smoothstep(0.44, 0.56, mix(texture(nz, vec2(side, p.y).mul(0.19)).r, texture(nz, p.xz.mul(0.19)).r, floor).add(c.g.sub(0.3).mul(0.2))), at: N = uv().mul(0.79).add(vec2(0.37, 0.61));
    c = mix(c, texture(t.c, at), k); n = mix(n, texture(t.n!, at), k);
  }
  // Take out the tone that a whole repeat of the texture carries, or its light and dark courses band a tall wall every few metres.
  if (!def.doubleSided && !def.metal) { const t0: N = texture(t.c, uv()), whole: N = t0.level(14).rgb, here: N = t0.level(6.5).rgb; c = vec4(c.rgb.mul(mix(vec3(1), whole.div(here.max(0.02)), 0.6).clamp(0.6, 1.6)), 1); }
  const hue: N = mix(texture(nz, vec2(side.mul(0.013), p.y.mul(0.021).add(0.4))).r, texture(nz, p.xz.mul(0.013)).r, floor);
  let col: N = c.rgb.mul(vertexColor().rgb).mul(macro.mul(0.62).add(0.7)).mul(drift(smoothstep(0.3, 0.7, hue), def.metal ? 0.3 : 0.8));
  if (def.tint) col = col.mul(color(def.tint));
  let rough: N = n.b.mul(def.rough ?? 1).mul(macro.mul(0.34).add(0.84));
  let strength: N = float(def.normal ?? 1), tilt: N = null;
  if (features.detail && !def.doubleSided) {
    // Finer readings of the same relief keep masonry crisp at arm's length, and grit breaks up its flat faces.
    const grit: N = texture(nz, uv().mul(2.6)).b.sub(0.5), close: N = smoothstep(5, 1, positionView.z.abs());
    const fineN = tex(def.grain ?? def.tex).n!;
    tilt = (texture(fineN, uv().mul(3.7).add(0.37)) as N).rg.mul(2).sub(1).mul(0.34).mul(near).add((texture(fineN, uv().mul(11.3).add(0.13)) as N).rg.mul(2).sub(1).mul(0.24).mul(close));
    col = col.mul(grit.mul(near).mul(0.55).add(1)); rough = rough.add(grit.mul(near).mul(0.22));
  }
  if (!def.doubleSided && !def.metal) {
    // Decades of rain leave dark tongues under ledges and paler runs where lime has washed out.
    const run: N = texture(nz, vec2(side.mul(0.21), p.y.mul(0.026).add(macro.mul(0.1)))).r.mul(0.65).add(texture(nz, vec2(side.mul(0.77), p.y.mul(0.05))).b.mul(0.4)).toVar(), dark: N = smoothstep(0.47, 0.7, run).mul(steep);
    col = col.mul(float(1).sub(dark.mul(0.46))).mul(smoothstep(0.42, 0.26, run).mul(steep).mul(0.22).add(1)); rough = rough.sub(dark.mul(0.1));
  }
  if (def.moss) {
    const patch: N = texture(nz, p.xz.mul(0.09).add(p.y.mul(0.13))).r, fuzz: N = texture(nz, vec2(side, p.y).add(p.xz).mul(0.9)).b;
    const k: N = smoothstep(0.35, 0.95, up.mul(0.75).add(patch.mul(0.95)).sub(0.22).add(fuzz.sub(0.5).mul(0.4))).mul(def.moss);
    col = mix(col, mix(vec3(0.03, 0.042, 0.014), vec3(0.085, 0.092, 0.032), fuzz).mul(patch.add(0.6)), k);
    rough = mix(rough, float(0.95), k);
  }
  const damp: N = env.wet.mul(def.porous ?? 0.7);
  col = col.mul(float(1).sub(damp.mul(0.42)));
  rough = rough.mul(float(1).sub(damp.mul(0.42)));
  if (!def.doubleSided) {
    // Water runs down walls in rivulets while it rains, and leaves them glossy.
    const run: N = texture(nz, vec2(side.mul(0.42), p.y.mul(0.035).add((env.time as N).mul(0.075)))).b.mul(0.6).add(texture(nz, vec2(side.mul(0.11), p.y.mul(0.02))).r.mul(0.5)), k: N = smoothstep(0.52, 0.68, run).mul(steep).mul(env.rain as N).toVar();
    rough = mix(rough, float(0.2), k.mul(0.8)); col = col.mul(float(1).sub(k.mul(0.32)));
  }
  if (def.puddles) {
    const low: N = texture(nz, p.xz.mul(0.034)).r.add(texture(nz, p.xz.mul(0.13)).r.mul(0.35));
    const k: N = smoothstep(0.86, 0.92, low.add(env.wet.mul(0.17)).sub(c.g.mul(0.35))).mul(smoothstep(0.85, 0.97, up)).mul(def.puddles).toVar();
    rough = mix(rough, float(0.06), k);
    col = mix(col, col.mul(0.45), k);
    strength = strength.mul(float(1).sub(k.mul(0.93)));
    const drops: N = ripples(p.xz).mul(k).mul(0.42); tilt = tilt ? tilt.mul(float(1).sub(k)).add(drops) : drops;
  }
  if (!def.doubleSided) { const sn: N = snowCover(p, up).toVar(); col = mix(col, SNOW, sn) as N; rough = mix(rough, float(0.82), sn); strength = strength.mul(float(1).sub(sn.mul(0.7))); }
  m.colorNode = col; m.roughnessNode = rough.clamp(0.05, 1); m.metalnessNode = float(def.metal ?? 0);
  m.normalNode = decodeNormal(n, strength, tilt);
  if (def.doubleSided) m.side = THREE.DoubleSide;
  return m;
}

/** Terrain blends grass, leaf litter, mud and rock by slope and by painted vertex weights. */
export function terrainMaterial(tex: TextureSource): THREE.MeshStandardNodeMaterial {
  const m = new MatteStandardMaterial(), nz = noiseTexture(), p: N = positionWorld;
  const w: N = attribute('splat', 'vec4'); // r = track, g = litter, b = cobble, a = open sky
  const u: N = p.xz, up: N = normalWorldGeometry.y, patch: N = texture(nz, u.mul(0.045)).r.toVar(), fine: N = texture(nz, u.mul(0.31)).r.toVar();
  // Each loose layer is read twice, the second time turned and shifted, so that no patch of ground repeats.
  const pick: N = smoothstep(0.42, 0.58, texture(nz, u.mul(0.11).add(0.31)).r).toVar(), ca = Math.cos(0.65), sa = Math.sin(0.65), turned: N = vec2(u.x.mul(ca).sub(u.y.mul(sa)), u.x.mul(sa).add(u.y.mul(ca)));
  const s = (name: string, k: number): { c: N; n: N } => {
    const t = tex(name), c: N = texture(t.c, u.mul(k)), n: N = texture(t.n!, u.mul(k)); if (!features.detail) return { c, n };
    const at: N = turned.mul(k * 0.83).add(0.41), n2: N = texture(t.n!, at), q: N = n2.rg.sub(0.5), back: N = vec2(q.x.mul(ca).add(q.y.mul(sa)), q.y.mul(ca).sub(q.x.mul(sa))).add(0.5);
    return { c: mix(c, texture(t.c, at), pick), n: mix(n, vec4(back, n2.b, 1), pick) };
  };
  const grass = s('grass', 1 / 2.6), litter = s('litter', 1 / 2.8), mud = s('mud', 1 / 3.1), rockT = tex('rock'), ct = tex('cobble');
  const side: N = vec2(p.x.add(p.z), p.y).mul(1 / 5);
  const rock = { c: texture(rockT.c, side) as N, n: texture(rockT.n!, side) as N };
  const cob: { c: N; n: N } = { c: null, n: null }; let stone: N, shade: N = float(1);
  if (features.reliefSteps) {
    const k = 1 / 2.7, base: N = u.mul(k), near: N = smoothstep(26, 11, positionView.z.abs()).mul(smoothstep(0.03, 0.1, w.b)).toVar(), hit = reliefFloor(tex('cobble_h').c, base, 0.055 * k, near), dx: N = dFdx(base).toVar(), dy: N = dFdy(base).toVar();
    // The shifted coordinates jump at the edge of a stone, so the mip level has to come from the flat surface.
    cob.c = (texture(ct.c, hit.xy) as N).grad(dx, dy); cob.n = (texture(ct.n!, hit.xy) as N).grad(dx, dy); stone = mix((texture(tex('cobble_h').c, base) as N).r, hit.z, near).toVar(); shade = hit.w;
  } else { cob.c = texture(ct.c, u.mul(1 / 2.7)); cob.n = texture(ct.n!, u.mul(1 / 2.7)); stone = (texture(tex('cobble_h').c, u.mul(1 / 2.7)) as N).r.toVar(); }
  const luma = (x: N): N => dot(x.rgb, vec3(0.3, 0.6, 0.1)).mul(4).clamp(0, 1);
  const kl: N = byHeight(smoothstep(0.3, 0.7, w.g.add(patch.sub(0.5).mul(0.9)).add(fine.sub(0.5).mul(0.5))), luma(litter.c), luma(grass.c));
  const km: N = byHeight(smoothstep(0.22, 0.78, w.r.add(fine.sub(0.5).mul(0.7)).add(patch.sub(0.5).mul(0.5))), luma(mud.c), luma(litter.c).mul(1.2));
  // Broken paving survives in patches along the old road. Mud and leaves take its joints first and its crowns last.
  const kc: N = byHeight(smoothstep(0.36, 0.72, w.b.add(patch.sub(0.5).mul(1.5)).add(fine.sub(0.5).mul(0.5))), stone, float(0.55).add(luma(mud.c).mul(0.3))).toVar();
  const kr: N = smoothstep(0.86, 0.7, up.add(fine.sub(0.5).mul(0.18)));
  // Dirt settles between the setts, and wheels have polished their crowns.
  const joint: N = smoothstep(0.62, 0.15, stone), grime: N = joint.mul(0.75).max(smoothstep(0.5, 0.72, texture(nz, u.mul(0.17).add(0.7)).g.add(stone.mul(-0.22))).mul(0.6)).toVar();
  cob.c = mix(cob.c.mul(vec4(0.7, 0.72, 0.76, 1)), vec4(mud.c.rgb.mul(0.8), 1), grime);
  const blend = (f: 'c' | 'n'): N => mix(mix(mix(mix(grass[f], litter[f], kl), mud[f], km), cob[f], kc), rock[f], kr);
  const c: N = blend('c').toVar(), n: N = blend('n').toVar();
  const low: N = texture(nz, u.mul(0.027)).g.add(fine.mul(0.22)), hard: N = km.max(kc);
  // Water fills the joints before it closes over the stones.
  const pud: N = smoothstep(0.866, 0.916, low.sub(0.024).add(env.wet.mul(0.075)).add(hard.mul(0.05)).sub(c.g.mul(0.2)).sub(stone.sub(0.6).mul(kc).mul(0.09))).mul(hard).mul(smoothstep(0.96, 0.99, up)).toVar();
  const damp: N = env.wet.mul(0.6), open: N = w.a.toVar(), sn: N = snowCover(p, up).mul(mix(0.35, 1, open)).mul(float(1).sub(hard.mul(0.62))).toVar();
  // Sunlight is cut off between the stones, and so is the sky.
  const sunny: N = mix(float(1), shade, kc.mul(float(1).sub(pud))); m.receivedShadowNode = Fn(([lit]: N[]) => (lit as N).mul(sunny)) as unknown as typeof m.receivedShadowNode;
  m.aoNode = mix(float(1), smoothstep(-0.25, 0.75, stone), kc.mul(float(1).sub(pud)));
  const ground: N = c.rgb.mul(mix(0.8, 1, open)).mul(texture(nz, u.mul(0.011)).g.mul(0.7).add(0.62)).mul(drift(smoothstep(0.3, 0.7, texture(nz, u.mul(0.019).add(0.6)).r), 0.8)).mul(float(1).sub(damp.mul(mix(0.45, 0.62, hard)))).mul(float(1).sub(pud.mul(0.45)));
  m.colorNode = mix(ground, SNOW.mul(mix(0.7, 1, open)), sn);
  const polish: N = kc.mul(float(1).sub(grime)).mul(smoothstep(0.6, 0.95, stone)).mul(0.16);
  m.roughnessNode = mix(mix(n.b, float(0.97), mix(0.62, 0.2, kc)).sub(polish).add(fine.sub(0.5).mul(0.2)).mul(float(1).sub(damp.mul(mix(0.24, 0.95, hard)))), float(0.07), pud).max(sn.mul(0.8)).clamp(0.05, 1);
  if (features.reflect) m.mrtNode = wetGloss(pud.max(hard.mul(smoothstep(0.45, 1, env.wet as N)).mul(mix(0.12, 0.42, kc.mul(float(1).sub(grime))))).mul(float(1).sub(sn)));
  const near2: N = smoothstep(6, 1.5, positionView.z.abs()), micro: N = features.detail ? (texture(tex('mud').n!, u.mul(1.9)) as N).rg.mul(2).sub(1).mul(near2).mul(0.4).mul(float(1).sub(pud)) : vec2(0);
  m.normalNode = decodeNormal(n, float(1.15).mul(float(1).sub(pud.mul(0.92))).mul(float(1).sub(sn.mul(0.65))), ripples(u).mul(pud.add(hard.mul(0.1))).mul(0.42).add(micro));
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
