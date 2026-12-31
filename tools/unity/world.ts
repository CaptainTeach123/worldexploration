/**
 * Exports the world for Unity: terrain heights and ground weights, every placement, trees, undergrowth, colliders,
 * lights, places, people and the river.
 *   npx tsx tools/unity/world.ts
 * Run it after tools/unity/meshes.ts, which writes the catalogue that instances refer to.
 */
import { spawn } from 'node:child_process';
import { existsSync, readFileSync, rmSync } from 'node:fs';
import { availableParallelism } from 'node:os';
import { fileURLToPath } from 'node:url';
import { deflateRawSync } from 'node:zlib';
import sharp from 'sharp';
import * as THREE from 'three/webgpu';
import { makeRng, noise2, smoothstep } from '@tln/shared/math';
import { npcDefs } from '@tln/game/settlements/npcs';
import { Obstacles } from '@tln/game/sim/obstacles';
import { TREE_RADIUS } from '@tln/game/world/colliders';
import { buildForage, openGround } from '@tln/game/world/forage';
import { GATE, SPAWN, WALL_R } from '@tln/game/world/gravehaven';
import { churchDims } from '@tln/game/world/church';
import { CHUNK, toWorld, type Collider, type LightSpot, type Placement } from '@tln/game/world/types';
import { placementId } from '@tln/game/world/worldMap';
import type { Library } from '../../apps/client/src/view/library';
import type { GeometryPool } from '../../apps/client/src/view/geometry';
import { TUFTS } from '../../apps/client/src/kit/trees';
import { Flora } from '../../apps/client/src/view/flora';
import { produce } from '../../apps/client/src/view/geometryWorker';
import type { Quality } from '@nocturne/engine/renderer/quality';
import { ART, borrow, json, pos, put, r, WORLD, yaw } from './lib';
import { STREWN } from './dressing/build';
import { under, yard } from './dressing/plan';
import { fitted, solidsFor } from './dressing/solids';
import { scene, TREES } from './prototypes';
import { relit } from './streets/plan';

const TILE = 512, NX = 5, NZ = 13, X0 = -1280, Z0 = -5632;
/** Heights are stored in 16 bits over this range, about 6 mm for each step. Checked against the land below. */
const BASE = -20, SPAN = 400;
const { map, dressing, items, name } = scene(), T = map.terrain;
const h16 = (y: number): number => { const q = Math.round(((y - BASE) / SPAN) * 65535); if (q < 0 || q > 65535) throw new Error(`Height ${y} is outside the range of the terrain`); return q; };
const tileName = (tx: number, tz: number): string => `${tx}_${String(tz).padStart(2, '0')}`;

/** Burial grounds and gardens inside the walls lie open to the sky and have no paving. */
function gardens(px: Buffer, ox: number, oz: number): Buffer {
  for (let j = 0; j < TILE; j++) for (let i = 0; i < TILE; i++) {
    const x = -(ox + i + 0.5), z = oz + j + 0.5; if (!yard(x, z)) continue;
    const o = ((TILE - 1 - j) * TILE + i) * 4, deep = [0.4, 0.9, 1.6].filter((m) => yard(x, z, m)).length / 3; px[o] = Math.max(px[o], Math.round(60 * (1 - deep))); px[o + 1] = Math.max(px[o + 1], Math.round(95 * deep)); px[o + 2] = Math.round(px[o + 2] * (1 - 0.92 * deep)); px[o + 3] = Math.max(px[o + 3], 200);
  }
  return px;
}

