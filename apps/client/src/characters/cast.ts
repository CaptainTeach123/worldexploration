import type { ClassId } from '@tln/shared/protocol';
import * as THREE from 'three/webgpu';
import * as SkeletonUtils from 'three/addons/utils/SkeletonUtils.js';
import { dot, float, materialColor, materialMetalness, materialRoughness, mix, normalView, positionView, positionViewDirection, smoothstep, texture, uv, vec3 } from 'three/tsl';
import type { Assets } from '@nocturne/engine/assets/assets';
import { MotionLibrary, type MotionFile } from '@nocturne/engine/animation/motion';
import { env, features, noiseTexture } from '@nocturne/engine/renderer/env';
import { MeshBuilder } from '@nocturne/engine/renderer/meshBuilder';
import type { WeaponId } from '@tln/shared/protocol';
import { lanternHead } from '../kit/house';
import { TILES, type Library } from '../view/library';
import { Hound } from './hound';
import { Humanoid, type GaitDef, type HumanoidStyle } from './humanoid';

/** Visual state of a character for one frame. Derived from replicated or predicted state. */
export interface ActorState { x: number; y: number; z: number; yaw: number; speed: number; act: string; actT: number; lantern: boolean; weapon?: WeaponId; crouch?: boolean;
  /** Velocity in the world, when known. Legs follow it, while the body faces `yaw`. */
  vx?: number; vz?: number;
  /** Danger is near, so weapons are drawn. */
  alert?: boolean;
  /** Seconds since a blow landed. */
  struck?: number;
  /** Health from 0 to 1, for a flinch when it falls. */
  hp?: number;
  talk?: boolean; airborne?: boolean;
  /** A point to look at, or a direction in the world with its pitch. */
  look?: readonly [number, number]; gaze?: number; gazeUp?: number;
  /** Tilt of the ground underneath, for a body that lies on it. */
  slope?: readonly [number, number];
  /** 0 is near and complete. 1 has no foot placement and half the rate. 2 is a figure in the distance. */
  lod?: number }
export interface Actor { readonly root: THREE.Object3D; update(s: ActorState, dt: number, ground: ((x: number, z: number) => number) | null): void; /** World position of a carried light, if any. */ lamp(out: THREE.Vector3): boolean; /** Forget the last frame, after time out of sight. */ wake(): void; dispose(): void }

const MODELS = ['soldier', 'merchant', 'farmer', 'cook', 'hunter', 'townsman', 'townswoman', 'guard', 'voice', 'warden', 'hound'] as const;
type Model = (typeof MODELS)[number];
const MAN: GaitDef[] = [{ clip: 'walk', at: 0.62 }, { clip: 'stride', at: 1.45 }, { clip: 'jog', at: 3.1, stride: 0.82 }, { clip: 'sprint', at: 5.5 }];
/** A long skirt allows shorter steps, and more of them. */
const WOMAN: GaitDef[] = [{ clip: 'walkw', at: 1.0, stride: 0.86 }, { clip: 'walkw', at: 1.7, stride: 0.95 }, { clip: 'jog', at: 3.1, stride: 0.6 }, { clip: 'jog', at: 5.5, stride: 0.68 }];
export const STYLES: Record<Exclude<Model, 'hound'>, HumanoidStyle> = {
  soldier: { height: 1.88, gaits: MAN, stand: ['stand', 'stand2'], girth: [0.12, 0.105, 0.125], tone: 1.25 }, merchant: { height: 1.94, gaits: MAN, stand: ['stand', 'stand2'], girth: [0.112, 0.1, 0.12], tone: 1.1 },
  farmer: { height: 1.9, gaits: MAN, stand: ['stand', 'stand2'], girth: [0.115, 0.1, 0.125], tone: 0.9 }, cook: { height: 1.7, gaits: WOMAN, stand: ['stand'], girth: [0.125, 0.12, 0.15], hem: 0.7, tone: 1.0 },
  hunter: { height: 1.82, gaits: MAN, stand: ['stand', 'stand2'], girth: [0.112, 0.098, 0.12], tone: 1.75 }, townsman: { height: 1.76, gaits: MAN, stand: ['stand', 'stand2'], girth: [0.105, 0.092, 0.1], tone: 0.42 }, townswoman: { height: 1.66, gaits: WOMAN, stand: ['stand'], girth: [0.1, 0.09, 0.15], hem: 0.8, tone: 0.55 },
  guard: { height: 1.84, gaits: MAN, stand: ['stand', 'stand2'], girth: [0.112, 0.1, 0.112], tone: 0.8 }, voice: { height: 2.35, gaits: [], stand: ['stand'], girth: [0.09, 0.08, 0.11], glide: true, tone: 0.75 }, warden: { height: 5.6, gaits: [{ clip: 'orc', at: 0.5 }, { clip: 'orc', at: 1 }], stand: ['stand'], girth: [0.14, 0.11, 0.14], heavy: true, tone: 1.1 },
};

