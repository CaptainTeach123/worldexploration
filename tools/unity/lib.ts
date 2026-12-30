/**
 * Shared parts of the Unity exporters: paths, the change of handedness, reproducible JSON, and the mesh file format.
 * unity/Assets/LongNight/World/FORMAT.md describes everything that is written here.
 */
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';
import { deflateRawSync } from 'node:zlib';
import { transformSync } from 'esbuild';

export const ROOT = fileURLToPath(new URL('../../', import.meta.url));
export const UNITY = join(ROOT, 'unity/Assets/LongNight/');
export const ART = join(UNITY, 'Art/'), WORLD = join(UNITY, 'World/');
/** Raw character exports and temporary files live outside the repository. */
export const SOURCE = process.env.TLN_SOURCE ?? '', TMP = process.env.TLN_TMP ?? join(ROOT, 'node_modules/.unity-export/');

/** Writes a file, and its folder when missing. */
export function put(file: string, data: string | Uint8Array): number { mkdirSync(dirname(file), { recursive: true }); writeFileSync(file, data); return data.length; }
export const r = (v: number, d = 4): number => { const k = 10 ** d, q = Math.round(v * k) / k; return q === 0 ? 0 : q; };
/** JSON with one line for each element of the outer arrays, which keeps files small and differences readable. */
export function json(v: unknown, depth = 2, pad = ''): string {
  if (depth <= 0 || v === null || typeof v !== 'object') return JSON.stringify(v);
  const next = `${pad} `;
  if (Array.isArray(v)) return v.length ? `[\n${v.map((q) => next + json(q, depth - 1, next)).join(',\n')}\n${pad}]` : '[]';
  const e = Object.entries(v).filter(([, q]) => q !== undefined);
  return e.length ? `{\n${e.map(([k, q]) => `${next}${JSON.stringify(k)}: ${json(q, depth - 1, next)}`).join(',\n')}\n${pad}}` : '{}';
}

/* The browser game is right-handed and Unity is left-handed: x changes sign, and so does yaw. */
const DEG = 180 / Math.PI;
export const pos = (x: number, y: number, z: number): [number, number, number] => [r(-x), r(y), r(z)];
/** Unity degrees about +Y, in 0..360. */
export const yaw = (a: number): number => { const d = r((((-a * DEG) % 360) + 360) % 360, 3); return d === 360 ? 0 : d; };

/**
 * Tables and painters that the browser game keeps private are read from its source, so that the exporters
 * follow every change to them and the game itself needs no edit. `from` and `to` mark the stretch of code.
 */
export function borrow(file: string, from: string, to: string | null, names: string[], given: Record<string, unknown> = {}, edit: (s: string) => string = (s) => s): Record<string, unknown> {
  const src = readFileSync(join(ROOT, file), 'utf8'), a = src.indexOf(from), b = to === null ? src.length : src.indexOf(to, a + from.length);
  if (a < 0 || b < 0) throw new Error(`${file}: cannot find ${a < 0 ? from : to}`);
  const js = transformSync(edit(src.slice(a, b)).replace(/^export /gm, ''), { loader: 'ts', target: 'es2022' }).code;
  // eslint-disable-next-line @typescript-eslint/no-implied-eval
  return new Function(...Object.keys(given), `${js}\nreturn { ${names.join(', ')} };`)(...Object.values(given)) as Record<string, unknown>;
}

// --- Meshes ----------------------------------------------------------------------------------------------------------

export interface Part { mat: string; attrs: Record<string, { a: ArrayLike<number>; n: number }>; index: ArrayLike<number> }
export interface LodInfo { vertices: number; triangles: number }
/** Largest vertex colour that the files can hold. Tints go above 1 where paint is brighter than its texture. */
export const COLOR_MAX = 4;

