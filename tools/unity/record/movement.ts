import { SIM } from '@tln/shared/config';
import { makeRng, range } from '@tln/shared/math';
import { BTN, type ClassId, type WeaponId } from '@tln/shared/protocol';
import { CollisionWorld } from '@tln/game/sim/collision';
import { newBody, stepBody } from '@tln/game/sim/movement';
import { Obstacles } from '@tln/game/sim/obstacles';
import type { WorldMap } from '@tln/game/world/worldMap';
import { write } from './write';

/** [ticks, move x, move z, aim, buttons] */
type Leg = [n: number, mx: number, mz: number, yaw: number, btn: number];
interface Case { name: string; x: number; z: number; weapon?: WeaponId; cls?: ClassId; hungry?: boolean; legs: Leg[] }

const SAMPLE = 5;

/** Walks bodies through the real physics (Rapier) and keeps their positions. */
export function recordMovement(map: WorldMap): void {
  const { road, bridge, abbey } = map.terrain, r = makeRng(4), o = new Obstacles(map), dir = (a: number): [number, number] => [Math.sin(a), Math.cos(a)];
  const at = (id: string): { x: number; z: number } => map.pois.find((p) => p.id === id)!, along = Math.sin(bridge.yaw), across = Math.cos(bridge.yaw);
  const cases: Case[] = [
    { name: 'every action on flat ground', x: 0, z: -70, legs: [[20, 0, -1, 3, 0], [20, 0, -1, 3, BTN.sprint], [30, 0.6, 0.6, 1, BTN.crouch], [20, 1, 0, 1, BTN.block], [30, 0, 0, 3, BTN.dodge], [30, -1, 0, 3, 0], [20, -1, 0, 3, BTN.dodge], [40, 0, 0, 2, 0], [12, 0, 0, 2, BTN.light], [8, 0, 0, 2, 0], [40, 0, 0, 2.4, BTN.light], [60, 0, 0, 0.5, BTN.heavy], [30, 0, 1, 0, BTN.walk]] },
    { name: 'a hungry farmer with an axe', x: 0, z: -70, weapon: 'axe', cls: 'farmer', hungry: true, legs: [[60, 0, -1, 3, BTN.sprint], [50, 0, 0, 3, BTN.heavy], [60, 0, 1, 0, BTN.sprint], [40, 0, 0, 1, BTN.light], [60, 0, 0, 0, 0]] },
    { name: 'jumping on the spot and running', x: 0, z: -70, legs: [[30, 0, 0, 0, BTN.jump], [5, 0, 0, 0, 0], [45, 0, -1, 0, BTN.jump | BTN.sprint], [5, 0, -1, 0, BTN.sprint], [30, 0, -1, 0, BTN.jump | BTN.sprint]] },
    { name: 'into a street front at a slant', x: 0, z: -80, legs: [[120, 0.7, -0.4, 0, 0], [120, -0.8, 0.5, 0, BTN.sprint]] },
    { name: 'around the fountain', x: 0, z: -9, legs: [[70, 0.12, 1, 0, 0], [70, 1, 0.3, 0, 0], [70, -0.9, 0.6, 0, 0]] },
    { name: 'among the pillars of the cathedral', x: 0, z: 22, legs: [[80, 0, 1, 0, 0], [80, 0.8, 0.5, 0, 0], [80, -0.9, 0.4, 0, 0], [80, 0.2, 1, 0, 0]] },
    { name: 'along the graves', x: 24, z: 32.5, legs: [[100, 1, 0.35, 0, 0], [100, -0.3, 1, 0, 0], [100, -1, -0.2, 0, 0]] },
    { name: 'out through the gate', x: 0.8, z: -100, legs: [[200, 0.05, -1, 0, 0], [60, 1, -0.2, 0, 0]] },
    { name: 'over the bridge against the rail', x: bridge.x - along * 32, z: bridge.z - across * 32, legs: [[300, along + across * 0.2, across - along * 0.2, 0, 0], [100, along, across, 0, BTN.sprint]] },
    { name: 'into the river', x: bridge.x + across * 30 - along * 30, z: bridge.z - along * 30 - across * 30, legs: [[240, along, across, 0, 0]] },
    { name: 'around the standing stones', x: at('stones').x + 14, z: at('stones').z, legs: [[120, -1, 0.1, 0, 0], [120, 0.3, 1, 0, 0], [120, 0.2, -1, 0, BTN.sprint]] },
    { name: 'through the ruined chapel', x: at('chapel').x, z: at('chapel').z, legs: [[150, 0.4, -1, 0, 0], [150, -1, 0.3, 0, 0], [150, 0.6, 1, 0, 0]] },
    { name: 'on the abbey plateau', x: abbey.x, z: abbey.z + 36, legs: [[150, 0.1, -1, 0, 0], [150, 1, 0.1, 0, BTN.sprint]] },
  ];
  // Straight lines through the forest, over rough ground and into trunks.
  for (let i = 0; i < 14; i++) {
    let p = { x: 0, z: 0 }; do p = road.beside(range(r, 900, 6200), range(r, 12, 40) * (r() < 0.5 ? -1 : 1)); while (o.blocked(p.x, p.z, 0.8));
    const a = range(r, 0, 6.28); cases.push({ name: `cross-country ${i + 1}`, x: p.x, z: p.z, legs: [[150, ...dir(a), 0, 0], [90, ...dir(a + 0.9), 0, BTN.sprint]] });
  }
  // From the plateau over the edge, and back up.
  for (const a of [1.1, 2.6, 4.4]) { const [x, z] = dir(a); cases.push({ name: `the crag at ${a}`, x: abbey.x + x * 50, z: abbey.z + z * 50, legs: [[150, x, z, 0, 0], [120, -x, -z, 0, 0]] }); }

  const c = new CollisionWorld(map), traces = cases.map((k) => {
    const mv = c.mover(), b = newBody(k.x, o.ground(k.x, k.z) + 0.05, k.z, 0), trace: (number | string)[][] = []; b.weapon = k.weapon ?? 'sword'; b.cls = k.cls ?? 'soldier'; b.hungry = k.hungry ?? false;
    let n = 0; for (const [ticks, mx, mz, yaw, btn] of k.legs) for (let i = 0; i < ticks; i++) { if (n % 10 === 0) c.update([b]); stepBody(b, { seq: ++n, mx, mz, yaw, btn }, mv.move); if (n % SAMPLE === 0) trace.push([b.act, +b.x.toFixed(4), +b.y.toFixed(4), +b.z.toFixed(4), b.grounded ? 1 : 0, b.st]); }
    mv.dispose(); return { ...k, start: o.ground(k.x, k.z) + 0.05, trace };
  });

  /** [x, y, z, direction x, y, z, distance] through the same world, mostly level and downwards. */
  const rays: number[][] = [];
  for (let i = 0; i < 400; i++) {
    const p = i % 4 === 0 ? { x: range(r, -60, 60), z: range(r, -100, 60) } : road.beside(range(r, 300, 6800), range(r, -30, 30)); c.update([p]);
    const down = i % 3 === 0, a = range(r, 0, 6.28), tilt = down ? -Math.PI / 2 : range(r, -0.5, 0.3), y = o.ground(p.x, p.z) + (down ? 60 : 1.6), d = [Math.sin(a) * Math.cos(tilt), Math.sin(tilt), Math.cos(a) * Math.cos(tilt)];
    rays.push([p.x, y, p.z, ...d, c.phys.raycast(p.x, y, p.z, d[0], d[1], d[2], down ? 100 : 40)]);
  }

  // The whole road on foot, aiming at a point nine metres ahead: [tick, distance along].
  const mv = c.mover(), s0 = 55, p0 = road.at(s0), b = newBody(p0.x, o.ground(p0.x, p0.z) + 0.05, p0.z, Math.PI), walk: number[][] = [];
  let s = s0, n = 0;
  for (; n < 30 * 60 * 50 && map.region(b.x, b.z) !== 'abbey'; n++) {
    if (n % 10 === 0) c.update([b]);
    s = road.nearest(b.x, b.z)?.s ?? s; const p = road.at(s + 9), l = Math.hypot(p.x - b.x, p.z - b.z) || 1;
    stepBody(b, { seq: n + 1, mx: (p.x - b.x) / l, mz: (p.z - b.z) / l, yaw: 0, btn: 0 }, mv.move);
    if (n % (SIM.tickRate * 60) === 0) walk.push([n, +s.toFixed(2)]);
  }
  write('movement', { sample: SAMPLE, traces, rays, walk: { from: s0, arrival: n, trace: walk } });
}