/** Each calling is known by its outline from above: wide hat and cape, tall hat, feathered brim, cap and apron. */
const CALLING = { soldier: 'soldier', merchant: 'merchant', farmer: 'farmer', cook: 'cook' } as const;
// eslint-disable-next-line @typescript-eslint/no-explicit-any
type N = any;
/**
 * Wool, skin and iron from one baked texture. The colour tells them apart: skin is warm and light, armour is
 * grey. Cloth catches light on its nap at glancing angles, skin lets some through, and both show a weave or
 * pores up close that the texture is too coarse to hold.
 */
function livingMaterial(src: THREE.MeshStandardMaterial, kind: 'cloth' | 'hide' | 'bark'): THREE.MeshPhysicalNodeMaterial {
  const m = new THREE.MeshPhysicalNodeMaterial();
  Object.assign(m, { name: src.name, map: src.map, normalMap: src.normalMap, roughnessMap: src.roughnessMap, metalnessMap: src.metalnessMap, metalness: src.metalness, roughness: src.roughness, side: src.side }); m.normalScale.copy(src.normalScale).multiplyScalar(1.15); m.color.copy(src.color);
  const raw: N = src.map ? texture(src.map, uv()).rgb : vec3(0.3), top: N = raw.r.max(raw.g).max(raw.b), low: N = raw.r.min(raw.g).min(raw.b), sat: N = top.sub(low).div(top.max(0.02));
  const skin: N = kind === 'cloth' ? smoothstep(0.16, 0.3, raw.r).mul(smoothstep(0.2, 0.34, sat)).mul(smoothstep(0.78, 0.6, sat)).mul(smoothstep(0, 0.05, raw.r.sub(raw.g))).mul(smoothstep(-0.01, 0.03, raw.g.sub(raw.b))) : float(0);
  const near: N = smoothstep(7, 1.5, positionView.z.abs()), weave: N = texture(noiseTexture(), uv().mul(kind === 'cloth' ? 9 : 6)).b.sub(0.5).mul(near).toVar();
  m.colorNode = (materialColor as N).mul(weave.mul(mix(0.7, 0.2, skin)).add(1)).mul(mix(vec3(1), vec3(1.03, 0.99, 0.97), skin));
  const iron: N = (materialMetalness as N).mul(smoothstep(0.25, 0.1, sat)).toVar(); if (kind === 'cloth') m.metalnessNode = iron;
  m.roughnessNode = mix(materialRoughness as N, (materialRoughness as N).mul(0.62), skin).sub(iron.mul(0.55)).add(weave.mul(0.35)).clamp(0.2, 1);
  const nap: N = float(1).sub(skin).mul(float(1).sub(iron.mul(1.6)).max(0));
  m.sheen = 1; m.sheenNode = (kind === 'bark' ? vec3(0.05, 0.06, 0.03) : mix(vec3(top), raw, 0.4).mul(0.3).add(0.015)).mul(nap); m.sheenRoughnessNode = float(kind === 'hide' ? 0.4 : 0.55);
  // Blood under the skin reddens the line where light gives out.
  const lit: N = dot(normalView, positionViewDirection as N).clamp(0, 1);
  m.emissiveNode = raw.mul(vec3(1, 0.32, 0.2)).mul((env.ambUp as N).mul(0.35)).mul(skin).mul(float(1).sub(lit).pow(2));
  return m;
}

