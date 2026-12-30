import type { ItemId, RecipeId, WeaponId } from '@tln/shared/protocol';
/** What eating something does. `sated` is how many seconds it holds hunger off entirely. */
export interface Food { food: number; heal: number; sated?: number; breath?: boolean }
export interface ItemDef { name: string; price: number; blurb: string; max: number; eat?: Food }
export const ITEMS: Record<ItemId, ItemDef> = {
  wood: { name: 'Firewood', price: 2, max: 12, blurb: 'Three pieces make a camp. More keep it alive.' },
  rowan: { name: 'Rowan sprig', price: 6, max: 9, blurb: 'Hung at thresholds. The old wood remembers a promise made over it.' },
  salt: { name: 'Blessed salt', price: 8, max: 6, blurb: 'Poured in a ring. What has no footprints cannot cross it.' },
  oil: { name: 'Lamp oil', price: 5, max: 4, blurb: 'Half a night of light.' },
  bandage: { name: 'Linen bandage', price: 7, max: 5, blurb: 'Closes a wound, if you are left alone long enough.' },
  bread: { name: 'Black bread', price: 3, max: 6, blurb: 'Eaten walking.', eat: { food: 24, heal: 14, breath: true } },
  silver: { name: 'Silvered dust', price: 14, max: 3, blurb: 'Worked along an edge. Hounds bleed from it.' },
  tripwire: { name: 'Tripwire and bells', price: 6, max: 4, blurb: 'Rings before anything else does.' },
  coin: { name: 'Coin', price: 0, max: 999, blurb: 'Good inside walls.' },
  bolt: { name: 'Quarrel', price: 1, max: 30, blurb: 'Iron-headed.' },
  bell: { name: 'Hand bell', price: 12, max: 1, blurb: 'A true voice. It cannot be copied.' },
  yarrow: { name: 'Yarrow', price: 4, max: 6, blurb: 'Chewed and pressed to a cut. Better in a pot.', eat: { food: 2, heal: 12 } },
  mushroom: { name: 'Penny bun', price: 4, max: 6, blurb: 'The brown ones. Only the brown ones.', eat: { food: 9, heal: 0 } },
  berries: { name: 'Brambles', price: 2, max: 8, blurb: 'Sharp, and full of seeds.', eat: { food: 8, heal: 3 } },
  turnip: { name: 'Turnip', price: 3, max: 6, blurb: 'Gone wild, and tougher for it.', eat: { food: 11, heal: 0 } },
  pork: { name: 'Salt pork', price: 6, max: 4, blurb: 'Hard as a boot until it meets a pot.', eat: { food: 14, heal: 0 } },
  pottage: { name: 'Pottage', price: 9, max: 4, blurb: 'Roots and mushrooms, cooked until they agree.', eat: { food: 55, heal: 30, sated: 8 * 60, breath: true } },
  stew: { name: 'Hunter’s stew', price: 14, max: 4, blurb: 'A bowl that makes the dark wait.', eat: { food: 90, heal: 60, sated: 16 * 60, breath: true } },
  broth: { name: 'Yarrow broth', price: 11, max: 4, blurb: 'Bitter. Closes wounds from the inside.', eat: { food: 30, heal: 80, sated: 4 * 60, breath: true } },
  spice: { name: 'Southern pepper', price: 18, max: 4, blurb: 'Cheap in the city. The abbey has not tasted it since spring.' },
  wine: { name: 'Cask wine', price: 12, max: 4, blurb: 'The brothers will say it is for the altar.' },
  relic: { name: 'Pilgrim badge', price: 15, max: 6, blurb: 'Stamped at Saint Veyr’s. In Gravehaven they pin them over the door.' },
};
export const SHOPS: Record<string, (ItemId | WeaponId)[]> = {
  apothecary: ['bandage', 'salt', 'rowan', 'silver', 'oil'],
  smith: ['spear', 'axe', 'crossbow', 'bolt', 'tripwire'],
  innkeep: ['bread', 'turnip', 'pork', 'wood', 'oil', 'bell'],
  abbey: ['bread', 'bandage', 'oil', 'salt', 'wood'],
};
/** Goods that traders only show to one of their own. */
export const MERCHANT_STOCK: Record<string, (ItemId | WeaponId)[]> = { apothecary: ['spice', 'bell'], smith: ['silver', 'oil', 'knife'], innkeep: ['wine', 'spice', 'bandage'], abbey: ['relic', 'silver', 'rowan', 'bolt'] };
/** Where each trade good comes from. It sells for much more in the other place. */
export const GOODS: Partial<Record<ItemId, 'gravehaven' | 'abbey'>> = { spice: 'gravehaven', wine: 'gravehaven', relic: 'abbey' };
/** One pot gives two bowls. */
export const RECIPES: Record<RecipeId, { needs: Partial<Record<ItemId, number>>; makes: number }> = {
  pottage: { needs: { turnip: 1, mushroom: 1 }, makes: 2 },
  broth: { needs: { yarrow: 2, mushroom: 1 }, makes: 2 },
  stew: { needs: { pork: 1, turnip: 2 }, makes: 2 },
};
