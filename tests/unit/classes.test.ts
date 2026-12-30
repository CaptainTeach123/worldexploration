import { describe, expect, it } from 'vitest';
import { HUNGER } from '@tln/shared/config';
import { CLASS_IDS, ITEM_IDS, RECIPE_IDS, WEAPON_IDS, type ClassId, type ItemId } from '@tln/shared/protocol';
import { CLASSES } from '@tln/game/classes/classes';
import { RECIPES, SHOPS } from '@tln/game/survival/items';
import { buyPrice, HAGGLE, lot, sellPrice, stockOf, type Deal } from '@tln/game/survival/trade';
import { buildForage } from '@tln/game/world/forage';
import type { CharacterSave } from '@tln/game/sim/gameServer';
import { join, makeServer, map, run, type Bot } from './harness';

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
