/**
 * Prepares characters and motion for tools/unity/characters.py, which turns them into FBX files.
 *   TLN_SOURCE=<folder of raw exports> TLN_TMP=<temporary folder> npx tsx tools/unity/motion.ts
 * Expects the same files as `npm run import-models`: <name>.rig.glb, hound.low.glb and anim.<clip>.glb.
 * Cuts, loops, measured strides and the draping of skirts all come from tools/import-models.ts.
 */
import { readdirSync } from 'node:fs';
import { basename, join } from 'node:path';
import { NodeIO, type Document, type Primitive } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import * as THREE from 'three/webgpu';
import { footTracks, measureStride, type Gait, type JointDef } from '@nocturne/engine/animation/clip';
import { STYLES as CAST } from '../../apps/client/src/characters/cast';
import { GRIPS, LANTERN, STAFF } from '../../apps/client/src/characters/gear';
import { Hound } from '../../apps/client/src/characters/hound';
import { HEAVE, STRIKES } from '../../apps/client/src/characters/strikes';
import { ART, borrow, json, put, r, SOURCE, TMP } from './lib';

if (!SOURCE) throw new Error('Set TLN_SOURCE to the folder of raw character exports');
const io = new NodeIO().registerExtensions(ALL_EXTENSIONS), IMPORT = 'tools/import-models.ts';
const b64 = (a: Float32Array | Uint16Array | Uint32Array): string => Buffer.from(a.buffer, a.byteOffset, a.byteLength).toString('base64');

/** The two beasts that the browser game never received. Their height is measured to the very top: hair and antlers. */
const STYLES = { ...CAST, marrow: { height: 3.4, gaits: [], stand: ['stand'], girth: [0.09, 0.08, 0.1] as const, glide: true, tone: 1 }, saint: { height: 4.6, gaits: [], stand: ['stand'], girth: [0.1, 0.09, 0.12] as const, heavy: true, tone: 1 } };
const TO_THE_TOP = ['marrow', 'saint'];

// --- Clips -----------------------------------------------------------------------------------------------------------

/** Clips that the browser game leaves out for the sake of its download. Unity has room for all of them. */
const EXTRA = {
  idle: { as: 'idle_soldier', loop: true }, stand: { as: 'idle_loose', loop: true }, stand2: { as: 'idle_shift', loop: true }, run: { gait: true }, jog3: { as: 'jog_loose', gait: true }, sprint: { as: 'sprint_hard', loop: true },
  elder: { as: 'walk_elder', loop: true }, ponder: { as: 'walk_ponder', gait: true }, carry: { as: 'walk_carry', gait: true }, spearwalk: { as: 'walk_spear', loop: true }, swordback: { as: 'walk_back_sword', gait: true }, frank: { as: 'walk_monster', gait: true }, wander: { loop: true },
  slash: {}, heavy: {}, thrust: {}, shoot: {}, stomp: {}, gather: {},
  // Falls by the side from which the blow came, two ways up, and three ways to pick something up.
  fallback2: { as: 'fall_back', from: 12, to: 60, inPlace: true }, fallback: { as: 'fall_open', from: 40, to: 104, inPlace: true }, knockdown: { as: 'fall_thrown', from: 6, to: 66, inPlace: true }, fallfwd: { as: 'fall_shot', from: 4, to: 65, inPlace: true }, fallbelly: { as: 'fall_belly', from: 10, to: 84, inPlace: true }, fallslow: { as: 'fall_turn', from: 24, to: 112, inPlace: true },
  getup1: { as: 'getup_back', from: 84, to: 178, inPlace: true }, collect: { as: 'gather_squat', from: 18, to: 140 }, pull: { as: 'gather_pull', from: 20, to: 128 }, bend: { as: 'pick_up', from: 18, to: 112 },
};
// TLN_EVERY=1 adds every other clip whole, only to look at them before choosing.
if (process.env.TLN_EVERY) for (const f of readdirSync(SOURCE)) { const n = /^anim\.(\w+)\.glb$/.exec(f)?.[1]; if (n && !(n in EXTRA)) (EXTRA as Record<string, unknown>)[n] = { as: `raw_${n}` }; }
/** Distance covered by the hips of each clip before it is put on the spot, in hip heights, and its length in seconds. */
const travelled: Record<string, { x: number; z: number; s: number }> = {};
interface Raw { rot: Float32Array; hips: Float32Array; loop: boolean; gait: Gait | null }
const taken: Raw[] = [];
const { skeletonOf } = borrow(IMPORT, '/** Joint hierarchy of an export', null, ['skeletonOf']) as { skeletonOf: (d: Document) => JointDef[] };
const { run } = borrow(IMPORT, 'interface Cut {', 'if (!Object.keys(clips)', ['run'], {
  files: readdirSync(SOURCE), src: SOURCE, io, join, basename, skeletonOf, footTracks, measureStride, EXTRA, travelled,
  // Kept at the full 30 frames a second, before the browser game thins the clip out.
  encodeClip: (rot: Float32Array, hips: Float32Array, _j: number, _from: number, _fps: number, loop: boolean, gait: Gait | null) => { taken.push({ rot: rot.slice(), hips: hips.slice(), loop, gait }); return taken.length - 1; },
}, (s) => { const at = 'const CUTS: Record<string, Cut> = {', go = 'travel = Math.hypot(dx, dz) > 0.6;'; if (!s.includes(at) || !s.includes(go)) throw new Error('import-models.ts has changed'); return `async function run() { ${s.replace(at, `${at} ...EXTRA,`).replace(go, `${go} travelled[cut.as ?? name] = { x: dx, z: dz, s: (n - 1) / 30 };`)} return { clips, joints, close }; }`; }) as { run: () => Promise<{ clips: Record<string, number>; joints: string[]; close: (rot: Float32Array, hips: Float32Array, J: number) => void }> };
const { clips, joints, close } = await run();

