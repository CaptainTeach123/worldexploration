/**
 * Balance probe: a bot walks from Gravehaven to the abbey in real game time, simulated fast.
 *   npm run soak -- [seeds] [camp]
 * With `camp`, the bot stops at dusk, lights a fire and feeds it until dawn.
 */
import { Bot } from '../tests/unit/harness';
import { loopbackPair } from '@nocturne/engine/networking/transport';
import { initPhysics } from '@nocturne/engine/physics/physics';
import { BTN, PROTOCOL_VERSION, type ServerMsg } from '@tln/shared/protocol';
import { GameServer } from '@tln/game/sim/gameServer';
import { WorldMap } from '@tln/game/world/worldMap';

const seeds = Number(process.argv[2] ?? 3), camp = process.argv.includes('camp'), map = new WorldMap(), road = map.terrain.road, turn = (): Promise<void> => new Promise((r) => setImmediate(r));
await initPhysics();
for (let seed = 1; seed <= seeds; seed++) {
  const s = new GameServer(map, { seed: seed * 7919, dev: true }), [a, b] = loopbackPair<unknown, ServerMsg>(); s.connect(b); const bot = new Bot(a as never), t0 = performance.now();
  a.send({ t: 'join', v: PROTOCOL_VERSION, name: 'Bot' }); for (let i = 0; i < 4; i++) { await turn(); s.tick(); }
  bot.net.send({ t: 'dev', cmd: 'time', a: 0.001 }); bot.net.send({ t: 'dev', cmd: 'tp', a: 0, b: -112 }); bot.net.send({ t: 'dev', cmd: 'give wood', a: 12 }); await turn();
  let along = 55, deaths = 0, dmg = 0, duskAt = -1, dawnAt = -1, arrive = -1, stuck = 0, last = 0, lit = false; const seen: Record<string, number> = {};
  for (let k = 0; k < 30 * 60 * 80 && arrive < 0; k++) {
    s.tick(); if (k % 2 === 0) await turn();
    for (const e of bot.events) { if (e.e === 'hit' && e.id === bot.id) dmg += e.dmg; if (e.e === 'death' && e.id === bot.id) deaths++; if (e.e === 'sound') seen[e.s] = (seen[e.s] ?? 0) + 1; if (e.e === 'phase') { if (e.phase === 'dusk' && duskAt < 0) duskAt = along; if (e.phase === 'day' && dawnAt < 0) dawnAt = along; } } bot.events.length = 0;
    const me = bot.snap.self, h = road.nearest(me.x, me.z), phase = s.clock.phase; if (h) along = h.s;
    if (phase === 'night' && !me.lantern && me.oil > 0 && k % 60 === 0) bot.net.send({ t: 'lantern' });
    const rest = camp && phase !== 'day' && !map.isSanctuary(me.x, me.z);
    if (rest) { const f = bot.snap.ents.find((e) => e.k === 'fire'); if (!f && k % 60 === 0) { bot.net.send({ t: 'camp' }); lit = true; } if (f && (f.l ?? 0) < 0.3 && k % 60 === 0) bot.net.send({ t: 'interact', id: f.id }); bot.input(0, 0); continue; }
    const p = road.at(along + 9), l = Math.hypot(p.x - me.x, p.z - me.z) || 1; bot.input((p.x - me.x) / l, (p.z - me.z) / l, stuck > 40 ? BTN.jump : 0);
    if (k % 30 === 0) { stuck = Math.abs(along - last) < 0.8 ? stuck + 30 : 0; last = along; }
    if (map.region(me.x, me.z) === 'abbey') arrive = (k / 30 / 60);
  }
  console.log(`seed ${seed}: dusk at ${duskAt.toFixed(0)} m, dawn at ${dawnAt.toFixed(0)} m, ${arrive > 0 ? `abbey after ${arrive.toFixed(1)} min` : `not arrived (${along.toFixed(0)} m)`}, deaths ${deaths}, damage ${dmg}, menace ${s.menace}${camp ? `, fire ${lit}` : ''} | ${Object.entries(seen).filter(([n]) => !['swing', 'gate'].includes(n)).map(([n, c]) => `${n}:${c}`).join(' ')} | ${((performance.now() - t0) / 1000).toFixed(0)}s`);
}
