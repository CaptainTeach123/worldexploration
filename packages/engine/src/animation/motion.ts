import * as THREE from 'three/webgpu';

interface RawClip { frames: number; tracks: Record<string, string>; hips: string }
export interface MotionFile { version: number; fps: number; clips: Record<string, RawClip> }
export interface Clip { name: string; frames: number; duration: number; rot: Float32Array; hips: Float32Array; /** Ground speed the feet imply, in body heights of the hip per second. */ stride: number; /** Time at which the right hand moves fastest, which is the moment of contact. */ contact: number }

const bytes = (s: string): ArrayBuffer => { const b = atob(s), a = new Uint8Array(b.length); for (let i = 0; i < b.length; i++) a[i] = b.charCodeAt(i); return a.buffer; };

/** One sampled humanoid pose: a quaternion for each joint and a hip offset in hip heights. */
export class Pose {
  readonly q: Float32Array; readonly hip = new Float32Array(3);
  constructor(readonly joints: number) { this.q = new Float32Array(joints * 4); for (let i = 0; i < joints; i++) this.q[i * 4 + 3] = 1; }
  copy(p: Pose): this { this.q.set(p.q); this.hip.set(p.hip); return this; }
  /** Normalised lerp towards `p`. `mask` scales the weight for each joint. */
  blend(p: Pose, w: number, mask?: Float32Array): this {
    const a = this.q, b = p.q;
    for (let j = 0; j < this.joints; j++) {
      const k = w * (mask ? mask[j] : 1), i = j * 4;
      if (k <= 0) continue;
      const s = a[i] * b[i] + a[i + 1] * b[i + 1] + a[i + 2] * b[i + 2] + a[i + 3] * b[i + 3] < 0 ? -k : k, r = 1 - k;
      const x = a[i] * r + b[i] * s, y = a[i + 1] * r + b[i + 1] * s, z = a[i + 2] * r + b[i + 2] * s, u = a[i + 3] * r + b[i + 3] * s, l = 1 / Math.hypot(x, y, z, u);
      a[i] = x * l; a[i + 1] = y * l; a[i + 2] = z * l; a[i + 3] = u * l;
    }
    const k = w * (mask ? mask[0] : 1);
    for (let i = 0; i < 3; i++) this.hip[i] += (p.hip[i] - this.hip[i]) * k;
    return this;
  }
}

/** Clip library shared by every rig that has the same joint names. */
export class MotionLibrary {
  readonly clips = new Map<string, Clip>();
  readonly joints: string[];
  constructor(file: MotionFile, skeleton: THREE.Object3D) {
    this.joints = Object.keys(Object.values(file.clips)[0].tracks);
    const J = this.joints.length;
    for (const [name, r] of Object.entries(file.clips)) {
      const rot = new Float32Array(r.frames * J * 4), hips = new Float32Array(bytes(r.hips)), n = r.frames;
      this.joints.forEach((j, k) => { const s = new Int16Array(bytes(r.tracks[j])); for (let f = 0; f < n; f++) for (let c = 0; c < 4; c++) rot[(f * J + k) * 4 + c] = s[f * 4 + c] / 32767; });
      // Remove travel, so that the simulation alone moves the character.
      const dx = hips[(n - 1) * 3] - hips[0], dz = hips[(n - 1) * 3 + 2] - hips[2], x0 = hips[0], z0 = hips[2];
      for (let f = 0; f < n; f++) { const k = f / (n - 1); hips[f * 3] -= x0 + dx * k; hips[f * 3 + 2] -= z0 + dz * k; }
      this.clips.set(name, { name, frames: n, duration: (n - 1) / file.fps, rot, hips, stride: 0, contact: 0 });
    }
    this.measure(skeleton, file.fps);
  }
  get(name: string): Clip { const c = this.clips.get(name); if (!c) throw new Error(`Unknown clip: ${name}`); return c; }

