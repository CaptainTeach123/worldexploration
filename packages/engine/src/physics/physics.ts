import RAPIER from '@dimforge/rapier3d-compat';

export type ColliderDesc =
  | { t: 'box'; x: number; y: number; z: number; hx: number; hy: number; hz: number; yaw: number }
  | { t: 'cyl'; x: number; y: number; z: number; r: number; hh: number };
export interface Vec3 { x: number; y: number; z: number }

let ready: Promise<void> | null = null;
export const initPhysics = (): Promise<void> => (ready ??= RAPIER.init());

/** Static world plus kinematic capsules. Used unchanged by the server and by client prediction. */
export class PhysicsWorld {
  private readonly world = new RAPIER.World({ x: 0, y: -9.81, z: 0 });
  private readonly kcc: RAPIER.KinematicCharacterController;
  private readonly ray = new RAPIER.Ray({ x: 0, y: 0, z: 0 }, { x: 0, y: 0, z: 1 });
  private readonly groups = new Map<string, RAPIER.Collider[]>();
  private dirty = false;

  constructor() {
    const k = (this.kcc = this.world.createCharacterController(0.03));
    k.setUp({ x: 0, y: 1, z: 0 });
    k.setMaxSlopeClimbAngle((52 * Math.PI) / 180);
    k.setMinSlopeSlideAngle((56 * Math.PI) / 180);
    k.enableAutostep(0.42, 0.18, false);
    k.enableSnapToGround(0.35);
  }
  get groupCount(): number { return this.groups.size; }
  hasGroup(key: string): boolean { return this.groups.has(key); }

  /** Add a named batch, for example one terrain chunk. */
  addGroup(key: string, descs: readonly ColliderDesc[], heights?: { data: Float32Array; n: number; size: number; x: number; z: number }): void {
    if (this.groups.has(key)) return;
    const list: RAPIER.Collider[] = [];
    if (heights) {
      const { data, n, size, x, z } = heights;
      const d = RAPIER.ColliderDesc.heightfield(n, n, data, { x: size, y: 1, z: size }).setTranslation(x + size / 2, 0, z + size / 2);
      list.push(this.world.createCollider(d));
    }
    for (const c of descs) {
      const d = c.t === 'box'
        ? RAPIER.ColliderDesc.cuboid(c.hx, c.hy, c.hz).setRotation({ x: 0, y: Math.sin(c.yaw / 2), z: 0, w: Math.cos(c.yaw / 2) })
        : RAPIER.ColliderDesc.cylinder(c.hh, c.r);
      list.push(this.world.createCollider(d.setTranslation(c.x, c.y, c.z)));
    }
    this.groups.set(key, list);
    this.dirty = true;
  }
  removeGroup(key: string): void {
    const l = this.groups.get(key);
    if (!l) return;
    for (const c of l) this.world.removeCollider(c, false);
    this.groups.delete(key);
    this.dirty = true;
  }
  /** Rebuild the query structure after colliders have changed. */
  sync(): void { if (this.dirty) { this.world.step(); this.dirty = false; } }

  createCapsule(radius: number, height: number): RAPIER.Collider {
    this.dirty = true;
    // Capsules are excluded from queries by group, so characters do not wedge into one another.
    return this.world.createCollider(RAPIER.ColliderDesc.capsule(height / 2 - radius, radius).setCollisionGroups(0x00020001));
  }
  removeCapsule(c: RAPIER.Collider): void { this.world.removeCollider(c, false); this.dirty = true; }

  /** Move a capsule whose feet are at `pos`. Writes the corrected position and returns whether it is grounded. */
  moveCapsule(c: RAPIER.Collider, height: number, pos: Vec3, dx: number, dy: number, dz: number): boolean {
    c.setTranslation({ x: pos.x, y: pos.y + height / 2 + 0.03, z: pos.z });
    this.kcc.computeColliderMovement(c, { x: dx, y: dy, z: dz }, RAPIER.QueryFilterFlags.EXCLUDE_SENSORS, 0x00020001);
    const m = this.kcc.computedMovement();
    pos.x += m.x; pos.y += m.y; pos.z += m.z;
    return this.kcc.computedGrounded();
  }

  /** Distance to the first static hit, or `max`. Direction must be normalised. */
  raycast(ox: number, oy: number, oz: number, dx: number, dy: number, dz: number, max: number): number {
    const r = this.ray;
    r.origin.x = ox; r.origin.y = oy; r.origin.z = oz; r.dir.x = dx; r.dir.y = dy; r.dir.z = dz;
    const h = this.world.castRay(r, max, true, undefined, 0x00020001);
    return h ? h.timeOfImpact : max;
  }
  dispose(): void { this.world.free(); }
}
