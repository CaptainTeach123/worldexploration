import { attackLength, type Attack } from '@tln/game/combat/weapons';
import type { WeaponId } from '@tln/shared/protocol';
import { clamp, lerp, smoothstep } from '@tln/shared/math';

/**
 * Blows, as rows of key poses: hand from the right shoulder (fractions of height), direction of the weapon,
 * bend and turn of the back, and sink of the hips. Rows run: guard, wound up, half-way, landed, spent. Every
 * path is laid out so that neither hand nor blade crosses the head, chest or legs of the person who strikes.
 */
type Rows = readonly (readonly number[])[];
/** Down from the right shoulder to the left hip. */
const SLASH: Rows = [
  [-0.03, -0.18, 0.15, 0.1, 0.42, 0.9, 0, 0, 0], [-0.15, 0.05, 0.0, -0.5, 0.66, -0.56, -0.08, -0.42, 0], [-0.08, 0.05, 0.19, -0.72, 0.42, 0.55, 0.04, -0.12, -0.01],
  [0.04, -0.03, 0.26, 0.05, 0.06, 1, 0.14, 0.2, -0.03], [0.13, -0.16, 0.17, 0.86, -0.3, 0.42, 0.18, 0.46, -0.035],
];
/** Back across from the left. */
const BACKHAND: Rows = [
  [0.1, -0.14, 0.18, 0.7, 0.05, 0.6, 0.08, 0.3, -0.01], [0.13, -0.02, 0.17, 0.86, 0.42, -0.12, 0, 0.5, 0], [0.09, -0.01, 0.22, 0.76, 0.24, 0.6, 0.05, 0.22, -0.01],
  [-0.01, -0.03, 0.27, 0, 0.04, 1, 0.12, -0.05, -0.03], [-0.17, -0.06, 0.13, -0.9, 0.12, 0.4, 0.1, -0.36, -0.03],
];
/** Overhead, with everything behind it. */
const CHOP: Rows = [
  [-0.05, -0.12, 0.17, -0.05, 0.6, 0.8, 0, -0.05, 0], [-0.1, 0.17, 0.02, -0.2, 0.35, -0.9, -0.2, -0.22, 0.02], [-0.05, 0.18, 0.15, -0.1, 0.92, 0.36, 0.05, 0.02, 0],
  [0.07, -0.06, 0.27, 0.05, -0.2, 0.97, 0.3, 0.16, -0.05], [0.09, -0.19, 0.21, 0.16, -0.45, 0.86, 0.36, 0.2, -0.07],
];
/** One hand, straight from the hip. */
const STAB: Rows = [
  [-0.03, -0.18, 0.15, 0.08, 0.2, 0.97, 0, 0, 0], [-0.1, -0.15, 0.0, 0.08, 0.05, 1, -0.06, -0.4, -0.01], [-0.04, -0.1, 0.15, 0.03, 0.03, 1, 0.06, -0.08, -0.02],
  [0.04, -0.05, 0.28, 0, 0.02, 1, 0.2, 0.32, -0.05], [0.04, -0.08, 0.25, 0, -0.03, 1, 0.18, 0.26, -0.05],
];
/** Both hands on a shaft that stays level beside the ribs. */
const THRUST: Rows = [
  [-0.05, -0.19, 0.08, 0.1, 0.12, 0.98, 0, 0, 0], [-0.09, -0.17, -0.05, 0.09, 0.03, 1, -0.05, -0.25, -0.02], [-0.06, -0.14, 0.09, 0.05, 0.02, 1, 0.05, -0.05, -0.03],
  [-0.01, -0.1, 0.25, 0.01, 0, 1, 0.16, 0.2, -0.05], [-0.01, -0.12, 0.22, 0.01, -0.03, 1, 0.14, 0.16, -0.05],
];
export const STRIKES: Partial<Record<WeaponId, { light1: Rows; light2: Rows; heavy: Rows }>> = {
  sword: { light1: SLASH, light2: BACKHAND, heavy: CHOP }, axe: { light1: SLASH, light2: BACKHAND, heavy: CHOP }, knife: { light1: SLASH, light2: BACKHAND, heavy: STAB }, spear: { light1: THRUST, light2: THRUST, heavy: THRUST },
};
/** Two long arms, up as far as they go and down to the earth. The first number is how far each hand is from the shoulder, towards the middle. */
export const HEAVE: Rows = [
  [0, -0.2, 0.12, 0, 0, 0, 0, 0, 0], [0.02, 0.3, 0.03, 0, 0, 0, -0.34, 0, 0.02], [0.03, 0.3, 0.2, 0, 0, 0, -0.02, 0, 0], [0.05, -0.27, 0.24, 0, 0, 0, 0.72, 0, -0.2], [0.05, -0.31, 0.2, 0, 0, 0, 0.78, 0, -0.22],
];

/** The moment a blow lands, in the middle of the window in which the server counts it. */
export const landing = (a: Attack): number => a.windup + a.active * 0.45;
/** Row of the table `t` seconds in, for a blow that lands at `hit` and ends at `end`: a pause at the top, a fast strike, and a slow finish. */
export function rowAt(t: number, hit: number, end: number): number {
  const top = hit * 0.62; if (t < top) return 1 - (1 - t / top) ** 2; if (t < hit) return 1 + 2 * ((t - top) / (hit - top)) ** 1.5;
  return 3 + (1 - (1 - clamp((t - hit) / Math.max(0.1, (end - hit) * 0.45))) ** 2);
}
const KEY = new Float32Array(9);
/** Read the table between two rows. The result is shared, and valid until the next call. */
export function strike(rows: Rows, k: number): Float32Array { const i = Math.min(rows.length - 2, Math.floor(k)), f = k - i, a = rows[i], b = rows[i + 1]; for (let c = 0; c < 9; c++) KEY[c] = a[c] + (b[c] - a[c]) * f; return KEY; }
/** A blow at `t` seconds. `ease` rises to 1 near the end, when the body goes back to its guard. */
export function strikeAt(rows: Rows, a: Attack, t: number): { key: Float32Array; ease: number } { const end = attackLength(a), key = strike(rows, rowAt(t, landing(a), end)), ease = smoothstep(end - a.recover * 0.5, end, t) * 0.8; for (let c = 6; c < 9; c++) key[c] = lerp(key[c], 0, ease); OUT.ease = ease; return OUT; }
const OUT = { key: KEY, ease: 0 };