  /** Derive stride speed and contact time from the motion itself. */
  private measure(skeleton: THREE.Object3D, fps: number): void {
    const rig = new Rig(skeleton, this.joints), pose = new Pose(this.joints.length), L = rig.bone('LeftFoot'), R = rig.bone('RightFoot'), H = rig.bone('RightHand'), a = new THREE.Vector3();
    skeleton.updateWorldMatrix(true, true);
    for (const c of this.clips.values()) {
      const tr = (b: THREE.Object3D): number[][] => { const o: number[][] = []; for (let f = 0; f < c.frames; f++) { this.sample(c, f / fps, false, pose); rig.apply(pose); skeleton.updateWorldMatrix(true, true); b.getWorldPosition(a); o.push([a.x, a.y, a.z]); } return o; };
      const l = tr(L), r = tr(R), h = tr(H); let sum = 0, cnt = 0, best = 0;
      for (let f = 1; f < c.frames; f++) {
        const s = l[f][1] < r[f][1] ? l : r; sum += Math.hypot(s[f][0] - s[f - 1][0], s[f][2] - s[f - 1][2]) * fps; cnt++;
        const v = Math.hypot(h[f][0] - h[f - 1][0], h[f][1] - h[f - 1][1], h[f][2] - h[f - 1][2]); if (v > best) { best = v; c.contact = f / fps; }
      }
      c.stride = sum / cnt / rig.hipHeight;
    }
  }
  sample(c: Clip, t: number, loop: boolean, out: Pose): void {
    const n = c.frames, J = this.joints.length, x = loop ? (((t / c.duration) % 1) + 1) % 1 * (n - 1) : Math.max(0, Math.min(n - 1, (t / c.duration) * (n - 1))), f = Math.min(n - 2, Math.floor(x)), k = x - f, a = f * J * 4, b = a + J * 4, s = c.rot, q = out.q;
    for (let i = 0; i < J * 4; i += 4) {
      const d = s[a + i] * s[b + i] + s[a + i + 1] * s[b + i + 1] + s[a + i + 2] * s[b + i + 2] + s[a + i + 3] * s[b + i + 3] < 0 ? -k : k, r = 1 - k;
      const X = s[a + i] * r + s[b + i] * d, Y = s[a + i + 1] * r + s[b + i + 1] * d, Z = s[a + i + 2] * r + s[b + i + 2] * d, W = s[a + i + 3] * r + s[b + i + 3] * d, l = 1 / Math.hypot(X, Y, Z, W);
      q[i] = X * l; q[i + 1] = Y * l; q[i + 2] = Z * l; q[i + 3] = W * l;
    }
    for (let i = 0; i < 3; i++) out.hip[i] = c.hips[f * 3 + i] * (1 - k) + c.hips[f * 3 + 3 + i] * k;
  }
}

/** Binds poses to the bones of one character. */
export class Rig {
  private readonly bones: THREE.Object3D[];
  private readonly rest: THREE.Vector3;
  private readonly byName = new Map<string, THREE.Object3D>();
  /** Hip height in world units. */
  readonly hipHeight: number;
  constructor(readonly root: THREE.Object3D, joints: readonly string[]) {
    root.traverse((o) => { if (o.name && !this.byName.has(o.name)) this.byName.set(o.name, o); });
    this.bones = joints.map((j) => this.bone(j));
    this.rest = this.bones[joints.indexOf('Hips')].position.clone();
    root.updateWorldMatrix(true, true);
    const w = new THREE.Vector3(), r = new THREE.Vector3(); this.bone('Hips').getWorldPosition(w); root.getWorldPosition(r); this.hipHeight = w.y - r.y;
  }
  bone(n: string): THREE.Object3D { const b = this.byName.get(n); if (!b) throw new Error(`Missing joint: ${n}`); return b; }
  apply(p: Pose): void {
    for (let i = 0; i < this.bones.length; i++) this.bones[i].quaternion.set(p.q[i * 4], p.q[i * 4 + 1], p.q[i * 4 + 2], p.q[i * 4 + 3]);
    const h = this.rest.y; this.bone('Hips').position.set(p.hip[0] * h, p.hip[1] * h, p.hip[2] * h);
  }
}

