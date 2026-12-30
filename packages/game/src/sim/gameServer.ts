import { World, type Store } from '@nocturne/engine/ecs/ecs';
import type { Noise } from '@nocturne/engine/ai/perception';
import type { Transport } from '@nocturne/engine/networking/transport';
import { DEFAULT_CYCLE, HUNGER, MOVE, SIM, STAMINA, SURVIVAL, type DayCycleConfig } from '@tln/shared/config';
import { clamp, dist2, makeRng, range, wrapAngle, type Rng } from '@tln/shared/math';
import { BTN, ClientMsg, PROTOCOL_VERSION, WEAPON_IDS, type ClassId, type EntityKind, type EntityState, type GameEvent, type InputCmd, type ItemId, type Phase, type RecipeId, type SelfState, type ServerMsg, type Weather, type WeaponId } from '@tln/shared/protocol';
import { CLASSES, GREETINGS } from '../classes/classes';
import { attackFor, WEAPONS } from '../combat/weapons';
import { Beast, type BeastWorld, type Prey } from '../creatures/beast';
import { CREATURES } from '../creatures/defs';
import { CLUES } from '../quests/lore';
import { EXPEDITION, questState } from '../quests/expedition';
import { npcDefs, type NpcDef } from '../settlements/npcs';
import { ITEMS, RECIPES } from '../survival/items';
import { buyPrice, HAGGLE, handful, lot, sellPrice, stockOf, type Deal } from '../survival/trade';
import { buildForage, openGround } from '../world/forage';
import { SPAWN } from '../world/gravehaven';
import type { WorldMap } from '../world/worldMap';
import { DayClock } from './clock';
import { CollisionWorld } from './collision';
import { newBody, stepBody, type Body, type MoveFn } from './movement';
import { Obstacles } from './obstacles';

export type ServerTransport = Transport<ServerMsg, unknown>;

export interface CharacterSave { name: string; hp: number; weapon: WeaponId; weapons: WeaponId[]; inv: Partial<Record<ItemId, number>>; lore: Record<string, number[]>; x: number; y: number; z: number; oil: number; /** Absent in characters made before callings existed. */ cls?: ClassId; food?: number; sated?: number; deals?: Record<string, Deal> }
export interface WorldSave { t: number; day: number; stage: number; weather: Weather; /** Coin that each trader has left on this day. */ purses?: Record<string, number>; /** Gathered spots, and seconds until each grows back. */ taken?: [number, number][] }
export interface Persistence {
  loadCharacter(token: string): Promise<CharacterSave | null>;
  saveCharacter(token: string, c: CharacterSave): void;
  loadWorld(): Promise<WorldSave | null>;
  saveWorld(w: WorldSave): void;
}
export interface GameServerOptions { cycle?: DayCycleConfig; persistence?: Persistence; dev?: boolean; seed?: number }

interface Player {
  id: number; token: string; name: string; net: ServerTransport | null; leftAt: number;
  b: Body; move: MoveFn; dispose(): void;
  hp: number; oil: number; lantern: boolean; weapons: WeaponId[]; inv: Partial<Record<ItemId, number>>; lore: Record<string, number[]>;
  queue: InputCmd[]; ack: number; budget: number; btn: number;
  struck: Set<number>; fired: boolean; silver: number; lastHurt: number; downAt: number;
  revive: { target: number; t: number } | null; useT: number; camp: { x: number; z: number; id: number } | null;
  noiseT: number; talk: Record<string, number>; region: string;
  cls: ClassId; food: number; sated: number; deals: Record<string, Deal>; pot: { recipe: RecipeId; t: number } | null;
}
interface Thing { kind: EntityKind; x: number; y: number; z: number; yaw: number; n?: string; l?: number; a: string; at: number; ttl?: number; amount?: number; owner?: number; respawn?: number; vx?: number; vy?: number; vz?: number; dmg?: number; silver?: boolean; /** Only this calling can see or take it. */ only?: ClassId; /** Checked against trunks and walls. */ settled?: boolean }
interface Npc { def: NpcDef; x: number; z: number; y: number; yaw: number; speed: number; goal: { x: number; z: number } | null; wait: number; inside: boolean; /** Coin this trader will still spend today. */ purse: number; purseDay: number;
  /** Turning speed, and where to face while standing. */ spin: number; face: number; stuck: number; /** Speaking until this time, to this player. */ talk: number; to: number }

const TICK_NOISE = 0.5;
/** What each trader can spend in a day, whoever is selling. */
const PURSE = 160;
const round = (v: number, p = 100): number => Math.round(v * p) / p;

/**
 * The authoritative game. It runs on a dedicated headless server for multiplayer and inside the
 * page for solo play. It has no knowledge of rendering, sockets or storage engines.
 */
export class GameServer implements BeastWorld {
  readonly clock: DayClock;
  readonly rng: Rng;
  readonly obstacles: Obstacles;
  readonly collision: CollisionWorld;
  now = 0; tickNo = 0;
  weather: Weather = 'overcast';
  wet = 0.35;
  gateOpen = true;
  stage = 0;
  menace = 1;
  prey: Prey[] = [];
  noises: Noise[] = [];
  readonly players = new Map<number, Player>();
  private readonly ecs = new World();
  private readonly things: Store<Thing>;
  private readonly beasts: Store<Beast>;
  private readonly npcs: Store<Npc>;
  private events: { ev: GameEvent; x?: number; z?: number }[] = [];
  private phase0: Phase = 'day';
  private weatherT = 240;
  private calmUntil = 0;
  private bell = 0;
  /** Every place where something can be gathered, always in the same order. */
  private readonly spots: number[] = [];
  private readonly dev: boolean;
  private readonly store?: Persistence;

  constructor(readonly map: WorldMap, opts: GameServerOptions = {}) {
    this.clock = new DayClock({ ...(opts.cycle ?? DEFAULT_CYCLE) });
    this.rng = makeRng(opts.seed ?? 1337);
    this.dev = opts.dev ?? false;
    this.store = opts.persistence;
    this.obstacles = new Obstacles(map);
    this.collision = new CollisionWorld(map);
    this.things = this.ecs.define('thing'); this.beasts = this.ecs.define('beast'); this.npcs = this.ecs.define('npc');
    for (const t of map.territories) { const e = this.ecs.create(); const b = new Beast(e, CREATURES[t.creature], t, this); b.x = t.x; b.z = t.z; this.beasts.set(e, b); }
    for (const d of npcDefs(map)) this.npcs.set(this.ecs.create(), { def: d, x: d.x, z: d.z, y: map.height(d.x, d.z), yaw: d.yaw, speed: 0, goal: null, wait: this.rng() * 6, inside: false, purse: PURSE, purseDay: 0, spin: 0, face: d.yaw, stuck: 0, talk: 0, to: 0 });
    for (const g of map.gather) this.spots.push(this.thing({ kind: 'gather', x: g.x, z: g.z, n: g.item, amount: g.n, yaw: this.rng() * 6 }));
    for (const g of buildForage(map)) this.spots.push(this.thing({ kind: 'gather', x: g.x, z: g.z, n: g.item, amount: g.n, yaw: (g.x * 7 + g.z) % 6.28, only: 'farmer' }));
    for (const c of map.clues) this.thing({ kind: 'clue', x: c.x, z: c.z, n: c.id });
  }

  async restore(): Promise<void> {
    const w = await this.store?.loadWorld();
    if (w) { this.clock.t = w.t; this.clock.day = w.day; this.stage = w.stage; this.weather = w.weather; this.phase0 = this.clock.phase; if (this.clock.phase === 'night') this.nightfall(); this.setGate(this.clock.phase !== 'night'); }
    // Without these, loading a saved world again would refill every trader's purse and every patch of herbs.
    for (const n of this.npcs.dense) { const left = w?.purses?.[n.def.id]; if (left !== undefined) { n.purse = left; n.purseDay = this.clock.day; } }
    for (const [i, s] of w?.taken ?? []) { const t = this.things.get(this.spots[i]); if (t) { t.amount = 0; t.respawn = this.now + s; } }
  }

