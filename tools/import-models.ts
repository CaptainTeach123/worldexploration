/**
 * Turns raw character exports into game assets.
 *   npm run import-models -- <folder> [prefix]
 * Expects <name>.rig.glb or <name>.low.glb for characters and anim.<clip>.glb for motion.
 * Writes assets/models/<name>.glb with small WebP textures and meshopt geometry, plus
 * assets/models/motion.json, a compact clip library shared by every humanoid. The table CUTS below
 * selects the part of each clip that the game uses, and motion.json holds only the clips given.
 */
import { mkdirSync, readdirSync, statSync, writeFileSync } from 'node:fs';
import { basename, join } from 'node:path';
import { NodeIO, type Document } from '@gltf-transform/core';
import * as THREE from 'three';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import { dedup, meshopt, prune, textureCompress } from '@gltf-transform/functions';
import { MeshoptDecoder, MeshoptEncoder } from 'meshoptimizer';
import sharp from 'sharp';
import { encodeClip, footTracks, measureStride, type Gait, type JointDef, type MotionFile } from '../packages/engine/src/animation/clip';

const src = process.argv[2], prefix = process.argv[3] ?? '', out = new URL('../assets/models/', import.meta.url).pathname;
if (!src) throw new Error('Usage: npm run import-models -- <folder> [prefix]');
mkdirSync(out, { recursive: true });
await MeshoptEncoder.ready; await MeshoptDecoder.ready;
const io = new NodeIO().registerExtensions(ALL_EXTENSIONS).registerDependencies({ 'meshopt.encoder': MeshoptEncoder, 'meshopt.decoder': MeshoptDecoder });
const files = readdirSync(src), names = [...new Set(files.filter((f) => /^[a-z]+\.(rig|low)\.glb$/.test(f)).map((f) => f.split('.')[0]))];

const validate = (d: Document, name: string): string => {
  let tris = 0; for (const m of d.getRoot().listMeshes()) for (const p of m.listPrimitives()) tris += (p.getIndices()?.getCount() ?? 0) / 3;
  const joints = d.getRoot().listSkins()[0]?.listJoints().length ?? 0;
  if (tris > 25000) throw new Error(`${name}: ${tris} triangles is over budget`);
  return `${tris} tris, ${joints} joints, materials ${d.getRoot().listMaterials().length}`;
};
/**
 * Cloth that hangs over both legs. An automatic rig gives each half of a skirt to one leg, so that a step tears
 * one thin column of triangles across the gap. Here the share of each leg changes evenly from side to side
 * instead. `hem` is the lowest height that belongs to cloth, and `leg` is how close to a bone counts as flesh.
 */
