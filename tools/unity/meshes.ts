/**
 * Exports every distinct building, prop, tree, rock, plant, weapon and small object of the browser game as mesh files for Unity.
 *   TLN_SOURCE=<folder of raw exports> npx tsx tools/unity/meshes.ts
 *   npx tsx tools/unity/meshes.ts detail       makes only what tools/unity/detail adds, and the houses whose doors stand open
 *   npx tsx tools/unity/meshes.ts streets      makes only what tools/unity/streets adds
 *   npx tsx tools/unity/meshes.ts shops        makes only shops: their fronts, rooms, goods and moving parts
 *   npx tsx tools/unity/meshes.ts buildings    makes only the buildings, the same way
 *   npx tsx tools/unity/meshes.ts props        makes only the loose things of the old game
 *   npx tsx tools/unity/meshes.ts dressing     makes only what tools/unity/dressing adds, and drops what it no longer uses
 * Sculpted props come from <source>/props/<name>.low.glb.
 * Writes unity/Assets/LongNight/Art/Meshes/<group>/<name>.lnm and Art/Meshes/catalog.json.
 */
import { rmSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import { NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import { MeshoptSimplifier } from 'meshoptimizer';
import * as THREE from 'three/webgpu';
import { MeshBuilder } from '@nocturne/engine/renderer/meshBuilder';
import { Cast } from '../../apps/client/src/characters/cast';
import { TUFTS } from '../../apps/client/src/kit/trees';
import { produce, type GeoRequest } from '../../apps/client/src/view/geometryWorker';
import { TILES, type Library } from '../../apps/client/src/view/library';
import { buildThing } from '../../apps/client/src/view/things';
import { ART, borrow, json, put, SOURCE, writeMesh, type Part } from './lib';
import { build, REPLACED, STREWN } from './dressing/build';
import { ANIMALS as WILD } from './detail/kit/animals';
import { TOWN_ANIMALS } from './life/animals';
import { DETAIL_KINDS, isDetail } from './detail/solids';
import { OPEN } from './detail/open';
import type { Placement } from '@tln/game/world/types';
import { placementId } from '@tln/game/world/worldMap';
import { scene } from './prototypes';
import { stamp } from './streets/cut';
import { STREET_KINDS } from './streets/plan';
import { isShopKind, SHOP_KINDS } from './shops/kinds';
import { movingParts } from './shops/front';
import { SHOPS, shopOf } from './shops/shops';
import { WARES } from './shops/wares';

const { VARIANTS, TURN } = borrow('apps/client/src/view/flora.ts', 'const VARIANTS', 'const WHITE', ['VARIANTS', 'TURN']) as { VARIANTS: Record<string, number>; TURN: Record<string, number[][]> };
const { SURF } = borrow('apps/client/src/view/library.ts', 'const SURF', '/** Every material in the game', ['SURF'], {}, (s) => s) as { SURF: Record<string, { tile: number }> };
/** Tiled surfaces get UVs in metres. Cards of foliage, glass and flames keep 0..1 across the picture. */
const METRES: Record<string, number> = { ...Object.fromEntries(Object.entries(SURF).map(([k, v]) => [k, v.tile])), stained: TILES.stained, pane: TILES.pane, marble: TILES.marble, grille: TILES.grille, soil: TILES.soil, linen: TILES.linen, stream: TILES.stream, hang_iron: TILES.hang_iron, hang_board: TILES.hang_board, hang_cloth: TILES.hang_cloth, lid: TILES.lid, lidstone: TILES.lidstone, lidwood: TILES.lidwood };

const only = process.argv[2] as 'dressing' | 'detail' | 'streets' | 'buildings' | 'props' | 'shops' | undefined, out = `${ART}Meshes/`, partly = only !== undefined; if (!partly) rmSync(out, { recursive: true, force: true });
const catalog: Record<string, unknown>[] = []; let bytes = 0;
const same = (a: Part[], b: Part[]): boolean => a.length === b.length && a.every((p, i) => p.mat === b[i].mat && p.index.length === b[i].index.length && p.attrs.position.a.length === b[i].attrs.position.a.length && Array.prototype.every.call(p.attrs.position.a, (v: number, k: number) => v === b[i].attrs.position.a[k]));
/** The browser game marks what its cutaway leaves whole with "!". Here such parts join the others of their material. */
function plain(l: Part[]): Part[] {
  const out: Part[] = [];
  for (const q of l) {
    const mat = q.mat.replace('!', ''), i = out.findIndex((o) => o.mat === mat); if (i < 0) { out.push({ ...q, mat }); continue; }
    const o = out[i], n = o.attrs.position.a.length / 3; out[i] = { mat, attrs: Object.fromEntries(Object.entries(o.attrs).map(([k, v]) => [k, { a: Float32Array.from([...Array.from(v.a), ...Array.from(q.attrs[k].a)]), n: v.n }])), index: [...Array.from(o.index), ...Array.from(q.index, (v) => v + n)] };
  }
  return out;
}
/** Writes one prototype. Levels that repeat the one before are left out, and `fade` keeps the distance of each one that stays. */
function save(group: string, name: string, levels: Part[][], ends: number[], marks: { name: string; x: number; y: number; z: number }[] = [], extra: Record<string, unknown> = {}): void {
  const lods: Part[][] = [], until: number[] = [];
  levels.map(plain).forEach((l, i) => { if (lods.length && same(l, lods[lods.length - 1])) until[until.length - 1] = ends[i]; else { lods.push(l); until.push(ends[i]); } });
  const file = `${group}/${name}.lnm`, w = writeMesh(out + file, name, lods, marks, METRES); bytes += w.bytes;
  catalog.push({ name, group, file, lods: w.lods.map((l, i) => ({ ...l, until: until[i] })), size: w.size, centre: w.centre, materials: w.materials, marks: marks.length ? marks.length : undefined, ...extra });
}
const { list, map: dressed } = scene(), stuff = (JSON.parse(readFileSync(`${ART}materials.json`, 'utf8')) as { materials: Record<string, { sway?: number; cut?: number }> }).materials;
/** Materials that are new have no entry until materials.ts has run, and none of them moves in the wind. */
const reads = (mat: string): { sway: boolean } | null => { const m = stuff[mat.replace('!', '')]; return m && m.cut !== undefined && m.cut >= 0 || (mat.startsWith('leaf_') && mat !== 'leaf_span') ? null : { sway: !!m?.sway }; };
const read = (b: MeshBuilder): Part[] => [...b.build()].map(([mat, g]) => ({ mat, attrs: Object.fromEntries(Object.entries(g.attributes).map(([k, a]) => [k, { a: a.array, n: a.itemSize }])), index: g.index!.array }));
/**
 * Two things that the picture of the browser game hides and this one does not. The pavement in front of a house rises
 * 18 cm above the ground of the rules, so feet and barrels sank into it: here it rises 5 cm. And relief that lies on a
 * wall shared its plane with the wall here and there, which flickers: here it stands 3 mm clear.
 */
const RELIEF = new Set(['block', 'board']), LAYERS = new Set(['block', 'board', 'dressed', 'hewn', 'rubble']), LEVEL = 0.2;
/** Which piece of a mesh each vertex belongs to: pieces share corners within themselves only. */
function pieces(q: Part): Int32Array {
  const v = q.attrs.position.a, n = v.length / 3, up = new Int32Array(n), at = new Map<string, number>(), top = (i: number): number => { while (up[i] !== i) i = up[i] = up[up[i]]; return i; };
  for (let i = 0; i < n; i++) { const k = `${Math.round(v[i * 3] * 5000)},${Math.round(v[i * 3 + 1] * 5000)},${Math.round(v[i * 3 + 2] * 5000)}`, f = at.get(k); if (f === undefined) at.set(k, i); up[i] = f ?? i; }
  for (let i = 0; i < q.index.length; i += 3) { const a = top(q.index[i]); up[top(q.index[i + 1])] = a; up[top(q.index[i + 2])] = a; }
  for (let i = 0; i < n; i++) up[i] = top(i); return up;
}
/** Houses in a row share their side walls. What a roof or a beam reaches out to the side ends there, below the ridge of the neighbour. */
function shared(p?: Placement): { side: number; top: number }[] {
  if (p?.kind !== 'house') return []; const s = Math.sin(p.yaw), c = Math.cos(p.yaw), w = p.p!.w;
  return dressed.settlements.flatMap((q) => {
    if (q === p || q.kind !== 'house' || Math.cos(q.yaw - p.yaw) < 0.999) return []; const dx = q.x - p.x, dz = q.z - p.z, x = dx * c - dz * s, z = dx * s + dz * c, f = q.p!;
    if (Math.abs(x) > (w + f.w) / 2 + 0.3 || Math.abs(x) < 1 || Math.abs(z) > 4) return [];
    return [{ side: Math.sign(x), top: (f.grand ? 4.2 : 3.5) + (f.floors - 1) * 3.05 + f.d * 0.62 }];
  });
}
function mend(parts: Part[], p?: Placement): Part[] {
  const party = shared(p);
  // An opening that is cut through a wall leaves a sill of its own stone on the ground. Under a gate the street goes on instead, and no face that looks down may shade it.
  if (p && ['gatehouse', 'archway'].includes(p.kind)) for (const q of parts) {
    const v = q.attrs.position.a, n = q.attrs.normal.a, keep: number[] = [];
    for (let i = 0; i < q.index.length; i += 3) { const k = [q.index[i], q.index[i + 1], q.index[i + 2]]; if (!k.every((c) => Math.abs(v[c * 3 + 1]) < 0.06 && Math.abs(n[c * 3 + 1]) > 0.9)) keep.push(...k); }
    q.index = keep;
  }
  for (const q of parts) {
    const v = q.attrs.position.a as Float32Array, n = q.attrs.normal.a, proud = RELIEF.has(q.mat) ? 0.003 : 0, piece = LAYERS.has(q.mat) ? pieces(q) : null;
    for (let i = 0; i < v.length; i += 3) {
      for (const s of party) if (Math.sign(v[i]) === s.side && v[i + 1] < s.top) v[i] = s.side * Math.min(Math.abs(v[i]), p!.p!.w / 2 + 0.006);
      if (p?.kind === 'house' && v[i + 2] > p.p!.d / 2 + 0.12 && v[i + 1] > 0 && v[i + 1] < LEVEL) v[i + 1] *= 0.28;
      // Pieces that overlap in one plane get planes of their own, a millimetre apart.
      if (piece) { const out = proud + (((piece[i / 3] * 2654435761) >>> 0) % 13) * 0.0009; for (let k = 0; k < 3; k++) v[i + k] += n[i + k] * out; }
    }
  }
  return parts;
}
const parts = (b: MeshBuilder, p?: Placement): Part[] => mend(read(b), p);
const group = (g: THREE.Object3D): Part[] => { const o: Part[] = []; g.traverse((m) => { if (m instanceof THREE.Mesh) o.push({ mat: (m.material as THREE.Material).name, attrs: Object.fromEntries(Object.entries((m.geometry as THREE.BufferGeometry).attributes).map(([k, a]) => [k, { a: a.array as Float32Array, n: a.itemSize }])), index: (m.geometry as THREE.BufferGeometry).index!.array }); }); return o; };
const proto = (kind: string, seed: number, detail: number): Part[] => produce({ id: 0, t: 'proto', kind, seed, detail, tiles: TILES } as GeoRequest).parts;

// Buildings and props. Distances are those of the browser game on its highest setting.
const ANIMALS = { ...WILD, ...TOWN_ANIMALS };
const BIG = ['house', 'church', 'forge', 'cottage', 'gatehouse', 'wall', 'tower', 'archway', 'bridge'];
const DRESSING = 'statue coffins deadcart carriage vigil terrace urn crosses cairn fallen barricade wheelpole gibbet lychlamp lowwall rail yardgate bier kneeler bed cage censer cistern obelisk notice chainrow slabs gutter wheelway mend rosette court'.split(' ');
const old = partly ? (JSON.parse(readFileSync(`${out}catalog.json`, 'utf8')) as { meshes: { name: string; group: string; file: string }[] }).meshes : [];
/** What a partial run makes again. */
const renew = (kind: string): boolean => (isShopKind(kind) && only !== 'props' && only !== 'streets') || (only !== 'streets' && only !== 'props' && only !== 'shops' && isDetail(kind)) || (only === 'streets' && (kind in STREET_KINDS || kind === 'gutter')) || (only === 'dressing' && [...DRESSING, ...REPLACED].includes(kind)) || (only === 'buildings' && BIG.includes(kind)) || (only === 'props' && !BIG.includes(kind) && !isDetail(kind) && !isShopKind(kind) && !(kind in STREET_KINDS) && ![...DRESSING, ...REPLACED].includes(kind)), opened = new Set([...list].filter(([, p]) => OPEN[placementId(p)] || shopOf(p)).map(([n]) => n));
/** Goods, door leaves and flaps, which are nobody's placement. */
const loose = only !== 'props' && only !== 'streets';
if (partly) {
  for (const c of old) {
    const k = c.name.replace(/_\d+$/, ''), stale = (c.group === 'Props' || c.group === 'Buildings' || c.group === 'Dressing' || c.group === 'Streets' || c.group === 'Shops') && c.name !== 'portcullis' && !list.has(c.name) && !(c.group === 'Shops' && !loose && !isShopKind(k)) || (c.group === 'Shops' && loose);
    if (stale || (c.name in ANIMALS && only !== 'shops') || opened.has(c.name) || ((only !== 'props' || c.group === 'Props') && renew(k)) || ((!only || only === 'dressing') && STREWN[k])) rmSync(out + c.file, { force: true }); else catalog.push(c);
  }
}
for (const [name, p] of list) {
  if (partly && old.some((c) => c.name === name) && !renew(p.kind) && !opened.has(name)) continue;
  const made = ([2, 1, 0] as const).map((level) => { const b = new MeshBuilder(TILES); b.level = level; build(b, p); return { parts: stamp(parts(b, p), p, reads), marks: b.marks }; }), big = BIG.includes(p.kind);
  save(isShopKind(p.kind) ? 'Shops' : isDetail(p.kind) ? 'Detail' : p.kind in STREET_KINDS ? 'Streets' : big ? 'Buildings' : DRESSING.includes(p.kind) ? 'Dressing' : 'Props', name, made.map((m) => m.parts), big ? [78, 170, 750] : STREET_KINDS[p.kind]?.ends ?? SHOP_KINDS[p.kind]?.ends ?? DETAIL_KINDS[p.kind]?.ends ?? [40, 110, 260], made[0].marks, { kind: p.kind });
}
if (only !== 'shops') for (const [name, make] of Object.entries(ANIMALS)) save('Detail', name, ([2, 1] as const).map((level) => { const b = new MeshBuilder(TILES); b.level = level; make(b); return parts(b); }), [20, 60], [], { kind: name });
// Goods on shelves, and the doors and flaps of shops, which the game sets in their places. See World/shops.json.
if (!partly || loose) for (const [name, make] of [...Object.entries(WARES).map(([n, m]) => [`ware_${n}`, m] as const), ...SHOPS.flatMap((s) => Object.entries(movingParts(s)))]) save('Shops', name, ([2, 1] as const).map((level) => { const b = new MeshBuilder(TILES); b.level = level; make(b); return stamp(parts(b), { kind: /^shop(leaf|low|high)/.test(name) ? 'shopsign' : 'ware' } as Placement, reads); }), name.startsWith('ware_') ? [24, 42] : [30, 90], [], { kind: name });
if (!only || only === 'dressing') for (const [kind, d] of Object.entries(STREWN)) d.list.forEach((q, i) => {
  const levels = ([2, 1] as const).map((level) => { const b = new MeshBuilder(TILES); b.level = level; build(b, { kind, x: 0, y: 0, z: 0, yaw: 0, scale: 1, ...q }); return parts(b); });
  save('Undergrowth', `${kind}_${i}`, levels, [24, 60], [], { kind, flat: kind === 'flowers' ? undefined : true, tints: [[1, 1, 1]] });
});
if (partly) { put(`${out}catalog.json`, `${json({ version: 1, colorMax: 4, meshes: catalog }, 2)}\n`); console.log(`${catalog.length} prototypes, ${(bytes / 1e6).toFixed(1)} MB written`); process.exit(0); }
save('Buildings', 'portcullis', [proto('portcullis', 1, 1)], [750], [], { kind: 'portcullis' });

// Trees, rocks and undergrowth.
const D = 64;
for (const [kind, n] of Object.entries(VARIANTS)) for (let v = 0; v < n; v++) {
  const far = kind === 'oldoak' ? 1.8 : 1, levels = kind === 'sapling' || kind === 'rock' ? [0, 1, 2] : [0, 1, 2, 3], ends = [D * 0.42 * far, D * far, D * 2.7 * far, 640].slice(0, levels.length); ends[ends.length - 1] = 640;
  save('Trees', `${kind}_${v}`, levels.map((d) => proto(kind, 1000 + v * 77 + kind.length, d)), ends.map((e) => Math.round(e)), [], { kind, tints: TURN[kind === 'oldoak' ? 'oak' : kind] ?? TURN.other });
}
for (const [kind, t] of Object.entries(TUFTS)) for (let v = 0; v < t.n; v++) save('Undergrowth', `${kind}_${v}`, (t.near ? [0] : [0, 1]).map((d) => proto(`tuft_${kind}`, v + 1, d)), t.near ? [19] : [16, 44], [], { kind, flat: t.flat ? true : undefined, tints: TURN[kind] ?? TURN.other });

// Things that come and go: fires, wards, plants to gather, evidence.
const lib = { get: (name: string) => Object.assign(new THREE.Material(), { name }) } as unknown as Library;
for (const kind of ['fire', 'ward', 'tripwire', 'bolt']) save('Things', kind, [group(buildThing(lib, kind, '', 0))], [120], [], { kind });
for (const [kind, n] of Object.entries({ wood: 3, rowan: 3, mushroom: 3, berries: 3, turnip: 3, yarrow: 3 })) for (let v = 0; v < n; v++) save('Things', `gather_${kind}_${v}`, [group(buildThing(lib, 'gather', kind, v))], [90], [], { kind: `gather_${kind}` });
for (let v = 0; v < 2; v++) save('Things', `clue_${v}`, [group(buildThing(lib, 'clue', '', v))], [90], [], { kind: 'clue' });
// Weapons and the lantern: the grip is at the origin and the point is along +Y.
const forge = Object.assign(Object.create(Cast.prototype) as { buildGear(n: string): THREE.Group }, { lib });
for (const kind of ['sword', 'spear', 'axe', 'crossbow', 'knife', 'lantern']) save('Gear', kind, [group(forge.buildGear(kind))], [120], [], { kind });

// Sculpted props, standing on their origin with the front along +Z, with two lighter levels.
if (!SOURCE) throw new Error('Set TLN_SOURCE to the folder of raw exports');
const { SCULPT } = borrow('apps/client/src/view/worldView.ts', 'const SCULPT', '/** Sculpted props arrive', ['SCULPT']) as { SCULPT: Record<string, { height: number; yaw: number }> }, io = new NodeIO().registerExtensions(ALL_EXTENSIONS); await MeshoptSimplifier.ready;
for (const [name, d] of Object.entries(SCULPT)) {
  const node = (await io.read(join(SOURCE, `props/${name.slice(2)}.low.glb`))).getRoot().listNodes().find((n) => n.getMesh())!, prim = node.getMesh()!.listPrimitives()[0], g = new THREE.BufferGeometry();
  for (const [a, b, n] of [['POSITION', 'position', 3], ['NORMAL', 'normal', 3], ['TEXCOORD_0', 'uv', 2]] as const) g.setAttribute(b, new THREE.BufferAttribute(new Float32Array(prim.getAttribute(a)!.getArray()!), n));
  g.applyMatrix4(new THREE.Matrix4().fromArray(node.getWorldMatrix())); g.computeBoundingBox(); const b = g.boundingBox!, k = d.height / (b.max.y - b.min.y); g.translate(-(b.min.x + b.max.x) / 2, -b.min.y, -(b.min.z + b.max.z) / 2).scale(k, k, k).rotateY(d.yaw);
  const uv = g.getAttribute('uv').array as Float32Array; for (let i = 1; i < uv.length; i += 2) uv[i] = 1 - uv[i];
  const P = g.getAttribute('position').array as Float32Array, N = g.getAttribute('normal').array as Float32Array, I = new Uint32Array(prim.getIndices()!.getArray()!), level = (share: number, err: number): Part[] => [{ mat: name, attrs: { position: { a: P, n: 3 }, normal: { a: N, n: 3 }, uv: { a: uv, n: 2 } }, index: share < 1 ? MeshoptSimplifier.simplifyWithAttributes(I, P, 3, N, 3, [0.4, 0.4, 0.4], null, Math.floor((I.length * share) / 3) * 3, err)[0] : I }];
  // Vertices that a lighter level no longer uses are dropped.
  const trim = (p: Part[]): Part[] => p.map((q) => { const map = new Map<number, number>(), index = Array.from(q.index, (i) => { let m = map.get(i); if (m === undefined) map.set(i, (m = map.size)); return m; }), ids = [...map.keys()]; return { mat: q.mat, index, attrs: Object.fromEntries(Object.entries(q.attrs).map(([a, v]) => [a, { a: ids.flatMap((i) => Array.from({ length: v.n }, (_, c) => v.a[i * v.n + c])), n: v.n }])) }; });
  save('Sculpts', name, [level(1, 0), trim(level(0.4, 0.02)), trim(level(0.12, 0.08))], [d.height * 8, d.height * 20, d.height * 60].map(Math.round), [], { kind: name });
}

put(`${out}catalog.json`, `${json({ version: 1, colorMax: 4, meshes: catalog }, 2)}\n`);
console.log(`${catalog.length} prototypes, ${(bytes / 1e6).toFixed(1)} MB`);
for (const g of ['Buildings', 'Props', 'Dressing', 'Trees', 'Undergrowth', 'Things', 'Gear', 'Sculpts']) { const l = catalog.filter((c) => c.group === g) as { lods: { triangles: number }[] }[]; console.log(g.padEnd(12), l.length, 'level 0 triangles', l.reduce((s, c) => s + c.lods[0].triangles, 0)); }
