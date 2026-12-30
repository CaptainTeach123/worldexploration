import { clamp } from '@tln/shared/math';

export interface Noise { x: number; z: number; loud: number; t: number; by: number }
export interface Senses { sight: number; fov: number; hearing: number; /** How much light helps this creature to see: 0 ignores light, 1 depends on it. */ lightUse: number }

/** Visibility of a target in 0..1, before occlusion. */
export function visibility(s: Senses, ox: number, oz: number, yaw: number, tx: number, tz: number, targetLight: number, crouched: boolean, moving: boolean, ambient: number): number {
  const dx = tx - ox, dz = tz - oz, d = Math.hypot(dx, dz);
  const lit = clamp(ambient + targetLight);
  const range = s.sight * (1 - s.lightUse + s.lightUse * (0.35 + 0.65 * lit)) * (crouched ? 0.55 : 1) * (moving ? 1 : 0.8);
  if (d > range) return 0;
  const facing = d < 3 ? 1 : (dx * Math.sin(yaw) + dz * Math.cos(yaw)) / d;
  if (facing < Math.cos(s.fov / 2)) return 0;
  return clamp(1.15 - d / range);
}
/** Loudness at the listener in 0..1. Noise radius is in metres. */
export function audibility(s: Senses, ox: number, oz: number, n: Noise): number {
  const d = Math.hypot(n.x - ox, n.z - oz), r = n.loud * s.hearing;
  return d >= r ? 0 : 1 - d / r;
}

/** Remembers when and where each target was last perceived, and how suspicious the creature has become. */
export class Memory {
  readonly seen = new Map<number, { x: number; z: number; t: number; awareness: number }>();
  note(id: number, x: number, z: number, now: number, gain: number): void {
    const m = this.seen.get(id);
    if (m) { m.x = x; m.z = z; m.t = now; m.awareness = clamp(m.awareness + gain); } else this.seen.set(id, { x, z, t: now, awareness: clamp(gain) });
  }
  decay(now: number, dt: number, keep = 25): void {
    for (const [id, m] of this.seen) { if (now - m.t > 1.5) m.awareness -= dt / keep; if (m.awareness <= 0) this.seen.delete(id); }
  }
  best(): { id: number; x: number; z: number; t: number; awareness: number } | null {
    let b: { id: number; x: number; z: number; t: number; awareness: number } | null = null;
    for (const [id, m] of this.seen) if (!b || m.awareness > b.awareness) b = { id, ...m };
    return b;
  }
}
