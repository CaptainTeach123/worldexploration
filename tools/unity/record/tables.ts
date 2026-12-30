import { DEFAULT_CYCLE, HUNGER, MOVE, SIM, STAMINA, SURVIVAL } from '@tln/shared/config';
import { dampAngle, fbm2, hash2, makeRng, noise2, range, wrapAngle } from '@tln/shared/math';
import { CLASS_IDS, ClientMsg, ITEM_IDS, PROTOCOL_VERSION, WEAPON_IDS } from '@tln/shared/protocol';
import { CLASSES, GREETINGS } from '@tln/game/classes/classes';
import { WEAPONS } from '@tln/game/combat/weapons';
import { CREATURES } from '@tln/game/creatures/defs';
import { EXPEDITION } from '@tln/game/quests/expedition';
import { CLUES, LORE } from '@tln/game/quests/lore';
import { npcDefs } from '@tln/game/settlements/npcs';
import { DayClock, daylightAt, sunHeight } from '@tln/game/sim/clock';
import { ITEMS, RECIPES, SHOPS } from '@tln/game/survival/items';
import { buyPrice, HAGGLE, handful, lot, sellPrice, stockOf, type Deal } from '@tln/game/survival/trade';
import type { WorldMap } from '@tln/game/world/worldMap';
import { write } from './write';

const list = <T>(n: number, f: (i: number) => T): T[] => Array.from({ length: n }, (_, i) => f(i));

export function recordMaths(): void {
  const r = makeRng(1), wide = (): number => range(r, -1, 1) * 10 ** Math.floor(range(r, -3, 5));
  const clock = new DayClock({ ...DEFAULT_CYCLE });
  write('maths', {
    /** [seed, first numbers]. Seeds at the ends of the range check the overflow. */
    random: [0, 1, 1337, 90210, 0x7fffffff, 0x80000000, 0xffffffff].map((seed) => { const q = makeRng(seed); return [seed, list(24, () => q())]; }),
    /** [x, y, seed, hash] */
    hash: list(60, () => { const x = Math.floor(wide()), y = Math.floor(wide()), s = Math.floor(range(r, 0, 200)); return [x, y, s, hash2(x, y, s)]; }),
    /** [x, y, seed, value noise, three layers] */
    noise: list(80, () => { const x = wide(), y = wide(), s = Math.floor(range(r, 0, 99)); return [x, y, s, noise2(x, y, s), fbm2(x, y, 3, s)]; }),
    /** [x, y, sin x, cos x, atan2(x, y), e^(x/50), hypot(x, y)] */
    functions: [[0, 0], [0, -1], [1, 0], [-1, 0], [Math.PI, Math.PI / 2], [-Math.PI / 2, 1e-30], [1e-9, 1], [1, 1], [50, 3]].concat(list(400, () => [wide(), wide()])).map(([x, y]) => [x, y, Math.sin(x), Math.cos(x), Math.atan2(x, y), Math.exp(x / 50), Math.hypot(x, y)].map((v) => (Number.isFinite(v) ? v : 'inf'))),
    /** [a, b, wrapped a, a turned towards b] */
    angles: list(60, () => { const a = wide() / 50, b = wide() / 50; return [a, b, wrapAngle(a), dampAngle(a, b, 11, SIM.dt)]; }),
    /** [time, daylight, height of the sun] */
    day: list(101, (i) => [i / 100, daylightAt(i / 100, clock.duskAt, clock.nightAt), sunHeight(i / 100, clock.nightAt)]),
  });
}

export function recordTables(map: WorldMap): void {
  write('tables', {
    config: { cycle: DEFAULT_CYCLE, sim: SIM, move: MOVE, stamina: STAMINA, hunger: HUNGER, survival: SURVIVAL, protocol: PROTOCOL_VERSION },
    items: ITEM_IDS.map((id) => ({ id, ...ITEMS[id], lot: lot(id), handful: handful(id) })),
    weapons: WEAPON_IDS.map((id) => WEAPONS[id]),
    callings: CLASS_IDS.map((id) => CLASSES[id]),
    greetings: Object.entries(GREETINGS).flatMap(([who, g]) => Object.entries(g).map(([cls, text]) => ({ who, cls, text }))),
    lore: Object.values(LORE),
    clues: Object.entries(CLUES).map(([id, c]) => ({ id, ...c })),
    recipes: Object.entries(RECIPES).map(([id, q]) => ({ id, ...q })),
    expedition: EXPEDITION,
    people: npcDefs(map),
    creatures: Object.values(CREATURES).map((c) => ({ kind: c.kind, hp: c.hp, radius: c.radius, height: c.height, initial: c.initial })),
  });
}

