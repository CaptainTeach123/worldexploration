import * as THREE from 'three/webgpu';
import { decodeClip, forward, type Gait, type MotionFile } from './clip';
export type { Gait, MotionFile } from './clip';

export interface Clip {
  name: string; frames: number; fps: number; duration: number; loop: boolean; rot: Float32Array; hips: Float32Array;
  /** How the feet meet the ground, for clips that hold one gait cycle. */
  gait: Gait | null;
  /** Time at which the right hand moves fastest, which is the moment of contact, and the wound-up moment before it. */
  contact: number; apex: number;
}

/** One sampled humanoid pose: a quaternion for each joint and a hip position in rest hip heights. */
export class Pose {
  readonly q: Float32Array; readonly hip = new Float32Array([0, 1, 0]);
  constructor(readonly joints: number) { this.q = new Float32Array(joints * 4); for (let i = 0; i < joints; i++) this.q[i * 4 + 3] = 1; }
  copy(p: Pose): this { this.q.set(p.q); this.hip.set(p.hip); return this; }
  /** Normalised lerp towards `p`. `mask` scales the weight for each joint. */
  blend(p: Pose, w: number, mask?: Float32Array): this {
    if (w <= 0) return this;
    const a = this.q, b = p.q;
    for (let j = 0; j < this.joints; j++) {
      const k = mask ? w * mask[j] : w, i = j * 4;
      if (k <= 0) continue;
      const s = a[i] * b[i] + a[i + 1] * b[i + 1] + a[i + 2] * b[i + 2] + a[i + 3] * b[i + 3] < 0 ? -k : k, r = 1 - k;
      const x = a[i] * r + b[i] * s, y = a[i + 1] * r + b[i + 1] * s, z = a[i + 2] * r + b[i + 2] * s, u = a[i + 3] * r + b[i + 3] * s, l = 1 / Math.sqrt(x * x + y * y + z * z + u * u);
      a[i] = x * l; a[i + 1] = y * l; a[i + 2] = z * l; a[i + 3] = u * l;
    }
    const k = mask ? w * mask[0] : w;
    for (let i = 0; i < 3; i++) this.hip[i] += (p.hip[i] - this.hip[i]) * k;
    return this;
  }
  /** Turn joint `j` within its own frame by small angles about x, y and z. */
  twist(j: number, x: number, y: number, z: number): void {
    const l = 1 / Math.sqrt(1 + (x * x + y * y + z * z) / 4), X = (x / 2) * l, Y = (y / 2) * l, Z = (z / 2) * l, W = l, q = this.q, i = j * 4, a = q[i], b = q[i + 1], c = q[i + 2], d = q[i + 3];
    q[i] = d * X + a * W + b * Z - c * Y; q[i + 1] = d * Y - a * Z + b * W + c * X; q[i + 2] = d * Z + a * Y - b * X + c * W; q[i + 3] = d * W - a * X - b * Y - c * Z;
  }
}

/**
 * Carries the difference between two motions and lets it fade, so that no change of clip can jump. The new
 * motion plays at once, and only the remaining gap is smoothed, which keeps strikes on time.
 */
export class Inertia {
  private readonly d: Pose; private t = 1; private len = 1;
  constructor(joints: number) { this.d = new Pose(joints); this.d.hip.fill(0); }
  /** `shown` is the last pose drawn and `next` is what the new motion wants. */
  start(shown: Pose, next: Pose, seconds: number): void {
    const a = shown.q, b = next.q, o = this.d.q;
    for (let i = 0; i < a.length; i += 4) {
      // o = shown * inverse(next), on the short side.
      const x = -b[i], y = -b[i + 1], z = -b[i + 2], w = b[i + 3], X = a[i], Y = a[i + 1], Z = a[i + 2], W = a[i + 3], s = W * w - X * x - Y * y - Z * z < 0 ? -1 : 1;
      o[i] = s * (W * x + X * w + Y * z - Z * y); o[i + 1] = s * (W * y - X * z + Y * w + Z * x); o[i + 2] = s * (W * z + X * y - Y * x + Z * w); o[i + 3] = s * (W * w - X * x - Y * y - Z * z);
    }
    for (let i = 0; i < 3; i++) this.d.hip[i] = shown.hip[i] - next.hip[i];
    this.t = 0; this.len = seconds;
  }
  get active(): boolean { return this.t < 1; }
  apply(p: Pose, dt: number): void {
    if (this.t >= 1) return;
    const u = this.t, k = 1 - u * u * u * (u * (u * 6 - 15) + 10), o = this.d.q, q = p.q; this.t = Math.min(1, this.t + dt / this.len);
    for (let i = 0; i < q.length; i += 4) {
      let X = o[i] * k, Y = o[i + 1] * k, Z = o[i + 2] * k, W = 1 + (o[i + 3] - 1) * k; const l = 1 / Math.sqrt(X * X + Y * Y + Z * Z + W * W), x = q[i], y = q[i + 1], z = q[i + 2], w = q[i + 3]; X *= l; Y *= l; Z *= l; W *= l;
      q[i] = W * x + X * w + Y * z - Z * y; q[i + 1] = W * y - X * z + Y * w + Z * x; q[i + 2] = W * z + X * y - Y * x + Z * w; q[i + 3] = W * w - X * x - Y * y - Z * z;
    }
    for (let i = 0; i < 3; i++) p.hip[i] += this.d.hip[i] * k;
  }
}

