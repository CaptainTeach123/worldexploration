/** Minimal versioned key-value store on IndexedDB. Falls back to memory where storage is blocked. */
export class KeyValueStore {
  private db: Promise<IDBDatabase> | null = null;
  private readonly mem = new Map<string, unknown>();
  constructor(private readonly name: string, private readonly version = 1) {}
  private open(): Promise<IDBDatabase> {
    return (this.db ??= new Promise((ok, no) => {
      const r = indexedDB.open(this.name, this.version);
      r.onupgradeneeded = () => { if (!r.result.objectStoreNames.contains('kv')) r.result.createObjectStore('kv'); };
      r.onsuccess = () => ok(r.result); r.onerror = () => no(r.error);
    }));
  }
  async get<T>(key: string): Promise<T | undefined> {
    try { const db = await this.open(); return await new Promise((ok, no) => { const r = db.transaction('kv').objectStore('kv').get(key); r.onsuccess = () => ok(r.result as T); r.onerror = () => no(r.error); }); } catch { return this.mem.get(key) as T | undefined; }
  }
  async set(key: string, v: unknown): Promise<void> {
    this.mem.set(key, v);
    try { const db = await this.open(); await new Promise<void>((ok, no) => { const tx = db.transaction('kv', 'readwrite'); tx.objectStore('kv').put(v, key); tx.oncomplete = () => ok(); tx.onerror = () => no(tx.error); }); } catch { /* in-memory copy is kept */ }
  }
}
