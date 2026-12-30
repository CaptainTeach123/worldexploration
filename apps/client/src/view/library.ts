import * as THREE from 'three/webgpu';
import { cameraViewMatrix, float, mix, positionWorld, positionLocal, sin, smoothstep, texture, uv, varying, vec2, vec3, vertexColor } from 'three/tsl';
import { Assets } from '@nocturne/engine/assets/assets';
import { env, features, noiseTexture } from '@nocturne/engine/renderer/env';
import { cutaway, foliageMaterial, paneMaterial, ripples, surfaceMaterial, terrainMaterial, wetGloss, type SurfaceDef } from '@nocturne/engine/renderer/materials';

// eslint-disable-next-line @typescript-eslint/no-explicit-any
type N = any;

const SURF: Record<string, SurfaceDef> = {
  ashlar: { tex: 'ashlar', grain: 'rock', tile: 4, moss: 0.55, porous: 0.75, normal: 1.1 }, rubble: { tex: 'rubble', grain: 'rock', tile: 3, moss: 0.75, porous: 0.75, normal: 1.1 },
  cobble: { tex: 'cobble', grain: 'rock', tile: 2.6, puddles: 1, porous: 0.85, normal: 1.15 }, flag: { tex: 'flag', grain: 'rock', tile: 3.6, porous: 0.2, rough: 0.8 },
  slate: { tex: 'slate', grain: 'rock', tile: 2.8, moss: 0.45, porous: 0.9 }, timber: { tex: 'timber', tile: 1.5, porous: 0.6 }, plaster: { tex: 'plaster', tile: 5.5, porous: 0.5, loose: true },
  bark: { tex: 'bark', tile: 1.7, moss: 0.95, porous: 0.8, normal: 1.3 }, rock: { tex: 'rock', tile: 4, moss: 0.95, porous: 0.8, loose: true },
  iron: { tex: 'iron', tile: 1.2, metal: 0.75, porous: 0.4 }, steel: { tex: 'iron', tile: 1.2, metal: 1, rough: 0.55, porous: 0.2, tint: 0xffffff },
  cloth: { tex: 'cloth', tile: 1, porous: 0.6, doubleSided: true }, leather: { tex: 'leather', tile: 0.8, porous: 0.4, tint: 0x8a6a4c }, thatch: { tex: 'grass', tile: 1.1, porous: 0.7, tint: 0xc8a878, doubleSided: true },
};
// Trees and boulders place their own moss in vertex colour, so the shared moss layer only dusts them.
SURF.bark.moss = 0.5; SURF.boulder = { tex: 'rock', tile: 2.6, moss: 0.16, porous: 0.8, normal: 1.25 };
/** Texture repeat in metres for each material, as the mesh builder needs it. */
export const TILES: Record<string, number> = { ...Object.fromEntries(Object.entries(SURF).map(([k, v]) => [k, v.tile])), stained: 2.2, pane: 1, wax: 1, flame: 1, ember: 1, dark: 1, beam: 1, leaf_oak: 1, leaf_ivy: 1, leaf_pine: 1, leaf_fern: 1, leaf_grass: 1 };

// Modelled masonry and joinery: unbroken stone and oak, because the joints are real geometry. `block` and `board` are the same again for relief that lies on a wall and casts no shadow of its own.
SURF.dressed = { tex: 'dressed', tile: 1.7, moss: 0.22, porous: 0.75, normal: 1.1 }; SURF.block = SURF.dressed; SURF.hewn = { tex: 'hewn', tile: 1.1, moss: 0.12, porous: 0.6 }; SURF.board = SURF.hewn;
// Roofs shed water: moss keeps to patches, or every slope turns olive.
SURF.slate.moss = 0.2;
Object.assign(TILES, { dressed: 1.7, block: 1.7, hewn: 1.1, board: 1.1 });

/** Lets a material be cut open when it hides the player from a camera above. */
export function opens(m: THREE.Material): void { const { keep, shadow } = cutaway(); Object.assign(m, { maskNode: keep, maskShadowNode: shadow }); }

/** Every material in the game, built once and shared. */
export class Library {
  private readonly mats = new Map<string, THREE.Material>();
  readonly tex = (name: string): { c: THREE.Texture; n?: THREE.Texture } => {
    const solo = name.startsWith('leaf') || name === 'glass' || name.endsWith('_h');
    return { c: this.assets.texture(`textures/${name}_c.webp`, !name.endsWith('_h')), n: solo ? undefined : this.assets.texture(`textures/${name}_n.webp`, false) };
  };
  constructor(readonly assets: Assets) {}

