import { describe, expect, it } from 'vitest';
import { HUNGER } from '@tln/shared/config';
import { BTN, CLASS_IDS, ITEM_IDS, RECIPE_IDS, WEAPON_IDS, type ClassId, type ItemId } from '@tln/shared/protocol';
import { CLASSES } from '@tln/game/classes/classes';
import { ITEMS, MERCHANT_STOCK, RECIPES, SHOPS } from '@tln/game/survival/items';
import { buyPrice, HAGGLE, handful, lot, sellPrice, stockOf, type Deal } from '@tln/game/survival/trade';
import { CollisionWorld } from '@tln/game/sim/collision';
import { Obstacles } from '@tln/game/sim/obstacles';
import { copyBody, stepBody, type Body } from '@tln/game/sim/movement';
import { buildForage, openGround } from '@tln/game/world/forage';
import type { CharacterSave, WorldSave } from '@tln/game/sim/gameServer';
import { flush, join, makeServer, map, run, type Bot } from './harness';

const dev = (b: Bot, cmd: string, a?: number, c?: number): void => b.net.send({ t: 'dev', cmd, a, b: c });
const shopOf = (b: Bot) => b.events.filter((e) => e.e === 'shop').at(-1) as Extract<Bot['events'][number], { e: 'shop' }>;
const visit = async (s: Awaited<ReturnType<typeof makeServer>>, b: Bot, name: string): Promise<number> => { const n = b.snap.ents.find((e) => e.n === name)!; b.net.send({ t: 'interact', id: n.id }); await run(s, 0.2); return n.id; };
const INN: [number, number] = [-23.6, -14.5];

describe('callings', () => {
  it('starts each with its own arms, pack and story, and keeps them after a return', async () => {
    const saved = new Map<string, CharacterSave>(), persistence = { loadCharacter: async (t: string) => saved.get(t) ?? null, saveCharacter: (t: string, c: CharacterSave) => { saved.set(t, structuredClone(c)); }, loadWorld: async () => null, saveWorld: () => {} };
    for (const cls of CLASS_IDS) {
      const s = await makeServer({ persistence }), a = await join(s, 'New', undefined, cls);
      expect(a.snap.self.cls).toBe(cls); expect(a.snap.self.weapons).toEqual(CLASSES[cls].weapons); expect(CLASSES[cls].story.length).toBeGreaterThan(1);
      dev(a, 'food', 41); await run(s, 0.1); s.saveAll();
      const back = await join(await makeServer({ persistence }), 'New', a.token, 'soldier');
      expect(back.snap.self.cls).toBe(cls); expect(back.snap.self.food).toBeCloseTo(41, 0);
    }
    expect(CLASSES.soldier.weapons).toEqual(['sword', 'crossbow']);
  });
  it('lets a character from before callings take one up without losing anything', async () => {
    const old = { name: 'Old', hp: 80, weapon: 'spear', weapons: ['sword', 'spear'], inv: { coin: 333 }, lore: {}, x: 0, y: 25, z: -22, oil: 50 } as CharacterSave;
    const s = await makeServer({ persistence: { loadCharacter: async () => old, saveCharacter: () => {}, loadWorld: async () => null, saveWorld: () => {} } }), a = await join(s, 'Old', crypto.randomUUID(), 'farmer');
    expect(a.snap.self).toMatchObject({ cls: 'farmer', weapon: 'spear' }); expect(a.snap.self.weapons.sort()).toEqual(['axe', 'spear', 'sword']); expect(a.snap.self.inv.coin).toBe(333);
  });
  it('makes the soldier hit harder and take less', async () => {
    const lost: Record<string, number> = {}, dealt: Record<string, number> = {};
    for (const cls of ['soldier', 'farmer'] as ClassId[]) {
      const s = await makeServer({ cycle: { daylight: 1, twilight: 0.2, night: 5000 } }), a = await join(s, 'F', undefined, cls); dev(a, 'road', 1240); await run(s, 2); dev(a, 'summon hound', 0, 1.6); await run(s, 0.1);
      const h = s.debugBeasts().find((q) => q.target === a.id)!, p = s.players.get(a.id)!; h.x = p.b.x; h.z = p.b.z + 1.4; h.y = p.b.y;
      const hp = p.hp; s.strike(h, 4, 3, 20); lost[cls] = hp - p.hp;
      (s as unknown as { damageBeast(...a: unknown[]): void }).damageBeast(h, p, 20, 'sword', true, 0); dealt[cls] = h.def.hp - h.hp;
    }
    expect(lost.soldier / lost.farmer).toBeCloseTo(0.85, 2); expect(dealt.soldier).toBeGreaterThan(0);
  });
});