/** One tile, in Unity space: columns run along Unity +X and rows along +Z. */
async function ground(tx: number, tz: number): Promise<{ lo: number; hi: number }> {
  const ox = X0 + tx * TILE, oz = Z0 + tz * TILE, n = TILE + 1, h = Buffer.alloc(n * n * 2); let lo = Infinity, hi = -Infinity;
  for (let j = 0; j < n; j++) for (let i = 0; i < n; i++) { const y = map.height(-(ox + i), oz + j); lo = Math.min(lo, y); hi = Math.max(hi, y); h.writeUInt16LE(h16(y), (j * n + i) * 2); }
  put(`${WORLD}Terrain/height_${tileName(tx, tz)}.bytes`, h);
  // Ground weights come from the mesher of the browser game, at every metre, averaged into the middle of each texel.
  const px = Buffer.alloc(TILE * TILE * 4), K = TILE / CHUNK;
  for (let cj = 0; cj < K; cj++) for (let ci = 0; ci < K; ci++) {
    const cx = -(ox / CHUNK + ci) - 1, cz = oz / CHUNK + cj, s = produce({ id: 0, t: 'terrain', cx, cz, n: CHUNK }).parts[0].attrs.splat.a, W = CHUNK + 1;
    for (let j = 0; j < CHUNK; j++) for (let i = 0; i < CHUNK; i++) {
      // The first line of a picture is its top, and the top of a texture is its largest z.
      const col = ci * CHUNK + (CHUNK - 1 - i), row = TILE - 1 - (cj * CHUNK + j), o = (row * TILE + col) * 4, a = j * W + i;
      for (let c = 0; c < 4; c++) px[o + c] = Math.round((Math.round(Math.min(1, Math.max(0, (s[a * 4 + c] + s[(a + 1) * 4 + c] + s[(a + W) * 4 + c] + s[(a + W + 1) * 4 + c]) / 4)) * 63) / 63) * 255);
    }
  }
  put(`${WORLD}Terrain/ground_${tileName(tx, tz)}.png`, await sharp(gardens(px, ox, oz), { raw: { width: TILE, height: TILE, channels: 4 } }).png({ compressionLevel: 9 }).toBuffer());
  return { lo, hi };
}

const only = process.argv.slice(2).map(Number);
if (only.length) { for (const k of only) { const q = await ground(k % NX, Math.floor(k / NX)); console.log(`tile ${k} heights ${q.lo.toFixed(1)} to ${q.hi.toFixed(1)}`); } process.exit(0); }

// `npx tsx tools/unity/world.ts` keeps terrain that is there. Delete the folder to make it again, which takes ten minutes.
if (!existsSync(WORLD + 'Terrain')) {
  const jobs = availableParallelism(), all = [...Array(NX * NZ).keys()];
  await Promise.all(Array.from({ length: jobs }, (_, k) => new Promise<void>((ok, fail) => { spawn(process.execPath, [...process.execArgv, fileURLToPath(import.meta.url), ...all.filter((q) => q % jobs === k).map(String)], { stdio: ['ignore', 'ignore', 'inherit'] }).on('exit', (c) => (c ? fail(new Error('terrain failed')) : ok())); })));
}

// --- How far the road is, from -8 to 8 m, for the ruts that the shader draws ------------------------------------------------
const crossed: string[] = [];
{
  const line = Array.from({ length: Math.ceil(T.road.length / 4) + 1 }, (_, i) => { const p = T.road.at(Math.min(i * 4, T.road.length)); return [-p.x, p.z] as const; });
  for (let tz = 0; tz < NZ; tz++) for (let tx = 0; tx < NX; tx++) {
    const ox = X0 + tx * TILE, oz = Z0 + tz * TILE, near = Float32Array.from({ length: TILE * TILE }, () => 8); let any = false;
    for (let k = 1; k < line.length; k++) {
      const [ax, az] = line[k - 1], [bx, bz] = line[k], dx = bx - ax, dz = bz - az, l2 = dx * dx + dz * dz; if (l2 < 1e-6) continue;
      const i0 = Math.max(0, Math.floor(Math.min(ax, bx) - ox - 9)), i1 = Math.min(TILE - 1, Math.ceil(Math.max(ax, bx) - ox + 9)), j0 = Math.max(0, Math.floor(Math.min(az, bz) - oz - 9)), j1 = Math.min(TILE - 1, Math.ceil(Math.max(az, bz) - oz + 9));
      for (let j = j0; j <= j1; j++) for (let i = i0; i <= i1; i++) { const x = ox + i + 0.5 - ax, z = oz + j + 0.5 - az, t = Math.min(1, Math.max(0, (x * dx + z * dz) / l2)), d = Math.hypot(x - dx * t, z - dz * t) * (dx * z - dz * x < 0 ? -1 : 1), o = j * TILE + i; if (Math.abs(d) < Math.abs(near[o])) { near[o] = d; any = true; } }
    }
    const file = `${WORLD}Terrain/way_${tileName(tx, tz)}.png`; if (!any) { rmSync(file, { force: true }); continue; }
    // The first line of a picture is its top, and the top of a texture is its largest z.
    const px = Buffer.alloc(TILE * TILE); for (let j = 0; j < TILE; j++) for (let i = 0; i < TILE; i++) px[(TILE - 1 - j) * TILE + i] = Math.round((near[j * TILE + i] / 16 + 0.5) * 255);
    put(file, await sharp(px, { raw: { width: TILE, height: TILE, channels: 1 } }).toColourspace('b-w').png({ compressionLevel: 9 }).toBuffer()); crossed.push(tileName(tx, tz));
  }
}

