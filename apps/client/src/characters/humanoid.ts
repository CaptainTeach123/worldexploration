import * as THREE from 'three/webgpu';
import { Inertia, Pose, Rig, type Clip, type MotionLibrary } from '@nocturne/engine/animation/motion';
import { clamp, damp, lerp, smoothstep, wrapAngle } from '@tln/shared/math';
import { attackFor, attackLength, type Attack } from '@tln/game/combat/weapons';
import type { Actor, ActorState } from './cast';
import { Feet, type FootFrame } from './feet';
import { GRIPS, LANTERN, STAFF, type Grip } from './gear';
import { HEAVE, rowAt, strike, strikeAt, STRIKES } from './strikes';

/** One gait: its clip, the speed at which it is fully in use for a body 1.8 m tall, and a scale for its stride. */
export interface GaitDef { clip: string; at: number; stride?: number }
export interface HumanoidStyle {
  height: number; tone: number; gaits: GaitDef[]; stand: string[];
  /** Half-width and half-depth of the body at the waist, and half-width at the knees for a skirt, as fractions of height. */
  girth: [number, number, number];
  /** Drifts above the ground, and never pretends to walk. */
  /** A skirt holds the feet lower and closer when they swing back. */ hem?: number; glide?: boolean; heavy?: boolean;
}

/** Acts that play part of a clip once. `from` and `to` are seconds of the clip, and `len` is how long that takes. */
interface Once { clip: string; from?: number; to?: number; len: number; hold?: boolean; /** Seconds of overlap with the motion before it. */ ease: number; /** The feet leave the ground. */ free?: boolean; /** Plays to its end when the simulation has already moved on. */ tail?: boolean }
const ONCE: Record<string, Once> = {
  roll: { clip: 'roll', from: 0.48, to: 1.53, len: 0.54, ease: 0.12, free: true, tail: true }, stagger: { clip: 'hit', from: 0.05, to: 1.1, len: 0.62, ease: 0.1, tail: true },
  down: { clip: 'fall', from: 0.1, len: 1.6, hold: true, ease: 0.18, free: true }, dead: { clip: 'fall', from: 0.1, len: 1.6, hold: true, ease: 0.18, free: true },
  slam: { clip: 'ready', len: 2.3, ease: 0.45 }, rend: { clip: 'lslash', from: 0, to: 1.05, len: 1.15, ease: 0.15 }, reveal: { clip: 'mummy', len: 4, ease: 0.5 }, bared: { clip: 'hit', from: 0, to: 0.5, len: 1.7, hold: true, ease: 0.12 }, bow: { clip: 'kneel', len: 2.6, hold: true, ease: 0.4 },
};
const V = new Float32Array(3), U = new Float32Array(3), Q = new THREE.Quaternion(), K = new THREE.Quaternion(), M = new THREE.Matrix4(), X = new THREE.Vector3(), Y = new THREE.Vector3(), Z = new THREE.Vector3(), W = new THREE.Vector3();
const GRIP = new THREE.Quaternion().setFromAxisAngle(new THREE.Vector3(1, 0, 0), Math.PI / 2), UP = new THREE.Vector3(0, 1, 0), PALM = [0, 0.085, 0.03] as const;
const now = (): { t: Pose; b: Pose } => ({ t: new Pose(22), b: new Pose(22) });
/** Scratch poses. Characters are posed one after another, so they can share them. */
const S = now();
export class Humanoid implements Actor {
  readonly root = new THREE.Group();
  readonly rig: Rig;
  readonly feet: Feet;
  private readonly pose: Pose; private readonly shown: Pose; private readonly inertia: Inertia;
  private readonly upper: Float32Array; private readonly j: Record<string, number>;
  private readonly held = new Map<string, THREE.Object3D>();
  private readonly meshes: THREE.Mesh[] = [];
  private readonly scale: number;
  /** Differs from person to person, so that a crowd never moves in step. */
  private readonly seed: number;
  private x = 0; private z = 0; private yaw = 0; private born = false;
  private phase: number; private speed = 0; private walking = false; private clock: number;
  private act = 'move'; private once: Once | null = null; private onceT = 0; private play = ''; private still = '';
  private hot = 0; private out = 0; private weapon = ''; private arm = 0; private left = 0; private lampW = 0; private armed = 0; private slide = 0;
  private lean = 0; private pitch = 0; private vel = 0; private turnOff = 0; private twist = 0; private gazeY = 0; private gazeP = 0; private glance = 0; private glanceT = 0; private shock = 9; private shockSide = 1;
  private hop = -1; private pend = [0, 0, 0, 0]; private readonly hand0 = new Float32Array(3); private readonly handV = new Float32Array(3);
  private tiltX = 0; private tiltZ = 0; private going = 0; private legs = 0; private stretch = 1; private way = 0; private wait = 0; private skip = 0; private readonly pendMove = [0, 0, 0]; private lampOn = false; private pin = 0; private rear = false; private aside = false; private sure = 1; private ahead = 0.3; private tum = 0; private poise = 1; private readonly pushL = [0, 0, 0]; private readonly pushR = [0, 0, 0];
  private readonly frame: FootFrame = { dt: 0, dx: 0, dz: 0, dyaw: 0, moving: false, on: [true, true], amp: 1, turn: 0, step: 0.3, reach: 0.1, hem: 0, back: 0, free: false, ground: null };
  private land: ((x: number, z: number) => number) | null = null; private y = 0;
  /** Ground under a point of this body's own frame, above its origin. */
  private readonly under = (x: number, z: number): number => { const s = Math.sin(this.yaw), c = Math.cos(this.yaw); return this.land!(this.x + x * c + z * s, this.z - x * s + z * c) - this.y; };
  private readonly on: [boolean, boolean] = [true, true];