describe('trade', () => {
  it('never lets anyone profit by buying and selling in one place', () => {
    const deals: (Deal | undefined)[] = [undefined, ...[0, 1, 2, 3].map((won) => ({ day: 1, won, done: false, sour: false })), { day: 1, won: 0, done: true, sour: true }];
    const towns = [['apothecary', 'smith', 'innkeep'], ['abbey']];
    // Even a merchant who has won every argument, buying from one stall and selling to the next.
    for (const town of towns) for (const from of town) for (const to of town) for (const d of deals) for (const e of deals) for (const i of stockOf(from, 'merchant')) if (!(WEAPON_IDS as readonly string[]).includes(i)) expect(sellPrice(i as ItemId, 'merchant', to, e) * lot(i), `${i} ${from}>${to}`).toBeLessThanOrEqual(buyPrice(i, d));
    for (const i of ITEM_IDS) for (const c of CLASS_IDS) if (c !== 'merchant' && i !== 'coin') expect(sellPrice(i, 'merchant', 'innkeep')).toBeGreaterThanOrEqual(sellPrice(i, c, 'innkeep'));
    expect(HAGGLE.odds[0]).toBeGreaterThan(HAGGLE.odds[2]);
  });
  it('pays the merchant more, shows them more, and rewards the long road', async () => {
    const s = await makeServer(), m = await join(s, 'M', undefined, 'merchant'), f = await join(s, 'F', undefined, 'farmer');
    for (const b of [m, f]) { dev(b, 'tp', ...INN); dev(b, 'give stew', 3); } await run(s, 0.6);
    const id = await visit(s, m, 'Bram of the Drowned Lantern'); await visit(s, f, 'Bram of the Drowned Lantern');
    const a = shopOf(m), b = shopOf(f), pays = (q: typeof a): number => q.sells.find((x) => x.item === 'stew')!.price;
    expect(pays(a)).toBeGreaterThan(pays(b)); expect(a.stock.length).toBeGreaterThan(b.stock.length); expect(a.haggle).toBeDefined(); expect(b.haggle).toBeUndefined();
    const c0 = m.snap.self.inv.coin!; m.net.send({ t: 'sell', npc: id, item: 'stew' }); await run(s, 0.2);
    expect(m.snap.self.inv).toMatchObject({ coin: c0 + pays(a), stew: 2 }); expect(shopOf(m).purse).toBe(a.purse - pays(a));
    f.net.send({ t: 'buy', npc: id, item: 'wine' }); f.net.send({ t: 'haggle', npc: id }); f.net.send({ t: 'sell', npc: id, item: 'silver' }); await run(s, 0.2);
    expect(f.snap.self.inv.wine ?? 0).toBe(0); expect(f.snap.self.inv.coin).toBe(CLASSES.farmer.kit.coin);
    expect(sellPrice('wine', 'merchant', 'abbey')).toBeGreaterThan(buyPrice('wine'));
  });
  it('haggles for better terms, at the risk of an insult, once a day', async () => {
    let won = 0, sour = 0;
    for (let seed = 1; seed <= 14; seed++) {
      const s = await makeServer({ seed: seed * 101 }), m = await join(s, 'M', undefined, 'merchant'); dev(m, 'tp', ...INN); await run(s, 0.6); const id = await visit(s, m, 'Bram of the Drowned Lantern'), price = (i: string): number => shopOf(m).stock.find((q) => q.item === i)!.price, p0 = price('bell');
      for (let k = 0; k < 5; k++) { m.net.send({ t: 'haggle', npc: id }); await run(s, 0.1); }
      const h = shopOf(m).haggle!; expect(h.done).toBe(true); if (h.sour) { sour++; expect(price('bell')).toBeGreaterThan(p0); } else { won++; expect(h.won).toBe(3); expect(price('bell')).toBeLessThan(p0); }
    }
    expect(won).toBeGreaterThan(0); expect(sour).toBeGreaterThan(0);
  });
});

