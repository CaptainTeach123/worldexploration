import { clamp } from '@tln/shared/math';
import type { DayCycleConfig } from '@tln/shared/config';
import { BTN, ClientMsg, ITEM_IDS, PROTOCOL_VERSION, type ClassId, type EntityState, type GameEvent, type ServerMsg } from '@tln/shared/protocol';
import { GameServer, type CharacterSave, type ServerTransport, type WorldSave } from '@tln/game/sim/gameServer';
import type { MoveFn } from '@tln/game/sim/movement';
import type { Obstacles } from '@tln/game/sim/obstacles';
import { buildForage } from '@tln/game/world/forage';
import type { WorldMap } from '@tln/game/world/worldMap';
import { Hash, write } from './write';

type Snap = Extract<ServerMsg, { t: 'snap' }>;
type Shop = Extract<GameEvent, { e: 'shop' }>;
/** Ticks between hashes of everything, and between snapshots kept in full. */
const HASH_EVERY = 10, SNAP_EVERY = 300;

/**
 * Physics that both languages can compute exactly, so that a whole night can be compared bit for bit. It takes
 * the place of Rapier in these runs only. FlatPhysics.cs is the same. The real physics is compared in movement.ts.
 */
const flatMove = (o: Obstacles): MoveFn => (b, dx, dy, dz) => {
  const x = b.x + dx, z = b.z + dz;
  if (!o.blocked(x, z, 0.34)) { b.x = x; b.z = z; } else if (!o.blocked(x, b.z, 0.34)) b.x = x; else if (!o.blocked(b.x, z, 0.34)) b.z = z;
  const g = o.ground(b.x, b.z), y = b.y + dy;
  if (dy <= 0 && y - g < 0.35) { b.y = g; return true; }
  b.y = Math.max(g, y); return false;
};

export class Player {
  id = 0; closed = false; snap!: Snap; seq = 0; said: GameEvent[] = []; private last: number[] = [];
  net: ServerTransport = { send: () => {}, onMessage: () => {}, onClose: () => {}, close: () => {} };
  constructor(readonly run: Run, readonly n: number, readonly name: string, readonly cls: ClassId, readonly token: string) {}
  send(m: object): void { this.run.log.push([this.run.tick, this.n, m]); this.net.onMessage(m as never); }
  /** Sends anything at all, as it would arrive over a wire. The recording says when it must be refused. */
  raw(m: object): void {
    const wire = JSON.parse(JSON.stringify(m)) as { t?: string; cmds: { seq: number }[] }, good = ClientMsg.safeParse(wire).success;
    this.run.log.push(good ? [this.run.tick, this.n, wire] : [this.run.tick, this.n, wire, 'refused']);
    if (good && wire.t === 'input') this.seq = Math.max(this.seq, ...wire.cmds.map((c) => c.seq));
    this.net.onMessage(wire as never);
  }
  /** One command for this tick. Equal commands on ticks in a row are recorded once, with their number. */
  move(mx: number, mz: number, btn = 0, yaw = Math.atan2(mx, mz)): void {
    const [x, z, y] = [mx, mz, yaw].map((v) => +v.toFixed(3) + 0), { last, run: { tick, moves } } = this;
    if (last[2] === x && last[3] === z && last[4] === y && last[5] === btn && last[0] + last[6] === tick) last[6]++; else moves.push((this.last = [tick, this.n, x, z, y, btn, 1]));
    this.net.onMessage({ t: 'input', cmds: [{ seq: ++this.seq, mx: x, mz: z, yaw: y, btn }] } as never);
  }
  dev(cmd: string, a = 0, b = 0): void { this.send({ t: 'dev', cmd, a, b }); }
  see(f: (e: EntityState) => boolean): EntityState | undefined { return this.snap?.ents.find(f); }
  gap(e: { x: number; z: number }): number { return Math.hypot(e.x - this.snap.self.x, e.z - this.snap.self.z); }
  to(e: { x: number; z: number }): number { return Math.atan2(e.x - this.snap.self.x, e.z - this.snap.self.z); }
  shop(): Shop { return this.said.filter((e) => e.e === 'shop').at(-1) as Shop; }
}

