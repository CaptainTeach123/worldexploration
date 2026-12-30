import { MeshBuilder, type V2 } from '@nocturne/engine/renderer/meshBuilder';
import type { Placement } from '@tln/game/world/types';
import { toWorld } from '@tln/game/world/types';
import { TILES } from '../../../apps/client/src/view/library';
import { buildHouse } from '../../../apps/client/src/kit/house';

/** Where the door and the windows of a house are, in its own space. The wall of the ground floor stands at z = `z`. */
export interface Front { x: number; w: number; h: number; z: number; half: number; windows: { x: number; w: number }[]; eaves: number; ground: number; out: number }
const known = new Map<string, Front>();

/** The kit decides where a door goes while it builds, so the front is read from the holes that it cuts in the first wall. */
export function front(p: Placement): Front {
  const key = `${p.seed}|${p.x}|${p.z}`, have = known.get(key); if (have) return have;
  const b = new MeshBuilder(TILES), cut = b.extrude.bind(b); let holes: V2[][] | null = null; b.level = 0;
  b.extrude = (o, h, a, c, q) => { if (!holes && h.length) holes = h; return cut(o, h, a, c, q); };
  buildHouse(b, p); if (!holes) throw new Error(`No door in ${p.kind} at ${p.x}, ${p.z}`);
  const span = (h: V2[]): { x: number; w: number; h: number } => { const xs = h.map((q) => q[0]), a = Math.min(...xs), c = Math.max(...xs); return { x: (a + c) / 2, w: c - a, h: Math.max(...h.map((q) => q[1])) }; };
  const list = holes as V2[][], d = span(list[0]), q = p.p!, ground = q.grand ? 4.2 : 3.5;
  const f: Front = { ...d, z: q.d / 2, half: q.w / 2, windows: list.slice(1).map(span), ground, eaves: ground + (q.floors - 1) * 3.05, out: q.style === 0 ? 0 : 0.34 };
  known.set(key, f); return f;
}
/** A point before the front: `lx` along it and `off` metres out from the wall. */
export const before = (p: Placement, lx: number, off: number): [number, number] => toWorld(p.x, p.z, p.yaw, lx, p.p!.d / 2 + off);
