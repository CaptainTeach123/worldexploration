import * as THREE from 'three/webgpu';
import { Pose, Rig, twoBoneIK, type Clip, type MotionLibrary } from '@nocturne/engine/animation/motion';
import { clamp, smoothstep } from '@tln/shared/math';
import type { WeaponId } from '@tln/shared/protocol';
import { attackFor, attackLength } from '@tln/game/combat/weapons';
import { MOVE } from '@tln/shared/config';
import type { Actor, ActorState } from './cast';

export interface HumanoidStyle { height: number; walk: string; run: string; sprint: string; tone: number }

/** Acts that play a clip once. `from` and `to` select the useful part of the clip, in seconds. */
interface Once { clip: string; from?: number; to?: number; len?: number; hold?: boolean }
const ONCE: Record<string, Once> = {
  dodge: { clip: 'roll', from: 0.15, to: 1.35, len: MOVE.dodgeTime * 1.55 }, stagger: { clip: 'hit', from: 0.1, to: 1.0, len: 0.6 }, down: { clip: 'fall', from: 0.5, to: 4.0, len: 1.5, hold: true }, dead: { clip: 'fall', from: 0.5, to: 4.0, len: 1.5, hold: true },
  block: { clip: 'block', from: 0.55, to: 1.15, len: 0.3, hold: true }, slam: { clip: 'stomp', len: 2.3 }, rend: { clip: 'lslash', from: 0.6, to: 2.1, len: 1.15 }, reveal: { clip: 'mummy', len: 4 }, bared: { clip: 'hit', len: 1.7, hold: true }, bow: { clip: 'kneel', from: 0, to: 1.1, len: 2.5, hold: true }, rooted: { clip: 'idle', from: 0, to: 0.01, len: 1, hold: true },
};
const ATTACK: Record<WeaponId, { light1: string; light2: string; heavy: string }> = {
  knife: { light1: 'slash', light2: 'lslash', heavy: 'thrust' },
  sword: { light1: 'slash', light2: 'lslash', heavy: 'heavy' }, axe: { light1: 'slash', light2: 'lslash', heavy: 'heavy' }, spear: { light1: 'thrust', light2: 'thrust', heavy: 'thrust' }, crossbow: { light1: 'shoot', light2: 'shoot', heavy: 'shoot' },
};
const LEGS = new Set(['Hips', 'LeftUpLeg', 'LeftLeg', 'LeftFoot', 'LeftToeBase', 'RightUpLeg', 'RightLeg', 'RightFoot', 'RightToeBase']);

export class Humanoid implements Actor {
  readonly root = new THREE.Group();
  private readonly rig: Rig;
  private readonly base: Pose; private readonly tmp: Pose; private readonly over: Pose; private readonly snap: Pose;
  private readonly upper: Float32Array;
  private phase = Math.random();
  private idleT = Math.random() * 9;
  private speed = 0;
  private act = 'move';
  private blendT = 1;
  private weight = 0;
  private lastOnce = '';
  private lastT = 0;
  private readonly held = new Map<string, THREE.Group>();
  private weapon = '';
  private lampOn = false;
  private lean = 0; private yaw0 = 0; private hipDrop = 0;
  private readonly k: number;

  constructor(readonly model: THREE.Object3D, readonly style: HumanoidStyle, private readonly lib: MotionLibrary, private readonly gear: (n: string) => THREE.Group) {
    // Measure the skeleton, because bounds of compressed skinned geometry are not in metres.
    model.updateWorldMatrix(true, true); const top = new THREE.Vector3(); model.getObjectByName('head_end')!.getWorldPosition(top); this.k = style.height / top.y; model.scale.multiplyScalar(this.k);
    this.root.add(model); this.root.updateMatrixWorld(true);
    this.rig = new Rig(this.root, lib.joints);
    const n = lib.joints.length; this.base = new Pose(n); this.tmp = new Pose(n); this.over = new Pose(n); this.snap = new Pose(n);
    this.upper = new Float32Array(n).map((_, i) => (LEGS.has(lib.joints[i]) ? 0 : 1));
  }

