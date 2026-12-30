import * as THREE from 'three/webgpu';
import { instancedBufferAttribute, smoothstep, uv, vec2 } from 'three/tsl';
import { MeshBuilder } from '@nocturne/engine/renderer/meshBuilder';
import { makeRng } from '@tln/shared/math';
import { SURVIVAL } from '@tln/shared/config';
import { boulder } from '../kit/props';
import { billboard } from './effects';
import { buildForagePlant } from './forage';
import { TILES, type Library } from './library';

/** Small world objects that come and go with the simulation. */
export function buildThing(lib: Library, kind: string, sub: string, seed: number): THREE.Group {
  const b = new MeshBuilder(TILES), r = makeRng(seed + 5), g = new THREE.Group();
  const stick = (x: number, z: number, a: number, len: number, rad: number, y = 0.06, tilt = 0): void => { b.push().move(x, y, z).rotY(a).rotX(Math.PI / 2 - tilt); b.mat('bark', 0.9).tube([[0, -len / 2, 0], [0.02, 0, 0.01], [0, len / 2, 0]], [rad, rad * 0.95, rad * 0.7], 6, { cap: true }); b.pop(); };
  if (kind === 'fire') { for (let i = 0; i < 9; i++) { const a = (i / 9) * 6.283; boulder(b, Math.sin(a) * 0.62, 0.02, Math.cos(a) * 0.62, 0.15 + r() * 0.05, i * 91 + seed); } for (let i = 0; i < 6; i++) stick(Math.sin(i * 1.05) * 0.12, Math.cos(i * 1.05) * 0.12, i * 1.05, 0.95, 0.055, 0.2, 0.42); b.mat('ember'); for (let i = 0; i < 16; i++) b.box((r() - 0.5) * 0.6, 0.01, (r() - 0.5) * 0.6, 0.1, 0.07, 0.1, 0.02); }
  else if (kind === 'ward') { b.mat('wax').tint(1.5, 1.5, 1.45); const n = 150, R = SURVIVAL.wardRadius - 0.3; for (let i = 0; i < n; i++) { const a = (i / n) * 6.283, w = 0.05 + r() * 0.05, q = R + (r() - 0.5) * 0.09; b.lathe(Math.sin(a) * q, Math.cos(a) * q, [[w * 1.7, 0], [w * 0.8, 0.035], [0, 0.05]], 5); } }
  else if (kind === 'tripwire') { for (const s of [-1, 1]) b.mat('timber', 0.7).beam([s * 1.5, -0.1, 0], [s * 1.5, 0.55, 0], 0.05); b.mat('cloth', 0.7).beam([-1.5, 0.3, 0], [1.5, 0.3, 0], 0.012); b.mat('iron'); for (const x of [-0.7, 0, 0.7]) b.lathe(x, 0, [[0.045, 0.2], [0.03, 0.26], [0, 0.29]], 7); }
  else if (kind === 'bolt') { b.push().rotX(Math.PI / 2); b.mat('timber').tube([[0, -0.25, 0], [0, 0.25, 0]], [0.008, 0.008], 5); b.mat('iron').lathe(0, 0, [[0.016, 0.25], [0, 0.32]], 5); b.pop(); }
  else if (buildForagePlant(b, sub, r)) { /* built */ }
  else if (sub === 'wood') { for (let i = 0; i < 5; i++) stick((r() - 0.5) * 0.25, (r() - 0.5) * 0.5, (r() - 0.5) * 0.7, 0.8 + r() * 0.4, 0.045 + r() * 0.02, 0.05 + (i > 2 ? 0.09 : 0)); }
  else if (sub === 'rowan') { for (let i = 0; i < 6; i++) b.mat('leaf_ivy', 1).card((r() - 0.5) * 0.5, 0.02, (r() - 0.5) * 0.5, 0.55, 0.75, r() * 6, 0.5, [0, -0.6, 0], 0, 0.6); b.mat('cloth').tint(0.75, 0.07, 0.04); for (let i = 0; i < 40; i++) { const y = 0.25 + r() * 0.5; b.lathe((r() - 0.5) * 0.7, (r() - 0.5) * 0.7, [[0, y], [0.018, y + 0.018], [0, y + 0.036]], 5); } }
  else if (kind === 'clue') { b.push().rotY(r() * 6); b.mat('timber', 0.6).box(0, 0, 0, 0.42, 0.24, 0.32, 0.03); b.mat('leather', 0.8).box(0.02, 0.24, 0, 0.24, 0.045, 0.3, 0.01); b.mat('cloth').tint(1.15, 1.02, 0.78).quad([-0.12, 0.295, 0.16], [0.15, 0.295, 0.13], [0.13, 0.297, -0.17], [-0.13, 0.297, -0.13]); b.mat('wax').lathe(-0.13, 0.1, [[0.03, 0.24], [0.027, 0.36], [0, 0.365]], 6); b.mat('flame').lathe(-0.13, 0.1, [[0.003, 0.37], [0.013, 0.395], [0, 0.45]], 5); b.pop(); }
  for (const [m, geo] of b.build()) { const mesh = new THREE.Mesh(geo, lib.get(m)); mesh.castShadow = !['ember', 'wax', 'flame'].includes(m); mesh.receiveShadow = true; g.add(mesh); }
  return g;
}

