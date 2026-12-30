/**
 * Turns raw character exports into game assets.
 *   npm run import-models -- <folder> [prefix]
 * Expects <name>.rig.glb or <name>.low.glb for characters and anim.<clip>.glb for motion.
 * Writes assets/models/<name>.glb with small WebP textures and meshopt geometry, plus
 * assets/models/motion.json, a compact clip library shared by every humanoid.
 */
import { mkdirSync, readdirSync, statSync, writeFileSync } from 'node:fs';
import { basename, join } from 'node:path';
import { NodeIO, type Document } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import { dedup, meshopt, prune, textureCompress } from '@gltf-transform/functions';
import { MeshoptDecoder, MeshoptEncoder } from 'meshoptimizer';
import sharp from 'sharp';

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
await Promise.all(names.map(async (n) => {
  const f = files.includes(`${n}.rig.glb`) ? `${n}.rig.glb` : `${n}.low.glb`, d = await io.read(join(src, f));
  d.getRoot().listAnimations().forEach((a) => a.dispose());
  await d.transform(dedup(), prune({ keepAttributes: false }), textureCompress({ encoder: sharp, targetFormat: 'webp', resize: [1024, 1024], quality: 84, slots: /^(?!metallicRoughness).*$/ }), textureCompress({ encoder: sharp, targetFormat: 'webp', resize: [512, 512], quality: 80, slots: /^metallicRoughness/ }), meshopt({ encoder: MeshoptEncoder, level: 'medium' }));
  await io.write(join(out, `${prefix}${n}.glb`), d);
  console.log(n, validate(d, n), `${(statSync(join(out, `${prefix}${n}.glb`)).size / 1024).toFixed(0)} KB`);
}));

// Clips: rotations as 16-bit quaternions, and hip travel in units of hip height, sampled at 30 Hz.
interface Clip { frames: number; tracks: Record<string, string>; hips: string; hipHeight: number }
const lib: Record<string, Clip> = {};
await Promise.all(files.filter((f) => /^anim\.\w+\.glb$/.test(f)).map(async (f) => {
  const d = await io.read(join(src, f)), a = d.getRoot().listAnimations()[0], name = basename(f).split('.')[1];
  let dur = 0; for (const s of a.listSamplers()) { const t = s.getInput()!.getArray()!; dur = Math.max(dur, t[t.length - 1]); }
  const frames = Math.max(2, Math.round(dur * 30) + 1), clip: Clip = { frames, tracks: {}, hips: '', hipHeight: 1 };
  for (const c of a.listChannels()) {
    const node = c.getTargetNode()!, s = c.getSampler()!, T = s.getInput()!.getArray()!, V = s.getOutput()!, path = c.getTargetPath(), jn = node.getName();
    const at = (t: number): number[] => { let i = 0; while (i < T.length - 2 && T[i + 1] < t) i++; const k = T.length < 2 ? 0 : Math.min(1, Math.max(0, (t - T[i]) / (T[i + 1] - T[i] || 1))), p = V.getElement(i, []), q = V.getElement(Math.min(i + 1, T.length - 1), []); if (path === 'rotation' && p[0] * q[0] + p[1] * q[1] + p[2] * q[2] + p[3] * q[3] < 0) for (let z = 0; z < 4; z++) (q as number[])[z] *= -1; const o = (p as number[]).map((v: number, z: number) => v + ((q as number[])[z] - v) * k); if (path === 'rotation') { const l = Math.hypot(...o); return o.map((v) => v / l); } return o; };
    if (path === 'rotation') { const q = new Int16Array(frames * 4); for (let i = 0; i < frames; i++) at(i / 30).forEach((v, z) => { q[i * 4 + z] = Math.round(v * 32767); }); clip.tracks[jn] = Buffer.from(q.buffer).toString('base64'); }
    else if (path === 'translation' && /hips/i.test(jn)) { const p = new Float32Array(frames * 3), h = Math.abs(at(0)[1]) || 1; for (let i = 0; i < frames; i++) p.set(at(i / 30).map((v) => v / h), i * 3); clip.hips = Buffer.from(p.buffer).toString('base64'); clip.hipHeight = h; }
  }
  lib[name] = clip;
}));
if (!Object.keys(lib).length) process.exit(0); // A folder of props has no motion.
const sorted = Object.fromEntries(Object.entries(lib).sort(([a], [b]) => a.localeCompare(b)));
writeFileSync(join(out, 'motion.json'), JSON.stringify({ version: 1, fps: 30, clips: sorted }));
console.log('motion', Object.entries(sorted).map(([k, c]) => `${k}:${(c.frames / 30).toFixed(1)}s`).join(' '), `${(statSync(join(out, 'motion.json')).size / 1024).toFixed(0)} KB`);
const first = await io.read(join(src, `${names.find((n) => files.includes(`${n}.rig.glb`))}.rig.glb`));
console.log('joints', first.getRoot().listSkins()[0]?.listJoints().map((j) => `${j.getName()}(${j.getTranslation().map((v) => v.toFixed(2))})`).join(' '));
