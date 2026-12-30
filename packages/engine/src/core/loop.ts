/** Fixed-timestep accumulator. Rendering receives alpha, the fraction of the next step already elapsed. */
export class FixedLoop {
  private acc = 0;
  private last = -1;
  steps = 0;
  constructor(readonly dt: number, private readonly step: (dt: number) => void, private readonly maxSteps = 6) {}

  /** Advance to `nowMs` and return the interpolation alpha. */
  advance(nowMs: number): number {
    if (this.last < 0) this.last = nowMs;
    this.acc += Math.min(0.25, (nowMs - this.last) / 1000);
    this.last = nowMs;
    let n = 0;
    while (this.acc >= this.dt && n < this.maxSteps) { this.step(this.dt); this.acc -= this.dt; n++; this.steps++; }
    // Drop time that cannot be caught up, to avoid a spiral of death.
    if (n === this.maxSteps) this.acc = Math.min(this.acc, this.dt);
    return this.acc / this.dt;
  }
}
