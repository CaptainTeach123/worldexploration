import { describe, expect, it } from 'vitest';
import { MOVE } from '@tln/shared/config';
import { BTN } from '@tln/shared/protocol';
import { CollisionWorld } from '@tln/game/sim/collision';
import { copyBody, stepBody, type Body } from '@tln/game/sim/movement';
import { join, makeServer, map, run, flush } from './harness';

const FAST = { daylight: 20, twilight: 4, night: 400 };
const dev = (b: { net: { send(m: unknown): void } }, cmd: string, a?: number, c?: number): void => b.net.send({ t: 'dev', cmd, a, b: c });

describe('authority', () => {
  it('predicts exactly what the server computes', async () => {
    const s = await makeServer(), a = await join(s, 'Ada'), c = new CollisionWorld(map), mv = c.mover();
    c.update([a.snap.self]);
    const body: Body = copyBody({ ...a.snap.self, act: a.snap.self.act });
    for (let i = 0; i < 90; i++) {
      const cmd = { seq: i + 1, mx: Math.sin(i / 20), mz: -1, yaw: 3, btn: i > 40 && i < 60 ? BTN.sprint : i === 70 ? BTN.dodge : 0 };
      stepBody(body, cmd, mv.move); a.net.send({ t: 'input', cmds: [cmd] }); await flush(); s.tick(); await flush();
    }
    s.tick(); await flush();
    expect(Math.hypot(body.x - a.snap.self.x, body.z - a.snap.self.z)).toBeLessThan(0.02);
    expect(Math.hypot(body.x, body.z + 22)).toBeGreaterThan(4);
  });
  it('does not let a client move faster by sending more commands', async () => {
    const s = await makeServer(), a = await join(s, 'Fast'); const z0 = a.snap.self.z;
    await run(s, 3, () => { for (let i = 0; i < 6; i++) a.input(0, -1); });
    expect(Math.abs(a.snap.self.z - z0)).toBeLessThan(MOVE.travel * 3 + 2.5);
  });
  it('rejects malformed messages, impossible purchases and unowned weapons', async () => {
    const s = await makeServer({ dev: false }), a = await join(s, 'Mal');
    for (const m of [{ t: 'input', cmds: [{ seq: 1, mx: 50, mz: 0, yaw: 0, btn: 0 }] }, { t: 'input', cmds: [{ seq: 1, mx: null }] }, { t: 'nonsense' }, null, 'x', { t: 'equip', weapon: 'axe' }, { t: 'buy', npc: 1, item: 'axe' }, { t: 'use', item: 'salt' }, { t: 'dev', cmd: 'give coin', a: 999 }, { t: 'give', to: 999, item: 'coin' }]) a.net.send(m);
    await run(s, 0.5);
    expect(a.snap.self.weapon).toBe('sword'); expect(a.snap.self.inv.coin).toBe(60); expect(a.snap.ents.some((e) => e.k === 'ward')).toBe(false);
  });
  it('limits a company to four and gives a dropped player their place back', async () => {
    const s = await makeServer(), bots = []; for (let i = 0; i < 4; i++) bots.push(await join(s, `P${i}`));
    expect((await join(s, 'Fifth')).refused).toMatch(/four/);
    dev(bots[1], 'tp', 40, -300); await run(s, 0.3); const x = bots[1].snap.self.x;
    bots[1].net.close(); await run(s, 2);
    const back = await join(s, 'P1', bots[1].token); await run(s, 0.2);
    expect(back.id).toBe(bots[1].id); expect(back.snap.self.x).toBeCloseTo(x, 0); expect(s.players.size).toBe(4);
  });
  it('simulates players in distant regions together', async () => {
    const s = await makeServer(), a = await join(s, 'North'), b = await join(s, 'South');
    dev(a, 'road', 5000); await run(s, 1); expect(Math.abs(a.snap.self.y - map.height(a.snap.self.x, a.snap.self.z))).toBeLessThan(0.6);
    expect(b.snap.self.y).toBeCloseTo(24, 0); expect(a.snap.ents.some((e) => e.id === b.id)).toBe(false); expect(a.snap.party.length).toBe(2);
  });
});

