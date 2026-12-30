import { lerp, wrapAngle } from '@tln/shared/math';

export interface Pose { x: number; y: number; z: number; yaw: number }
interface Sample extends Pose { t: number }

/** Buffers remote poses and samples them slightly in the past. */
export class PoseBuffer {
  private readonly buf: Sample[] = [];
  push(t: number, p: Pose): void {
    const last = this.buf[this.buf.length - 1];
    if (last && t <= last.t) return;
    this.buf.push({ t, x: p.x, y: p.y, z: p.z, yaw: p.yaw });
    if (this.buf.length > 24) this.buf.shift();
  }
  sample(t: number, out: Pose): boolean {
    const b = this.buf, n = b.length;
    if (!n) return false;
    if (t <= b[0].t || n === 1) { Object.assign(out, { x: b[0].x, y: b[0].y, z: b[0].z, yaw: b[0].yaw }); return true; }
    for (let i = n - 1; i > 0; i--) {
      const p = b[i - 1], q = b[i];
      if (t < p.t) continue;
      // Extrapolate for at most 100 ms, then hold.
      let k = (Math.min(t, q.t + 0.1) - p.t) / (q.t - p.t);
      if ((q.x - p.x) ** 2 + (q.z - p.z) ** 2 > 36) k = k >= 1 ? 1 : 0;
      out.x = lerp(p.x, q.x, k); out.y = lerp(p.y, q.y, k); out.z = lerp(p.z, q.z, k);
      out.yaw = p.yaw + wrapAngle(q.yaw - p.yaw) * Math.min(k, 1);
      return true;
    }
    return true;
  }
}
