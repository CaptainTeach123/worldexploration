import { loopbackPair } from '@nocturne/engine/networking/transport';
import { initPhysics } from '@nocturne/engine/physics/physics';
import { PROTOCOL_VERSION, type ClassId, type GameEvent, type ServerMsg } from '@tln/shared/protocol';
import { GameServer, type GameServerOptions } from '@tln/game/sim/gameServer';
import { WorldMap } from '@tln/game/world/worldMap';

export const map = new WorldMap();
export const flush = (): Promise<void> => new Promise((r) => setTimeout(r, 0));
export type Snap = Extract<ServerMsg, { t: 'snap' }>;
export class Bot {
  id = 0; token = ''; snap!: Snap; events: GameEvent[] = []; refused = ''; seq = 0; bytes = 0;
  constructor(readonly net: { send(m: unknown): void; onMessage: (m: ServerMsg) => void; close(): void }) {
    net.onMessage = (m) => { this.bytes += JSON.stringify(m).length; if (m.t === 'welcome') { this.id = m.id; this.token = m.token; this.seq = 0; } else if (m.t === 'snap') this.snap = m; else if (m.t === 'events') this.events.push(...m.ev); else if (m.t === 'refused') this.refused = m.why; };
  }
  input(mx: number, mz: number, btn = 0, yaw = Math.atan2(mx, mz)): void { this.net.send({ t: 'input', cmds: [{ seq: ++this.seq, mx, mz, yaw, btn }] }); }
}
export async function makeServer(o: GameServerOptions = {}): Promise<GameServer> { await initPhysics(); return new GameServer(map, { dev: true, ...o }); }
export async function join(s: GameServer, name: string, token?: string, cls?: ClassId): Promise<Bot> {
  const [a, b] = loopbackPair<unknown, ServerMsg>(); s.connect(b); const bot = new Bot(a as never);
  bot.net.send({ t: 'join', v: PROTOCOL_VERSION, name, token, cls }); await flush(); s.tick(); s.tick(); await flush(); return bot;
}
/** Run simulated seconds. Drives bots through `each` once per tick. */
export async function run(s: GameServer, sec: number, each?: () => void): Promise<void> {
  const n = Math.round(sec * 30);
  for (let i = 0; i < n; i++) { if (each) { each(); await Promise.resolve(); } s.tick(); if (i % 30 === 0 || each) await flush(); }
  await flush();
}
