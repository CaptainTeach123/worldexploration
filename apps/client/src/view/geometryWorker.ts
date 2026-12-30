import { MeshBuilder } from '@nocturne/engine/renderer/meshBuilder';
import { clamp, smoothstep } from '@tln/shared/math';
import { CHUNK, type Collider, type Placement } from '@tln/game/world/types';
import { WorldMap } from '@tln/game/world/worldMap';
import { OpenSky } from './openSky';
import { buildPortcullis, buildProp } from '../kit/props';
import { buildRock, buildTree, buildTuft } from '../kit/trees';

export type GeoRequest =
  | { id: number; t: 'static'; ox: number; oz: number; fine: 0 | 1 | 2; list: Placement[]; tiles: Record<string, number> }
  | { id: number; t: 'terrain'; cx: number; cz: number; n: number }
  | { id: number; t: 'proto'; kind: string; seed: number; detail: number; tiles: Record<string, number> };
export interface GeoPart { mat: string; attrs: Record<string, { a: Float32Array; n: number }>; index: Uint32Array }
export interface Mark { name: string; x: number; y: number; z: number }
export interface GeoReply { id: number; parts: GeoPart[]; marks: Mark[] }

let map: WorldMap | null = null;
const world = (): WorldMap => (map ??= new WorldMap());

function pack(b: MeshBuilder): GeoPart[] {
  const out: GeoPart[] = [];
  for (const [mat, g] of b.build()) {
    const attrs: GeoPart['attrs'] = {};
    for (const [k, a] of Object.entries(g.attributes)) attrs[k] = { a: a.array as Float32Array, n: a.itemSize };
    out.push({ mat, attrs, index: new Uint32Array(g.index!.array) });
  }
  return out;
}

/** Share of the sky each ground point can see, from nearby walls, trunks and crowns. This is what seats objects on the land. */
function openness(x: number, z: number, near: readonly Collider[], trees: readonly Placement[]): number {
  let a = 1;
  for (const c of near) {
    if (c.t === 'cyl') { const d = Math.hypot(x - c.x, z - c.z) - c.r; if (d < 3) a *= 1 - 0.42 * Math.exp(-Math.max(0, d) / 0.6); continue; }
    if (c.hy < 0.42) continue;
    const s = Math.sin(c.yaw), k = Math.cos(c.yaw), dx = x - c.x, dz = z - c.z, u = Math.max(0, Math.abs(dx * k - dz * s) - c.hx), v = Math.max(0, Math.abs(dx * s + dz * k) - c.hz), d = Math.hypot(u, v);
    if (d < 4) a *= 1 - 0.34 * Math.exp(-d / 0.55);
  }
  for (const t of trees) { const R = t.kind === 'oldoak' ? 8 : t.kind === 'oak' ? 5.4 : t.kind === 'pine' ? 3.6 : t.kind === 'dead' ? 1.6 : 1.8, d = Math.hypot(x - t.x, z - t.z) / (R * t.scale); if (d < 1.25) a *= 1 - (t.kind === 'dead' ? 0.12 : 0.36) * (1 - smoothstep(0.35, 1.25, d)); }
  return Math.max(0.16, a);
}

/** Ground weights: r = worn track, g = leaf litter, b = paving. */
function splat(m: WorldMap, x: number, z: number): [number, number, number, number] {
  const t = m.terrain, dc = Math.hypot(x, z), da = Math.hypot(x - t.abbey.x, z - t.abbey.z), rd = t.road.nearest(x, z);
  const city = smoothstep(122, 114, dc) * (x > 22 && x < 56 && z > 31 && z < 78 ? 0.1 : 1), litter = clamp(m.forest(x, z) * 1.25);
  let track = 0, pave = Math.max(city, smoothstep(40, 26, da) * 0.75);
  if (rd) {
    track = smoothstep(3.6, 2.3, rd.d);
    // The old paving is whole near settlements and survives in stretches elsewhere.
    const L = t.road.length, kept = Math.max(smoothstep(420, 180, rd.s), smoothstep(L - 500, L - 200, rd.s), 0.5 + 0.35 * Math.sin(rd.s / 47) * Math.sin(rd.s / 19 + 2));
    pave = Math.max(pave, smoothstep(3.5, 2.6, rd.d) * kept);
  }
  if (m.pois.some((p) => p.id !== 'bridge' && p.id !== 'gravehaven' && Math.hypot(p.x - x, p.z - z) < p.radius * 0.55)) track = Math.max(track, 0.55);
  return [track, litter, pave, 1];
}

function solids(m: WorldMap, cx: number, cz: number): OpenSky { const near: Collider[] = []; for (let i = -1; i <= 1; i++) for (let j = -1; j <= 1; j++) near.push(...m.colliders(cx + i, cz + j)); return new OpenSky(cx * CHUNK, cz * CHUNK, near); }