// --- Structure -------------------------------------------------------------------------------------------------------

const { FLICKER } = borrow('apps/client/src/view/worldView.ts', 'const FLICKER', '/** Height in metres', ['FLICKER']) as { FLICKER: Record<LightSpot['kind'], number> };
const catalog = (JSON.parse(readFileSync(`${ART}Meshes/catalog.json`, 'utf8')) as { meshes: { name: string; kind: string; tints?: number[][] }[] }).meshes, known = new Set(catalog.map((c) => c.name));
const collider = (c: Collider): Record<string, unknown> => (c.t === 'box' ? { type: 'box', centre: pos(c.x, c.y, c.z), size: [r(c.hx * 2), r(c.hy * 2), r(c.hz * 2)], yaw: yaw(c.yaw) } : { type: 'cylinder', centre: pos(c.x, c.y, c.z), radius: r(c.r), height: r(c.hh * 2) });
const fixed = items, colliders: Record<string, unknown>[] = [];
/**
 * Heights that only the picture has. Loose things of the old game go down to the lowest ground under them. The gatehouse and the
 * churches have a floor exactly at the height of the land, which flickers, so they stand 2 cm higher.
 */
const LOOSE = new Set(['wagon', 'ruinwall', 'shrine', 'log', 'stone', 'well', 'tent', 'crates', 'barrel', 'sacks', 'cross', 'grave', 'tomb', 'bench', 'woodpile', 'm_clutter']), FLOORED = new Set(['gatehouse', 'church', 'cottage', 'archway', 'bridge']);
const seat = (p: Placement): number => (FLOORED.has(p.kind) || (p.kind === 'house' && Math.hypot(p.x, p.z) > 122) ? p.y + 0.02 : LOOSE.has(p.kind) && Math.hypot(p.x, p.z) > 122 ? Math.min(p.y, under(p, (x, z) => map.height(x, z))[0] - (p.kind === 'ruinwall' ? 0.08 : 0.01)) : p.y);
const placements = fixed.map((p, i) => {
  const mesh = name.get(p)!; if (!known.has(mesh) && !mesh.startsWith('m_')) throw new Error(`No mesh for ${mesh}`);
  for (const c of fitted(p, mesh)) colliders.push({ placement: i, ...collider(c) });
  const slope = dressing.lean.get(p);
  return { mesh, kind: p.kind, lean: slope ? [r(slope[0]), r(-slope[1])] : undefined, position: pos(p.x, seat(p), p.z), yaw: yaw(p.yaw), scale: r(p.scale), id: placementId(p), seed: p.seed, label: p.tag, shape: p.p && Object.keys(p.p).length ? Object.fromEntries(Object.entries(p.p).map(([k, v]) => [k, r(v)])) : undefined };
});
put(`${WORLD}placements.json`, `${json({ version: 1, placements }, 2)}\n`);
put(`${WORLD}colliders.json`, `${json({ version: 1, colliders, gate: collider(map.gateCollider()), trees: { ...Object.fromEntries(Object.entries(TREE_RADIUS).filter(([, v]) => v > 0).map(([k, v]) => [k, { radius: v, centreY: 3, height: 7, heightScales: false }])), rock: { radius: 1.05, centreY: 0.8, height: 1.6, heightScales: true } } }, 2)}\n`);
put(`${WORLD}lights.json`, `${json({ version: 1, lights: [...map.lights, ...dressing.lights].map((q) => relit(q, T.cityY)).map((l) => ({ kind: l.kind, position: pos(l.x, l.y, l.z), color: [r(l.r), r(l.g), r(l.b)], intensity: r(l.intensity), radius: r(l.radius), flicker: FLICKER[l.kind], always: l.kind !== 'lamp' && l.kind !== 'window' })), flames: map.settlements.filter((p) => p.kind === 'brazier').map((p) => ({ position: pos(p.x, p.y + 0.95, p.z), size: 0.85 })) }, 2)}\n`);

