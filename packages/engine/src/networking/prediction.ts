/**
 * Client prediction with server reconciliation. S is the predicted state and C is a command with a sequence number.
 * On every authoritative state the unacknowledged commands are replayed, and the visual error is
 * handed back so that it can be smoothed rather than snapped.
 */
export class Predictor<S, C extends { seq: number }> {
  readonly pending: C[] = [];
  corrections = 0;
  constructor(public state: S, private readonly step: (s: S, c: C) => void, private readonly copy: (s: S) => S) {}
  apply(c: C): void { this.pending.push(c); this.step(this.state, c); if (this.pending.length > 90) this.pending.shift(); }
  reconcile(auth: S, ack: number): S {
    const before = this.state;
    while (this.pending.length && this.pending[0].seq <= ack) this.pending.shift();
    const s = this.copy(auth);
    for (const c of this.pending) this.step(s, c);
    this.state = s;
    return before;
  }
}
