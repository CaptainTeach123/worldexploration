import { mkdirSync } from 'node:fs';
import { dirname } from 'node:path';
import { DatabaseSync } from 'node:sqlite';
import type { CharacterSave, Persistence, WorldSave } from '@tln/game/sim/gameServer';

/** SQLite persistence using Node's built-in driver. Documents are versioned JSON. */
export class SqlitePersistence implements Persistence {
  private readonly db: DatabaseSync;
  constructor(file: string) {
    if (file !== ':memory:') mkdirSync(dirname(file), { recursive: true });
    this.db = new DatabaseSync(file);
    this.db.exec(`PRAGMA journal_mode = WAL; PRAGMA synchronous = NORMAL;
      CREATE TABLE IF NOT EXISTS characters (token TEXT PRIMARY KEY, version INTEGER NOT NULL, data TEXT NOT NULL, updated INTEGER NOT NULL);
      CREATE TABLE IF NOT EXISTS world (id INTEGER PRIMARY KEY CHECK (id = 1), version INTEGER NOT NULL, data TEXT NOT NULL);`);
  }
  async loadCharacter(token: string): Promise<CharacterSave | null> { const r = this.db.prepare('SELECT data FROM characters WHERE token = ? AND version = 1').get(token) as { data: string } | undefined; return r ? (JSON.parse(r.data) as CharacterSave) : null; }
  saveCharacter(token: string, c: CharacterSave): void { this.db.prepare('INSERT INTO characters VALUES (?, 1, ?, ?) ON CONFLICT(token) DO UPDATE SET data = excluded.data, updated = excluded.updated').run(token, JSON.stringify(c), Date.now()); }
  async loadWorld(): Promise<WorldSave | null> { const r = this.db.prepare('SELECT data FROM world WHERE id = 1 AND version = 1').get() as { data: string } | undefined; return r ? (JSON.parse(r.data) as WorldSave) : null; }
  saveWorld(w: WorldSave): void { this.db.prepare('INSERT INTO world VALUES (1, 1, ?) ON CONFLICT(id) DO UPDATE SET data = excluded.data').run(JSON.stringify(w)); }
  close(): void { this.db.close(); }
}