  private attach(name: string, bone: string, on: boolean, place: (g: THREE.Group) => void): THREE.Group | null {
    let g = this.held.get(name);
    if (!on) { if (g) g.visible = false; return null; }
    if (!g) {
      g = this.gear(name); const b = this.rig.bone(bone), s = new THREE.Vector3(); b.getWorldScale(s); g.scale.setScalar(1 / s.x); place(g); g.position.divideScalar(s.x); b.add(g); this.held.set(name, g);
    }
    g.visible = true;
    return g;
  }

  update(s: ActorState, dt: number, ground: ((x: number, z: number) => number) | null): void {
    const { lib, base, tmp, style } = this, H = this.rig.hipHeight;
    this.root.position.set(s.x, s.y, s.z); this.root.rotation.y = s.yaw;
    this.speed += (s.speed - this.speed) * Math.min(1, dt * 10);
    const v = this.speed; this.idleT += dt;

    // Locomotion: neighbouring gaits share one phase, and play at the rate at which the feet do not slide.
    lib.sample(lib.get('idle'), this.idleT, true, base);
    const crouch = s.act === 'crouch' || !!s.crouch;
    if (v > 0.05) {
      const W = lib.get(crouch ? 'crouch' : style.walk), R = lib.get(style.run), S = lib.get(style.sprint);
      const run = crouch ? 0 : smoothstep(1.9, 3.1, v), spr = crouch ? 0 : smoothstep(4.3, 5.5, v);
      const gait = (c: Clip): number => clamp(v / (c.stride * H), 0.3, 1.9) / c.duration;
      // The casual walk holds several strides, so its phase cannot be shared with the run.
      const wr = gait(W), rr = gait(R) * (1 - spr) + gait(S) * spr;
      this.walkT += wr * dt; this.phase += rr * dt;
      lib.sample(W, this.walkT * W.duration, true, tmp);
      if (run > 0) { lib.sample(R, this.phase * R.duration, true, this.over); if (spr > 0) { lib.sample(S, this.phase * S.duration, true, this.snap2); this.over.blend(this.snap2, spr); } tmp.blend(this.over, run); }
      base.blend(tmp, smoothstep(0.05, 0.7, v));
    } else if (crouch) { lib.sample(lib.get('crouch'), 0.3, true, tmp); base.blend(tmp, 0.85); }

    // One-shot layer, with crossfades in both directions.
    let clip: Clip | null = null, t = 0;
    const o = ONCE[s.act], atk = s.weapon ? attackFor(s.weapon, s.act) : null;
    if (atk) {
      // Map the swing so that the fastest moment of the clip lands inside the active window.
      clip = lib.get(ATTACK[s.weapon!][s.act as 'light1']);
      const hit = atk.windup + atk.active * 0.5, pre = Math.min(clip.contact, 0.55 + atk.windup * 0.4), post = Math.min(clip.duration - clip.contact, 0.75), L = attackLength(atk);
      t = s.actT < hit ? clip.contact - pre * (1 - s.actT / hit) : clip.contact + post * ((s.actT - hit) / (L - hit));
    } else if (o) { clip = lib.get(o.clip); const a = o.from ?? 0, b = Math.min(o.to ?? clip.duration, clip.duration), k = s.actT / (o.len ?? b - a); t = a + (b - a) * (o.hold ? Math.min(1, k) : clamp(k)); if (!o.hold && k > 1) clip = null; }
    if (s.act !== this.act) { if (clip && this.weight > 0.05) { this.snap.copy(this.last); this.blendT = 0; } this.act = s.act; }
    if (clip) { this.lastOnce = clip.name; this.lastT = t; }
    this.weight += ((clip ? 1 : 0) - this.weight) * Math.min(1, dt * (clip ? 22 : 9));
    if (this.weight > 0.01 && this.lastOnce) {
      lib.sample(lib.get(this.lastOnce), this.lastT, false, tmp);
      if (this.blendT < 1) { this.blendT = Math.min(1, this.blendT + dt * 9); this.snap3.copy(tmp); tmp.copy(this.snap).blend(this.snap3, this.blendT); }
      base.blend(tmp, this.weight, s.act === 'block' ? this.upper : undefined);
    }
    this.last.copy(base);
    this.rig.apply(base);

    // Lean into turns and acceleration.
    const turn = Math.atan2(Math.sin(s.yaw - this.yaw0), Math.cos(s.yaw - this.yaw0)) / Math.max(dt, 1e-3); this.yaw0 = s.yaw;
    this.lean += (clamp(-turn * v * 0.012, -0.16, 0.16) - this.lean) * Math.min(1, dt * 7); this.model.rotation.z = this.lean;

    // Gear.
    if (s.weapon) {
      if (this.weapon && this.weapon !== s.weapon) this.attach(this.weapon, 'RightHand', false, () => {});
      this.weapon = s.weapon;
      this.attach(s.weapon, 'RightHand', s.act !== 'down', (g) => { g.position.set(0, 0.085, 0.03); g.rotation.set(Math.PI / 2, 0, 0); });
    }
    this.lampOn = s.lantern;
    if (s.lantern) { this.poseLampArm(); }
    const lamp = this.attach('lantern', 'LeftHand', s.lantern, (g) => { g.position.set(0, 0.09, 0.02); });
    if (lamp) { lamp.parent!.getWorldQuaternion(this.q); lamp.quaternion.copy(this.q.invert()); lamp.rotateX(Math.sin(this.idleT * 2.3) * 0.06 + v * 0.02); }

    if (ground && s.act !== 'down' && s.act !== 'dodge') this.plantFeet(s, ground, dt);
  }
  private walkT = Math.random();
  private readonly q = new THREE.Quaternion();
  private readonly last = new Pose(24); private readonly snap2 = new Pose(24); private readonly snap3 = new Pose(24);