  constructor(readonly model: THREE.Object3D, readonly style: HumanoidStyle, private readonly lib: MotionLibrary, private readonly gear: (n: string) => THREE.Object3D, seed = Math.random()) {
    // Measure the skeleton, because bounds of compressed skinned geometry are not in metres.
    model.updateWorldMatrix(true, true); model.getObjectByName('head_end')!.getWorldPosition(X); this.scale = style.height / X.y; model.scale.multiplyScalar(this.scale);
    this.root.add(model); this.root.updateMatrixWorld(true);
    this.rig = new Rig(this.root, lib.joints); this.feet = new Feet(this.rig); this.j = this.rig.index;
    const n = lib.joints.length; this.pose = new Pose(n); this.shown = new Pose(n); this.inertia = new Inertia(n);
    this.upper = new Float32Array(n).map((_, i) => (/^(Hips|.*(Leg|Foot|ToeBase))$/.test(lib.joints[i]) ? 0 : 1));
    this.seed = seed; this.phase = seed; this.clock = seed * 40; this.glanceT = seed * 5;
    // A fixed sphere spares three from skinning every vertex on the CPU to find one.
    model.traverse((o) => { if (o instanceof THREE.Mesh) { this.meshes.push(o); o.frustumCulled = true; if (o instanceof THREE.SkinnedMesh) { M.copy(o.matrixWorld).invert(); const r = style.height * 0.75; o.boundingSphere = new THREE.Sphere(new THREE.Vector3(0, style.height * 0.5, 0), r).applyMatrix4(M); } } });
  }

  update(s: ActorState, dt: number, ground: ((x: number, z: number) => number) | null): void {
    if (dt <= 0) return;
    const lod = s.lod ?? 0; let dx = s.x - this.x, dz = s.z - this.z, dyaw = wrapAngle(s.yaw - this.yaw);
    const sn = Math.sin(s.yaw), cs = Math.cos(s.yaw), v0 = s.speed, vx = s.vx ?? sn * v0, vz = s.vz ?? cs * v0;
    // After a frame that took far too long the body is simply somewhere else, and feet must not stretch across the gap.
    if (!this.born || dx * dx + dz * dz > (0.4 + v0 * dt * 3) ** 2) { this.born = true; this.feet.reset(); dx = dz = dyaw = 0; this.speed = v0; } else if (v0 > 0.05 && dx * dx + dz * dz < 1e-9) { dx = vx * dt; dz = vz * dt; } // Walking on the spot, as in a picture.
    this.x = s.x; this.z = s.z; this.yaw = s.yaw;
    const m = this.pendMove; m[0] += dx * cs - dz * sn; m[1] += dx * sn + dz * cs; m[2] += dyaw; this.wait += dt;
    // Far away, the pose changes less often. The place never does.
    const every = lod === 0 ? 1 : lod === 1 ? 2 : 4;
    if (++this.skip >= every) { this.skip = 0; this.animate(s, this.wait, lod, ground, vx * cs - vz * sn, vx * sn + vz * cs); this.wait = 0; m[0] = m[1] = m[2] = 0; }
    this.settle(s, dt);
  }
  /** The body has turned away while it was out of sight, so nothing may be carried over. */
  wake(): void { this.born = false; this.play = ''; }

  private settle(s: ActorState, dt: number): void {
    const flat = this.act === 'down' || this.act === 'dead' ? 1 : 0; let tx = 0, tz = 0;
    if (flat && s.slope) { tx = s.slope[0]; tz = s.slope[1]; }
    this.tiltX = damp(this.tiltX, tx, 6, dt); this.tiltZ = damp(this.tiltZ, tz, 6, dt);
    Q.setFromAxisAngle(UP, s.yaw + this.turnOff); if (Math.abs(this.tiltX) + Math.abs(this.tiltZ) > 1e-3) Q.premultiply(K.set(this.tiltX / 2, 0, this.tiltZ / 2, 1).normalize());
    this.root.position.set(s.x, s.y, s.z); this.root.quaternion.copy(Q); this.rig.commit(s.x, s.y, s.z, Q.x, Q.y, Q.z, Q.w);
  }