/** Clip library shared by every rig that has the same joint names. */
export class MotionLibrary {
  readonly clips = new Map<string, Clip>();
  readonly joints: string[];
  constructor(file: MotionFile) {
    this.joints = file.joints;
    for (const [name, r] of Object.entries(file.clips)) { const { rot, hips } = decodeClip(r, this.joints.length); this.clips.set(name, { name, frames: r.n, fps: r.fps, duration: (r.n - 1) / r.fps, loop: !!r.loop, rot, hips, gait: r.gait ?? null, contact: r.contact, apex: r.apex }); }
  }
  get(name: string): Clip { const c = this.clips.get(name); if (!c) throw new Error(`Unknown clip: ${name}`); return c; }
  /** Sample at `t` seconds. Clips that loop wrap around, and others hold their ends. */
  sample(c: Clip, t: number, out: Pose): void {
    const n = c.frames, x = c.loop ? ((((t / c.duration) % 1) + 1) % 1) * (n - 1) : Math.max(0, Math.min(n - 1, (t / c.duration) * (n - 1))), f = Math.min(n - 2, Math.floor(x)), k = x - f, r = 1 - k, J4 = this.joints.length * 4, a = f * J4, b = a + J4, s = c.rot, q = out.q;
    for (let i = 0; i < J4; i += 4) {
      const p = a + i, e = b + i, d = s[p] * s[e] + s[p + 1] * s[e + 1] + s[p + 2] * s[e + 2] + s[p + 3] * s[e + 3] < 0 ? -k : k;
      const X = s[p] * r + s[e] * d, Y = s[p + 1] * r + s[e + 1] * d, Z = s[p + 2] * r + s[e + 2] * d, W = s[p + 3] * r + s[e + 3] * d, l = 1 / Math.sqrt(X * X + Y * Y + Z * Z + W * W);
      q[i] = X * l; q[i + 1] = Y * l; q[i + 2] = Z * l; q[i + 3] = W * l;
    }
    for (let i = 0; i < 3; i++) out.hip[i] = c.hips[f * 3 + i] * r + c.hips[f * 3 + 3 + i] * k;
  }
}

/**
 * The skeleton of one character, solved in flat arrays. All positions are in metres in the frame of the
 * character: x to its left, y up and z ahead, with the origin on the ground. Nothing here allocates while
 * running, and the scene graph is not touched until `commit` writes the finished matrices.
 */
export class Rig {
  readonly n: number;
  readonly index: Record<string, number> = {};
  /** Local rotations, world positions and world rotations. */
  readonly q: Float32Array; readonly P: Float32Array; readonly R: Float32Array;
  /** Positions and rotations of the bind pose. */
  readonly restP: Float32Array; readonly restR: Float32Array;
  readonly bones: THREE.Object3D[];
  /** Hip height at rest, in metres. */
  readonly hipHeight: number;
  /** Metres for each unit of the skeleton. */
  readonly unit: number;
  private readonly defs: { parent: number; pos: Float32Array }[] = [];
  /** One past the last descendant. Joints are stored parents first, so every limb is one unbroken range. */
  private readonly end: Int32Array;

