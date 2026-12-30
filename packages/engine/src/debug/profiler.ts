/** Rolling timings with percentiles. Cheap enough to leave enabled. */
export class Profiler {
  private readonly rings = new Map<string, { a: Float32Array; i: number; n: number }>();
  add(name: string, ms: number): void {
    let r = this.rings.get(name);
    if (!r) this.rings.set(name, (r = { a: new Float32Array(240), i: 0, n: 0 }));
    r.a[r.i] = ms; r.i = (r.i + 1) % r.a.length; r.n = Math.min(r.n + 1, r.a.length);
  }
  time<T>(name: string, fn: () => T): T { const t = performance.now(), v = fn(); this.add(name, performance.now() - t); return v; }
  stats(name: string): { avg: number; p95: number; max: number } {
    const r = this.rings.get(name);
    if (!r?.n) return { avg: 0, p95: 0, max: 0 };
    const s = Array.from(r.a.subarray(0, r.n)).sort((a, b) => a - b);
    return { avg: s.reduce((x, y) => x + y, 0) / s.length, p95: s[Math.floor(s.length * 0.95)], max: s[s.length - 1] };
  }
  report(): Record<string, { avg: number; p95: number; max: number }> { return Object.fromEntries([...this.rings.keys()].map((k) => [k, this.stats(k)])); }
}
