/** Decides which chunks should exist around a set of focus points, with hysteresis and a per-update budget. */
export class ChunkStreamer {
  readonly loaded = new Map<string, { cx: number; cz: number }>();
  constructor(readonly size: number, public loadRadius: number, private readonly load: (cx: number, cz: number, key: string) => void, private readonly unload: (key: string, cx: number, cz: number) => void) {}

  /** Returns the number of chunks still waiting. Nearest chunks load first. */
  update(foci: readonly { x: number; z: number }[], budget = Infinity): number {
    const { size, loadRadius: R } = this, want: { cx: number; cz: number; d: number; key: string }[] = [], seen = new Set<string>();
    for (const f of foci) {
      const fx = f.x / size, fz = f.z / size, r = R / size, n = Math.ceil(r) + 1;
      for (let i = -n; i <= n; i++) for (let j = -n; j <= n; j++) {
        const cx = Math.floor(fx) + i, cz = Math.floor(fz) + j, d = Math.hypot(cx + 0.5 - fx, cz + 0.5 - fz), key = `${cx},${cz}`;
        if (d > r || seen.has(key) || this.loaded.has(key)) continue;
        seen.add(key); want.push({ cx, cz, d, key });
      }
    }
    for (const [key, c] of this.loaded) {
      let near = false;
      for (const f of foci) if (Math.hypot((c.cx + 0.5) * size - f.x, (c.cz + 0.5) * size - f.z) < R + size * 0.9) { near = true; break; }
      if (!near) { this.loaded.delete(key); this.unload(key, c.cx, c.cz); }
    }
    want.sort((a, b) => a.d - b.d);
    let n = 0;
    for (const w of want) { if (n >= budget) break; this.loaded.set(w.key, { cx: w.cx, cz: w.cz }); this.load(w.cx, w.cz, w.key); n++; }
    return want.length - n;
  }
}
