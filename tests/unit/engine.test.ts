import { readdirSync, readFileSync, statSync } from 'node:fs';
import { join } from 'node:path';
import { describe, expect, it } from 'vitest';
import { FixedLoop } from '@nocturne/engine/core/loop';
import { World } from '@nocturne/engine/ecs/ecs';
import { findPath } from '@nocturne/engine/ai/astar';
import { Hfsm } from '@nocturne/engine/ai/hfsm';
import { PoseBuffer } from '@nocturne/engine/networking/interpolation';
import { Predictor } from '@nocturne/engine/networking/prediction';
import { ChunkStreamer } from '@nocturne/engine/world/chunkStreamer';

const files = (d: string): string[] => readdirSync(d).flatMap((f) => (statSync(join(d, f)).isDirectory() ? files(join(d, f)) : [join(d, f)]));

describe('architecture', () => {
  it('keeps game rules out of the engine and rendering out of the headless simulation', () => {
    for (const f of files('packages/engine/src')) expect(readFileSync(f, 'utf8'), f).not.toMatch(/from '@tln\/(game|client)/);
    for (const f of [...files('packages/game/src'), ...files('packages/shared/src'), ...files('apps/server/src')]) expect(readFileSync(f, 'utf8'), f).not.toMatch(/from 'three|engine\/(renderer|audio|input|assets|animation)/);
  });
});
describe('fixed loop', () => {
  it('runs a fixed number of steps and drops unrecoverable time', () => {
    let n = 0; const l = new FixedLoop(1 / 30, () => n++);
    l.advance(0); for (let t = 10; t <= 1000; t += 10) l.advance(t);
    expect(n).toBeGreaterThanOrEqual(29); expect(n).toBeLessThanOrEqual(30);
    n = 0; l.advance(100000); expect(n).toBeLessThanOrEqual(7);
  });
});
describe('ecs', () => {
  it('stays consistent when entities are removed while iterating', () => {
    const w = new World(), a = w.define<{ v: number }>('a'), b = w.define<number>('b');
    const es = Array.from({ length: 50 }, (_, i) => { const e = w.create(); a.set(e, { v: i }); if (i % 2) b.set(e, i); return e; });
    let seen = 0; w.each2(a, b, (e, c) => { seen++; if (c.v % 3 === 0) w.destroy(e); }); w.flush();
    expect(seen).toBe(25); expect(a.size).toBe(42); expect(a.get(es[1])!.v).toBe(1); expect(a.has(es[3])).toBe(false); expect(a.get(es[49])!.v).toBe(49);
  });
});
describe('ai', () => {
  it('routes around a wall', () => {
    const wall = (x: number, z: number): boolean => Math.abs(z - 10) < 1 && Math.abs(x) < 12;
    const p = findPath(0, 0, 0, 20, wall)!;
    expect(p.length).toBeGreaterThan(0); expect(p.every((q) => !wall(q.x, q.z))).toBe(true); expect(Math.hypot(p.at(-1)!.x, p.at(-1)!.z - 20)).toBeLessThan(1.5);
  });
  it('lets a parent state pre-empt its children', () => {
    const log: string[] = [], m = new Hfsm<{ flee: boolean }>({ root: { tick: (c) => (c.flee ? 'run' : undefined) }, idle: { parent: 'root', tick: () => { log.push('idle'); } }, run: {} }, 'idle');
    const c = { flee: false }; m.tick(c, 1); c.flee = true; m.tick(c, 1);
    expect(m.state).toBe('run'); expect(log).toEqual(['idle']);
  });
});
describe('networking', () => {
  it('replays unacknowledged commands on top of an authoritative state', () => {
    const p = new Predictor({ x: 0 }, (s, c: { seq: number; dx: number }) => { s.x += c.dx; }, (s) => ({ ...s }));
    for (let i = 1; i <= 5; i++) p.apply({ seq: i, dx: 1 });
    p.reconcile({ x: 2.5 }, 3);
    expect(p.state.x).toBe(4.5); expect(p.pending.length).toBe(2);
  });
  it('interpolates and never extrapolates far', () => {
    const b = new PoseBuffer(), o = { x: 0, y: 0, z: 0, yaw: 0 };
    b.push(0, { x: 0, y: 0, z: 0, yaw: 3 }); b.push(100, { x: 1, y: 0, z: 0, yaw: -3 });
    b.sample(50, o); expect(o.x).toBeCloseTo(0.5); expect(Math.abs(o.yaw)).toBeGreaterThan(3);
    b.sample(5000, o); expect(o.x).toBeLessThanOrEqual(2.01);
  });
});
describe('chunk streaming', () => {
  it('serves separated players at once, loads nearest first and unloads with hysteresis', () => {
    const order: string[] = [], s = new ChunkStreamer(64, 100, (_x, _z, k) => order.push(k), () => {});
    s.update([{ x: 32, z: 32 }, { x: 5000, z: 32 }]);
    expect(order.slice(0, 2).sort()).toEqual(['0,0', '78,0']); expect(s.loaded.has('78,0')).toBe(true);
    s.update([{ x: 32, z: 32 }]); expect(s.loaded.has('78,0')).toBe(false); expect(s.loaded.has('0,0')).toBe(true);
    expect(new ChunkStreamer(64, 100, () => {}, () => {}).update([{ x: 0, z: 0 }], 2)).toBeGreaterThan(0);
  });
});

describe('prediction', () => {
  it('replays nothing when the server agrees, and corrects itself when it does not', () => {
    let steps = 0; const p = new Predictor<{ x: number }, { seq: number }>({ x: 0 }, (s) => { s.x++; steps++; }, (s) => ({ ...s }), (a, b) => a.x === b.x);
    for (let seq = 1; seq <= 6; seq++) p.apply({ seq });
    p.reconcile({ x: 3 }, 3); expect(steps).toBe(6); expect(p.state.x).toBe(6); expect(p.pending.length).toBe(3);
    p.reconcile({ x: 10 }, 4); expect(p.state.x).toBe(12); expect(steps).toBe(8);
    p.reconcile({ x: 11 }, 5); expect(steps).toBe(8);
  });
});
