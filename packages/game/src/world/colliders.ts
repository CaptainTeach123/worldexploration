import { churchColliders } from './church';
import { toWorld, type Collider, type Placement } from './types';

/** Trunk radius at chest height for scale 1. */
export const TREE_RADIUS: Record<string, number> = { oak: 0.85, oldoak: 1.7, pine: 0.42, dead: 0.45, sapling: 0 };

type Local = [lx: number, ly: number, lz: number, hx: number, hy: number, hz: number, yaw?: number];
const BOXES: Record<string, Local[]> = {
  wagon: [[0, 0.9, 0, 1.1, 0.9, 1.9]], stall: [[0, 0.5, 0, 1.5, 0.5, 0.6]], barrel: [[0, 0.5, 0, 0.35, 0.5, 0.35]], crates: [[0, 0.6, 0, 0.7, 0.6, 0.6]],
  tomb: [[0, 0.5, 0, 0.5, 0.5, 1.0]], cross: [[0, 1, 0, 0.35, 1, 0.3]], grave: [[0, 0.4, 0, 0.36, 0.4, 0.14]], bench: [[0, 0.25, 0, 0.9, 0.25, 0.25]],
  planter: [[0, 0.3, 0, 0.5, 0.3, 0.28]], woodpile: [[0, 0.55, 0, 0.95, 0.55, 0.26]], sacks: [[0, 0.4, 0, 0.6, 0.4, 0.32]],
  m_stallfood: [[0, 0.6, 0, 1.6, 0.6, 0.8]], m_stallcloth: [[0, 0.6, 0, 1.6, 0.6, 0.8]], m_horsecart: [[0, 0.9, 0, 0.85, 0.9, 2.3]], m_clutter: [[0, 0.5, 0, 0.75, 0.5, 0.55]],
  shrine: [[0, 1.5, 0, 0.8, 1.5, 0.7]], ruinwall: [[0, 1.4, 0, 2.6, 1.4, 0.45]], stone: [[0, 1.7, 0, 0.75, 1.7, 0.45]], log: [[0, 0.25, 0, 1.4, 0.25, 0.28]],
};
const CYLS: Record<string, [r: number, hh: number]> = { lamp: [0.2, 2], well: [1.15, 0.5], monument: [2.6, 1.6], rock: [1.05, 0.8], brazier: [0.4, 0.6], torch: [0.12, 1], m_fountain: [2.7, 1.2], m_knight: [0.5, 1.5] };

export function collidersFor(pl: Placement): Collider[] {
  const { x, y, z, yaw, scale: sc } = pl;
  const tr = TREE_RADIUS[pl.kind];
  if (tr !== undefined) return tr > 0 ? [{ t: 'cyl', x, y: y + 3, z, r: tr * sc, hh: 3.5 }] : [];
  const c = CYLS[pl.kind];
  if (c) return [{ t: 'cyl', x, y: y + c[1] * sc, z, r: c[0] * sc, hh: c[1] * sc }];
  const at = (l: Local): Collider => {
    const [wx, wz] = toWorld(x, z, yaw, l[0] * sc, l[2] * sc);
    return { t: 'box', x: wx, y: y + l[1] * sc, z: wz, hx: l[3] * sc, hy: l[4] * sc, hz: l[5] * sc, yaw: yaw + (l[6] ?? 0) };
  };
  if (BOXES[pl.kind]) return BOXES[pl.kind].map(at);
  const p = pl.p ?? {};
  switch (pl.kind) {
    case 'church': return churchColliders(pl);
    case 'house': return [at([0, 5, 0, p.w / 2, 5, p.d / 2])];
    case 'forge': {
      const w = p.w / 2, d = p.d / 2;
      return [at([0, 3, -d + 0.3, w, 3, 0.3]), at([-w + 0.3, 3, -d / 2, 0.3, 3, d / 2]), at([w - 0.3, 3, 0, 0.3, 3, d]), at([-1.5, 0.6, -d + 1.8, 1.3, 0.6, 0.9]), at([1.4, 0.45, 0.5, 0.4, 0.45, 0.3])];
    }
    case 'cottage': {
      const w = p.w / 2, d = p.d / 2;
      return [at([0, 1.5, -d, w, 1.5, 0.25]), at([-w, 1.5, 0, 0.25, 1.5, d]), at([w, 1.5, 0, 0.25, 1.5, d]), at([-(w + 0.7) / 2, 1.5, d, (w - 0.7) / 2, 1.5, 0.25]), at([(w + 0.7) / 2, 1.5, d, (w - 0.7) / 2, 1.5, 0.25])];
    }
    case 'wall': return [at([0, 5, 0, p.len / 2, 5, 1.2])];
    case 'tower': return [{ t: 'cyl', x, y: y + 7, z, r: p.r, hh: 7 }];
    case 'gatehouse': return [at([-6.2, 7, 0, 3.7, 7, 4]), at([6.2, 7, 0, 3.7, 7, 4])];
    case 'archway': return [at([-p.w / 2, 2.5, 0, 0.5, 2.5, 0.6]), at([p.w / 2, 2.5, 0, 0.5, 2.5, 0.6])];
    case 'bridge': return [at([0, -0.35, 0, 3.6, 0.35, 24]), at([-3.3, 0.5, 0, 0.3, 0.55, 24]), at([3.3, 0.5, 0, 0.3, 0.55, 24])];
    case 'fence': return [at([0, 0.8, 0, p.len / 2, 0.8, 0.1])];
    default: return [];
  }
}
