import { describe, expect, it } from 'vitest';
import * as THREE from 'three/webgpu';
import { measureStride, type FootTrack } from '@nocturne/engine/animation/clip';
import { attackFor, attackLength, WEAPONS } from '@tln/game/combat/weapons';
import { landing, rowAt } from '../../apps/client/src/characters/strikes';
import { GRIPS } from '../../apps/client/src/characters/gear';
import { Hound } from '../../apps/client/src/characters/hound';
import { Playback } from '../../apps/client/src/session';
import { at, humanoid, library } from './rig';
import { join, makeServer, run } from './harness';

/** Walk one character over the ground and collect its feet as drawn. */
async function walk(model: 'hunter' | 'guard' | 'townsman' | 'townswoman' | 'warden', speed: number, o: { ground?: (x: number, z: number) => number; act?: string; dir?: number } = {}): Promise<{ slide: number; low: number }> {
  const h = await humanoid(model), dt = 1 / 60, yaw = 0.7, ground = o.ground ?? (() => 0), way = yaw + (o.dir ?? 0), vx = Math.sin(way) * speed, vz = Math.cos(way) * speed; let x = 0, z = 0, sum = 0, n = 0, low = 9, last: { p: THREE.Vector3[]; on: boolean[] } | null = null;
  for (let i = 0; i < 300; i++) {
    x += vx * dt; z += vz * dt; const y = ground(x, z); h.update({ x, y, z, yaw, speed, vx, vz, act: o.act ?? 'move', actT: i * dt, lantern: false, weapon: 'sword' }, dt, ground);
    if (i < 60) continue;
    const p = [at(h, 'LeftToeBase'), at(h, 'RightToeBase')], on = h.feet.feet.map((f) => f.planted);
    for (const k of [0, 1]) { const f = h.feet.feet[k], s = Math.sin(yaw), c = Math.cos(yaw); low = Math.min(low, y + h.feet.sole(k) - ground(x + f.tx * c + f.tz * s, z - f.tx * s + f.tz * c)); if (last?.on[k] && on[k]) { sum += Math.hypot(p[k].x - last.p[k].x, p[k].z - last.p[k].z) / dt; n++; } }
    last = { p, on };
  }
  expect(n).toBeGreaterThan(40);
  return { slide: sum / n, low };
}

describe('stride', () => {
  it('is measured from planted feet, not from feet in flight', () => {
    // A synthetic run: each foot stands for a quarter of the cycle, moving back at 2, and swings high and fast between.
    const foot = (off: number): FootTrack => { const toe: [number, number, number][] = [], ankle: [number, number, number][] = []; for (let i = 0; i <= 40; i++) { const p = (i / 40 + off) % 1, up = p < 0.25 ? 0 : 0.3 * Math.sin(((p - 0.25) / 0.75) * Math.PI) + 0.03, z = p < 0.25 ? 0.5 - (p / 0.25) * 1 : -0.5 + ((p - 0.25) / 0.75); toe.push([0, up, z]); ankle.push([0, up + 0.1, z - 0.1]); } return { toe, ankle }; };
    const g = measureStride(foot(0), foot(0.5), 20, true, true); // 40 frames at 20 Hz: a stance lasts half a second.
    expect(g.speed).toBeCloseTo(2, 1); expect(g.heading).toBeCloseTo(0, 2); expect(g.lOff).toBeCloseTo(0.25, 1); expect(g.rOn).toBeCloseTo(0.5, 1);
  });
  it('gives every gait of the library a left step first and a right step half a cycle later', () => {
    for (const n of ['walk', 'walkw', 'stride', 'jog', 'sprint', 'crouch', 'guardf', 'guardb', 'orc']) { const g = library.get(n).gait!; expect(g.speed, n).toBeGreaterThan(0.2); expect(g.lOff, n).toBeGreaterThan(0.1); expect(Math.abs(g.rOn - 0.5), n).toBeLessThan(0.13); }
    expect(library.get('jog').gait!.speed).toBeGreaterThan(library.get('stride').gait!.speed);
  });
});