function terrain(cx: number, cz: number, n: number): GeoPart[] {
  const m = world(), s = CHUNK / n, x0 = cx * CHUNK, z0 = cz * CHUNK, W = n + 3, hs = new Float32Array(W * W);
  for (let j = 0; j < W; j++) for (let i = 0; i < W; i++) hs[j * W + i] = m.height(x0 + (i - 1) * s, z0 + (j - 1) * s);
  const near: Collider[] = [], trees: Placement[] = []; for (let i = -1; i <= 1; i++) for (let j = -1; j <= 1; j++) { near.push(...m.colliders(cx + i, cz + j)); trees.push(...m.scatter(cx + i, cz + j), ...m.fixedIn(cx + i, cz + j).filter((p) => p.kind === 'oldoak' || p.kind === 'oak')); }
  const sky = new OpenSky(x0, z0, near);
  const pos: number[] = [], nor: number[] = [], spl: number[] = [], uvs: number[] = [], idx: number[] = [], H = (i: number, j: number): number => hs[(j + 1) * W + i + 1];
  const put = (i: number, j: number, drop: number): void => {
    const x = i * s, z = j * s, nx = H(i - 1, j) - H(i + 1, j), nz = H(i, j - 1) - H(i, j + 1), l = Math.hypot(nx, 2 * s, nz);
    pos.push(x, H(i, j) - drop, z); nor.push(nx / l, (2 * s) / l, nz / l); const w = splat(m, x0 + x, z0 + z); w[3] = Math.max(0.1, openness(x0 + x, z0 + z, near, trees) * sky.see(x0 + x, H(i, j), z0 + z, 0, 1, 0)); spl.push(...w); uvs.push(x, z);
  };
  for (let j = 0; j <= n; j++) for (let i = 0; i <= n; i++) put(i, j, 0);
  for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) { const a = j * (n + 1) + i, b = a + 1, c = a + n + 1, d = c + 1; idx.push(a, c, b, b, c, d); }
  // Skirts hide cracks between levels of detail.
  const skirt = (f: (k: number) => [number, number], flip: boolean): void => { const base = pos.length / 3; for (let k = 0; k <= n; k++) { const [i, j] = f(k); put(i, j, 0); put(i, j, s * 0.9 + 0.5); } for (let k = 0; k < n; k++) { const a = base + k * 2; if (flip) idx.push(a, a + 2, a + 1, a + 1, a + 2, a + 3); else idx.push(a, a + 1, a + 2, a + 1, a + 3, a + 2); } };
  skirt((k) => [k, 0], true); skirt((k) => [k, n], false); skirt((k) => [0, k], false); skirt((k) => [n, k], true);
  return [{ mat: 'terrain', attrs: { position: { a: new Float32Array(pos), n: 3 }, normal: { a: new Float32Array(nor), n: 3 }, splat: { a: new Float32Array(spl), n: 4 }, uv: { a: new Float32Array(uvs), n: 2 } }, index: new Uint32Array(idx) }];
}

export function produce(q: GeoRequest): GeoReply {
  if (q.t === 'terrain') return { id: q.id, parts: terrain(q.cx, q.cz, q.n), marks: [] };
  const b = new MeshBuilder(q.tiles);
  if (q.t === 'static') b.level = q.fine;
  if (q.t === 'static') for (const p of q.list) { b.reset().move(p.x - q.ox, p.y, p.z - q.oz).rotY(p.yaw).scale(p.scale); buildProp(b, p); }
  else if (q.kind === 'portcullis') buildPortcullis(b);
  else if (q.kind.startsWith('tuft_')) buildTuft(b, q.kind.slice(5), q.seed, q.detail);
  else if (['oak', 'oldoak', 'dead', 'pine', 'sapling'].includes(q.kind)) buildTree(b, q.kind, q.seed, q.detail);
  else if (q.kind === 'rock') buildRock(b, q.seed, q.detail);
  else buildProp(b, { kind: q.kind, x: 0, y: 0, z: 0, yaw: 0, scale: 1, seed: q.seed });
  const parts = pack(b);
  if (q.t === 'static') {
    const cx = Math.round(q.ox / CHUNK - 0.5), cz = Math.round(q.oz / CHUNK - 0.5), sky = solids(world(), cx, cz);
    for (const p of parts) { const v = p.attrs.position.a, n = p.attrs.normal.a, a = new Float32Array(v.length / 3); for (let i = 0; i < a.length; i++) a[i] = sky.see(v[i * 3] + q.ox, v[i * 3 + 1], v[i * 3 + 2] + q.oz, n[i * 3], n[i * 3 + 1], n[i * 3 + 2]); p.attrs.sky = { a, n: 1 }; }
  }
  return { id: q.id, parts, marks: b.marks };
}

const scope = globalThis as unknown as { document?: unknown; onmessage: unknown; postMessage(m: unknown, t: Transferable[]): void };
if (!scope.document) scope.onmessage = (e: MessageEvent<GeoRequest>) => {
  const r = produce(e.data);
  scope.postMessage(r, r.parts.flatMap((p) => [p.index.buffer, ...Object.values(p.attrs).map((a) => a.a.buffer)]) as ArrayBuffer[]);
};
