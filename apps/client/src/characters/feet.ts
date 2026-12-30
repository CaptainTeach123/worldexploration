import type { Rig } from '@nocturne/engine/animation/motion';
import { clamp, wrapAngle } from '@tln/shared/math';

/** What the feet need to know for one frame. Lengths are metres in the frame of the character. */
export interface FootFrame {
  dt: number;
  /** How the body moved since the last frame. */
  dx: number; dz: number; dyaw: number;
  /** The body is travelling, so contacts follow the gait. Otherwise the feet stand, and step when they must. */
  moving: boolean;
  /** Contact of each foot from the gait. */
  on: readonly [boolean, boolean];
  /** Stride scale, and turn of the direction of travel against the hips. */
  amp: number; turn: number;
  /** Seconds that a corrective step takes, and how far a foot may stray before it is taken, in hip heights. */
  step: number; reach: number;
  /** How far a skirt holds back a foot that swings, from 0 to 1. */
  hem: number;
  /** How far the hips were set back over the feet, in metres. */
  back: number;
  /** Off the ground altogether, as in a roll. */
  free: boolean;
  /** Height of the ground above the origin of the character, under a point in its frame. */
  ground: ((x: number, z: number) => number) | null;
}
interface Foot { side: 1 | -1; up: number; mid: number; ankle: number; toe: number; heel: [number, number, number]; ball: [number, number, number]; tip: [number, number, number]; restX: number; planted: boolean; lx: number; lz: number; ly: number; ox: number; oz: number; oy: number; c: number; t: number; sx: number; sz: number; sy: number; bx: number; by: number; bz: number; ax: number; ay: number; az: number; tx: number; ty: number; tz: number; g: number; low: number; /** Height above the motion while it steps. */ h: number }
const V = new Float32Array(3);

/**
 * Keeps feet where they land. A planted foot is held at one place in the world by its ball, a lifted foot
 * returns to the motion, and a standing body that turns or drifts takes real steps instead of spinning.
 */
export class Feet {
  /** How far the hips may sink to reach a foot, in hip heights. A fighter crouches lower than somebody who strolls. */
  sink = 0.26;
  readonly feet: [Foot, Foot]; private drop = 0; private fresh = true;
  constructor(private readonly rig: Rig) {
    const make = (side: 1 | -1, n: string): Foot => {
      const I = rig.index, ankle = I[`${n}Foot`], toe = I[`${n}ToeBase`], P = rig.restP, H = rig.hipHeight, ax = P[ankle * 3], az = P[ankle * 3 + 2], tx = P[toe * 3], tz = P[toe * 3 + 2], l = Math.hypot(tx - ax, tz - az) || 1, fx = (tx - ax) / l, fz = (tz - az) / l;
      return { side, up: I[`${n}UpLeg`], mid: I[`${n}Leg`], ankle, toe, heel: rig.restLocal(ankle, ax - fx * 0.035 * H, 0, az - fz * 0.035 * H), ball: rig.restLocal(toe, tx, 0, tz), tip: rig.restLocal(toe, tx + fx * 0.1 * H, 0, tz + fz * 0.1 * H), restX: P[I[`${n}UpLeg`] * 3], planted: false, lx: 0, lz: 0, ly: 0, ox: 0, oz: 0, oy: 0, c: 0, t: 1, sx: 0, sz: 0, sy: 0, bx: 0, by: 0, bz: 0, ax: 0, ay: 0, az: 0, tx: 0, ty: 0, tz: 0, g: 0, low: 0, h: 0 };
    };
    this.feet = [make(1, 'Left'), make(-1, 'Right')];
  }
  reset(): void { this.fresh = true; this.drop = 0; }
  /** Lowest point of the sole of a foot above the origin, as posed now. */
  sole(i: number): number { const f = this.feet[i], r = this.rig; let y = r.dir(f.ankle, f.heel[0], f.heel[1], f.heel[2], V, true)[1]; y = Math.min(y, r.dir(f.toe, f.ball[0], f.ball[1], f.ball[2], V, true)[1]); return Math.min(y, r.dir(f.toe, f.tip[0], f.tip[1], f.tip[2], V, true)[1]); }
  /** Which foot trails in the direction of travel, so that a start begins with it. */
  trailing(vx: number, vz: number): 0 | 1 { const [a, b] = this.feet; return a.ax * vx + a.az * vz <= b.ax * vx + b.az * vz ? 0 : 1; }

