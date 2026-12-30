import type { MeshBuilder, V2, V3 } from '@nocturne/engine/renderer/meshBuilder';
import { noise2, range, type Rng } from '@tln/shared/math';
import { barrel, lanternHead } from '../../../../apps/client/src/kit/house';
import { chain } from '../../dressing/kit/iron';
import { at, basket, BOWL, bucket, candle, clay, clutch, coil, copper, glaze, hung, JUG, linen, loaf, metal, POT, slab, TAU, turned, W, type Build, type Tone } from './base';

/*
 * What hangs on the fronts, stands before them and is left lying in the streets.
 * Hanging things have their origin at the hinge, and use the `hang_*` materials that swing about it.
 */

/** Trades by number: 0 baker, 1 smith, 2 apothecary, 3 tailor, 4 chandler, 5 cooper, 6 barber, 7 alehouse, 8 joiner, 9 cobbler, 10 fishmonger, 11 scrivener. */
export const TRADES = ['baker', 'smith', 'apothecary', 'tailor', 'chandler', 'cooper', 'barber', 'alehouse', 'joiner', 'cobbler', 'fishmonger', 'scrivener'] as const;
const SIGN: Tone[] = [[0.62, 0.42, 0.26], [0.36, 0.38, 0.4], [0.34, 0.46, 0.4], [0.5, 0.26, 0.24], [0.62, 0.56, 0.42], [0.5, 0.4, 0.3], [0.56, 0.5, 0.48], [0.4, 0.46, 0.32], [0.26, 0.24, 0.24], [0.46, 0.34, 0.24], [0.34, 0.42, 0.48], [0.56, 0.5, 0.4]];
const gilt = (b: MeshBuilder, k = 1): MeshBuilder => b.mat('hang_iron').tint(1.9 * k, 1.42 * k, 0.72 * k);

function emblem(b: MeshBuilder, r: Rng, v: number): void {
  // Cut from sheet iron and gilded once, riveted on both faces of the board.
  const cut = (p: V2[], d = 0.012): void => { for (const s of [0, 1]) { b.push().rotY(s * Math.PI).move(0, 0, 0.024); gilt(b, 0.8 + r() * 0.2).extrude(p, [], 0, d, { back: false }); b.pop(); } };
  const ring = (x: number, y: number, R: number, t: number, a0 = 0, a1 = TAU): void => { for (const s of [0, 1]) { b.push().rotY(s * Math.PI).move(0, 0, 0.032); gilt(b).tube(Array.from({ length: 13 }, (_, i): V3 => { const a = a0 + ((a1 - a0) * i) / 12; return [x + Math.sin(a) * R, y + Math.cos(a) * R, 0]; }), Array(13).fill(t) as number[], 5, { cap: true }); b.pop(); } };
  const y = -0.52;
  switch (v) {
    case 0: ring(-0.07, y + 0.02, 0.075, 0.021); ring(0.07, y + 0.02, 0.075, 0.021); ring(0, y - 0.07, 0.07, 0.02, -2.2, 2.2); break;
    case 1: cut([[-0.2, y + 0.06], [-0.07, y + 0.02], [-0.07, y - 0.07], [-0.13, y - 0.13], [0.13, y - 0.13], [0.07, y - 0.07], [0.07, y + 0.02], [0.13, y + 0.02], [0.13, y + 0.1], [-0.12, y + 0.1]]); break;
    case 2: cut([[-0.09, y - 0.14], [0.09, y - 0.14], [0.14, y + 0.05], [-0.14, y + 0.05]]); cut([[0.02, y + 0.05], [0.06, y + 0.05], [0.16, y + 0.19], [0.12, y + 0.21]]); break;
    case 3: ring(-0.07, y - 0.11, 0.045, 0.014); ring(0.07, y - 0.11, 0.045, 0.014); cut([[-0.05, y - 0.07], [-0.03, y - 0.08], [0.1, y + 0.18], [0.05, y + 0.14]]); cut([[0.03, y - 0.08], [0.05, y - 0.07], [-0.05, y + 0.14], [-0.1, y + 0.18]], 0.018); break;
    case 4: for (const x of [-0.1, 0, 0.1]) cut([[x - 0.022, y - 0.13], [x + 0.022, y - 0.13], [x + 0.022, y + 0.05 - Math.abs(x)], [x, y + 0.14 - Math.abs(x)], [x - 0.022, y + 0.05 - Math.abs(x)]]); break;
    case 5: ring(0, y, 0.13, 0.022); cut([[-0.12, y - 0.02], [0.12, y - 0.02], [0.12, y + 0.02], [-0.12, y + 0.02]]); break;
    case 6: cut([[-0.16, y + 0.02], [-0.1, y - 0.1], [0.1, y - 0.1], [0.16, y + 0.02], [0.07, y + 0.02], [0, y - 0.05], [-0.07, y + 0.02]]); break;
    case 7: cut([[-0.09, y - 0.14], [0.07, y - 0.14], [0.09, y + 0.12], [-0.11, y + 0.12]]); ring(0.12, y, 0.06, 0.016, 0, Math.PI); break;
    case 8: cut([[-0.05, y - 0.19], [0.05, y - 0.19], [0.1, y + 0.08], [0.06, y + 0.19], [-0.06, y + 0.19], [-0.1, y + 0.08]]); break;
    case 9: cut([[-0.13, y - 0.12], [0.15, y - 0.12], [0.16, y - 0.05], [0.02, y + 0.0], [-0.01, y + 0.15], [-0.12, y + 0.15]]); break;
    case 10: cut([[-0.17, y], [-0.03, y - 0.075], [0.09, y - 0.02], [0.17, y - 0.09], [0.15, y], [0.17, y + 0.09], [0.09, y + 0.02], [-0.03, y + 0.075]]); break;
    default: cut([[-0.03, y - 0.17], [0.0, y - 0.19], [0.03, y - 0.1], [0.12, y + 0.17], [0.02, y + 0.12]]); break;
  }
}

