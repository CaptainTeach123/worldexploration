import { add, attribute, cos, dot, float, Fn, If, interleavedGradientNoise, mix, normalWorldGeometry, reference, renderGroup, screenCoordinate, sin, smoothstep, texture, vec2 } from 'three/tsl';
import { env } from './env';

// eslint-disable-next-line @typescript-eslint/no-explicit-any
type N = any;

/** Share of the sky that this point can see: baked per vertex for buildings and ground, one value for all else. */
export function skyVisibility(builder: N): N {
  if (builder.hasGeometryAttribute('sky')) return attribute('sky', 'float');
  if (builder.hasGeometryAttribute('splat')) return (attribute('splat', 'vec4') as N).w;
  return env.shelter;
}

/**
 * Image-based lighting without an image. Three asks an environment for the light arriving from a direction
 * after blurring by roughness: 1 gives the whole hemisphere for diffuse shading, and small values a reflection.
 * The sky is described by its zenith and two horizons, and the hidden part of it by the walls that hide it.
 */
export function skyEnvironment(): N {
  return Fn((_: unknown, builder: N) => {
    const dir: N = builder.context.getUV().toVar(), rough: N = float(builder.context.getTextureLevel()).toVar(), open: N = float(skyVisibility(builder)).mul(float(1).sub((env.indoor as N).mul(0.72))).clamp(0, 1).toVar();
    const flat: N = dir.xz.length(), sunward: N = dot(dir.xz, (env.sunDir as N).xz.normalize()).mul(0.5).add(0.5), rim: N = mix(env.ambAway as N, env.ambSun as N, mix(0.5, sunward, flat));
    // A mirror sees the gradient of the sky as it is, a rough surface sees half of all there is.
    const lift: N = mix(smoothstep(0, 0.62, dir.y), dir.y.mul(0.5).add(0.5).mul(0.85), rough), sky: N = mix(rim, env.ambUp as N, lift);
    const edge: N = rough.mul(0.92).add(0.06), above: N = smoothstep(edge.negate(), edge, dir.y);
    // Walls that close off the sky pass on a little of what falls on them. They stand low, so steep reflections still find sky.
    const hidden: N = float(1).sub(open).sqrt(), seen: N = mix(smoothstep(hidden.mul(0.6).sub(0.2), hidden.mul(0.6).add(0.16), dir.y).mul(open.mul(0.5).add(0.5)), open, smoothstep(0.12, 0.7, rough));
    const wall: N = mix(env.ambUp as N, env.ambGround as N, 0.42).mul(0.7).mul(open.mul(0.6).add(0.4)).add((env.ambLamp as N).mul((env.indoor as N).mul(5.4).add(1.6))), ground: N = (env.ambGround as N).mul(open.mul(0.8).add(0.2)).add((env.ambLamp as N).mul(0.45));
    return mix(ground, mix(wall, sky, seen), above);
  })();
}

/**
 * Shadow edges that are sharp at the foot of a post and soft at the shadow of a spire. The map can only be
 * compared, not read, so the distance of the caster is found by asking twice, at two depths, over a wide ring.
 */
// eslint-disable-next-line @typescript-eslint/no-explicit-any
export const softShadowFilter: any = Fn(({ depthTexture, shadowCoord, shadow, depthLayer }: any) => {
  const at = (uv: N, z: N): N => { let d: N = texture(depthTexture, uv); if (depthTexture.isArrayTexture) d = d.depth(depthLayer); return d.compare(z); };
  const half: N = (reference('camera.right', 'float', shadow) as N).setGroup(renderGroup), far: N = (reference('camera.far', 'float', shadow) as N).setGroup(renderGroup), size: N = (reference('mapSize', 'vec2', shadow) as N).setGroup(renderGroup);
  const perM: N = float(0.5).div(half).toVar(), depthM: N = float(1).div(far).toVar(), texel: N = float(1).div((size as N).x).toVar(), jit: N = interleavedGradientNoise(screenCoordinate.xy).toVar();
  // Each pixel moves every tap only within its own share of the disc. A free turn would give each pixel a different answer, which shows as a weave.
  const spot = (i: number, n: number, jit: N): N => { const a: N = jit.mul(0.6).add(i * 2.39996); return vec2(cos(a), sin(a)).mul(jit.add(i).div(n).sqrt()); };
  // On slopes a wide kernel reaches across the surface itself, so lift the comparison by the slope.
  const nl: N = dot(normalWorldGeometry, env.sunDir as N).abs().max(0.12), slope: N = float(1).sub(nl.mul(nl)).sqrt().div(nl).min(3).mul(depthM).div(perM).toVar();
  const ring = (metres: number, width: N, count: number): N => { let s: N = float(0); for (let i = 0; i < count; i++) { const o: N = spot(i, count, float(0.5)).mul(width); s = s.add(at(shadowCoord.xy.add(o), shadowCoord.z.sub(depthM.mul(metres)).sub(o.length().mul(slope)))); } return float(1).sub(s.div(count)); };
  const pen: N = env.penumbra, near: N = smoothstep(0, 0.4, ring(2.5, pen.mul(5).mul(perM), 5)), far_: N = smoothstep(0, 0.4, ring(13, pen.mul(20).mul(perM), 5));
  // Where the shadow at the middle comes from something close by, a taller thing further off must not blur it.
  const close: N = at(shadowCoord.xy, shadowCoord.z.sub(depthM.mul(2.5))).mul(float(1).sub(at(shadowCoord.xy, shadowCoord.z)));
  const width: N = pen.mul(near.mul(4.5).add(far_.mul(14)).mul(close.mul(-0.85).add(1)).add(0.35)).min(0.7).mul(perM).max(texel.mul(1.15)).toVar(), TAPS = 16;
  const disc = (from: number, to: number): N => { let s: N = float(0); for (let i = from; i < to; i++) { const o: N = spot(i, TAPS, jit).mul(width); s = add(s, at(shadowCoord.xy.add(o), shadowCoord.z.sub(o.length().mul(slope)))); } return s; };
  // The outermost taps settle most pixels: all lit or all dark means that no edge is near.
  const sum: N = disc(TAPS - 5, TAPS).toVar();
  If(sum.greaterThan(0.01).and(sum.lessThan(4.99)).or(near.add(far_).greaterThan(0.01).and(near.mul(far_).lessThan(0.99))), () => { sum.addAssign(disc(0, TAPS - 5)); sum.divAssign(TAPS); }).Else(() => { sum.divAssign(5); });
  return sum;
});
