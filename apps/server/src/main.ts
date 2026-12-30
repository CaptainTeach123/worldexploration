import { existsSync, readFileSync } from 'node:fs';
import { createServer } from 'node:http';
import { WebSocketServer, type WebSocket } from 'ws';
import { initPhysics } from '@nocturne/engine/physics/physics';
import { Profiler } from '@nocturne/engine/debug/profiler';
import { DEFAULT_CYCLE, SIM } from '@tln/shared/config';
import { GameServer, type ServerTransport } from '@tln/game/sim/gameServer';
import { WorldMap, type SceneFile } from '@tln/game/world/worldMap';
import { SqlitePersistence } from './persistence';

/** Dedicated headless server. Configure with PORT, TLN_DB, TLN_DEV=1 and TLN_CYCLE=day,dusk,night in minutes. */
const port = Number(process.env.PORT ?? 8787), dev = process.env.TLN_DEV === '1';
const mins = process.env.TLN_CYCLE?.split(',').map(Number);
const cycle = mins?.length === 3 && mins.every((n) => n > 0) ? { daylight: mins[0] * 60, twilight: mins[1] * 60, night: mins[2] * 60 } : DEFAULT_CYCLE;

await initPhysics();
const scene = new URL('../../../assets/scenes/world.json', import.meta.url);
const map = new WorldMap(existsSync(scene) ? (JSON.parse(readFileSync(scene, 'utf8')) as SceneFile) : undefined);
const store = new SqlitePersistence(process.env.TLN_DB ?? 'data/world.sqlite');
const game = new GameServer(map, { cycle, persistence: store, dev }), prof = new Profiler();
await game.restore();

let sent = 0;
const http = createServer((q, r) => {
  if (q.url !== '/health') { r.writeHead(404).end(); return; }
  r.writeHead(200, { 'content-type': 'application/json' }).end(JSON.stringify({ ok: true, players: game.players.size, phase: game.clock.phase, day: game.clock.day, tick: prof.stats('tick'), entities: game.debugEntities(), bytesSent: sent, rssMB: Math.round(process.memoryUsage().rss / 1048576) }));
});
const wss = new WebSocketServer({ server: http, maxPayload: 16 * 1024 });
wss.on('connection', (ws: WebSocket) => {
  const net: ServerTransport = { send: (m) => { if (ws.readyState === ws.OPEN && ws.bufferedAmount < 1 << 20) { const s = JSON.stringify(m); sent += s.length; ws.send(s); } }, onMessage: () => {}, onClose: () => {}, close: () => ws.close() };
  let count = 0, since = Date.now();
  ws.on('message', (d) => {
    // Flood guard: a well-behaved client sends about 35 messages a second.
    if (Date.now() - since > 1000) { since = Date.now(); count = 0; }
    if (++count > 150) { ws.close(1008, 'too many messages'); return; }
    try { net.onMessage(JSON.parse(d.toString())); } catch { /* not JSON: ignored */ }
  });
  ws.on('close', () => net.onClose('closed'));
  ws.on('error', () => ws.terminate());
  game.connect(net);
});
http.listen(port, () => console.log(`The Long Night server on :${port}${dev ? ' (dev commands enabled)' : ''}`));

let next = performance.now();
const loop = setInterval(() => {
  let n = 0;
  while (performance.now() >= next && n++ < 5) { prof.time('tick', () => game.tick()); next += 1000 / SIM.tickRate; }
  if (performance.now() - next > 500) next = performance.now();
}, 5);
const stop = (): void => { clearInterval(loop); game.saveAll(); store.close(); wss.close(); process.exit(0); };
process.on('SIGINT', stop); process.on('SIGTERM', stop);
