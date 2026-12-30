import type { DayCycleConfig } from '@tln/shared/config';
import { makeRng, pick, range, type Rng } from '@tln/shared/math';
import { BTN, CLASS_IDS, ITEM_IDS, RECIPE_IDS, WEAPON_IDS, type EntityState, type ItemId, type Weather, type WeaponId } from '@tln/shared/protocol';
import type { CharacterSave, WorldSave } from '@tln/game/sim/gameServer';
import type { WorldMap } from '@tln/game/world/worldMap';
import { NIGHT, Run, travel, type Player } from './runs';

const CYCLES: DayCycleConfig[] = [NIGHT, { daylight: 10, twilight: 6, night: 200 }, { daylight: 40, twilight: 20, night: 50 }, { daylight: 60, twilight: 8, night: 90 }, { daylight: 9000, twilight: 1, night: 1 }];
const WEATHERS: Weather[] = ['clear', 'overcast', 'mist', 'rain', 'storm'];
const NAMES = ['Ada', ' Zoë  O’Hara- ', 'Łukasz 7', '<b>x</b>', '😀', '名前①', "D'Arcy", '\u0007\t', 'ǅ٣Ⅷ', 'İstanbul'];
const FORCED: [string, string][] = [['hound', 'charge'], ['voice', 'chase'], ['voice', 'lure'], ['warden', 'walk'], ['warden', 'appeased']];
const TRADERS: [number, number][] = [[-23.6, -14.5], [24.6, -14.4], [-23.2, 11]];
/** What a bot does for a while. */
type Mode = 'travel' | 'fight' | 'wander' | 'stand' | 'trade' | 'cook' | 'use' | 'help' | 'flood' | 'garbage' | 'look';
const MODES: Mode[] = ['travel', 'travel', 'fight', 'fight', 'wander', 'wander', 'stand', 'trade', 'cook', 'use', 'help', 'help', 'flood', 'garbage', 'look'];

interface Bot { p: Player; mode: Mode; until: number; a: number; btn: number }

function character(r: Rng, map: WorldMap): CharacterSave {
  const at = map.terrain.road.beside(range(r, 100, 6800), range(r, -12, 12)), some = <T>(all: readonly T[]): T[] => all.filter(() => r() < 0.4), inv: Partial<Record<ItemId, number>> = {};
  for (const i of some(ITEM_IDS)) inv[i] = Math.floor(r() * 12);
  const c: CharacterSave = { name: 'Kept', hp: range(r, 25, 100), weapon: pick(r, WEAPON_IDS) as WeaponId, weapons: some(WEAPON_IDS), inv, lore: r() < 0.5 ? { hound: [1, 0] } : {}, x: at.x, y: r() < 0.5 ? 0 : 200, z: at.z, oil: range(r, 0, 100) };
  if (r() < 0.7) Object.assign(c, { cls: pick(r, CLASS_IDS), food: range(r, 0, 100), sated: r() < 0.5 ? 0 : range(r, 0, 300), deals: { innkeep: { day: 3, won: 2, done: false, sour: false }, smith: { day: 1, won: 0, done: true, sour: true } } });
  return c;
}
const world = (r: Rng): WorldSave => ({ t: range(r, 0, 0.999), day: 3, stage: Math.floor(r() * 8), weather: pick(r, WEATHERS), purses: { innkeep: Math.floor(r() * 160), smith: 0 }, taken: Array.from({ length: 30 }, (): [number, number] => [Math.floor(r() * 700), Math.floor(r() * 200)]) });

/** Any message, most of them wrong in one place. */
function garbage(r: Rng): object {
  const id = Math.floor(r() * 400), good: Record<string, unknown>[] = [
    { t: 'interact', id }, { t: 'use', item: pick(r, ITEM_IDS) }, { t: 'buy', npc: id, item: pick(r, WEAPON_IDS) }, { t: 'sell', npc: id, item: pick(r, ITEM_IDS) }, { t: 'haggle', npc: id }, { t: 'cook', recipe: pick(r, RECIPE_IDS) },
    { t: 'give', to: id, item: pick(r, ITEM_IDS) }, { t: 'equip', weapon: pick(r, WEAPON_IDS) }, { t: 'ping', c: r() * 100 }, { t: 'join', v: 2, name: 'Again' }, { t: 'input', cmds: [{ seq: 1, mx: 0, mz: 0, yaw: 0, btn: 0 }] },
  ];
  const m = { ...pick(r, good) }, odd: unknown[] = [null, -1, 0.5, 1e18, 'x', '', [], {}, true, 2 ** 53, '1', -0, [null], { t: 1 }];
  if (r() < 0.75) m[pick(r, Object.keys(m))] = pick(r, odd);
  return m;
}