// --- People ----------------------------------------------------------------------------------------------------------

const { GOWNS, drape } = borrow(IMPORT, 'interface Gown {', 'await Promise.all(names', ['GOWNS', 'drape'], { THREE }) as { GOWNS: Record<string, unknown>; drape: (d: Document, g: unknown) => number };
interface Joint { name: string; parent: string | null; /** Place and turn in the frame of the character at rest. */ p: number[]; q: number[] }
/** Heights of the vertices of a skinned mesh as it stands in its file. */
const standing = (p: Primitive, bind: THREE.Matrix4[]): number[] => {
  const P = p.getAttribute('POSITION')!, A = p.getAttribute('JOINTS_0')!, W = p.getAttribute('WEIGHTS_0')!, o = new THREE.Vector3();
  return Array.from({ length: P.getCount() }, (_, i) => { const w = W.getElement(i, []) as number[]; return (A.getElement(i, []) as number[]).reduce((y, j, c) => (w[c] ? y + w[c] * o.fromArray(P.getElement(i, []) as number[]).applyMatrix4(bind[j]).y : y), 0); });
};
const people: Record<string, unknown> = {};
for (const name of Object.keys(STYLES) as (keyof typeof STYLES)[]) {
  const d = await io.read(join(SOURCE, `${name}.rig.glb`)); if (GOWNS[name]) drape(d, GOWNS[name]);
  const root = d.getRoot(), skin = root.listSkins()[0], nodes = skin.listJoints(), world = nodes.map((n) => new THREE.Matrix4().fromArray(n.getWorldMatrix())), ibm = skin.getInverseBindMatrices()!, bind = world.map((w, i) => w.clone().multiply(new THREE.Matrix4().fromArray(ibm.getElement(i, []) as number[])));
  const end = root.listNodes().find((n) => n.getName() === 'head_end')!;
  let k = STYLES[name].height / end.getWorldTranslation()[1];
  if (TO_THE_TOP.includes(name)) k = STYLES[name].height / Math.max(...standing(root.listMeshes()[0].listPrimitives()[0], bind));
  const list: Joint[] = joints.map((j) => { const i = nodes.findIndex((n) => n.getName() === j), p = new THREE.Vector3(), q = new THREE.Quaternion(); world[i].decompose(p, q, new THREE.Vector3()); const up = nodes[i].getParentNode()!.getName(); return { name: j, parent: joints.includes(up) ? up : null, p: p.multiplyScalar(k).toArray(), q: q.toArray() }; });
  const prim = root.listMeshes()[0].listPrimitives()[0], P = prim.getAttribute('POSITION')!, N = prim.getAttribute('NORMAL')!, U = prim.getAttribute('TEXCOORD_0')!, A = prim.getAttribute('JOINTS_0')!, W = prim.getAttribute('WEIGHTS_0')!, n = P.getCount();
  const pos = new Float32Array(n * 3), nor = new Float32Array(n * 3), uv = new Float32Array(n * 2), sj = new Uint16Array(n * 4), sw = new Float32Array(n * 4), v = new THREE.Vector3(), o = new THREE.Vector3(); let top = 0, low = 1e9;
  const names = nodes.map((q) => q.getName()), to = names.map((q) => { const i = joints.indexOf(q); return i < 0 ? joints.indexOf('Head') : i; });
  for (let i = 0; i < n; i++) {
    const a = A.getElement(i, []) as number[], w = W.getElement(i, []) as number[], sum = w.reduce((s, x) => s + x, 0) || 1, p = P.getElement(i, []) as number[], q = N.getElement(i, []) as number[];
    v.set(0, 0, 0); a.forEach((j, c) => { if (w[c]) v.addScaledVector(o.fromArray(p).applyMatrix4(bind[j]), w[c] / sum); }); v.multiplyScalar(k).toArray(pos, i * 3); top = Math.max(top, v.y); low = Math.min(low, v.y);
    v.set(0, 0, 0); a.forEach((j, c) => { if (w[c]) v.addScaledVector(o.fromArray(q).transformDirection(bind[j]), w[c] / sum); }); v.normalize().toArray(nor, i * 3);
    const t = U.getElement(i, []) as number[]; uv[i * 2] = t[0]; uv[i * 2 + 1] = 1 - t[1]; a.forEach((j, c) => { sj[i * 4 + c] = to[j]; sw[i * 4 + c] = w[c] / sum; });
  }
  people[name] = { height: STYLES[name].height, material: `${name}_body`, joints: list, vertices: n, position: b64(pos), normal: b64(nor), uv: b64(uv), skinJoint: b64(sj), skinWeight: b64(sw), index: b64(new Uint32Array(prim.getIndices()!.getArray()!)) };
  console.log(name, `${prim.getIndices()!.getCount() / 3} triangles, ${n} vertices, ${low.toFixed(3)} to ${top.toFixed(3)} m, scaled ${k.toFixed(3)}`);
}
const library = Object.fromEntries(Object.entries(clips).map(([n, i]) => [n, { frames: taken[i].hips.length / 3, loop: taken[i].loop, gait: taken[i].gait, rot: b64(taken[i].rot), hips: b64(taken[i].hips) }]));