  private animate(s: ActorState, dt: number, lod: number, ground: ((x: number, z: number) => number) | null, vl: number, vf: number): void {
    const { lib, style, pose, j, rig } = this, H = rig.hipHeight, tall = style.height, big = H / 0.98, { t: tmp, b: two } = S;
    this.clock += dt; const T = this.clock;
    const v1 = this.speed; this.speed = damp(this.speed, s.speed, 14, dt); const v = this.speed, atk = s.weapon ? attackFor(s.weapon, s.act) : null, guard = s.act === 'block';
    if (atk || guard || s.act === 'stagger') this.hot = 7; else this.hot = Math.max(this.hot - dt, s.alert ? 1.5 : 0);
    const armed = !!s.weapon && this.hot > 0, crouch = s.act === 'crouch' || !!s.crouch;

    // What plays once. An act that ends early may still finish its motion.
    if (s.act !== this.act) {
      const was = this.act; this.act = s.act; const travel = Math.atan2(vl, vf);
      // A dodge ahead or to the side is a roll. A dodge backwards is a spring away, still facing the danger.
      let name = s.act; if (name === 'dodge') { if (Math.abs(travel) > 2.2 || (was !== 'move' && s.speed < 0.5)) { name = 'spring'; this.hop = 0; } else { name = 'roll'; this.pin = travel; } }
      const o = ONCE[name]; if (o) { this.once = o; this.onceT = 0; } else if (this.once && !(this.once.tail && s.act === 'move')) this.once = null;
      if (s.act === 'stagger') this.shock = 0;
    }
    if (s.struck !== undefined && s.struck < this.shock) { this.shock = s.struck; this.shockSide = -this.shockSide; } else this.shock += dt;
    let o = this.once; if (o) { this.onceT = Math.max(this.onceT + dt, ONCE[s.act] ? s.actT : 0); if (!o.hold && this.onceT >= o.len) o = this.once = null; }
    if (this.hop >= 0) { this.hop += dt / 0.46; if (this.hop >= 1) this.hop = -1; }

    // Standing.
    const kind = guard || armed || this.hop >= 0 ? 'ready' : style.stand[Math.floor(T / (13 + this.seed * 9) + this.seed * 3) % style.stand.length], stand = s.talk ? (Math.floor(T / 9 + this.seed * 2) % 2 ? 'talk' : 'talk2') : kind;
    let key = stand, ease = 0.55;
    // Travelling. Every gait begins with the left foot landing, so one phase serves them all.
    const goes = v > (this.walking ? 0.16 : 0.24) && !style.glide && this.hop < 0 && !(s.speed < 1.1 && this.vel < -4), // Somebody who is stopping sets the feet down at once.
       frame = this.frame; let amp = 1, turn = 0, w = 0;
    this.on[0] = this.on[1] = true; if (v <= 0.02) this.aside = false;
    if (!style.glide && v > 0.02) {
      let a: GaitDef, b: GaitDef | null = null, k = 0; const G = style.gaits, vs = v / Math.sqrt(big);
      const dir = Math.atan2(vl, vf), aside = this.aside = !guard && !crouch && v < 2.4 && Math.abs(dir) > (this.aside ? 0.45 : 0.8), back = this.rear = (guard || aside) && Math.abs(dir) > (this.rear ? 1.55 : 1.9); // Somebody who is pushed out of the way steps aside, and does not walk ahead while sliding.
      if (guard || aside) { a = GUARD[back ? 1 : 0]; turn = wrapAngle(dir - (back ? Math.PI : 0)); if (v < 0.4) turn *= v / 0.4; } else if (crouch) { a = CROUCH; } else { let i = 0; while (i < G.length - 2 && vs > G[i + 1].at) i++; a = G[i]; b = G[i + 1] ?? null; k = b ? smoothstep(a.at + (b.at - a.at) * 0.25, a.at + (b.at - a.at) * 0.8, vs) : 0; }
      if (k > 0.999 && b) { a = b; b = null; k = 0; }
      const A = lib.get(a.clip), B = b && k > 0.001 ? lib.get(b.clip) : null, ga = A.gait!, gb = B?.gait, len = (g: GaitDef, c: Clip): number => c.gait!.speed * c.duration * H * (g.stride ?? 1);
      const cycle = B ? lerp(len(a, A), len(b!, B), k) : len(a, A), native = B ? lerp(ga.speed, gb!.speed, k) * H : ga.speed * H;
      // Slower than the clip, both the length and the rate of the stride fall. Far away only the rate does.
      const own = B ? lerp(a.stride ?? 1, b!.stride ?? 1, k) : a.stride ?? 1, r = clamp(v / native, 0.05, 4); amp = lod ? 1 : clamp(Math.sqrt(r / own), 0.45, style.heavy ? 1.55 : 1.22) * own; if (guard || aside) amp *= lerp(1, 0.62, Math.abs(Math.sin(turn)));
      const step = (cycle / own) * amp;
      if (goes && !this.walking && this.going < 0.12) { // Lift the foot that trails, with the other just short of the middle of its stand, where it already is.
        const f = this.feet.trailing(vl, vf); this.phase = f === 0 ? (ga.rOn + ga.rOff) / 2 - 0.09 : Math.max(0, ga.lOff / 2 - 0.09);
      }
      // By the ground covered, not by the clock, so that a slow or uneven frame cannot part the feet from the body.
      this.phase = (this.phase + Math.min(0.45, (Math.hypot(this.pendMove[0], this.pendMove[1]) / step) * (s.airborne ? 0.2 : 1))) % 1; const p = this.phase;
      lib.sample(A, p * A.duration, tmp); if (B) tmp.blend((lib.sample(B, p * B.duration, two), two), k); if (aside) { const c = lib.get(key); lib.sample(c, T * (0.85 + this.seed * 0.3), two); tmp.blend(two, 1, this.upper); }
      const lOff = B ? lerp(ga.lOff, gb!.lOff, k) : ga.lOff, rOn = B ? lerp(ga.rOn, gb!.rOn, k) : ga.rOn, rOff = B ? lerp(ga.rOff, gb!.rOff, k) : ga.rOff;
      this.on[0] = p < lOff; this.on[1] = (p >= rOn && p < rOff) || p + 1 < rOff; w = goes || this.vel > -4 && this.hop < 0 ? smoothstep(0.08, 0.75, v) : 0;
    }
    // A start or a stop takes a moment, even when the speed changes at once.
    w = this.going = clamp(w, this.going - dt * 6.5, this.going + dt * 6.5);
    this.walking = goes;
    if (w < 1) { const c = lib.get(crouch && !guard && !armed ? 'crouch' : key); lib.sample(c, crouch && !armed ? c.duration * 0.28 : T * (0.85 + this.seed * 0.3), pose); if (crouch) pose.hip[1] -= armed ? 0.1 : 0; if (w > 0) pose.blend(tmp, w); } else { pose.copy(tmp); key = this.still; }
    // The recordings of people at rest lean back from the hips. Bring the hips over the feet, and the chest and head over the hips.
    const rest = (this.poise = damp(this.poise, style.glide || o || crouch || key === 'ready' ? 0 : 1, 6, dt)) * (1 - w); if (rest > 0.01) { pose.hip[2] -= 0.035 * rest; pose.hip[1] += 0.022 * rest; pose.twist(j.Spine02, 0.11 * rest, 0, 0); pose.twist(j.Head, -0.05 * rest, 0, 0); }
    if (guard) { const c = lib.get('block'); lib.sample(c, clamp(s.actT / 0.28) * c.duration, two); pose.blend(two, 1, this.upper); }
    if (style.glide && !o) this.drift(pose, v, T);
    if (key !== this.still) { this.still = key; if (w < 0.6 && this.play) this.play = '~'; }

    // Strikes and other single motions. Moving legs keep moving beneath them.
    let play = 'loop'; const legs = this.legs = damp(this.legs, smoothstep(0.7, 1.9, v), 12, dt);
    if (atk && s.weapon) {
      const rows = STRIKES[s.weapon]?.[s.act as 'light1']; play = s.act + s.weapon; ease = s.act === 'light2' ? 0.13 : 0.11;
      if (rows) {
        const c = lib.get('ready'), move = legs > 0.01 && s.act !== 'heavy'; lib.sample(c, T, two); pose.blend(two, 1, move ? this.upper : undefined); if (move) this.blendLegs(pose, two, 1 - legs);
        // The hips turn first and carry the back round with them. Feet stay where they are.
        const { key: c2 } = strikeAt(rows, atk, s.actT), b = c2[6], y = c2[7]; pose.twist(j.Hips, 0, y * 0.35, 0); pose.twist(j.Spine02, b * 0.5, y * 0.4, 0); pose.twist(j.Spine, b * 0.5, y * 0.4, 0); pose.twist(j.Head, -b * 0.6, -y * 0.75, 0); pose.hip[1] += c2[8];
      }
    } else if (o) { const c = lib.get(o.clip), a = o.from ?? 0, k = clamp(this.onceT / o.len); play = o.clip; ease = o.ease; lib.sample(c, a + ((o.to ?? c.duration) - a) * k, two); if (legs > 0.01 && !o.free && !o.hold) { pose.blend(two, 1 - 0.35 * legs, this.upper); this.blendLegs(pose, two, 1 - legs); } else pose.copy(two); if (s.act === 'slam') { const c2 = strike(HEAVE, rowAt(s.actT, SLAM, 2.3)), b = 1 - smoothstep(1.6, 2.3, s.actT); pose.twist(j.Spine02, c2[6] * 0.8 * b, 0, 0); pose.twist(j.Spine, c2[6] * b, 0, 0); pose.twist(j.Head, -c2[6] * 0.8 * b, 0, 0); pose.hip[1] += c2[8] * b; } }
    if (guard) play = this.rear ? 'guardb' : 'guard'; else if (crouch && play === 'loop') play = 'crouch';
    if (play === 'loop' && this.aside) play = this.rear ? 'asideb' : 'aside'; else if (play === 'loop') { play += this.still; if (w >= 0.6) play = this.play.startsWith('loop') ? this.play : play; }

    // Small things that make a body: breath, weight, glances, effort and pain.
    const calm = 1 - w, busy = atk || o ? 0 : 1;
    if (!style.glide && busy) { pose.hip[0] += Math.sin(T * 0.42 + this.seed * 9) * 0.02 * calm; pose.hip[1] -= (1 - Math.cos(T * 0.84 + this.seed * 18)) * 0.003 * calm; }
    this.looks(s, dt, T, armed, busy, vl, vf);
    const hy = this.gazeY, hp = this.gazeP; if (Math.abs(hy) + Math.abs(hp) > 1e-3) { pose.twist(j.Spine, 0, hy * 0.16, 0); pose.twist(j.neck, hp * 0.4, hy * 0.36, 0); pose.twist(j.Head, hp * 0.6, hy * 0.48, 0); }
    if (this.shock < 0.5) { const k = Math.exp(-this.shock * 9) * Math.sin(Math.min(1, this.shock * 14) * Math.PI * 0.5), d = this.shockSide; pose.twist(j.Spine02, -0.26 * k, 0.2 * k * d, 0); pose.twist(j.Spine, -0.32 * k, 0.36 * k * d, 0.16 * k * d); pose.twist(j.Head, 0.4 * k, -0.2 * k * d, 0); }
    this.way += wrapAngle(turn - this.way) * (1 - Math.exp(-dt * 11)); turn = this.way;
    // Hips face part of the way along the direction of travel, and the chest stays on its aim.
    this.twist = damp(this.twist, turn * 0.45, 10, dt); const hipTurn = this.twist; if (Math.abs(hipTurn) > 1e-3) { pose.twist(j.Hips, 0, hipTurn, 0); pose.twist(j.Spine02, 0, -hipTurn * 0.4, 0); pose.twist(j.Spine01, 0, -hipTurn * 0.35, 0); pose.twist(j.Spine, 0, -hipTurn * 0.25, 0); }
    // Lean into turns, speed and slowing down.
    const accel = clamp((v - v1) / dt, -14, 14), dy = this.pendMove[2]; this.vel = damp(this.vel, accel, 8, dt);
    this.pitch = damp(this.pitch, o || atk ? 0 : clamp(this.vel * 0.016, -0.13, 0.12), 9, dt); this.lean = damp(this.lean, o ? 0 : clamp((-dy / dt) * v * 0.011, -0.15, 0.15), 6, dt);
    pose.twist(j.Spine02, this.pitch, 0, this.lean * 0.35); pose.twist(j.Spine01, this.pitch * 0.5, 0, this.lean * 0.3);
    if (this.hop >= 0) { const k = Math.sin(this.hop * Math.PI); pose.hip[1] += 0.09 * k - 0.05; pose.twist(j.Spine02, -0.16 * k, 0, 0); }

    if (play !== this.play) { if (this.play) this.inertia.start(this.shown, pose, play.startsWith('loop') && (this.play.startsWith('light') || this.play.startsWith('heavy')) ? 0.32 : play.startsWith('loop') && !this.play.startsWith('loop') ? 0.3 : ease); this.play = play; }
    this.inertia.apply(pose, dt); this.shown.copy(pose);

    // A roll goes where the body goes, whatever way it faced.
    const rolling = o === ONCE.roll; this.turnOff = rolling && s.act === 'dodge' ? damp(this.turnOff, this.pin, 30, dt) : damp(this.turnOff, 0, 11, dt);
    rig.load(pose);
    if (Math.abs(this.lean) > 1e-3 && !o) rig.turn(j.Hips, 0, 0, Math.sin(this.lean * 0.3), Math.cos(this.lean * 0.3));
    const roll = !!o?.free, free = roll || this.hop >= 0 || !!s.airborne; this.sure = lod ? 0 : clamp(this.sure + (roll ? -dt / 0.1 : dt / 0.16));
    if (lod === 0 && !style.glide && (this.sure > 0 || !roll)) {
      const f = frame, m = this.pendMove; if (this.sure === 0) this.feet.reset();
      f.dt = dt; f.dx = m[0]; f.dz = m[1]; f.dyaw = dy; f.moving = goes && !(atk && legs < 0.5); f.on = this.on; this.stretch = damp(this.stretch, 1 + (amp - 1) * w, 13, dt); f.amp = this.stretch; f.turn = turn - hipTurn; f.free = free; f.back = 0.035 * rest * H; f.hem = Math.max(style.hem ?? 0, guard || this.aside ? Math.abs(Math.sin(turn)) * 0.85 : 0); f.step = (atk ? 0.17 : guard || armed ? 0.24 : 0.32) * Math.sqrt(big); f.reach = atk ? 0.2 : guard || armed ? 0.13 : 0.1;
      this.land = ground; this.y = s.y; f.ground = ground && !free ? this.under : null;
      this.feet.sink = atk || (!goes && (guard || armed)) ? 0.42 : 0.2; this.feet.plan(f); this.feet.place(dt, this.sure);
    } else this.feet.reset();
    if (this.sure < 1) {
      // Nobody can see a foot slide from here, but anybody can see a body hang in the air. A body that rolls or falls lies on the ground with whatever is lowest.
      let low = Math.min(this.feet.sole(0), this.feet.sole(1)); if (style.glide) rig.shift(0, Math.max(0, 0.07 * tall / 2 - low) * 0.6, 0); else { if (roll && lod < 2) for (const [q, r] of LOWEST) low = Math.min(low, rig.P[j[q] * 3 + 1] - r * tall); if (low < 0 || (v < 2.2 && !free)) rig.shift(0, -low * (1 - this.sure), 0); }
    }
    if (lod < 2) this.arms(s, dt, lod, armed, atk, o, w, v, tall); else this.stowed(s, false);
    this.lampOn = s.lantern;
    const shadow = lod < 2; for (const o2 of this.meshes) o2.castShadow = shadow;
  }
  /** Swords and axes fall from above in a heavy blow, in both hands. */
  private over(s: ActorState): boolean { return s.act === 'heavy' && (s.weapon === 'sword' || s.weapon === 'axe'); }
  private blendLegs(p: Pose, q: Pose, k: number): void { if (k <= 0.001) return; const m = this.lowerMask ??= this.upper.map((v) => 1 - v); p.blend(q, k, m); }
  private lowerMask?: Float32Array;