/** A random session of some minutes for one to five players. Everything follows from the seed. */
export async function recordFuzz(map: WorldMap, seed: number): Promise<void> {
  const r = makeRng(seed * 7919), kept = 'c'.repeat(36), { road, abbey } = map.terrain;
  const saved = r() < 0.4, run = new Run(`fuzz-${seed}`, map, { cycle: pick(r, CYCLES), seed, snapEvery: 60, characters: saved ? { [kept]: character(r, map) } : undefined, world: r() < 0.3 ? world(r) : undefined });
  await run.s.restore();
  const bots: Bot[] = [], away: string[] = [], somewhere = (): { x: number; z: number } => {
    const k = r();
    if (k < 0.55) return road.beside(range(r, 200, 6900), range(r, -25, 25));
    if (k < 0.7) { const [x, z] = pick(r, TRADERS); return { x, z }; }
    if (k < 0.8) return { x: abbey.x - 8, z: abbey.z + 13.4 };
    if (k < 0.9) { const c = pick(r, map.clues); return { x: c.x + 1, z: c.z }; }
    const q = pick(r, map.pois); return { x: q.x + range(r, -20, 20), z: q.z + range(r, -20, 20) };
  };
  const join = async (token?: string): Promise<void> => { bots.push({ p: await run.join(pick(r, NAMES), pick(r, CLASS_IDS), token), mode: 'stand', until: 0, a: 0, btn: 0 }); };
  await join(saved ? kept : undefined);
  let base = somewhere();
  const gather = (b: Bot): void => { b.p.dev('tp', base.x + range(r, -4, 4), base.z + range(r, -4, 4)); };
  gather(bots[0]);
  if (r() < 0.5) bots[0].p.dev(`weather ${pick(r, WEATHERS)}`);

  const ticks = Math.floor(range(r, 100, 220) * 30);
  for (let k = 0; k < ticks; k++) {
    // First what is asked for, then how everyone moves: the replay keeps this order within a tick.
    if (k % 60 === 30 && bots.length < 5 && r() < 0.25) { const back = away.length && r() < 0.6 ? away.pop() : undefined; await join(back); if (r() < 0.8) gather(bots.at(-1)!); }
    if (k % 300 === 0 && r() < 0.35) { base = somewhere(); for (const b of bots) if (r() < 0.8) gather(b); }
    for (let i = bots.length - 1; i >= 0; i--) if (bots[i].p.closed || (!bots[i].p.snap && k % 300 === 299)) bots.splice(i, 1);
    if (!bots.length) await join();
    for (const b of [...bots]) if (b.p.snap && !b.p.closed) {
      if (k >= b.until) { b.mode = pick(r, MODES); b.until = k + Math.floor(range(r, 60, 500)); b.a = range(r, -3.2, 3.2); }
      if (k > 600 && r() < 0.0003) { if (r() < 0.7) { run.leave(b.p); b.p.closed = true; } else await join(b.p.token); away.push(b.p.token); continue; }
      ask(r, run, b, k);
    }
    const moves = bots.filter((b) => b.p.snap && !b.p.closed);
    await run.run(1 / 30, () => { for (const b of moves) move(r, map, b, k); });
  }
  run.finish();
}

