/** Some browsers never answer a storage request, above all inside embedded pages. Waiting must end. */
const within = <T>(p: Promise<T>, ms: number): Promise<T> => new Promise((ok, no) => { const t = setTimeout(() => no(new Error('Storage did not answer')), ms); p.then((v) => { clearTimeout(t); ok(v); }, (e: unknown) => { clearTimeout(t); no(e instanceof Error ? e : new Error(String(e))); }); });

/** Minimal versioned key-value store on IndexedDB. Falls back to memory where storage is blocked or silent. */
export class KeyValueStore {
  private db: Promise<IDBDatabase> | null = null;
  private readonly mem = new Map<string, unknown>();
  constructor(private readonly name: string, private readonly version = 1) {}
  private open(): Promise<IDBDatabase> {
    return (this.db ??= within(new Promise<IDBDatabase>((ok, no) => {
      const r = indexedDB.open(this.name, this.version);
      r.onupgradeneeded = () => { if (!r.result.objectStoreNames.contains('kv')) r.result.createObjectStore('kv'); };
      r.onsuccess = () => ok(r.result); r.onerror = () => no(r.error); r.onblocked = () => no(new Error('Storage is in use'));
    }), 2000));
  }
  async get<T>(key: string): Promise<T | undefined> {
    try { const db = await this.open(); return await within(new Promise<T>((ok, no) => { const r = db.transaction('kv').objectStore('kv').get(key); r.onsuccess = () => ok(r.result as T); r.onerror = () => no(r.error); }), 2000); } catch { return this.mem.get(key) as T | undefined; }
  }
  async set(key: string, v: unknown): Promise<void> {
    this.mem.set(key, v);
    try { const db = await this.open(); await new Promise<void>((ok, no) => { const tx = db.transaction('kv', 'readwrite'); tx.objectStore('kv').put(v, key); tx.oncomplete = () => ok(); tx.onerror = () => no(tx.error); }); } catch { /* in-memory copy is kept */ }
  }
}
