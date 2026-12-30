import type { DayCycleConfig } from '@tln/shared/config';
import type { Phase } from '@tln/shared/protocol';
import { smoothstep } from '@tln/shared/math';

/**
 * Shared authoritative clock. t runs 0..1 over one cycle that begins at sunrise.
 * All consumers use phases or `sun`, never raw durations, so the cycle stays configurable.
 */
export class DayClock {
  t = 0.06; day = 1;
  constructor(public cfg: DayCycleConfig) {}
  get length(): number { return this.cfg.daylight + this.cfg.twilight + this.cfg.night; }
  get duskAt(): number { return this.cfg.daylight / this.length; }
  get nightAt(): number { return (this.cfg.daylight + this.cfg.twilight) / this.length; }
  get phase(): Phase { return phaseAt(this.t, this.duskAt, this.nightAt); }
  advance(dt: number): void { this.t += dt / this.length; while (this.t >= 1) { this.t -= 1; this.day++; } }
  /** Ambient daylight, 0..1. */
  get light(): number { return daylightAt(this.t, this.duskAt, this.nightAt); }
}
export const phaseAt = (t: number, dusk: number, night: number): Phase => (t < dusk ? 'day' : t < night ? 'dusk' : 'night');
export function daylightAt(t: number, dusk: number, night: number): number {
  const w = (night - dusk) * 0.5;
  return Math.max(smoothstep(1 - w * 0.55, 1, t) * 0.4, t < dusk ? 0.4 + 0.6 * smoothstep(0, w * 0.8, t) : 1 - smoothstep(dusk, night, t));
}
/** Sun elevation as sine: 1 at noon, 0 at the end of twilight, negative at night. */
export function sunHeight(t: number, night: number): number {
  const rise = 0.015;
  return t < night ? Math.sin((Math.PI * (t + rise)) / (night + rise)) : -Math.sin((Math.PI * (t - night)) / (1 - night)) * 0.9;
}