// --- Hound -----------------------------------------------------------------------------------------------------------

/** Names that say what the bones are. The browser game numbers sides 1 for left and -1 for right. */
const plain = (n: string): string => { const s = n.endsWith('-1') ? 'R' : n.endsWith('1') && !n.startsWith('tail') ? 'L' : '', k = ({ fu: 'ForeUpper', fl: 'ForeLower', fp: 'ForePaw', ht: 'HindThigh', hs: 'HindShin', hf: 'HindFoot', hp: 'HindPaw' } as Record<string, string>)[n.slice(0, 2)]; return s && k ? k + s : n[0].toUpperCase() + n.slice(1); };
const rng = ((s: number) => (): number => { s = (s * 16807) % 2147483647; return s / 2147483647; })(4711), chance = Math.random; Math.random = rng;
const hd = await io.read(join(SOURCE, 'hound.low.glb')), hn = hd.getRoot().listNodes().find((n) => n.getMesh())!, hp = hn.getMesh()!.listPrimitives()[0], geo = new THREE.BufferGeometry();
for (const [a, b] of [['POSITION', 'position'], ['NORMAL', 'normal'], ['TEXCOORD_0', 'uv']] as const) { const q = hp.getAttribute(a)!; geo.setAttribute(b, new THREE.BufferAttribute(Float32Array.from({ length: q.getCount() * q.getElementSize() }, (_, i) => (q.getElement(Math.floor(i / q.getElementSize()), []) as number[])[i % q.getElementSize()]), q.getElementSize())); }
geo.setIndex([...hp.getIndices()!.getArray()!]); const sculpt = new THREE.Mesh(geo, new THREE.MeshStandardMaterial()); new THREE.Matrix4().fromArray(hn.getWorldMatrix()).decompose(sculpt.position, sculpt.quaternion, sculpt.scale);
const stage = new THREE.Group(); stage.add(sculpt); const FPS = 30;
type Beast = { rig: { q: Float32Array; P: Float32Array; restP: Float32Array; index: Record<string, number>; n: number }; mesh: THREE.SkinnedMesh; eyes: THREE.Mesh[]; phase: number; t: number };
const act = (o: { speed?: number; act?: string; frames?: number; warm: number; gait?: boolean; from?: number; still?: boolean }): Raw & { speed: number } => {
  const h = new Hound(stage), g = h as unknown as Beast, v = o.speed ?? 0, SUB = 4, stride = Math.min(2.7, 0.72 + 0.32 * v), n = o.gait ? Math.round((stride / v) * FPS) : o.frames!, dt = o.gait ? stride / v / n : 1 / FPS, rot: number[] = [], hips: number[] = [], H = g.rig.restP[1]; let z = 0, time = 0;
  g.t = 0; g.phase = 0;
  const step = (kind: string, actT: number): void => { z += (v * dt) / SUB; time += dt / SUB; if (o.gait) g.t = 0; h.update({ x: 0, y: 0, z, yaw: 0, speed: v, vx: 0, vz: v, act: kind, actT, lantern: false }, dt / SUB, () => 0); };
  const keep = (): void => { rot.push(...g.rig.q); hips.push(g.rig.P[0] / H, g.rig.P[1] / H, g.rig.P[2] / H); };
  // Run until the motion has settled, and for a gait until a hind paw lands, which is where the cycle begins.
  const before = o.gait || o.still ? o.act ?? 'run' : 'idle'; if (o.gait) { for (let i = 0; i < n * SUB * 12; i++) step(before, 0); } else for (let i = 0; i < o.warm * FPS * SUB; i++) step(before, 0);
  keep(); for (let f = 0; f < n; f++) { for (let i = 0; i < SUB; i++) step(o.act ?? 'run', (f + (i + 1) / SUB) / FPS); keep(); }
  return { rot: new Float32Array(rot), hips: new Float32Array(hips), loop: false, gait: null, speed: o.gait ? stride / (n / FPS) : 0 };
};
const beast = { walk: act({ speed: 1.1, act: 'idle', gait: true, warm: 0 }), trot: act({ speed: 3, act: 'run', gait: true, warm: 0 }), gallop: act({ speed: 7, act: 'run', gait: true, warm: 0 }), stalk: act({ speed: 0.9, act: 'walk', gait: true, warm: 0 }), idle: act({ act: 'idle', still: true, frames: 180, warm: 3 }), stare: act({ act: 'stare', still: true, frames: 180, warm: 3 }), bite: act({ act: 'bite', frames: 36, warm: 2 }), reel: act({ act: 'reel', frames: 40, warm: 2 }) };
Math.random = chance;
const LOOPS = ['walk', 'trot', 'gallop', 'stalk', 'idle', 'stare'], one = new Hound(stage) as unknown as Beast, J = one.rig.n, inv = Object.entries(one.rig.index).sort((a, b) => a[1] - b[1]).map(([n]) => n);
for (const [n, c] of Object.entries(beast)) {
  const last = c.hips.length / 3 - 1; let gap = 0; for (let i = 0; i < J * 4; i += 4) gap = Math.max(gap, 1 - Math.abs([0, 1, 2, 3].reduce((s, k) => s + c.rot[i + k] * c.rot[last * J * 4 + i + k], 0)));
  if (LOOPS.includes(n)) { c.loop = true; close(c.rot, c.hips, J); } console.log(`hound ${n}`, `${last + 1} frames, gap before closing ${gap.toFixed(6)}`);
}
{
  const S = one.mesh.scale.x, g = one.mesh.geometry, p = g.getAttribute('position'), nr = g.getAttribute('normal'), t = g.getAttribute('uv'), si = g.getAttribute('skinIndex'), sw = g.getAttribute('skinWeight'), order = one.mesh.skeleton.bones.map((b) => inv.indexOf(b.name));
  const pos: number[] = [], nor: number[] = [], uv: number[] = [], sj: number[] = [], wt: number[] = [], idx: number[][] = [[...g.index!.array], []];
  for (let i = 0; i < p.count; i++) { pos.push(p.getX(i) * S, p.getY(i) * S, p.getZ(i) * S); nor.push(nr.getX(i), nr.getY(i), nr.getZ(i)); uv.push(t.getX(i), 1 - t.getY(i)); for (let k = 0; k < 4; k++) { sj.push(order[si.getComponent(i, k)]); wt.push(sw.getComponent(i, k)); } }
  // Eyes, which shine by themselves, as a second material.
  const head = inv.indexOf('head'), at = [0, 1, 2].map((k) => one.rig.restP[head * 3 + k]);
  for (const e of one.eyes) { const s = new THREE.SphereGeometry(0.017, 10, 8), base = pos.length / 3, q = s.getAttribute('position'), m = s.getAttribute('normal'), u = s.getAttribute('uv'); for (let i = 0; i < q.count; i++) { pos.push(at[0] + (q.getX(i) + e.position.x) * S, at[1] + (q.getY(i) + e.position.y) * S, at[2] + (q.getZ(i) + e.position.z) * S); nor.push(m.getX(i), m.getY(i), m.getZ(i)); uv.push(u.getX(i), u.getY(i)); sj.push(head, 0, 0, 0); wt.push(1, 0, 0, 0); } for (const i of s.index!.array) idx[1].push(base + i); }
  const byName = new Map(one.mesh.skeleton.bones.map((b) => [b.name, b]));
  const list: Joint[] = inv.map((n, i) => ({ name: plain(n), parent: (byName.get(n)!.parent as THREE.Bone).isBone ? plain(byName.get(n)!.parent!.name) : null, p: [...one.rig.restP.slice(i * 3, i * 3 + 3)], q: [0, 0, 0, 1] }));
  people.hound = { height: Math.max(...pos.filter((_, i) => i % 3 === 1)), material: 'hound_hide', second: { material: 'hound_eyes', first: idx[0].length / 3 }, joints: list, vertices: pos.length / 3, position: b64(new Float32Array(pos)), normal: b64(new Float32Array(nor)), uv: b64(new Float32Array(uv)), skinJoint: b64(new Uint16Array(sj)), skinWeight: b64(new Float32Array(wt)), index: b64(new Uint32Array(idx.flat())) };
}
const hunt = Object.fromEntries(Object.entries(beast).map(([n, c]) => [n, { frames: c.hips.length / 3, loop: c.loop, speed: c.speed, rot: b64(c.rot), hips: b64(c.hips) }]));
put(join(TMP, 'characters.json'), JSON.stringify({ people, joints, clips: library, hound: { joints: inv.map(plain), clips: hunt } }));

