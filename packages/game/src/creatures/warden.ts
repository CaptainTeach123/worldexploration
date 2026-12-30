import type { StateTable } from '@nocturne/engine/ai/hfsm';
import { clamp } from '@tln/shared/math';
import type { Beast, Prey } from './beast';

const trespasser = (b: Beast): Prey | null => {
  let best: Prey | null = null, bd = Infinity;
  for (const p of b.w.prey) { const d = b.distTo(p); if (!p.safe && !p.down && d < bd && Math.hypot(p.x - b.home.x, p.z - b.home.z) < b.home.radius) { best = p; bd = d; } }
  return best;
};

/**
 * The Wychwood Warden: a territorial guardian. `drive` is anger, raised by fire, felled wood and loud
 * trespass within its ground (see GameServer.offend). It never hunts anyone beyond its border.
 */
export const warden: StateTable<Beast> = {
  rule: { tick: (b, dt) => {
    if (b.w.phase === 'day') return 'rooted';
    const f = b.w.fireNear(b.x, b.z, 60);
    if (f && Math.hypot(f.x - b.home.x, f.z - b.home.z) < b.home.radius) b.drive = clamp(b.drive + dt * 0.035);
  } },
  rooted: { parent: 'rule',
    enter: (b) => { b.play('rooted'); b.speed = 0; b.target = 0; },
    tick: (b, dt) => {
      if (b.w.phase === 'day') { b.drive = Math.max(0, b.drive - dt * 0.004); return; }
      const p = trespasser(b);
      if (p) b.drive = clamp(b.drive + dt * (p.speed > 4.5 ? 0.006 : 0.0015) * b.w.menace);
      else b.drive = Math.max(0, b.drive - dt * 0.01);
      if (p && b.drive > 0.35 && b.distTo(p) < 70) { b.target = p.id; return 'watch'; }
    } },
  watch: { parent: 'rule',
    enter: (b) => { b.play('watch'); b.w.sound('groan', b.x, b.y + 4, b.z, 1); },
    tick: (b, dt) => {
      const p = trespasser(b);
      if (!p) return 'rooted';
      b.target = p.id; b.speed = 0; b.face(p, dt, 1.2);
      b.drive = clamp(b.drive + dt * (p.speed < 0.3 ? -0.03 : 0.012));
      if (b.drive < 0.2) return 'rooted';
      if (b.drive > 0.6 && b.fsm.time > 3) return 'walk';
    } },
  walk: { parent: 'rule',
    enter: (b) => { b.play('walk'); b.timer = 0; b.w.climax(); },
    tick: (b, dt) => {
      const p = trespasser(b);
      if (!p) { b.drive -= dt * 0.08; return b.drive < 0.3 ? 'rooted' : undefined; }
      b.target = p.id; b.drive = Math.max(0, b.drive - dt * 0.006);
      if (b.drive < 0.25) return 'watch';
      b.moveTo(p, 2.7, dt, 3, 1.8);
      b.timer += b.speed * dt;
      if (b.timer > 2.6) { b.timer = 0; b.w.sound('stomp', b.x, b.y, b.z, 1); }
      if (b.distTo(p) < 5 && b.facing(p) < 0.6) return 'slam';
    } },
  slam: {
    enter: (b) => { b.play('slam'); b.flag = false; b.speed = 0; },
    tick: (b, dt) => {
      const p = b.prey();
      if (p && b.fsm.time < 0.7) b.face(p, dt, 2);
      if (!b.flag && b.fsm.time > 1.15) { b.flag = true; b.w.sound('stomp', b.x, b.y, b.z, 1.6); b.w.strike(b, 5.6, 0.9, 52, { blockable: false }); }
      if (b.fsm.time > 2.3) return 'walk';
    } },
  appeased: { enter: (b) => { b.play('bow'); b.drive = 0; b.target = 0; b.speed = 0; b.w.sound('groan', b.x, b.y + 4, b.z, 0.5); }, tick: (b) => (b.fsm.time > 150 || b.w.phase === 'day' ? 'rooted' : undefined) },
};
