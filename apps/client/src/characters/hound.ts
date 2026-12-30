import * as THREE from 'three/webgpu';
import { autoSkin, Pose, Rig, type BoneDef } from '@nocturne/engine/animation/motion';
import { clamp, damp, lerp, smoothstep, TAU, wrapAngle } from '@tln/shared/math';
import type { Actor, ActorState } from './cast';

/** Joint positions in the aligned model, where the hound faces +Z and stands on y = 0. */
const BONES: BoneDef[] = [
  { name: 'pelvis', parent: null, head: [0, 1.15, -0.55], tail: [0, 1.15, -0.25] }, { name: 'spine', parent: 'pelvis', head: [0, 1.2, -0.25], tail: [0, 1.2, 0.08], radius: 1.1 }, { name: 'chest', parent: 'spine', head: [0, 1.2, 0.08], tail: [0.04, 1.18, 0.4], radius: 1.25 },
  { name: 'neck', parent: 'chest', head: [0.03, 1.32, 0.38], tail: [0, 1.5, 0.48] }, { name: 'head', parent: 'neck', head: [0, 1.53, 0.5], tail: [-0.16, 1.4, 0.76], radius: 1.3 },
  { name: 'tail1', parent: 'pelvis', head: [0, 1.1, -0.76], tail: [-0.04, 0.72, -0.88] }, { name: 'tail2', parent: 'tail1', head: [-0.04, 0.72, -0.88], tail: [-0.1, 0.3, -1.05] },
  ...([[1, 0.14, 0.36, 0.17, 0.38, 0.17, 0.44], [-1, -0.07, 0.28, -0.11, 0.24, -0.17, 0.28]] as const).flatMap(([s, x0, z0, x1, z1, x2, z2]): BoneDef[] => [{ name: `fu${s}`, parent: 'chest', head: [x0, 0.98, z0], tail: [x1, 0.6, z1], side: s }, { name: `fl${s}`, parent: `fu${s}`, head: [x1, 0.6, z1], tail: [x2, 0.03, z2], side: s }]),
  ...([[1, 0.14, -0.5, 0.2, -0.46, 0.22, -0.62, 0.24, -0.46], [-1, -0.11, -0.6, -0.17, -0.57, -0.2, -0.8, -0.28, -0.7]] as const).flatMap(([s, x0, z0, x1, z1, x2, z2, x3, z3]): BoneDef[] => [{ name: `ht${s}`, parent: 'pelvis', head: [x0, 1.02, z0], tail: [x1, 0.72, z1], side: s }, { name: `hs${s}`, parent: `ht${s}`, head: [x1, 0.72, z1], tail: [x2, 0.42, z2], side: s }, { name: `hf${s}`, parent: `hs${s}`, head: [x2, 0.42, z2], tail: [x3, 0.03, z3], side: s }]),
];
// Paws, as places for the legs to reach.
for (const s of [1, -1] as const) { const f = BONES.find((b) => b.name === `fl${s}`)!, h = BONES.find((b) => b.name === `hf${s}`)!; BONES.push({ name: `fp${s}`, parent: f.name, head: f.tail, tail: f.tail, bare: true }, { name: `hp${s}`, parent: h.name, head: h.tail, tail: h.tail, bare: true }); }
/** Parents first, with every limb in one unbroken run. */
const JOINTS = ['pelvis', 'spine', 'chest', 'neck', 'head', 'fu1', 'fl1', 'fp1', 'fu-1', 'fl-1', 'fp-1', 'tail1', 'tail2', 'ht1', 'hs1', 'hf1', 'hp1', 'ht-1', 'hs-1', 'hf-1', 'hp-1'];
const SCALE = 0.84;
let shared: { geo: THREE.BufferGeometry; mat: THREE.Material } | null = null;

interface Leg { fore: boolean; side: 1 | -1; up: number; mid: number; foot: number; paw: number; /** Where the paw belongs under a standing body. */ hx: number; hz: number; x: number; y: number; z: number; /** Place it left the ground. */ lx: number; lz: number; down: boolean; step: number; sx: number; sz: number; /** From the paw to the hock at rest. The sculpt is not symmetrical, so each leg has its own. */ shin: [number, number, number] }
/** Moment in the stride at which each paw lands, in the order fore left, fore right, hind left, hind right. A walk has four beats, a trot pairs diagonals, and a gallop throws the hind legs under together. */
const WALK = [0.25, 0.75, 0, 0.5], TROT = [0, 0.5, 0.5, 0], GALLOP = [0.52, 0.66, 0, 0.12];
const K = new THREE.Quaternion(), UP = new THREE.Vector3(0, 1, 0);