describe('night', () => {
  it('shuts the gate at nightfall and opens it at dawn', async () => {
    const s = await makeServer({ cycle: { daylight: 6, twilight: 1, night: 4 } }), a = await join(s, 'Gate');
    dev(a, 'tp', 0, -112); await run(s, 7.2); expect(a.snap.world.gate).toBe(false);
    await run(s, 3, () => a.input(0, -1)); expect(a.snap.self.z).toBeGreaterThan(-118);
    await run(s, 2.5); expect(a.snap.world.gate).toBe(true);
    await run(s, 4, () => a.input(0, -1)); expect(a.snap.self.z).toBeLessThan(-119);
  });
  it('keeps every creature dormant by day and outside sanctuaries by night', async () => {
    const s = await makeServer({ cycle: FAST }), a = await join(s, 'Watch'); dev(a, 'time', 0); dev(a, 'road', 1500);
    await run(s, 10); expect(s.debugBeasts().every((b) => b.asleep || b.fsm.state === 'rooted')).toBe(true);
    await run(s, 60); expect(s.debugBeasts().some((b) => !b.asleep)).toBe(true);
    for (const b of s.debugBeasts()) if (!b.asleep) expect(map.isSanctuary(b.x, b.z)).toBe(false);
    dev(a, 'time', 0.001); await run(s, 14); expect(s.debugBeasts().every((b) => b.asleep || b.fsm.state === 'rooted')).toBe(true);
  });
  it('finds a traveller who is caught on the moor after dark', async () => {
    // Regression: nightfall catches a steady walker near 6 km, where there were once no territories at all.
    let noticed = 0;
    for (let seed = 1; seed <= 4; seed++) { const s = await makeServer({ cycle: { daylight: 1, twilight: 0.5, night: 5000 }, seed }), a = await join(s, 'Late'); dev(a, 'road', 6000); await run(s, 240); if (a.events.some((e) => e.e === 'sound' && /howl|growl|voice/.test(e.s))) noticed++; }
    expect(noticed).toBeGreaterThanOrEqual(2);
  });
  it('never wakes a creature beside a player', async () => {
    for (let seed = 1; seed < 6; seed++) { const s = await makeServer({ cycle: { daylight: 1, twilight: 0.5, night: 100 }, seed }), a = await join(s, 'N'); dev(a, 'road', 1500); await run(s, 1.6); for (const b of s.debugBeasts()) if (!b.asleep) expect(Math.hypot(b.x - a.snap.self.x, b.z - a.snap.self.z)).toBeGreaterThan(50); }
  });
});