  // --- Connections -------------------------------------------------------------------------

  connect(net: ServerTransport): void {
    let p: Player | null = null, joining = false, strikes = 0, gone = false;
    const left = (): void => { gone = true; if (p && p.net === net) { p.net = null; p.leftAt = this.now; p.btn = 0; p.queue.length = 0; this.save(p); } };
    net.onMessage = (raw) => {
      const r = ClientMsg.safeParse(raw);
      if (!r.success) { if (++strikes > 20) net.close(); return; }
      if (r.data.t === 'join') {
        if (p || joining) return;
        joining = true;
        void this.join(net, r.data).then((v) => { p = v; joining = false; if (gone) left(); });
      } else if (p && p.net === net) this.handle(p, r.data);
    };
    net.onClose = left;
  }

  private async join(net: ServerTransport, m: Extract<ClientMsg, { t: 'join' }>): Promise<Player | null> {
    if (m.v !== PROTOCOL_VERSION) { net.send({ t: 'refused', why: 'Your game is a different version from this server.' }); return null; }
    const name = m.name.replace(/[^\p{L}\p{N} '’-]/gu, '').trim().slice(0, 20) || 'Traveller';
    const token = m.token && /^[a-f0-9-]{36}$/.test(m.token) ? m.token : crypto.randomUUID(), here = (): Player | undefined => [...this.players.values()].find((q) => q.token === token);
    let p = here();
    // Loading takes time, and the same traveller may arrive twice in it. Look again afterwards, or there would be two of them, each with the whole pack.
    const s = p ? null : ((await this.store?.loadCharacter(token)) ?? null);
    p = here();
    if (p) { p.net?.close(); p.net = net; p.ack = 0; p.queue.length = 0; p.name = name; } else {
      if (this.players.size >= SIM.maxPlayers) {
        // A slot held for someone who dropped out can be reclaimed.
        const gone = [...this.players.values()].find((q) => !q.net);
        if (!gone) { net.send({ t: 'refused', why: 'This company already has four travellers.' }); return null; }
        this.remove(gone);
      }
      const id = this.ecs.create(), k = this.players.size;
      const x = s?.x ?? SPAWN.x + (k % 2 ? 1.6 : -1.6) * Math.ceil(k / 2), z = s?.z ?? SPAWN.z - k * 0.4;
      const b = newBody(x, Math.max(s?.y ?? 0, this.obstacles.ground(x, z)) + 0.05, z, SPAWN.yaw), mv = this.collision.mover();
      const cls = s?.cls ?? m.cls ?? 'soldier', C = CLASSES[cls];
      // Characters from before callings existed keep what they had, and gain the arms of the one they choose.
      const weapons = [...new Set([...(s?.cls ? [] : C.weapons), ...(s?.weapons ?? [])])];
      b.weapon = s && weapons.includes(s.weapon) ? s.weapon : C.weapons[0]; b.cls = cls;
      p = { id, token, name, net, leftAt: 0, b, move: mv.move, dispose: mv.dispose, hp: s?.hp ?? 100, oil: s?.oil ?? SURVIVAL.lanternOilMax, lantern: false, weapons, inv: s?.inv ?? { ...C.kit }, lore: s?.lore ?? {}, queue: [], ack: 0, budget: SIM.inputBudgetMax, btn: 0, struck: new Set(), fired: false, silver: 0, lastHurt: -99, downAt: 0, revive: null, useT: 0, camp: null, noiseT: 0, talk: {}, region: '', cls, food: s?.food ?? 80, sated: s?.sated ?? 0, deals: s?.deals ?? {}, pot: null };
      this.players.set(id, p);
      this.collision.update(this.foci());
      this.toastAll(`${p.name} the ${C.name.toLowerCase()} joins the company.`, id);
    }
    net.send({ t: 'welcome', id: p.id, token: p.token, cycle: this.clock.cfg, lore: p.lore, tick: this.tickNo });
    return p;
  }
  private remove(p: Player): void { this.save(p); p.dispose(); this.players.delete(p.id); this.ecs.destroy(p.id); }
  private save(p: Player): void {
    this.store?.saveCharacter(p.token, { name: p.name, hp: Math.max(25, p.hp), weapon: p.b.weapon, weapons: p.weapons, inv: p.inv, lore: p.lore, x: p.b.x, y: p.b.y, z: p.b.z, oil: p.oil, cls: p.cls, food: p.food, sated: p.sated, deals: p.deals });
  }
  saveAll(): void {
    for (const p of this.players.values()) this.save(p);
    if (!this.store) return;
    const purses: Record<string, number> = {}, taken: [number, number][] = [];
    for (const n of this.npcs.dense) if (n.def.shop && n.purseDay === this.clock.day) purses[n.def.id] = n.purse;
    this.spots.forEach((id, i) => { const t = this.things.get(id); if (t && !t.amount) taken.push([i, Math.max(0, Math.round((t.respawn ?? 0) - this.now))]); });
    this.store.saveWorld({ t: this.clock.t, day: this.clock.day, stage: this.stage, weather: this.weather, purses, taken });
  }

  // --- Client requests: everything is validated here ----------------------------------------

  private handle(p: Player, m: ClientMsg): void {
    switch (m.t) {
      case 'input': for (const c of m.cmds) if (c.seq > p.ack && c.seq > (p.queue[p.queue.length - 1]?.seq ?? 0) && p.queue.length < 30) p.queue.push(c); break;
      case 'ping': p.net?.send({ t: 'pong', c: m.c }); break;
      case 'lantern': if (this.can(p)) { p.lantern = !p.lantern && p.oil > 0; } break;
      case 'equip': if (this.can(p) && p.weapons.includes(m.weapon)) p.b.weapon = m.weapon; break;
      case 'interact': this.interact(p, m.id); break;
      case 'use': if (this.can(p)) this.use(p, m.item); break;
      case 'camp': if (this.can(p)) this.makeCamp(p); break;
      case 'buy': this.buy(p, m.npc, m.item); break;
      case 'sell': this.sell(p, m.npc, m.item); break;
      case 'haggle': this.haggle(p, m.npc); break;
      case 'cook': if (this.can(p)) this.startCooking(p, m.recipe); break;
      case 'give': {
        const q = this.players.get(m.to);
        if (q && q !== p && this.can(p)) this.give(p, q, m.item);
        break;
      }
      case 'dev': if (this.dev) this.devCmd(p, m.cmd, m.a ?? 0, m.b ?? 0); break;
      case 'join': break;
    }
  }
  private give(p: Player, q: Player, item: ItemId): void {
    const have = p.inv[item] ?? 0, room = this.cap(q, item) - (q.inv[item] ?? 0), n = Math.min(handful(item), have, room), what = ITEMS[item].name.toLowerCase();
    if (have < 1) return;
    if (!q.net || dist2(p.b.x, p.b.z, q.b.x, q.b.z) > 4.5) { this.toast(p, `${q.name} is too far away.`); return; }
    if (n < 1) { this.toast(p, `${q.name} can carry no more of that.`); return; }
    this.take(p, item, n); this.gain(q, item, n);
    const count = n > 1 ? ` ×${n}` : '';
    this.toast(q, `${p.name} hands you ${what}${count}.`); this.toast(p, `You hand ${q.name} ${what}${count}.`);
  }
  private can(p: Player): boolean { return p.hp > 0 && (p.b.act === 'move' || p.b.act === 'block'); }
  private take(p: Player, item: ItemId, n: number): boolean { const h = p.inv[item] ?? 0; if (h < n) return false; p.inv[item] = h - n; return true; }
  private gain(p: Player, item: ItemId, n: number): number { const h = p.inv[item] ?? 0, g = Math.max(0, Math.min(n, this.cap(p, item) - h)); p.inv[item] = h + g; return g; }
  private cap(p: Player, item: ItemId): number { const { max } = ITEMS[item]; return max === 1 || item === 'coin' ? max : Math.floor(max * CLASSES[p.cls].pack); }
  private toast(p: Player, text: string): void { this.events.push({ ev: { e: 'toast', text, to: p.id } }); }
  private toastAll(text: string, except = 0): void { for (const p of this.players.values()) if (p.id !== except) this.toast(p, text); }

  private interact(p: Player, id: number): void {
    if (!this.can(p)) return;
    const near = (x: number, z: number, r = 3.4): boolean => dist2(p.b.x, p.b.z, x, z) <= r;
    const npc = this.npcs.get(id);
    if (npc && near(npc.x, npc.z) && !npc.inside) {
      const hail = GREETINGS[npc.def.id]?.[p.cls];
      if (hail && !p.talk[`hail:${npc.def.id}`]) {
        p.talk[`hail:${npc.def.id}`] = 1;
        this.events.push({ ev: { e: 'say', id, name: npc.def.name, text: hail }, x: npc.x, z: npc.z });
        if (npc.def.shop) this.openShop(p, id, npc);
        this.trigger(`talk:${npc.def.id}`);
        return;
      }
      const d = npc.def, set = this.clock.phase === 'night' && d.lines.night ? d.lines.night : d.lines.day, i = p.talk[d.id] ?? 0;
      p.talk[d.id] = i + 1;
      this.events.push({ ev: { e: 'say', id, name: d.name, text: set[i % set.length] }, x: npc.x, z: npc.z });
      this.sound(`say_${d.voice ?? d.id}_${set === d.lines.night ? 'n' : 'd'}${i % set.length}`, npc.x, npc.y + 1.6, npc.z, 1);
      if (d.shop) this.openShop(p, id, npc);
      this.trigger(`talk:${d.id}`);
      return;
    }
    const q = this.players.get(id);
    if (q && q !== p && q.hp <= 0 && near(q.b.x, q.b.z, 2.6)) { p.revive = { target: id, t: 0 }; return; }
    const t = this.things.get(id);
    if (!t || !near(t.x, t.z) || (t.only && t.only !== p.cls)) return;
    if (t.kind === 'gather' && (t.amount ?? 0) > 0) {
      const g = this.gain(p, t.n as ItemId, t.amount! + (p.cls === 'farmer' ? 1 : 0));
      if (!g) { this.toast(p, 'You can carry no more of that.'); return; }
      t.amount = 0; t.respawn = this.now + 1200;
      this.toast(p, `${ITEMS[t.n as ItemId].name} ×${g}`);
      if (t.n === 'wood') this.offend(t.x, t.z, 0.12);
    } else if (t.kind === 'clue') {
      const c = CLUES[t.n!];
      this.events.push({ ev: { e: 'say', id, name: c.title, text: c.text }, x: t.x, z: t.z });
      // Reading aloud: companions close by learn it too.
      for (const o of this.players.values()) if (dist2(o.b.x, o.b.z, t.x, t.z) < 10) for (const [entry, line] of c.teaches) {
        const l = (o.lore[entry] ??= []);
        if (!l.includes(line)) { l.push(line); this.events.push({ ev: { e: 'lore', entry, line, to: o.id } }); }
      }
      this.trigger(`clue:${t.n}`);
    } else if (t.kind === 'fire') {
      if (!this.take(p, 'wood', 1)) { this.toast(p, 'You have no wood to feed it.'); return; }
      t.l = Math.min(SURVIVAL.fireFuelMax, (t.l ?? 0) + SURVIVAL.fireFuelPerWood);
      p.camp = { x: t.x, z: t.z, id };
    }
  }
  // --- Trade ---------------------------------------------------------------------------------

  /** The trader a player may deal with, or null when out of reach, indoors or not a trader. */
  private trader(p: Player, id: number): { n: Npc; shop: string } | null {
    const n = this.npcs.get(id);
    if (!n?.def.shop || p.hp <= 0) return null;
    // Some traders wander. A stall that has stopped answering must say so.
    if (n.inside || dist2(p.b.x, p.b.z, n.x, n.z) > 5) { this.toast(p, `${n.def.name} is too far away.`); return null; }
    if (n.purseDay !== this.clock.day) { n.purseDay = this.clock.day; n.purse = PURSE; }
    return { n, shop: n.def.shop };
  }
  private deal(p: Player, n: Npc): Deal | undefined { const d = p.deals[n.def.id]; return d?.day === this.clock.day ? d : undefined; }
  private openShop(p: Player, npc: number, n: Npc, again = false): void {
    const t = this.trader(p, npc); if (!t) return;
    const d = this.deal(p, n), common = stockOf(t.shop, 'soldier');
    const sells = (Object.keys(p.inv) as ItemId[]).filter((i) => (p.inv[i] ?? 0) > 0).map((item) => ({ item, price: sellPrice(item, p.cls, t.shop, d) })).filter((q) => q.price > 0);
    this.events.push({ ev: { e: 'shop', npc, to: p.id, again, purse: n.purse, stock: stockOf(t.shop, p.cls).map((item) => ({ item, price: buyPrice(item, d), rare: common.includes(item) ? undefined : true })), sells, haggle: p.cls === 'merchant' ? { won: d?.won ?? 0, done: d?.done ?? false, sour: d?.sour ?? false } : undefined } });
  }
  private buy(p: Player, npcId: number, item: ItemId | WeaponId): void {
    const t = this.trader(p, npcId);
    if (!t || !stockOf(t.shop, p.cls).includes(item)) return;
    const cost = buyPrice(item, this.deal(p, t.n)), isW = (WEAPON_IDS as readonly string[]).includes(item);
    if (isW ? p.weapons.includes(item as WeaponId) : (p.inv[item as ItemId] ?? 0) >= this.cap(p, item as ItemId)) { this.toast(p, isW ? 'You have no need of another.' : 'You can carry no more of that.'); return; }
    if (!this.take(p, 'coin', cost)) { this.toast(p, 'Not enough coin.'); return; }
    if (isW) { p.weapons.push(item as WeaponId); if (p.hp > 0 && this.can(p)) p.b.weapon = item as WeaponId; if (item === 'crossbow') this.gain(p, 'bolt', 8); } else this.gain(p, item as ItemId, lot(item));
    this.openShop(p, npcId, t.n, true);
  }
  private sell(p: Player, npcId: number, item: ItemId): void {
    const t = this.trader(p, npcId); if (!t) return;
    const price = sellPrice(item, p.cls, t.shop, this.deal(p, t.n));
    if (!price || (p.inv[item] ?? 0) < 1) return;
    if (price > t.n.purse) { this.toast(p, 'They have no more coin to spend today.'); return; }
    if (!this.take(p, item, 1)) return;
    t.n.purse -= price; this.gain(p, 'coin', price);
    this.openShop(p, npcId, t.n, true);
  }
  /** Each push improves the terms, and each is likelier than the last to give offence. */
  private haggle(p: Player, npcId: number): void {
    const t = this.trader(p, npcId); if (!t || p.cls !== 'merchant') return;
    const d = this.deal(p, t.n) ?? { day: this.clock.day, won: 0, done: false, sour: false };
    if (d.done) return;
    const speak = (text: string): void => { this.events.push({ ev: { e: 'say', id: npcId, name: t.n.def.name, text }, x: t.n.x, z: t.n.z }); };
    if (this.rng() < HAGGLE.odds[d.won]) { d.won++; d.done = d.won >= HAGGLE.odds.length; speak(['', 'Fine. A little off, since you ask so nicely.', 'You will have the coat from my back. Go on, then.', 'Enough. That is my last word, and you may tell no one you had it from me.'][d.won]); } else { d.done = d.sour = true; d.won = 0; speak('Do I look like a fool to you? The price has gone up.'); }
    p.deals[t.n.def.id] = d;
    this.openShop(p, npcId, t.n, true);
  }

  // --- Food ----------------------------------------------------------------------------------

  private startCooking(p: Player, recipe: RecipeId): void {
    if (p.pot) return;
    const why = this.cannotCook(p, recipe);
    if (why) this.toast(p, why); else { p.pot = { recipe, t: 0 }; this.sound('fire', p.b.x, p.b.y + 0.5, p.b.z, 0.5); }
  }
  private cannotCook(p: Player, recipe: RecipeId): string {
    if (p.cls !== 'cook') return 'You would only burn it.';
    if (!this.fireNear(p.b.x, p.b.z, 3.6)) return 'You need a camp fire to cook on.';
    const { needs, makes } = RECIPES[recipe];
    if ((Object.keys(needs) as ItemId[]).some((i) => (p.inv[i] ?? 0) < needs[i]!)) return 'You do not have what that needs.';
    return (p.inv[recipe] ?? 0) + makes > this.cap(p, recipe) ? 'You can carry no more of that.' : '';
  }
  private stepBelly(p: Player, dt: number, speed: number): void {
    // Nobody grows hungry while their place is only being held for them.
    if (!p.net) return;
    if (p.sated > 0) p.sated = Math.max(0, p.sated - dt);
    else p.food = Math.max(0, p.food - HUNGER.drain * dt * (speed > 4.5 ? HUNGER.sprint : 1) * (p.cls === 'farmer' ? HUNGER.farmer : 1));
    const was = p.b.hungry; p.b.hungry = p.food < HUNGER.weak;
    if (p.b.hungry && !was) this.toast(p, 'You are weak with hunger.');
    if (p.food === 0 && p.hp > HUNGER.starveFloor) p.hp = Math.max(HUNGER.starveFloor, p.hp - HUNGER.starve * dt);
    if (!p.pot) return;
    // Walking off, being hit or losing the fire spoils nothing but the attempt.
    if (speed > 1 || p.b.act !== 'move' || this.cannotCook(p, p.pot.recipe)) { p.pot = null; this.toast(p, 'You leave the pot.'); return; }
    if ((p.pot.t += dt) < HUNGER.cookTime) return;
    const { recipe } = p.pot, { needs, makes } = RECIPES[recipe]; p.pot = null;
    for (const i of Object.keys(needs) as ItemId[]) this.take(p, i, needs[i]!);
    this.gain(p, recipe, makes);
    this.toast(p, `${ITEMS[recipe].name} ×${makes}`);
  }
  private use(p: Player, item: ItemId): void {
    const { b } = p, fx = b.x + Math.sin(b.yaw) * 1.4, fz = b.z + Math.cos(b.yaw) * 1.4;
    if (!(p.inv[item] ?? 0) || this.now < p.useT) return;
    const spend = (): boolean => { p.useT = this.now + 1.2; return this.take(p, item, 1); };
    switch (item) {
      case 'bandage': if (p.hp >= 100) this.toast(p, 'You have no wound to bind.'); else if (spend()) p.hp = Math.min(100, p.hp + 45); break;
      case 'oil': if (p.oil >= 95) this.toast(p, 'The lantern is full.'); else if (spend()) p.oil = Math.min(SURVIVAL.lanternOilMax, p.oil + 55); break;
      case 'silver': if (spend()) { p.silver = this.now + 240; this.toast(p, 'The edge takes a pale sheen.'); } break;
      case 'salt': if (spend()) this.thing({ kind: 'ward', x: b.x, z: b.z, ttl: SURVIVAL.wardDuration }); break;
      case 'tripwire': if (spend()) this.thing({ kind: 'tripwire', x: fx, z: fz, yaw: b.yaw, owner: p.id, ttl: 900 }); break;
      case 'bell': p.useT = this.now + 6; this.sound('bell', b.x, b.y + 1, b.z, 0.35); this.noise(b.x, b.z, 55, p.id);
        for (const c of this.beasts.dense) if (c.def.kind === 'voice' && !c.asleep && !['spent', 'gone', 'vanish', 'bared'].includes(c.fsm.state) && c.distTo(b) < 26 && !c.hidden) c.fsm.go(c, 'bared');
        break;
      case 'rowan': {
        if (!spend()) break;
        const w = this.beasts.dense.find((c) => c.def.kind === 'warden' && !c.asleep && c.distTo(b) < 22);
        if (w && w.fsm.state !== 'slam') { w.fsm.go(w, 'appeased'); this.toast(p, 'It bows its head. The wood goes quiet.'); } else this.toast(p, 'You lay the sprig down. Nothing answers.');
        break;
      }
      case 'wood': this.makeCamp(p); break;
      default: {
        const e = ITEMS[item].eat; if (!e) break;
        // Only refuse what would be wasted: a turnip mends nothing, so a full belly has no use for one.
        if ((p.food > 95 || !e.food) && (p.hp >= 100 || !e.heal) && (e.sated ?? 0) <= p.sated) { this.toast(p, 'You could not eat another bite.'); break; }
        if (!spend()) break;
        p.food = Math.min(HUNGER.max, p.food + e.food); p.hp = Math.max(p.hp, Math.min(100, p.hp + e.heal)); p.sated = Math.max(p.sated, e.sated ?? 0); if (e.breath) b.st = STAMINA.max;
        if (e.sated) this.toast(p, 'Warm all the way through. That will last.');
      }
    }
  }
  private makeCamp(p: Player): void {
    const { b } = p, x = b.x + Math.sin(b.yaw) * 1.8, z = b.z + Math.cos(b.yaw) * 1.8;
    if (this.map.isSanctuary(b.x, b.z)) { this.toast(p, 'Not inside the walls.'); return; }
    if (this.obstacles.blocked(x, z, 0.7) || this.map.terrain.slope(x, z) > 0.45 || this.obstacles.onBridge(x, z)) { this.toast(p, 'The ground here will not hold a fire.'); return; }
    if (this.fireNear(x, z, 6)) { this.toast(p, 'There is a fire here already.'); return; }
    if (!this.take(p, 'wood', SURVIVAL.fireStartWood)) { this.toast(p, `A camp needs ${SURVIVAL.fireStartWood} pieces of firewood.`); return; }
    const id = this.thing({ kind: 'fire', x, z, yaw: b.yaw, l: SURVIVAL.fireStartWood * SURVIVAL.fireFuelPerWood });
    p.camp = { x, z, id };
    this.offend(x, z, 0.3);
  }
  private devCmd(p: Player, cmd: string, a: number, c: number): void {
    const [k, v] = cmd.split(' ');
    if (k === 'time') this.clock.t = clamp(a, 0, 0.9999);
    else if (k === 'weather') { this.weather = v as Weather; this.weatherT = 9999; this.wet = v === 'rain' || v === 'storm' ? 1 : v === 'clear' ? 0.15 : 0.5; }
    else if (k === 'tp') { p.b.x = a; p.b.z = c; p.b.y = this.obstacles.ground(a, c) + 0.2; p.b.vx = p.b.vz = 0; this.collision.update(this.foci()); }
    else if (k === 'road') { const r = this.map.terrain.road.at(a); this.devCmd(p, 'tp', r.x, r.z); }
    else if (k === 'food') { p.food = clamp(a, 0, 100); p.sated = c; }
    else if (k === 'give') this.gain(p, v as ItemId, a || 5);
    else if (k === 'stage') this.stage = a;
    else if (k === 'god') p.hp = 1e6;
    else if (k === 'summon') { const s = this.beasts.dense.find((q) => q.def.kind === v); if (s) { s.asleep = false; s.hidden = false; s.home = { ...s.home, x: p.b.x, z: p.b.z, radius: 400 }; s.x = p.b.x + Math.sin(a) * (c || 12); s.z = p.b.z + Math.cos(a) * (c || 12); s.y = this.obstacles.ground(s.x, s.z); s.target = p.id; s.mem.note(p.id, p.b.x, p.b.z, this.now, 1); s.drive = 0.95; this.calmUntil = 0; } }
  }

  // --- World services used by creatures -----------------------------------------------------

  get phase(): Phase { return this.clock.phase; }
  get ambient(): number { return this.clock.light * 0.9 + 0.08; }
  fireNear(x: number, z: number, r: number): { x: number; z: number; d: number } | null {
    let best: { x: number; z: number; d: number } | null = null;
    for (const t of this.things.dense) if (t.kind === 'fire' && (t.l ?? 0) > 0) { const d = dist2(t.x, t.z, x, z); if (d < (best?.d ?? r)) best = { x: t.x, z: t.z, d }; }
    return best;
  }
  wardAt(x: number, z: number): boolean { return this.things.dense.some((t) => t.kind === 'ward' && dist2(t.x, t.z, x, z) < SURVIVAL.wardRadius); }
  sanctuary(x: number, z: number): boolean { return this.map.isSanctuary(x, z); }
  sound(s: string, x: number, y: number, z: number, v: number): void { this.events.push({ ev: { e: 'sound', s, x: round(x), y: round(y), z: round(z), v }, x, z }); }
  say(b: Beast, name: string, text: string): void { this.events.push({ ev: { e: 'say', id: b.id, name, text }, x: b.x, z: b.z }); }
  climax(): void { this.calmUntil = this.now + 45 + this.rng() * 70; }
  mayAttack(): boolean { return this.now > this.calmUntil; }
  noise(x: number, z: number, loud: number, by: number): void { this.noises.push({ x, z, loud, t: this.now, by }); }
  private offend(x: number, z: number, amount: number): void { for (const b of this.beasts.dense) if (b.def.kind === 'warden' && dist2(x, z, b.home.x, b.home.z) < b.home.radius) b.drive = clamp(b.drive + amount); }

  /** Resolve a creature's blow. Returns damage dealt, or -1 when it was parried. */
  strike(b: Beast, reach: number, arc: number, dmg: number, o: { snuff?: boolean; blockable?: boolean } = {}): number {
    let total = 0;
    for (const p of this.players.values()) {
      if (p.hp <= 0 || !p.net) continue;
      const d = b.distTo(p.b);
      if (d > reach + MOVE.radius || (d > 1 && b.facing(p.b) > arc) || Math.abs(p.b.y - b.y) > 2.5) continue;
      if (p.b.act === 'dodge' && p.b.actT >= MOVE.dodgeInvuln[0] && p.b.actT <= MOVE.dodgeInvuln[1]) continue;
      let n = dmg, r: 'hit' | 'block' | 'parry' = 'hit';
      const guard = p.b.act === 'block' && Math.abs(wrapAngle(Math.atan2(b.x - p.b.x, b.z - p.b.z) - p.b.yaw)) < 1.1 && o.blockable !== false;
      if (guard) {
        if (p.b.actT < CLASSES[p.cls].parry) { this.hit(b.id, p.id, 0, b.x, b.y + 1, b.z, 'parry'); this.sound('parry', p.b.x, p.b.y + 1.2, p.b.z, 1); return -1; }
        n *= WEAPONS[p.b.weapon].blockMul * CLASSES[p.cls].guard; r = 'block'; p.b.st -= STAMINA.blockHit; p.b.stDelay = 0.8;
        if (p.b.st <= 0) { p.b.st = 0; p.b.act = 'stagger'; p.b.actT = 0; n = dmg * 0.7; }
      } else { p.b.act = 'stagger'; p.b.actT = 0; if (o.snuff && p.lantern) { p.lantern = false; this.toast(p, 'Your lantern gutters out.'); } }
      n *= CLASSES[p.cls].hide;
      this.hurt(p, n); total += n;
      this.hit(p.id, b.id, n, p.b.x, p.b.y + 1.1, p.b.z, r);
      this.sound(r === 'block' ? 'parry' : 'flesh', p.b.x, p.b.y + 1.1, p.b.z, 0.8);
    }
    return total;
  }
  private hit(id: number, by: number, dmg: number, x: number, y: number, z: number, r: 'hit' | 'block' | 'parry' | 'immune'): void { this.events.push({ ev: { e: 'hit', id, by, dmg: Math.round(dmg), x: round(x), y: round(y), z: round(z), r }, x, z }); }
  private hurt(p: Player, n: number): void {
    if (p.hp <= 0) return;
    p.hp -= n; p.lastHurt = this.now; p.revive = null; p.pot = null;
    if (p.hp <= 0) { p.hp = 0; p.b.act = 'down'; p.b.actT = 0; p.downAt = this.now; p.lantern = false; this.events.push({ ev: { e: 'death', id: p.id } }); this.toastAll(`${p.name} has fallen.`, p.id); }
  }

  // --- Simulation ---------------------------------------------------------------------------

  private thing(t: Partial<Thing> & Pick<Thing, 'kind' | 'x' | 'z'>): number {
    const id = this.ecs.create();
    this.things.set(id, { y: this.obstacles.ground(t.x, t.z), yaw: 0, a: 'idle', at: this.now, ...t, ...(t.ttl ? { ttl: this.now + t.ttl } : {}) });
    return id;
  }
  private foci(): { x: number; z: number }[] { return [...this.players.values()].map((p) => p.b); }

  tick(): void {
    const dt = SIM.dt;
    this.now += dt; this.tickNo++;
    this.clock.advance(dt);
    const ph = this.clock.phase;
    if (ph !== this.phase0) { this.phase0 = ph; this.onPhase(ph); }
    this.stepWeather(dt);
    if (this.tickNo % 10 === 0) this.collision.update(this.foci(), 6);
    this.noises = this.noises.filter((n) => this.now - n.t < TICK_NOISE);
    for (const p of this.players.values()) this.stepPlayer(p, dt);
    this.updatePrey();
    this.stepBeasts(dt);
    this.stepNpcs(dt);
    this.stepThings(dt);
    this.ecs.flush();
    if (this.tickNo % SIM.snapshotEvery === 0) this.broadcast();
    if (this.tickNo % (SIM.tickRate * 30) === 0) this.saveAll();
  }

  private onPhase(ph: Phase): void {
    this.events.push({ ev: { e: 'phase', phase: ph } });
    if (ph === 'dusk') this.bell = this.now + 4;
    if (ph === 'night') { this.sound('gate_call', 0, 30, -112, 1); this.setGate(false); this.nightfall(); }
    if (ph === 'day') this.setGate(true);
  }
  private setGate(open: boolean): void { if (open === this.gateOpen) return; this.gateOpen = open; this.collision.setGate(open); this.sound('gate', 0, 27, -118, 1); }
  /** The encounter director decides what kind of night this is, and where each creature wakes. */
  private nightfall(): void {
    const roll = this.rng();
    this.menace = roll < 0.22 ? 0.15 : roll < 0.8 ? 1 : 1.5;
    if (this.weather === 'storm') this.menace *= 1.15;
    this.calmUntil = this.now + 40 + this.rng() * 60;
    for (const b of this.beasts.dense) {
      if (b.def.kind !== 'warden' && this.rng() > 0.35 + this.menace * 0.5) continue;
      for (let i = 0; i < 20; i++) {
        const a = this.rng() * 6.283, d = b.def.kind === 'warden' ? 4 + this.rng() * b.home.radius * 0.25 : Math.sqrt(this.rng()) * b.home.radius;
        const x = b.home.x + Math.sin(a) * d, z = b.home.z + Math.cos(a) * d;
        if (this.obstacles.blocked(x, z, b.def.radius) || this.sanctuary(x, z)) continue;
        // Nothing wakes close to anyone.
        if ([...this.players.values()].some((p) => dist2(p.b.x, p.b.z, x, z) < 55)) continue;
        b.x = x; b.z = z; b.y = this.obstacles.ground(x, z); b.hp = Math.max(b.hp, b.def.hp * 0.7); b.asleep = false; b.hidden = b.def.kind === 'voice'; b.drive = b.def.kind === 'warden' ? b.drive : 0; b.flag = false; b.goal = null; b.mem.seen.clear();
        b.fsm.state = b.def.initial; b.fsm.start(b);
        break;
      }
    }
  }
  private stepWeather(dt: number): void {
    this.weatherT -= dt;
    if (this.weatherT <= 0) {
      const next: Record<Weather, Weather[]> = { clear: ['clear', 'overcast', 'overcast'], overcast: ['clear', 'mist', 'rain', 'overcast'], mist: ['overcast', 'mist', 'rain'], rain: ['overcast', 'rain', 'storm', 'mist'], storm: ['rain', 'rain'] };
      const o = next[this.weather];
      this.weather = o[Math.floor(this.rng() * o.length)]; this.weatherT = range(this.rng, 150, 420);
    }
    const target = this.weather === 'rain' || this.weather === 'storm' ? 1 : this.weather === 'mist' ? 0.5 : 0.15;
    this.wet += (target - this.wet) * dt * (target > this.wet ? 0.03 : 0.006);
    if (this.bell && this.now > this.bell) { this.sound('bell', 0, 60, 34, 1); this.bell = this.clock.phase === 'dusk' && this.rng() < 0.94 ? this.now + 14 : 0; }
  }

  private stepPlayer(p: Player, dt: number): void {
    const { b } = p;
    p.budget = Math.min(SIM.inputBudgetMax, p.budget + 1);
    if (p.hp > 0) {
      // Commands are metered against real time, so sending faster does not move faster.
      let n = 0;
      while (p.queue.length && n < SIM.maxInputsPerTick && p.budget >= 1) {
        const c = p.queue.shift()!;
        p.ack = c.seq; p.btn = c.btn; p.budget--; n++;
        const act0 = b.act, t0 = b.actT;
        stepBody(b, c, p.move);
        if (b.act !== act0 || b.actT < t0) { p.struck.clear(); p.fired = false; if (attackFor(b.weapon, b.act)) this.sound('swing', b.x, b.y + 1.2, b.z, 0.6); }
        this.playerAttack(p);
      }
    } else {
      const c = p.queue[p.queue.length - 1]; if (c) p.ack = c.seq; p.queue.length = 0;
      b.actT += dt;
      const helpers = [...this.players.values()].some((q) => q !== p && q.net && q.hp > 0);
      if (this.now - p.downAt > (helpers ? SURVIVAL.bleedOut : 6)) this.respawn(p);
    }
    if (p.lantern) { p.oil = Math.max(0, p.oil - SURVIVAL.lanternBurn * dt); if (p.oil === 0) { p.lantern = false; this.toast(p, 'The lantern burns dry.'); } }
    const sp = Math.hypot(b.vx, b.vz);
    p.noiseT -= dt;
    if (sp > 0.5 && p.noiseT < 0) { p.noiseT = TICK_NOISE; this.noise(b.x, b.z, sp > 4.5 ? 24 : sp > 2.5 ? 13 : 4, p.id); }
    if (p.hp > 0 && this.now - p.lastHurt > 8 && p.hp < 100 && !b.hungry && (this.fireNear(b.x, b.z, 5) || this.map.isSanctuary(b.x, b.z))) p.hp = Math.min(100, p.hp + dt * 1.6);
    if (p.hp > 0) this.stepBelly(p, dt, sp);
    if (p.revive) {
      const q = this.players.get(p.revive.target);
      if (!q || q.hp > 0 || dist2(b.x, b.z, q.b.x, q.b.z) > 2.8 || sp > 1) p.revive = null;
      else if ((p.revive.t += dt) >= SURVIVAL.reviveTime) { q.hp = 35; q.b.act = 'move'; q.b.actT = 0; p.revive = null; this.toastAll(`${p.name} pulls ${q.name} back to their feet.`); }
    }
    if (this.tickNo % 15 === 0) {
      // Trunks are only known near someone, so what grows here is moved out of them as a player comes near, not all at once at the start.
      for (const t of this.things.dense) if (t.kind === 'gather' && !t.settled && dist2(t.x, t.z, b.x, b.z) < 70) { t.settled = true; const g = openGround(this.obstacles, t.x, t.z); if (g.x !== t.x || g.z !== t.z) { t.x = g.x; t.z = g.z; t.y = this.obstacles.ground(g.x, g.z); } }
      const r = this.map.region(b.x, b.z);
      if (r !== p.region) { if (p.region === 'gravehaven') this.trigger('leave:gravehaven'); if (r === 'abbey') this.trigger('reach:abbey'); p.region = r; }
      if (b.y < this.map.terrain.riverY - 6 && this.map.height(b.x, b.z) > b.y + 3) b.y = this.obstacles.ground(b.x, b.z) + 0.2;
    }
    if (!p.net && this.now - p.leftAt > 120) this.remove(p);
  }
  private respawn(p: Player): void {
    const fire = p.camp ? this.things.get(p.camp.id) : undefined, lit = fire && (fire.l ?? 0) > 0;
    const x = lit ? fire.x + 1.6 : SPAWN.x, z = lit ? fire.z + 1.6 : SPAWN.z;
    p.inv.coin = Math.floor((p.inv.coin ?? 0) / 2);
    p.hp = 60; p.food = Math.max(p.food, 35); p.b = { ...newBody(x, this.obstacles.ground(x, z) + 0.1, z, 0), weapon: p.b.weapon, cls: p.cls };
    this.collision.update(this.foci());
    this.toast(p, lit ? 'You wake beside your fire.' : 'You wake in Gravehaven. No one will say who carried you.');
  }

  private playerAttack(p: Player): void {
    const { b } = p, atk = attackFor(b.weapon, b.act);
    if (!atk || b.actT < atk.windup || b.actT > atk.windup + atk.active) return;
    const w = WEAPONS[b.weapon];
    if (w.ranged) {
      if (p.fired) return;
      p.fired = true;
      if (!this.take(p, 'bolt', 1)) { this.toast(p, 'No quarrels.'); return; }
      this.thing({ kind: 'bolt', x: b.x + Math.sin(b.yaw) * 0.6, z: b.z + Math.cos(b.yaw) * 0.6, y: b.y + 1.4, yaw: b.yaw, vx: Math.sin(b.yaw) * 52, vz: Math.cos(b.yaw) * 52, vy: 1.2, dmg: atk.dmg, silver: p.silver > this.now, owner: p.id, ttl: 1.6 });
      this.noise(b.x, b.z, 20, p.id);
      return;
    }
    for (const c of this.beasts.dense) {
      if (c.asleep || c.hidden || p.struck.has(c.id)) continue;
      const d = c.distTo(b) - c.def.radius;
      if (d > atk.reach || Math.abs(wrapAngle(Math.atan2(c.x - b.x, c.z - b.z) - b.yaw)) > atk.arc + 0.25) continue;
      p.struck.add(c.id);
      this.damageBeast(c, p, atk.dmg, b.weapon, p.silver > this.now, atk.stagger);
    }
    if (!p.struck.size) this.noise(b.x, b.z, 16, p.id);
  }
  private damageBeast(c: Beast, p: Player, dmg: number, weapon: string, silver: boolean, stagger: number): void {
    const m = c.def.hurt(c, weapon, silver), n = dmg * m * CLASSES[p.cls].might;
    c.hp -= n;
    this.hit(c.id, p.id, n, c.x, c.y + Math.min(1.3, c.def.height * 0.6), c.z, m < 0.5 ? 'immune' : 'hit');
    this.sound('flesh', c.x, c.y + 1, c.z, m < 0.5 ? 0.35 : 1);
    this.noise(c.x, c.z, 30, p.id);
    c.mem.note(p.id, p.b.x, p.b.z, this.now, 1);
    if (c.def.kind === 'warden') { c.drive = 1; if (c.fsm.state === 'rooted' || c.fsm.state === 'appeased') c.fsm.go(c, 'watch'); }
    if (c.def.kind === 'hound' && stagger * m >= 0.5 && c.fsm.state !== 'reel') c.fsm.go(c, 'reel');
    if (c.hp <= 0) {
      c.hp = c.def.hp; c.asleep = true; c.hidden = true;
      this.events.push({ ev: { e: 'death', id: c.id }, x: c.x, z: c.z });
      this.sound(c.def.kind === 'warden' ? 'groan' : 'shriek', c.x, c.y + 1, c.z, 1);
      this.calmUntil = this.now + 200;
      for (const q of this.players.values()) if (dist2(q.b.x, q.b.z, c.x, c.z) < 60) this.gain(q, 'coin', c.def.kind === 'warden' ? 80 : 30);
    }
  }

  private updatePrey(): void {
    const live = [...this.players.values()].filter((p) => p.net);
    this.prey = live.map((p) => {
      let apart = Infinity;
      for (const q of live) if (q !== p && q.hp > 0) apart = Math.min(apart, dist2(p.b.x, p.b.z, q.b.x, q.b.z));
      return { id: p.id, name: p.name, x: p.b.x, y: p.b.y, z: p.b.z, yaw: p.b.yaw, hpFrac: p.hp / 100, light: p.lantern ? 0.7 : this.fireNear(p.b.x, p.b.z, 8) ? 0.8 : 0, crouched: (p.btn & BTN.crouch) !== 0, speed: Math.hypot(p.b.vx, p.b.vz), safe: this.map.isSanctuary(p.b.x, p.b.z), apart, party: live.length, down: p.hp <= 0 };
    });
  }
  private stepBeasts(dt: number): void {
    for (const b of this.beasts.dense) {
      if (b.asleep) continue;
      let near = Infinity;
      for (const p of this.prey) near = Math.min(near, b.distTo(p));
      // Creatures that nobody could perceive run a cheap abstract simulation.
      if (near > 190 && !b.target) { if (this.phase === 'day') { b.asleep = true; b.hidden = true; } else if (this.tickNo % 15 === b.id % 15) b.drift(dt * 15); continue; }
      b.fsm.tick(b, dt);
      for (const t of this.things.dense) if (t.kind === 'tripwire' && t.a === 'idle' && dist2(t.x, t.z, b.x, b.z) < 1.7) { t.a = 'sprung'; t.at = this.now; t.ttl = this.now + 4; this.sound('branch', t.x, t.y, t.z, 1); this.sound('bell', t.x, t.y, t.z, 0.25); const o = this.players.get(t.owner ?? 0); if (o) this.toast(o, 'Bells, out in the dark.'); }
      if (b.def.kind === 'hound' && b.speed > 1 && near < 40 && this.rng() < dt * 0.06) this.sound('branch', b.x, b.y, b.z, 0.7);
    }
  }
  /**
   * Townsfolk move on every tick, so that snapshots show them advancing evenly. They turn before they walk,
   * walk the way they face, ease in and out of each stop, and give way to people and to one another.
   */
  private stepNpcs(dt: number): void {
    const night = this.clock.phase === 'night', { dense, entities } = this.npcs;
    for (const { ev } of this.events) if (ev.e === 'say') { const n = this.npcs.get(ev.id); if (n) { n.talk = this.now + clamp(ev.text.length * 0.065, 2, 9); let best = 9; for (const p of this.players.values()) { const l = dist2(p.b.x, p.b.z, n.x, n.z); if (l < best) { best = l; n.to = p.id; } } } }
    for (let i = 0; i < dense.length; i++) {
      const n = dense[i], d = n.def; let near = Infinity, who: Player | null = null;
      for (const p of this.players.values()) { const l = dist2(p.b.x, p.b.z, n.x, n.z); if (l < near) { near = l; who = p; } }
      // Nobody fades from the street in front of a traveller.
      n.inside = night && !!d.indoors && (n.inside || near > 28);
      if (n.inside) { n.speed = 0; n.goal = null; continue; }
      // Streets that nobody can see run at a fifth of the rate.
      let h = dt; if (near > 120) { if ((this.tickNo + entities[i]) % 5) continue; h = dt * 5; }
      this.stepNpc(n, h, near, who);
    }
  }
  private stepNpc(n: Npc, dt: number, near: number, who: Player | null): void {
    const d = n.def, talking = n.talk > this.now, pace = 0.92 + ((d.look * 37) % 11) * 0.022; let want = 0, face = n.face, sx = 0, sz = 0;
    n.wait -= dt;
    const home = dist2(n.x, n.z, d.x, d.z), to = talking ? this.players.get(n.to) ?? who : who;
    if (to && (talking ? near < 9 : near < 2.4)) { face = n.face = Math.atan2(to.b.x - n.x, to.b.z - n.z); n.wait = Math.max(n.wait, 1.2); } else {
      if (!d.roam) { if (home > 0.2 && !n.goal && near > 1.2) n.goal = { x: d.x, z: d.z }; else if (!n.goal) face = n.face = d.yaw; } else if (!n.goal && n.wait < 0) {
        const a = this.rng() * 6.283, r = Math.sqrt(this.rng()) * d.roam, x = d.x + Math.sin(a) * r, z = d.z + Math.cos(a) * r;
        if (dist2(x, z, n.x, n.z) > 1.8 && !this.obstacles.blocked(x, z, 0.55) && this.open(n.x, n.z, x, z) && !this.npcs.dense.some((o) => o !== n && !o.inside && dist2(o.goal?.x ?? o.x, o.goal?.z ?? o.z, x, z) < 1.3)) n.goal = { x, z }; else n.wait = 0.4;
      } else if (!n.goal && n.wait > 1.5 && this.rng() < dt * 0.09) n.face = wrapAngle(n.yaw + (this.rng() - 0.5) * 1.9); // Look at something else for a while.
    }
    let left = 0;
    if (n.goal) { left = dist2(n.goal.x, n.goal.z, n.x, n.z); if (left < 0.22 || (left < 0.6 && n.speed < 0.08 && n.stuck > 0.5)) { n.goal = null; n.stuck = 0; n.wait = 3 + this.rng() * 9; n.face = d.roam ? wrapAngle(n.yaw + (this.rng() - 0.5) * 0.8) : d.yaw; face = n.face; } else if (!to || near >= 2.4 && !talking) { face = Math.atan2(n.goal.x - n.x, n.goal.z - n.z); want = Math.min(pace, Math.sqrt(2 * 1.1 * Math.max(0, left - 0.14)) + 0.08); } }
    // Give way: slow behind someone, pass on the right, and move aside when somebody stands too close.
    const fx = Math.sin(n.yaw), fz = Math.cos(n.yaw);
    let quick = false; // A traveller does not wait, so people step smartly out of the way.
    const avoid = (x: number, z: number, body: number, yields: boolean, hurry = false): void => {
      const dx = x - n.x, dz = z - n.z, l = Math.hypot(dx, dz); if (l > 1.9 || l < 1e-4) return;
      const ahead = (dx * fx + dz * fz) / l;
      if (want > 0 && ahead > 0.45 && left > l - 0.4) { want *= clamp((l - 0.7) / 0.7, 0, 1); face -= 0.75 * clamp((1.9 - l) / 1.1); }
      if (yields && l < body) { quick ||= hurry; const k = (body - l) * (hurry ? 4.5 : 2.4) / l; sx -= dx * k; sz -= dz * k; }
    };
    for (const o of this.npcs.dense) if (o !== n && !o.inside) avoid(o.x, o.z, 0.72, !!d.roam || !o.def.roam);
    if (who && near < 2) for (const p of this.players.values()) if (p.hp > 0) avoid(p.b.x, p.b.z, 0.78, true, true);
    // Turn first. The feet follow once the body faces the way it means to go.
    const err = wrapAngle(face - n.yaw), rate = Math.abs(err) < 0.02 ? 0 : clamp(err * 3.6, -2.5, 2.5); n.spin += (rate - n.spin) * Math.min(1, dt * 9); n.yaw = wrapAngle(n.yaw + n.spin * dt);
    want *= clamp((Math.cos(err) - 0.35) / 0.5, 0, 1);
    n.speed += clamp(want - n.speed, -2 * dt, 1.3 * dt); if (n.speed < 0.02 && want === 0) n.speed = 0;
    const push = Math.hypot(sx, sz), most = quick ? 1.5 : 0.55, cap = push > most ? most / push : 1, mx = (Math.sin(n.yaw) * n.speed + sx * cap) * dt, mz = (Math.cos(n.yaw) * n.speed + sz * cap) * dt;
    if (mx || mz) {
      const x = n.x + mx, z = n.z + mz, was = this.obstacles.blocked(n.x, n.z, 0.3);
      if (was || !this.obstacles.blocked(x, z, 0.3)) { n.x = x; n.z = z; n.y = this.obstacles.ground(x, z); } else if (n.goal) { n.goal = null; n.wait = 0.6 + this.rng(); n.face = n.yaw; n.speed = 0; }
    }
    if (n.goal && want < 0.15 && Math.abs(err) < 0.6 && near > 2.4) { n.stuck += dt; if (n.stuck > 2.2) { n.goal = null; n.stuck = 0; n.wait = 0.5 + this.rng() * 2; n.face = n.yaw; } } else if (want > 0.3) n.stuck = 0;
  }
  /** A straight way wide enough for a person. */
  private open(ax: number, az: number, bx: number, bz: number): boolean {
    const n = Math.ceil(dist2(ax, az, bx, bz) / 0.45);
    for (let i = 1; i <= n; i++) if (this.obstacles.blocked(ax + ((bx - ax) * i) / n, az + ((bz - az) * i) / n, 0.42)) return false;
    return true;
  }
  private stepThings(dt: number): void {
    for (let i = this.things.entities.length - 1; i >= 0; i--) {
      const id = this.things.entities[i], t = this.things.dense[i];
      if (t.ttl && this.now > t.ttl) { this.ecs.destroy(id); continue; }
      if (t.kind === 'fire' && (t.l ?? 0) > 0) {
        t.l = Math.max(0, t.l! - dt * (this.weather === 'storm' ? 2.2 : this.weather === 'rain' ? 1.5 : 1));
        if (t.l === 0) { t.ttl = this.now + 60; for (const p of this.players.values()) if (dist2(p.b.x, p.b.z, t.x, t.z) < 25) this.toast(p, 'The fire dies.'); }
        else t.ttl = undefined;
      } else if (t.kind === 'gather' && t.amount === 0 && this.now > (t.respawn ?? 0)) t.amount = 2;
      else if (t.kind === 'bolt') {
        t.vy! -= 9.8 * dt; const n = 3;
        for (let k = 0; k < n; k++) {
          t.x += (t.vx! * dt) / n; t.y += (t.vy! * dt) / n; t.z += (t.vz! * dt) / n;
          const c = this.beasts.dense.find((q) => !q.asleep && !q.hidden && q.distTo(t) < q.def.radius + 0.35 && t.y > q.y && t.y < q.y + q.def.height + 0.2);
          if (c) { const o = this.players.get(t.owner ?? 0); if (o) this.damageBeast(c, o, t.dmg!, 'crossbow', !!t.silver, 1); this.ecs.destroy(id); break; }
          if (t.y < this.obstacles.ground(t.x, t.z) || this.obstacles.blocked(t.x, t.z, 0)) { this.ecs.destroy(id); break; }
        }
      }
    }
  }
  private trigger(key: string): void {
    if (EXPEDITION[this.stage]?.on !== key) return;
    this.stage++;
    const q = EXPEDITION[this.stage];
    if (q.reward) for (const p of this.players.values()) { this.gain(p, 'coin', q.reward); this.toast(p, `${q.reward} coin`); }
  }

  // --- Replication --------------------------------------------------------------------------

  private broadcast(): void {
    const evs = this.events; this.events = [];
    const quest = questState(this.stage, this.map), R = SIM.interestRadius, all: EntityState[] = [], hidden: Partial<Record<ClassId, EntityState[]>> = {};
    const time = Math.round(this.now * 1000);
    for (const p of this.players.values()) if (p.net) all.push({ id: p.id, k: 'player', x: round(p.b.x), y: round(p.b.y), z: round(p.b.z), yaw: round(p.b.yaw), a: p.b.act === 'move' && p.btn & BTN.crouch ? 'crouch' : p.b.act, at: round(p.b.actT), s: round(Math.hypot(p.b.vx, p.b.vz)), hp: round(p.hp / 100), l: p.lantern ? 1 : 0, n: p.name, w: p.b.weapon, v: p.id, c: p.cls });
    this.beasts.dense.forEach((b) => { if (!b.asleep && !b.hidden) all.push({ id: b.id, k: b.def.kind, x: round(b.x), y: round(b.y), z: round(b.z), yaw: round(b.yaw), a: b.anim, at: round(this.now - b.animAt), s: round(b.speed), hp: round(b.hp / b.def.hp) }); });
    this.npcs.dense.forEach((n, i) => { if (!n.inside) all.push({ id: this.npcs.entities[i], k: 'npc', x: round(n.x, 1000), y: round(n.y, 1000), z: round(n.z, 1000), yaw: round(n.yaw, 1000), a: n.talk > this.now ? 'talk' : 'move', at: 0, s: round(n.speed), n: n.def.name, v: n.def.look }); });
    this.things.dense.forEach((t, i) => {
      if (t.kind === 'gather' && !t.amount) return;
      (t.only ? (hidden[t.only] ??= []) : all).push({ id: this.things.entities[i], k: t.kind, x: round(t.x), y: round(t.y), z: round(t.z), yaw: round(t.yaw), a: t.a, at: round(this.now - t.at), n: t.n, l: t.kind === 'fire' ? round((t.l ?? 0) / SURVIVAL.fireFuelMax) : undefined });
    });
    const party = [...this.players.values()].map((p) => ({ id: p.id, name: p.name, cls: p.cls, hp: round(p.hp / 100), x: Math.round(p.b.x), z: Math.round(p.b.z), down: p.hp <= 0 }));
    for (const p of this.players.values()) {
      if (!p.net) continue;
      const { b } = p;
      const self: SelfState = { id: p.id, ack: p.ack, x: b.x, y: b.y, z: b.z, vx: b.vx, vy: b.vy, vz: b.vz, hp: p.hp, st: b.st, stDelay: b.stDelay, act: b.act, actT: b.actT, dirX: b.dirX, dirZ: b.dirZ, yaw: b.yaw, grounded: b.grounded, prevBtn: b.prevBtn, oil: p.oil, lantern: p.lantern, weapon: b.weapon, weapons: p.weapons, inv: p.inv, cls: p.cls, food: round(p.food), sated: Math.ceil(p.sated), hungry: b.hungry, cooking: p.pot ? round(p.pot.t / HUNGER.cookTime) : undefined };
      // What only one calling can see is never sent to the others, so no altered client can reveal it.
      const ents = (hidden[p.cls] ? all.concat(hidden[p.cls]!) : all).filter((e) => e.id !== p.id && (e.x - b.x) ** 2 + (e.z - b.z) ** 2 < (e.k === 'gather' || e.k === 'clue' ? 45 * 45 : R * R));
      p.net.send({ t: 'snap', tick: this.tickNo, time, self, ents, world: { t: this.clock.t, day: this.clock.day, weather: this.weather, wet: round(this.wet), gate: this.gateOpen }, quest, party });
      const mine = evs.filter((v) => ('to' in v.ev && v.ev.to ? v.ev.to === p.id : v.x === undefined || (v.x - b.x) ** 2 + (v.z! - b.z) ** 2 < 420 * 420)).map((v) => v.ev);
      if (mine.length) p.net.send({ t: 'events', ev: mine });
    }
  }
  /** For tools and tests. */
  debugBeasts(): readonly Beast[] { return this.beasts.dense; }
  debugEntities(): number { return this.ecs.count; }
}