function ask(r: Rng, run: Run, { p, mode }: Bot, k: number): void {
  const often = (seconds: number): boolean => r() < 1 / (seconds * 30), near = (within: number, f: (e: EntityState) => boolean): EntityState | undefined => { const all = p.snap.ents.filter((e) => p.gap(e) < within && f(e)); return all.length ? pick(r, all) : undefined; };
  if (often(20)) p.dev(`give ${pick(r, ITEM_IDS)}`, 1 + Math.floor(r() * 6));
  if (often(40)) p.dev('food', range(r, 0, 60), r() < 0.8 ? 0 : 20);
  if (often(90)) p.dev(`weather ${pick(r, WEATHERS)}`);
  if (often(200)) p.dev('time', r());
  if (often(150)) p.dev('stage', Math.floor(r() * 7));
  if (often(25)) p.send({ t: 'lantern' });
  if (often(25)) p.send({ t: 'equip', weapon: pick(r, WEAPON_IDS) });
  if (often(30)) p.send({ t: 'ping', c: r() });
  if (often(15)) { const mate = near(12, (e) => e.k === 'player'); if (mate) p.send({ t: 'give', to: mate.id, item: pick(r, ITEM_IDS) }); }
  switch (mode) {
    case 'fight': if (often(12)) { const [kind, state] = pick(r, FORCED); p.dev(`summon ${kind}`, r() * 6, 3 + r() * 22); if (r() < 0.6) run.force(kind, state); } break;
    case 'trade': {
      if (often(2)) { const n = near(5, (e) => e.k === 'npc'); if (n) p.send({ t: 'interact', id: n.id }); }
      const shop = p.shop(); if (shop && often(0.6)) p.send(r() < 0.3 ? { t: 'haggle', npc: shop.npc } : r() < 0.5 && shop.sells.length ? { t: 'sell', npc: shop.npc, item: pick(r, shop.sells).item } : { t: 'buy', npc: shop.npc, item: r() < 0.8 ? pick(r, shop.stock).item : pick(r, WEAPON_IDS) });
      if (often(25)) p.dev('give coin', 60); if (often(40)) p.dev('tp', ...pick(r, TRADERS)); break;
    }
    case 'cook':
      if (often(8)) p.dev('give wood', 6); if (often(5)) p.send({ t: 'camp' }); if (often(4)) { const f = near(6, (e) => e.k === 'fire'); if (f) p.send({ t: 'interact', id: f.id }); }
      if (often(6)) p.dev(`give ${pick(r, ['turnip', 'mushroom', 'pork', 'yarrow'])}`, 2); if (often(2)) p.send({ t: 'cook', recipe: pick(r, RECIPE_IDS) }); break;
    case 'use': if (often(1)) { const held = Object.entries(p.snap.self.inv).filter(([, n]) => n > 0); p.send({ t: 'use', item: held.length && r() < 0.9 ? pick(r, held)[0] : pick(r, ITEM_IDS) }); } break;
    case 'help': { const d = near(2.5, (e) => e.k === 'player' && e.a === 'down'); if (d && often(0.5)) p.send({ t: 'interact', id: d.id }); break; }
    case 'look': if (often(1)) { const e = near(6, (q) => q.k !== 'player'); p.send({ t: 'interact', id: e && r() < 0.9 ? e.id : Math.floor(r() * 500) }); } break;
    case 'garbage': if (often(4)) p.raw(garbage(r)); break;
    case 'flood': if (k % 7 === 0) p.raw({ t: 'input', cmds: Array.from({ length: 1 + Math.floor(r() * 12) }, (_, i) => ({ seq: p.seq + (r() < 0.1 ? -3 : 1) + i, mx: range(r, -1, 1), mz: range(r, -1, 1), yaw: range(r, -9, 9), btn: Math.floor(r() * 256) })) }); break;
  }
}

function move(r: Rng, map: WorldMap, b: Bot, k: number): void {
  const { p, mode } = b, toward = (e: { x: number; z: number }, btn = 0): void => { const a = p.to(e); p.move(Math.sin(a), Math.cos(a), btn); };
  if (r() < 0.02) return; // A lost command.
  switch (mode) {
    case 'travel': travel(p, map, k, 1.5, b.a > 1.5 ? BTN.sprint : 0); return;
    case 'fight': {
      const foe = p.snap.ents.filter((e) => e.k === 'hound' || e.k === 'voice' || e.k === 'warden').sort((x, y) => p.gap(x) - p.gap(y))[0]; if (!foe) { p.move(0, 0); return; }
      if (p.gap(foe) > 3 && b.a > 0) toward(foe); else p.move(0, 0, foe.a === 'bite' || foe.a === 'rend' ? (b.a > 1 ? BTN.block : BTN.dodge) : k % 18 === 0 ? pick(r, [BTN.light, BTN.heavy, BTN.block]) : 0, p.to(foe)); return;
    }
    case 'wander': if (r() < 0.04) b.a += range(r, -1, 1); if (r() < 0.05) b.btn = r() < 0.5 ? 0 : Math.floor(r() * 256); p.move(Math.sin(b.a), Math.cos(b.a) * (b.a > 2 ? 0.3 : 1), b.btn); return;
    case 'help': { const d = p.snap.party.find((q) => q.down && q.id !== p.id); if (d && p.gap(d) > 1.6) toward(d); else p.move(0, 0); return; }
    case 'flood': return;
    case 'cook': if (r() < 0.01) { p.move(0.3, 1); return; }
  }
  p.move(0, 0);
}