const A = new THREE.Vector3(), B = new THREE.Vector3(), C = new THREE.Vector3(), T = new THREE.Vector3(), AB = new THREE.Vector3(), AC = new THREE.Vector3(), AT = new THREE.Vector3(), AX = new THREE.Vector3(), Q = new THREE.Quaternion(), P = new THREE.Quaternion();
const turn = (b: THREE.Object3D, axis: THREE.Vector3, ang: number): void => { b.parent!.getWorldQuaternion(P); AX.copy(axis).applyQuaternion(P.invert()).normalize(); b.quaternion.premultiply(Q.setFromAxisAngle(AX, ang)); b.updateWorldMatrix(false, true); };
/** Analytic two-bone IK: rotates upper and lower so that the end reaches `target`, keeping the bend plane. */
export function twoBoneIK(upper: THREE.Object3D, lower: THREE.Object3D, end: THREE.Object3D, target: THREE.Vector3): void {
  upper.getWorldPosition(A); lower.getWorldPosition(B); end.getWorldPosition(C); T.copy(target);
  const a = A.distanceTo(B), b = B.distanceTo(C), d = Math.min(A.distanceTo(T), (a + b) * 0.999), d0 = A.distanceTo(C);
  if (d < 1e-4 || d0 < 1e-4) return;
  const ang = (o: number, p: number, q: number): number => Math.acos(Math.max(-1, Math.min(1, (p * p + q * q - o * o) / (2 * p * q))));
  AB.copy(B).sub(A); AC.copy(C).sub(A);
  const axis = new THREE.Vector3().crossVectors(AC, AB);
  if (axis.lengthSq() < 1e-8) return;
  axis.normalize();
  turn(upper, axis, ang(b, a, d) - ang(b, a, d0)); turn(lower, axis, ang(d, a, b) - ang(d0, a, b));
  end.getWorldPosition(C); AC.copy(C).sub(A).normalize(); AT.copy(T).sub(A).normalize();
  const x = new THREE.Vector3().crossVectors(AC, AT), s = x.length();
  if (s > 1e-5) turn(upper, x.divideScalar(s), Math.asin(Math.min(1, s)));
}

/**
 * Skin an unrigged mesh to a hand-placed skeleton. Weights fall off with distance to each bone
 * segment, and segments may be limited to one side of the body so that legs stay independent.
 */
export interface BoneDef { name: string; parent: string | null; head: [number, number, number]; tail: [number, number, number]; side?: -1 | 1; radius?: number }
export function autoSkin(geo: THREE.BufferGeometry, defs: readonly BoneDef[], material: THREE.Material): { mesh: THREE.SkinnedMesh; bones: Record<string, THREE.Bone> } {
  const bones: Record<string, THREE.Bone> = {}, list: THREE.Bone[] = [], head = Object.fromEntries(defs.map((d) => [d.name, d.head]));
  for (const d of defs) { const b = new THREE.Bone(); b.name = d.name; const p = d.parent ? head[d.parent] : [0, 0, 0]; b.position.set(d.head[0] - p[0], d.head[1] - p[1], d.head[2] - p[2]); if (d.parent) bones[d.parent].add(b); bones[d.name] = b; list.push(b); }
  const pos = geo.getAttribute('position'), n = pos.count, si = new Uint16Array(n * 4), sw = new Float32Array(n * 4);
  for (let i = 0; i < n; i++) {
    const x = pos.getX(i), y = pos.getY(i), z = pos.getZ(i), w: [number, number][] = [];
    defs.forEach((d, k) => {
      if (d.side && x * d.side < -0.02) return;
      const [hx, hy, hz] = d.head, dx = d.tail[0] - hx, dy = d.tail[1] - hy, dz = d.tail[2] - hz, t = Math.max(0, Math.min(1, ((x - hx) * dx + (y - hy) * dy + (z - hz) * dz) / (dx * dx + dy * dy + dz * dz || 1))), dist = Math.hypot(x - hx - dx * t, y - hy - dy * t, z - hz - dz * t) / (d.radius ?? 1);
      w.push([k, 1 / (dist * dist * dist * dist + 1e-6)]);
    });
    w.sort((p, q) => q[1] - p[1]); const s = w.slice(0, 4).reduce((p, q) => p + q[1], 0);
    for (let k = 0; k < 4 && k < w.length; k++) { si[i * 4 + k] = w[k][0]; sw[i * 4 + k] = w[k][1] / s; }
  }
  geo.setAttribute('skinIndex', new THREE.BufferAttribute(si, 4)); geo.setAttribute('skinWeight', new THREE.BufferAttribute(sw, 4));
  const mesh = new THREE.SkinnedMesh(geo, material); mesh.add(bones[defs[0].name]); mesh.updateMatrixWorld(true); mesh.bind(new THREE.Skeleton(list));
  return { mesh, bones };
}
