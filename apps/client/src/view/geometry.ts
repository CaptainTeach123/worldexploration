import * as THREE from 'three/webgpu';
import type { GeoPart, GeoReply, GeoRequest, Mark } from './geometryWorker';

type Body = GeoRequest extends infer R ? (R extends unknown ? Omit<R, 'id'> : never) : never;
export type Parts = Part[] & { marks: Mark[] };
export interface Part { mat: string; geo: THREE.BufferGeometry }

const toGeometry = (p: GeoPart): Part => {
  const g = new THREE.BufferGeometry();
  for (const [k, a] of Object.entries(p.attrs)) g.setAttribute(k, new THREE.BufferAttribute(a.a, a.n));
  g.setIndex(new THREE.BufferAttribute(p.index, 1)); g.computeBoundingSphere(); g.computeBoundingBox();
  return { mat: p.mat, geo: g };
};

/** Round-robin pool of geometry workers. Falls back to the main thread where workers are unavailable. */
export class GeometryPool {
  private readonly workers: Worker[] = [];
  private readonly waiting = new Map<number, (r: GeoReply) => void>();
  private next = 1;
  private inline: Promise<typeof import('./geometryWorker')> | null = null;
  get pending(): number { return this.waiting.size; }
  constructor(size = Math.min(3, Math.max(1, (navigator.hardwareConcurrency || 2) - 1))) {
    try {
      for (let i = 0; i < size; i++) {
        const w = new Worker(new URL('./geometryWorker.ts', import.meta.url), { type: 'module' });
        w.onmessage = (e: MessageEvent<GeoReply>) => { this.waiting.get(e.data.id)?.(e.data); this.waiting.delete(e.data.id); };
        w.onerror = () => { this.fallback(); };
        this.workers.push(w);
      }
    } catch { this.fallback(); }
  }
  private readonly requests = new Map<number, GeoRequest>();
  private fallback(): void {
    if (this.inline) return;
    this.inline = import('./geometryWorker');
    this.workers.forEach((w) => w.terminate()); this.workers.length = 0;
    for (const q of this.requests.values()) this.runInline(q);
  }
  private runInline(q: GeoRequest): void { void this.inline!.then((m) => { const f = this.waiting.get(q.id); if (f) { this.waiting.delete(q.id); f(m.produce(q)); } }); }
  request(body: Body): Promise<Parts> {
    const q = { ...body, id: this.next++ } as GeoRequest;
    this.requests.set(q.id, q);
    return new Promise((ok) => {
      this.waiting.set(q.id, (r) => { this.requests.delete(q.id); ok(Object.assign(r.parts.map(toGeometry), { marks: r.marks })); });
      if (this.workers.length) this.workers[q.id % this.workers.length].postMessage(q); else this.runInline(q);
    });
  }
}