  /** The Voice does not walk. It hangs a hand's breadth above the ground and slides, legs trailing, head fixed. */
  private drift(p: Pose, v: number, T: number): void {
    const { j } = this, k = smoothstep(0.1, 2.5, v), sway = Math.sin(T * 0.9);
    p.twist(j.LeftUpLeg, 0.05 + 0.3 * k, 0, 0); p.twist(j.RightUpLeg, 0.1 + 0.42 * k + sway * 0.03, 0, 0); p.twist(j.LeftLeg, 0.12 + 0.3 * k + sway * 0.04, 0, 0); p.twist(j.RightLeg, 0.2 + 0.5 * k, 0, 0); p.twist(j.LeftFoot, 0.7, 0, 0); p.twist(j.RightFoot, 0.75, 0, 0);
    p.twist(j.Spine02, 0.1 * k, 0, sway * 0.02); p.twist(j.Spine, 0.12 * k, sway * 0.03, 0); p.twist(j.Head, -0.2 * k, 0, 0.12 + Math.sin(T * 0.31) * 0.1);
    p.hip[1] += Math.sin(T * 1.1) * 0.012;
  }

  private looks(s: ActorState, dt: number, T: number, armed: boolean, busy: number, vl: number, vf: number): void {
    // Glances: somewhere new every few seconds, and mostly back to the front.
    if (T > this.glanceT) { const r = Math.random(); this.glanceT = T + 1.6 + Math.random() * (armed ? 2.5 : 5); this.glance = r < 0.45 ? 0 : (Math.random() - 0.5) * (armed ? 1.5 : 1.15); }
    let y = busy ? this.glance * (s.talk ? 0.25 : this.speed > 2.5 ? 0.35 : 1) : 0, p = 0;
    if (s.look) { y = clamp(wrapAngle(Math.atan2(s.look[0] - s.x, s.look[1] - s.z) - s.yaw), -1.15, 1.15); p = 0; } else if (s.act === 'block') y = 0; else if (s.gaze !== undefined && busy) { y = clamp(wrapAngle(s.gaze - s.yaw), -1, 1) * (Math.abs(wrapAngle(s.gaze - s.yaw)) > 2.3 ? 0 : 0.8) + this.glance * 0.35; p = clamp(s.gazeUp ?? 0, -0.5, 0.5) * 0.6; }
    if (this.speed > 1 && vf < 0 && Math.abs(vl) < 0.5) y *= 0.4;
    if (this.style.glide) y = 0;
    this.gazeY = damp(this.gazeY, y, busy ? 4.5 : 10, dt); this.gazeP = damp(this.gazeP, p, 5, dt);
  }

