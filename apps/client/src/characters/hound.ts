import * as THREE from 'three/webgpu';
import { autoSkin, type BoneDef } from '@nocturne/engine/animation/motion';
import { clamp, smoothstep } from '@tln/shared/math';
import type { Actor, ActorState } from './cast';

/** Joint positions in the aligned model, where the hound faces +Z and stands on y = 0. */
const BONES: BoneDef[] = [
  { name: 'pelvis', parent: null, head: [0, 1.15, -0.55], tail: [0, 1.15, -0.25] }, { name: 'spine', parent: 'pelvis', head: [0, 1.2, -0.25], tail: [0, 1.2, 0.08], radius: 1.1 }, { name: 'chest', parent: 'spine', head: [0, 1.2, 0.08], tail: [0.04, 1.18, 0.4], radius: 1.25 },
  { name: 'neck', parent: 'chest', head: [0.03, 1.32, 0.38], tail: [0, 1.5, 0.48] }, { name: 'head', parent: 'neck', head: [0, 1.53, 0.5], tail: [-0.16, 1.4, 0.76], radius: 1.3 },
  { name: 'tail1', parent: 'pelvis', head: [0, 1.1, -0.76], tail: [-0.04, 0.72, -0.88] }, { name: 'tail2', parent: 'tail1', head: [-0.04, 0.72, -0.88], tail: [-0.1, 0.3, -1.05] },
  ...([[1, 0.14, 0.36, 0.17, 0.38, 0.17, 0.44], [-1, -0.07, 0.28, -0.11, 0.24, -0.17, 0.28]] as const).flatMap(([s, x0, z0, x1, z1, x2, z2]): BoneDef[] => [{ name: `fu${s}`, parent: 'chest', head: [x0, 0.98, z0], tail: [x1, 0.6, z1], side: s }, { name: `fl${s}`, parent: `fu${s}`, head: [x1, 0.6, z1], tail: [x2, 0.03, z2], side: s }]),
  ...([[1, 0.14, -0.5, 0.2, -0.46, 0.22, -0.62, 0.24, -0.46], [-1, -0.11, -0.6, -0.17, -0.57, -0.2, -0.8, -0.28, -0.7]] as const).flatMap(([s, x0, z0, x1, z1, x2, z2, x3, z3]): BoneDef[] => [{ name: `ht${s}`, parent: 'pelvis', head: [x0, 1.02, z0], tail: [x1, 0.72, z1], side: s }, { name: `hs${s}`, parent: `ht${s}`, head: [x1, 0.72, z1], tail: [x2, 0.42, z2], side: s }, { name: `hf${s}`, parent: `hs${s}`, head: [x2, 0.42, z2], tail: [x3, 0.03, z3], side: s }]),
];
const SCALE = 0.84;
let shared: { geo: THREE.BufferGeometry; mat: THREE.Material } | null = null;

/** Procedurally animated quadruped: trot, gallop, stalking stillness and a lunging bite. */
export class Hound implements Actor {
  readonly root = new THREE.Group();
  private readonly b: Record<string, THREE.Bone>;
  private readonly eyes: THREE.Mesh[] = [];
  private phase = Math.random() * 6; private t = Math.random() * 9; private speed = 0; private crouch = 0; private bite = 0;