  constructor(root: THREE.Object3D, joints: readonly string[]) {
    const n = (this.n = joints.length), byName = new Map<string, THREE.Object3D>(); root.traverse((o) => { if (o.name && !byName.has(o.name)) byName.set(o.name, o); });
    this.bones = joints.map((j) => { const b = byName.get(j); if (!b) throw new Error(`Missing joint: ${j}`); return b; });
    root.updateWorldMatrix(true, true);
    const w = new THREE.Vector3(), q = new THREE.Quaternion(), inv = new THREE.Matrix4().copy(root.matrixWorld).invert(), m = new THREE.Matrix4();
    this.unit = this.bones[0].getWorldScale(w).x; this.q = new Float32Array(n * 4); this.P = new Float32Array(n * 3); this.R = new Float32Array(n * 4); this.restP = new Float32Array(n * 3); this.restR = new Float32Array(n * 4); this.end = new Int32Array(n);
    joints.forEach((name, i) => {
      const b = this.bones[i]; this.index[name] = i; m.multiplyMatrices(inv, b.matrixWorld).decompose(w, q, new THREE.Vector3()); w.toArray(this.restP, i * 3); q.toArray(this.restR, i * 4);
      this.defs.push({ parent: this.bones.indexOf(b.parent!), pos: new Float32Array(b.position.toArray().map((v) => v * this.unit)) });
      b.matrixAutoUpdate = false; b.matrixWorldAutoUpdate = false;
    });
    for (let i = n - 1; i >= 0; i--) { this.end[i] = Math.max(this.end[i], i + 1); const p = this.defs[i].parent; if (p >= 0) this.end[p] = Math.max(this.end[p], this.end[i]); }
    this.hipHeight = this.restP[1];
  }
  /** Take a pose and solve every joint. */
  load(p: Pose): void { const H = this.hipHeight; this.q.set(p.q); forward(this.defs, this.q, 0, p.hip[0] * H, p.hip[1] * H, p.hip[2] * H, this.P, this.R); }
  /** Move the whole body. */
  shift(x: number, y: number, z: number): void { const P = this.P; for (let i = 0; i < P.length; i += 3) { P[i] += x; P[i + 1] += y; P[i + 2] += z; } }
  private solve(from: number, to: number): void {
    const { q, P, R, defs } = this;
    for (let j = from; j < to; j++) {
      const d = defs[j], a = d.parent * 4, p = d.parent * 3, o = j * 4, i = j * 3, X = R[a], Y = R[a + 1], Z = R[a + 2], W = R[a + 3], vx = d.pos[0], vy = d.pos[1], vz = d.pos[2], x = q[o], y = q[o + 1], z = q[o + 2], w = q[o + 3];
      const tx = 2 * (Y * vz - Z * vy), ty = 2 * (Z * vx - X * vz), tz = 2 * (X * vy - Y * vx);
      P[i] = P[p] + vx + W * tx + Y * tz - Z * ty; P[i + 1] = P[p + 1] + vy + W * ty + Z * tx - X * tz; P[i + 2] = P[p + 2] + vz + W * tz + X * ty - Y * tx;
      R[o] = W * x + X * w + Y * z - Z * y; R[o + 1] = W * y - X * z + Y * w + Z * x; R[o + 2] = W * z + X * y - Y * x + Z * w; R[o + 3] = W * w - X * x - Y * y - Z * z;
    }
  }
  /** Give joint `j` a rotation in the frame of the character, and carry its limb along. */
  orient(j: number, x: number, y: number, z: number, w: number): void {
    const { R, q } = this, o = j * 4, l = 1 / Math.sqrt(x * x + y * y + z * z + w * w); x *= l; y *= l; z *= l; w *= l;
    R[o] = x; R[o + 1] = y; R[o + 2] = z; R[o + 3] = w;
    const p = this.defs[j].parent * 4;
    if (p < 0) { q[o] = x; q[o + 1] = y; q[o + 2] = z; q[o + 3] = w; } else { const X = -R[p], Y = -R[p + 1], Z = -R[p + 2], W = R[p + 3]; q[o] = W * x + X * w + Y * z - Z * y; q[o + 1] = W * y - X * z + Y * w + Z * x; q[o + 2] = W * z + X * y - Y * x + Z * w; q[o + 3] = W * w - X * x - Y * y - Z * z; }
    if (this.end[j] > j + 1) this.solve(j + 1, this.end[j]);
  }
  /** Turn joint `j` by a rotation given in the frame of the character. */
  turn(j: number, X: number, Y: number, Z: number, W: number): void { const { R } = this, o = j * 4, x = R[o], y = R[o + 1], z = R[o + 2], w = R[o + 3]; this.orient(j, W * x + X * w + Y * z - Z * y, W * y - X * z + Y * w + Z * x, W * z + X * y - Y * x + Z * w, W * w - X * x - Y * y - Z * z); }
  /** Turn joint `j` by the shortest arc that takes direction a to direction b. */
  private arc(j: number, ax: number, ay: number, az: number, bx: number, by: number, bz: number): void {
    const la = Math.sqrt(ax * ax + ay * ay + az * az), lb = Math.sqrt(bx * bx + by * by + bz * bz); if (la < 1e-6 || lb < 1e-6) return;
    const w = 1 + (ax * bx + ay * by + az * bz) / (la * lb), s = 1 / (la * lb); if (w < 1e-4) return;
    this.turn(j, (ay * bz - az * by) * s, (az * bx - ax * bz) * s, (ax * by - ay * bx) * s, w);
  }
  length(a: number, b: number): number { const { P } = this; return Math.hypot(P[a * 3] - P[b * 3], P[a * 3 + 1] - P[b * 3 + 1], P[a * 3 + 2] - P[b * 3 + 2]); }
  /**
   * Two-bone reach. The end goes to the target, the middle joint stays on the side it was on, and the hint
   * decides that side when the limb is straight. The end keeps its own rotation. Returns the distance left over.
   */
  reach(up: number, mid: number, end: number, tx: number, ty: number, tz: number, hx: number, hy: number, hz: number): number {
    const { P, R } = this, A = up * 3, B = mid * 3, C = end * 3, e = end * 4, ex = R[e], ey = R[e + 1], ez = R[e + 2], ew = R[e + 3];
    const a = this.length(up, mid), b = this.length(mid, end), ax = P[A], ay = P[A + 1], az = P[A + 2]; let dx = tx - ax, dy = ty - ay, dz = tz - az; const far = Math.sqrt(dx * dx + dy * dy + dz * dz); if (far < 1e-5) return 0;
    const d = Math.max(Math.abs(a - b) * 1.02 + 0.01, Math.min((a + b) * 0.9985, far)); dx /= far; dy /= far; dz /= far;
    // The bend turns with the limb: take it from the motion, and carry it over by the arc from the old end to the new.
    const bx = P[B] - ax, by = P[B + 1] - ay, bz = P[B + 2] - az; let ux = P[C] - ax, uy = P[C + 1] - ay, uz = P[C + 2] - az; const ul = Math.sqrt(ux * ux + uy * uy + uz * uz) || 1; ux /= ul; uy /= ul; uz /= ul;
    const f = bx * ux + by * uy + bz * uz, ex0 = bx - ux * f, ey0 = by - uy * f, ez0 = bz - uz * f, co = ux * dx + uy * dy + uz * dz, qx = uy * dz - uz * dy, qy = uz * dx - ux * dz, qz = ux * dy - uy * dx, g = (qx * ex0 + qy * ey0 + qz * ez0) / Math.max(0.05, 1 + co), h = 0.12 * a;
    let px = ex0 * co + qy * ez0 - qz * ey0 + qx * g + hx * h, py = ey0 * co + qz * ex0 - qx * ez0 + qy * g + hy * h, pz = ez0 * co + qx * ey0 - qy * ex0 + qz * g + hz * h; const k = px * dx + py * dy + pz * dz; px -= dx * k; py -= dy * k; pz -= dz * k; const l = Math.sqrt(px * px + py * py + pz * pz) || 1;
    const c = Math.max(-1, Math.min(1, (a * a + d * d - b * b) / (2 * a * d))), s = Math.sqrt(1 - c * c) * a;
    this.arc(up, bx, by, bz, dx * c * a + (px / l) * s, dy * c * a + (py / l) * s, dz * c * a + (pz / l) * s);
    this.arc(mid, P[C] - P[B], P[C + 1] - P[B + 1], P[C + 2] - P[B + 2], ax + dx * d - P[B], ay + dy * d - P[B + 1], az + dz * d - P[B + 2]);
    this.orient(end, ex, ey, ez, ew);
    return Math.abs(far - d);
  }
  /** Direction (or point, when `at` is set) of a vector given in the frame of joint `j`. */
  dir(j: number, x: number, y: number, z: number, out: Float32Array, at = false): Float32Array {
    const { R, P } = this, o = j * 4, X = R[o], Y = R[o + 1], Z = R[o + 2], W = R[o + 3], tx = 2 * (Y * z - Z * y), ty = 2 * (Z * x - X * z), tz = 2 * (X * y - Y * x), i = j * 3;
    out[0] = x + W * tx + Y * tz - Z * ty + (at ? P[i] : 0); out[1] = y + W * ty + Z * tx - X * tz + (at ? P[i + 1] : 0); out[2] = z + W * tz + X * ty - Y * tx + (at ? P[i + 2] : 0);
    return out;
  }
  /** Express a point of the bind pose in the frame of joint `j`, in metres. */
  restLocal(j: number, x: number, y: number, z: number): [number, number, number] {
    const { restR: R, restP: P } = this, o = j * 4, i = j * 3, X = -R[o], Y = -R[o + 1], Z = -R[o + 2], W = R[o + 3]; x -= P[i]; y -= P[i + 1]; z -= P[i + 2]; const tx = 2 * (Y * z - Z * y), ty = 2 * (Z * x - X * z), tz = 2 * (X * y - Y * x);
    return [x + W * tx + Y * tz - Z * ty, y + W * ty + Z * tx - X * tz, z + W * tz + X * ty - Y * tx];
  }
  /** Write the finished pose for the renderer, with the character at a place in the world. */
  commit(px: number, py: number, pz: number, X: number, Y: number, Z: number, W: number): void {
    const { P, R, bones, unit: s } = this;
    for (let j = 0; j < this.n; j++) {
      const o = j * 4, i = j * 3, a = R[o], b = R[o + 1], c = R[o + 2], d = R[o + 3], x = W * a + X * d + Y * c - Z * b, y = W * b - X * c + Y * d + Z * a, z = W * c + X * b - Y * a + Z * d, w = W * d - X * a - Y * b - Z * c;
      const vx = P[i], vy = P[i + 1], vz = P[i + 2], tx = 2 * (Y * vz - Z * vy), ty = 2 * (Z * vx - X * vz), tz = 2 * (X * vy - Y * vx), e = bones[j].matrixWorld.elements;
      e[0] = (1 - 2 * (y * y + z * z)) * s; e[1] = 2 * (x * y + z * w) * s; e[2] = 2 * (x * z - y * w) * s; e[3] = 0; e[4] = 2 * (x * y - z * w) * s; e[5] = (1 - 2 * (x * x + z * z)) * s; e[6] = 2 * (y * z + x * w) * s; e[7] = 0; e[8] = 2 * (x * z + y * w) * s; e[9] = 2 * (y * z - x * w) * s; e[10] = (1 - 2 * (x * x + y * y)) * s; e[11] = 0;
      e[12] = px + vx + W * tx + Y * tz - Z * ty; e[13] = py + vy + W * ty + Z * tx - X * tz; e[14] = pz + vz + W * tz + X * ty - Y * tx; e[15] = 1;
    }
  }
}

