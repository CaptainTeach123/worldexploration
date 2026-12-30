import { toWorld, type Collider, type Placement } from './types';

/** Shared dimensions, so that visual geometry and collision come from the same numbers. */
export interface ChurchDims { naveW: number; aisleW: number; bays: number; bay: number; aisleH: number; naveH: number; towerH: number; towers: number; ruin: number; half: number; len: number; door: number; wall: number; tw: number }
export function churchDims(p: Record<string, number>): ChurchDims {
  const naveW = p.naveW ?? 11, aisleW = p.aisleW ?? 5, bays = p.bays ?? 8, bay = p.bay ?? 6;
  return {
    naveW, aisleW, bays, bay, aisleH: p.aisleH ?? 9, naveH: p.naveH ?? 22, towerH: p.towerH ?? 44, towers: p.towers ?? 2, ruin: p.ruin ?? 0,
    half: naveW / 2 + aisleW, len: bays * bay + 8, door: p.door ?? 3.4, wall: 1.1, tw: aisleW + 2.2,
  };
}

export function churchColliders(pl: Placement): Collider[] {
  const d = churchDims(pl.p ?? {}), out: Collider[] = [];
  const box = (lx: number, lz: number, hx: number, hz: number, h: number): void => {
    const [x, z] = toWorld(pl.x, pl.z, pl.yaw, lx, lz);
    out.push({ t: 'box', x, y: pl.y + h / 2, z, hx, hy: h / 2, hz, yaw: pl.yaw });
  };
  const cyl = (lx: number, lz: number, r: number, h: number): void => {
    const [x, z] = toWorld(pl.x, pl.z, pl.yaw, lx, lz);
    out.push({ t: 'cyl', x, y: pl.y + h / 2, z, r, hh: h / 2 });
  };
  const gapBay = d.ruin > 0 ? 3 : -1;
  for (const s of [-1, 1]) {
    for (let i = 0; i < d.bays; i++) {
      if (i === gapBay && s === 1) continue;
      box(s * d.half, -8 - (i + 0.5) * d.bay, d.wall / 2, d.bay / 2, d.aisleH);
    }
    for (let i = 0; i <= d.bays; i++) {
      box(s * (d.half + 1.3), -8 - i * d.bay, 1.0, 0.55, d.aisleH);
      if (d.aisleW > 0 && i > 0 && i < d.bays) cyl(s * d.naveW / 2, -8 - i * d.bay, 0.62, d.aisleH);
    }
    // West front, either side of the portal.
    const inner = d.door / 2, outer = d.half + (d.towers === 2 ? 1.1 : 0.4);
    box(s * (inner + outer) / 2, -0.9, (outer - inner) / 2, 0.9, 12);
    if (d.towers === 2) box(s * (d.half + 1.1 - d.tw / 2), -4.2, d.tw / 2, 4.0, 12);
    else box(s * d.half, -4.5, d.wall / 2, 3.6, d.aisleH);
  }
  box(0, -d.len, d.half, d.wall / 2, d.aisleH);
  if (!d.ruin) box(0, -d.len + 5.5, 1.7, 0.7, 1.1);
  return out;
}
