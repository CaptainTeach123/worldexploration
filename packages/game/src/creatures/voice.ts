import type { StateTable } from '@nocturne/engine/ai/hfsm';
import { choose } from '@nocturne/engine/ai/utility';
import { clamp } from '@tln/shared/math';
import type { Beast, Prey } from './beast';

const CALLS: [string, string][] = [['voice_hello', 'Hello? Is someone there? Please. Over here!'], ['voice_lost', 'I’ve lost the road. I can see your light. Please, come this way.'],
  // It has been listening at the walls: these are the voices of people met in Gravehaven.
  ['voice_innkeep', 'There’s a fire here, and bread. Come and sit!'], ['voice_captain', 'Traveller! The caravan, I’ve found it. Hurry!'], ['voice_priest', 'The abbey is this way. You’ve missed the turning.'], ['voice_sister', 'Please. I can’t find my sister. She was just here.']];

function pickPrey(b: Beast): Prey | null {
  const open = b.w.prey.filter((p) => !p.safe && !p.down && Math.hypot(p.x - b.home.x, p.z - b.home.z) < b.home.radius);
  const id = choose(b, open.map((p) => ({ name: String(p.id), score: () => 0.3 + clamp(p.apart / 40) * 0.5 + (1 - p.hpFrac) * 0.2 - b.distTo(p) / 600 })), 0);
  return open.find((p) => String(p.id) === id) ?? null;
}

/** The Borrowed Voice: a mimic and lurker. It would rather be walked to than give chase. */
export const voice: StateTable<Beast> = {
  veil: { tick: (b) => (b.w.phase === 'day' ? 'gone' : undefined) },
  drift: { parent: 'veil',
    enter: (b) => { b.play('drift'); b.hidden = true; b.target = 0; b.timer = 25 + b.w.rng() * 50; },
    tick: (b, dt) => {
      if (!b.goal || b.moveTo(b.goal, 2.4, dt)) b.goal = b.roam(40);
      if (b.fsm.time < b.timer) return;
      const p = pickPrey(b);
      if (p && b.w.rng() < 0.35 + b.w.menace) { b.target = p.id; return 'lure'; }
      b.timer += 20;
    } },
  /** Stands among the trees in the shape of a traveller and calls. */
  lure: { parent: 'veil',
    enter: (b) => {
      const p = b.prey();
      if (!p) return;
      // Away from companions, off the road, in the direction the prey is not looking.
      for (let i = 0; i < 14; i++) {
        const a = p.yaw + Math.PI * 0.5 * (b.w.rng() < 0.5 ? 1 : -1) + (b.w.rng() - 0.5) * 1.4, r = 26 + b.w.rng() * 12, x = p.x + Math.sin(a) * r, z = p.z + Math.cos(a) * r;
        if (!b.w.obstacles.blocked(x, z, 0.6) && !b.w.sanctuary(x, z) && !b.w.wardAt(x, z)) { b.x = x; b.z = z; b.y = b.w.obstacles.ground(x, z); break; }
      }
      b.hidden = false; b.play('beckon'); b.timer = 1.5; b.drive = 0; b.speed = 0;
    },
    tick: (b, dt) => {
      const p = b.prey();
      if (!p || p.safe || p.down) return 'drift';
      const d = b.distTo(p);
      b.face(p, dt);
      if (b.fsm.time > b.timer) {
        b.timer = b.fsm.time + 15 + b.w.rng() * 15; b.drive += 1;
        // After a while it uses the name of someone the prey knows.
        const mates = b.w.prey.filter((q) => q.id !== p.id);
        if (b.drive >= 2 && mates.length) { const m = mates[Math.floor(b.w.rng() * mates.length)]; b.w.say(b, m.name, `${p.name}! Over here. I found something.`); b.w.sound('voice_hello', b.x, b.y + 1.6, b.z, 1); }
        else { const c = CALLS[Math.floor(b.w.rng() * CALLS.length)]; b.w.say(b, 'A traveller', c[1]); b.w.sound(c[0], b.x, b.y + 1.6, b.z, 1); }
      }
      const isolated = p.party === 1 ? d < 9 : d < 9 || (p.apart > 24 && d < 15);
      if (isolated && b.w.mayAttack()) return 'reveal';
      if (d > 75 || b.drive > 4) return 'drift';
    } },
  reveal: { parent: 'veil',
    enter: (b) => { b.play('reveal'); b.w.climax(); b.w.sound('voice_closer', b.x, b.y + 1.8, b.z, 1); },
    tick: (b, dt) => { const p = b.prey(); if (p) b.face(p, dt, 9); if (b.fsm.time > 1.7) { b.w.sound('shriek', b.x, b.y + 1.8, b.z, 1); return 'chase'; } } },
  chase: { parent: 'veil',
    enter: (b) => { b.play('chase'); b.flag = false; },
    tick: (b, dt) => {
      const p = b.prey();
      if (!p || p.safe || p.down || b.fsm.time > 14) return 'vanish';
      if (b.w.wardAt(p.x, p.z) && b.distTo(p) < 8) return 'balk';
      b.moveTo(p, 4.9, dt, 1.1, 8);
      if (b.distTo(p) < 1.9) return 'rend';
    } },
  rend: { parent: 'veil',
    enter: (b) => { b.play('rend'); b.flag = false; b.speed = 0; },
    tick: (b, dt) => {
      const p = b.prey();
      if (p && b.fsm.time < 0.35) b.face(p, dt, 9);
      if (!b.flag && b.fsm.time > 0.45) { b.flag = true; b.w.sound('flesh', b.x, b.y + 1.3, b.z, 0.7); b.w.strike(b, 2.5, 1.1, 24, { snuff: true }); b.drive += 2; }
      if (b.fsm.time > 1.15) return b.drive > 5 ? 'vanish' : 'chase';
    } },
  /** Halts at a ring of salt. */
  balk: { parent: 'veil', enter: (b) => { b.play('beckon'); b.speed = 0; b.w.sound('voice_closer', b.x, b.y + 1.8, b.z, 0.8); }, tick: (b, dt) => { const p = b.prey(); if (p) b.face(p, dt); if (!p || !b.w.wardAt(p.x, p.z)) return 'chase'; if (b.fsm.time > 9) return 'vanish'; } },
  /** A true voice strips its shape and leaves it open to harm. */
  bared: { enter: (b) => { b.hidden = false; b.play('bared'); b.speed = 0; b.w.sound('shriek', b.x, b.y + 1.8, b.z, 0.9); }, tick: (b) => (b.fsm.time > 5 ? 'vanish' : undefined) },
  vanish: { enter: (b) => { b.play('vanish'); b.speed = 0; }, tick: (b) => (b.fsm.time > 1 ? 'spent' : undefined) },
  spent: { parent: 'veil', enter: (b) => { b.hidden = true; b.target = 0; b.goal = null; }, tick: (b) => (b.fsm.time > 170 ? 'drift' : undefined) },
  gone: { enter: (b) => { b.play('vanish'); }, tick: (b) => { if (b.fsm.time > 1) { b.hidden = true; b.asleep = true; } } },
};