/** Every value minus the one before it, low bytes first and high bytes after, which compresses far better than plain numbers. */
class Planes {
  private readonly out: Uint8Array[] = [];
  u8(a: ArrayLike<number>): void { const o = new Uint8Array(a.length); let p = 0; for (let i = 0; i < a.length; i++) { o[i] = a[i] - p; p = a[i]; } this.out.push(o); }
  u16(a: ArrayLike<number>): void { const n = a.length, o = new Uint8Array(n * 2); let p = 0; for (let i = 0; i < n; i++) { const d = (a[i] - p) & 0xffff; o[i] = d & 255; o[n + i] = d >> 8; p = a[i]; } this.out.push(o); }
  u32(a: ArrayLike<number>): void { const n = a.length, o = new Uint8Array(n * 4); let p = 0; for (let i = 0; i < n; i++) { const d = (a[i] - p) >>> 0; for (let b = 0; b < 4; b++) o[n * b + i] = (d >>> (8 * b)) & 255; p = a[i]; } this.out.push(o); }
  done(): Buffer { return Buffer.concat(this.out); }
}
/** Whether the front of a triangle faces the same way as the normals of its corners. */
function lit(p: Part, i: number): boolean {
  const v = p.attrs.position.a, n = p.attrs.normal.a, [a, b, c] = [0, 1, 2].map((k) => p.index[i + k] * 3), e = [0, 1, 2].map((k) => v[b + k] - v[a + k]), f = [0, 1, 2].map((k) => v[c + k] - v[a + k]), m = [0, 1, 2].map((k) => n[a + k] + n[b + k] + n[c + k]);
  return (e[1] * f[2] - e[2] * f[1]) * m[0] + (e[2] * f[0] - e[0] * f[2]) * m[1] + (e[0] * f[1] - e[1] * f[0]) * m[2] >= 0;
}
const clamp = (v: number, a: number, b: number): number => (v < a ? a : v > b ? b : v);

/** Octahedral direction in two 16-bit numbers. */
export function octa(x: number, y: number, z: number): [number, number] {
  const l = Math.abs(x) + Math.abs(y) + Math.abs(z) || 1; let u = x / l, v = y / l;
  if (z < 0) { const a = (1 - Math.abs(v)) * (u >= 0 ? 1 : -1), b = (1 - Math.abs(u)) * (v >= 0 ? 1 : -1); u = a; v = b; }
  // Multiples of 16 lose nothing that the eye can see, and compress better.
  const q = (t: number): number => clamp(Math.round(((t * 0.5 + 0.5) * 65535) / 16) * 16, 0, 65535);
  return [q(u), q(v)];
}

/**
 * Writes one prototype with all its levels of detail, already in Unity space. `tiles` turns texture repeats back
 * into metres for materials that tile. Returns facts for the catalogue.
 */