interface Gown { hem: number; leg: number; soft: number; wide: number }
const GOWNS: Record<string, Gown> = { townswoman: { hem: 0.03, leg: 0.06, soft: 0.02, wide: 0.2 }, hunter: { hem: 0.5, leg: 0.07, soft: 0.07, wide: 0.17 }, soldier: { hem: 0.45, leg: 0.075, soft: 0.07, wide: 0.19 }, merchant: { hem: 0.5, leg: 0.075, soft: 0.07, wide: 0.18 }, farmer: { hem: 0.42, leg: 0.075, soft: 0.07, wide: 0.19 }, cook: { hem: 0.3, leg: 0.075, soft: 0.04, wide: 0.22 } };
function drape(d: Document, g: Gown): number {
  const skin = d.getRoot().listSkins()[0], joints = skin.listJoints(), names = joints.map((j) => j.getName()), world = joints.map((j) => new THREE.Matrix4().fromArray(j.getWorldMatrix())), ibm = skin.getInverseBindMatrices()!, bind = joints.map((_, i) => world[i].clone().multiply(new THREE.Matrix4().fromArray(ibm.getElement(i, []) as unknown as number[])));
  const at = (n: string): THREE.Vector3 => new THREE.Vector3().setFromMatrixPosition(world[names.indexOf(n)]), J = (n: string): number => names.indexOf(n), hip = at('Hips').y, bones = ['Left', 'Right'].flatMap((s) => [[at(`${s}UpLeg`), at(`${s}Leg`)], [at(`${s}Leg`), at(`${s}Foot`)], [at(`${s}Foot`), at(`${s}ToeBase`)], [at(`${s}ToeBase`), at(`${s}ToeBase`).add(new THREE.Vector3(0, 0, 0.09))]]).map(([a, b]) => new THREE.Line3(a, b)), mid = at('Hips').x, dir = Math.sign(at('LeftUpLeg').x - mid); let count = 0;
  for (const m of d.getRoot().listMeshes()) for (const p of m.listPrimitives()) {
    const P = p.getAttribute('POSITION')!, A = p.getAttribute('JOINTS_0')!, W = p.getAttribute('WEIGHTS_0')!, v = new THREE.Vector3(), q = new THREE.Vector3(), o = new THREE.Vector3();
    for (let i = 0; i < P.getCount(); i++) {
      const a = A.getElement(i, []) as number[], w = W.getElement(i, []) as number[]; q.fromArray(P.getElement(i, []) as number[]); v.set(0, 0, 0); a.forEach((j, k) => { if (w[k]) v.addScaledVector(o.copy(q).applyMatrix4(bind[j]), w[k]); });
      if (v.y < g.hem || v.y > hip) continue;
      const all = new Map<string, number>(); a.forEach((j, k) => { if (w[k]) all.set(names[j], (all.get(names[j]) ?? 0) + w[k]); });
      const near = Math.min(...bones.map((b) => b.closestPointToPoint(v, true, o).distanceTo(v)));
      // Feet and shins keep their own bone. Near the edge of them the change is gradual.
      const k = THREE.MathUtils.smoothstep(near, g.leg, g.leg + g.soft) * THREE.MathUtils.smoothstep(v.y, g.hem, g.hem + 0.04); if (k <= 0) continue;
      const get = (n: string): number => all.get(n) ?? 0, up = get('LeftUpLeg') + get('RightUpLeg'), low = ['Leg', 'Foot', 'ToeBase'].reduce((s, n) => s + get(`Left${n}`) + get(`Right${n}`), 0); if (up + low < 0.02) continue;
      const u = Math.max(-1, Math.min(1, ((v.x - mid) * dir) / g.wide)), left = 0.5 + 0.5 * u * (1.5 - 0.5 * u * u), next = new Map<string, number>();
      for (const [n, x] of all) if (!/Leg|Foot|ToeBase/.test(n)) next.set(n, x); else next.set(n, x * (1 - k));
      for (const [n, x] of [['LeftUpLeg', up * left], ['RightUpLeg', up * (1 - left)], ['LeftLeg', low * left], ['RightLeg', low * (1 - left)]] as const) next.set(n, (next.get(n) ?? 0) + x * k);
      const top = [...next].sort((x, y) => y[1] - x[1]).slice(0, 4), sum = top.reduce((s, x) => s + x[1], 0); while (top.length < 4) top.push([names[0], 0]);
      A.setElement(i, top.map(([n]) => J(n))); W.setElement(i, top.map(([, x]) => x / sum)); count++;
    }
  }
  return count;
}
await Promise.all(names.map(async (n) => {
  const f = files.includes(`${n}.rig.glb`) ? `${n}.rig.glb` : `${n}.low.glb`, d = await io.read(join(src, f));
  d.getRoot().listAnimations().forEach((a) => a.dispose());
  if (GOWNS[n]) console.log(n, 'draped', drape(d, GOWNS[n]), 'vertices');
  await d.transform(dedup(), prune({ keepAttributes: false }), textureCompress({ encoder: sharp, targetFormat: 'webp', resize: [1024, 1024], quality: 84, slots: /^(?!metallicRoughness).*$/ }), textureCompress({ encoder: sharp, targetFormat: 'webp', resize: [512, 512], quality: 80, slots: /^metallicRoughness/ }), meshopt({ encoder: MeshoptEncoder, level: 'medium' }));
  await io.write(join(out, `${prefix}${n}.glb`), d);
  console.log(n, validate(d, n), `${(statSync(join(out, `${prefix}${n}.glb`)).size / 1024).toFixed(0)} KB`);
}));

