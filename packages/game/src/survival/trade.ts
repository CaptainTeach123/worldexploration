import type { ItemId, WeaponId } from '@tln/shared/protocol';
import { CLASSES } from '../classes/classes';
import type { ClassId } from '@tln/shared/protocol';
import { WEAPONS } from '../combat/weapons';
import { GOODS, ITEMS, MERCHANT_STOCK, SHOPS } from './items';

/** Terms agreed with one trader for one day. */
export interface Deal { day: number; /** Rounds won, 0 to 3. */ won: number; /** No more talking today. */ done: boolean; /** They took offence. */ sour: boolean }
export const HAGGLE = {
  /** Chance that each successive push succeeds. */
  odds: [0.85, 0.65, 0.42] as const,
  /** Taken off prices, and added to what is paid, for each round won. */
  step: 0.05,
  /** Added to prices after an insult, until tomorrow. */
  sour: 0.15,
};
/** Trade goods are worth this much more in the town they do not come from. */
export const FAR = 1.9;
export const worth = (i: ItemId | WeaponId): number => (i in ITEMS ? ITEMS[i as ItemId].price : WEAPONS[i as WeaponId].price);
export const stockOf = (shop: string, cls: ClassId): (ItemId | WeaponId)[] => [...SHOPS[shop], ...(cls === 'merchant' ? MERCHANT_STOCK[shop] ?? [] : [])];
const terms = (d?: Deal): number => (!d ? 0 : d.sour ? -HAGGLE.sour : d.won * HAGGLE.step);
export const buyPrice = (i: ItemId | WeaponId, d?: Deal): number => Math.max(1, Math.ceil(worth(i) * (1 - terms(d)) - 1e-9));
/** What a trader pays for one item. Zero means that they do not want it. */
export function sellPrice(i: ItemId, cls: ClassId, shop: string, d?: Deal): number {
  if (i === 'coin') return 0;
  const from = GOODS[i], far = from && from !== (shop === 'abbey' ? 'abbey' : 'gravehaven');
  return Math.max(0, Math.floor(worth(i) * (far ? FAR : 1) * (CLASSES[cls].sell + (terms(d) > 0 ? terms(d) : 0)) + 1e-9));
}
/** How many units one purchase gives. */
export const lot = (i: ItemId | WeaponId): number => (i === 'bolt' ? 5 : 1);