  constructor(src: THREE.Object3D) {
    if (!shared) {
      let m: THREE.Mesh | null = null; src.updateMatrixWorld(true); src.traverse((o) => { if (o instanceof THREE.Mesh) m ??= o; });
      const from = m! as THREE.Mesh, g = from.geometry.clone();
      // Decompress, then align the sculpt with its spine along +Z.
      const p = g.getAttribute('position'), n = g.getAttribute('normal'), P = new Float32Array(p.count * 3), N = new Float32Array(p.count * 3), v = new THREE.Vector3(), nm = new THREE.Matrix3().getNormalMatrix(from.matrixWorld);
      for (let i = 0; i < p.count; i++) { v.fromBufferAttribute(p, i).applyMatrix4(from.matrixWorld).toArray(P, i * 3); v.fromBufferAttribute(n, i).applyMatrix3(nm).normalize().toArray(N, i * 3); }
      g.setAttribute('position', new THREE.BufferAttribute(P, 3)); g.setAttribute('normal', new THREE.BufferAttribute(N, 3));
      const a = 15.358 * (Math.PI / 180); g.translate(-0.1222, 0.8954, 0.1138); g.applyMatrix4(new THREE.Matrix4().makeRotationY(-(Math.PI / 2 - a)));
      shared = { geo: g, mat: from.material as THREE.Material };
    }
    const { mesh, bones } = autoSkin(shared.geo, BONES, shared.mat); this.b = bones;
    mesh.castShadow = true; mesh.receiveShadow = true; mesh.frustumCulled = false; mesh.scale.setScalar(SCALE); this.root.add(mesh);
    // Eyes hold their own light, and are often all that can be seen.
    const em = new THREE.MeshBasicMaterial({ color: new THREE.Color(5.5, 3.4, 1.2), fog: false });
    for (const [x, y, z] of [[-0.155, 0.02, 0.135], [0.0, 0.02, 0.17]]) { const e = new THREE.Mesh(new THREE.SphereGeometry(0.017, 6, 5), em); e.position.set(x, y, z); this.b.head.add(e); this.eyes.push(e); }
  }
  update(s: ActorState, dt: number, ground: ((x: number, z: number) => number) | null): void {
    const { b } = this; this.t += dt; this.speed += (s.speed - this.speed) * Math.min(1, dt * 7);
    const v = this.speed, gal = smoothstep(4.5, 6.5, v), go = smoothstep(0.05, 0.8, v), stride = 1.15 + gal * 1.6;
    this.phase += (v / stride) * dt * Math.PI * 2;
    const still = s.act === 'stare' ? 1 : 0; this.crouch += ((still * 0.6 + (s.act === 'reel' ? 0.5 : 0) + (s.act === 'walk' ? 0.35 : 0)) - this.crouch) * Math.min(1, dt * 4);
    const k = s.act === 'bite' ? Math.sin(clamp(s.actT / 0.8) * Math.PI) : 0; this.bite += (k - this.bite) * Math.min(1, dt * 18);
    this.root.position.set(s.x, s.y, s.z); this.root.rotation.y = s.yaw;
    if (ground) { const f = 0.5, a = ground(s.x + Math.sin(s.yaw) * f, s.z + Math.cos(s.yaw) * f), c = ground(s.x - Math.sin(s.yaw) * f, s.z - Math.cos(s.yaw) * f); this.root.rotation.x = -Math.atan2(a - c, f * 2) * 0.8; this.root.rotation.order = 'YXZ'; }
    const ph = this.phase, breathe = Math.sin(this.t * 1.7) * 0.012, C = this.crouch;
    // A trot pairs diagonals. A gallop pairs fronts, then hinds.
    const leg = (up: THREE.Bone, lo: THREE.Bone, foot: THREE.Bone | null, off: number, hind: boolean): void => {
      const a = ph + off, sw = Math.sin(a) * go * (0.42 + gal * 0.42), lift = Math.max(0, Math.cos(a)) * go * (0.55 + gal * 0.6);
      if (hind) { up.rotation.x = -sw - C * 0.32 + 0.05 - this.bite * 0.25; lo.rotation.x = lift * 0.75 + C * 0.62; foot!.rotation.x = -lift * 0.7 - C * 0.34 + sw * 0.25; } else { up.rotation.x = -sw * 0.95 - C * 0.38 - this.bite * 0.75; lo.rotation.x = lift * 1.15 + C * 0.62 + this.bite * 0.35; }
    };
    const D = (trot: number, g: number): number => trot * (1 - gal) + g * gal;
    leg(b.fu1, b.fl1, null, D(0, 0.3), false); leg(b['fu-1'], b['fl-1'], null, D(Math.PI, -0.25), false); leg(b.ht1, b.hs1, b.hf1, D(Math.PI, Math.PI + 0.25), true); leg(b['ht-1'], b['hs-1'], b['hf-1'], D(0, Math.PI - 0.2), true);
    const bob = Math.sin(ph * (gal > 0.5 ? 1 : 2)) * go;
    b.pelvis.position.y = 1.15 - C * 0.2 + bob * (0.018 + gal * 0.06) + breathe + this.bite * 0.12;
    b.pelvis.rotation.x = gal * Math.sin(ph) * 0.17 - this.bite * 0.22; b.spine.rotation.x = -gal * Math.sin(ph + 0.6) * 0.2; b.chest.rotation.x = -gal * Math.sin(ph + 1.1) * 0.16;
    b.spine.rotation.y = Math.sin(ph) * 0.05 * go; b.chest.rotation.y = -Math.sin(ph) * 0.05 * go;
    // The head stays level and low, and fixed on its prey.
    b.neck.rotation.x = 0.35 * C + 0.28 * go + gal * 0.25 - this.bite * 0.75 + breathe * 2; b.head.rotation.x = -0.22 * C - 0.16 * go + this.bite * 0.5; b.head.rotation.y = 0.42; b.neck.rotation.y = 0.12 + (still ? Math.sin(this.t * 0.6) * 0.04 : 0);
    b.tail1.rotation.x = -0.1 - gal * 0.7 + C * 0.15; b.tail1.rotation.y = Math.sin(this.t * 1.3) * 0.12; b.tail2.rotation.x = -gal * 0.4; b.tail2.rotation.y = Math.sin(this.t * 1.3 - 0.8) * 0.2;
    if (s.act === 'reel') { const q = Math.sin(this.t * 19) * 0.08; b.neck.rotation.z = q; b.spine.rotation.z = q * 0.5; } else { b.neck.rotation.z = 0; b.spine.rotation.z = 0; }
  }
  lamp(): boolean { return false; }
  dispose(): void { this.root.removeFromParent(); }
}
