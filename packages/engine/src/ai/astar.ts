/** Local grid A* around an agent. World-space in, world-space waypoints out. */
export function findPath(sx: number, sz: number, gx: number, gz: number, blocked: (x: number, z: number) => boolean, cell = 1.5, maxNodes = 2600): { x: number; z: number }[] | null {
  const R = 40, W = R * 2 + 1, ox = sx - R * cell, oz = sz - R * cell;
  const clampI = (v: number): number => Math.max(0, Math.min(W - 1, Math.round(v)));
  const g0x = clampI((gx - ox) / cell), g0z = clampI((gz - oz) / cell);
  const g = new Float32Array(W * W).fill(Infinity), from = new Int32Array(W * W).fill(-1), closed = new Uint8Array(W * W);
  const start = R * W + R, goal = g0z * W + g0x, heap: number[] = [], f = new Float32Array(W * W);
  const h = (i: number): number => { const dx = Math.abs((i % W) - g0x), dz = Math.abs(((i / W) | 0) - g0z); return Math.max(dx, dz) + 0.414 * Math.min(dx, dz); };
  const push = (i: number): void => { heap.push(i); let c = heap.length - 1; while (c > 0) { const p = (c - 1) >> 1; if (f[heap[p]] <= f[heap[c]]) break; [heap[p], heap[c]] = [heap[c], heap[p]]; c = p; } };
  const pop = (): number => {
    const top = heap[0], last = heap.pop()!;
    if (heap.length) { heap[0] = last; let p = 0; for (;;) { let c = p * 2 + 1; if (c >= heap.length) break; if (c + 1 < heap.length && f[heap[c + 1]] < f[heap[c]]) c++; if (f[heap[p]] <= f[heap[c]]) break; [heap[p], heap[c]] = [heap[c], heap[p]]; p = c; } }
    return top;
  };
  g[start] = 0; f[start] = h(start); push(start);
  let best = start, bh = h(start), n = 0;
  while (heap.length && n++ < maxNodes) {
    const i = pop();
    if (closed[i]) continue;
    closed[i] = 1;
    if (h(i) < bh) { bh = h(i); best = i; }
    if (i === goal) { best = i; break; }
    const x = i % W, z = (i / W) | 0;
    for (let dx = -1; dx <= 1; dx++) for (let dz = -1; dz <= 1; dz++) {
      if (!dx && !dz) continue;
      const nx = x + dx, nz = z + dz;
      if (nx < 0 || nz < 0 || nx >= W || nz >= W) continue;
      const j = nz * W + nx;
      if (closed[j] || blocked(ox + nx * cell, oz + nz * cell)) continue;
      // Do not cut corners through obstacles.
      if (dx && dz && (blocked(ox + nx * cell, oz + z * cell) || blocked(ox + x * cell, oz + nz * cell))) continue;
      const c = g[i] + (dx && dz ? 1.414 : 1);
      if (c < g[j]) { g[j] = c; from[j] = i; f[j] = c + h(j); push(j); }
    }
  }
  if (best === start) return null;
  const path: { x: number; z: number }[] = [];
  for (let i = best; i !== start; i = from[i]) path.push({ x: ox + (i % W) * cell, z: oz + ((i / W) | 0) * cell });
  return path.reverse();
}