  // --- Hands and what they hold --------------------------------------------------------------

  private item(name: string): THREE.Object3D { let g = this.held.get(name); if (!g) { g = this.gear(name); this.held.set(name, g); this.root.add(g); } return g; }
  /** Bring a hand to a point given from its shoulder. Weight 0 leaves the motion as it is. */
  private arm2(side: 'Left' | 'Right', x: number, y: number, z: number, k: number): void {
    const { rig, j } = this, P = rig.P, h = j[`${side}Hand`], up = j[`${side}Arm`], fo = j[`${side}ForeArm`], i = h * 3, sg = side === 'Left' ? 1 : -1;
    rig.reach(up, fo, h, P[i] + (x - P[i]) * k, P[i + 1] + (y - P[i + 1]) * k, P[i + 2] + (z - P[i + 2]) * k, sg * 0.75, -0.55, -0.9);
  }
  /** Turn the right hand so that what it holds points along a direction. */
  private point(dx: number, dy: number, dz: number, k: number, stock: boolean): void {
    const { rig, j } = this, P = rig.P, R = rig.R, h = j.RightHand, e = j.RightForeArm, o = h * 4; if (k < 1e-3) return;
    Z.set(dx, dy, dz).normalize(); Y.set(P[h * 3] - P[e * 3], P[h * 3 + 1] - P[e * 3 + 1], P[h * 3 + 2] - P[e * 3 + 2]).normalize();
    if (stock) { Y.copy(Z); Z.set(0, 1, 0).addScaledVector(Y, -Y.y).normalize(); } else { const d = Y.dot(Z); if (Math.abs(d) > 0.9) Y.addScaledVector(UP, -0.4); Y.addScaledVector(Z, -Y.dot(Z)).normalize(); }
    X.crossVectors(Y, Z); Q.setFromRotationMatrix(M.makeBasis(X, Y, Z)); K.set(R[o], R[o + 1], R[o + 2], R[o + 3]).slerp(Q, k); rig.orient(h, K.x, K.y, K.z, K.w);
  }
  private readonly dir = new Float32Array([0, -0.4, 0.9]); private readonly handAt = new Float32Array(3);

