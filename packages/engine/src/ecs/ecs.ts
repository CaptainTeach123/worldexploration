/** Small sparse-set ECS. Components are plain objects in dense arrays, so iteration does not allocate. */
export type Entity = number;

export class Store<T> {
  readonly dense: T[] = [];
  readonly entities: Entity[] = [];
  private readonly sparse = new Map<Entity, number>();
  constructor(readonly name: string) {}
  get size(): number { return this.dense.length; }
  has(e: Entity): boolean { return this.sparse.has(e); }
  get(e: Entity): T | undefined { const i = this.sparse.get(e); return i === undefined ? undefined : this.dense[i]; }
  set(e: Entity, v: T): T {
    const i = this.sparse.get(e);
    if (i !== undefined) this.dense[i] = v;
    else { this.sparse.set(e, this.dense.length); this.dense.push(v); this.entities.push(e); }
    return v;
  }
  delete(e: Entity): void {
    const i = this.sparse.get(e);
    if (i === undefined) return;
    const last = this.dense.length - 1;
    if (i !== last) { this.dense[i] = this.dense[last]; this.entities[i] = this.entities[last]; this.sparse.set(this.entities[i], i); }
    this.dense.pop(); this.entities.pop(); this.sparse.delete(e);
  }
}

export class World {
  private next = 1;
  private readonly live = new Set<Entity>();
  private readonly stores: Store<unknown>[] = [];
  private readonly doomed: Entity[] = [];
  get count(): number { return this.live.size; }

  define<T>(name: string): Store<T> { const s = new Store<T>(name); this.stores.push(s as Store<unknown>); return s; }
  create(): Entity { const e = this.next++; this.live.add(e); return e; }
  alive(e: Entity): boolean { return this.live.has(e); }
  /** Deferred until flush(), so that systems can destroy entities while iterating. */
  destroy(e: Entity): void { this.doomed.push(e); }
  flush(): void {
    for (const e of this.doomed) { if (this.live.delete(e)) for (const s of this.stores) s.delete(e); }
    this.doomed.length = 0;
  }
  /** Iterate entities that have both components, driven by the smaller store. */
  each2<A, B>(a: Store<A>, b: Store<B>, fn: (e: Entity, a: A, b: B) => void): void {
    const small = a.size <= b.size ? a : b;
    for (let i = small.entities.length - 1; i >= 0; i--) {
      const e = small.entities[i], ca = a.get(e), cb = b.get(e);
      if (ca !== undefined && cb !== undefined) fn(e, ca, cb);
    }
  }
}