interface Options { cycle: DayCycleConfig; seed?: number; /** Ticks between snapshots kept in full. */ snapEvery?: number; characters?: Record<string, CharacterSave>; world?: WorldSave }
const pause = (): Promise<void> => new Promise((r) => setImmediate(r));

/** A real GameServer driven by a script. Keeps what went in, what came out, and hashes of all that is hidden. */
export class Run {
  tick = 0; readonly log: unknown[] = []; readonly moves: number[][] = []; readonly players: Player[] = [];
  private readonly out: unknown[] = []; private readonly snaps: unknown[] = []; private readonly hashes: number[][] = [];
  private readonly saved: Record<string, CharacterSave> = {}; private savedWorld: WorldSave | null = null;
  private draws = 0;
  readonly s: GameServer;
  constructor(readonly name: string, readonly map: WorldMap, readonly o: Options) {
    this.s = new GameServer(map, {
      cycle: o.cycle, seed: o.seed ?? 1337, dev: true,
      persistence: { loadCharacter: async (t) => structuredClone(o.characters?.[t] ?? null), saveCharacter: (t, c) => { this.saved[t] = structuredClone(c); }, loadWorld: async () => o.world ?? null, saveWorld: (w) => { this.savedWorld = structuredClone(w); } },
    });
    const move = flatMove(this.s.obstacles), rng = this.s.rng;
    Object.assign(this.s, { collision: { update: () => 0, setGate: () => {}, mover: () => ({ move, dispose: () => {} }) }, rng: () => { this.draws++; return rng(); } });
  }
  async join(name: string, cls: ClassId, token = String(this.players.length + 1).padStart(36, '0')): Promise<Player> {
    const p = new Player(this, this.players.length, name, cls, token); this.players.push(p);
    p.net.send = (m) => {
      const kept = JSON.parse(JSON.stringify(m)) as ServerMsg;
      if (kept.t === 'snap') { p.snap = kept; if (this.s.tickNo % (this.o.snapEvery ?? SNAP_EVERY) === 0) this.snaps.push([this.tick, p.n, kept]); return; }
      if (kept.t === 'welcome') p.id = kept.id; if (kept.t === 'events') p.said.push(...kept.ev);
      this.out.push([this.tick, p.n, kept]);
    };
    p.net.close = () => { p.closed = true; this.out.push([this.tick, p.n, { t: 'closed' }]); p.net.onClose('closed'); };
    this.s.connect(p.net); this.log.push([this.tick, p.n, { t: 'connect' }]);
    p.send({ t: 'join', v: PROTOCOL_VERSION, name, cls, token }); await pause(); return p;
  }
  /** Puts the first creature of a kind into a state. RunTests.cs does the same. */
  force(kind: string, state: string): void { this.log.push([this.tick, -1, { t: 'force', kind, state }]); const b = this.s.debugBeasts().find((q) => q.def.kind === kind)!; b.fsm.go(b, state); }
  leave(p: Player): void { this.log.push([this.tick, p.n, { t: 'leave' }]); p.net.onClose('left'); }
  /** Runs for some seconds. The script acts before each tick. */
  async run(seconds: number, each?: (k: number) => void): Promise<void> {
    for (let k = 0; k < Math.round(seconds * 30); k++) { each?.(k); this.s.tick(); this.tick++; if (this.tick % HASH_EVERY === 0) this.hashes.push([this.tick, this.draws, this.hash()]); if (k % 100 === 0) await pause(); }
  }
  /** Sends one message, then lets a little time pass. */
  async act(p: Player, m: object, seconds = 0.2): Promise<void> { p.send(m); await this.run(seconds); }
  async speak(p: Player, name: string): Promise<number> { const n = p.see((e) => e.n === name)!; await this.act(p, { t: 'interact', id: n.id }); return n.id; }
  /** Everything that the simulation keeps, in the order that StateHash.cs reads it. */
  private hash(): number {
    const h = new Hash(), s = this.s, hidden = s as unknown as { npcs: { dense: { x: number; y: number; z: number; yaw: number; speed: number; wait: number; purse: number; goal: { x: number; z: number } | null; spin: number; face: number; stuck: number; talk: number; to: number; inside: boolean }[] }; things: { dense: { x: number; y: number; z: number; l?: number; amount?: number }[] } };
    h.exact(s.now, s.clock.t, s.wet, s.menace);
    for (const p of s.players.values()) { const { b } = p; h.exact(b.x, b.y, b.z, b.vx, b.vy, b.vz, b.st, b.stDelay, b.actT, b.yaw, p.hp, p.oil, p.food, p.sated).text(b.act).whole(b.prevBtn).whole(b.grounded ? 1 : 0).whole(b.hungry ? 1 : 0).text(b.weapon).exact(b.dirX, b.dirZ, p.useT, p.silver, p.lastHurt, p.noiseT, p.pot?.t ?? 0).whole(p.ack).whole(p.budget).whole(p.queue.length).whole(p.revive?.target ?? 0); for (const i of ITEM_IDS) h.exact(p.inv[i] ?? 0); }
    for (const b of s.debugBeasts()) h.exact(b.x, b.y, b.z, b.yaw, b.hp, b.speed, b.drive, b.timer, b.fsm.time).whole(b.target).text(b.fsm.state).text(b.anim).exact(b.animAt, b.goal?.x ?? 0, b.goal?.z ?? 0).whole((b.hidden ? 1 : 0) + (b.asleep ? 2 : 0) + (b.flag ? 4 : 0)), b.mem.seen.forEach((m, id) => h.whole(id).exact(m.x, m.z, m.t, m.awareness));
    for (const n of hidden.npcs.dense) h.exact(n.x, n.y, n.z, n.yaw, n.speed, n.wait, n.purse, n.goal?.x ?? 0, n.goal?.z ?? 0, n.spin, n.face, n.stuck, n.talk).whole(n.to).whole(n.inside ? 1 : 0);
    for (const t of hidden.things.dense) h.exact(t.x, t.y, t.z, t.l ?? 0, t.amount ?? 0);
    return h.value;
  }
  finish(): void {
    this.s.saveAll();
    write(`Runs/${this.name}`, { seed: this.o.seed ?? 1337, cycle: this.o.cycle, characters: this.o.characters, world: this.o.world, snapEvery: this.o.snapEvery, ticks: this.tick, log: this.log, moves: this.moves, hashes: this.hashes, out: this.out, snaps: this.snaps, saved: this.saved, savedWorld: this.savedWorld ?? undefined });
  }
}