  private arms(s: ActorState, dt: number, lod: number, armed: boolean, atk: Attack | null, o: Once | null, w: number, v: number, tall: number): void {
    const { rig, j } = this, P = rig.P, weapon = s.weapon, limp = s.act === 'down' || s.act === 'dead', cw = Math.cos(this.phase * Math.PI * 2), run = smoothstep(1.9, 3.4, v);
    if (s.act === 'slam') { const c = strike(HEAVE, rowAt(s.actT, SLAM, 2.3)), k = smoothstep(0, 0.4, s.actT) * (1 - smoothstep(1.85, 2.3, s.actT)); for (const side of SIDES) { const i = j[`${side}Arm`] * 3, sg = side === 'Left' ? -1 : 1; this.arm2(side, P[i] + c[0] * sg * tall, P[i + 1] + c[1] * tall, P[i + 2] + c[2] * tall, k); } }
    // It asks you to come closer, slowly, with one long hand.
    if (s.act === 'beckon') { const i = j.RightArm * 3, k = smoothstep(0.2, 1.6, s.actT), c = 0.5 + 0.5 * Math.sin(this.clock * 1.7); this.arm2('Right', P[i] + (0.05 + 0.03 * c) * tall, P[i + 1] + (-0.04 + 0.03 * c) * tall, P[i + 2] + (0.3 - 0.09 * c) * tall, k); }
    if (!weapon && !s.lantern && !this.weapon) { if (lod === 0 && !limp) this.clearBody(tall, !atk && !o); this.lampW = 0; return; }
    if (weapon) {
      if (this.weapon !== weapon) { if (this.weapon) this.item(this.weapon).visible = false; this.weapon = weapon; this.out = armed || !GRIPS[weapon].stow ? 1 : 0; this.arm = 0; }
      const g: Grip = GRIPS[weapon], stock = weapon === 'crossbow', wants = armed || !g.stow ? 1 : 0;
      this.out = clamp(this.out + (wants > this.out ? dt / (atk ? 0.07 : 0.42) : wants < this.out ? -dt / 0.55 : 0)); const inHand = this.out > 0.5, reachW = g.stow ? Math.sin(clamp(this.out) * Math.PI) : 0;
      this.arm = damp(this.arm, inHand && o !== ONCE.roll ? 1 : 0, o || atk ? 26 : 9, dt); this.armed = damp(this.armed, armed ? 1 : 0, 6, dt); this.slide = damp(this.slide, weapon === 'spear' && !armed && v < 0.3 ? 1 : 0, 6, dt);
      // Choose how it is carried, and move there without a jump.
      const guard = s.act === 'block', c = g.carry, r = g.ready, still = (1 - w) * this.armed, sr = j.RightArm * 3; let hx = lerp(c.hand[0], r.hand[0], still), hy = lerp(c.hand[1], r.hand[1], still), hz = lerp(c.hand[2] + c.swing * cw * w, r.hand[2], still), dx = lerp(c.dir[0], r.dir[0], still), dy = lerp(c.dir[1] + 0.12 * cw * w * run, r.dir[1], still), dz = lerp(c.dir[2], r.dir[2], still);
      if (run > 0 && !stock) { hy += 0.035 * run; hz -= 0.02 * run; hx -= 0.02 * run; }
      if (this.slide > 0.01) { const k = this.slide; hx = lerp(hx, STAFF.hand[0], k); hy = lerp(hy, STAFF.hand[1], k); hz = lerp(hz, STAFF.hand[2], k); dx = lerp(dx, STAFF.dir[0], k); dy = lerp(dy, STAFF.dir[1], k); dz = lerp(dz, STAFF.dir[2], k); }
      if (guard) { [hx, hy, hz] = g.guard.hand; [dx, dy, dz] = g.guard.dir; }
      let kick = 0, crank = 0;
      if (stock && atk) { const hit = atk.windup, t = s.actT, L = attackLength(atk), k = smoothstep(0, hit * 0.6, t) * (1 - smoothstep(hit + 0.22, hit + 0.5, t)); kick = t > hit ? Math.exp(-(t - hit) * 12) : 0; hx = lerp(hx, 0.005, k); hy = lerp(hy, 0, k); hz = lerp(hz, 0.225, k) - kick * 0.03; dx = lerp(dx, 0.05, k); dy = lerp(dy, 0.02, k) + kick * 0.22; dz = lerp(dz, 1, k); const u = clamp((t - hit - 0.5) / (L - hit - 0.55)); crank = u > 0 && u < 1 ? 0.5 - 0.5 * Math.cos(u * Math.PI * 4) : 0; }
      const over = this.over(s), rows = atk ? STRIKES[weapon]?.[s.act as 'light1'] : undefined, tumble = o === ONCE.roll && inHand;
      if (rows) { const { key: q, ease: e } = strikeAt(rows, atk!, s.actT); hx = lerp(q[0], hx, e); hy = lerp(q[1], hy, e); hz = lerp(q[2], hz, e); dx = lerp(q[3], dx, e); dy = lerp(q[4], dy, e); dz = lerp(q[5], dz, e); }
      // Through a roll the weapon lies along the axis of the roll, which stays level while the body goes round it.
      if (tumble) { dx = -1; dy = 0; dz = 0; }
      const kD = 1 - Math.exp(-dt * (rows ? 55 : tumble ? 24 : stock && atk ? 20 : guard ? 18 : 11)), D = this.dir, A = this.handAt; if (this.arm < 0.02) { D[0] = dx; D[1] = dy; D[2] = dz; A[0] = hx; A[1] = hy; A[2] = hz; } D[0] += (dx - D[0]) * kD; D[1] += (dy - D[1]) * kD; D[2] += (dz - D[2]) * kD; A[0] += (hx - A[0]) * kD; A[1] += (hy - A[1]) * kD; A[2] += (hz - A[2]) * kD;
      this.tum = damp(this.tum, tumble ? 1 : 0, 18, dt);
      if (this.arm > 0.01 && !limp) this.arm2('Right', P[sr] + A[0] * tall, P[sr + 1] + A[1] * tall, P[sr + 2] + A[2] * tall, this.arm);
      if (reachW > 0.02 && g.stow) { const q = g.stow.reach; this.arm2('Right', P[sr] + q[0] * tall, P[sr + 1] + q[1] * tall, P[sr + 2] + q[2] * tall, reachW * 0.9); }
      if (lod === 0 && !limp) this.clearBody(tall, !atk && !o);
      if (inHand && !limp) this.point(D[0], D[1], D[2], Math.max(this.arm, this.tum), stock);
      const it = this.item(weapon); it.visible = true;
      if (inHand) {
        const h = j.RightHand, R = rig.R, e = h * 4; it.quaternion.set(R[e], R[e + 1], R[e + 2], R[e + 3]); if (!stock) it.quaternion.multiply(GRIP); else it.quaternion.multiply(STOCK);
        rig.dir(h, PALM[0], PALM[1], PALM[2], V, true); it.position.set(V[0], V[1], V[2]);
        if (this.slide > 0.01) { W.set(0, 1, 0).applyQuaternion(it.quaternion); it.position.addScaledVector(W, (g.butt - V[1] / Math.max(0.5, W.y)) * this.slide); }
        // The other hand helps when it is free.
        const both = (stock || over || (weapon === 'spear' && (armed || !!atk) && (w < 0.5 || !!atk || guard)) || (weapon === 'axe' && guard)) && !s.lantern && !o ? 1 : 0; this.left = damp(this.left, both, 10, dt);
        if (this.left > 0.02 && !limp) { if (both) this.ahead = damp(this.ahead, g.fore !== undefined ? g.fore - crank * 0.2 : over ? -g.butt * 0.75 : weapon === 'axe' ? 0.32 : guard ? 0.2 : 0.42 - (rows ? clamp((A[2] - 0.05) / 0.2) * 0.3 : 0), this.left < 0.1 ? 1e3 : 30, dt); W.set(0, this.ahead, stock ? -0.05 : 0).applyQuaternion(it.quaternion).add(it.position); Y.set(0, 1, 0).applyQuaternion(it.quaternion); this.arm2('Left', W.x - Y.x * 0.06, W.y - 0.05, W.z - Y.z * 0.06 - 0.02, this.left) }
        // In guard the free hand comes down from the face to steady the chest.
        if (guard && !both && !s.lantern) { const l = j.LeftArm * 3; this.arm2('Left', P[l] - 0.05 * tall, P[l + 1] - 0.17 * tall, P[l + 2] + 0.15 * tall, smoothstep(0, 0.2, s.actT)); }
        this.clearGround(it, g);
      } else { this.stowed(s, true); this.left = 0; }
    } else if (lod === 0 && !limp) this.clearBody(tall, !atk && !o);
    // The lantern hangs from a bent arm, clear of the knee, and swings with its own weight.
    this.lampW = damp(this.lampW, s.lantern && !o?.free ? 1 : 0, 9, dt);
    if (this.lampW > 0.01) { const sl = j.LeftArm * 3, q = LANTERN.hand, raise = armed ? 0.02 : 0; this.arm2('Left', P[sl] + q[0] * tall, P[sl + 1] + (q[1] + raise) * tall + cw * 0.012 * w, P[sl + 2] + (q[2] - 0.014 * cw * w) * tall, this.lampW); }
    const has = this.held.has('lantern'); if (s.lantern || has) { const l = this.item('lantern'); l.visible = s.lantern; if (s.lantern) this.swing(l, dt); }
  }
  private stowed(s: ActorState, near: boolean): void {
    if (!s.weapon) return; const g = GRIPS[s.weapon], it = this.item(s.weapon); if (this.weapon !== s.weapon) { if (this.weapon) this.item(this.weapon).visible = false; this.weapon = s.weapon; }
    it.visible = true; if (!g.stow || (!near && this.out > 0.5)) { const h = this.j.RightHand, R = this.rig.R, e = h * 4; it.quaternion.set(R[e], R[e + 1], R[e + 2], R[e + 3]).multiply(GRIP); this.rig.dir(h, 0, 0.085, 0.03, V, true); it.position.set(V[0], V[1], V[2]); return; }
    const { rig } = this, k = this.j[g.stow.joint], H = this.style.height, R = rig.R, S0 = rig.restR, e = k * 4, p = this.rest(g.stow, k, H);
    rig.dir(k, p[0], p[1], p[2], V, true); it.position.set(V[0], V[1], V[2]);
    Y.set(...g.stow.dir).normalize(); Z.set(...g.stow.flat); Z.addScaledVector(Y, -Z.dot(Y)).normalize(); X.crossVectors(Y, Z); Q.setFromRotationMatrix(M.makeBasis(X, Y, Z));
    K.set(-S0[e], -S0[e + 1], -S0[e + 2], S0[e + 3]).multiply(Q); it.quaternion.set(R[e], R[e + 1], R[e + 2], R[e + 3]).multiply(K); this.clearGround(it, g);
  }
  /** Neither end of a weapon goes into the ground: it tips up about the hand, away from the body. */
  private clearGround(it: THREE.Object3D, g: Grip): void {
    const p = it.position; if (p.y < 0.05) p.y = 0.05; W.set(0, 1, 0).applyQuaternion(it.quaternion); const low = p.y - 0.03, tip = -W.y * g.tip > low, butt = W.y * g.butt > low; if (!tip && !butt) return;
    const L = tip ? g.tip : g.butt, y = (tip ? -1 : 1) * Math.min(1, low / L); Y.copy(W); let l = Math.hypot(W.x, W.z); if (l < 0.05) { W.x = p.x > 0 ? 0.05 : -0.05; l = Math.hypot(W.x, W.z); } const k = Math.sqrt(1 - y * y) / l; W.set(W.x * k, y, W.z * k); it.quaternion.premultiply(Q.setFromUnitVectors(Y, W));
  }
  private readonly places = new Map<object, [number, number, number]>();
  private rest(st: NonNullable<Grip['stow']>, k: number, H: number): [number, number, number] { let p = this.places.get(st); if (!p) { const d = this.style.girth; p = this.rig.restLocal(k, st.joint === 'Hips' ? (st.at[0] + d[0] - 0.105) * H : st.at[0] * H, st.at[1] * H, st.joint === 'Hips' ? st.at[2] * H : (st.at[2] - d[1] + 0.085) * H); this.places.set(st, p); } return p; }

