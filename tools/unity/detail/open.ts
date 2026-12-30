import type { MeshBuilder } from '@nocturne/engine/renderer/meshBuilder';
import type { Placement } from '@tln/game/world/types';
import { placementId } from '@tln/game/world/worldMap';
import { makeRng } from '@tln/shared/math';
import { front } from './front';
import { lyingDown } from './kit';
import { room, type Room } from './kit/rooms';

/** Houses whose doors stand open, by day and by night, and why. The story is told in ./stories.ts. */
export const OPEN: Record<string, Room> = {
  'house@-33.0,-17.0': 'taproom', 'house@-32.5,11.0': 'dispensary', 'house@32.5,11.0': 'chapel',
  'house@-10.1,-54.4': 'kitchen', 'house@10.0,-78.0': 'workshop', 'house@-10.0,-78.9': 'sickroom', 'house@10.6,-46.8': 'stripped', 'house@-10.8,-103.4': 'stripped',
  'house@-53.6,-11.7': 'sickroom', 'house@-75.2,6.4': 'stripped', 'house@60.8,-11.7': 'kitchen', 'house@51.8,6.0': 'workshop', 'house@77.4,-12.2': 'stripped',
  'house@-2.3,105.0': 'kitchen', 'house@-65.1,57.4': 'stripped', 'house@65.2,48.9': 'workshop', 'house@14.0,-4792.0': 'kitchen', 'house@66.0,-4794.0': 'sickroom',
};

/** Takes the closed door out of a house that has just been built, and stands a room behind the opening. */
export function openDoor(b: MeshBuilder, p: Placement): void {
  const kind = OPEN[placementId(p)]; if (!kind) return;
  const f = front(p), z0 = f.z - 0.37, z1 = f.z - 0.24;
  for (const buf of (b as unknown as { bufs: Map<string, { p: number[]; i: number[] }> }).bufs.values()) {
    const inside = (i: number): boolean => { const x = buf.p[i * 3], y = buf.p[i * 3 + 1], z = buf.p[i * 3 + 2]; return Math.abs(x - f.x) < f.w / 2 + 0.12 && y > 0.05 && y < f.h + 0.4 && z > z0 && z < z1; };
    const keep: number[] = []; for (let i = 0; i < buf.i.length; i += 3) if (!(inside(buf.i[i]) && inside(buf.i[i + 1]) && inside(buf.i[i + 2]))) keep.push(buf.i[i], buf.i[i + 1], buf.i[i + 2]);
    buf.i.length = 0; for (const i of keep) buf.i.push(i);
  }
  const r = makeRng(p.seed ^ 0x2a51), w = Math.min(4.4, 2 * (f.half - 0.55 - Math.abs(f.x)) + 1.2), side = f.x > 0 ? -1 : 1;
  b.push().move(f.x, 0.14, f.z - 0.36); lyingDown(b, () => room(b, r, kind, w, Math.min(f.ground - 0.45, f.h + 0.35), f.w, f.h, side)); b.pop();
}