  /** Read the animated feet and work out where each belongs. Call after `rig.load`. */
  plan(f: FootFrame): void {
    const { rig } = this, { P } = rig, H = rig.hipHeight, c = Math.cos(f.dyaw), s = Math.sin(f.dyaw), ct = Math.cos(f.turn), st = Math.sin(f.turn), [A, B] = this.feet;
    // How far the body stands beside its own feet. One foot may stray, but both together look like falling.
    const away = Math.hypot(A.lx - A.bx + B.lx - B.bx, A.lz - A.bz + B.lz - B.bz) / 2;
    for (let i = 0; i < 2; i++) {
      const o = this.feet[i], other = this.feet[1 - i], a = o.ankle * 3, b = o.toe * 3;
      // Where the motion wants the ball of the foot, with the stride scaled and turned about its own hip.
      const lifted = f.hem > 0 ? clamp((P[b + 1] - rig.restP[b + 1]) / (0.3 * H)) : 0, hem = lifted * f.hem, wx = P[b] - o.restX, wz = P[b + 2] * (1 - hem * 0.5); o.bx = o.restX + (wx * ct + wz * f.amp * st); o.bz = -wx * st + wz * f.amp * ct + f.back; o.by = P[b + 1];
      o.ax = P[a] - P[b]; o.ay = P[a + 1]; o.az = P[a + 2] - P[b + 2]; const tuck = hem * (P[b + 1] - rig.restP[b + 1]) * 0.75;
      if (this.fresh) { o.planted = !f.moving || f.on[i]; o.lx = o.bx; o.lz = o.bz; o.ly = o.ox = o.oz = o.oy = 0; o.t = 1; o.h = 0; o.c = o.planted ? 1 : 0; }
      // The world slides past underneath as the body moves.
      const mx = o.lx - f.dx, mz = o.lz - f.dz; o.lx = mx * c - mz * s; o.lz = mx * s + mz * c; o.ly -= f.dyaw;
      const qx = o.sx - f.dx, qz = o.sz - f.dz; o.sx = qx * c - qz * s; o.sz = qx * s + qz * c; o.sy -= f.dyaw;
      const ux = o.lx - o.bx, uz = o.lz - o.bz, err = Math.hypot(ux, uz);
      if (f.free) { o.planted = false; o.t = 1; } else if (f.moving) {
        if (f.on[i] && !o.planted && o.t >= 1) { o.planted = true; o.lx = o.bx + o.ox; o.lz = o.bz + o.oz; o.ly = o.oy; } else if (!f.on[i] || err > 0.26 * H) o.planted = false;
        if (o.t < 1) { o.t = 1; }
      } else if (o.t >= 1) {
        if (!o.planted) { o.t = 0; o.sx = o.bx + o.ox; o.sz = o.bz + o.oz; o.sy = o.oy; o.planted = true; } else if ((err > f.reach * H || (away > 0.04 * H && err > 0.04 * H) || Math.abs(o.ly) > 0.42) && (other.t >= 1 || err > 0.55 * H) && (err + Math.abs(o.ly) * 0.2 >= Math.hypot(other.lx - other.bx, other.lz - other.bz) + Math.abs(other.ly) * 0.2)) { o.t = 0; o.sx = o.lx; o.sz = o.lz; o.sy = o.ly; }
      }
      // A step that is cut short comes down by itself, instead of dropping in one frame.
      let lift = (o.h *= Math.exp(-f.dt * 14));
      if (o.t < 1) { o.t = Math.min(1, o.t + f.dt / (away > 0.1 * H ? f.step * 0.6 : f.step)); const u = o.t, k = u * u * (3 - 2 * u), dist = Math.hypot(o.sx - o.bx, o.sz - o.bz); o.lx = o.sx + (o.bx - o.sx) * k; o.lz = o.sz + (o.bz - o.sz) * k; o.ly = o.sy * (1 - k); lift = Math.sin(Math.PI * u) * H * Math.min(0.075, 0.03 + dist * 0.12); o.h = lift; }
      if (o.planted) { o.ox = o.lx - o.bx; o.oz = o.lz - o.bz; o.oy = o.ly; } else { const k = Math.exp(-f.dt * 11); o.ox *= k; o.oz *= k; o.oy *= k; }
      o.oy = clamp(wrapAngle(o.oy), -1.1, 1.1);
      const on = o.planted && o.t >= 1; o.c += ((on ? 1 : 0) - o.c) * (1 - Math.exp(-f.dt * (on ? 24 : 16)));
      const cy = Math.cos(o.oy), sy = Math.sin(o.oy);
      o.tx = o.bx + o.ox + o.ax * cy + o.az * sy; o.tz = o.bz + o.oz - o.ax * sy + o.az * cy;
      const g = f.ground ? clamp(f.ground(o.bx + o.ox, o.bz + o.oz), -0.45, 0.45) : 0; o.g += (g - o.g) * (this.fresh ? 1 : 1 - Math.exp(-f.dt * 26));
      const low = this.sole(i); o.low = low;
      const up = o.g + Math.max(low, 0.0) + lift - tuck; // Height of the sole while in the air, never below the ground.
      o.ty = o.ay + (up + (o.g + lift - up) * o.c) - low;
    }
    this.fresh = false;
  }
  /** Lower the hips as far as the legs need, and put the feet in place. `k` fades that in and out, for a body that leaves the ground. */
  place(dt: number, k = 1): void {
    const { rig } = this, { P, R } = rig; let need = 0;
    for (const o of this.feet) { const u = o.up * 3, L = (rig.length(o.up, o.mid) + rig.length(o.mid, o.ankle)) * 0.995, dx = o.tx - P[u], dz = o.tz - P[u + 2], v = L * L - dx * dx - dz * dz, top = o.ty + Math.sqrt(Math.max(0.05, v)); need = Math.max(need, P[u + 1] - top); }
    // Beyond this a foot lifts, because nobody sinks to the ground to keep it down.
    need = Math.min(need, this.sink * rig.hipHeight + Math.abs(this.feet[0].g - this.feet[1].g)) * k; this.drop += (need - this.drop) * (1 - Math.exp(-dt * (need > this.drop ? 30 : 12)));
    if (this.drop > 1e-4) rig.shift(0, -this.drop, 0);
    for (const o of this.feet) {
      const e = o.ankle * 4, a = o.ankle * 3, h = (o.oy * k) / 2, sy = Math.sin(h), cy = Math.cos(h), x = R[e], y = R[e + 1], z = R[e + 2], w = R[e + 3];
      rig.reach(o.up, o.mid, o.ankle, P[a] + (o.tx - P[a]) * k, P[a + 1] + (o.ty - P[a + 1]) * k, P[a + 2] + (o.tz - P[a + 2]) * k, o.side * 0.12 + Math.sin(o.oy * 0.5) * k, 0, 1);
      if (Math.abs(o.oy) * k > 0.002) rig.orient(o.ankle, cy * x + sy * z, cy * y + sy * w, cy * z - sy * x, cy * w - sy * y);
    }
  }
}