  /** Keep the hands out of the body, the thighs and the head. Bodies are ovals here, wider at the hem of a skirt. */
  private clearBody(tall: number, calm: boolean): void {
    const { rig, j, style } = this, P = rig.P, hip = j.Hips * 3, nk = j.neck * 3, kneeY = (P[j.LeftLeg * 3 + 1] + P[j.RightLeg * 3 + 1]) / 2;
    for (const side of SIDES) {
      const h = j[`${side}Hand`], i = h * 3, sg = side === 'Left' ? 1 : -1; rig.dir(h, 0, 0.09 * (tall / 1.8), 0, V, true);
      // Take the lower of wrist and knuckles, because both have to be clear.
      let mx = 0, my = 0, mz = 0;
      for (let k = 0; k < 2; k++) {
        const x = (k ? V[0] : P[i]) + mx, y = (k ? V[1] : P[i + 1]) + my, z = (k ? V[2] : P[i + 2]) + mz, up = clamp((y - P[hip + 1]) / Math.max(0.05, P[nk + 1] - P[hip + 1]));
        if (y < P[nk + 1] && y > kneeY - 0.1) {
          const cx = P[hip] + (P[nk] - P[hip]) * up, cz = P[hip + 2] + (P[nk + 2] - P[hip + 2]) * up, low = clamp((P[hip + 1] - y) / Math.max(0.1, P[hip + 1] - kneeY)), rx = (lerp(style.girth[0], style.girth[2], low) + 0.026) * tall, rz = (style.girth[1] + 0.026) * tall, ex = (x - cx) / rx, ez = (z - cz) / rz, e = Math.sqrt(ex * ex + ez * ez);
          if (e < 1 && (calm || e < 0.8)) { let ux = ex, uz = ez; if (ez > 0.3) uz = Math.max(uz, 0.7); else if (ex * sg < 0.15) { ux = 0.35 * sg; if (Math.abs(uz) < 0.3) uz = 0.6; } const l = Math.sqrt(ux * ux + uz * uz) || 1; mx += cx + (ux / l) * rx - x; mz += cz + (uz / l) * rz - z; }
          // Thighs swing outside that oval when running.
          const t = side === 'Left' ? j.LeftUpLeg : j.RightUpLeg, a = t * 3, b = a + 3, vx = P[b] - P[a], vy = P[b + 1] - P[a + 1], vz = P[b + 2] - P[a + 2], u = clamp(((x + mx - P[a]) * vx + (y - P[a + 1]) * vy + (z + mz - P[a + 2]) * vz) / (vx * vx + vy * vy + vz * vz)), qx = x + mx - P[a] - vx * u, qy = y - P[a + 1] - vy * u, qz = z + mz - P[a + 2] - vz * u, q = Math.sqrt(qx * qx + qy * qy + qz * qz), r = 0.085 * tall; if (q < r) { mx += sg * Math.max(0.02, r - Math.abs(qx)) * 0.9; }
        }
        const hd = j.Head * 3, ox = x + mx - P[hd], oy = y - P[hd + 1] - 0.06 * tall, oz = z + mz - P[hd + 2] - 0.01 * tall, d = Math.sqrt(ox * ox + oy * oy + oz * oz), r = 0.11 * tall; if (d < r && d > 1e-4) { const k2 = (r - d) / d; mx += ox * k2; my += oy * k2; mz += oz * k2; }
      }
      const tip = Math.min(P[i + 1], V[1]) + my - 0.03 * tall; if (tip < 0 && calm) my -= tip; // Nor through the ground.
      // Eased, so that a hand never leaps out of the way.
      const m = side === 'Left' ? this.pushL : this.pushR, q = 1 - Math.exp(-this.frame.dt * 24); mx = m[0] += (mx - m[0]) * q; my = m[1] += (my - m[1]) * q; mz = m[2] += (mz - m[2]) * q;
      if (mx * mx + my * my + mz * mz > 1e-6) this.arm2(side, P[i] + mx, P[i + 1] + my, P[i + 2] + mz, 1);
    }
  }