  /** Hold the lantern forward and up at the left side. */
  private poseLampArm(): void {
    this.root.updateWorldMatrix(true, true);
    const f = this.root.rotation.y, H = this.style.height, p = this.root.position, sx = Math.cos(f), sz = -Math.sin(f), fx = Math.sin(f), fz = Math.cos(f);
    this.v.set(p.x + sx * H * 0.2 + fx * H * 0.23, p.y + H * 0.69, p.z + sz * H * 0.2 + fz * H * 0.23);
    twoBoneIK(this.rig.bone('LeftArm'), this.rig.bone('LeftForeArm'), this.rig.bone('LeftHand'), this.v);
  }
  private readonly v = new THREE.Vector3(); private readonly w = new THREE.Vector3();
  /** Raise each foot to the ground beneath it, and lower the hips so that the other can reach. */
  private plantFeet(s: ActorState, ground: (x: number, z: number) => number, dt: number): void {
    const hips = this.rig.bone('Hips'), out: number[] = []; let min = 0;
    this.root.updateWorldMatrix(true, true);
    for (const side of ['Left', 'Right']) { this.rig.bone(`${side}Foot`).getWorldPosition(this.v); const d = clamp(ground(this.v.x, this.v.z) - s.y, -0.4, 0.45); out.push(d); min = Math.min(min, d); }
    this.hipDrop += (min - this.hipDrop) * Math.min(1, dt * 12 || 1);
    if (Math.abs(out[0]) + Math.abs(out[1]) < 0.02) return;
    hips.parent!.getWorldScale(this.w); hips.position.y += this.hipDrop / this.w.y; hips.updateWorldMatrix(false, true);
    ['Left', 'Right'].forEach((side, i) => {
      const foot = this.rig.bone(`${side}Foot`); foot.getWorldPosition(this.v); this.v.y += out[i] - this.hipDrop;
      if (Math.abs(out[i] - this.hipDrop) > 0.01) twoBoneIK(this.rig.bone(`${side}UpLeg`), this.rig.bone(`${side}Leg`), foot, this.v);
    });
  }
  lamp(out: THREE.Vector3): boolean { const g = this.held.get('lantern'); if (!this.lampOn || !g) return false; g.getWorldPosition(out); out.y -= 0.3; return true; }
  dispose(): void { this.root.removeFromParent(); }
}
