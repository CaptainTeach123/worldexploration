import type { ItemId, WeaponId } from '@tln/shared/protocol';
export interface ItemDef { name: string; price: number; blurb: string; max: number }
export const ITEMS: Record<ItemId, ItemDef> = {
  wood: { name: 'Firewood', price: 2, max: 12, blurb: 'Three pieces make a camp. More keep it alive.' },
  rowan: { name: 'Rowan sprig', price: 6, max: 9, blurb: 'Hung at thresholds. The old wood remembers a promise made over it.' },
  salt: { name: 'Blessed salt', price: 8, max: 6, blurb: 'Poured in a ring. What has no footprints cannot cross it.' },
  oil: { name: 'Lamp oil', price: 5, max: 4, blurb: 'Half a night of light.' },
  bandage: { name: 'Linen bandage', price: 7, max: 5, blurb: 'Closes a wound, if you are left alone long enough.' },
  bread: { name: 'Black bread', price: 3, max: 6, blurb: 'Eaten walking.' },
  silver: { name: 'Silvered dust', price: 14, max: 3, blurb: 'Worked along an edge. Hounds bleed from it.' },
  tripwire: { name: 'Tripwire and bells', price: 6, max: 4, blurb: 'Rings before anything else does.' },
  coin: { name: 'Coin', price: 0, max: 999, blurb: 'Good inside walls.' },
  bolt: { name: 'Quarrel', price: 1, max: 30, blurb: 'Iron-headed.' },
  bell: { name: 'Hand bell', price: 12, max: 1, blurb: 'A true voice. It cannot be copied.' },
};
export const START_KIT: Partial<Record<ItemId, number>> = { coin: 60, wood: 1, bandage: 1, bread: 2, oil: 1 };
export const SHOPS: Record<string, (ItemId | WeaponId)[]> = {
  apothecary: ['bandage', 'salt', 'rowan', 'silver', 'oil'],
  smith: ['spear', 'axe', 'crossbow', 'bolt', 'tripwire'],
  innkeep: ['bread', 'wood', 'oil', 'bell'],
};