export const NIGHT: DayCycleConfig = { daylight: 2, twilight: 1, night: 5000 }, LONG_DAY: DayCycleConfig = { daylight: 9000, twilight: 1, night: 1 }, INN: [number, number] = [-23.6, -14.5], BRAM = 'Bram of the Drowned Lantern';
const isBeast = (e: EntityState): boolean => e.k === 'hound' || e.k === 'voice' || e.k === 'warden';

/** Walks north along the road and fights whatever comes close. */
export function travel(p: Player, map: WorldMap, k: number, lane: number, speed = 0): void {
  if (!p.snap) return;
  const me = p.snap.self, foe = p.snap.ents.filter(isBeast).sort((a, b) => p.gap(a) - p.gap(b))[0], road = map.terrain.road;
  if (me.act === 'down') return;
  if (foe && p.gap(foe) < 4.5) { const a = p.to(foe), beat = k % 45; p.move(0, 0, foe.a === 'bite' || foe.a === 'rend' || foe.a === 'slam' ? (beat % 2 ? BTN.block : BTN.dodge) : beat === 0 ? BTN.heavy : beat % 15 === 0 ? BTN.light : 0, a); return; }
  const s = road.nearest(me.x, me.z)?.s ?? 0, q = road.beside(s + 9, lane), a = p.to(q); p.move(Math.sin(a), Math.cos(a), speed);
}

