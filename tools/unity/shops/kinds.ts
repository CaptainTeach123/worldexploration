/**
 * Things of the shops that are placed in the world. Rooms are near things: until somebody stands before the door nothing of them is
 * drawn. `flat` ones never reach the rules, and the others have their solids in Rules/World/DetailSolids.cs as well as here.
 */
export const SHOP_KINDS: Record<string, { flat: boolean; ends: [number, number, number] }> = {
  shoproom: { flat: true, ends: [31, 36, 42] }, shopsign: { flat: true, ends: [34, 75, 130] }, shopawning: { flat: true, ends: [34, 80, 140] },
  shoppost: { flat: false, ends: [34, 75, 130] }, shopflags: { flat: true, ends: [30, 65, 110] },
};
export const isShopKind = (kind: string): boolean => kind in SHOP_KINDS;
/** The post of a sign that stands in the open. */
export const POST: [r: number, half: number] = [0.15, 1.7];
