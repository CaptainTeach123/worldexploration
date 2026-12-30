import { audibility, Memory, visibility, type Noise } from '@nocturne/engine/ai/perception';
import { findPath } from '@nocturne/engine/ai/astar';
import { Hfsm } from '@nocturne/engine/ai/hfsm';
import { dampAngle, wrapAngle, type Rng } from '@tln/shared/math';
import type { Phase } from '@tln/shared/protocol';
import type { Obstacles } from '../sim/obstacles';
import type { Territory } from '../world/wychwood';
import type { CreatureDef } from './defs';

/** What a creature may know about a player. */
export interface Prey { id: number; name: string; x: number; y: number; z: number; yaw: number; hpFrac: number; light: number; crouched: boolean; speed: number; safe: boolean; /** Distance to the nearest companion, or Infinity when alone in the world. */ apart: number; party: number; down: boolean }

/** The only surface through which creature behaviour touches the simulation. */
export interface BeastWorld {
  readonly now: number;
  readonly phase: Phase;
  readonly ambient: number;
  readonly rng: Rng;
  readonly prey: readonly Prey[];
  readonly noises: readonly Noise[];
  readonly obstacles: Obstacles;
  /** 0 on a quiet night, 1 on an ordinary one. Set by the encounter director. */
  readonly menace: number;
  fireNear(x: number, z: number, r: number): { x: number; z: number; d: number } | null;
  wardAt(x: number, z: number): boolean;
  sanctuary(x: number, z: number): boolean;
  strike(b: Beast, reach: number, arc: number, dmg: number, opts?: { snuff?: boolean; blockable?: boolean }): number;
  sound(name: string, x: number, y: number, z: number, vol: number): void;
  say(b: Beast, name: string, text: string): void;
  /** Reports a serious attack, so that the director can space encounters out. */
  climax(): void;
  mayAttack(): boolean;
}

export class Beast {
  readonly fsm: Hfsm<Beast>;
  readonly mem = new Memory();
  x = 0; y = 0; z = 0; yaw = 0;
  hp: number;
  speed = 0;
  /** Reported animation, which defaults to the state name. */
  anim = ''; animAt = 0;
  hidden = true;
  asleep = true;
  target = 0;
  /** Free scalar for each species: nerve, anger or patience. */
  drive = 0;
  timer = 0;
  flag = false;
  goal: { x: number; z: number } | null = null;
  private path: { x: number; z: number }[] = [];
  private repath = 0;
  private stuck = 0;

  constructor(readonly id: number, readonly def: CreatureDef, public home: Territory, public w: BeastWorld) {
    this.hp = def.hp;
    this.fsm = new Hfsm<Beast>(def.states, def.initial);
  }
  play(a: string): void { if (a !== this.anim) { this.anim = a; this.animAt = this.w.now; } }
  prey(): Prey | null { return this.w.prey.find((p) => p.id === this.target) ?? null; }
  distTo(p: { x: number; z: number }): number { return Math.hypot(p.x - this.x, p.z - this.z); }
  face(p: { x: number; z: number }, dt: number, rate = 6): void { this.yaw = dampAngle(this.yaw, Math.atan2(p.x - this.x, p.z - this.z), rate, dt); }
  facing(p: { x: number; z: number }): number { return Math.abs(wrapAngle(Math.atan2(p.x - this.x, p.z - this.z) - this.yaw)); }
  /** Is the player looking towards this creature? */
  watchedBy(p: Prey): boolean { return Math.abs(wrapAngle(Math.atan2(this.x - p.x, this.z - p.z) - p.yaw)) < 0.6; }

  sense(dt: number): void {
    const s = this.def.senses, w = this.w;
    for (const p of w.prey) {
      if (p.safe || p.down) continue;
      let v = visibility(s, this.x, this.z, this.yaw, p.x, p.z, p.light, p.crouched, p.speed > 0.3, w.ambient);
      if (v > 0 && this.distTo(p) > 4 && !w.obstacles.clear(this.x, this.z, p.x, p.z)) v *= 0.15;
      if (v > 0) this.mem.note(p.id, p.x, p.z, w.now, v * dt * 0.8);
    }
    for (const n of w.noises) { const a = audibility(s, this.x, this.z, n); if (a > 0 && !w.sanctuary(n.x, n.z)) this.mem.note(n.by, n.x, n.z, w.now, a * 0.12); }
    this.mem.decay(w.now, dt);
  }