describe('feet', () => {
  it('stand still while planted, at every speed', async () => {
    for (const m of ['hunter', 'townsman', 'townswoman', 'guard'] as const) for (const v of [1.05, 1.7, 3.4, 5.7]) { const r = await walk(m, v); expect(r.slide, `${m} at ${v}`).toBeLessThan(0.25); expect(r.low, `${m} at ${v}`).toBeGreaterThan(-0.02); }
    expect((await walk('warden', 2.2)).slide).toBeLessThan(0.25);
  });
  it('stand still when guarding in any direction', async () => { for (const dir of [0, 1.57, -1.57, 2.4, Math.PI]) expect((await walk('guard', 1.5, { act: 'block', dir })).slide, `${dir}`).toBeLessThan(0.25); });
  it('stay out of the ground on a slope', async () => { const r = await walk('hunter', 3.4, { ground: (x, z) => 0.3 * x + 0.1 * z }); expect(r.low).toBeGreaterThan(-0.06); expect(r.slide).toBeLessThan(0.25); });
  it('do not drag the body down after a slow frame, or when detail comes and goes', async () => {
    const h = await humanoid('townsman'), s = { x: 0, y: 0, z: 0, yaw: 0, speed: 1.05, act: 'move', actT: 0, lantern: false, lod: 0 }; let low = 9;
    for (let i = 0; i < 600; i++) { const gap = i % 150 === 149; s.z += gap ? 1.3 : 1.05 / 60; s.speed = i % 300 > 200 ? 0 : 1.05; if (!s.speed && !gap) s.z -= 1.05 / 60; s.lod = i % 90 > 60 ? 1 : 0; h.update(s, gap ? 0.1 : 1 / 60, () => 0); low = Math.min(low, h.rig.P[1] / h.rig.hipHeight); }
    expect(low).toBeGreaterThan(0.8);
  });
  it('step round when a standing body turns', async () => {
    const h = await humanoid('townsman'); let steps = 0, was = true; const s = { x: 0, y: 0, z: 0, yaw: 0, speed: 0, act: 'move', actT: 0, lantern: false };
    for (let i = 0; i < 180; i++) { s.yaw = Math.min(2.4, i * 0.03); h.update(s, 1 / 60, () => 0); const down = h.feet.feet.every((f) => f.t >= 1); if (was && !down) steps++; was = down; }
    expect(steps).toBeGreaterThan(2); expect(h.feet.feet.every((f) => Math.abs(f.ly) < 0.45)).toBe(true);
  });
});

describe('hound', () => {
  it('plants its paws at a walk, a trot and a gallop, uphill as well', async () => {
    for (const v of [1.2, 2.6, 7]) {
      const h = new Hound(new THREE.Mesh(new THREE.BoxGeometry(0.4, 1.2, 1.4, 4, 4, 4), new THREE.MeshBasicMaterial())), dt = 1 / 60, up = (_x: number, z: number): number => z * 0.15; let z = 0, n = 0, worst = 0, high = 0; const P = [0, 1, 2, 3].map(() => new THREE.Vector3()), was = [false, false, false, false];
      for (let i = 0; i < 240; i++) {
        z += v * dt; h.update({ x: 0, y: up(0, z), z, yaw: 0, speed: v, act: 'run', actT: i * dt, lantern: false }, dt, up);
        h.legs.forEach((l, k) => { const p = new THREE.Vector3().setFromMatrixPosition(h.rig.bones[l.paw].matrixWorld); if (i > 60 && l.down && was[k]) { n++; worst += p.distanceTo(P[k]) / dt; high = Math.max(high, Math.abs(p.y - up(0, p.z) - 0.026)); } P[k].copy(p); was[k] = l.down; });
      }
      expect(n).toBeGreaterThan(100); expect(worst / n, `at ${v}`).toBeLessThan(0.25); expect(high, `at ${v}`).toBeLessThan(0.09);
    }
  });
});

describe('playback', () => {
  it('advances evenly although snapshots arrive unevenly and the server falls behind', () => {
    const p = new Playback(140); let server = 0, last = NaN, worst = 0, ahead = -Infinity;
    for (let now = 0; now < 20000; now += 33) {
      // The server loses a fifth of its time, and snapshots come up to 40 ms late.
      const time = now * 0.8; if (time - server > 67) { server += 67 * Math.floor((time - server) / 67); p.arrived(server, now + ((now * 7919) % 40)); }
      const t = p.advance(now); if (now > 3000) { worst = Math.max(worst, Math.abs(t - last - 33 * 0.8)); ahead = Math.max(ahead, t - server); } last = t;
    }
    expect(worst).toBeLessThan(12); expect(ahead).toBeLessThan(100);
  });
});

