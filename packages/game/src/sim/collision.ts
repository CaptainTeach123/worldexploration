import { ChunkStreamer } from '@nocturne/engine/world/chunkStreamer';
import { PhysicsWorld } from '@nocturne/engine/physics/physics';
import { MOVE } from '@tln/shared/config';
import type { WorldMap } from '../world/worldMap';
import { CHUNK } from '../world/types';
import type { MoveFn } from './movement';

const N = 32;
/** Streams static collision around players. Shared by the server and by client prediction. */
export class CollisionWorld {
  readonly phys = new PhysicsWorld();
  private readonly streamer: ChunkStreamer;
  constructor(readonly map: WorldMap, radius = 110) {
    this.streamer = new ChunkStreamer(CHUNK, radius, (cx, cz, key) => {
      const data = new Float32Array((N + 1) * (N + 1)), x0 = cx * CHUNK, z0 = cz * CHUNK, s = CHUNK / N;
      // Rapier stores heights column-major: rows run along Z and columns along X.
      for (let i = 0; i <= N; i++) for (let j = 0; j <= N; j++) data[i * (N + 1) + j] = map.height(x0 + i * s, z0 + j * s);
      this.phys.addGroup(key, map.colliders(cx, cz), { data, n: N, size: CHUNK, x: x0, z: z0 });
    }, (key) => this.phys.removeGroup(key));
  }
  /** Returns the number of chunks still pending. */
  update(foci: { x: number; z: number }[], budget = Infinity): number { const n = this.streamer.update(foci, budget); this.phys.sync(); return n; }
  setGate(open: boolean): void {
    if (open) this.phys.removeGroup('gate'); else this.phys.addGroup('gate', [this.map.gateCollider()]);
    this.phys.sync();
  }
  /** A mover bound to one capsule. */
  mover(): { move: MoveFn; dispose(): void } {
    const c = this.phys.createCapsule(MOVE.radius, MOVE.height);
    return { move: (b, dx, dy, dz) => this.phys.moveCapsule(c, MOVE.height, b, dx, dy, dz), dispose: () => this.phys.removeCapsule(c) };
  }
}