/** Loads every character once and hands out posed instances. */
export class Cast {
  private readonly models = new Map<Model, THREE.Object3D>();
  motion!: MotionLibrary;
  private readonly gear = new Map<string, THREE.Group>();
  constructor(private readonly assets: Assets, private readonly lib: Library) {}

  async load(): Promise<void> {
    const [file] = await Promise.all([fetch('assets/models/motion.json').then((r) => r.json() as Promise<MotionFile>), ...MODELS.map(async (m) => {
      const g = await this.assets.model(`models/${m}.glb`);
      g.scene.traverse((o) => {
        if (!(o instanceof THREE.Mesh)) return;
        o.castShadow = o.receiveShadow = true; o.frustumCulled = false;
        const mat = o.material as THREE.MeshStandardMaterial; mat.metalness = m === 'guard' ? 0.45 : 0.08; mat.roughness = Math.max(0.8, mat.roughness); mat.side = THREE.FrontSide;
        if (m !== 'hound') mat.color.setScalar(STYLES[m].tone);
        if (m === 'hound') { mat.metalness = 0; mat.roughness = 0.9; mat.color.setScalar(0.5); }
        // Sheen costs a second lobe for every light, which phones cannot spare.
        if (!features.detail) { this.track(mat); return; }
        const living = livingMaterial(mat, m === 'hound' ? 'hide' : m === 'warden' ? 'bark' : 'cloth'); o.material = living; this.track(living);
      });
      this.models.set(m, g.scene);
    })]);
    this.motion = new MotionLibrary(file);
    for (const w of ['sword', 'spear', 'axe', 'crossbow', 'knife', 'lantern'] as const) this.gear.set(w, this.buildGear(w));
  }
  private readonly skins: { m: { roughness: number; color: THREE.Color }; r: number; c: THREE.Color }[] = [];
  /** Rain soaks into cloth and hide: darker, and shining. */
  soak(wet: number): void { for (const s of this.skins) { s.m.roughness = s.r * (1 - wet * 0.5); s.m.color.copy(s.c).multiplyScalar(1 - wet * 0.32); } }
  private track(m: { roughness: number; color: THREE.Color }): void { this.skins.push({ m, r: m.roughness, c: m.color.clone() }); }
  spawn(kind: string, look = 0, cls: ClassId = 'merchant'): Actor {
    if (kind === 'hound') return new Hound(this.models.get('hound')!);
    const m = (kind === 'npc' ? (look === 5 || look === 6 || look === 1 ? 'guard' : [2, 9].includes(look) || (look >= 20 && look % 5 === 1) || (look >= 20 && look % 5 === 3) ? 'townswoman' : 'townsman') : kind === 'player' ? CALLING[cls] : kind) as Exclude<Model, 'hound'>;
    const o = SkeletonUtils.clone(this.models.get(m)!), seed = kind === 'npc' ? ((look * 0.618) % 1 + 1) % 1 : Math.random();
    if (kind === 'npc') { const c = this.cloth(m, look); o.traverse((q) => { if (q instanceof THREE.Mesh) q.material = c; }); }
    return new Humanoid(o, STYLES[m], this.motion, (n) => this.gear.get(n)!.clone(), seed);
  }
  private readonly cloths = new Map<string, THREE.Material>();
  /** Six dyes for each model. Townsfolk share them, so that a crowd costs a few materials instead of one each. */
  private cloth(m: Exclude<Model, 'hound'>, look: number): THREE.Material {
    const n = ((look * 47) % 17) % 6, k = `${m}${n}`; let c = this.cloths.get(k);
    if (!c) {
      let src: THREE.MeshStandardMaterial | null = null; this.models.get(m)!.traverse((o) => { if (o instanceof THREE.Mesh) src ??= o.material as THREE.MeshStandardMaterial; });
      const mt = src!.clone(), t = STYLES[m].tone * (0.78 + 0.44 * (n / 5)); mt.color.setRGB(t * (0.9 + 0.25 * ((n * 5) % 7) / 7), t, t * (0.8 + 0.35 * ((n * 3) % 5) / 5)); mt.roughness = this.skins.find((q) => q.m === src)?.r ?? mt.roughness; this.track(mt); this.cloths.set(k, (c = mt));
    }
    return c;
  }

