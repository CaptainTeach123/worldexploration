/** Utility selection: every option scores the situation, and the best one above the threshold wins. */
export interface Option<C> { name: string; score(c: C): number }
export function choose<C>(c: C, options: readonly Option<C>[], threshold = 0.01, current?: string, stick = 0.1): string | null {
  let best: string | null = null, bs = threshold;
  for (const o of options) {
    // Hysteresis stops the choice flickering between near-equal options.
    const s = o.score(c) + (o.name === current ? stick : 0);
    if (s > bs) { bs = s; best = o.name; }
  }
  return best;
}