export function recordPrices(): void {
  const deals: (Deal | null)[] = [null, ...[0, 1, 2, 3].map((won) => ({ day: 1, won, done: won === 3, sour: false })), { day: 1, won: 0, done: true, sour: true }], shops = Object.keys(SHOPS);
  write('prices', {
    deals, shops, haggle: HAGGLE,
    /** What each calling is shown. */
    stock: shops.flatMap((shop) => CLASS_IDS.map((cls) => ({ shop, cls, goods: stockOf(shop, cls) }))),
    /** One price for each deal. */
    buy: [...ITEM_IDS, ...WEAPON_IDS].map((goods) => ({ goods, prices: deals.map((d) => buyPrice(goods, d ?? undefined)) })),
    sell: ITEM_IDS.flatMap((item) => CLASS_IDS.flatMap((cls) => shops.map((shop) => ({ item, cls, shop, prices: deals.map((d) => sellPrice(item, cls, shop, d ?? undefined)) })))),
  });
}

/** Whether the browser version accepts each of these texts. */
export function recordMessages(): void {
  const cmd = { seq: 1, mx: 0, mz: -1, yaw: 0, btn: 0 }, join = { t: 'join', v: PROTOCOL_VERSION, name: 'Ada' };
  const good: Record<string, unknown>[] = [
    join, { ...join, token: 'x', cls: 'cook' }, { ...join, v: 99 }, { t: 'input', cmds: [cmd] }, { t: 'interact', id: 4 }, { t: 'use', item: 'salt' }, { t: 'buy', npc: 2, item: 'axe' }, { t: 'buy', npc: 2, item: 'bread' },
    { t: 'sell', npc: 2, item: 'stew' }, { t: 'haggle', npc: 2 }, { t: 'cook', recipe: 'broth' }, { t: 'give', to: 3, item: 'coin' }, { t: 'equip', weapon: 'knife' }, { t: 'lantern' }, { t: 'camp' }, { t: 'ping', c: 12.5 }, { t: 'dev', cmd: 'tp', a: 1, b: 2 }, { t: 'dev', cmd: '' },
  ];
  const odd: unknown[] = [null, true, 'text', '', 0, -1, 1.5, 256, 13, 1e300, Number.MAX_SAFE_INTEGER, Number.MAX_SAFE_INTEGER + 1, [], {}, [cmd], 'axe', 'cook', 'stew', 'a'.repeat(20), 'a'.repeat(21), 'a'.repeat(40), 'a'.repeat(41), 'a'.repeat(64), 'a'.repeat(65)];
  const texts = new Set<string>(['', '{', 'null', '1', '[]', '{}', '"x"', '{"t":"nonsense"}', '{"t":"ping","c":1e999}', '{"t":"ping","c":-0}', '{"t":"ping","c":01}', '{"t":"ping","c":1.}', '{"t":"ping","c":NaN}', '{"t":"camp",}', '{"t":"camp"} x', ' { "t" : "camp" } ', '{"t":"\\u0063amp"}', '{"t":"camp","t":"lantern2"}', "{'t':'camp'}"]);
  for (const m of good) {
    texts.add(JSON.stringify(m)); texts.add(JSON.stringify({ ...m, extra: [1] }));
    for (const k of Object.keys(m)) { const { [k]: _, ...rest } = m; texts.add(JSON.stringify(rest)); for (const v of odd) texts.add(JSON.stringify({ ...m, [k]: v })); }
  }
  for (const k of Object.keys(cmd)) { const { [k as 'seq']: _, ...rest } = cmd; texts.add(JSON.stringify({ t: 'input', cmds: [rest] })); for (const v of [...odd, 1, 0.5, 255]) texts.add(JSON.stringify({ t: 'input', cmds: [cmd, { ...cmd, [k]: v }] })); }
  for (const n of [0, 12, 13]) texts.add(JSON.stringify({ t: 'input', cmds: list(n, (i) => ({ ...cmd, seq: i + 1 })) }));
  const accepted = (text: string): boolean => { try { return ClientMsg.safeParse(JSON.parse(text)).success; } catch { return false; } };
  write('messages', { accepted: [...texts].filter(accepted), refused: [...texts].filter((t) => !accepted(t)) });
}