  private buildGear(name: string): THREE.Group {
    const b = new MeshBuilder(TILES), g = new THREE.Group();
    if (name === 'sword') { b.mat('steel').box(0, 0.12, 0, 0.045, 0.72, 0.011, 0.004, false).poly([[-0.0225, 0.84, 0.004], [0.0225, 0.84, 0.004], [0, 0.93, 0]]).poly([[0.0225, 0.84, -0.004], [-0.0225, 0.84, -0.004], [0, 0.93, 0]]); b.mat('iron').box(0, 0.09, 0, 0.2, 0.028, 0.034, 0.008, false).lathe(0, 0, [[0, -0.115], [0.026, -0.1], [0.026, -0.07], [0.012, -0.06]], 8); b.mat('leather', 0.5).lathe(0, 0, [[0.014, -0.065], [0.017, 0], [0.014, 0.09]], 8); }
    else if (name === 'spear') { b.mat('timber', 0.8).tube([[0, -0.85, 0], [0, 0.2, 0], [0, 1.15, 0]], [0.016, 0.018, 0.015], 7); b.mat('steel').poly([[-0.045, 1.24, 0.004], [0.045, 1.24, 0.004], [0, 1.5, 0]]).poly([[0.045, 1.24, -0.004], [-0.045, 1.24, -0.004], [0, 1.5, 0]]).poly([[0.045, 1.24, 0.004], [-0.045, 1.24, 0.004], [0, 1.12, 0.012]]).poly([[-0.045, 1.24, -0.004], [0.045, 1.24, -0.004], [0, 1.12, -0.012]]); b.mat('iron').box(0, 1.08, 0, 0.17, 0.025, 0.025); }
    else if (name === 'axe') { b.mat('timber', 0.8).tube([[0, -0.25, 0], [0, 0.2, 0.01], [0, 0.62, 0]], [0.017, 0.016, 0.018], 7); b.mat('steel').extrude([[-0.03, 0.5], [0.05, 0.5], [0.19, 0.42], [0.21, 0.55], [0.18, 0.68], [0.05, 0.61], [-0.03, 0.61]], [], -0.012, 0.012); }
    else if (name === 'knife') { b.mat('steel').box(0, 0.07, 0, 0.034, 0.24, 0.008, 0.003, false).poly([[-0.017, 0.31, 0.003], [0.017, 0.31, 0.003], [0.012, 0.4, 0]]).poly([[0.017, 0.31, -0.003], [-0.017, 0.31, -0.003], [0.012, 0.4, 0]]); b.mat('iron').box(0, 0.05, 0, 0.062, 0.018, 0.024, 0.005, false); b.mat('timber', 0.6).lathe(0, 0, [[0, -0.07], [0.017, -0.065], [0.013, 0], [0.015, 0.05]], 8); }
    else if (name === 'crossbow') { b.push().move(0, 0.22, 0); b.mat('timber', 0.75).box(0, -0.22, 0, 0.045, 0.72, 0.06, 0.01, false); b.mat('iron').tube([[-0.36, 0.3, 0], [-0.2, 0.42, 0], [0, 0.46, 0], [0.2, 0.42, 0], [0.36, 0.3, 0]], [0.01, 0.017, 0.02, 0.017, 0.01], 6); b.mat('cloth', 0.8).beam([-0.36, 0.3, 0], [0, 0.12, 0.03], 0.006).beam([0.36, 0.3, 0], [0, 0.12, 0.03], 0.006); b.pop(); }
    else { b.mat('iron').tube([[0, 0, 0], [0, -0.05, 0], [0, -0.08, 0]], [0.006, 0.006, 0.006], 5); b.push().move(0, -0.42, 0); lanternHead(b, 0, 0, 0, 0.5); b.pop(); }
    for (const [m, geo] of b.build()) { const mesh = new THREE.Mesh(geo, this.lib.get(m)); mesh.castShadow = name !== 'lantern'; g.add(mesh); }
    return g;
  }
}