put(`${WORLD}marks.json`, `${json({ version: 1, marks: dressing.marks.map((m) => ({ picture: m.i, position: pos(m.x, m.y, m.z), yaw: yaw(m.yaw), size: [r(m.w, 2), r(m.l, 2)] })) }, 2)}\n`);
const ob = new Obstacles(map), on = (x: number, z: number): [number, number, number] => pos(x, ob.ground(x, z), z), spot = (x: number, z: number): [number, number, number] => { const q = openGround(ob, x, z); return on(q.x, q.z); };
const b = T.bridge, step = 8, river = { y: r(T.riverY), width: 30, points: Array.from({ length: Math.floor(2 * -X0 / 10) + 1 }, (_, i) => { const x = -X0 - i * 10; return [r(-x), r(T.riverLine(x))]; }) };
put(`${WORLD}world.json`, `${json({
  version: 1, units: 'metres, Unity axes, yaw in degrees about +Y',
  terrain: { tile: TILE, columns: NX, rows: NZ, origin: [X0, Z0], heightSamples: TILE + 1, heightBase: BASE, heightSpan: SPAN, groundTexels: TILE, heights: 'Terrain/height_{column}_{row:00}.bytes', ground: 'Terrain/ground_{column}_{row:00}.png', channels: ['track', 'litter', 'paving', 'sky'] },
  city: { centre: [0, r(T.cityY), 0], wallRadius: WALL_R }, abbey: { centre: pos(T.abbey.x, T.abbeyY, T.abbey.z), sanctuaryRadius: 48 },
  spawn: { position: on(SPAWN.x, SPAWN.z), yaw: yaw(SPAWN.yaw), spacing: 1.6 },
  gate: { mesh: 'portcullis', position: pos(GATE.x, T.cityY, GATE.z), yaw: 0, raised: 6.4, raiseSpeed: 1.2, dropSpeed: 2.6 },
  bridge: { position: pos(b.x, b.y, b.z), yaw: yaw(b.yaw), halfWidth: 3.6, halfLength: 24, roadDistance: r(b.s) },
  river, road: { tiles: crossed, length: r(T.road.length), points: Array.from({ length: Math.ceil(T.road.length / step) + 1 }, (_, i) => { const s = Math.min(i * step, T.road.length), p = T.road.at(s); return pos(p.x, T.roadY(s), p.z); }), spacing: step },
  places: map.pois.map((p) => ({ id: p.id, name: p.name, position: on(p.x, p.z), radius: r(p.radius), roadDistance: r(p.s) })),
  territories: map.territories.map((t) => ({ id: t.id, creature: t.creature, position: on(t.x, t.z), radius: r(t.radius) })),
  clues: map.clues.map((c) => ({ id: c.id, position: on(c.x, c.z) })),
  gather: [...map.gather.map((g) => ({ item: g.item, amount: g.n, position: spot(g.x, g.z) })), ...buildForage(map).map((g) => ({ item: g.item, amount: g.n, position: spot(g.x, g.z), only: 'farmer' }))],
  people: npcDefs(map).map((n) => ({ id: n.id, name: n.name, position: on(n.x, n.z), yaw: yaw(n.yaw), look: n.look, shop: n.shop, roam: n.roam, indoors: n.indoors, voice: n.voice, lines: n.lines })),
}, 3)}\n`);

// --- Instances -------------------------------------------------------------------------------------------------------