/** Stands and fights one kind of creature: parries some blows, blocks some and takes others. */
function spar(p: Player, k: number, kind: string): void {
  const foe = p.see((e) => e.k === kind); if (!foe) { p.move(0, 0); return; }
  const a = p.to(foe), turn = Math.floor(k / 200) % 3, blow = foe.a === 'bite' || foe.a === 'rend';
  p.move(0, 0, blow && turn < 2 && foe.at >= (turn ? 0 : 0.14) ? BTN.block : !blow && turn === 2 && p.gap(foe) < 3.4 && k % 20 === 0 ? (k % 60 ? BTN.light : BTN.heavy) : 0, a);
}

export async function recordRuns(map: WorldMap): Promise<void> {
  const start = (name: string, o: Options): Run => new Run(name, map, o), { road, abbey } = map.terrain;

  // Nights on the road: one traveller, two apart, a company of four, and one who camps.
  { const r = start('night-alone', { cycle: NIGHT, seed: 11 }), a = await r.join('Ada', 'soldier'); a.dev('road', 1500); await r.run(0.2); await r.run(210, (k) => { if (k === 100) a.send({ t: 'lantern' }); travel(a, map, k, 1.5); }); r.finish(); }
  { const r = start('night-apart', { cycle: NIGHT, seed: 23 }), a = await r.join('Ada', 'farmer'), b = await r.join('Bo', 'merchant'); a.dev('road', 6000); b.dev('road', 5900); b.dev('weather rain'); await r.run(0.2); await r.run(210, (k) => { travel(a, map, k, 1.5); if (k % 200 < 150) travel(b, map, k, -1.5); else b.move(0, 0, BTN.crouch); }); r.finish(); }
  { const r = start('night-company', { cycle: NIGHT, seed: 5 }), ps = [await r.join('Ada', 'soldier'), await r.join('Bo', 'merchant'), await r.join('Cy', 'farmer'), await r.join('Di', 'cook')]; ps.forEach((p, i) => p.dev('road', 4100 - i * 5)); await r.run(0.2); await r.run(150, (k) => ps.forEach((p, i) => travel(p, map, k, i * 1.4 - 2, i === 3 && k % 300 > 200 ? BTN.walk : 0))); r.finish(); }
  { const r = start('night-stones', { cycle: NIGHT, seed: 8 }), a = await r.join('Ada', 'farmer'); const st = map.pois.find((p) => p.id === 'stones')!; a.dev('tp', st.x + 15, st.z + 12); a.dev('give wood', 12); a.dev('weather storm'); await r.run(4); a.send({ t: 'camp' }); await r.run(1); const f = a.see((e) => e.k === 'fire'); if (f) for (let i = 0; i < 5; i++) await r.act(a, { t: 'interact', id: f.id }); await r.run(200, (k) => { if (k > 3000) travel(a, map, k, 1.5); else a.move(0, 0, 0, clamp(k / 100, 0, 3)); }); r.finish(); }

  // Each creature at close quarters, with everything that answers it. Great health keeps the fights long.
  { const r = start('answers', { cycle: NIGHT, seed: 3 }), a = await r.join('Ada', 'soldier'), b = await r.join('Bo', 'cook'); for (const p of [a, b]) { p.dev('road', 1240); p.dev('god'); } for (const i of ['silver', 'salt', 'rowan', 'tripwire', 'bell', 'bolt', 'bandage', 'stew']) a.dev(`give ${i}`, 3); await r.run(4);
    a.dev('summon hound', 1, 25); await r.act(a, { t: 'use', item: 'tripwire' }, 1.3); await r.run(48, (k) => { if (k % 240 === 0) { a.dev('summon hound', k, 7); r.force('hound', 'charge'); } spar(a, k, 'hound'); travel(b, map, k, -2); });
    await r.act(a, { t: 'use', item: 'silver' }, 0.1); a.dev('summon hound', 1, 5); await r.run(40, (k) => { spar(a, k + 400, 'hound'); b.move(0, 0); });
    a.send({ t: 'lantern' }); a.dev('summon voice', 0, 14); r.force('voice', 'chase'); await r.run(20, (k) => spar(a, k, 'voice')); await r.act(a, { t: 'use', item: 'salt' }, 1); a.dev('summon voice', 0, 14); r.force('voice', 'chase'); await r.run(12);
    a.dev('summon voice', 2, 9); r.force('voice', 'lure'); await r.run(4); a.send({ t: 'equip', weapon: 'crossbow' }); a.dev('summon voice', 2, 9); await r.act(a, { t: 'use', item: 'bell' }, 0.2);
    await r.run(12, (k) => { const v = a.see((e) => e.k === 'voice'); a.move(0, 0, k % 60 === 5 ? BTN.light : k % 150 === 30 ? BTN.heavy : 0, v ? a.to(v) : 0); });
    await r.act(a, { t: 'equip', weapon: 'sword' }, 0.1); a.dev('summon warden', 0, 14); r.force('warden', 'walk'); await r.run(25, (k) => spar(a, k + 400, 'warden')); let laid = false;
    await r.run(6, () => { const w = a.see((e) => e.k === 'warden'); a.move(0, 0); if (!laid && w && w.a === 'walk' && a.gap(w) < 20) { laid = true; a.send({ t: 'use', item: 'rowan' }); } }); await r.act(a, { t: 'use', item: 'rowan' }, 2); r.finish(); }
  // Falling, being raised, and waking alone. The spear and the crossbow are bought on the way.
  { const r = start('falling', { cycle: NIGHT, seed: 9 }), a = await r.join('Ada', 'merchant'), b = await r.join('Bo', 'soldier'); for (const p of [a, b]) p.dev('road', 2600); a.dev('give coin', 200); await r.run(3.5); a.dev('summon warden', 0, 6);
    await r.run(40, (k) => { a.move(0, 0); if (a.snap.self.act === 'down') { if (b.snap.party.find((p) => p.id === a.id)!.down && b.gap(a.snap.self) < 2 && k % 30 === 0) b.send({ t: 'interact', id: a.id }); if (b.gap(a.snap.self) > 1.5) { const q = b.to(a.snap.self); b.move(Math.sin(q), Math.cos(q)); } else b.move(0, 0); } else travel(b, map, k, 6); }); await r.run(75, () => { a.move(0, 0); b.move(0, -1); }); r.finish(); }

  // Rarer turns: a companion raised, a voice that knows a name, a broken guard, a lantern and a fire that burn out.
  { const p = road.at(1240), sick: CharacterSave = { name: 'Bo', hp: 30, weapon: 'knife', weapons: ['knife'], inv: { wood: 3 }, lore: {}, x: p.x + 2, y: 0, z: p.z, oil: 2, cls: 'cook' }, token = 'b'.repeat(36), r = start('rarities', { cycle: NIGHT, seed: 31, characters: { [token]: sick } }), a = await r.join('Ada', 'soldier'), b = await r.join('Bo', 'cook', token);
    a.dev('road', 1290); a.dev('god'); a.dev('give rowan', 3); await r.run(3.5); b.send({ t: 'lantern' }); b.send({ t: 'ping', c: 7.5 }); b.send({ t: 'use', item: 'wood' }); b.dev('summon warden', Math.PI, 4); r.force('warden', 'walk'); await r.run(8);
    const fallen = b.snap.self; a.dev('tp', fallen.x + 1, fallen.z); await r.run(0.3); r.force('warden', 'appeased'); await r.run(1); a.send({ t: 'interact', id: b.id }); await r.run(4); a.dev('summon warden', 0, 3); await r.run(6, (k) => spar(a, k + 400, 'warden')); a.send({ t: 'use', item: 'rowan' }); await r.run(1.5);
    b.dev('god'); b.send({ t: 'lantern' }); a.dev('summon voice', 1, 20); r.force('voice', 'lure'); await r.run(70, () => { a.move(0, 0); b.move(0, 0); }); r.force('voice', 'lure'); await r.run(12, () => { const v = a.see((e) => e.k === 'voice'); if (v) a.move(Math.sin(a.to(v)), Math.cos(a.to(v))); });
    await r.run(40, (k) => { if (k % 60 === 0) { a.dev('summon hound', k, 5); r.force('hound', 'charge'); } const h = a.see((e) => e.k === 'hound'); a.move(0, 0, BTN.block, h ? a.to(h) : 0); }); b.dev('tp', b.snap.self.x, b.snap.self.z + 3); await r.run(220); r.finish(); }

  // The town from dawn to dusk to dawn, with people in the way.
  { const r = start('town', { cycle: { daylight: 60, twilight: 40, night: 40 }, seed: 21 }), a = await r.join('Ada', 'cook'), b = await r.join('Bo', 'farmer'); b.dev('tp', 52, -3); await r.run(190, (k) => { const t = Math.floor(k / 15) / 6; a.move(Math.sin(t), Math.cos(t * 0.7), k % 400 > 330 ? BTN.sprint : 0); b.move(Math.cos(t * 0.5), Math.sin(t * 0.4) * 0.3, BTN.walk); if (k % 150 === 0) { const n = a.see((e) => e.k === 'npc' && a.gap(e) < 3.3); if (n) a.send({ t: 'interact', id: n.id }); } }); r.finish(); }

  // Trade by every calling, gifts, and everything refused on the way.
  { const r = start('trade', { cycle: { daylight: 90, twilight: 1, night: 1 }, seed: 303 }), ps = [await r.join('Mara', 'merchant'), await r.join('Sol', 'soldier'), await r.join('Fen', 'farmer'), await r.join('Kit', 'cook')], [m, s, f, c] = ps;
    for (const p of ps) { p.dev('tp', ...INN); p.dev('give stew', 3); p.dev('give relic', 2); } await r.run(0.6);
    for (const p of ps) { const id = await r.speak(p, BRAM); for (const item of ['bread', 'bell', 'wine', 'spice', 'axe', 'salt']) await r.act(p, { t: 'buy', npc: id, item }, 0.1); for (const item of ['stew', 'relic', 'turnip', 'coin', 'bolt', 'stew', 'stew']) await r.act(p, { t: 'sell', npc: id, item }, 0.1); for (let i = 0; i < 4; i++) await r.act(p, { t: 'haggle', npc: id }, 0.1); for (const item of ['bread', 'wood', 'bandage']) await r.act(p, { t: 'buy', npc: id, item }, 0.1); }
    m.send({ t: 'give', to: s.id, item: 'coin' }); s.send({ t: 'give', to: f.id, item: 'bolt' }); c.send({ t: 'give', to: m.id, item: 'turnip' }); f.send({ t: 'give', to: 999, item: 'coin' }); await r.run(0.3);
    for (const p of [m, s]) { p.dev('give coin', 400); p.dev('tp', 24.6, -14.4); } await r.run(0.6);
    for (const p of [m, s]) { const id = await r.speak(p, 'Harrow the Smith'); for (let i = 0; i < 4; i++) await r.act(p, { t: 'haggle', npc: id }, 0.1); for (const item of ['spear', 'spear', 'crossbow', 'bolt', 'bolt', 'bolt', 'bolt', 'silver']) await r.act(p, { t: 'buy', npc: id, item }, 0.1); }
    m.dev('tp', -23.2, 11); await r.run(0.6); { const id = await r.speak(m, 'Mother Tansy'); for (const item of ['spice', 'silver', 'rowan', 'oil']) await r.act(m, { t: 'buy', npc: id, item }, 0.1); m.dev('tp', 0, -30); await r.act(m, { t: 'buy', npc: id, item: 'oil' }); }
    // The next day the terms are forgotten, and pepper is dear at the abbey.
    await r.run(75); m.dev('tp', abbey.x - 8, abbey.z + 13.4); await r.run(0.6); { const id = await r.speak(m, 'Sister Hale'); await r.act(m, { t: 'haggle', npc: id }, 0.1); for (const item of ['spice', 'wine', 'bread']) await r.act(m, { t: 'sell', npc: id, item }, 0.1); await r.act(m, { t: 'buy', npc: id, item: 'relic' }); }
    r.finish(); }

  // Gathering, camping, cooking and eating, and what spoils a pot.
  { const r = start('cooking', { cycle: LONG_DAY, seed: 12 }), c = await r.join('Kit', 'cook'), f = await r.join('Fen', 'farmer'); const spot = buildForage(map).find((g) => g.item === 'mushroom' && !r.s.obstacles.blocked(g.x + 1, g.z, 0.5))!;
    f.dev('tp', spot.x + 1, spot.z); await r.run(0.8); { const e = f.see((q) => q.k === 'gather' && q.n === 'mushroom')!; await r.act(f, { t: 'interact', id: e.id }); await r.act(f, { t: 'interact', id: e.id }); }
    for (const p of [c, f]) { p.dev('road', 1240); p.dev('give wood', 6); p.dev('food', 30); for (const i of ['turnip', 'mushroom', 'pork', 'yarrow']) p.dev(`give ${i}`, 4); } await r.run(0.3);
    await r.act(c, { t: 'camp' }); await r.act(f, { t: 'camp' }); await r.act(f, { t: 'cook', recipe: 'stew' }); for (const recipe of ['stew', 'broth', 'pottage']) await r.act(c, { t: 'cook', recipe }, 4.3);
    await r.act(c, { t: 'cook', recipe: 'stew' }, 1); await r.run(1, () => c.move(0, 1)); for (const item of ['broth', 'stew', 'stew', 'turnip', 'pottage', 'bread', 'yarrow', 'bandage']) await r.act(c, { t: 'use', item }, 1.3); await r.act(c, { t: 'give', to: f.id, item: 'stew' });
    f.dev('food', 0); await r.run(20); await r.act(f, { t: 'use', item: 'berries' }, 1.3); await r.act(f, { t: 'use', item: 'mushroom' }, 1.3); r.finish(); }

  // The whole expedition by its landmarks.
  { const r = start('expedition', { cycle: LONG_DAY, seed: 4 }), a = await r.join('Quin', 'farmer'), b = await r.join('Rue', 'merchant'); const at = async (x: number, z: number): Promise<void> => { a.dev('tp', x, z); b.dev('tp', x + 1.2, z); await r.run(0.7); };
    await at(22.8, 9); await r.speak(a, 'Captain Ysolde'); await r.speak(a, 'Captain Ysolde'); await r.speak(b, 'Captain Ysolde'); await at(0, -130);
    for (const q of map.clues) { await at(q.x, q.z); await r.act(a, { t: 'interact', id: a.see((e) => e.n === q.id)!.id }); }
    await at(abbey.x, abbey.z + 11); await r.speak(a, 'Prior Anselm'); await r.speak(b, 'Prior Anselm'); await r.speak(b, 'Prior Anselm'); r.finish(); }

  // An old character without a calling comes back, drops out, returns under another name, and a fifth is refused.
  { const p = road.at(1500), old: CharacterSave = { name: 'Old', hp: 80, weapon: 'spear', weapons: ['sword', 'spear'], inv: { coin: 333, bread: 2, bandage: 2, oil: 2 }, lore: { hound: [1] }, x: p.x, y: 0, z: p.z, oil: 50 }, token = 'a'.repeat(36);
    const r = start('returning', { cycle: { daylight: 30, twilight: 5, night: 60 }, seed: 6, characters: { [token]: old }, world: { t: 0.5, day: 7, stage: 3, weather: 'mist', purses: { innkeep: 12 }, taken: [[0, 5], [3, 900], [40, 2]] } }); await r.s.restore();
    const a = await r.join('Old', 'farmer', token); await r.run(0.2); a.send({ t: 'lantern' }); await r.act(a, { t: 'use', item: 'bandage' }, 1.3); await r.act(a, { t: 'use', item: 'oil' }, 1.3); await r.act(a, { t: 'use', item: 'oil' }, 1.3); await r.run(12, (k) => travel(a, map, k, 1)); r.leave(a); await r.run(10);
    const b = await r.join('Renamed', 'soldier', token); await r.run(12, (k) => travel(b, map, k, 1)); for (const n of ['One', 'Two', 'Three', 'Four']) await r.join(n, 'cook'); await r.run(2); r.leave(r.players[2]); await r.run(125); r.finish(); }
}
