import { beforeAll, describe, expect, it } from 'vitest';
import { existsSync, readFileSync } from 'node:fs';
import { initPhysics } from '@nocturne/engine/physics/physics';
import { DEFAULT_CYCLE, MOVE } from '@tln/shared/config';
import { CollisionWorld } from '@tln/game/sim/collision';
import { Obstacles } from '@tln/game/sim/obstacles';
import { npcDefs } from '@tln/game/settlements/npcs';
import { WorldMap } from '@tln/game/world/worldMap';
import { map } from './harness';

beforeAll(() => initPhysics());
describe('world', () => {
  it('puts the abbey beyond one daylight at normal travel speed', () => { expect(map.terrain.road.length / MOVE.travel).toBeGreaterThan(DEFAULT_CYCLE.daylight * 1.1); });
  it('is deterministic across instances', () => {
    const b = new WorldMap();
    for (const [x, z] of [[10, -900], [200, -2100], [-150, -4000]]) expect(b.height(x, z)).toBe(map.height(x, z));
    expect(b.scatter(1, -30)).toEqual(map.scatter(1, -30));
  });
  it('keeps the whole road walkable', () => {
    const ob = new Obstacles(map), t = map.terrain, bad: string[] = [];
    for (let s = 70; s < t.road.length - 4; s += 2) {
      const p = t.road.at(s), q = t.road.at(s + 2);
      if (ob.blocked(p.x, p.z, 0.5)) bad.push(`blocked at ${s}`);
      const g = Math.abs(ob.ground(q.x, q.z) - ob.ground(p.x, p.z)) / 2;
      if (g > 0.7) bad.push(`grade ${g.toFixed(2)} at ${s}`);
    }
    expect(bad).toEqual([]);
  });
  it('places people, clues and gatherables on open ground', () => {
    const ob = new Obstacles(map), bad: string[] = [];
    for (const n of npcDefs(map)) if (ob.blocked(n.x, n.z, 0.3)) bad.push(n.id);
    for (const c of map.clues) if (ob.blocked(c.x, c.z, 0.05)) bad.push(c.id);
    expect(bad).toEqual([]);
  });
  it('has a recording for every spoken line and every sound the simulation names', () => {
    const missing: string[] = [], has = (n: string): void => { if (!existsSync(`assets/audio/${n}.mp3`)) missing.push(n); };
    for (const n of npcDefs(map)) for (const [k, l] of [['d', n.lines.day], ['n', n.lines.night ?? []]] as const) l.forEach((_, i) => has(`say_${n.voice ?? n.id}_${k}${i}`));
    for (const f of ['creatures/voice.ts', 'creatures/hound.ts', 'creatures/warden.ts', 'sim/gameServer.ts']) { const src = readFileSync(`packages/game/src/${f}`, 'utf8'); for (const m of src.matchAll(/sound\('(\w+)'|\['(voice_\w+)'/g)) has(m[1] ?? m[2]); }
    expect(missing).toEqual([]);
  });
  it('gives physics the same ground as the analytic terrain', () => {
    const c = new CollisionWorld(map, 100);
    for (const [x, z] of [[-150, -420], [25, -870], [190, -2330], [-300, -3100]]) {
      c.update([{ x, z }]);
      for (let i = 0; i < 12; i++) {
        const px = x + Math.sin(i * 2.4) * i * 3, pz = z + Math.cos(i * 2.4) * i * 3;
        if (map.colliders(Math.floor(px / 64), Math.floor(pz / 64)).some((k) => Math.hypot(k.x - px, k.z - pz) < 4)) continue;
        expect(Math.abs(200 - c.phys.raycast(px, 200, pz, 0, -1, 0, 400) - map.height(px, pz))).toBeLessThan(0.6);
      }
    }
  });
});
