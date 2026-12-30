import * as THREE from 'three/webgpu';
import { cameraViewMatrix, float, mix, positionWorld, sin, texture, vec3, vertexColor } from 'three/tsl';
import { Assets } from '@nocturne/engine/assets/assets';
import { env, noiseTexture } from '@nocturne/engine/renderer/env';
import { foliageMaterial, paneMaterial, surfaceMaterial, terrainMaterial, type SurfaceDef } from '@nocturne/engine/renderer/materials';

// eslint-disable-next-line @typescript-eslint/no-explicit-any
type N = any;

const SURF: Record<string, SurfaceDef> = {
  ashlar: { tex: 'ashlar', tile: 4, moss: 0.55, porous: 0.75, normal: 1.1 }, rubble: { tex: 'rubble', tile: 3, moss: 0.75, porous: 0.75, normal: 1.1 },
  cobble: { tex: 'cobble', tile: 2.6, puddles: 1, porous: 0.85, normal: 1.15 }, flag: { tex: 'flag', tile: 3.6, porous: 0.2, rough: 0.8 },
  slate: { tex: 'slate', tile: 2.8, moss: 0.45, porous: 0.9 }, timber: { tex: 'timber', tile: 1.5, porous: 0.6 }, plaster: { tex: 'plaster', tile: 5.5, porous: 0.5 },
  bark: { tex: 'bark', tile: 1.7, moss: 0.95, porous: 0.8, normal: 1.3 }, rock: { tex: 'rock', tile: 4, moss: 0.95, porous: 0.8 },
  iron: { tex: 'iron', tile: 1.2, metal: 0.75, porous: 0.4 }, steel: { tex: 'iron', tile: 1.2, metal: 1, rough: 0.55, porous: 0.2, tint: 0xffffff },
  cloth: { tex: 'cloth', tile: 1, porous: 0.6, doubleSided: true }, leather: { tex: 'leather', tile: 0.8, porous: 0.4, tint: 0x8a6a4c }, thatch: { tex: 'grass', tile: 1.1, porous: 0.7, tint: 0xc8a878, doubleSided: true },
};
/** Texture repeat in metres for each material, as the mesh builder needs it. */
export const TILES: Record<string, number> = { ...Object.fromEntries(Object.entries(SURF).map(([k, v]) => [k, v.tile])), stained: 2.2, pane: 1, wax: 1, flame: 1, ember: 1, dark: 1, leaf_oak: 1, leaf_ivy: 1, leaf_pine: 1, leaf_fern: 1, leaf_grass: 1 };

/** Every material in the game, built once and shared. */
export class Library {
  private readonly mats = new Map<string, THREE.Material>();
  readonly tex = (name: string): { c: THREE.Texture; n?: THREE.Texture } => {
    const solo = name.startsWith('leaf') || name === 'glass';
    return { c: this.assets.texture(`textures/${name}_c.webp`, true), n: solo ? undefined : this.assets.texture(`textures/${name}_n.webp`, false) };
  };
  constructor(readonly assets: Assets) {}

  get(key: string): THREE.Material { let m = this.mats.get(key); if (!m) { m = this.make(key); m.name = key; this.mats.set(key, m); } return m; }
  private make(key: string): THREE.Material {
    if (SURF[key]) return surfaceMaterial(SURF[key], this.tex);
    if (key === 'terrain') return terrainMaterial(this.tex);
    if (key === 'stained' || key === 'pane') return paneMaterial(this.tex, key === 'stained');
    if (key.startsWith('leaf_')) return foliageMaterial(key, this.tex, { sway: key === 'leaf_grass' ? 0.16 : key === 'leaf_fern' ? 0.09 : key === 'leaf_ivy' ? 0.05 : 0.2, cutoff: key === 'leaf_pine' ? 0.35 : 0.42, tint: key === 'leaf_oak' ? 0xccdf7e : key === 'leaf_grass' ? 0xb8b880 : 0xb4cc92 });
    const flat = (o: THREE.MeshStandardMaterialParameters): THREE.Material => new THREE.MeshStandardNodeMaterial(o);
    if (key === 'wax') return flat({ color: 0xc9b891, roughness: 0.6, emissive: 0x3a1c08, emissiveIntensity: 0.6 });
    if (key === 'dark') return flat({ color: 0x050506, roughness: 0.9 });
    if (key === 'flame') { const m = new THREE.MeshBasicNodeMaterial(); m.colorNode = vec3(1, 0.55, 0.2).mul(sin((env.time as N).mul(11).add(positionWorld.x.mul(7)).add(positionWorld.z.mul(5))).mul(0.18).add(4.2)).mul(vertexColor() as N).mul(mix(0.4, 1, env.windows.div(2) as N)); return m; }
    if (key === 'ember') { const m = new THREE.MeshStandardNodeMaterial({ color: 0x120a07, roughness: 1 }); const n: N = texture(noiseTexture(), positionWorld.xz.mul(1.7).add((env.time as N).mul(0.05))).r; m.emissiveNode = vec3(1, 0.22, 0.04).mul(n.pow(3).mul(14)); return m; }
    if (key === 'water') return this.water();
    throw new Error(`Unknown material: ${key}`);
  }
  private water(): THREE.Material {
    const m = new THREE.MeshStandardNodeMaterial({ transparent: true }), nz = noiseTexture(), p: N = positionWorld.xz, t: N = env.time;
    const h = (o: N): N => texture(nz, p.add(o).mul(vec3(0.09, 0.2, 0).xy).add(vec3(t.mul(0.05), t.mul(0.012), 0).xy)).r.add(texture(nz, p.add(o).mul(0.31).sub(vec3(t.mul(0.035), 0, 0).xy)).b.mul(0.4));
    const e = 0.18, a: N = h(vec3(0, 0, 0).xy), nx: N = a.sub(h(vec3(e, 0, 0).xy)), nzz: N = a.sub(h(vec3(0, e, 0).xy));
    m.colorNode = mix(vec3(0.012, 0.02, 0.018), vec3(0.16, 0.18, 0.17), a.sub(0.82).mul(5).clamp(0, 1)); m.roughnessNode = float(0.07); m.metalnessNode = float(0);
    m.normalNode = (vec3(nx.mul(0.9), 1, nzz.mul(0.9)) as N).normalize().transformDirection(cameraViewMatrix);
    m.opacityNode = float(0.93);
    return m;
  }
}