describe('the land', () => {
  it('shows forage to the farmer and tells nobody else that it exists', async () => {
    const spots = buildForage(map), spot = spots.find((g) => g.item === 'yarrow')!; expect(spots.length).toBeGreaterThan(80); expect(buildForage(map)).toEqual(spots);
    for (const g of spots) expect(map.isSanctuary(g.x, g.z)).toBe(false);
    const s = await makeServer(), f = await join(s, 'F', undefined, 'farmer'), c = await join(s, 'C', undefined, 'cook');
    for (const b of [f, c]) dev(b, 'tp', spot.x + 0.8, spot.z); await run(s, 0.6);
    const seen = f.snap.ents.find((e) => e.k === 'gather' && e.n === 'yarrow')!; expect(seen).toBeDefined(); expect(c.snap.ents.some((e) => e.id === seen.id)).toBe(false);
    c.net.send({ t: 'interact', id: seen.id }); await run(s, 0.2); expect(c.snap.self.inv.yarrow ?? 0).toBe(0);
    const n0 = f.snap.self.inv.yarrow ?? 0; f.net.send({ t: 'interact', id: seen.id }); await run(s, 0.2); expect(f.snap.self.inv.yarrow).toBe(n0 + spot.n + 1);
    f.net.send({ t: 'give', to: c.id, item: 'yarrow' }); await run(s, 0.2); expect(c.snap.self.inv.yarrow).toBe(1);
  });
});

describe('hunger and the pot', () => {
  const fire = async (cls: ClassId) => { const s = await makeServer(), a = await join(s, 'K', undefined, cls); dev(a, 'road', 1240); dev(a, 'give wood', 6); for (const i of ['turnip', 'mushroom', 'pork', 'yarrow']) dev(a, `give ${i}`, 2); await run(s, 0.3); a.net.send({ t: 'camp' }); await run(s, 0.2); return { s, a }; };
  it('lets only the cook cook, and only beside a fire', async () => {
    const f = await fire('farmer'); f.a.net.send({ t: 'cook', recipe: 'stew' }); await run(f.s, HUNGER.cookTime + 1); expect(f.a.snap.self.inv.stew ?? 0).toBe(0);
    const c = await fire('cook'), before = { ...c.a.snap.self.inv };
    for (const r of RECIPE_IDS) { const n0 = { ...c.a.snap.self.inv }; for (const [i, n] of Object.entries(RECIPES[r].needs)) dev(c.a, `give ${i}`, n); await run(c.s, 0.1); c.a.net.send({ t: 'cook', recipe: r }); await run(c.s, HUNGER.cookTime + 0.5); expect(c.a.snap.self.inv[r], r).toBe((n0[r] ?? 0) + 2); }
    expect(before.stew ?? 0).toBe(0);
    dev(c.a, 'road', 1500); await run(c.s, 0.4); c.a.net.send({ t: 'cook', recipe: 'stew' }); await run(c.s, 5); expect(c.a.snap.self.inv.stew).toBe(2);
  });
  it('makes meals heal and hold hunger off far longer than bread', async () => {
    const s = await makeServer(), a = await join(s, 'E', undefined, 'cook'); dev(a, 'road', 1240); dev(a, 'give stew', 1);
    const eat = async (item: string): Promise<{ hp: number; food: number }> => { dev(a, 'food', 10, 0); s.players.get(a.id)!.hp = 30; await run(s, 1.5); a.net.send({ t: 'use', item }); await run(s, 0.1); const { hp } = a.snap.self; await run(s, 300); return { hp, food: a.snap.self.food }; };
    const bread = await eat('bread'), stew = await eat('stew');
    expect(stew.hp).toBeGreaterThan(bread.hp + 30); expect(stew.food).toBeGreaterThan(99); expect(bread.food).toBeLessThan(30);
  });
  it('wears the hungry down without killing them', async () => {
    const s = await makeServer(), a = await join(s, 'H', undefined, 'merchant'); dev(a, 'road', 1240); dev(a, 'food', 0); await run(s, 700);
    expect(a.snap.self.hungry).toBe(true); expect(a.snap.self.hp).toBeCloseTo(HUNGER.starveFloor, 0); expect(a.events.some((e) => e.e === 'death')).toBe(false);
  });
  it('can feed the cook from the inn alone', () => { expect(Object.keys(RECIPES.stew.needs).every((i) => (SHOPS.innkeep as string[]).includes(i))).toBe(true); });
});