/**
 * Procedurally animated quadruped. Paws are planted in the world and the legs reach for them, so nothing
 * slides at any speed or on any slope, and the spine bends and straightens with each bound.
 */
export class Hound implements Actor {
  readonly root = new THREE.Group();
  readonly rig: Rig; readonly legs: Leg[]; private readonly pose = new Pose(JOINTS.length); private readonly mesh: THREE.SkinnedMesh;
  private readonly eyes: THREE.Mesh[] = [];
  private phase = Math.random(); private t = Math.random() * 9; private speed = 0; private crouch = 0; private bite = 0; private reel = 0; private slope = 0; private lean = 0; private drop = 0; private born = false; private x = 0; private z = 0; private yaw = 0; private skip = 0; private wait = 0;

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
    const { mesh, bones } = autoSkin(shared.geo, BONES, shared.mat); this.mesh = mesh;
    mesh.castShadow = true; mesh.receiveShadow = true; mesh.boundingSphere = new THREE.Sphere(new THREE.Vector3(0, 0.85, 0), 1.6); mesh.scale.setScalar(SCALE); this.root.add(mesh);
    // Eyes hold their own light, and are often all that can be seen.
    const em = new THREE.MeshBasicMaterial({ color: new THREE.Color(5.5, 3.4, 1.2), fog: false });
    for (const [x, y, z] of [[-0.155, 0.02, 0.135], [0.0, 0.02, 0.17]]) { const e = new THREE.Mesh(new THREE.SphereGeometry(0.017, 6, 5), em); e.position.set(x, y, z); bones.head.add(e); this.eyes.push(e); }
    this.rig = new Rig(this.root, JOINTS); const j = this.rig.index, R = this.rig.restP;
    this.legs = ([['f', 1], ['f', -1], ['h', 1], ['h', -1]] as const).map(([k, side]) => { const fore = k === 'f', paw = j[`${k}p${side}`], up = j[fore ? `fu${side}` : `ht${side}`], f = (fore ? paw : j[`hf${side}`]) * 3, b = paw * 3; return { fore, side, up, mid: j[fore ? `fl${side}` : `hs${side}`], foot: fore ? paw : j[`hf${side}`], paw, hx: side * (fore ? 0.12 : 0.15), hz: fore ? 0.3 : -0.5, x: 0, y: 0, z: 0, lx: 0, lz: 0, down: true, step: 1, sx: 0, sz: 0, shin: [R[f] - R[b], R[f + 1] - R[b + 1], R[f + 2] - R[b + 2]] }; });
  }
  update(s: ActorState, dt: number, ground: ((x: number, z: number) => number) | null): void {
    if (dt <= 0) return; this.wait += dt;
    if (++this.skip >= ((s.lod ?? 0) > 1 ? 2 : 1)) { this.skip = 0; this.animate(s, this.wait, ground); this.wait = 0; }
    K.setFromAxisAngle(UP, s.yaw); this.root.position.set(s.x, s.y, s.z); this.root.quaternion.copy(K); this.rig.commit(s.x, s.y, s.z, K.x, K.y, K.z, K.w);
  }
  private animate(s: ActorState, dt: number, ground: ((x: number, z: number) => number) | null): void {
    const { pose, rig } = this, j = rig.index, sn = Math.sin(s.yaw), cs = Math.cos(s.yaw), S = SCALE; this.t += dt; this.speed = damp(this.speed, s.speed, 9, dt);
    const vx = s.vx ?? sn * s.speed, vz = s.vz ?? cs * s.speed; let wx = s.x - this.x, wz = s.z - this.z, dyaw = wrapAngle(s.yaw - this.yaw);
    const cut = !this.born || wx * wx + wz * wz > 9; if (cut) { this.born = true; wx = wz = dyaw = 0; this.speed = s.speed; } else if (s.speed > 0.05 && wx * wx + wz * wz < 1e-9) { wx = vx * dt; wz = vz * dt; }
    this.x = s.x; this.z = s.z; this.yaw = s.yaw;
    const mx = wx * cs - wz * sn, mz = wx * sn + wz * cs, v = this.speed, gal = smoothstep(4.4, 6.2, v), trot = smoothstep(1.3, 2.2, v), go = smoothstep(0.1, 0.7, v), moving = v > 0.14;
    const L = Math.min(2.7, 0.72 + 0.32 * v), duty = lerp(lerp(0.66, 0.5, trot), 0.265, gal), half = (duty * L) / 2; this.phase = (this.phase + Math.min(0.4, Math.hypot(mx, mz) / L)) % 1; const ph = this.phase * TAU;
    // Travel in the frame of the hound, for legs that reach sideways in a turn.
    const vl = vx * cs - vz * sn, vf = vx * sn + vz * cs, vn = Math.hypot(vl, vf) || 1, tx = moving ? vl / vn : 0, tz = moving ? vf / vn : 1;
    const still = s.act === 'stare' ? 1 : 0; this.crouch = damp(this.crouch, still * 0.6 + (s.act === 'reel' ? 0.5 : 0) + (s.act === 'walk' ? 0.35 : 0), 4, dt);
    // Gather, throw the body forward, and recover.
    const bt = s.act === 'bite' ? s.actT : 9, coil = bt < 0.3 ? Math.sin((bt / 0.3) * Math.PI * 0.5) : bt < 0.36 ? 1 - (bt - 0.3) / 0.06 : 0; this.bite = damp(this.bite, bt > 0.3 && bt < 0.62 ? 1 : 0, bt < 0.62 ? 26 : 7, dt); this.reel = damp(this.reel, s.act === 'reel' ? 1 : 0, 10, dt);
    const C = Math.min(1.25, this.crouch + coil * 0.8), B = this.bite;
    const at = (x: number, z: number): number => (ground ? clamp(ground(s.x + x * cs + z * sn, s.z - x * sn + z * cs) - s.y, -0.7, 0.7) : 0), gF = at(0, 0.4), gB = at(0, -0.4); this.slope = damp(this.slope, Math.atan2(gB - gF, 0.8) * 0.85, 10, dt); this.lean = damp(this.lean, clamp((-dyaw / dt) * v * 0.014, -0.22, 0.22), 6, dt);

    // Body.
    const beat = Math.sin(ph * 2 + 0.6), bound = Math.sin(ph + 0.9), breathe = Math.sin(this.t * 1.7) * 0.012; pose.q.fill(0); for (let i = 3; i < pose.q.length; i += 4) pose.q[i] = 1;
    const y = 1.15 - C * 0.2 + (1 - gal) * beat * 0.018 * go * (0.4 + trot * 0.8) + gal * bound * 0.075 + breathe + B * 0.1; pose.hip[0] = 0; pose.hip[1] = y / 1.15 + (gB * 0.9) / (1.15 * S); pose.hip[2] = (-0.55 - coil * 0.14 + B * 0.3) / 1.15;
    const sway = Math.sin(ph) * go * (1 - gal), flex = Math.sin(ph - 0.5);
    pose.twist(j.pelvis, this.slope + gal * flex * 0.26 - B * 0.3 + coil * 0.14, sway * 0.07, this.lean + sway * 0.03); pose.twist(j.spine, -gal * Math.sin(ph) * 0.3 + coil * 0.05, -sway * 0.07, 0); pose.twist(j.chest, -gal * Math.sin(ph + 0.5) * 0.2 - B * 0.05 + C * 0.06, -sway * 0.07, 0);
    // The head stays level and low, and fixed on its prey.
    const level = -(this.slope * 0.7 + gal * (flex * 0.26 - Math.sin(ph) * 0.3 - Math.sin(ph + 0.5) * 0.2)) * 0.8, shake = Math.sin(this.t * 21) * 0.11 * this.reel;
    pose.twist(j.neck, level * 0.6 + 0.35 * C + 0.24 * go + gal * 0.22 + B * 0.4 + breathe * 2, 0.12 + (still ? Math.sin(this.t * 0.6) * 0.04 : 0) + sway * 0.05, shake); pose.twist(j.head, level * 0.4 - 0.22 * C - 0.14 * go - B * 0.35 - coil * 0.15, 0.42, shake * 0.6); if (this.reel > 0.01) pose.twist(j.spine, 0, shake * 0.4, shake * 0.4);
    pose.twist(j.tail1, -0.1 + gal * (0.85 + bound * 0.15) + C * 0.15 + B * 0.95, Math.sin(this.t * 1.3) * 0.12 + sway * 0.12, 0); pose.twist(j.tail2, gal * 0.3 + B * 0.25, Math.sin(this.t * 1.3 - 0.8) * 0.2 + sway * 0.1, 0);
    rig.load(pose);

    // Paws.
    const cd = Math.cos(dyaw), sd = Math.sin(dyaw); let need = 0, busy = false; for (const l of this.legs) if (l.step < 1) busy = true;
    this.legs.forEach((l, i) => {
      const off = lerp(lerp(WALK[i], TROT[i], trot), GALLOP[i], gal), u = (((this.phase - off) % 1) + 1) % 1;
      if (cut) { l.x = l.hx; l.z = l.hz; l.down = true; l.step = 1; }
      if (l.down) { const px = l.x - mx, pz = l.z - mz; l.x = px * cd - pz * sd; l.z = px * sd + pz * cd; }
      const ex = l.x - l.hx, ez = l.z - l.hz; let lift = 0;
      if (moving && B < 0.3) {
        if (l.step < 1) { l.step = 1; l.down = false; l.lx = l.x; l.lz = l.z; }
        if (u < duty) { if (!l.down) { l.down = true; } if (Math.hypot(ex, ez) > half + 0.28) { l.down = false; l.lx = l.x; l.lz = l.z; } } else {
          if (l.down) { l.down = false; l.lx = l.x; l.lz = l.z; }
          const k = (u - duty) / (1 - duty), e = k * k * (3 - 2 * k), nx = l.hx * (1 - gal * 0.25) + tx * half, nz = l.hz + tz * half * (1 + 0.1 * gal); l.x = l.lx + (nx - l.lx) * e; l.z = l.lz + (nz - l.lz) * e; lift = Math.sin(Math.PI * Math.min(1, k * 1.06)) * (0.09 + 0.05 * trot + 0.13 * gal) * Math.min(1, 0.35 + v * 0.4);
        }
      } else {
        if (!l.down) { l.down = true; l.step = 0; l.sx = l.x; l.sz = l.z; }
        // Standing: one paw at a time finds its place again.
        if (l.step >= 1 && !busy && Math.hypot(ex, ez) > 0.13) { l.step = 0; l.sx = l.x; l.sz = l.z; busy = true; }
        if (l.step < 1) { l.step = Math.min(1, l.step + dt / 0.2); const k = l.step, e = k * k * (3 - 2 * k); l.x = l.sx + (l.hx - l.sx) * e; l.z = l.sz + (l.hz - l.sz) * e; lift = Math.sin(Math.PI * k) * 0.07; }
      }
      l.y = 0.026 + at(l.x, l.z) + lift;
      // Forelegs lift clear and tuck when it leaps to bite.
      if (l.fore && B > 0.02) l.y += B * 0.2;
      // Lower the body when a leg cannot reach.
      const h = l.up * 3, len = (l.fore ? rig.length(l.up, l.mid) + rig.length(l.mid, l.paw) : rig.length(l.up, l.mid) + rig.length(l.mid, l.foot) + rig.length(l.foot, l.paw) * 0.94) * 0.985, dx = l.x - rig.P[h], dz = l.z - rig.P[h + 2]; if (lift < 0.01) need = Math.max(need, rig.P[h + 1] - l.y - Math.sqrt(Math.max(0.04, len * len - dx * dx - dz * dz)));
    });
    this.drop = damp(this.drop, clamp(need, 0, 0.3), need > this.drop ? 90 : 12, dt); rig.shift(0, -this.drop, 0);
    for (const l of this.legs) {
      const P = rig.P, h = l.up * 3;
      if (l.fore) { rig.reach(l.up, l.mid, l.paw, l.x, l.y, l.z, 0, 0, -1); continue; }
      // The hock leans with the leg, and folds while the paw is in the air.
      const reach = clamp((l.z - P[h + 2] - 0.06) / 0.55, -1, 1), high = clamp((l.y - 0.03) / 0.22), a = 0.1 - reach * 0.5 + high * 0.75 + C * 0.3, r = l.shin, ry = r[1] * Math.cos(a) - r[2] * Math.sin(a), rz = r[1] * Math.sin(a) + r[2] * Math.cos(a);
      rig.orient(l.foot, Math.sin(a / 2), 0, 0, Math.cos(a / 2)); rig.reach(l.up, l.mid, l.foot, l.x + r[0], l.y + ry, l.z + rz, 0, 0, 1);
    }
    this.mesh.castShadow = (s.lod ?? 0) < 2;
  }
  wake(): void { this.born = false; }
  lamp(): boolean { return false; }
  dispose(): void { this.root.removeFromParent(); this.mesh.skeleton.dispose(); }
}
