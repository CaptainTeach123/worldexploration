import { HUNGER, MOVE, SIM, STAMINA } from '@tln/shared/config';
import { clamp, dampAngle } from '@tln/shared/math';
import { BTN, type ClassId, type InputCmd, type WeaponId } from '@tln/shared/protocol';
import { attackFor, attackLength, WEAPONS } from '../combat/weapons';

/** Everything the predicted character step reads and writes. Must remain a flat, copyable object. */
export interface Body {
  x: number; y: number; z: number;
  vx: number; vy: number; vz: number;
  st: number; stDelay: number;
  act: string; actT: number;
  dirX: number; dirZ: number;
  yaw: number;
  grounded: boolean;
  prevBtn: number;
  weapon: WeaponId;
  /** Set by the server and copied to the client, so that both step the same way. */
  cls: ClassId; hungry: boolean;
}
export type MoveFn = (b: Body, dx: number, dy: number, dz: number) => boolean;
export const copyBody = (b: Body): Body => ({ ...b });
export const newBody = (x: number, y: number, z: number, yaw: number): Body => ({ x, y, z, vx: 0, vy: 0, vz: 0, st: STAMINA.max, stDelay: 0, act: 'move', actT: 0, dirX: 0, dirZ: 1, yaw, grounded: true, prevBtn: 0, weapon: 'sword', cls: 'soldier', hungry: false });

export const isBusy = (act: string): boolean => act !== 'move' && act !== 'block';

/**
 * One fixed step of a player. Runs identically on the server and in client prediction,
 * so it may depend only on the body, the command and static collision.
 */
export function stepBody(b: Body, c: InputCmd, move: MoveFn): void {
  const dt = SIM.dt, press = c.btn & ~b.prevBtn;
  b.prevBtn = c.btn;
  b.actT += dt;
  let mx = c.mx, mz = c.mz;
  const l = Math.hypot(mx, mz);
  if (l > 1) { mx /= l; mz /= l; }
  const moving = l > 0.05;

  b.stDelay = Math.max(0, b.stDelay - dt);
  if (b.stDelay === 0) b.st = Math.min(STAMINA.max, b.st + STAMINA.regen * (b.act === 'block' ? 0.4 : 1) * (b.hungry ? HUNGER.weakRegen : 1) * dt);
  const spend = (n: number): boolean => { if (b.st < Math.min(n, 8)) return false; b.st = Math.max(0, b.st - n); b.stDelay = STAMINA.regenDelay; return true; };
  /** A soldier wastes less effort in each stroke. */
  const effort = b.cls === 'soldier' ? 0.8 : 1;
  const to = (act: string): void => { b.act = act; b.actT = 0; };

  // Finish the current action.
  const atk = attackFor(b.weapon, b.act);
  if (atk) {
    const chain = b.act === 'light1' && b.actT > atk.windup + atk.active + atk.recover * 0.45;
    if (chain && press & BTN.light && spend(WEAPONS[b.weapon].light[1].stamina * effort)) { to('light2'); b.yaw = c.yaw; } else if (b.actT >= attackLength(atk)) to('move');
  } else if (b.act === 'dodge' && b.actT >= MOVE.dodgeTime) to('move');
  else if (b.act === 'stagger' && b.actT >= 0.45) to('move');

  if (b.act === 'move' || b.act === 'block') {
    if (press & BTN.dodge && b.grounded && spend(STAMINA.dodge)) {
      if (moving) { b.dirX = mx / Math.max(l, 1e-4); b.dirZ = mz / Math.max(l, 1e-4); const n = Math.hypot(b.dirX, b.dirZ); b.dirX /= n; b.dirZ /= n; } else { b.dirX = -Math.sin(b.yaw); b.dirZ = -Math.cos(b.yaw); }
      to('dodge');
    } else if (press & BTN.heavy && b.grounded && spend(WEAPONS[b.weapon].heavy.stamina * effort)) { to('heavy'); b.yaw = c.yaw; } else if (press & BTN.light && b.grounded && spend(WEAPONS[b.weapon].light[0].stamina * effort)) { to('light1'); b.yaw = c.yaw; } else if (c.btn & BTN.block) { if (b.act !== 'block') to('block'); } else if (b.act === 'block') to('move');
  }

  let speed = 0;
  if (b.act === 'move') {
    const sprint = (c.btn & BTN.sprint) !== 0 && moving && b.st > 1 && !(c.btn & BTN.crouch);
    speed = c.btn & BTN.crouch ? MOVE.crouch : sprint ? MOVE.sprint : c.btn & BTN.walk ? MOVE.walk : MOVE.travel;
    if (sprint) { b.st = Math.max(0, b.st - STAMINA.sprint * dt); b.stDelay = Math.max(b.stDelay, 0.25); }
    if (moving) b.yaw = dampAngle(b.yaw, Math.atan2(mx, mz), 11, dt);
  } else if (b.act === 'block') { speed = MOVE.block; b.yaw = dampAngle(b.yaw, c.yaw, 16, dt); }

  let tx = mx * speed, tz = mz * speed, accel = b.grounded ? MOVE.accel : 3;
  if (b.act === 'dodge') { const k = 1 - clamp(b.actT / MOVE.dodgeTime) * 0.7; tx = b.dirX * MOVE.dodge * k; tz = b.dirZ * MOVE.dodge * k; accel = 60; } else if (atk && b.act !== 'move') {
    const drive = b.actT > atk.windup * 0.55 && b.actT < atk.windup + atk.active ? atk.lunge * 2.1 : 0;
    tx = Math.sin(b.yaw) * drive; tz = Math.cos(b.yaw) * drive;
  } else if (b.act === 'down' || b.act === 'dead') { tx = tz = 0; }
  const k = 1 - Math.exp(-accel * dt);
  b.vx += (tx - b.vx) * k; b.vz += (tz - b.vz) * k;

  if (b.grounded) {
    b.vy = -1.5;
    if (press & BTN.jump && b.act === 'move' && spend(STAMINA.jump)) { b.vy = MOVE.jump; b.grounded = false; }
  } else b.vy = Math.max(-30, b.vy - MOVE.gravity * dt);

  const y0 = b.y, g = move(b, b.vx * dt, b.vy * dt, b.vz * dt);
  if (b.vy > 0) { b.grounded = false; if (b.y - y0 < b.vy * dt * 0.3) b.vy = 0; } else b.grounded = g;
}