const { VARIANTS, TURN } = borrow('apps/client/src/view/flora.ts', 'const VARIANTS', 'const WHITE', ['VARIANTS', 'TURN']) as { VARIANTS: Record<string, number>; TURN: Record<string, number[][]> };
const inWorld = (x: number, z: number): boolean => -x >= X0 && -x < X0 + NX * TILE && z >= Z0 && z < Z0 + NZ * TILE;
const tileOf = (x: number, z: number): number => Math.floor((z - Z0) / TILE) * NX + Math.floor((-x - X0) / TILE);
const trees: Placement[] = map.settlements.filter((p) => TREES.includes(p.kind) && inWorld(p.x, p.z));
for (let cz = Z0 / CHUNK; cz < (Z0 + NZ * TILE) / CHUNK; cz++) for (let cx = X0 / CHUNK - 1; cx <= (X0 + NX * TILE) / CHUNK; cx++) trees.push(...map.scatter(cx, cz).filter((p) => inWorld(p.x, p.z)));
const byTile = <T,>(l: T[], at: (t: T) => number): T[][] => { const o: T[][] = Array.from({ length: NX * NZ }, () => []); for (const t of l) o[at(t)].push(t); return o; };
const meshes = [...new Set(Object.entries(VARIANTS).flatMap(([k, n]) => Array.from({ length: n }, (_, v) => `${k}_${v}`)))], tiles: { tile: string; first: number; count: number }[] = []; let first = 0;
const T32 = 28, tb = Buffer.alloc(trees.length * T32); let o = 0;
/** Radius at the foot, and how far a rock or trunk reaches below its own origin, both at scale 1. */
const FOOT: Record<string, [r: number, deep: number, tall: number]> = { oak: [1.5, 0.43, 0.8], oldoak: [3, 0.43, 0.8], pine: [1, 0.39, 0.8], dead: [1.2, 0.43, 0.8], sapling: [0.15, 0.1, 0.4], rock: [0.5, 0.45, 1.25] };
/** On steep ground the foot of a tree would hang in the air on one side, so it goes down, though never so far that it vanishes. */
const root = (t: Placement): number => {
  const f = FOOT[t.kind], R = f[0] * t.scale, tall = t.scale * (0.9 + ((t.seed >> 5) % 20) / 80); let low = Infinity;
  for (let i = 0; i < 12; i++) low = Math.min(low, map.height(t.x + Math.sin(i * 0.5236) * R, t.z + Math.cos(i * 0.5236) * R)); return Math.min(t.y, Math.max(low + f[1] * tall - 0.02, t.y - f[2] * tall));
};
byTile(trees, (t) => tileOf(t.x, t.z)).forEach((l, k) => {
  tiles.push({ tile: tileName(k % NX, Math.floor(k / NX)), first, count: l.length }); first += l.length;
  for (const t of l) {
    const tints = TURN[t.kind === 'oldoak' ? 'oak' : t.kind] ?? TURN.other, f = [-t.x, root(t), t.z, yaw(t.yaw), t.scale, t.scale * (0.9 + ((t.seed >> 5) % 20) / 80)];
    f.forEach((v, i) => tb.writeFloatLE(v, o + i * 4)); tb.writeUInt16LE(meshes.indexOf(`${t.kind}_${t.seed % VARIANTS[t.kind]}`), o + 24); tb.writeUInt16LE((t.seed >> 9) % tints.length, o + 26); o += T32;
  }
});
put(`${WORLD}trees.bytes`, tb);

