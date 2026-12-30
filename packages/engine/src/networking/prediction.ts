/**
 * Client prediction with server reconciliation. S is the predicted state and C is a command with a sequence number.
 * On every authoritative state the unacknowledged commands are replayed, and the visual error is
 * handed back so that it can be smoothed rather than snapped.
 */
export class Predictor<S, C extends { seq: number }> {
  readonly pending: C[] = [];
  corrections = 0;
  /** What was predicted straight after each pending command, so that a correct guess costs no replay. */
  private readonly guesses = new Map<number, S>();
  constructor(public state: S, private readonly step: (s: S, c: C) => void, private readonly copy: (s: S) => S, private readonly same: (a: S, b: S) => boolean = () => false) {}
  apply(c: C): void { this.pending.push(c); this.step(this.state, c); this.guesses.set(c.seq, this.copy(this.state)); if (this.pending.length > 90) this.guesses.delete(this.pending.shift()!.seq); }
  reconcile(auth: S, ack: number): S {
    const before = this.state;
    const guess = this.guesses.get(ack);
    while (this.pending.length && this.pending[0].seq <= ack) this.guesses.delete(this.pending.shift()!.seq);
    if (guess && this.same(guess, auth)) return before;
    const s = this.copy(auth);
    for (const c of this.pending) { this.step(s, c); this.guesses.set(c.seq, this.copy(s)); }
    this.state = s;
    return before;
  }
}
