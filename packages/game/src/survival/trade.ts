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
/** Better terms are rounded down and worse ones up. Most goods cost less than twenty coin, so ordinary rounding would hide a round that was won. */
export function buyPrice(i: ItemId | WeaponId, d?: Deal): number {
  const w = worth(i) * (1 - terms(d));
  return Math.max(1, terms(d) > 0 ? Math.floor(w + 1e-9) : Math.ceil(w - 1e-9));
}
/** What a trader pays for one item. Zero means that they do not want it. */
export function sellPrice(i: ItemId, cls: ClassId, shop: string, d?: Deal): number {
  if (i === 'coin') return 0;
  const from = GOODS[i], far = from && from !== (shop === 'abbey' ? 'abbey' : 'gravehaven'), w = worth(i) * (far ? FAR : 1), { sell } = CLASSES[cls];
  // A merchant is owed the odd half coin. Rounded down like the rest, bread and turnips would earn them no bonus. Goods bought by the handful stay out of it, or a quiver would pay for itself.
  const usual = cls === 'merchant' && lot(i) === 1 ? Math.round(w * sell) : 0;
  return Math.max(usual, Math.floor(w * (sell + Math.max(0, terms(d))) + 1e-9));
}
/** How many units one purchase gives. */
export const lot = (i: ItemId | WeaponId): number => (i === 'bolt' ? 5 : 1);
/** How many units one gift hands over. */
export const handful = (i: ItemId): number => (i === 'coin' ? 10 : lot(i));
