import type { MeshBuilder } from '@nocturne/engine/renderer/meshBuilder';
import { makeRng, noise2, range, type Rng } from '@tln/shared/math';
import type { Placement } from '@tln/game/world/types';
import { archPath, gableRoof, hood, mourner, parapet, pinnacle, rect, shift } from './gothic';
import { buildChurch } from './church';
import { barrel, buildForge, buildHouse, lanternHead, wallLantern } from './house';

function crenels(b: MeshBuilder, x0: number, x1: number, y: number, z: number): void {
  const n = Math.max(1, Math.round((x1 - x0) / 1.7)), s = (x1 - x0) / n;
  b.mat('ashlar').box((x0 + x1) / 2, y, z, x1 - x0, 0.9, 0.5);
  for (let i = 0; i < n; i++) b.box(x0 + (i + 0.5) * s, y + 0.9, z, s * 0.58, 0.95, 0.52, 0.05);
}
function boulder(b: MeshBuilder, x: number, y: number, z: number, s: number, seed: number, mat = 'rock', squash = 0.72): void {
  const prof: [number, number][] = [[0.55, -0.35], [0.95, -0.05], [1, 0.25], [0.78, 0.62], [0.42, 0.86], [0, 0.92]];
  b.push().move(x, y, z).scale(s, s * squash, s); b.mat(mat);
  const rows = prof.map(([r, h], i) => ({ path: [0, h, 0] as [number, number, number], r, i }));
  b.tube(rows.map((q) => q.path), rows.map((q) => Math.max(q.r, 0.001)), 11, { lump: (i, k) => 0.72 + 0.55 * noise2(k * 0.62 + seed % 97, i * 0.8, seed) }); b.pop();
}
function wheel(b: MeshBuilder, x: number, y: number, z: number, R: number): void {
  b.push().move(x, y, z).rotZ(Math.PI / 2); b.mat('timber', 0.7); const n = 14;
  for (let i = 0; i < n; i++) { const a = (i / n) * 6.2832, c = ((i + 1) / n) * 6.2832; b.beam([Math.cos(a) * R, 0, Math.sin(a) * R], [Math.cos(c) * R, 0, Math.sin(c) * R], 0.1, 0.09); if (i % 2) b.beam([0, 0, 0], [Math.cos(a) * R, 0, Math.sin(a) * R], 0.05); }
  b.mat('iron').lathe(0, 0, [[0.11, -0.12], [0.11, 0.12]], 8); b.pop();
}
function crate(b: MeshBuilder, x: number, y: number, z: number, s: number, yaw: number): void {
  b.push().move(x, y, z).rotY(yaw); b.mat('timber', 0.85).box(0, 0, 0, s, s, s); b.mat('timber', 0.62); for (const q of [-1, 1]) for (const p of [-1, 1]) { b.box((q * s) / 2, 0, (p * s) / 2, 0.08, s + 0.02, 0.08); b.box(0, q > 0 ? s - 0.08 : 0, (p * s) / 2, s, 0.08, 0.05); b.box((p * s) / 2, q > 0 ? s - 0.08 : 0, 0, 0.05, 0.08, s); } b.pop();
}

