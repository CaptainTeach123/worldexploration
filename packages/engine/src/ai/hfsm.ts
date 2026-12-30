/** Hierarchical state machine. A state may name a parent whose `tick` runs first and may pre-empt it. */
export interface StateDef<C> {
  parent?: string;
  enter?(c: C): void;
  exit?(c: C): void;
  /** Return the name of a state to transition to, or void to remain. */
  tick?(c: C, dt: number): string | void;
}
export type StateTable<C> = Record<string, StateDef<C>>;

export class Hfsm<C> {
  time = 0;
  constructor(private readonly table: StateTable<C>, public state: string) {}
  start(c: C): void { this.time = 0; this.table[this.state].enter?.(c); }
  go(c: C, next: string): void {
    if (next === this.state) return;
    if (!this.table[next]) throw new Error(`Unknown state: ${next}`);
    this.table[this.state].exit?.(c);
    this.state = next; this.time = 0;
    this.table[next].enter?.(c);
  }
  tick(c: C, dt: number): void {
    this.time += dt;
    const def = this.table[this.state];
    if (def.parent) {
      const up = this.table[def.parent].tick?.(c, dt);
      if (up && up !== this.state) { this.go(c, up); return; }
    }
    const next = def.tick?.(c, dt);
    if (next) this.go(c, next);
  }
}
