import type { StateTable } from '@nocturne/engine/ai/hfsm';
import { choose } from '@nocturne/engine/ai/utility';
import { clamp } from '@tln/shared/math';
import type { Beast, Prey } from './beast';

/** Rises while the hunted player looks weak, and falls while they look dangerous. */
function nerveRate(b: Beast, p: Prey): number {
  const alone = p.party === 1 ? 0.45 : clamp((p.apart - 8) / 18);
  let r = 0.012 + alone * 0.05 + (1 - p.hpFrac) * 0.05 + (p.speed > 4.5 ? 0.02 : 0);
  if (p.light > 0.5) r *= 0.45;
  if (b.w.fireNear(p.x, p.z, 11)) r = -0.05;
  else if (p.party > 1 && p.apart < 7) r = -0.012;
  return r * (r > 0 ? 0.4 + b.w.menace : 1);
}

/** The Hollow Hound: a stalker. It chooses the isolated, waits, commits once, then melts away. */
export const hound: StateTable<Beast> = {
  /** Shared parent: dawn and loss of prey override everything else. */
  wild: { tick: (b) => {
    if (b.w.phase === 'day') return 'fade';
    const p = b.prey();
    if (b.target && (!p || p.safe || p.down)) { b.target = 0; return 'prowl'; }
  } },
  prowl: { parent: 'wild',
    enter: (b) => { b.play('walk'); b.goal = null; b.timer = 0; b.drive = Math.min(b.drive, 0.3); },
    tick: (b, dt) => {
      if (!b.goal || b.moveTo(b.goal, 3.1, dt) || b.fsm.time > b.timer) { b.goal = b.roam(40); b.timer = b.fsm.time + 14; }
      b.sense(dt);
      const m = b.mem.best();
      if (m && m.awareness > 0.35) { b.target = m.id; return 'stalk'; }
      if (m && m.awareness > 0.12) b.goal = { x: m.x, z: m.z };
    } },
  stalk: { parent: 'wild',
    enter: (b) => { b.timer = 0; if (!b.flag) { b.flag = true; b.w.sound('howl', b.x, b.y + 1, b.z, 1); } },
    tick: (b, dt) => {
      b.sense(dt);
      const p = b.prey();
      if (!p) return 'prowl';
      const m = b.mem.seen.get(p.id), d = b.distTo(p);
      if (!m || (d > 95 && b.w.now - m.t > 14)) { b.target = 0; b.flag = false; return 'prowl'; }
      b.drive = clamp(b.drive + nerveRate(b, p) * dt);
      b.timer -= dt;
      const pick = choose(b, [
        { name: 'freeze', score: () => (b.watchedBy(p) && d < 30 ? 0.7 : 0) },
        { name: 'close', score: () => clamp((d - 24) / 20) },
        { name: 'back', score: () => clamp((15 - d) / 6) },
        { name: 'shadow', score: () => 0.35 },
      ]);
      if (pick === 'freeze') { b.play('stare'); b.speed = 0; b.face(p, dt); if (b.timer < 0) { b.timer = 9 + b.w.rng() * 9; b.w.sound('growl', b.x, b.y + 0.8, b.z, 0.5); } }
      else {
        // Shadow the prey from behind and to one side.
        const side = (b.id % 2 ? 1 : -1) * 0.7, a = p.yaw + Math.PI + side, r = pick === 'close' ? 18 : pick === 'back' ? 26 : 20;
        b.play('walk');
        b.moveTo({ x: p.x + Math.sin(a) * r, z: p.z + Math.cos(a) * r }, pick === 'close' ? 5.2 : Math.max(2.2, Math.min(p.speed + 0.4, 5.6)), dt, 1.5);
        if (b.speed < 0.2) { b.play('stare'); b.face(p, dt); }
      }
      if (b.drive >= 1 && d < 34 && b.w.mayAttack()) return 'charge';
    } },
  charge: { parent: 'wild',
    enter: (b) => { b.play('run'); b.w.climax(); b.w.sound('growl', b.x, b.y + 0.8, b.z, 1); },
    tick: (b, dt) => {
      const p = b.prey();
      if (!p) return 'prowl';
      const f = b.w.fireNear(b.x, b.z, 6);
      if (f || b.fsm.time > 9) return 'retreat';
      b.moveTo(p, 7.6, dt, 1.7, 9);
      if (b.distTo(p) < 2.6 && b.facing(p) < 0.7) return 'bite';
    } },
  bite: { parent: 'wild',
    enter: (b) => { b.play('bite'); b.flag = false; b.speed = 0; },
    tick: (b, dt) => {
      const p = b.prey(), t = b.fsm.time;
      // Keeps pace while it gathers itself, so that walking on is no defence. A dodge still is.
      if (p && t < 0.3) { b.face(p, dt, 8); if (b.distTo(p) > 1.5) b.moveTo(p, Math.min(5, 2 + p.speed), dt, 1.4, 8); }
      if (t > 0.3 && t < 0.5) b.moveTo({ x: b.x + Math.sin(b.yaw) * 3, z: b.z + Math.cos(b.yaw) * 3 }, 6.5, dt, 0);
      if (!b.flag && t > 0.38) { b.flag = true; b.w.sound('bite', b.x, b.y + 0.8, b.z, 1); if (b.w.strike(b, 2.3, 0.9, 20) < 0) return 'reel'; }
      if (t > 0.95) { b.drive -= 0.28; return b.drive > 0.35 && b.w.rng() < 0.65 ? 'circle' : 'retreat'; }
    } },
  circle: { parent: 'wild',
    enter: (b) => { b.play('walk'); b.timer = 1.1 + b.w.rng() * 1.3; },
    tick: (b, dt) => {
      const p = b.prey();
      if (!p) return 'prowl';
      const a = Math.atan2(b.x - p.x, b.z - p.z) + (b.id % 2 ? 0.5 : -0.5);
      b.moveTo({ x: p.x + Math.sin(a) * 5, z: p.z + Math.cos(a) * 5 }, 3.8, dt, 0.4);
      if (b.fsm.time > b.timer) return 'charge';
    } },
  reel: { enter: (b) => { b.play('reel'); b.speed = 0; b.drive -= 0.3; }, tick: (b) => (b.fsm.time > 1.3 ? (b.drive > 0.4 ? 'circle' : 'retreat') : undefined) },
  retreat: { parent: 'wild',
    enter: (b) => { b.play('run'); b.drive = Math.min(b.drive, 0.35); },
    tick: (b, dt) => {
      const p = b.prey(), a = p ? Math.atan2(b.x - p.x, b.z - p.z) : b.yaw;
      b.moveTo({ x: b.x + Math.sin(a) * 12, z: b.z + Math.cos(a) * 12 }, 7, dt, 0.5);
      if (b.fsm.time > 5) return b.hp < b.def.hp * 0.35 ? 'fade' : 'stalk';
    } },
  fade: { enter: (b) => { b.play('run'); b.target = 0; b.flag = false; },
    tick: (b, dt) => { b.moveTo({ x: b.home.x, z: b.home.z }, 6.5, dt, 4); if (b.fsm.time > 7) { b.asleep = true; b.hidden = true; } } },
};