export const STREET: Record<string, Build> = {
  /** Wrought bracket that holds a sign or a lantern away from the wall. The hinge is 0.72 m out. */
  bracket: (b, r) => {
    const x = 0; metal(b, 0.8).box(x, -0.42, 0.012, 0.075, 0.62, 0.024, 0.006, false).beam([x, 0.05, 0], [x, 0.05, 0.86], 0.03, 0.036); if (!b.close) { b.beam([x, -0.36, 0.02], [x, 0.03, 0.5], 0.022); return; }
    b.tube(Array.from({ length: 9 }, (_, i): V3 => { const t = i / 8; return [x, -0.38 + 0.4 * t ** 0.6, 0.02 + 0.56 * t ** 1.7]; }), Array(9).fill(0.011) as number[], 5);
    for (const [cy, cz, R] of [[-0.12, 0.16, 0.085], [-0.05, 0.36, 0.055], [0.12, 0.84, 0.05]] as const) b.tube(Array.from({ length: 12 }, (_, i): V3 => { const a = i * 0.52 + 0.6, q = R * (1 - i * 0.055); return [x, cy + Math.cos(a) * q, cz + Math.sin(a) * q]; }), Array(12).fill(0.008) as number[], 4, { cap: true });
    for (const y of [-0.36, 0.12]) b.push().move(x, y, 0.024).rotX(Math.PI / 2).lathe(0, 0, [[0.018, 0], [0.012, 0.01], [0, 0.014]], 6).pop(); b.lathe(x, 0.72, [[0.02, 0.02], [0.02, 0.07], [0.006, 0.09]], 6);
  },
  /** Trade sign: board, frame and gilded emblem, hung on two short chains. */
  sign: (b, r, pl) => {
    const v = pl.p?.v ?? 0, c = SIGN[v % SIGN.length], round = v % 3 === 1, w = 0.29, k = range(r, 0.8, 1.05); b.sway = 1;
    b.mat('hang_iron').tint(0.4, 0.43, 0.46); for (const s of [-1, 1]) b.beam([s * 0.17, 0, 0], [s * 0.17, round ? -0.3 : -0.26, 0], 0.014);
    const O: V2[] = round ? Array.from({ length: 16 }, (_, i): V2 => { const a = (i / 16) * TAU; return [Math.sin(-a) * w, -0.52 + Math.cos(a) * w]; }) : [[-w, -0.78], [w, -0.78], [w, -0.28], [0.12, -0.24], [0, -0.19], [-0.12, -0.24], [-w, -0.28]];
    // Paint that has flaked off in patches, and a dark foot where rain collects.
    b.stain = (x, y) => (0.66 + 0.5 * noise2(x * 9 + v, y * 9, 3)) * (y < -0.7 ? 0.7 : 1);
    b.mat('hang_board').tint(c[0] * k * 1.5, c[1] * k * 1.5, c[2] * k * 1.5).prism(O, 0, 0.022, 0.008, { sides: true }); b.push().rotY(Math.PI).prism(O.map(([x, y]): V2 => [-x, y]).reverse(), 0, 0.022, 0.008, { sides: true }).pop(); b.stain = null;
    if (b.close) { b.mat('hang_iron').tint(0.36, 0.38, 0.4); const P = [...O, O[0]].map(([x, y]): V3 => [x, y, 0]); b.tube(P, P.map(() => 0.013), 5); }
    emblem(b, r, v); b.sway = 0;
  },
  /** Lantern, birdcage or bundle that hangs from a hinge. v: 0 lantern, 1 empty birdcage, 2 dried herbs, 3 hams and sausages, 4 iron cage with a skull. */
  hanger: (b, r, pl) => {
    const v = pl.p?.v ?? 0; b.sway = 1; b.mat('hang_iron').tint(0.4, 0.43, 0.46).beam([0, 0, 0], [0, -0.24, 0], 0.012);
    if (v === 0) { b.box(0, -0.62, 0, 0.2, 0.03, 0.2, 0.006, false).lathe(0, 0, [[0.16, -0.32], [0.09, -0.26], [0.02, -0.22]], 4, false, Math.PI / 4); for (const a of [-1, 1]) for (const c of [-1, 1]) b.box(a * 0.085, -0.62, c * 0.085, 0.015, 0.31, 0.015); b.mat('hang_wax').tint(1, 1, 1).lathe(0, 0, [[0.024, -0.59], [0.022, -0.5], [0, -0.495]], 6); b.mat('hang_flame').lathe(0, 0, [[0.004, -0.49], [0.016, -0.46], [0, -0.39]], 6); }
    else if (v === 1) { b.lathe(0, 0, [[0.15, -0.66], [0.15, -0.64]], 12); const n = b.close ? 14 : 7; for (let i = 0; i < n; i++) { const a = (i / n) * TAU, s = Math.sin(a), c = Math.cos(a); b.tube([[s * 0.15, -0.65, c * 0.15], [s * 0.15, -0.42, c * 0.15], [s * 0.1, -0.3, c * 0.1], [0, -0.24, 0]], [0.005, 0.005, 0.005, 0.005], 3); } b.mat('hang_board').tint(0.8, 0.7, 0.5).lathe(0, 0, [[0.15, -0.64], [0, -0.64]], 12).beam([-0.12, -0.5, 0], [0.12, -0.5, 0], 0.012); }
    else if (v === 2) for (let i = 0; i < 5; i++) { const x = (i - 2) * 0.13, l = range(r, 0.3, 0.5); b.mat('hang_cloth').tint(0.3, 0.27, 0.18).beam([x, -0.24, 0], [x, -0.32, 0], 0.018); for (let k = 0; k < (b.close ? 5 : 2); k++) { const a = (k / 5) * TAU; b.mat('hang_leaf').tint(0.62, 0.56, 0.36).card(x + Math.sin(a) * 0.02, -0.3 - l, Math.cos(a) * 0.02, 0.2, l, a, 0.1, [x, -0.5, 0], 1, 1); } b.sway = 1; b.mat('hang_board').tint(0.6, 0.5, 0.4).beam([-0.32, -0.24, 0], [0.32, -0.24, 0], 0.02); }
    else if (v === 3) { b.beam([-0.3, -0.24, 0], [0.3, -0.24, 0], 0.016); for (let i = 0; i < 4; i++) { const x = -0.24 + i * 0.16, h = range(r, 0.24, 0.36); b.mat('hang_cloth').tint(...(i % 2 ? ([0.34, 0.12, 0.09] as Tone) : ([0.42, 0.24, 0.14] as Tone))).tube([[x, -0.24, 0], [x, -0.3, 0], [x + 0.01, -0.3 - h * 0.6, 0], [x, -0.3 - h, 0]], [0.008, 0.03, i % 2 ? 0.035 : 0.085, 0.02], 8, { cap: true }); } }
    else { const n = 8; for (let i = 0; i < n; i++) { const a = (i / n) * TAU, s = Math.sin(a), c = Math.cos(a); b.tube([[0, -0.24, 0], [s * 0.13, -0.34, c * 0.13], [s * 0.13, -0.6, c * 0.13], [s * 0.04, -0.7, c * 0.04]], [0.008, 0.008, 0.008, 0.008], 4); } b.lathe(0, 0, [[0.135, -0.48], [0.137, -0.45], [0.129, -0.45], [0.128, -0.48], [0.135, -0.48]], 10); b.mat('hang_board').tint(1.9, 1.75, 1.4); b.push().move(0, -0.62, 0).lathe(0, 0, [[0.05, 0], [0.085, 0.04], [0.09, 0.1], [0, 0.17]], 9).pop(); }
    b.sway = 0;
  },
  /** Washing on a line between two fronts. The sheets move in the wind. */
  washing: (b, r, pl) => {
    const L = pl.p!.len, sag = 0.35, y = (x: number): number => -sag * (1 - (2 * x / L) ** 2), C: Tone[] = [[0.56, 0.53, 0.46], [0.5, 0.47, 0.42], [0.24, 0.13, 0.1], [0.18, 0.21, 0.24], [0.42, 0.36, 0.26]];
    linen(b, 0.6).tube(Array.from({ length: 9 }, (_, i): V3 => { const x = -L / 2 + (L * i) / 8; return [x, y(x), 0]; }), Array(9).fill(0.009) as number[], 4);
    for (let x = -L / 2 + 0.8; x < L / 2 - 1.1;) {
      const w = range(r, 0.5, 1.15), d = range(r, 0.55, 1.35), c = C[Math.floor(r() * C.length)], shirt = r() < 0.3; hung(b, r, 'linen', c, x, x + w, (y(x) + y(x + w)) / 2, 0, d, { ragged: 0.1, folds: 3 + r() * 3 });
      if (shirt) for (const s of [0, 1]) hung(b, r, 'linen', c, x + s * w - 0.1, x + s * w + 0.1, y(x) - 0.02, 0.01, d * 0.55, { folds: 1, deep: 0.03 });
      if (b.close) for (const q of [0.06, w - 0.06]) W(b, r, 1.2).box(x + q, y(x + q) - 0.05, 0, 0.018, 0.085, 0.026, 0.004, false);
      x += w + range(r, 0.12, 0.7);
    }
  },
  /** Trestle with what a trade sells, or what is left of it. */
  goods: (b, r, pl) => {
    const v = pl.p?.v ?? 0, h = 0.78, w = 1.7, d = 0.7; b.grimeBase = 0;
    for (const s of [-1, 1]) for (const e of [-1, 1]) W(b, r, 0.9).hewn([s * 0.62 + e * 0.13, 0, e * 0.26], [s * 0.62, h - 0.04, e * 0.2], 0.06, 0.06, r, { seg: 1 });
    for (let i = 0; i < 4; i++) W(b, r, 1.05).box((r() - 0.5) * 0.05, h - 0.035, -d / 2 + (i + 0.5) * (d / 4), w + (r() - 0.5) * 0.08, 0.035, d / 4 - 0.008, 0.006, false); b.grimeBase = null;
    if (r() < 0.6) hung(b, r, 'linen', [0.3, 0.27, 0.23], -w / 2 + 0.1, w / 2 - 0.1, h, d / 2 + 0.02, 0.42, { ragged: 0.2, sag: 0, folds: 7, deep: 0.025 });
    const many = (n: number, f: (x: number, z: number, i: number) => void): void => { for (let i = 0; i < n; i++) f(range(r, -0.72, 0.72), range(r, -0.24, 0.24), i); };
    if (v === 0) { basket(b, r, -0.5, h, 0, 0.24, 0.16); many(5, (x, z) => loaf(b, r, -0.5 + x * 0.2, h + 0.1, z * 0.4, 0.085)); many(6, (x, z) => loaf(b, r, 0.25 + x * 0.6, h, z, 0.09)); }
    else if (v === 1) { for (let i = 0; i < 6; i++) { const x = -0.65 + i * 0.25; metal(b, 0.9); if (i % 2) b.tube(Array.from({ length: 9 }, (_, k): V3 => { const a = 0.5 + (k / 8) * 5.2; return [x + Math.sin(a) * 0.07, h + 0.02, Math.cos(a) * 0.08]; }), Array(9).fill(0.014) as number[], 5); else b.beam([x, h + 0.012, -0.25], [x, h + 0.012, 0.25], 0.035, 0.014).beam([x - 0.05, h + 0.02, 0.1], [x + 0.05, h + 0.02, 0.1], 0.02); } metal(b).lathe(0.7, 0.05, [[0.1, h], [0.15, h + 0.12], [0.15, h + 0.14], [0, h + 0.05]], 12); }
    else if (v === 2) many(11, (x, z, i) => { const s = range(r, 0.09, 0.17); if (i % 3 === 0) { clay(b, r, 0.9); turned(b, x, h, z, s * 1.4, JUG, 10); } else { glaze(b, ...([[3, 6, 4], [7, 4, 1.5], [2, 4, 6]] as Tone[])[i % 3]); turned(b, x, h, z, s, [[0.3, 0], [0.36, 0.1], [0.36, 0.6], [0.14, 0.8], [0.14, 1], [0.2, 1.05], [0, 1.05]], 8); } });
    else if (v === 3) for (let i = 0; i < 6; i++) { const x = -0.66 + i * 0.26, c = ([[0.3, 0.1, 0.09], [0.14, 0.18, 0.22], [0.36, 0.3, 0.2], [0.2, 0.22, 0.14]] as Tone[])[i % 4]; b.mat('cloth').tint(...c).push().move(x, h + 0.075, 0).rotX(Math.PI / 2).lathe(0, 0, [[0.02, -0.29], [0.072, -0.28], [0.075, 0.28], [0.02, 0.29]], 10).pop(); if (i % 2) hung(b, r, 'linen', c, x - 0.07, x + 0.07, h + 0.05, d / 2 + 0.035, 0.36, { folds: 1, deep: 0.02, sag: 0 }); }
    else if (v === 4) { many(9, (x, z) => { const s = range(r, 0.2, 0.34); b.mat('wax', 0.9).lathe(x, z, [[0.022, h], [0.02, h + s], [0, h + s + 0.01]], 7); }); W(b, r).beam([-0.7, h + 0.42, -0.2], [0.1, h + 0.42, -0.2], 0.025); for (const x of [-0.7, 0.1]) b.beam([x, h, -0.2], [x, h + 0.43, -0.2], 0.03); for (let i = 0; i < 9; i++) b.mat('wax', 0.85).lathe(-0.64 + i * 0.085, -0.2, [[0.011, h + 0.14], [0.013, h + 0.4]], 5); }
    else if (v === 5) many(8, (x, z) => { clay(b, r); turned(b, x, h, z, range(r, 0.16, 0.26), r() < 0.5 ? JUG : POT, 12); });
    else if (v === 6) { copper(b).lathe(-0.45, 0, [[0.05, h], [0.2, h + 0.06], [0.22, h + 0.08], [0.05, h + 0.02]], 14); glaze(b, 6, 0.5, 0.4).lathe(-0.45, 0, [[0.17, h + 0.055], [0, h + 0.055]], 14); for (let i = 0; i < 6; i++) { const x = -0.1 + i * 0.11; b.mat('steel').tint(0.9, 0.9, 0.95).beam([x, h + 0.008, -0.1], [x + 0.02, h + 0.008, 0.12], 0.018, 0.006); W(b, r, 0.8).beam([x, h + 0.012, -0.2], [x, h + 0.012, -0.1], 0.02); } linen(b, 1).box(0.62, h, 0.02, 0.26, 0.05, 0.36, 0.015); b.tint(0.3, 0.05, 0.04).box(0.6, h + 0.05, 0.05, 0.13, 0.004, 0.17); clay(b, r, 1.2); turned(b, 0.3, h, 0.2, 0.17, JUG); }
    else if (v === 10) { for (let i = 0; i < 9; i++) { const x = -0.7 + i * 0.17, l = range(r, 0.24, 0.36), k = range(r, 0.8, 1.2); b.push().move(x, h + 0.03, (r() - 0.5) * 0.1).rotY(range(r, -0.25, 0.25)); b.mat('marble').tint(0.95 * k, 1.05 * k, 1.12 * k).tube([[0, 0, -l / 2], [0, 0.004, -l * 0.2], [0, 0, l * 0.2], [0, -0.006, l * 0.42]], [0.012, 0.042, 0.032, 0.008], b.close ? 8 : 5, { flat: 1.4, cap: true }); b.tri([0, 0, l * 0.38], [0.045, 0, l * 0.54], [-0.045, 0, l * 0.54]); b.pop(); } basket(b, r, 0.72, h, 0.16, 0.14, 0.13); }
    else if (v === 11) { for (let i = 0; i < 7; i++) { b.push().move(range(r, -0.7, 0.7), h + 0.002 + i * 0.003, range(r, -0.2, 0.2)).rotY(range(r, -0.6, 0.6)); linen(b, range(r, 1.2, 1.6)).box(0, 0, 0, 0.2, 0.003, 0.28, 0, false).pop(); } for (let i = 0; i < 4; i++) { b.mat('leather').tint(...([[1.2, 0.7, 0.5], [0.6, 0.8, 0.7], [0.8, 0.5, 0.4], [0.7, 0.7, 0.8]] as Tone[])[i]).box(0.5, h + i * 0.055, -0.12, 0.22 - i * 0.01, 0.05, 0.3, 0.012, false); } candle(b, r, -0.6, h, -0.2, 2, 1.3); }
    else many(8, (x, z, i) => { if (i % 2) loaf(b, r, x, h, z, 0.07); else { clay(b, r); turned(b, x, h, z, 0.18, BOWL, 10); } });
  },
  /** Goods in baskets and sacks at a shop front. v picks the filling: 0 apples, 1 turnips, 2 coal, 3 onions gone black, 4 bones for glue. */
  bushel: (b, r, pl) => {
    const v = pl.p?.v ?? 0, C: Tone[] = [[0.9, 0.24, 0.16], [1.3, 1.1, 0.85], [0.1, 0.1, 0.11], [0.32, 0.24, 0.16], [1.7, 1.55, 1.25]];
    [[-0.32, 0.02, 0.27, 0.3], [0.3, 0.06, 0.24, 0.26]].forEach(([x, z, R, h], j) => { basket(b, r, x, 0, z, R, h); const n = b.close ? 16 : 7; for (let i = 0; i < n; i++) { const a = i * 2.4, d = R * 0.82 * Math.sqrt(i / n), k = range(r, 0.7, 1.2), s = (v === 2 ? 0.05 : 0.044) * range(r, 0.8, 1.15), c = C[(v + j) % 5]; b.mat('marble').tint(c[0] * k, c[1] * k, c[2] * k).lathe(x + Math.sin(a) * d, z + Math.cos(a) * d, [[s * 0.4, h * 0.82], [s, h * 0.82 + s * 0.8], [s * 0.7, h * 0.82 + s * 1.6], [0, h * 0.82 + s * 1.8]].map(([p, q]): V2 => [p, q + (1 - d / R) * 0.05]), v === 2 ? 5 : 7); } });
    if (r() < 0.6) for (let i = 0; i < 3; i++) { const c = C[v]; b.mat('marble').tint(...c).lathe(range(r, -0.5, 0.5), range(r, 0.35, 0.6), [[0.02, 0.002], [0.044, 0.036], [0.03, 0.07], [0, 0.078]], 7); }
  },
  /** Scaffold against a front that somebody began to mend. Its front leg stands 1.5 m from the wall. */
  scaffold: (b, r, pl) => {
    const w = pl.p?.w ?? 3.4, h = 4.6, D = 1.25, ties = (a: V3): void => { if (b.close) linen(b, 0.55).lathe(a[0], a[2], [[0.062, a[1] - 0.06], [0.07, a[1]], [0.062, a[1] + 0.06]], 7); };
    b.grimeBase = 0; for (const s of [-1, 1]) for (const z of [0.12, D]) W(b, r, 0.85).tube([[s * w / 2, 0, z], [s * w / 2 + 0.03, h * 0.5, z + 0.02], [s * w / 2 - 0.02, h + r() * 0.5, z]], [0.055, 0.05, 0.042], b.close ? 7 : 4, { cap: true }); b.grimeBase = null;
    for (const y of [2.15, 4.2]) { for (const s of [-1, 1]) { W(b, r, 0.8).tube([[s * w / 2 + 0.05, y - 0.08, -0.02], [s * w / 2 + 0.05, y - 0.08, D + 0.22]], [0.042, 0.04], 6, { cap: true }); ties([s * w / 2, y - 0.08, D]); } W(b, r, 0.8).tube([[-w / 2 - 0.3, y - 0.16, D + 0.05], [w / 2 + 0.3, y - 0.16, D + 0.05]], [0.042, 0.04], 6, { cap: true }); for (let i = 0; i < 4; i++) W(b, r, 1.1).hewn([-w / 2 - 0.2 - r() * 0.2, y - 0.02, 0.22 + i * 0.28], [w / 2 + 0.15 + r() * 0.3, y - 0.02, 0.22 + i * 0.28], 0.25, 0.045, r, { seg: 1 }); }
    W(b, r, 0.8).tube([[-w / 2, 0.4, D + 0.06], [w / 2, 3.7, D + 0.06]], [0.036, 0.034], 6, { cap: true });
    bucket(b, r, -0.5, 2.16, 0.6, 1, 'lime'); at(b, 0.6, 2.18, 0.7, 0.4, () => STREET.trowels(b, r, { ...pl, p: {} })); coil(b, r, w / 2 - 0.5, 4.23, 0.7, 0.16);
    // A rope and pulley still hang where the last load was drawn up.
    linen(b, 0.6).beam([w / 2 - 0.1, h - 0.3, D + 0.1], [w / 2 - 0.1, 1.2, D + 0.12], 0.018); metal(b, 0.9).tube([[w / 2 - 0.1, 1.2, D + 0.12], [w / 2 - 0.04, 1.12, D + 0.12], [w / 2 - 0.1, 1.05, D + 0.12], [w / 2 - 0.16, 1.1, D + 0.12]], [0.012, 0.014, 0.012, 0.006], 5);
  },
  ladder: (b, r, pl) => { const h = pl.p?.h ?? 4, z = h * 0.26, k = range(r, 0.8, 1.1); b.grimeBase = 0; for (const s of [-1, 1]) W(b, r, k).hewn([s * 0.21, 0, z], [s * 0.19, h, 0.05], 0.05, 0.07, r); b.grimeBase = null; for (let y = 0.3, i = 0; y < h - 0.15; y += 0.3, i++) { const t = y / h, sag = i === 5 ? 0.14 : 0; W(b, r, k * 0.95).beam([-0.2, y, z + (0.05 - z) * t], [0.2, y - sag, z + (0.05 - z) * t], 0.032); } },
  /** Hod, trowel and float of the mason. */
  trowels: (b, r) => { b.mat('steel').tint(0.7, 0.72, 0.76).push().rotX(-Math.PI / 2).prism([[-0.05, 0], [0.05, 0], [0, 0.17]], 0.01, 0.018, 0.002, { sides: true }).pop(); W(b, r).beam([0, 0.035, 0.02], [0, 0.04, 0.14], 0.024); b.box(0.24, 0, -0.02, 0.3, 0.02, 0.12, 0.004); b.beam([0.17, 0.05, -0.02], [0.31, 0.05, -0.02], 0.026); },
  /** Mason's corner: mixing trough, lime heap with a spade, cut stones and a line. */
  mortar: (b, r) => {
    b.grimeBase = 0; W(b, r, 0.9).box(-0.45, 0, 0.1, 1.0, 0.045, 0.6, 0.01); for (const s of [-1, 1]) { b.box(-0.45, 0.03, 0.1 + s * 0.3, 1.04, 0.2, 0.04, 0.01); b.box(-0.45 + s * 0.5, 0.03, 0.1, 0.04, 0.2, 0.6, 0.01); } b.grimeBase = null;
    b.mat('dressed').tint(1.65, 1.6, 1.48).push().move(-0.45, 0.12, 0.1).scale(0.94, 0.35, 0.54).lathe(0, 0, [[0.5, 0], [0.42, 0.1], [0.2, 0.22], [0, 0.28]], 10).pop(); b.push().move(0.5, 0, -0.1).lathe(0, 0, [[0.42, 0], [0.33, 0.08], [0.16, 0.24], [0, 0.31]], b.close ? 14 : 7).pop();
    W(b, r).hewn([0.52, 0.18, -0.08], [0.72, 1.16, -0.32], 0.034, 0.034, r, { seg: 2 }); b.mat('steel').tint(0.5, 0.52, 0.55).beam([0.45, -0.02, 0], [0.53, 0.26, -0.09], 0.19, 0.012);
    for (let i = 0; i < 6; i++) { slab(b, r, 1.1); b.push().move(0.35 + (i % 3) * 0.36, i > 2 ? 0.2 : 0, 0.55 + (i > 2 ? 0.02 : 0)).rotY((r() - 0.5) * 0.3).box(0, 0, 0, 0.33, 0.2, 0.24, 0.018).pop(); } b.uvShift = [0, 0];
  },
  /** Joiner's horses with a coffin that nobody has finished, shavings and tools. */
  coffinwork: (b, r) => {
    b.grimeBase = 0; for (const x of [-0.6, 0.6]) { W(b, r, 0.9).hewn([x, 0.62, -0.42], [x, 0.62, 0.42], 0.1, 0.09, r); for (const s of [-1, 1]) for (const e of [-1, 1]) W(b, r, 0.85).hewn([x + e * 0.16, 0, s * 0.38], [x, 0.6, s * 0.3], 0.05, 0.05, r, { seg: 1 }); } b.grimeBase = null;
    const O: V2[] = [[-0.95, -0.19], [0.4, -0.34], [0.98, -0.2], [0.98, 0.2], [0.4, 0.34], [-0.95, 0.19]]; b.push().move(0, 0.68, 0).rotX(-Math.PI / 2); W(b, r, 1.35).prism(O, 0, 0.03, 0.006, { sides: true }); b.pop();
    for (let i = 0; i < 5; i++) { const p = O[i], q = O[i + 1]; W(b, r, 1.25).beam([p[0], 0.86, -p[1]], [q[0], 0.86, -q[1]], 0.3, 0.025); } b.beam([-0.95, 0.71, 0.24], [-0.95, 1.01, 0.24], 0.02);
    W(b, r, 1.3).hewn([-1.0, 0.04, 0.62], [0.95, 0.04, 0.7], 0.26, 0.03, r); b.hewn([-0.9, 0.075, 0.7], [1.05, 0.07, 0.6], 0.24, 0.03, r); b.mat('steel').tint(0.8, 0.8, 0.84).beam([0.2, 0.09, 0.62], [0.78, 0.1, 0.74], 0.1, 0.004); W(b, r, 0.9).box(0.12, 0.085, 0.6, 0.14, 0.03, 0.1, 0.01);
    for (let i = 0; i < (b.close ? 22 : 6); i++) { const x = range(r, -0.9, 0.9), z = range(r, -0.5, 0.55), a = r() * 6, R = range(r, 0.02, 0.045); W(b, r, 1.5).tube(Array.from({ length: 6 }, (_, k): V3 => { const t = a + k * 0.95; return [x + Math.sin(t) * R * (1 - k * 0.1) + k * 0.006, 0.012 + R + Math.cos(t) * R * (1 - k * 0.1), z + k * 0.009]; }), Array(6).fill(0.008) as number[], 3, { flat: 0.3 }); }
  },
  /** v: 0 besom and bucket, 1 spade and pick, 2 axe in a block with split wood, 3 yoke and two pails, 4 hay fork and rake. They lean on a wall at z = 0. */
  tools: (b, r, pl) => {
    const v = pl.p?.v ?? 0, lean = (x: number, h: number, z = 0.34): [V3, V3] => [[x, 0.01, z], [x + (r() - 0.5) * 0.2, h, 0.05]];
    if (v === 0) { const [p, q] = lean(-0.2, 1.5); W(b, r).hewn(p, q, 0.032, 0.032, r); const n = b.close ? 22 : 8; for (let i = 0; i < n; i++) { const a = r() * 6, d = r() * 0.03, e = 0.05 + r() * 0.09; W(b, r, 0.8).beam([p[0] + Math.sin(a) * d, 0.52, p[2] - 0.1 + Math.cos(a) * d], [p[0] + Math.sin(a) * e, 0.01, p[2] + 0.02 + Math.cos(a) * e], 0.009); } linen(b, 0.5).lathe(p[0], p[2] - 0.095, [[0.04, 0.44], [0.045, 0.47], [0.036, 0.5]], 7); bucket(b, r, 0.28, 0, 0.34, 1, 'water'); }
    else if (v === 1) { const [p, q] = lean(-0.25, 1.2); W(b, r).hewn([p[0], 0.32, p[2] - 0.08], q, 0.034, 0.034, r); b.mat('steel').tint(0.45, 0.45, 0.46).beam(p, [p[0], 0.36, p[2] - 0.09], 0.2, 0.012); const [c, d] = lean(0.22, 1.1, 0.4); W(b, r).hewn(c, d, 0.036, 0.036, r); metal(b, 0.9).tube([[d[0] - 0.28, d[1] - 0.09, 0.07], [d[0] - 0.1, d[1], 0.07], [d[0] + 0.12, d[1], 0.07], [d[0] + 0.3, d[1] - 0.1, 0.07]], [0.006, 0.022, 0.022, 0.006], 5, { cap: true }); }
    else if (v === 2) { b.grimeBase = 0; b.mat('bark', 0.9).lathe(0, 0.45, [[0.29, 0], [0.26, 0.1], [0.25, 0.42]], b.close ? 14 : 8); W(b, r, 1.4).lathe(0, 0.45, [[0.25, 0.42], [0, 0.43]], b.close ? 14 : 8); b.grimeBase = null; W(b, r).hewn([0.02, 0.52, 0.45], [0.5, 1.0, 0.3], 0.034, 0.04, r); b.mat('steel').tint(0.55, 0.56, 0.6).push().move(0.03, 0.4, 0.46).rotZ(-0.75).prism([[-0.02, 0.02], [0.05, 0.02], [0.07, 0.17], [-0.09, 0.17]], -0.018, 0.018, 0.01, { sides: true }).pop(); for (let i = 0; i < 7; i++) { b.push().move(range(r, -0.75, 0.75), 0.05, range(r, 0.2, 0.95)).rotY(r() * 6).rotZ(Math.PI / 2); W(b, r, 1.2).lathe(0, 0, [[0, -0.2], [0.055, -0.2], [0.05, 0.2], [0, 0.2]], 3, false).pop(); } }
    else if (v === 3) { for (const x of [-0.42, 0.42]) bucket(b, r, x, 0, 0.36, 1.1, x < 0 ? 'water' : undefined); W(b, r, 1.1).tube([[-0.5, 0.3, 0.16], [-0.25, 0.4, 0.13], [0, 0.42, 0.12], [0.25, 0.42, 0.13], [0.5, 0.36, 0.16]], [0.02, 0.034, 0.04, 0.034, 0.02], 7, { cap: true }); }
    else { const [p, q] = lean(-0.2, 1.7, 0.42); W(b, r).hewn(q, p, 0.03, 0.03, r); for (const s of [-1, 0, 1]) metal(b).tube([[q[0], q[1] - 0.02, q[2] + 0.01], [q[0] + s * 0.09, q[1] + 0.1, q[2] + 0.04], [q[0] + s * 0.1, q[1] + 0.34, q[2] + 0.02]], [0.012, 0.011, 0.004], 4); const [c, d] = lean(0.24, 1.6, 0.4); W(b, r).hewn(c, d, 0.03, 0.03, r); W(b, r, 0.9).beam([d[0] - 0.26, d[1], 0.06], [d[0] + 0.26, d[1], 0.06], 0.035); for (let i = 0; i < 8; i++) b.beam([d[0] - 0.24 + i * 0.068, d[1] + 0.09, 0.09], [d[0] - 0.24 + i * 0.068, d[1], 0.06], 0.012); }
  },
  /** Barrow, tipped or laden. v: 0 empty and tipped, 1 dung and straw, 2 stones, 3 clothes of the dead. */
  barrow: (b, r, pl) => {
    const v = pl.p?.v ?? 0; b.push(); if (v === 0) b.rotZ(1.15).move(0.34, -0.1, 0); b.grimeBase = 0;
    W(b, r, 0.95); for (const s of [-1, 1]) { b.hewn([s * 0.24, 0.32, -0.9], [s * 0.2, 0.3, 0.72], 0.05, 0.06, r); b.hewn([s * 0.24, 0, -0.28], [s * 0.23, 0.32, -0.2], 0.05, 0.05, r, { seg: 1 }); W(b, r).push().move(s * 0.29, 0.36, 0.02).rotZ(-s * 0.35).box(0, 0, 0, 0.03, 0.3, 0.86, 0.006, false).pop(); } b.box(0, 0.33, 0.02, 0.52, 0.03, 0.86, 0.006, false).box(0, 0.36, 0.45, 0.6, 0.28, 0.03, 0.006, false);
    b.push().move(0, 0.21, 0.78).rotZ(Math.PI / 2); W(b, r, 0.8).lathe(0, 0, [[0, -0.05], [0.03, -0.05], [0.04, -0.03], [0.2, -0.026], [0.2, 0.026], [0.04, 0.03], [0.03, 0.05], [0, 0.05]], 12); metal(b).lathe(0, 0, [[0.205, -0.032], [0.212, 0], [0.205, 0.032]], 14).pop(); b.grimeBase = null;
    if (v === 1) { b.mat('thatch').tint(0.7, 0.62, 0.42); b.push().move(0, 0.36, 0).scale(0.95, 0.9, 1.4).lathe(0, 0, [[0.29, 0], [0.27, 0.16], [0.12, 0.32], [0, 0.35]], 9).pop(); } else if (v === 2) for (let i = 0; i < 9; i++) { slab(b, r, 0.95); b.push().move(range(r, -0.18, 0.18), 0.37 + (i > 5 ? 0.16 : 0), range(r, -0.3, 0.32)).rotY(r() * 6).box(0, 0, 0, range(r, 0.16, 0.26), 0.16, range(r, 0.14, 0.2), 0.03).pop(); } else if (v === 3) for (let i = 0; i < 6; i++) { b.mat('cloth').tint(...([[0.3, 0.28, 0.25], [0.24, 0.1, 0.09], [0.14, 0.17, 0.19]] as Tone[])[i % 3]).push().move(range(r, -0.1, 0.1), 0.38 + i * 0.05, range(r, -0.2, 0.2)).rotY(r() * 3).tube([[-0.24, 0, 0], [-0.1, 0.06, 0.03], [0.12, 0.05, -0.04], [0.26, -0.03, 0]], [0.06, 0.12, 0.11, 0.05], 8, { flat: 0.5, cap: true }).pop(); }
    b.uvShift = [0, 0]; b.pop();
  },
  /** Drain in the paving: a grate in a worn frame with dark water moving under it. */
  drain: (b, r) => {
    b.mat('dark').box(0, -0.25, 0, 0.5, 0.2, 0.34); b.mat('stream').tint(1, 1, 1).quad([-0.25, -0.015, 0.17], [0.25, -0.015, 0.17], [0.25, -0.015, -0.17], [-0.25, -0.015, -0.17]);
    for (const [x, z, w, d] of [[0, 0.24, 0.72, 0.13], [0, -0.24, 0.72, 0.13], [0.31, 0, 0.12, 0.35], [-0.31, 0, 0.12, 0.35]] as const) slab(b, r, 0.72).box(x, -0.06, z, w, 0.082, d, 0.018); b.uvShift = [0, 0];
    metal(b, 0.7); for (let i = 0; i < 8; i++) b.box(-0.22 + i * 0.063, 0.0, 0, 0.024, 0.022, 0.36, 0.004, false); b.box(0, 0.002, 0, 0.5, 0.016, 0.022);
  },
  /** Lead pipe down a front, with a hopper, that empties into a butt or on the stones. The water runs. */
  downpipe: (b, r, pl) => {
    const h = pl.p?.h ?? 4.4, lead = (k = 1): MeshBuilder => b.mat('grille').tint(0.62 * k, 0.7 * k, 0.76 * k), butt = (pl.p?.v ?? 0) === 1, y = butt ? 1.05 : 0.22; lead().tube([[0, h - 0.2, 0.09], [0, y + 0.3, 0.09], [0, y + 0.12, 0.12], [0, y, 0.24]], [0.05, 0.05, 0.05, 0.052], b.close ? 9 : 5);
    lead(1.1).push().move(0, h - 0.24, 0.12).prism([[-0.09, 0], [0.09, 0], [0.18, 0.26], [0.18, 0.34], [-0.18, 0.34], [-0.18, 0.26]], -0.11, 0.1, 0.012, { sides: true }).pop(); if (b.close) for (let q = y + 0.6; q < h - 0.4; q += 1.15) lead(0.8).box(0, q, 0.05, 0.17, 0.06, 0.1, 0.008, false).lathe(0, 0.09, [[0.056, q], [0.062, q + 0.03], [0.056, q + 0.06]], 9);
    b.mat('stream').tint(1.6, 1.7, 1.8).tube([[0, y - 0.01, 0.25], [0, y - 0.09, 0.3], [0, butt ? 0.84 : 0.02, 0.33]], [0.03, 0.024, 0.018], 6); if (butt) { barrel(b, 0, 0.42, 0, 0.86, r); b.mat('stream').tint(1, 1, 1).lathe(0, 0.42, [[0.24, 0.79], [0, 0.79]], 12); }
  },
  /** Bell of the watch, prayers for the sick and chalk tallies: a board on a wall. v picks the papers. */
  board: (b, r, pl) => {
    const v = pl.p?.v ?? 0; W(b, r, 0.8); for (let i = 0; i < 4; i++) W(b, r, 0.85).box(0, i * 0.2, 0.025, 1.05, 0.192, 0.03, 0.006, false); for (const s of [-1, 1]) b.box(s * 0.5, -0.03, 0.045, 0.06, 0.86, 0.03, 0.006, false); W(b, r).box(0, 0.83, 0.07, 1.22, 0.035, 0.18, 0.008, false);
    const n = 4 + (v % 3); for (let i = 0; i < n; i++) { const w = range(r, 0.15, 0.24), h = w * range(r, 1.2, 1.5), x = range(r, -0.34, 0.34), y = range(r, 0.14, 0.72 - h * 0.4), k = range(r, 0.95, 1.6); b.push().move(x, y, 0.045 + i * 0.003).rotZ((r() - 0.5) * 0.24); hung(b, r, 'linen', [0.6 * k, 0.56 * k, 0.45 * k], -w / 2, w / 2, h / 2, 0, h, { folds: 1, deep: 0.008, sag: 0, ragged: 0.18 }); if (b.close) { b.mat('dark'); for (let l = 0; l < 6; l++) b.quad([-w * 0.38, h * 0.32 - l * h * 0.11, 0.013], [w * (0.1 + r() * 0.28), h * 0.32 - l * h * 0.11, 0.013], [w * 0.3, h * 0.32 - l * h * 0.11 + 0.006, 0.013], [-w * 0.38, h * 0.32 - l * h * 0.11 + 0.006, 0.013]); if (r() < 0.5) b.mat('wax').tint(0.55, 0.05, 0.04).lathe(w * 0.2, 0.014, [[0.016, -h * 0.36], [0.012, -h * 0.35], [0, -h * 0.35]], 7); } b.pop(); }
  },
  /** Lantern on a pole hook that a lamplighter left behind, with his ladder rungs and oil can. */
  oilcan: (b, r) => { copper(b, 0.8); turned(b, 0, 0, 0, 0.26, [[0.4, 0], [0.42, 0.5], [0.12, 0.85], [0.12, 1], [0, 1]], 12); b.tube([[0.06, 0.16, 0], [0.16, 0.24, 0], [0.24, 0.33, 0]], [0.018, 0.012, 0.007], 6); W(b, r).hewn([-0.3, 0.02, -0.1], [0.5, 0.03, 0.42], 0.03, 0.03, r); metal(b).tube([[0.5, 0.03, 0.42], [0.58, 0.03, 0.47], [0.6, 0.03, 0.4], [0.55, 0.03, 0.37]], [0.01, 0.01, 0.009, 0.005], 5); lanternHead(b, -0.32, 0.0, 0.22, 0.62); },
  /** Rail with a chain that swings between two short posts. */
  hitch: (b, r) => { for (const x of [-0.75, 0.75]) { b.grimeBase = 0; slab(b, r, 0.9).lathe(x, 0, [[0.13, 0], [0.11, 0.6], [0.14, 0.66], [0.14, 0.74], [0, 0.84]], 8, false); b.grimeBase = null; metal(b).tube(Array.from({ length: 9 }, (_, i): V3 => { const a = (i / 8) * TAU; return [x + Math.sin(a) * 0.06, 0.5 + Math.cos(a) * 0.06, 0.13]; }), Array(9).fill(0.01) as number[], 5); } b.uvShift = [0, 0]; chain(b, [-0.68, 0.6, 0.08], [0.68, 0.6, 0.08], 0.12, 0.05); },
  clutch: (b, r, pl) => { const v = pl.p?.v ?? 0; clutch(b, r, 0, 0, 0, [5, 9, 14][v % 3], [0.13, 0.2, 0.3][v % 3], v === 1 ? 0.35 : 0.75); },
};