export function writeMesh(file: string, name: string, lods: Part[][], marks: { name: string; x: number; y: number; z: number }[], tiles: Record<string, number>): { bytes: number; lods: LodInfo[]; size: number[]; centre: number[]; materials: string[] } {
  const lo = [Infinity, Infinity, Infinity], hi = [-Infinity, -Infinity, -Infinity];
  for (const parts of lods) for (const p of parts) { const a = p.attrs.position.a; for (let i = 0; i < a.length; i += 3) { const q = [-a[i], a[i + 1], a[i + 2]]; for (let k = 0; k < 3; k++) { if (!Number.isFinite(q[k])) throw new Error(`${name}: bad position`); lo[k] = Math.min(lo[k], q[k]); hi[k] = Math.max(hi[k], q[k]); } } }
  // One grid for the whole object, so that parts that touch still touch.
  const min = lo.map((v) => r(v - 0.0005, 5)), size = hi.map((v, k) => r(Math.max(0.001, v - min[k]), 5)), data = new Planes(), info: LodInfo[] = [], mats = new Set<string>();
  const head = {
    name, boundsMin: min, boundsSize: size, colorMax: COLOR_MAX, marks: marks.map((m) => ({ name: m.name, position: pos(m.x, m.y, m.z) })),
    lods: lods.map((parts) => {
      const P: number[][] = [[], [], []], N: number[][] = [[], []], T: number[][] = [[], []], C: number[][] = [[], [], [], []], I: number[] = []; let base = 0;
      const rows = parts.filter((p) => p.index.length).map((p) => {
        const a = p.attrs, v = a.position.a, n = a.normal.a, uv = a.uv.a, c = a.color?.a, s = a.sway?.a, count = v.length / 3, tile = tiles[p.mat] ?? 1; mats.add(p.mat);
        const uLo = [Infinity, Infinity], uHi = [-Infinity, -Infinity]; for (let i = 0; i < count; i++) for (let k = 0; k < 2; k++) { const q = uv[i * 2 + k] * tile; uLo[k] = Math.min(uLo[k], q); uHi[k] = Math.max(uHi[k], q); }
        const uMin = uLo.map((q) => r(q - 0.00005, 5)), uSize = uHi.map((q, k) => r(Math.max(0.0001, q - uMin[k]), 5)), seen = new Map<string, number>(), map = new Uint32Array(count), start = base, first = I.length;
        for (let i = 0; i < count; i++) {
          const x = [-v[i * 3], v[i * 3 + 1], v[i * 3 + 2]].map((q, k) => clamp(Math.round(((q - min[k]) / size[k]) * 65535), 0, 65535)), o = octa(-n[i * 3], n[i * 3 + 1], n[i * 3 + 2]), t = [0, 1].map((k) => clamp(Math.round(((uv[i * 2 + k] * tile - uMin[k]) / uSize[k]) * 65535), 0, 65535));
          const rgb = [0, 1, 2].map((k) => { let q = c ? c[i * 3 + k] : 1; if (p.mat === 'beam' && k === 0) q = 1 - q; if (!(q <= COLOR_MAX + 1e-6)) throw new Error(`${name}: colour ${q} of ${p.mat} is above the limit`); return Math.round(Math.sqrt(Math.max(0, q) / COLOR_MAX) * 255); }), al = Math.round(clamp(s ? s[i] : 0, 0, 1) * 255);
          const key = `${x},${o},${t},${rgb},${al}`; let id = seen.get(key);
          if (id === undefined) { id = base++; seen.set(key, id); x.forEach((q, k) => P[k].push(q)); o.forEach((q, k) => N[k].push(q)); t.forEach((q, k) => T[k].push(q)); rgb.forEach((q, k) => C[k].push(q)); C[3].push(al); }
          map[i] = id;
        }
        // The mirror turns every triangle over, so two corners change places.
        for (let i = 0; i < p.index.length; i += 3) {
          const q = map[p.index[i]], w = map[p.index[i + 2]], e = map[p.index[i + 1]]; if (q === w || w === e || q === e) continue;
          // A leaf is seen from both sides, but its front should be the side that its normals say is lit.
          if (p.mat.startsWith('leaf_') && !lit(p, i)) I.push(q, e, w); else I.push(q, w, e);
        }
        return { material: p.mat, vertexStart: start, vertexCount: base - start, indexStart: first, indexCount: I.length - first, uvMin: uMin, uvSize: uSize };
      });
      for (const q of [...P, ...N, ...T]) data.u16(q); for (const q of C) data.u8(q); data.u32(I); info.push({ vertices: base, triangles: I.length / 3 });
      return { vertices: base, indices: I.length, parts: rows };
    }),
  };
  const h = Buffer.from(JSON.stringify(head)), len = Buffer.alloc(4); len.writeUInt32LE(h.length);
  const raw = Buffer.concat([len, h, data.done()]), z = deflateRawSync(raw, { level: 9 }), top = Buffer.alloc(8); top.write('LNM1', 'latin1'); top.writeUInt32LE(raw.length, 4);
  return { bytes: put(file, Buffer.concat([top, z])), lods: info, size, centre: min.map((v, k) => r(v + size[k] / 2)), materials: [...mats] };
}
