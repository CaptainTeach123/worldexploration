import type { WeaponId } from '@tln/shared/protocol';

type V3 = readonly [number, number, number];
/** How a weapon is held and stowed. Positions are fractions of body height, measured from the right shoulder, x to the left and z ahead. Directions run from the grip to the point. */
export interface Grip {
  /** Hand and direction when walking or running with it, and when standing on guard. */
  carry: { hand: V3; dir: V3; swing: number }; ready: { hand: V3; dir: V3 }; guard: { hand: V3; dir: V3 };
  /** Where it rests when put away: a joint, a place on the body at rest as fractions of height, and its direction. Without this it stays in the hand. */
  stow?: { joint: string; at: V3; dir: V3; flat: V3; reach: V3 };
  /** Lengths ahead of and behind the grip, in metres. */
  tip: number; butt: number;
  /** Held in both hands: how far ahead of the grip the left hand goes, in metres. */
  fore?: number;
}
export const GRIPS: Record<WeaponId, Grip> = {
  sword: { carry: { hand: [-0.075, -0.262, 0.03], dir: [-0.26, -0.62, 0.74], swing: 0.075 }, ready: { hand: [-0.03, -0.2, 0.15], dir: [0.12, 0.42, 0.9] }, guard: { hand: [-0.015, -0.125, 0.235], dir: [0.8, 0.52, 0.3] }, stow: { joint: 'Hips', at: [0.125, 0.565, 0.035], dir: [0.24, -0.78, -0.58], flat: [1, 0, 0], reach: [0.2, -0.24, 0.13] }, tip: 0.93, butt: 0.11 },
  knife: { carry: { hand: [-0.07, -0.255, 0.04], dir: [-0.14, -0.4, 0.9], swing: 0.085 }, ready: { hand: [-0.02, -0.17, 0.17], dir: [0.16, 0.3, 0.94] }, guard: { hand: [0.01, -0.08, 0.2], dir: [0.8, 0.52, 0.25] }, stow: { joint: 'Hips', at: [0.115, 0.56, 0.05], dir: [0.1, -0.86, -0.5], flat: [1, 0, 0], reach: [0.19, -0.24, 0.13] }, tip: 0.4, butt: 0.07 },
  axe: { carry: { hand: [-0.08, -0.26, 0.03], dir: [-0.24, -0.45, 0.86], swing: 0.07 }, ready: { hand: [-0.04, -0.2, 0.15], dir: [0.18, 0.62, 0.76] }, guard: { hand: [-0.02, -0.125, 0.225], dir: [0.86, 0.46, 0.2] }, stow: { joint: 'Spine', at: [-0.05, 0.5, -0.105], dir: [0.36, 0.93, 0], flat: [0, 0, 1], reach: [0.02, 0.06, -0.09] }, tip: 0.68, butt: 0.25 },
  spear: { carry: { hand: [-0.085, -0.262, 0.03], dir: [-0.1, 0.13, 0.99], swing: 0.05 }, ready: { hand: [-0.05, -0.2, 0.08], dir: [0.1, 0.2, 0.97] }, guard: { hand: [0.07, -0.14, 0.16], dir: [0.62, 0.66, 0.3] }, tip: 1.5, butt: 0.85 },
  crossbow: { carry: { hand: [-0.03, -0.18, 0.13], dir: [0.45, -0.34, 0.85], swing: 0.012 }, ready: { hand: [-0.06, -0.15, 0.16], dir: [0.3, -0.1, 0.95] }, guard: { hand: [0.03, -0.11, 0.14], dir: [0.72, 0.5, 0.48] }, stow: { joint: 'Spine', at: [0, 0.52, -0.102], dir: [0.1, 0.995, 0], flat: [0, 0, -1], reach: [0.02, 0.06, -0.09] }, tip: 0.68, butt: 0.36, fore: 0.25 },
};
/** A spear at rest stands on its butt like a staff. */
export const STAFF = { hand: [-0.075, -0.16, 0.15] as V3, dir: [-0.05, 1, 0.02] as V3 };
export const LANTERN = { hand: [0.078, -0.175, 0.155] as V3 };