  private swing(l: THREE.Object3D, dt: number): void {
    const { rig, j } = this, h = j.LeftHand; rig.dir(h, 0, 0.09, 0.02, U, true); l.position.set(U[0], U[1], U[2]);
    // The hand in the world, so that stopping and turning move the lamp as well as each step.
    const a = this.yaw, c = Math.cos(a), sn = Math.sin(a), wx = this.x + U[0] * c + U[2] * sn, wz = this.z - U[0] * sn + U[2] * c, p = this.pend, h0 = this.hand0, hv = this.handV, k = 1 / dt;
    let ax = 0, az = 0; if (Math.abs(wx - h0[0]) < 1 && Math.abs(wz - h0[2]) < 1) { const nx = (wx - h0[0]) * k, nz = (wz - h0[2]) * k; ax = clamp((nx - hv[0]) * k, -9, 9); az = clamp((nz - hv[2]) * k, -9, 9); hv[0] = nx; hv[2] = nz; } h0[0] = wx; h0[2] = wz;
    const lx = ax * c - az * sn, lz = ax * sn + az * c, n = Math.max(1, Math.ceil(dt / 0.02)), q = dt / n;
    for (let i = 0; i < n; i++) { p[2] += (-p[0] * 24 - p[2] * 2.6 - lx * 1.1) * q; p[3] += (-p[1] * 24 - p[3] * 2.6 - lz * 1.1) * q; p[0] = clamp(p[0] + p[2] * q, -0.42, 0.42); p[1] = clamp(p[1] + p[3] * q, -0.42, 0.42); }
    l.quaternion.set(-p[1] / 2, 0, p[0] / 2, 1).normalize();
  }
  lamp(out: THREE.Vector3): boolean { const g = this.held.get('lantern'); if (!this.lampOn || !g) return false; out.set(0, -0.32, 0).applyQuaternion(g.quaternion).add(g.position).applyQuaternion(this.root.quaternion).add(this.root.position); return true; }
  dispose(): void { this.root.removeFromParent(); this.root.traverse((o) => { if (o instanceof THREE.SkinnedMesh) o.skeleton.dispose(); }); }
}
/** Seconds until the Warden's blow lands. */
const SLAM = 1.15;
/** Joints that may touch the ground in a roll or a fall, and how much flesh is round each, as a fraction of height. */
const LOWEST: readonly (readonly [string, number])[] = [['Hips', 0.07], ['Spine', 0.07], ['Head', 0.03], ['LeftHand', 0.02], ['RightHand', 0.02], ['LeftForeArm', 0.03], ['RightForeArm', 0.03], ['LeftArm', 0.05], ['RightArm', 0.05], ['LeftLeg', 0.04], ['RightLeg', 0.04]];
const STOCK = new THREE.Quaternion(), SIDES = ['Left', 'Right'] as const;
const GUARD: GaitDef[] = [{ clip: 'guardf', at: 1.3 }, { clip: 'guardb', at: 1.3 }], CROUCH: GaitDef = { clip: 'crouch', at: 1.3 };