describe('folklore', () => {
  const night = async (kind: string, a0: number, d: number) => { const s = await makeServer({ cycle: { daylight: 1, twilight: 0.2, night: 5000 } }), a = await join(s, 'Prey'); dev(a, 'road', 1240); await run(s, 2); dev(a, `summon ${kind}`, a0, d); await flush(); return { s, a, b: s.debugBeasts().find((q) => q.target === a.id)! }; };
  it('the hound attacks a lone traveller but will not close on a fire', async () => {
    const n = await night('hound', 1, 25); await run(n.s, 45); expect(n.a.events.some((e) => e.e === 'hit' || (e.e === 'sound' && e.s === 'bite'))).toBe(true);
    const f = await night('hound', 1, 25); dev(f.a, 'give wood', 9); f.a.net.send({ t: 'camp' }); await run(f.s, 45);
    expect(f.a.snap.ents.some((e) => e.k === 'fire')).toBe(true); expect(f.a.events.some((e) => e.e === 'hit')).toBe(false);
  });
  it('silver bites the hound and iron barely does', async () => {
    const n = await night('hound', 0, 2); const h = n.b.def;
    expect(h.hurt(n.b, 'sword', true) / h.hurt(n.b, 'sword', false)).toBeGreaterThan(4);
  });
  it('salt stops the borrowed voice and a bell strips it', async () => {
    const n = await night('voice', 0, 14); dev(n.a, 'give salt', 3); dev(n.a, 'give bell', 1); await flush();
    n.a.net.send({ t: 'use', item: 'salt' }); n.b.fsm.go(n.b, 'chase'); await run(n.s, 6);
    expect(n.a.events.some((e) => e.e === 'hit')).toBe(false); expect(Math.hypot(n.b.x - n.a.snap.self.x, n.b.z - n.a.snap.self.z)).toBeGreaterThan(5);
    n.a.net.send({ t: 'use', item: 'bell' }); await run(n.s, 0.2); expect(n.b.fsm.state).toBe('bared');
  });
  it('the warden answers to rowan', async () => {
    const n = await night('warden', 0, 14); n.b.fsm.go(n.b, 'walk'); dev(n.a, 'give rowan', 2); await run(n.s, 0.5); expect(n.b.fsm.state).toBe('walk');
    n.a.net.send({ t: 'use', item: 'rowan' }); await run(n.s, 0.2); expect(n.b.fsm.state).toBe('appeased');
  });
});

describe('cooperation and survival', () => {
  it('lets a companion revive the fallen', async () => {
    const s = await makeServer(), a = await join(s, 'A'), b = await join(s, 'B'); s.players.get(b.id)!.hp = 0; s.players.get(b.id)!.b.act = 'down'; s.players.get(b.id)!.downAt = s.now;
    a.net.send({ t: 'interact', id: b.id }); await run(s, 4); expect(b.snap.self.hp).toBeGreaterThan(30); expect(b.snap.self.act).toBe('move');
  });
  it('builds, feeds and burns out a fire', async () => {
    const s = await makeServer(), a = await join(s, 'Camp'); dev(a, 'road', 1240); dev(a, 'give wood', 6); await run(s, 0.3);
    a.net.send({ t: 'camp' }); await run(s, 0.2); const f = a.snap.ents.find((e) => e.k === 'fire')!; expect(f.l).toBeGreaterThan(0); const w = a.snap.self.inv.wood!;
    a.net.send({ t: 'interact', id: f.id }); await run(s, 0.2); expect(a.snap.self.inv.wood).toBe(w - 1); expect(a.snap.ents.find((e) => e.id === f.id)!.l).toBeGreaterThan(f.l!);
  });
  it('plays the expedition from commission to arrival', async () => {
    const s = await makeServer({ cycle: { daylight: 9000, twilight: 1, night: 1 } }), a = await join(s, 'Quest');
    const at = async (x: number, z: number): Promise<void> => { dev(a, 'tp', x, z); await run(s, 0.7); };
    const npc = async (name: string): Promise<void> => { const e = a.snap.ents.find((q) => q.n === name)!; a.net.send({ t: 'interact', id: e.id }); await run(s, 0.2); };
    const clue = async (id: string): Promise<void> => { const c = map.clues.find((q) => q.id === id)!; await at(c.x, c.z); a.net.send({ t: 'interact', id: a.snap.ents.find((q) => q.n === id)!.id }); await run(s, 0.2); };
    await at(22.8, 9); await npc('Captain Ysolde'); expect(a.snap.quest.stage).toBe(1);
    await at(0, -130); expect(a.snap.quest.stage).toBe(2); await clue('wagon_ledger'); await clue('caravan_journal'); expect(a.snap.quest.stage).toBe(4);
    await at(map.terrain.abbey.x, map.terrain.abbey.z + 11); expect(a.snap.quest.stage).toBe(5); await npc('Prior Anselm'); expect(a.snap.quest.title).toBe('The Long Night');
    expect(a.events.some((e) => e.e === 'lore')).toBe(true);
  });
});