  /** `opening` asks for the version that is cut away in front of the player. A name that ends in `!` never is. */
  get(name: string, opening = false): THREE.Material {
    const key = name.replace('!', ''), cut = opening && features.overhead && !name.endsWith('!') && !['terrain', 'water', 'beam'].includes(key), id = cut ? `${key}/cut` : key;
    let m = this.mats.get(id); if (!m) { m = this.make(key); if (cut) opens(m); m.name = key; this.mats.set(id, m); } return m;
  }
  preload(): void { for (const k of Object.keys(TILES)) this.get(k, true); this.get('terrain'); this.get('water'); }
  private make(key: string): THREE.Material {
    if (SURF[key]) return surfaceMaterial(SURF[key], this.tex);
    if (key === 'terrain') return terrainMaterial(this.tex);
    if (key === 'stained' || key === 'pane') return paneMaterial(this.tex, key === 'stained');
    if (key.startsWith('leaf_')) return foliageMaterial(key, this.tex, { sway: ({ leaf_grass: 0.16, leaf_fern: 0.08, leaf_ivy: 0.05, leaf_litter: 0, leaf_bramble: 0.06, leaf_twig: 0.12 } as Record<string, number>)[key] ?? 0.2, cutoff: 0.4 });
    const flat = (o: THREE.MeshStandardMaterialParameters): THREE.Material => new THREE.MeshStandardNodeMaterial(o);
    if (key === 'wax') return flat({ color: 0xc9b891, roughness: 0.6, emissive: 0x3a1c08, emissiveIntensity: 0.6 });
    if (key === 'dark') return flat({ color: 0x050506, roughness: 0.9 });
    if (key === 'flame') { const m = new THREE.MeshBasicNodeMaterial(); m.colorNode = vec3(1, 0.55, 0.2).mul(sin((env.time as N).mul(11).add(positionWorld.x.mul(7)).add(positionWorld.z.mul(5))).mul(0.18).add(2.6)).mul(vertexColor() as N).mul(mix(0.4, 1, env.windows.div(2) as N)); return m; }
    if (key === 'ember') { const m = new THREE.MeshStandardNodeMaterial({ color: 0x120a07, roughness: 1 }); const n: N = texture(noiseTexture(), positionWorld.xz.mul(1.7).add((env.time as N).mul(0.05))).r; m.emissiveNode = vec3(1, 0.22, 0.04).mul(n.pow(3).mul(14)); return m; }
    if (key === 'beam') {
      const m = new THREE.MeshBasicNodeMaterial({ transparent: true, depthWrite: false, side: THREE.DoubleSide, blending: THREE.AdditiveBlending, fog: false }), s: N = uv().y, d: N = env.sunDir, out: N = (vertexColor() as N).rgb.mul(2).sub(1), at: N = positionLocal.sub(d.mul(s.mul(17)));
      m.positionNode = at; const facing: N = varying(out.x.mul(d.x).add(out.y.mul(d.z)).max(0)), dust: N = texture(noiseTexture(), positionWorld.xy.mul(0.09).add((env.time as N).mul(0.006))).r.mul(1.3).sub(0.1);
      m.colorNode = (env.sunColor as N).mul(vec3(1, 0.86, 0.66)).mul(facing.pow(0.7)).mul(float(1).sub(varying(s) as N).pow(0.8)).mul(dust).mul(0.075).mul(float(1).sub((env.night as N).mul(0.7))).mul(float(1).sub((env.cloud as N).mul(0.75))); m.opacityNode = float(1);
      return m;
    }
    if (key === 'water') return this.water();
    throw new Error(`Unknown material: ${key}`);
  }
  /** River: two trains of waves carried by the current, foam in the shallows and rain rings when it falls. */
  private water(): THREE.Material {
    const m = new THREE.MeshStandardNodeMaterial({ transparent: true }), nz = noiseTexture(), p: N = positionWorld.xz, t: N = env.time, edge: N = uv().y.sub(0.5).abs().mul(2);
    const h = (o: N): N => { const q: N = p.add(o); return texture(nz, vec2(q.x.mul(0.07).sub(t.mul(0.045)), q.y.mul(0.17).add(t.mul(0.004)))).r.add(texture(nz, vec2(q.x.mul(0.23).sub(t.mul(0.09)), q.y.mul(0.31).sub(t.mul(0.012)))).b.mul(0.5)).add(texture(nz, q.mul(0.9).sub(vec2(t.mul(0.16), 0))).b.mul(0.13)); };
    const e = 0.14, a: N = h(vec2(0)).toVar(), dx: N = a.sub(h(vec2(e, 0))), dz: N = a.sub(h(vec2(0, e))), rain: N = ripples(p).mul(0.35);
    const foam: N = smoothstep(0.5, 0.95, edge.add(a.sub(0.75).mul(1.5))).mul(smoothstep(0.42, 0.7, texture(nz, vec2(p.x.mul(0.33).sub(t.mul(0.11)), p.y.mul(0.6))).b)).mul(0.75);
    m.colorNode = mix(mix(vec3(0.008, 0.017, 0.016), vec3(0.03, 0.036, 0.024), edge), vec3(0.42, 0.45, 0.44), foam); m.roughnessNode = mix(0.09, 0.8, foam); m.metalnessNode = float(0);
    const n: N = vec3(dx.mul(1.5).add(rain.x), 1, dz.mul(1.5).add(rain.y)).normalize();
    m.normalNode = n.transformDirection(cameraViewMatrix); m.emissiveNode = vec3(0.004, 0.008, 0.007).mul(mix(1, 0.1, env.night as N));
    if (features.reflect) m.mrtNode = wetGloss(float(1).sub(foam), vec3(n.x.mul(0.4), n.y, n.z.mul(0.4)).normalize());
    m.opacityNode = smoothstep(1, 0.86, edge).mul(0.2).add(0.78);
    return m;
  }
}