  private canStand(x: number, z: number): boolean {
    const w = this.w;
    return !w.obstacles.blocked(x, z, this.def.radius) && !w.sanctuary(x, z) && !(this.def.kind === 'voice' && w.wardAt(x, z));
  }
  /** Walk towards a point, sliding around obstacles and planning a path when that fails. Returns true on arrival. */
  moveTo(p: { x: number; z: number }, speed: number, dt: number, stop = 0.8, turn = 7): boolean {
    const w = this.w, d = this.distTo(p);
    this.speed = 0;
    if (d <= stop) { this.path.length = 0; return true; }
    let to = p;
    if (this.path.length) {
      if (Math.hypot(this.path[0].x - this.x, this.path[0].z - this.z) < 1.1) this.path.shift();
      if (this.path.length) to = this.path[0];
    }
    const dx = to.x - this.x, dz = to.z - this.z, l = Math.hypot(dx, dz) || 1;
    this.yaw = dampAngle(this.yaw, Math.atan2(dx, dz), turn, dt);
    const step = speed * dt;
    let nx = this.x + (dx / l) * step, nz = this.z + (dz / l) * step;
    if (!this.canStand(nx, nz)) {
      let ok = false;
      for (const a of [0.6, -0.6, 1.2, -1.2, 1.8, -1.8]) {
        const s = Math.sin(a), c = Math.cos(a), ax = this.x + ((dx * c + dz * s) / l) * step, az = this.z + ((dz * c - dx * s) / l) * step;
        if (this.canStand(ax, az)) { nx = ax; nz = az; ok = true; break; }
      }
      this.stuck += dt * (ok ? 1 : 3);
      if (!ok) { nx = this.x; nz = this.z; }
    } else this.stuck = Math.max(0, this.stuck - dt * 0.5);
    if (this.stuck > 0.5 && w.now > this.repath) {
      this.repath = w.now + 1.5; this.stuck = 0;
      this.path = findPath(this.x, this.z, p.x, p.z, (x, z) => !this.canStand(x, z)) ?? [];
    }
    this.speed = Math.hypot(nx - this.x, nz - this.z) / dt;
    this.x = nx; this.z = nz; this.y = w.obstacles.ground(nx, nz);
    return false;
  }
  /** A random standable point inside the territory. */
  wanderPoint(near = 40): { x: number; z: number } {
    const r = this.w.rng;
    for (let i = 0; i < 12; i++) {
      const a = r() * 6.283, d = 10 + r() * near, x = this.x + Math.sin(a) * d, z = this.z + Math.cos(a) * d;
      if (Math.hypot(x - this.home.x, z - this.home.z) < this.home.radius && this.canStand(x, z)) return { x, z };
    }
    return { x: this.home.x, z: this.home.z };
  }
  /**
   * Somewhere to go next. Travellers inside the territory draw its creature towards them, but only
   * to a cautious distance: what happens then is up to its senses.
   */
  roam(near: number): { x: number; z: number } {
    const p = this.w.prey.find((q) => !q.safe && !q.down && Math.hypot(q.x - this.home.x, q.z - this.home.z) < this.home.radius);
    if (p && this.w.rng() < 0.35 + this.w.menace * 0.4) {
      for (let i = 0; i < 8; i++) { const a = this.w.rng() * 6.283, d = 38 + this.w.rng() * 40, x = p.x + Math.sin(a) * d, z = p.z + Math.cos(a) * d; if (this.canStand(x, z)) return { x, z }; }
    }
    return this.wanderPoint(near);
  }
  /** Far from every player only the abstract position is simulated. */
  drift(dt: number): void {
    if (!this.goal || this.distTo(this.goal) < 3) this.goal = this.roam(90);
    const d = this.distTo(this.goal) || 1, s = Math.min(d, (this.def.kind === 'hound' ? 4.6 : 2.4) * dt);
    this.x += ((this.goal.x - this.x) / d) * s; this.z += ((this.goal.z - this.z) / d) * s; this.y = this.w.obstacles.ground(this.x, this.z);
  }
}