/** CPU-simulated specks: blood, sparks, embers and dust. */
export class Specks {
  readonly mesh: THREE.InstancedMesh;
  private readonly pos: THREE.InstancedBufferAttribute; private readonly col: THREE.InstancedBufferAttribute;
  private readonly live: { x: number; y: number; z: number; vx: number; vy: number; vz: number; t: number; life: number; s: number; g: number; c: readonly [number, number, number] }[] = [];
  constructor(private readonly cap = 420) {
    this.pos = new THREE.InstancedBufferAttribute(new Float32Array(cap * 4), 4); this.col = new THREE.InstancedBufferAttribute(new Float32Array(cap * 4), 4); this.pos.setUsage(THREE.DynamicDrawUsage); this.col.setUsage(THREE.DynamicDrawUsage);
    // eslint-disable-next-line @typescript-eslint/no-explicit-any
    const m = new THREE.MeshBasicNodeMaterial({ transparent: true, depthWrite: false, fog: false }), p: any = instancedBufferAttribute(this.pos, 'vec4'), c: any = instancedBufferAttribute(this.col, 'vec4');
    m.vertexNode = billboard(p.xyz, vec2(p.w, p.w), false);
    m.colorNode = c.rgb; m.opacityNode = smoothstep(0.5, 0.2, uv().sub(0.5).length()).mul(c.a);
    this.mesh = new THREE.InstancedMesh(new THREE.PlaneGeometry(1, 1), m, cap); this.mesh.frustumCulled = false; this.mesh.count = 0; this.mesh.renderOrder = 7;
  }
  burst(x: number, y: number, z: number, n: number, kind: 'blood' | 'spark' | 'ember' | 'dust' | 'breath'): void {
    const K = { blood: [2.6, 0.045, 0.7, 9, [0.13, 0.008, 0.006]], spark: [5, 0.022, 0.35, 6, [6, 3.6, 1.4]], ember: [0.5, 0.02, 2.4, -0.5, [5, 1.7, 0.4]], dust: [1.3, 0.35, 1.5, -0.1, [0.05, 0.05, 0.055]], breath: [0.16, 0.12, 1.5, -0.12, [0.2, 0.22, 0.25]] } as const, [v, s, life, g, c] = K[kind];
    for (let i = 0; i < n && this.live.length < this.cap; i++) { const a = Math.random() * 6.283, u = Math.random() * 2 - 0.4, k = v * (0.4 + Math.random()); this.live.push({ x, y, z, vx: Math.sin(a) * k, vy: u * k * 0.8 + (kind === 'ember' ? 0.8 : 0), vz: Math.cos(a) * k, t: 0, life: life * (0.6 + Math.random() * 0.7), s: s * (0.6 + Math.random()), g, c }); }
  }
  update(dt: number): void {
    let n = 0;
    for (let i = this.live.length - 1; i >= 0; i--) { const p = this.live[i]; p.t += dt; if (p.t > p.life) { this.live[i] = this.live[this.live.length - 1]; this.live.pop(); continue; } p.vy -= p.g * dt; p.x += p.vx * dt; p.y += p.vy * dt; p.z += p.vz * dt; const k = p.t / p.life; this.pos.setXYZW(n, p.x, p.y, p.z, p.s * (1 + (p.s > 0.06 ? k * 2.4 : 0))); this.col.setXYZW(n, p.c[0], p.c[1], p.c[2], (1 - k) * (p.s > 0.2 ? 0.4 : p.s > 0.06 ? 0.14 : 1)); n++; }
    this.mesh.count = n; this.pos.needsUpdate = true; this.col.needsUpdate = true;
  }
}
