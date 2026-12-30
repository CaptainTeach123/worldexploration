import { collidersFor } from '@tln/game/world/colliders';
import { DETAIL_BOXES, DETAIL_ROUND, isDetail } from '../detail/solids';
import { toWorld, type Collider, type Placement } from '@tln/game/world/types';

/** Solids of the dressing. Rules/World/Solids.cs repeats these numbers, and DressingTests.cs compares the two. */
type Box = [x: number, y: number, z: number, hx: number, hy: number, hz: number, yaw?: number];
const BOXES: Record<string, Box[]> = {
  coffins: [[0, 0.5, 0, 0.78, 0.5, 1.02]], bier: [[0, 0.45, 0, 0.42, 0.45, 1.05]], deadcart: [[0, 0.65, 0, 0.92, 0.65, 1.2], [0, 0.4, 1.8, 0.62, 0.4, 0.65]],
  carriage: [[0, 1.2, -0.05, 0.92, 1.2, 1.6], [0, 0.35, 2.4, 0.45, 0.35, 0.9], [1.35, 0.3, -0.75, 0.6, 0.3, 0.6]], notice: [[0, 1.1, 0, 0.75, 1.1, 0.2]], vigil: [[0, 0.25, -0.05, 0.48, 0.25, 0.24]],
  kneeler: [[0, 0.2, 0, 0.75, 0.2, 0.25]], fallen: [[0, 0.5, -1.25, 0.75, 0.5, 0.75], [0.35, 0.35, 0.75, 0.6, 0.35, 1.2]],
};
const ROUND: Record<string, [r: number, half: number]> = { statue: [0.78, 1.5], censer: [0.5, 1.2], cage: [0.3, 1.4], wheelpole: [0.32, 1.7], cistern: [1.25, 0.6], urn: [0.5, 0.95], obelisk: [1.72, 1.2], gibbet: [0.55, 2.1], cairn: [1, 0.8], lychlamp: [0.3, 1.4] };
/** Kinds that can be walked over. They matter to the picture only, so the rules never hear of them. */
export const FLAT = new Set(['slabs', 'gutter', 'wheelway', 'court', 'mend', 'roots', 'kerb', 'rosette', 'flowers']);

export function solidsFor(pl: Placement): Collider[] {
  if (FLAT.has(pl.kind)) return [];
  const { x, y, z, yaw, scale: k } = pl, c = ROUND[pl.kind] ?? DETAIL_ROUND[pl.kind], p = pl.p ?? {};
  if (c) return [{ t: 'cyl', x, y: y + c[1] * k, z, r: c[0] * k, hh: c[1] * k }];
  const at = (b: Box): Collider => { const [wx, wz] = toWorld(x, z, yaw, b[0] * k, b[2] * k); return { t: 'box', x: wx, y: y + b[1] * k, z: wz, hx: b[3] * k, hy: b[4] * k, hz: b[5] * k, yaw: yaw + (b[6] ?? 0) }; };
  const boxes: Box[] | undefined = BOXES[pl.kind] ?? DETAIL_BOXES[pl.kind]; if (boxes) return boxes.map(at); if (isDetail(pl.kind)) return [];
  switch (pl.kind) {
    case 'terrace': return [at([0, p.h / 2, 0, p.w / 2 + 0.06, p.h / 2, p.d / 2 + 0.06])];
    case 'bed': return [at([0, 0.2, 0, p.w / 2, 0.2, p.d / 2])];
    case 'rail': return [at([0, 0.8, 0, p.len / 2, 0.8, 0.15])];
    case 'lowwall': return [at([0, 0.42, 0, p.len / 2, 0.42, 0.28])];
    case 'chainrow': return [at([0, 0.45, 0, p.len / 2 + 0.15, 0.45, 0.17])];
    case 'barricade': return [at([0, 0.65, 0, p.w / 2, 0.65, 0.6])];
    // The two leaves stand open, so that only the piers and the leaves themselves are in the way.
    case 'yardgate': return [-1, 1].map((s) => at([s * (p.w / 2 + 0.3), 1.2, 0, 0.32, 1.2, 0.32]));
    case 'crosses': return Array.from({ length: p.n }, (_, i) => at([(i - (p.n - 1) / 2) * 1.05, 0.5, 0, 0.2, 0.5, 0.35]));
    default: return collidersFor(pl);
  }
}