// Clips. Each is cut to its useful part, sampled no faster than it needs, and measured here so that the game does no analysis.
interface Cut { /** Name in the library, when it differs from the file. */ as?: string; from?: number; to?: number; fps?: number; /** Closes on itself. */ loop?: boolean; /** Exactly one gait cycle that starts when the left foot lands. */ gait?: boolean; /** Which left step to begin on, in a clip of several. */ pick?: number; reverse?: boolean; /** Drops all sideways travel of the hips, where a straight line does not fit it. */ inPlace?: boolean }
const CUTS: Record<string, Cut> = {
  stand4: { as: 'stand', loop: true, fps: 10 }, stand3: { as: 'stand2', loop: true, fps: 8 }, ready: { loop: true, fps: 10 }, talk: { loop: true, fps: 12 }, talk3: { as: 'talk2', loop: true, fps: 12 },
  walk: { gait: true, pick: 0 }, walkw: { gait: true }, stride: { gait: true }, jog2: { as: 'jog', gait: true }, fast2: { as: 'sprint', gait: true }, crouch: { gait: true }, guardf: { gait: true, fps: 20 }, guardb: { gait: true, fps: 20 }, mummy: { gait: true, fps: 20 }, orc: { gait: true, fps: 20 },
  lslash: { from: 8, to: 40 }, block: { from: 14, to: 36, fps: 15 }, roll: { from: 4, to: 50, inPlace: true }, hit: { from: 0, to: 34, fps: 20, inPlace: true }, fall: { from: 15, to: 112, fps: 15, inPlace: true }, kneel: { from: 0, to: 50, fps: 15, reverse: true },
};
const clips: MotionFile['clips'] = {}; let joints: string[] = [];
for (const f of files.filter((f) => /^anim\.\w+\.glb$/.test(f)).sort()) {
  const name = basename(f).split('.')[1], cut = CUTS[name];
  if (!cut) { console.log('no cut for', name, '- skipped'); continue; }
  const d = await io.read(join(src, f)), a = d.getRoot().listAnimations()[0], defs = skeletonOf(d);
  joints = defs.map((j) => j.name); const rest = defs[0].pos[1];
  let t0 = Infinity, t1 = 0; for (const s of a.listSamplers()) { const t = s.getInput()!.getArray()!; t0 = Math.min(t0, t[0]); t1 = Math.max(t1, t[t.length - 1]); }
  // Resample at 30 Hz: one quaternion for each joint, and the hips in units of their height at rest.
  const n = Math.max(2, Math.round((t1 - t0) * 30) + 1), J = joints.length; let rot = new Float32Array(n * J * 4), hips = new Float32Array(n * 3);
  for (let i = 0; i < n * J; i++) { const r = defs[i % J].rot; rot.set(r, i * 4); }
  for (let i = 0; i < n; i++) hips[i * 3 + 1] = 1;
  for (const c of a.listChannels()) {
    const s = c.getSampler()!, T = s.getInput()!.getArray()!, V = s.getOutput()!, path = c.getTargetPath(), j = joints.indexOf(c.getTargetNode()!.getName());
    if (j < 0 || (path === 'translation' && j !== 0) || path === 'scale') continue;
    const at = (t: number): number[] => { let i = 0; while (i < T.length - 2 && T[i + 1] < t) i++; const k = T.length < 2 ? 0 : Math.min(1, Math.max(0, (t - T[i]) / (T[i + 1] - T[i] || 1))), p = V.getElement(i, []) as number[], q = V.getElement(Math.min(i + 1, T.length - 1), []) as number[], sg = path === 'rotation' && p.reduce((x, v, z) => x + v * q[z], 0) < 0 ? -1 : 1, o = p.map((v, z) => v + (q[z] * sg - v) * k), l = path === 'rotation' ? Math.hypot(...o) : 1; return o.map((v) => v / l); };
    for (let i = 0; i < n; i++) { const v = at(t0 + i / 30); if (path === 'rotation') rot.set(v, (i * J + j) * 4); else hips.set(v.map((q) => (q * 0.01) / rest), i * 3); }
  }
  // Remove travel, so that the simulation alone moves the character.
  const dx = hips[(n - 1) * 3] - hips[0], dz = hips[n * 3 - 1] - hips[2], x0 = hips[0], z0 = hips[2], travel = Math.hypot(dx, dz) > 0.6;
  for (let i = 0; i < n; i++) { const k = travel ? i / (n - 1) : 0; hips[i * 3] -= x0 + dx * k; hips[i * 3 + 2] -= z0 + dz * k; if (cut.inPlace) hips[i * 3] = hips[i * 3 + 2] = 0; }
  const rows = (idx: number[]): void => { const r = new Float32Array(idx.length * J * 4), h = new Float32Array(idx.length * 3); idx.forEach((i, o) => { r.set(rot.subarray(i * J * 4, (i + 1) * J * 4), o * J * 4); h.set(hips.subarray(i * 3, i * 3 + 3), o * 3); }); rot = r; hips = h; };
  let gait: Gait | null = null;
  if (cut.gait) {
    const tracks = footTracks(defs, rot, hips, 30), all = measureStride(tracks.left, tracks.right, 30, true, false, cut.pick), len = all.cycle, from = all.start;
    rows([...Array(len + 1).keys()].map((i) => (from + i < n ? from + i : (from + i) % (n - 1))));
    close(rot, hips, J);
    const t2 = footTracks(defs, rot, hips, 30); gait = measureStride(t2.left, t2.right, 30, true, true);
  } else { const from = cut.from ?? 0, to = Math.min(n - 1, cut.to ?? n - 1); rows([...Array(to - from + 1).keys()].map((i) => (cut.reverse ? to - i : from + i))); if (cut.loop) close(rot, hips, J); }
  clips[cut.as ?? name] = encodeClip(rot, hips, J, 30, cut.fps ?? 30, !!(cut.loop || cut.gait), gait);
}
/** Spread the gap between the last frame and the first over the clip, so that it loops without a jump. */
function close(rot: Float32Array, hips: Float32Array, J: number): void {
  const n = hips.length / 3, W = Math.min(n - 1, Math.max(6, Math.round(n * 0.35)));
  for (let i = n - W; i < n; i++) {
    const u = (i - (n - 1 - W)) / W, k = u * u * (3 - 2 * u);
    for (let c = 0; c < 3; c++) hips[i * 3 + c] += (hips[c] - hips[(n - 1) * 3 + c]) * (i === n - 1 ? 1 : k);
    for (let j = 0; j < J; j++) {
      const a = rot.slice(j * 4, j * 4 + 4), e = rot.slice(((n - 1) * J + j) * 4, ((n - 1) * J + j) * 4 + 4), o = (i * J + j) * 4;
      if (i === n - 1) { rot.set(a, o); continue; }
      const s = a[0] * e[0] + a[1] * e[1] + a[2] * e[2] + a[3] * e[3] < 0 ? -1 : 1; let l = 0;
      for (let c = 0; c < 4; c++) { rot[o + c] += (a[c] * s - e[c]) * k * (rot[o] * e[0] + rot[o + 1] * e[1] + rot[o + 2] * e[2] + rot[o + 3] * e[3] < 0 ? -1 : 1); } for (let c = 0; c < 4; c++) l += rot[o + c] ** 2; l = Math.sqrt(l); for (let c = 0; c < 4; c++) rot[o + c] /= l;
    }
  }
}
if (!Object.keys(clips).length) process.exit(0); // A folder of props has no motion.
writeFileSync(join(out, 'motion.json'), JSON.stringify({ version: 2, joints, clips } satisfies MotionFile));
for (const [k, c] of Object.entries(clips)) console.log(k.padEnd(10), `${c.n}f@${c.fps}`, c.gait ? `stride ${c.gait.speed.toFixed(3)} heading ${c.gait.heading.toFixed(2)} L 0-${c.gait.lOff.toFixed(2)} R ${c.gait.rOn.toFixed(2)}-${c.gait.rOff.toFixed(2)}` : '');
console.log('motion', `${(statSync(join(out, 'motion.json')).size / 1024).toFixed(0)} KB`);

/** Joint hierarchy of an export, hips first and parents before children, in metres. */
function skeletonOf(d: Document): JointDef[] {
  const defs: JointDef[] = [], nodes = d.getRoot().listNodes(), hips = nodes.find((n) => n.getName() === 'Hips')!;
  const go = (n: (typeof nodes)[number], parent: number): void => { if (/^head_?(end|front)$/i.test(n.getName()) || n.getMesh()) return; const i = defs.length; defs.push({ name: n.getName(), parent, pos: n.getTranslation().map((v) => v * 0.01) as [number, number, number], rot: n.getRotation() as [number, number, number, number] }); n.listChildren().forEach((c) => go(c, i)); };
  go(hips, -1);
  return defs;
}
