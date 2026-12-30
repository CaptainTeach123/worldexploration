import { clamp, lerp } from '@tln/shared/math';

/** Control points of the Abbey Road, from the city gate north through the Wychwood. */
const CONTROL: [number, number][] = [
  [0, -60], [0, -118], [0, -190], [-70, -330], [-230, -460], [-300, -640], [-190, -800], [20, -880], [230, -960],
  [330, -1130], [240, -1300], [40, -1370], [-170, -1440], [-290, -1600], [-210, -1780], [-30, -1870], [40, -2010],
  [50, -2150], [70, -2290], [220, -2400], [370, -2540], [350, -2730], [170, -2820], [-40, -2880], [-240, -2970],
  [-330, -3150], [-230, -3320], [-20, -3390], [190, -3470], [300, -3640], [210, -3820], [10, -3900], [-160, -4010],
  [-190, -4190], [-60, -4320], [110, -4400], [170, -4540], [80, -4650], [42, -4710], [40, -4760],
];

export interface RoadHit { d: number; s: number; x: number; z: number }

/** Arc-length parameterised polyline with a spatial grid for nearest-point queries. */
export class Road {
  readonly pts: { x: number; z: number; s: number }[] = [];
  readonly length: number;
  private readonly grid = new Map<number, number[]>();
  static readonly REACH = 72;
  private static readonly CELL = 48;

  constructor(control: [number, number][] = CONTROL) {
    const step = 4;
    let s = 0;
    for (let i = 0; i < control.length - 1; i++) {
      const p0 = control[Math.max(0, i - 1)], p1 = control[i], p2 = control[i + 1], p3 = control[Math.min(control.length - 1, i + 2)];
      const n = Math.max(2, Math.ceil(Math.hypot(p2[0] - p1[0], p2[1] - p1[1]) / step));
      for (let k = i === 0 ? 0 : 1; k <= n; k++) {
        const t = k / n, t2 = t * t, t3 = t2 * t;
        const f = (a: number, b: number, c: number, d: number): number =>
          0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t2 + (3 * b - a - 3 * c + d) * t3);
        const x = f(p0[0], p1[0], p2[0], p3[0]), z = f(p0[1], p1[1], p2[1], p3[1]);
        const last = this.pts[this.pts.length - 1];
        if (last) s += Math.hypot(x - last.x, z - last.z);
        this.pts.push({ x, z, s });
      }
    }
    this.length = s;
    const C = Road.CELL, R = Road.REACH;
    for (let i = 0; i < this.pts.length - 1; i++) {
      const a = this.pts[i], b = this.pts[i + 1];
      const x0 = Math.floor((Math.min(a.x, b.x) - R) / C), x1 = Math.floor((Math.max(a.x, b.x) + R) / C);
      const z0 = Math.floor((Math.min(a.z, b.z) - R) / C), z1 = Math.floor((Math.max(a.z, b.z) + R) / C);
      for (let gx = x0; gx <= x1; gx++) for (let gz = z0; gz <= z1; gz++) {
        const k = gx * 100003 + gz;
        const list = this.grid.get(k);
        if (list) list.push(i); else this.grid.set(k, [i]);
      }
    }
  }

  /** Nearest point on the road, or null when farther than REACH. */
  nearest(x: number, z: number): RoadHit | null {
    const list = this.grid.get(Math.floor(x / Road.CELL) * 100003 + Math.floor(z / Road.CELL));
    if (!list) return null;
    let best = Infinity, bs = 0, bx = 0, bz = 0;
    for (const i of list) {
      const a = this.pts[i], b = this.pts[i + 1];
      const dx = b.x - a.x, dz = b.z - a.z, l2 = dx * dx + dz * dz;
      const t = clamp(((x - a.x) * dx + (z - a.z) * dz) / l2);
      const px = a.x + dx * t, pz = a.z + dz * t, d = (x - px) ** 2 + (z - pz) ** 2;
      if (d < best) { best = d; bs = lerp(a.s, b.s, t); bx = px; bz = pz; }
    }
    const d = Math.sqrt(best);
    return d <= Road.REACH ? { d, s: bs, x: bx, z: bz } : null;
  }

  at(s: number): { x: number; z: number; dx: number; dz: number } {
    s = clamp(s, 0, this.length);
    let lo = 0, hi = this.pts.length - 1;
    while (hi - lo > 1) { const m = (lo + hi) >> 1; if (this.pts[m].s <= s) lo = m; else hi = m; }
    const a = this.pts[lo], b = this.pts[hi], l = b.s - a.s || 1, t = (s - a.s) / l;
    return { x: lerp(a.x, b.x, t), z: lerp(a.z, b.z, t), dx: (b.x - a.x) / l, dz: (b.z - a.z) / l };
  }

  /** A point offset sideways from the road. Positive is to the right when travelling north. */
  beside(s: number, off: number): { x: number; z: number; yaw: number } {
    const p = this.at(s);
    // Yaw makes local +Z face the road.
    const nx = -p.dz * Math.sign(off || 1), nz = p.dx * Math.sign(off || 1);
    return { x: p.x + nx * Math.abs(off), z: p.z + nz * Math.abs(off), yaw: Math.atan2(-nx, -nz) };
  }
}