// --- What the game knows about them, for the animator and the weapons. -----------------------------------------------

/** Fractions of height from the right shoulder, x to the right in Unity. */
const flip = <T,>(v: T): T => (Array.isArray(v) && v.length === 3 && v.every((q) => typeof q === 'number') ? ([r(-v[0]), r(v[1]), r(v[2])] as T) : Array.isArray(v) ? (v.map(flip) as T) : v && typeof v === 'object' ? (Object.fromEntries(Object.entries(v).map(([k, q]) => [k, flip(q)])) as T) : v);
/** Rows of a blow: hand xyz, direction xyz, bend, turn, sink. The turn about +Y changes sign with x. */
const rows = (t: readonly (readonly number[])[]): number[][] => t.map((a) => a.map((v, i) => r(i === 0 || i === 3 || i === 7 ? -v : v)));
const { ONCE } = borrow('apps/client/src/characters/humanoid.ts', 'interface Once {', 'const V = new Float32Array', ['ONCE']) as { ONCE: Record<string, unknown> };
put(`${ART}Characters/motion.json`, `${json({
  version: 1, fps: FPS,
  clips: Object.fromEntries(Object.entries(library).map(([n, c]) => [n, { file: `unity/Reference/Motion/${n}.fbx`, seconds: r((c.frames - 1) / FPS), loop: c.loop, usedByBrowser: !Object.entries(EXTRA).some(([k, e]) => ((e as { as?: string }).as ?? k) === n), gait: c.gait ? { speed: r(c.gait.speed), heading: r(-c.gait.heading), leftOff: r(c.gait.lOff), rightOn: r(c.gait.rOn), rightOff: r(c.gait.rOff) } : undefined, travel: travelled[n] && c.loop ? r(Math.hypot(travelled[n].x, travelled[n].z) / travelled[n].s) : undefined }])),
  hound: Object.fromEntries(Object.entries(hunt).map(([n, c]) => [n, { file: `unity/Reference/Motion/hound_${n}.fbx`, seconds: r((c.frames - 1) / FPS), loop: c.loop, speed: c.speed ? r(c.speed) : undefined }])),
  styles: STYLES, once: ONCE, grips: flip(GRIPS), staff: flip(STAFF), lantern: flip(LANTERN), strikes: Object.fromEntries(Object.entries(STRIKES).map(([w, s]) => [w, Object.fromEntries(Object.entries(s!).map(([k, t]) => [k, rows(t as never)]))])), heave: rows(HEAVE),
}, 3)}\n`);
console.log(Object.keys(library).length, 'clips for people and', Object.keys(hunt).length, 'for the hound');