describe('poses', () => {
  it('never jump between frames, whatever the change', async () => {
    const h = await humanoid('guard'), dt = 1 / 60, s = { x: 0, y: 0, z: 0, yaw: 0, speed: 0, act: 'move', actT: 0, lantern: true, weapon: 'sword' as const };
    const plan: [string, number, number][] = [['move', 0, 0.8], ['move', 3.4, 1], ['light1', 0.4, 0.59], ['light2', 0.2, 0.62], ['move', 0, 0.5], ['block', 1.5, 0.8], ['stagger', 0, 0.45], ['move', 5.7, 1], ['dodge', 7, 0.42], ['move', 3.4, 0.6], ['heavy', 0, 1.18], ['move', 0, 1]];
    let last: THREE.Vector3[] | null = null, worst = 0, where = '';
    for (const [act, speed, len] of plan) for (let t = 0; t < len; t += dt) {
      s.act = act; s.actT = t; s.speed = speed; s.z += speed * dt; h.update(s, dt, () => 0);
      const p = ['Head', 'LeftHand', 'LeftLeg', 'RightLeg', 'Hips'].map((j) => at(h, j).sub(new THREE.Vector3(0, 0, s.z)));
      if (last) p.forEach((q, i) => { // A whole roll in six tenths of a second is fast, and is meant to be.
        const v = q.distanceTo(last![i]) / dt / (act === 'dodge' ? 1.6 : 1); if (v > worst) { worst = v; where = `${act} ${t.toFixed(2)} ${i}`; } }); last = p;
    }
    expect(worst, where).toBeLessThan(18);
  });
  it('keep blades out of the body that swings them, and out of the ground', async () => {
    const seg = (p: THREE.Vector3, q: THREE.Vector3, a: THREE.Vector3, b: THREE.Vector3): number => { const l = new THREE.Line3(a, b), o = new THREE.Vector3(); let m = 9; for (let i = 0; i <= 10; i++) { const c = p.clone().lerp(q, i / 10); m = Math.min(m, l.closestPointToPoint(c, true, o).distanceTo(c)); } return m; };
    for (const weapon of ['sword', 'knife', 'axe', 'spear'] as const) for (const act of ['light1', 'light2', 'heavy', 'block', 'dodge', 'move'] as const) {
      const h = await humanoid('guard'), len = act === 'dodge' ? 0.42 : attackFor(weapon, act) ? attackLength(attackFor(weapon, act)!) : 0.8, s = { x: 0, y: 0, z: 0, yaw: 0, speed: 0, act: 'move' as string, actT: 0, lantern: false, weapon, alert: true }, P = (j: string): THREE.Vector3 => new THREE.Vector3().fromArray(h.rig.P, h.rig.index[j] * 3);
      for (let t = -0.6; t < len + 0.5; t += 1 / 60) {
        const on = t >= 0 && t < len; s.act = on ? act : 'move'; s.actT = on ? t : 0; s.speed = act === 'move' ? 3.4 : on && act === 'dodge' ? 7 : 0; s.z += s.speed / 60; h.update(s, 1 / 60, () => 0); if (t < -0.3) continue;
        const it = (h as unknown as { held: Map<string, THREE.Object3D> }).held.get(weapon)!, Y = new THREE.Vector3(0, 1, 0).applyQuaternion(it.quaternion), a = it.position.clone().addScaledVector(Y, 0.12), b = it.position.clone().addScaledVector(Y, GRIPS[weapon].tip), at = `${weapon} ${act} ${t.toFixed(2)}`;
        expect(b.y, at).toBeGreaterThan(-0.05); expect(seg(a, b, P('Hips').lerp(P('neck'), 0.1), P('Hips').lerp(P('neck'), 0.85)), at).toBeGreaterThan(0.1); expect(seg(a, b, P('Head'), P('Head').add(new THREE.Vector3(0, 0.1, 0))), at).toBeGreaterThan(0.06);
      }
    }
  });
  it('land a strike inside the window in which the server counts it', () => {
    for (const [id, w] of Object.entries(WEAPONS)) for (const a of [...w.light, w.heavy]) { const k = (t: number): number => rowAt(t, landing(a), attackLength(a)); expect(k(0), id).toBe(0); expect(k(a.windup), id).toBeLessThan(3); expect(k(a.windup), id).toBeGreaterThan(1.25); expect(k(a.windup + a.active), id).toBeGreaterThan(3); }
  });
});

describe('townsfolk', () => {
  it('advance evenly from one snapshot to the next, and never stand in walls or in one another', async () => {
    const s = await makeServer({ seed: 5 }), a = await join(s, 'Ann'); await run(s, 0.2);
    type P = { x: number; z: number; v: number; yaw: number }; const last = new Map<number, P>(); let moved = 0, worst = 0, tick = 0, turn = 0, close = 9;
    await run(s, 90, () => {
      if (a.snap.tick === tick) return; const dt = (a.snap.tick - tick) / 30; tick = a.snap.tick; if (dt > 0.1) { last.clear(); return; }
      const folk = a.snap.ents.filter((e) => e.k === 'npc');
      for (const e of folk) {
        const p = last.get(e.id), v = p ? Math.hypot(e.x - p.x, e.z - p.z) / dt : 0; if (p && Math.hypot(e.x - a.snap.self.x, e.z - a.snap.self.z) < 100) { if (v > 0.5) moved++; if (p.v >= 0) worst = Math.max(worst, Math.abs(v - p.v)); turn = Math.max(turn, Math.abs(Math.atan2(Math.sin(e.yaw - p.yaw), Math.cos(e.yaw - p.yaw))) / dt); }
        last.set(e.id, { x: e.x, z: e.z, v: p ? v : -1, yaw: e.yaw });
      }
      if (tick > 300) folk.forEach((e, i) => folk.slice(i + 1).forEach((f) => { close = Math.min(close, Math.hypot(e.x - f.x, e.z - f.z)); }));
    });
    expect(moved).toBeGreaterThan(500); expect(worst).toBeLessThan(0.3); expect(turn).toBeLessThan(3); expect(close).toBeGreaterThan(0.5);
  });
});
