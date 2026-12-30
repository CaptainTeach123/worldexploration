export class Emitter<M extends object> {
  private readonly map = new Map<keyof M, Set<(v: never) => void>>();
  on<K extends keyof M>(k: K, fn: (v: M[K]) => void): () => void {
    let s = this.map.get(k);
    if (!s) this.map.set(k, (s = new Set()));
    s.add(fn as (v: never) => void);
    return () => { s.delete(fn as (v: never) => void); };
  }
  emit<K extends keyof M>(k: K, v: M[K]): void { this.map.get(k)?.forEach((f) => (f as (v: M[K]) => void)(v)); }
}