/**
 * Skin an unrigged mesh to a hand-placed skeleton. Weights fall off with distance to each bone
 * segment, and segments may be limited to one side of the body so that legs stay independent.
 */
export interface BoneDef { name: string; parent: string | null; head: [number, number, number]; tail: [number, number, number]; side?: -1 | 1; radius?: number; /** Marks a place, such as a paw, and moves no skin. */ bare?: boolean }
export function autoSkin(geo: THREE.BufferGeometry, defs: readonly BoneDef[], material: THREE.Material): { mesh: THREE.SkinnedMesh; bones: Record<string, THREE.Bone> } {
  const bones: Record<string, THREE.Bone> = {}, list: THREE.Bone[] = [], head = Object.fromEntries(defs.map((d) => [d.name, d.head]));
  for (const d of defs) { const b = new THREE.Bone(); b.name = d.name; const p = d.parent ? head[d.parent] : [0, 0, 0]; b.position.set(d.head[0] - p[0], d.head[1] - p[1], d.head[2] - p[2]); if (d.parent) bones[d.parent].add(b); bones[d.name] = b; list.push(b); }
  const pos = geo.getAttribute('position'), n = pos.count, si = new Uint16Array(n * 4), sw = new Float32Array(n * 4);
  for (let i = 0; i < n; i++) {
    const x = pos.getX(i), y = pos.getY(i), z = pos.getZ(i), w: [number, number][] = [];
    defs.forEach((d, k) => {
      if (d.bare) return;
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
