import type { WeaponId } from '@tln/shared/protocol';

/** One attack. Times are in seconds. The client's animation curves are driven by the same numbers. */
export interface Attack { windup: number; active: number; recover: number; dmg: number; reach: number; /** Half-angle of the arc in radians. */ arc: number; lunge: number; stagger: number; stamina: number }
export interface Weapon { id: WeaponId; name: string; price: number; /** Silvered or blessed weapons hurt what iron cannot. */ light: [Attack, Attack]; heavy: Attack; blockMul: number; ranged?: boolean; blurb: string }

const a = (windup: number, active: number, recover: number, dmg: number, reach: number, arc: number, lunge: number, stagger: number, stamina: number): Attack => ({ windup, active, recover, dmg, reach, arc, lunge, stagger, stamina });

export const WEAPONS: Record<WeaponId, Weapon> = {
  sword: { id: 'sword', name: 'Arming sword', price: 0, light: [a(0.2, 0.13, 0.26, 16, 2.3, 1.0, 1.5, 0.3, 15), a(0.17, 0.13, 0.32, 18, 2.3, 1.1, 1.5, 0.35, 15)], heavy: a(0.52, 0.16, 0.5, 38, 2.6, 0.75, 2.2, 1, 32), blockMul: 0.25, blurb: 'Balanced. Its guard turns most blows.' },
  spear: { id: 'spear', name: 'Boar spear', price: 40, light: [a(0.24, 0.1, 0.3, 17, 3.4, 0.3, 1.0, 0.45, 14), a(0.2, 0.1, 0.36, 19, 3.5, 0.3, 1.2, 0.45, 14)], heavy: a(0.6, 0.14, 0.55, 40, 4.0, 0.28, 3.4, 1.4, 34), blockMul: 0.45, blurb: 'Keeps the thing you fear at arm’s length.' },
  axe: { id: 'axe', name: 'Woodsman’s axe', price: 45, light: [a(0.32, 0.14, 0.36, 25, 2.1, 0.9, 1.3, 0.6, 20), a(0.3, 0.14, 0.42, 27, 2.1, 0.9, 1.3, 0.6, 20)], heavy: a(0.72, 0.18, 0.62, 58, 2.3, 0.6, 1.8, 1.6, 40), blockMul: 0.5, blurb: 'Slow, and hated by all that grows.' },
  crossbow: { id: 'crossbow', name: 'Crossbow', price: 60, light: [a(0.35, 0.05, 1.1, 34, 45, 0.05, 0, 0.8, 12), a(0.35, 0.05, 1.1, 34, 45, 0.05, 0, 0.8, 12)], heavy: a(0.7, 0.05, 1.2, 48, 55, 0.05, 0, 1.2, 20), blockMul: 0.8, ranged: true, blurb: 'One answer, then a long silence.' },
  knife: { id: 'knife', name: 'Long knife', price: 12, light: [a(0.13, 0.1, 0.19, 11, 1.8, 0.9, 1.3, 0.2, 9), a(0.12, 0.1, 0.24, 13, 1.8, 0.9, 1.4, 0.25, 9)], heavy: a(0.38, 0.13, 0.4, 29, 2.0, 0.5, 2.6, 0.7, 24), blockMul: 0.65, blurb: 'Quick, and closer than you would like.' },
};
export const attackFor = (w: WeaponId, act: string): Attack | null => act === 'light1' ? WEAPONS[w].light[0] : act === 'light2' ? WEAPONS[w].light[1] : act === 'heavy' ? WEAPONS[w].heavy : null;
export const attackLength = (a2: Attack): number => a2.windup + a2.active + a2.recover;