describe('faults found in review', () => {
  const BRAM = 'Bram of the Drowned Lantern', keep = () => {
    const chars = new Map<string, CharacterSave>(); let world: WorldSave | null = null;
    return { chars, loadCharacter: async (t: string) => { await flush(); return chars.has(t) ? structuredClone(chars.get(t)!) : null; }, saveCharacter: (t: string, c: CharacterSave) => { chars.set(t, structuredClone(c)); }, loadWorld: async () => world, saveWorld: (w: WorldSave) => { world = structuredClone(w); } };
  };
  it('never lets one traveller join twice while their pack is still loading', async () => {
    const persistence = keep(), s0 = await makeServer({ persistence }), first = await join(s0, 'A', undefined, 'merchant'); await flush(); await flush(); s0.saveAll();
    const token = first.token || [...persistence.chars.keys()][0], s = await makeServer({ persistence });
    await Promise.all([join(s, 'A', token), join(s, 'A', token)]); for (let i = 0; i < 6; i++) await flush();
    expect(s.players.size).toBe(1);
  });
  it('does not hold a place for someone who left while loading, and lets a traveller change name', async () => {
    const persistence = keep(), s = await makeServer({ persistence }), a = await join(s, 'Gone'); a.net.close(); for (let i = 0; i < 6; i++) await flush();
    expect([...s.players.values()].every((p) => !p.net)).toBe(true);
    s.saveAll(); const token = [...persistence.chars.keys()][0], t = await makeServer({ persistence }); await join(t, 'Renamed', token); for (let i = 0; i < 6; i++) await flush();
    expect([...t.players.values()][0].name).toBe('Renamed');
  });
  it('remembers spent purses and picked herbs when the world is loaded again', async () => {
    const persistence = { ...keep(), loadCharacter: async () => null }, spot = buildForage(map).find((g) => g.item === 'mushroom')!;
    const s = await makeServer({ persistence }), f = await join(s, 'F', undefined, 'farmer'); dev(f, 'tp', spot.x + 0.6, spot.z); await run(s, 0.6);
    const near = (b: Bot) => b.snap.ents.filter((e) => e.k === 'gather' && Math.hypot(e.x - spot.x, e.z - spot.z) < 3); const herb = near(f)[0]; f.net.send({ t: 'interact', id: herb.id });
    await run(s, 0.2); dev(f, 'tp', ...INN); dev(f, 'give stew', 2); await run(s, 0.6); const id = await visit(s, f, BRAM); f.net.send({ t: 'sell', npc: id, item: 'stew' }); await run(s, 0.2); const left = shopOf(f).purse; expect(left).toBeLessThan(160); s.saveAll();
    const t = await makeServer({ persistence }); await t.restore(); const g = await join(t, 'G', undefined, 'farmer'); dev(g, 'tp', spot.x + 0.6, spot.z); await run(t, 0.6); expect(near(g)).toHaveLength(0);
    dev(g, 'tp', ...INN); await run(t, 0.6); await visit(t, g, BRAM); expect(shopOf(g).purse).toBe(left);
  });
  it('shows a difference for every round won, and a merchant\u2019s bonus even on bread', () => {
    const won = { day: 1, won: 1, done: false, sour: false };
    for (const shop of Object.keys(SHOPS)) for (const i of stockOf(shop, 'merchant')) if (i !== 'bolt') expect(buyPrice(i, won), i).toBeLessThan(buyPrice(i));
    for (const i of ['bread', 'turnip', 'yarrow', 'rowan', 'stew', 'pork'] as const) expect(sellPrice(i, 'merchant', 'innkeep'), i).toBeGreaterThan(sellPrice(i, 'soldier', 'innkeep'));
    for (const stock of Object.values(MERCHANT_STOCK)) for (const i of stock) expect(CLASSES.merchant.weapons, 'goods that no merchant can buy').not.toContain(i);
  });
  it('says so when a trader is out of reach', async () => {
    const s = await makeServer(), m = await join(s, 'M', undefined, 'merchant'); dev(m, 'tp', ...INN); await run(s, 0.6); const id = await visit(s, m, BRAM); dev(m, 'tp', -10, -14.5); await run(s, 0.2);
    m.net.send({ t: 'buy', npc: id, item: 'bread' }); await run(s, 0.2); expect(m.events.some((e) => e.e === 'toast' && /too far/.test(e.text))).toBe(true);
  });
  it('tells both sides what became of a gift, and never makes or loses anything', async () => {
    const s = await makeServer(), a = await join(s, 'A', undefined, 'cook'), b = await join(s, 'B', undefined, 'soldier'); await run(s, 0.2);
    const told = (q: Bot, r: RegExp): boolean => q.events.some((e) => e.e === 'toast' && r.test(e.text)), sum = (i: ItemId): number => (a.snap.self.inv[i] ?? 0) + (b.snap.self.inv[i] ?? 0);
    const coin = sum('coin'); a.net.send({ t: 'give', to: b.id, item: 'coin' }); await run(s, 0.2); expect(b.snap.self.inv.coin).toBe(CLASSES.soldier.kit.coin! + handful('coin')); expect(sum('coin')).toBe(coin); expect(told(a, /You hand B/)).toBe(true);
    dev(a, 'give stew', 2); dev(b, 'give stew', 9); await run(s, 0.1); a.net.send({ t: 'give', to: b.id, item: 'stew' }); await run(s, 0.2); expect(sum('stew')).toBe(2 + ITEMS.stew.max); expect(told(a, /can carry no more/)).toBe(true);
    dev(b, 'tp', 40, -300); await run(s, 0.2); a.net.send({ t: 'give', to: b.id, item: 'turnip' }); await run(s, 0.2); expect(a.snap.self.inv.turnip).toBe(CLASSES.cook.kit.turnip); expect(told(a, /too far/)).toBe(true);
  });
  it('does not take food that would do nothing', async () => {
    const s = await makeServer(), a = await join(s, 'E', undefined, 'cook'); dev(a, 'food', 100, 60); s.players.get(a.id)!.hp = 50; await run(s, 0.1); const n = a.snap.self.inv.turnip!;
    a.net.send({ t: 'use', item: 'turnip' }); await run(s, 0.2); expect(a.snap.self.inv.turnip).toBe(n);
    a.net.send({ t: 'use', item: 'bread' }); await run(s, 0.2); expect(a.snap.self.inv.bread).toBe(0); expect(a.snap.self.hp).toBeGreaterThan(60);
  });
  it('does not make the absent hungry', async () => {
    const s = await makeServer(), a = await join(s, 'Away'), p = s.players.get(a.id)!; p.sated = 100; a.net.close(); await run(s, 20); expect(p.sated).toBe(100);
  });
  it('spoils a pot when its makings are eaten, and never cooks from nothing', async () => {
    const s = await makeServer(), a = await join(s, 'K', undefined, 'cook'); dev(a, 'road', 1240); await run(s, 0.3); a.net.send({ t: 'camp' }); await run(s, 0.2);
    a.net.send({ t: 'cook', recipe: 'pottage' }); await run(s, 1); a.net.send({ t: 'use', item: 'mushroom' }); await run(s, HUNGER.cookTime + 1);
    expect(a.snap.self.inv.pottage ?? 0).toBe(0); expect(a.snap.self.inv.turnip).toBe(CLASSES.cook.kit.turnip); expect(a.snap.self.cooking).toBeUndefined();
  });
  it('puts everything that can be gathered on open ground, for every farmer in the same place', async () => {
    const o = new Obstacles(map), spots = [...buildForage(map), ...map.gather], hidden = spots.filter((g) => o.blocked(g.x, g.z, 0)); expect(hidden.length).toBeGreaterThan(0);
    for (const g of spots) { const q = openGround(o, g.x, g.z); expect(o.blocked(q.x, q.z, 0.35)).toBe(false); expect(Math.hypot(q.x - g.x, q.z - g.z)).toBeLessThan(6.1); }
    const g = buildForage(map).find((f) => o.blocked(f.x, f.z, 0.35))!, s = await makeServer(), f = await join(s, 'F', undefined, 'farmer'); dev(f, 'tp', g.x + 3, g.z + 3); await run(s, 1);
    const seen = f.snap.ents.filter((e) => e.k === 'gather'); expect(seen.length).toBeGreaterThan(0); for (const e of seen) expect(o.blocked(e.x, e.z, 0.3)).toBe(false);
  });
  it('predicts every calling exactly, hungry or fed', async () => {
    for (const cls of CLASS_IDS) for (const food of [80, 5]) {
      const s = await makeServer(), a = await join(s, 'P', undefined, cls); dev(a, 'food', food); await run(s, 0.2);
      const c = new CollisionWorld(map), mv = c.mover(); c.update([a.snap.self]); const body: Body = copyBody({ ...a.snap.self }); expect(body.hungry).toBe(food < HUNGER.weak);
      for (let i = 0; i < 120; i++) { const cmd = { seq: i + 1, mx: 0, mz: -1, yaw: 3, btn: i < 40 ? BTN.sprint : i % 30 === 0 ? BTN.light : i === 70 ? BTN.heavy : 0 }; stepBody(body, cmd, mv.move); a.net.send({ t: 'input', cmds: [cmd] }); await flush(); s.tick(); await flush(); }
      s.tick(); await flush(); expect(Math.hypot(body.x - a.snap.self.x, body.z - a.snap.self.z), cls).toBeLessThan(0.02); expect(body.st, cls).toBeCloseTo(a.snap.self.st, 3);
    }
  });
  it('gives every calling food enough for a journey of 55 minutes, on foot and unhurried', () => {
    for (const cls of CLASS_IDS) {
      const { kit } = CLASSES[cls], raw = (Object.keys(kit) as ItemId[]).reduce((n, i) => n + (ITEMS[i].eat?.food ?? 0) * kit[i]!, 80);
      expect((raw - HUNGER.weak) / (HUNGER.drain * (cls === 'farmer' ? HUNGER.farmer : 1)) / 60, cls).toBeGreaterThan(55);
    }
  });
});