/** Height of the ground as it is drawn: a square of one metre is two triangles, split from low x, high z to high x, low z in Unity. */
const drawn = (x: number, z: number): number => {
  const u = -x, i = Math.floor(u), j = Math.floor(z), a = u - i, b = z - j, h = (p: number, q: number): number => map.height(-p, q);
  return a + b <= 1 ? h(i, j) + (h(i + 1, j) - h(i, j)) * a + (h(i, j + 1) - h(i, j)) * b : h(i + 1, j + 1) + (h(i, j + 1) - h(i + 1, j + 1)) * (1 - a) + (h(i + 1, j) - h(i + 1, j + 1)) * (1 - b);
};
// Undergrowth, for the ground that a traveller sees: a band along the road, and around every place.
const flora = new Flora(new THREE.Group(), map, null as unknown as Library, null as unknown as GeometryPool, { grassDensity: 1 } as Quality) as unknown as { tuft(ix: number, iz: number, c: number): Plant | null; litter(ix: number, iz: number, c: number): Plant | null; skirt(t: Placement): Plant[] };
interface Plant { key: string; x: number; y: number; z: number; yaw: number; s: number; nx: number; nz: number; tint: readonly number[] }
const TALL = 40, LOW = 22;
/** Distance to the nearest place that somebody walks through. */
const away = (x: number, z: number): number => { let d = T.road.nearest(x, z)?.d ?? 99; for (const p of map.pois) if (p.id !== 'gravehaven') d = Math.min(d, Math.max(0, Math.hypot(p.x - x, p.z - z) - p.radius)); return Math.hypot(x, z) < WALL_R + 10 ? 0 : d; };
const plants: Plant[] = [], cells = new Set<number>(), C = 8;
for (let cz = Z0 / C; cz < (Z0 + NZ * TILE) / C; cz++) for (let cx = X0 / C; cx < -X0 / C; cx++) if (away((cx + 0.5) * C, (cz + 0.5) * C) < TALL + 6) cells.add((cz + 10000) * 10000 + cx + 5000);
const sweep = (size: number, reach: number, at: (ix: number, iz: number, c: number) => Plant | null): void => {
  for (const k of cells) {
    const cx = (k % 10000) - 5000, cz = Math.floor(k / 10000) - 10000;
    // Each grid cell belongs to the block that holds its corner, so that none is visited twice.
    for (let ix = Math.ceil((cx * C) / size); ix * size < (cx + 1) * C; ix++) for (let iz = Math.ceil((cz * C) / size); iz * size < (cz + 1) * C; iz++) { const g = at.call(flora, ix, iz, size); if (g && inWorld(g.x, g.z) && away(g.x, g.z) < reach) plants.push(g); }
  }
};
sweep(0.86, TALL, flora.tuft); sweep(0.72, LOW, flora.litter);
for (const t of trees) if (away(t.x, t.z) < LOW + 6) for (const g of flora.skirt(t)) if (inWorld(g.x, g.z)) plants.push(g);
// Burial grounds and gardens inside the walls have gone wild. The browser game keeps them bare.
{
  const q = makeRng(4711), solids = map.settlements.flatMap(solidsFor), taken = (x: number, z: number): boolean => solids.some((c) => (c.t === 'cyl' ? Math.hypot(x - c.x, z - c.z) < c.r + 0.1 : Math.abs((x - c.x) * Math.cos(c.yaw) - (z - c.z) * Math.sin(c.yaw)) < c.hx + 0.15 && Math.abs((x - c.x) * Math.sin(c.yaw) + (z - c.z) * Math.cos(c.yaw)) < c.hz + 0.15));
  for (let x = -62; x < 62; x += 0.8) for (let z = -100; z < 80; z += 0.8) {
    const px = x + q() * 0.7, pz = z + q() * 0.7, roll = q(), sort = q(), v = q(), turn = q() * 6.283, s = 0.7 + q() * 0.6, tone = q();
    if (!yard(px, pz, 0.5) || (px > 22 && pz > 31) || roll > 0.12 + 0.75 * smoothstep(0.35, 0.72, noise2(px / 5.5, pz / 5.5, 313)) || taken(px, pz)) continue;
    const kind = sort < 0.62 ? 'grass' : sort < 0.72 ? 'fern' : sort < 0.8 ? 'bramble' : sort < 0.9 ? 'ivy' : sort < 0.95 ? 'stone' : 'litter', n = TUFTS[kind].n, tints = TURN[kind] ?? TURN.other;
    plants.push({ key: `tuft_${kind}${Math.floor(v * n)}`, x: px, y: map.height(px, pz), z: pz, yaw: turn, s, nx: 0, nz: 0, tint: tints[Math.floor(tone * tints.length)] });
  }
}
const WHITEST = [1, 1, 1], lean = (x: number, z: number): [number, number] => [-(map.height(x + 1, z) - map.height(x - 1, z)) / 2, -(map.height(x, z + 1) - map.height(x, z - 1)) / 2];
for (const p of dressing.flat) { const d = STREWN[p.kind]; if (!d || !inWorld(p.x, p.z)) continue; const [nx, nz] = lean(p.x, p.z); plants.push({ key: `tuft_${p.kind}${d.pick(p)}`, x: p.x, y: p.y, z: p.z, yaw: p.yaw, s: p.scale, nx, nz, tint: WHITEST }); }
// Nothing grows inside a wall, a coffin or a house, or under the deck of a bridge.
const taken = new Map<number, (Collider & { pad?: number })[]>(), cellOf = (x: number, z: number): number => Math.floor(x / 8) * 100003 + Math.floor(z / 8);
for (const p of items) if (p.kind !== 'bed') for (const c of [...fitted(p, name.get(p)!).map((s) => ({ ...s, pad: ['tower', 'gatehouse', 'church', 'archway'].includes(p.kind) ? 0.45 : 0.1 })), ...(['church', 'cottage', 'forge', 'tent'].includes(p.kind) ? [floorOf(p)] : [])]) { const R = c.t === 'cyl' ? c.r : Math.hypot(c.hx, c.hz); for (let x = Math.floor((c.x - R) / 8); x <= Math.floor((c.x + R) / 8); x++) for (let z = Math.floor((c.z - R) / 8); z <= Math.floor((c.z + R) / 8); z++) { const k = x * 100003 + z, l = taken.get(k); if (l) l.push(c); else taken.set(k, [c]); } }
/** The room inside a building, which no solid fills. */
function floorOf(p: Placement): Collider { const q = p.p ?? {}, c = p.kind === 'church' ? churchDims(q) : null, hx = c ? c.half : p.kind === 'tent' ? 1.1 : q.w / 2, hz = c ? (c.bays * c.bay + 8) / 2 : p.kind === 'tent' ? 1.4 : q.d / 2, [x, z] = toWorld(p.x, p.z, p.yaw, 0, c ? -hz : 0); return { t: 'box', x, y: p.y + 1, z, hx, hy: 1, hz, yaw: p.yaw }; }
const covered = (p: Plant): boolean => (taken.get(cellOf(p.x, p.z)) ?? []).some((c) => { if (p.y > c.y + (c.t === 'cyl' ? c.hh : c.hy)) return false; const pad = c.pad ?? 0.04, dx = p.x - c.x, dz = p.z - c.z; if (c.t === 'cyl') return dx * dx + dz * dz < (c.r + pad) ** 2; const s = Math.sin(c.yaw), k = Math.cos(c.yaw); return Math.abs(dx * k - dz * s) < c.hx + pad && Math.abs(dx * s + dz * k) < c.hz + pad; });
{ const before = plants.length, keep = plants.filter((p) => !covered(p)); plants.length = 0; for (const p of keep) { p.y = Math.min(p.y, drawn(p.x, p.z)); plants.push(p); } console.log(`${before - keep.length} plants left out inside things`); }
const small = [...new Set(catalog.filter((c) => (c as unknown as { group: string }).group === 'Undergrowth').map((c) => c.name))], greens: { tile: string; count: number }[] = []; let gb = 0;
rmSync(WORLD + 'Undergrowth', { recursive: true, force: true });
byTile(plants, (p) => tileOf(p.x, p.z)).forEach((l, k) => {
  if (!l.length) return; const tx = k % NX, tz = Math.floor(k / NX), n = l.length, q = Buffer.alloc(n * 14), at = [0, 2, 4, 6, 8, 10, 12, 13].map((c) => c * n);
  // Column by column, so that each kind of number compresses with its own kind.
  const id = (p: Plant): number => small.indexOf(p.key.slice(5).replace(/(\d+)$/, '_$1'));
  l.sort((a, c) => id(a) - id(c) || a.z - c.z || a.x - c.x).forEach((p, i) => {
    const mesh = id(p), kind = p.key.slice(5).replace(/\d+$/, ''), tints = STREWN[kind] ? [WHITEST] : TURN[kind] ?? TURN.other, tint = tints.findIndex((t) => t.every((v, c) => v === p.tint[c])); if (mesh < 0 || tint < 0) throw new Error(`Unknown plant ${p.key}`);
    q.writeUInt16LE(Math.round(((-p.x - (X0 + tx * TILE)) / TILE) * 65535), at[0] + i * 2); q.writeUInt16LE(h16(p.y), at[1] + i * 2); q.writeUInt16LE(Math.round(((p.z - (Z0 + tz * TILE)) / TILE) * 65535), at[2] + i * 2);
    q.writeUInt16LE(Math.round((yaw(p.yaw) / 360) * 65535), at[3] + i * 2); q.writeUInt16LE(Math.round(p.s * 1000), at[4] + i * 2);
    const slope = (v: number): number => Math.max(-127, Math.min(127, Math.round(v * 100))); q.writeInt8(slope(-p.nx), at[5] + i); q.writeInt8(slope(p.nz), at[5] + n + i); q.writeUInt8(mesh, at[6] + i); q.writeUInt8(tint, at[7] + i);
  });
  const z = deflateRawSync(q, { level: 9 }); gb += z.length; put(`${WORLD}Undergrowth/plants_${tileName(tx, tz)}.bytes`, z); greens.push({ tile: tileName(tx, tz), count: n });
});
put(`${WORLD}instances.json`, `${json({ version: 1, trees: { file: 'trees.bytes', stride: T32, meshes, tiles }, undergrowth: { files: 'Undergrowth/plants_{tile}.bytes', meshes: small, tiles: greens, reach: { tall: TALL, low: LOW } } }, 3)}\n`);
console.log(`${placements.length} placements, ${colliders.length} colliders, ${map.lights.length} lights, ${trees.length} trees, ${plants.length} plants (${(gb / 1e6).toFixed(1)} MB)`);
