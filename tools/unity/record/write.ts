import { writeFileSync } from 'node:fs';

const FIXTURES = 'unity/Tests/Rules/Fixtures';
/** Where recordings go. Only fuzz-rules.ts writes anywhere else. */
export const output = { folder: FIXTURES };

/** One line for each entry at the top two levels, so that a change can be read in a diff. Numbers keep every digit. */
export function write(name: string, data: Record<string, unknown>): void {
  const part = (v: unknown): string => (Array.isArray(v) && v.length && typeof v[0] === 'object' ? `[\n${v.map((x) => JSON.stringify(x)).join(',\n')}\n]` : JSON.stringify(v));
  const text = `{\n${Object.entries(data).filter(([, v]) => v !== undefined).map(([k, v]) => `${JSON.stringify(k)}: ${part(v)}`).join(',\n')}\n}\n`;
  writeFileSync(`${output.folder}/${name}.json`, text);
  console.log(`${name}.json ${(text.length / 1024).toFixed(0)} kB`);
}

/** Folds numbers and words into 32 bits (FNV-1a over 32-bit words). StateHash.cs does the same. */
export class Hash {
  private h = 0x811c9dc5 | 0;
  private static readonly bits = new DataView(new ArrayBuffer(8));
  whole(v: number): this { this.h = Math.imul(this.h ^ (v | 0), 16777619); return this; }
  /** Every bit of a number. Adding zero makes -0 and 0 the same. */
  exact(...vs: number[]): this { for (const v of vs) { Hash.bits.setFloat64(0, v + 0); this.whole(Hash.bits.getInt32(0)).whole(Hash.bits.getInt32(4)); } return this; }
  text(s: string): this { for (let i = 0; i < s.length; i++) this.whole(s.charCodeAt(i)); return this.whole(-1); }
  get value(): number { return this.h >>> 0; }
}
