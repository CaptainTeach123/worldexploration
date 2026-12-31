/**
 * What the cutaway does with a thing that stands or hangs by itself: it goes whole or stays whole. The number names a box in
 * Shaders/NightCut.hlsl, and lies in the upper half of the vertex alpha, above how far the wind moves the vertex.
 * Kinds that are missing here are cut by the pixel: buildings, trees, and whatever is fixed to the wall of a house.
 */
import type { Placement } from '@tln/game/world/types';
import type { Part } from '../lib';

const [POST, LAMP, ARCH, STATUE, GALLOWS, RAIL, WIDE, PIER, CHAIN, STAGE, LINE, SPAN, SIGN, TURRET, LOW] = Array.from({ length: 15 }, (_, i) => i + 1);
const KINDS: Record<string, number> = {
  cage: POST, censer: POST, lychlamp: POST, notice: POST, lamp: LAMP,
  urn: POST, crates: POST, bier: POST, cross: POST, tomb: POST, woodpile: POST,
  statue: STATUE, stall: STATUE, well: STATUE, cistern: STATUE, scaffold: STAGE, shrine: STATUE,
  gibbet: GALLOWS, wheelpole: GALLOWS, yardgate: STATUE,
  rail: RAIL, chainrow: RAIL, fence: RAIL, lowwall: RAIL, crosses: RAIL, ruinwall: RAIL,
  terrace: WIDE, wagon: WIDE, tent: WIDE, deadcart: WIDE, bed: WIDE, cairn: STATUE, fallen: WIDE,
  garland: CHAIN, washing: LINE, sign: SIGN, hanger: SIGN,
  archway: ARCH, teeth: ARCH,
  // What ends below the knee, and all paving, hides nobody and is left out, or its shadow would stay on the bare ground.
  barrel: LOW, brazier: LOW, sacks: LOW, m_clutter: LOW, grave: LOW, barricade: POST, coffins: LOW, vigil: LOW, kneeler: LOW,
  barrow: LOW, chattel: LOW, coffinwork: LOW, exvoto: LOW, goods: LOW, hitch: LOW, meal: LOW, mortar: LOW,
  // What tools/unity/shops adds. Rooms are cut as the house round them, and signs and awnings go with its front.
  shopsign: SIGN, shopawning: SIGN, shoppost: GALLOWS, shopflags: LINE,
  // What tools/unity/streets adds.
  span: SPAN, gateway: SPAN, stair: TURRET, pier: PIER, niche: POST, corner: STATUE, streetlamp: POST,
};
/** The number for one placement, 0 for what the pixel cuts. */
export const cutOf = (p: Placement): number => KINDS[p.kind] ?? 0;

/**
 * Writes the number into every part whose material reads it (`cut` below 0 in Art/materials.json). The lower half holds the wind, or
 * where nothing moves the row of NightSpans for a bridge.
 */
export function stamp(parts: Part[], p: Placement, reads: (mat: string) => { sway: boolean } | null): Part[] {
  const cut = cutOf(p), low = p.kind === 'span' ? p.p!.v : p.kind === 'gateway' ? 10 : 0;
  for (const q of parts) {
    // Ivy keeps all of its alpha for the wind, but not where it would stay behind in the air.
    if (cut && q.mat === 'leaf_ivy') q.mat = 'leaf_span';
    const m = reads(q.mat); if (!m) continue;
    const n = q.attrs.position.a.length / 3, old = q.attrs.sway?.a; q.attrs.sway = { n: 1, a: Float32Array.from({ length: n }, (_, i) => (cut * 16 + (m.sway && old ? Math.round(Math.min(1, Math.max(0, old[i])) * 15) : low)) / 255) };
  }
  return parts;
}