type Build = (b: MeshBuilder, r: Rng, pl: Placement) => void;
const KIT: Record<string, Build> = {
  church: (b, _r, pl) => buildChurch(b, pl), house: (b, _r, pl) => buildHouse(b, pl), forge: (b, _r, pl) => buildForge(b, pl),
  lamp: (b) => {
    b.mat('ashlar', 0.8).lathe(0, 0, [[0.34, -0.1], [0.34, 0.16], [0.2, 0.3]], 8, false); b.mat('iron').lathe(0, 0, [[0.15, 0.28], [0.1, 0.42], [0.13, 0.55], [0.06, 0.66], [0.045, 2.1], [0.085, 2.16], [0.085, 2.24], [0.04, 2.3], [0.035, 3.25], [0.1, 3.32], [0.05, 3.42]], 8);
    for (let q = 0; q < 4; q++) { const a = (q * Math.PI) / 2; b.tube([[Math.cos(a) * 0.04, 2.95, Math.sin(a) * 0.04], [Math.cos(a) * 0.2, 3.05, Math.sin(a) * 0.2], [Math.cos(a) * 0.21, 3.28, Math.sin(a) * 0.21], [Math.cos(a) * 0.1, 3.42, Math.sin(a) * 0.1]], [0.016, 0.018, 0.018, 0.012], 5); }
    lanternHead(b, 0, 3.42, 0, 1.45); b.mat('iron').lathe(0, 0, [[0.05, 4.4], [0.09, 4.5], [0.02, 4.58], [0, 4.85]], 6);
  },
  torch: (b) => { b.mat('timber', 0.6).tube([[0, -0.2, 0], [0.02, 1, 0], [0, 1.9, 0.03]], [0.05, 0.045, 0.05], 6); b.mat('iron').lathe(0, 0.03, [[0.07, 1.8], [0.13, 2.02]], 7); },
  brazier: (b, r) => { b.mat('iron').lathe(0, 0, [[0.09, 0.62], [0.36, 0.8], [0.46, 1.08], [0.48, 1.1], [0.42, 1.08], [0.3, 0.98], [0, 0.95]], 10); for (let i = 0; i < 3; i++) { const a = i * 2.094; b.tube([[Math.sin(a) * 0.45, 0, Math.cos(a) * 0.45], [Math.sin(a) * 0.12, 0.45, Math.cos(a) * 0.12], [Math.sin(a) * 0.34, 0.85, Math.cos(a) * 0.34]], [0.035, 0.03, 0.03], 5); } b.mat('ember'); for (let i = 0; i < 18; i++) b.box((r() - 0.5) * 0.6, 0.98, (r() - 0.5) * 0.6, 0.13, 0.12, 0.13, 0.03); },
  monument: (b) => {
    b.grimeBase = 0; b.mat('ashlar', 0.9); [[2.6, 0.32], [2.15, 0.32], [1.7, 0.32]].forEach(([R, h], i) => b.lathe(0, 0, [[R, i * 0.32], [R, i * 0.32 + h - 0.05], [R - 0.05, i * 0.32 + h], [0, i * 0.32 + h]], 8, false));
    b.box(0, 0.96, 0, 1.7, 1.9, 1.7, 0.1).box(0, 0.96, 0, 2, 0.3, 2, 0.08).box(0, 2.75, 0, 2.05, 0.25, 2.05, 0.08); for (let q = 0; q < 4; q++) { b.push().rotY((q * Math.PI) / 2); b.moulding(shift(archPath(1.05, 1.25, 1), 0, 1.35), -0.1, 0.85, 0.98); b.pop(); pinnacle(b, q % 2 ? 0.88 : -0.88, 2.95, q > 1 ? 0.88 : -0.88, 0.3, 1.9); }
    mourner(b, 0, 3, 0, 2.1, 0); b.grimeBase = null;
  },
  well: (b) => {
    b.mat('rubble', 0.9).lathe(0, 0, [[1.12, -0.2], [1.1, 0.82]], 12, false); b.mat('ashlar').lathe(0, 0, [[1.2, 0.8], [1.2, 0.95], [0.82, 0.95], [0.82, 0.3]], 12, false); b.mat('dark').lathe(0, 0, [[0.85, 0.35], [0, 0.35]], 12); b.mat('timber', 0.65); for (const s of [-1, 1]) b.box(s * 1.02, 0.6, 0, 0.16, 1.9, 0.16, 0.02); b.push().rotZ(Math.PI / 2).lathe(2.12, 0, [[0.09, -1.05], [0.09, 1.05]], 8).pop(); b.push().rotY(Math.PI / 2); gableRoof(b, 1.9, 2.5, 2.45, 0.95, 0.15); b.pop(); b.mat('iron').box(0, 1.1, 0, 0.02, 1, 0.02); b.mat('timber', 0.7).lathe(0, 0, [[0.14, 0.92], [0.17, 1.2]], 8);
  },
  stall: (b, r) => {
    b.mat('timber', 0.75).box(0, 0.8, 0, 3, 0.09, 1.2, 0.02).box(0, 0.35, 0, 2.7, 0.06, 0.9); for (const x of [-1.4, 1.4]) for (const z of [-0.55, 0.55]) b.box(x, 0, z, 0.1, z < 0 ? 2.65 : 2.2, 0.1); const c: [number, number, number] = r() < 0.5 ? [0.42, 0.12, 0.09] : [0.2, 0.24, 0.15];
    b.mat('cloth').tint(...c); const N = 8; for (let i = 0; i < N; i++) { const x0 = -1.65 + (i * 3.3) / N, x1 = x0 + 3.3 / N, s0 = Math.sin((i / N) * Math.PI) * 0.14, s1 = Math.sin(((i + 1) / N) * Math.PI) * 0.14; b.tint(...(i % 2 ? c : ([0.62, 0.55, 0.42] as [number, number, number]))); b.quad([x0, 2.2 - s0, 0.95], [x1, 2.2 - s1, 0.95], [x1, 2.7 - s1, -0.7], [x0, 2.7 - s0, -0.7]); b.quad([x0, 1.95 - s0, 0.96], [x1, 1.95 - s1, 0.96], [x1, 2.2 - s1, 0.95], [x0, 2.2 - s0, 0.95]); }
    for (let i = 0; i < 3; i++) { b.push().move(-1 + i, 0.89, 0.05); b.mat('timber', 0.55).box(0, 0, 0, 0.75, 0.16, 0.65); const t: [number, number, number][] = [[0.5, 0.13, 0.07], [0.5, 0.36, 0.12], [0.24, 0.33, 0.12], [0.55, 0.45, 0.28]], q = t[Math.floor(r() * 4)]; b.mat('cloth').tint(...q); for (let k = 0; k < 14; k++) { const s = 0.07 + r() * 0.02; b.lathe((r() - 0.5) * 0.6, (r() - 0.5) * 0.5, [[0, 0.12], [s, 0.19], [s * 0.8, 0.25], [0, 0.28]], 6); } b.pop(); }
  },
  barrel: (b, r) => { barrel(b, 0, 0, 0, 1); if (r() < 0.6) barrel(b, 0.75, 0.2, 0, 0.85); if (r() < 0.4) barrel(b, 0.3, 0.72, 0, 0.92); },
  crates: (b, r) => { crate(b, 0, 0, 0, 0.85, 0.1); crate(b, 0.78, 0, 0.25, 0.6, 0.6); if (r() < 0.7) crate(b, 0.05, 0.85, 0.02, 0.58, 0.5); b.mat('cloth').tint(0.42, 0.34, 0.22); b.push().move(-0.72, 0, 0.35); b.tube([[0, 0, 0], [0, 0.22, 0], [0.02, 0.5, 0], [0, 0.62, 0], [0, 0.72, 0.03]], [0.28, 0.36, 0.27, 0.1, 0.15], 9, { cap: true, lump: (i, k) => 0.9 + 0.2 * r() + (i + k) * 0 }); b.pop(); },
  wagon: (b, r, pl) => {
    const br = !!pl.p?.broken; b.push(); if (br) b.move(0, -0.28, 0).rotZ(0.24).rotX(-0.06); b.mat('timber', 0.72).box(0, 0.75, 0, 1.7, 0.1, 3.4); for (const s of [-1, 1]) for (let k = 0; k < 3; k++) { if (br && r() < 0.25) continue; b.box(s * 0.84, 0.86 + k * 0.24, 0, 0.05, 0.2, 3.4); } for (const s of [-1, 1]) for (const z of [-1.6, 0, 1.6]) b.box(s * 0.89, 0.62, z, 0.08, 1.1, 0.1); b.box(0, 0.5, 1.1, 1.8, 0.13, 0.14).box(0, 0.5, -1.1, 1.8, 0.13, 0.14); for (const s of [-1, 1]) for (const z of [1.1, -1.1]) if (!(br && s < 0 && z > 0)) wheel(b, s * 1.02, 0.55, z, 0.55); b.beam([-0.4, 0.55, 1.6], [-0.35, 0.18, 3.5], 0.08).beam([0.4, 0.55, 1.6], [0.35, 0.18, 3.5], 0.08);
    b.mat('timber', 0.6); for (const z of [-1.5, -0.5, 0.5, 1.5]) { if (br && z > 0) continue; const pts = Array.from({ length: 9 }, (_, i) => { const a = (i / 8) * Math.PI; return [Math.cos(a) * 0.86, 1.45 + Math.sin(a) * 1.0, z] as [number, number, number]; }); b.tube(pts, pts.map(() => 0.025), 4); }
    if (br) { b.mat('cloth').tint(0.42, 0.38, 0.3); for (let i = 0; i < 6; i++) { const a = (i / 8) * Math.PI, c = ((i + 1) / 8) * Math.PI, z1 = 0.1 - r() * 1.1; b.quad([Math.cos(a) * 0.88, 1.45 + Math.sin(a) * 1.02, z1], [Math.cos(a) * 0.88, 1.45 + Math.sin(a) * 1.02, -1.6], [Math.cos(c) * 0.88, 1.45 + Math.sin(c) * 1.02, -1.6], [Math.cos(c) * 0.88, 1.45 + Math.sin(c) * 1.02, 0.1 - r() * 1.1]); } } b.pop();
    if (br) { b.push().move(-1.75, 0.07, 1.6).rotZ(1.45); wheel(b, 0, 0, 0, 0.55); b.pop(); for (let i = 0; i < 4; i++) { b.push().move(range(r, -2.4, 2.4), 0, range(r, -2, 3)).rotY(r() * 6); b.mat('timber', 0.7).box(0, 0, 0, 0.18, 0.05, 1.4); b.pop(); } }
  },
  /** Pennants and small lanterns strung between buildings. */
  garland: (b, r, pl) => {
    const L = pl.p!.len, h = pl.p!.h ?? 6.4, sag = L * 0.09, y = (t: number): number => h - Math.sin(t * Math.PI) * sag, N = 14, lamps = pl.p!.lamps ?? 3, C: [number, number, number][] = [[0.75, 0.07, 0.05], [0.85, 0.52, 0.08], [0.08, 0.32, 0.42], [0.85, 0.78, 0.62], [0.12, 0.36, 0.14]];
    b.mat('iron', 0.5).tube(Array.from({ length: N + 1 }, (_, i) => [(i / N - 0.5) * L, y(i / N), 0] as [number, number, number]), Array(N + 1).fill(0.012) as number[], 4);
    const n = Math.round(L / 0.42); for (let i = 0; i < n; i++) { const t = (i + 0.5) / n, x = (t - 0.5) * L, w = 0.15, a = (r() - 0.5) * 0.35; b.mat('cloth').tint(...C[i % C.length]).poly([[x - w, y(t), 0], [x + a * 0.3, y(t) - 0.42, a], [x + w, y(t), 0]]); }
    for (let i = 0; i < lamps; i++) { const t = (i + 1) / (lamps + 1), x = (t - 0.5) * L; b.mat('iron').box(x, y(t) - 0.5, 0, 0.015, 0.5, 0.015); lanternHead(b, x, y(t) - 1.05, 0, 0.85); }
  },
  laundry: (b, r, pl) => {
    const L = pl.p!.len, h = 5.2; b.mat('iron', 0.5).beam([-L / 2, h, 0], [L / 2, h - 0.2, 0], 0.012); const C: [number, number, number][] = [[0.9, 0.85, 0.74], [0.55, 0.16, 0.1], [0.2, 0.3, 0.4], [0.72, 0.6, 0.38]];
    for (let x = -L / 2 + 0.7; x < L / 2 - 0.8;) { const w = range(r, 0.55, 1.1), d = range(r, 0.6, 1.25), c = C[Math.floor(r() * 4)]; for (let i = 0; i < 3; i++) for (let k = 0; k < 3; k++) { const f = (u: number, v: number): [number, number, number] => [x + u * w, h - 0.1 - v * d, Math.sin(u * 7 + v * 3) * 0.07 * v]; b.mat('cloth').tint(...c).quad(f(i / 3, (k + 1) / 3), f((i + 1) / 3, (k + 1) / 3), f((i + 1) / 3, k / 3), f(i / 3, k / 3)); } x += w + range(r, 0.1, 0.5); }
  },
  planter: (b, r) => { b.mat('ashlar', 0.95).box(0, 0, 0, 0.95, 0.52, 0.5, 0.05).box(0, 0.46, 0, 1.05, 0.1, 0.6, 0.03); const c = ([[0.95, 0.1, 0.06], [0.95, 0.6, 0.1], [0.9, 0.85, 0.85]] as [number, number, number][])[Math.floor(r() * 3)]; for (let i = 0; i < 16; i++) b.mat('leaf_ivy', range(r, 0.7, 1.15)).card((r() - 0.5) * 0.8, 0.5, (r() - 0.5) * 0.3, 0.5, 0.55, r() * 6.3, (r() - 0.5) * 1.1, [0, 0, 0], 0, 0.4); for (let i = 0; i < 22; i++) { const x = (r() - 0.5) * 0.95, z = (r() - 0.5) * 0.5, y = 0.75 + r() * 0.3, s = 0.05; b.mat('cloth').tint(...c).lathe(x, z, [[0, y - s], [s, y], [0, y + s]], 5); } },
  woodpile: (b, r) => { for (let k = 0; k < 6; k++) for (let i = 0; i < 9 - (k % 2); i++) { const R = range(r, 0.07, 0.095), x = -0.76 + i * 0.19 + (k % 2) * 0.095, y = 0.09 + k * 0.16; b.push().move(x, y, 0).rotX(Math.PI / 2); b.mat('bark', range(r, 0.7, 1)).lathe(0, 0, [[R, -0.24], [R, 0.24]], 7); b.mat('timber', range(r, 1.3, 1.8)).lathe(0, 0, [[R, 0.24], [0, 0.242]], 7, false); b.pop(); } b.mat('timber', 0.7); for (const s of [-1, 1]) b.box(s * 0.92, 0, 0, 0.09, 1.15, 0.45); },
  sacks: (b, r) => { for (const [x, z, y, s] of [[-0.35, 0, 0, 1], [0.32, 0.05, 0, 0.92], [0, 0.02, 0.5, 0.85]]) { const c = range(r, 0.8, 1.15); b.mat('cloth').tint(0.62 * c, 0.5 * c, 0.32 * c).tube([[x, y, z], [x, y + 0.2 * s, z], [x + 0.02, y + 0.46 * s, z], [x, y + 0.6 * s, z], [x, y + 0.7 * s, z + 0.03]], [0.24 * s, 0.34 * s, 0.26 * s, 0.09 * s, 0.14 * s], 9, { cap: true, lump: (i, k) => 0.9 + 0.2 * noise2(k, i, 5) }); } },
  /** Patterned paving around the fountain. */
  plaza: (b) => {
    const ring = (r0: number, r1: number, n: number, mat: string, shade: number, gap: number, y: number): void => { for (let i = 0; i < n; i++) { const a0 = ((i + gap) / n) * 6.2832, a1 = ((i + 1 - gap) / n) * 6.2832, p = (R: number, a: number): [number, number, number] => [Math.sin(a) * R, y, Math.cos(a) * R]; b.uvShift = [i * 0.37, i * 0.61]; b.mat(mat, shade * (0.86 + ((i * 7) % 5) * 0.06)).quad(p(r1, a0), p(r1, a1), p(r0, a1), p(r0, a0)); } b.uvShift = [0, 0]; };
    ring(2.6, 5.2, 24, 'flag', 1.15, 0.012, 0.045); ring(5.25, 5.75, 48, 'ashlar', 0.75, 0.02, 0.05); ring(8.6, 9.2, 72, 'ashlar', 0.75, 0.02, 0.05); for (let i = 0; i < 8; i++) { const a = (i / 8) * 6.2832; b.push().rotY(a); for (let k = 0; k < 4; k++) b.mat('flag', 0.95 + (k % 2) * 0.2).quad([-0.45, 0.045, 5.8 + k * 0.7 + 0.66], [0.45, 0.045, 5.8 + k * 0.7 + 0.66], [0.45, 0.045, 5.8 + k * 0.7], [-0.45, 0.045, 5.8 + k * 0.7]); b.pop(); }
  },
  banner: (b, r, pl) => {
    const h = pl.p!.h, w = 1.25, y1 = 9, N = 9, M = 4, f = (i: number, k: number): [number, number, number] => { const t = i / N, u = k / M - 0.5; return [u * w * (1 - t * 0.06), y1 - t * h - (i === N ? (0.5 - Math.abs(u)) * 0.5 : 0), 0.16 + Math.sin(t * 5 + u * 4) * 0.07 * t + 0.05 * Math.sin(u * 9) * t]; };
    b.mat('iron').beam([-w / 2 - 0.15, y1 + 0.03, 0.16], [w / 2 + 0.15, y1 + 0.03, 0.16], 0.05); for (const s of [-1, 1]) b.beam([(s * w) / 2, y1 + 0.03, 0], [(s * w) / 2, y1 + 0.03, 0.18], 0.04);
    for (let i = 0; i < N; i++) for (let k = 0; k < M; k++) { b.mat('cloth').tint(...((k === 0 || k === M - 1 ? [0.5, 0.36, 0.13] : [0.36, 0.035, 0.03]) as [number, number, number])); b.quad(f(i + 1, k), f(i + 1, k + 1), f(i, k + 1), f(i, k)); }
    b.mat('cloth').tint(0.72, 0.52, 0.2); b.moulding(shift(archPath(0.5, 0.75, 1, 4), 0, y1 - h * 0.5), -0.05, 0.27, 0.285).box(0, y1 - h * 0.5, 0.28, 0.5, 0.05, 0.012).box(0, y1 - h * 0.5 + 0.18, 0.28, 0.13, 0.26, 0.012); void r;
  },
  bench: (b) => { b.mat('ashlar', 0.9).box(0, 0.38, 0, 1.8, 0.12, 0.5, 0.03); for (const x of [-0.65, 0.65]) b.box(x, 0, 0, 0.22, 0.38, 0.42, 0.03); },
  grave: (b, r) => { b.push().rotX(range(r, -0.16, 0.1)).rotZ(range(r, -0.12, 0.12)); b.mat('ashlar', range(r, 0.65, 1)); const w = range(r, 0.55, 0.75), h = range(r, 0.8, 1.2); b.extrude(r() < 0.5 ? archPath(w, h, 1.02, 5) : rect(-w / 2, 0, w / 2, h), [], -0.09, 0.09); b.moulding(shift(archPath(w * 0.72, h * 0.75, 1.02, 4), 0, h * 0.1), -0.04, 0.09, 0.12); b.pop(); },
  cross: (b, r) => { b.push().rotZ(range(r, -0.06, 0.06)); b.mat('ashlar', 0.85).box(0, -0.1, 0, 0.8, 0.35, 0.6, 0.06).box(0, 0.25, 0, 0.55, 0.22, 0.42, 0.04).box(0, 0.45, 0, 0.22, 1.75, 0.18, 0.04).box(0, 1.5, 0, 0.95, 0.22, 0.17, 0.04); b.moulding(Array.from({ length: 16 }, (_, i) => [Math.cos((i / 16) * 6.283) * 0.34, 1.61 + Math.sin((i / 16) * 6.283) * 0.34] as [number, number]), 0.08, -0.06, 0.06, true); b.pop(); },
  tomb: (b) => { b.mat('ashlar', 0.85).box(0, 0, 0, 1.1, 0.18, 2.2, 0.04).box(0, 0.18, 0, 0.88, 0.62, 1.95).box(0, 0.8, 0, 1.08, 0.16, 2.15, 0.05); for (const s of [-1, 1]) for (let i = 0; i < 4; i++) { b.push().rotY((s * Math.PI) / 2); b.moulding(shift(archPath(0.42, 0.5, 1, 3), -0.72 + i * 0.48, 0.22), -0.05, 0.44, 0.49); b.pop(); } b.tube([[0, 0.98, 0.85], [0, 1.08, 0.6], [0, 1.1, 0.1], [0, 1.04, -0.6], [0, 1.08, -0.85]], [0.12, 0.2, 0.24, 0.16, 0.1], 8, { flat: 0.7, cap: true }); },
  fence: (b, _r, pl) => { const L = pl.p!.len; b.mat('ashlar', 0.85).box(0, 0, 0, L, 0.35, 0.35, 0.05).box(-L / 2, 0, 0, 0.42, 1.9, 0.42, 0.05); pinnacle(b, -L / 2, 1.9, 0, 0.42, 0.9); b.mat('iron').box(0, 0.55, 0, L, 0.05, 0.05).box(0, 1.45, 0, L, 0.05, 0.05); for (let x = -L / 2 + 0.3; x < L / 2; x += 0.17) { b.box(x, 0.35, 0, 0.026, 1.35, 0.026); b.lathe(x, 0, [[0.03, 1.66], [0.045, 1.74], [0, 1.9]], 4, false); } },
  shrine: (b, r) => {
    b.mat('rubble', 0.9).box(0, -0.2, 0, 1.7, 1.2, 1.2, 0.08); b.mat('ashlar').box(0, 1, 0, 1.55, 0.14, 1.15, 0.04); b.extrude(rect(-0.7, 1.14, 0.7, 2.75), [shift(archPath(0.95, 1.35, 1.02), 0, 1.16)], -0.5, 0.5); hood(b, 0, 1.16, 0.95, 1.35, 0.5, 2, 0.1); mourner(b, 0, 1.14, -0.15, 0.62, 0); b.push().move(0, 0, 0); gableRoof(b, 1.45, 1.05, 2.75, 1.0, 0.12); b.pop();
    for (let i = 0; i < 7; i++) { const x = range(r, -0.35, 0.35), z = range(r, 0.1, 0.42), h = range(r, 0.06, 0.18); b.mat('wax').lathe(x, z, [[0.03, 1.14], [0.028, 1.14 + h], [0, 1.145 + h]], 6); b.mat('flame').lathe(x, z, [[0.003, 1.15 + h], [0.013, 1.175 + h], [0, 1.225 + h]], 5); }
  },
  ruinwall: (b, r) => { const n = 9, W = 2.6, H = 2.8, out: [number, number][] = [[-W, -0.4], [W, -0.4]]; for (let i = 0; i <= n; i++) out.push([W - (i * 2 * W) / n, H * (0.35 + 0.65 * r()) * (0.5 + 0.5 * Math.sin((i / n) * 2.6))]); b.grimeBase = 0; b.mat('rubble').extrude(out, r() < 0.6 ? [] : [], -0.42, 0.42); for (let i = 0; i < 9; i++) boulder(b, range(r, -3, 3), 0, range(r, 0.5, 1.6) * (r() < 0.5 ? -1 : 1), range(r, 0.15, 0.42), Math.floor(r() * 1e6), 'rubble'); b.grimeBase = null; },
  stone: (b, r, pl) => { b.push().rotX(range(r, -0.1, 0.1)).rotZ(range(r, -0.12, 0.12)); b.mat('rock', 0.95); const H = 3.5; b.tube([[0, -0.6, 0], [0.03, 0.4, 0], [0, H * 0.5, 0.05], [0.06, H * 0.85, 0], [0.02, H, 0.02], [0.02, H + 0.12, 0]], [0.82, 0.8, 0.7, 0.55, 0.32, 0.01], 9, { flat: 0.55, lump: (i, k) => 0.78 + 0.42 * noise2(k * 0.8, i * 0.7, pl.seed) }); b.pop(); },
  rock: (b, _r, pl) => boulder(b, 0, 0.1, 0, 1.3, pl.seed),
  log: (b, r) => { b.push().move(0, 0.24, 0).rotZ(Math.PI / 2); b.mat('bark', 0.9).tube([[0, -1.4, 0], [0.03, 0, 0], [0, 1.4, 0.02]], [0.27, 0.25, 0.23], 9, { lump: () => 0.92 + r() * 0.16 }); b.mat('timber', 0.95).lathe(0, 0, [[0.22, 1.4], [0, 1.4]], 9); b.push().rotX(Math.PI).lathe(0, 0, [[0.26, 1.4], [0, 1.4]], 9).pop(); b.pop(); },
  tent: (b, r) => { b.mat('timber', 0.6); for (const z of [-1.4, 1.4]) { b.beam([-1.3, 0, z], [0.12, 2.35, z], 0.07); b.beam([1.3, 0, z], [-0.12, 2.35, z], 0.07); } b.beam([0, 2.2, -1.6], [0, 2.2, 1.6], 0.06); b.mat('cloth').tint(0.4, 0.34, 0.26); const N = 6; for (const s of [-1, 1]) for (let i = 0; i < N; i++) for (let k = 0; k < 4; k++) { if (s > 0 && r() < 0.32) continue; const z0 = -1.4 + (i * 2.8) / N, z1 = z0 + 2.8 / N, f = (t: number, z: number): [number, number, number] => [s * 1.35 * (1 - t) * (1 + 0.12 * Math.sin(t * 3)), 2.22 * t - 0.1 * Math.sin(Math.PI * t) * Math.sin(((z + 1.4) / 2.8) * Math.PI), z]; b.quad(f(k / 4, s > 0 ? z1 : z0), f(k / 4, s > 0 ? z0 : z1), f((k + 1) / 4, s > 0 ? z0 : z1), f((k + 1) / 4, s > 0 ? z1 : z0)); } },
  cottage: (b, r, pl) => {
    const w = pl.p!.w, d = pl.p!.d, X = w / 2, Z = d / 2; b.grimeBase = 0; const T = 0.5;
    b.mat('timber', 0.45).quad([-X, 0.06, Z], [X, 0.06, Z], [X, 0.06, -Z], [-X, 0.06, -Z]);
    b.mat('rubble').extrude(rect(-X, -0.4, X, 2.9), [shift(rect(-0.65, 0.05, 0.65, 2.15), 0, 0), rect(-2.6, 0.95, -1.7, 1.9), rect(1.7, 0.95, 2.6, 1.9)], Z - T / 2, Z + T / 2); b.push().rotY(Math.PI).extrude(rect(-X, -0.4, X, 2.9), [rect(-0.5, 1, 0.5, 1.9)], Z - T / 2, Z + T / 2).pop(); for (const s of [-1, 1]) b.push().rotY((s * Math.PI) / 2).extrude([[-Z, -0.4], [Z, -0.4], [Z, 2.9], [0, 2.9 + X * 0.95], [-Z, 2.9]], [rect(-0.5, 1, 0.5, 1.9)], X - T / 2, X + T / 2).pop();
    b.mat('timber', 0.55).box(0, 2.15, Z, 1.7, 0.2, T + 0.1); for (const x of [-2.15, 2.15]) b.box(x, 1.9, Z, 1.2, 0.14, T + 0.08); b.push().move(-0.62, 0.05, Z + 0.1).rotY(-1.9); b.box(0.62, 0, 0, 1.2, 2.05, 0.08); b.pop();
    // Half-fallen thatch over bare rafters.
    const R = 2.9 + X * 0.95; b.push().rotY(Math.PI / 2); for (let i = 0; i < 9; i++) { const x = -X + 0.2 + (i * (w - 0.4)) / 8; for (const s of [-1, 1]) if (r() < 0.86) b.mat('timber', 0.55).beam([s * (Z + 0.45), 2.6, x], [0, R, x], 0.11); } b.mat('thatch'); const NX = 22, NY = 9; for (const s of [-1, 1]) for (let i = 0; i < NX; i++) for (let k = 0; k < NY; k++) {
      // Holes are clustered, as if the roof gave way from the ridge.
      if (noise2(i * 0.22 + (s > 0 ? 9 : 0), k * 0.4, pl.seed % 991) > (s > 0 ? 0.5 : 0.68) - k * 0.012) continue;
      const wd = (w + 0.6) / NX, z0 = -X - 0.3 + i * wd - 0.05, z1 = z0 + wd + 0.1, lift = 0.1 + r() * 0.08, f = (t: number, z: number): [number, number, number] => [s * (Z + 0.6) * (1 - t), 2.62 + (R - 2.5) * t, z], t0 = (k - 0.15 - r() * 0.25) / NY, t1 = (k + 1.2) / NY;
      b.mat('thatch', 0.6 + r() * 0.45); const a = f(t0, s > 0 ? z1 : z0), c = f(t0, s > 0 ? z0 : z1), e = f(t1, s > 0 ? z0 : z1), g = f(t1, s > 0 ? z1 : z0); b.quad([a[0], a[1] + lift, a[2]], [c[0], c[1] + lift, c[2]], e, g); b.quad([a[0], a[1] - 0.05, a[2]], [c[0], c[1] - 0.05, c[2]], [c[0], c[1] + lift, c[2]], [a[0], a[1] + lift, a[2]]);
    } b.pop();
    b.mat('rubble', 0.8).box(X - 0.7, 0, -Z + 0.9, 1.3, 6.4, 1.2, 0.08); b.mat('timber', 0.65).box(-1.9, 0.62, -1, 1.5, 0.08, 0.8).box(-2.5, 0, -1, 0.08, 0.62, 0.7).box(-1.3, 0, -1, 0.08, 0.62, 0.7); b.grimeBase = null;
  },
  bridge: (b) => {
    const L = 24, w = 7.2; b.mat('ashlar', 0.9); const pts: [number, number][] = [[-L, 0], [L, 0], [L, -7], [-L, -7]], holes = [-14, 0, 14].map((x) => shift(archPath(10.4, 6, 0.62, 9), x, -6.95) as [number, number][]);
    b.push().rotY(Math.PI / 2).extrude(pts, holes, -w / 2, w / 2, { edges: false }); for (const x of [-7, 7]) for (const s of [-1, 1]) { b.push().move(x, -7, (s * w) / 2).rotY(s > 0 ? 0 : Math.PI); b.extrude([[-1.3, 0], [1.3, 0], [1.3, 6], [-1.3, 6]], [], 0, 0.9); b.poly([[-1.3, 6, 0.9], [1.3, 6, 0.9], [0, 7, 0]]); b.pop(); } for (const s of [-1, 1]) { b.box(0, 0, s * (w / 2 - 0.25), L * 2, 0.95, 0.4, 0.06).box(0, 0.95, s * (w / 2 - 0.25), L * 2, 0.16, 0.56, 0.05); for (const x of [-7, 7]) { b.box(x, 0, s * (w / 2 - 0.1), 1.6, 1.4, 0.9, 0.08); pinnacle(b, x, 1.4, s * (w / 2 - 0.1), 0.6, 2.4); } } b.pop();
    b.mat('cobble', 0.95).quad([-w / 2 + 0.4, 0.02, L], [w / 2 - 0.4, 0.02, L], [w / 2 - 0.4, 0.02, -L], [-w / 2 + 0.4, 0.02, -L]);
  },
  archway: (b, _r, pl) => {
    const w = pl.p!.w, h = pl.p!.h; b.grimeBase = 0; b.mat('ashlar').extrude([[-w / 2 - 0.5, 0], [w / 2 + 0.5, 0], [w / 2 + 0.5, h], [0, h + w * 0.32], [-w / 2 - 0.5, h]], [shift(archPath(w - 1, h - 0.4, 0.8, 9), 0, 0.01)], -0.6, 0.6); for (const q of [0, Math.PI]) { b.push().rotY(q); b.moulding(archPath(w - 1, h - 0.4, 0.8, 9), 0.3, 0.6, 0.78); b.moulding([[-w / 2 - 0.5, h], [0, h + w * 0.32], [w / 2 + 0.5, h]], 0.22, 0.4, 0.85); b.pop(); } for (const s of [-1, 1]) pinnacle(b, s * (w / 2 + 0.35), h - 0.4, 0, 0.75, 3.4); pinnacle(b, 0, h + w * 0.32 - 0.1, 0, 0.5, 2.2); b.mat('iron').box(0, h - 1.55, 0, 0.03, 1.1, 0.03); lanternHead(b, 0, h - 2.3, 0, 1.3); b.grimeBase = null;
  },
  wall: (b, _r, pl) => {
    const L = pl.p!.len, h = pl.p!.h ?? 9.5; b.grimeBase = 0; b.mat('ashlar', 0.9).box(0, 0, 0, L, h, 2.2); b.box(0, 0, 1.25, L, 1.3, 0.6, 0.25).box(0, 0, -1.25, L, 1.3, 0.6, 0.25); b.grimeBase = null; for (let i = 0, n = Math.max(1, Math.round(L / 6)); i <= n; i++) { b.push().move(-L / 2 + (i * L) / n, 0, 1).rotY(-Math.PI / 2); b.box(0.45, 0, 0, 0.9, h * 0.72, 1.1, 0.08); b.poly([[0.95, h * 0.72, 0.55], [0.95, h * 0.72, -0.55], [0, h * 0.72 + 1.3, -0.55], [0, h * 0.72 + 1.3, 0.55]]); b.pop(); } b.box(0, h - 0.35, 1.2, L, 0.35, 0.5, 0.08); crenels(b, -L / 2, L / 2, h, 1.1); if (h > 6) crenels(b, -L / 2, L / 2, h - 0.1, -1.1);
  },
  tower: (b, _r, pl) => {
    const R = pl.p!.r, h = pl.p!.h; b.grimeBase = 0; b.mat('ashlar', 0.92).lathe(0, 0, [[R * 1.18, 0], [R * 1.05, 2.2], [R, 2.5], [R, h - 1.4], [R * 1.16, h - 0.5], [R * 1.16, h + 0.9]], 14, false); b.grimeBase = null; for (let i = 0; i < 14; i++) if (i % 2 === 0) { const a = ((i + 0.5) / 14) * 6.2832; b.push().rotY(a).box(0, h + 0.9, R * 1.12 - 0.3, R * 0.5, 0.95, 0.5, 0.05).pop(); } for (let i = 0; i < 5; i++) { b.push().rotY(i * 1.2566 + 0.22).move(0, 5 + (i % 3) * 2.6, R - 0.02); b.mat('dark').box(0, 0, 0, 0.16, 1.4, 0.08); b.pop(); } b.mat('slate').lathe(0, 0, [[R * 1.0, h + 0.6], [R * 0.86, h + 1.6], [0.08, h + R * 2.7]], 14, false); b.mat('iron').lathe(0, 0, [[0.08, h + R * 2.6], [0.2, h + R * 2.6 + 0.35], [0.03, h + R * 2.6 + 0.7], [0, h + R * 2.6 + 2.2]], 6);
  },
  gatehouse: (b) => {
    b.grimeBase = 0; b.mat('ashlar', 0.95).extrude(rect(-10, 0, 10, 14), [archPath(5.2, 6.4, 1.02, 9)], -4, 4); b.grimeBase = null; for (const q of [0, Math.PI]) { b.push().rotY(q); b.mat('ashlar'); hood(b, 0, 0, 5.2, 6.4, 4, 4, 0.28); for (const s of [-1, 1]) { b.lathe(s * 7.4, 4, [[2.5, 0], [2.25, 2], [2.2, 2.3], [2.2, 14.5], [2.55, 15.3], [2.55, 16.6]], 12, false); for (const y of [4, 8, 12]) { b.mat('dark').box(s * 7.4, y, 6.18, 0.16, 1.5, 0.08); b.mat('ashlar'); } b.mat('slate').lathe(s * 7.4, 4, [[2.5, 16.4], [2.1, 17.4], [0.08, 24]], 12, false); b.mat('iron').lathe(s * 7.4, 4, [[0.06, 23.8], [0.15, 24.2], [0, 26]], 5); b.mat('ashlar'); } b.moulding(shift(archPath(2.4, 3, 1.02), 0, 8.6), -0.2, 4, 4.3); b.push().move(0, 8.6, 4.05); mourner(b, 0, 0, 0.1, 1.35, 0); b.pop(); b.box(0, 7.9, 4.2, 9.8, 0.35, 0.6, 0.1).box(0, 12.6, 4.2, 9.8, 0.35, 0.6, 0.1); crenels(b, -5.2, 5.2, 14, 3.9); for (const s of [-1, 1]) wallLantern(b, s * 3.35, 3, 4.1); b.pop(); }
  },
};
export const PREFABS: readonly string[] = Object.keys(KIT);
/** Append the geometry of a placement to a builder that is already positioned. */
export function buildProp(b: MeshBuilder, pl: Placement): void { KIT[pl.kind]?.(b, makeRng(pl.seed), pl); void parapet; }
/** Portcullis, modelled apart from the gatehouse because it moves. Origin at the threshold. */
export function buildPortcullis(b: MeshBuilder): void {
  b.mat('iron', 0.8); for (let x = -2.4; x <= 2.41; x += 0.4) { b.box(x, 0.25, 0, 0.09, 6, 0.09); b.lathe(x, 0, [[0, 0], [0.08, 0.26]], 4, false); } for (let y = 0.5; y < 6; y += 0.62) b.box(0, y, 0.02, 5, 0.09, 0.07);
}
export { boulder };
