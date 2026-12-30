/**
 * The painters behind every tiled surface. Each one builds its relief first, in millimetres, and lets colour
 * and roughness follow from it: dirt settles in joints, arrises wear pale, water stains run down from ledges.
 * Albedo stays within the range of real materials and holds no directional light.
 */
import { at, blur, cells, clamp, courses, cracks, crags, each, field, hash2, hex, Ink, lerp, lichen, makeRng, MM, N, noise, rubbleLayout, scatter, speck, smoothstep, stones, Surface, turned, type Field, type RGB, type Rng } from './texture-kit';

/** kb: file budgets for colour and normal, where the usual ones do not suit. */
export interface Painter { size: number; tile: number; paint: () => Surface; kb?: [number, number] }
const px = (mm: number): number => mm / MM;
const S = smoothstep;
const shift = (id: number, k: number): number => Math.floor(hash2(id, k, 991) * 4096);
/** Rounded shoulder of a stone: 0 at its outline, 1 once w texels inside. */
const shoulder = (d: number, w: number): number => { const t = clamp(d / w); return 1 - (1 - t) ** 2.4; };

/** Lime mortar: sandy, lumpy, and washed out in patches where moss and soil collect. */
function mortar(seed: number): { h: Field; lost: Field; sand: Field } {
  const lump = noise(48, 48, 5, seed, { gain: 0.6 }), sand = speck(MM < 1.6 ? 2 : 1, seed + 3), lost = noise(5, 5, 4, seed + 6), h = field();
  each((i) => { h[i] = lump[i] * 1.6 + sand[i] * 0.55; });
  return { h, lost, sand };
}

function ashlar(): Surface {
  const s = new Surface(), ink = new Ink(), wx = noise(10, 10, 6, 1, { gain: 0.6 }), wy = noise(10, 10, 6, 2, { gain: 0.6 });
  const st = stones(courses(10, 0.5, 0.11, 0.25, px(11), px(9), px(6), 11), wx, wy, px(3.2)), m = mortar(20);
  const grain = speck(1, 30), mid = noise(48, 48, 5, 31, { gain: 0.62 }), bed = noise(10, 90, 4, 32), pit = cells(170, 170, 33, 1, { wx: noise(180, 180, 2, 45), wy: noise(180, 180, 2, 46), amp: px(3) }), pitM = noise(12, 12, 5, 34), chip = noise(40, 40, 4, 35, { gain: 0.6 }), stroke = noise(210, 30, 3, 36, { gain: 0.45 }), lump = noise(18, 18, 3, 47);
  const grime = noise(4, 4, 6, 37), drip = noise(34, 2, 5, 38, { gain: 0.6, wx: noise(6, 6, 4, 48), amp: px(14) }), li = lichen(150, 12, 85, noise(5, 5, 3, 39), 0.35, 40), hair = cracks(6, 41, 1.6, 0.9, 5), sm = noise(4, 6, 5, 44);
  const cols = [0x978d7b, 0x8c8476, 0x9b8f79, 0x827e75, 0x90856f, 0x89847b].map(hex);
  each((i, x, y) => {
    const id = st.id[i], a = shift(id, 1), b = shift(id, 2), v = hash2(id, 3), t = hash2(id, 4), sx = st.x[i], sy = st.y[i], g = at(grain, x + a, y + b), md = turned(mid, sx, sy, id, 21), bd = turned(bed, sx, sy, id, 22, 0.24), lx = sx * MM, ly = sy * MM;
    const wear = 6 + 16 * hash2(id, 5) ** 2, nick = Math.max(0, at(chip, x + a, y + b) - 0.95), d = st.d[i] * MM - nick * 17 * S(60, 6, st.d[i] * MM) + g * 0.35;
    // The mason's chisel left broken, slanting strokes. Weather has polished them off most blocks and the middle of others.
    const tool = clamp(turned(stroke, sx, sy, id, 23, 2.6), -1.6, 1.2) * clamp(0.4 * turned(pitM, sx, sy, id, 24) + 0.25 * md + hash2(id, 8) * 1.7 - 0.7) * 0.6;
    const ps = hash2(pit.id[i], 8), hole = S(0.12 + 0.3 * ps * ps, 0.04, pit.d[i] / px(23)) * S(0.9, 1.6, at(pitM, x + b, y + a) + ps * 0.7 + (hash2(id, 13) - 0.6) * 1.2) * (0.4 + ps);
    const face = 4.5 + (v - 0.5) * 7 + (lx * (t - 0.5) + ly * (hash2(id, 9) - 0.5)) * 0.012 + md * 1.7 + turned(lump, sx, sy, id, 25) * 1.7 + bd * 0.3 + g * 0.32 + tool * 1.3 - hole * 3.4 - hair[i] * 2.6;
    const hs = lerp(-14, face, shoulder(d + 2, wear)), gone = S(0.7, 1.5, m.lost[i]), hm = -5.2 + m.h[i] - gone * 8 + S(0.9, 1.8, -m.lost[i]) * 3.4, on = S(-0.7, 0.9, hs - hm), h = Math.max(hs, hm) + 0.25 * on;
    ink.set(cols[Math.floor(v * 5.99)]).mix(cols[Math.floor(t * 5.99)], 0.4).mul(0.78 + 0.38 * hash2(id, 10)).warm((hash2(id, 11) - 0.3) * 0.06);
    ink.mul(1 + md * 0.085 + g * 0.085 + bd * 0.015 + tool * 0.03);
    ink.mix([112, 92, 62], S(0.9, 2.2, bd * 0.6 + turned(lump, sx, sy, id, 26) * 0.7) * 0.35).mix([172, 164, 146], S(wear * 0.9, 1, d) * S(-0.8, 1.2, md) * 0.4 + nick * 0.35);
    ink.mix([80, 74, 63], hole * 0.42 + hair[i] * 0.6);
    const earth = S(0.35, 0.9, gone + sm[i] * 0.2);
    if (on < 1) { const r = ink.r, gg = ink.g, bb = ink.b; ink.set([126, 118, 101]).mul(0.88 + m.sand[i] * 0.075 + m.h[i] * 0.03).mix([78, 70, 55], earth * 0.85).mix([74, 75, 50], earth * S(0, 1.4, mid[i]) * 0.7); ink.mix([r, gg, bb], on); }
    ink.mix([72, 68, 61], S(0.2, 1.8, grime[i] + mid[i] * 0.25) * 0.42).mix([66, 63, 57], S(1, 2.8, drip[i] * 0.8 + grime[i] * 0.7) * 0.3);
    const l = li[i]; if (l > 0.02) ink.mix(hash2(Math.floor(grime[i] * 1.5), 2) < 0.3 ? [150, 132, 76] : [168, 170, 150], clamp(l) * 0.62);
    s.put(i, h + l * 0.5, ink, lerp(0.95, 0.8 + 0.05 * md + 0.04 * g, on));
  });
  s.relief = 1.25; s.cavity = 1.7;
  return s;
}

function rubble(): Surface {
  const s = new Surface(), ink = new Ink(), wx = noise(7, 7, 7, 51, { gain: 0.55 }), wy = noise(7, 7, 7, 52, { gain: 0.55 });
  const st = stones(rubbleLayout(26, 36, [[6, 4, 14], [5, 4, 26], [5, 3, 40], [4, 3, 90], [4, 2, 70], [3, 3, 70], [3, 2, 200], [2, 2, 200], [3, 1, 60]], px(4), 0.42, px(9), 53), wx, wy, px(11)), m = mortar(60);
  const grain = speck(1, 70), mid = noise(36, 36, 6, 71, { gain: 0.6 }), big = noise(12, 14, 4, 72), split = noise(14, 60, 5, 73, { gain: 0.6 }), chip = noise(30, 30, 4, 74, { gain: 0.6 }), plane = crags(26, 26, 75, wx, wy, px(9)), pit = noise(110, 110, 2, 76);
  const grime = noise(4, 4, 6, 77), drip = noise(30, 2, 5, 78, { gain: 0.6, wx: noise(6, 6, 4, 83), amp: px(14) }), li = lichen(170, 10, 80, noise(4, 4, 3, 79), 0.2, 80), moss = noise(6, 6, 6, 81, { gain: 0.6 }), hair = cracks(9, 82, 1.4, 1.1, 6);
  const cols = [0x8d8473, 0x7e7a71, 0x968a72, 0x75736c, 0x857a66, 0x918a7d, 0x766c5d, 0x887a69].map(hex);
  each((i, x, y) => {
    const id = st.id[i], a = shift(id, 1), b = shift(id, 2), v = hash2(id, 3), t = hash2(id, 4), sx = st.x[i], sy = st.y[i], g = at(grain, x + a, y + b), md = turned(mid, sx, sy, id, 21), sp = turned(split, sx, sy, id, 22, 0.7), lx = sx * MM, ly = sy * MM;
    const bg = turned(big, sx, sy, id, 23), nick = Math.max(0, at(chip, x + a, y + b) - 0.8), d = st.d[i] * MM - nick * 14 + g * 0.5 + md * 1.5, wear = 14 + 26 * hash2(id, 5);
    // Split faces are made of planes at slightly different tilts, with ledges where the bedding let go.
    const facet = turned(plane, sx, sy, id, 24) * 2.6 * (0.3 + t);
    const face = 13 + (v - 0.5) * 16 + (lx * (t - 0.5) + ly * (hash2(id, 9) - 0.5)) * 0.07 + bg * 3 + md * 1.9 + facet + Math.max(-1.2, sp) * 1.1 * hash2(id, 6) + g * 0.45 - Math.max(0, pit[i] - 1.2) * 1.8 - hair[i] * 3.5;
    const hs = lerp(-22, face, shoulder(d + 3, wear)), gone = S(0.5, 1.4, m.lost[i]), hm = -7 + m.h[i] * 1.3 + mid[i] * 1.2 - gone * 11 + S(0.6, 1.9, -m.lost[i]) * 8, on = S(-0.9, 1.2, hs - hm);
    ink.set(cols[Math.floor(v * 7.99)]).mix(cols[Math.floor(t * 7.99)], 0.3).mul(0.8 + 0.36 * hash2(id, 10)).warm((hash2(id, 11) - 0.3) * 0.08);
    ink.mul(1 + md * 0.095 + g * 0.085 + sp * 0.025 + bg * 0.06).mix([120, 90, 58], S(0.7, 2, sp + bg * 0.4) * 0.4 * t).mix([168, 160, 143], S(wear * 0.6, 1, d) * S(-0.5, 1.4, md) * 0.35 + nick * 0.3).mix([70, 65, 56], hair[i] * 0.55 + Math.max(0, pit[i] - 1.2) * 0.35);
    const damp = S(0.3, 0.9, gone);
    if (on < 1) { const r = ink.r, gg = ink.g, bb = ink.b; ink.set([124, 115, 97]).mul(0.86 + m.sand[i] * 0.085 + m.h[i] * 0.035).mix([74, 65, 50], damp * 0.85); ink.mix([r, gg, bb], on); }
    // A film of lime was left on the stones when the joints were pointed.
    ink.mix([156, 148, 130], S(0.9, 2, -m.lost[i] + md * 0.4) * S(28, 2, d) * 0.45);
    ink.mix([68, 64, 56], S(0.3, 1.9, grime[i] + mid[i] * 0.25) * 0.42).mix([62, 60, 53], S(1, 2.7, drip[i] * 0.8 + grime[i] * 0.6) * 0.3);
    const mo = S(1.2, 2.2, moss[i] + (1 - on) * 0.6 + damp * 0.3 - S(0, 40, d) * 0.4); ink.mix([84, 85, 54], mo * 0.7).mul(1 + mo * g * 0.1);
    const l = li[i] * on; if (l > 0.02) ink.mix(hash2(id, 12) < 0.25 ? [156, 130, 66] : [164, 167, 148], clamp(l) * 0.6);
    s.put(i, Math.max(hs, hm) + mo * (1.8 + g * 0.8 + mid[i] * 0.6) + l * 0.5, ink, 0.84 + 0.05 * md + (1 - on) * 0.08 + mo * 0.08);
  });
  s.relief = 1.05; s.cavity = 1.7;
  return s;
}

function cobble(): Surface {
  const s = new Surface(), ink = new Ink(), wx = noise(5, 5, 6, 101, { gain: 0.5 }), wy = noise(5, 5, 6, 102, { gain: 0.5 }), roll = noise(2, 3, 2, 104);
  each((i) => { wy[i] += roll[i] * 1.9; });
  const st = stones(courses(17, 0.35, 0.042, 0.088, px(3), px(18), px(12), 103), wx, wy, px(11));
  const grain = speck(1, 110), mid = noise(44, 44, 5, 111, { gain: 0.6 }), big = noise(18, 18, 3, 112), chip = noise(36, 36, 4, 113, { gain: 0.6 }), pit = noise(150, 150, 2, 114), silt = noise(5, 5, 5, 115), grit = cells(230, 230, 116, 1), moss = noise(5, 5, 6, 117, { gain: 0.6 }), dirt = noise(9, 9, 6, 118), hair = cracks(9, 119, 1.3, 1.7, 8);
  const cols = [0x7d7870, 0x867d6f, 0x72716d, 0x817665, 0x75706a, 0x8d8474, 0x6e6e6b, 0x7d7063].map(hex);
  each((i, x, y) => {
    const id = st.id[i], a = shift(id, 1), b = shift(id, 2), v = hash2(id, 3), t = hash2(id, 4), g = at(grain, x + a, y + b), md = turned(mid, st.x[i], st.y[i], id, 22), bg = turned(big, st.x[i], st.y[i], id, 21), lx = st.x[i] * MM, ly = st.y[i] * MM;
    const nick = Math.max(0, at(chip, x + a, y + b) - 0.9), d = st.d[i] * MM - nick * 7 + md * 0.5, wear = 15 + 27 * hash2(id, 5) ** 1.5;
    // Centuries of wheels rounded the shoulders and polished the crowns.
    const top = 14 + (v - 0.5) * 9 + (lx * (t - 0.5) + ly * (hash2(id, 9) - 0.5)) * 0.09 + bg * 2, crown = S(4, 40, d);
    const hs = lerp(-20, top, shoulder(d + 4, wear)) + md * 1.05 + g * 0.32 - Math.max(0, pit[i] - 1) * 1.1 - hair[i] * 1.6;
    const gr = S(0.42, 0.2, grit.d[i] / px(12)) * (hash2(grit.id[i], 5) > 0.45 ? 1 : 0), hm = -4 + silt[i] * 3.2 + dirt[i] * 1.1 + gr * 2.2 + mid[i] * 0.7, on = S(-0.8, 1.4, hs - hm);
    ink.set(cols[Math.floor(v * 7.99)]).mix(cols[Math.floor(t * 7.99)], 0.3).mul(0.7 + 0.32 * hash2(id, 10)).warm((hash2(id, 11) - 0.4) * 0.05).mul(1 + md * 0.09 + g * 0.09 + bg * 0.05);
    ink.mix([150, 144, 132], crown * S(0, 1.8, md + bg * 0.5) * 0.14 + nick * 0.3).mix([60, 56, 50], Math.max(0, pit[i] - 1) * 0.35 + hair[i] * 0.5).mix([78, 69, 56], (1 - crown) * 0.42);
    if (on < 1) { const r = ink.r, gg = ink.g, bb = ink.b; ink.set([82, 74, 62]).mul(0.92 + dirt[i] * 0.09 + grain[i] * 0.07).mix([128, 120, 106], gr * 0.55 * hash2(grit.id[i], 6)); ink.mix([r, gg, bb], on); }
    const mo = S(0.9, 1.9, moss[i] + (1 - on) * 0.6 - crown * 1.1); ink.mix([76, 78, 48], mo * 0.72).mix([92, 80, 62], S(0.5, 1.9, dirt[i] + silt[i] * 0.5) * 0.34);
    s.put(i, Math.max(hs, hm) + mo * (1.4 + grain[i] * 0.6), ink, lerp(0.93, 0.62 + 0.07 * md + 0.05 * g + (1 - crown) * 0.14, on) + mo * 0.1);
  });
  s.cavity = 1.6;
  return s;
}

function flag(): Surface {
  const s = new Surface(), ink = new Ink(), wx = noise(8, 8, 6, 151, { gain: 0.55 }), wy = noise(8, 8, 6, 152, { gain: 0.55 });
  const st = stones(courses(5, 0.5, 0.15, 0.32, px(9), px(16), px(6), 153), wx, wy, px(5)), m = mortar(160);
  const grain = speck(1, 161), mid = noise(30, 30, 6, 162, { gain: 0.6 }), big = noise(6, 6, 3, 163), chip = noise(36, 36, 4, 164, { gain: 0.6 }), pit = cells(120, 120, 165, 1, { wx: noise(130, 130, 2, 170), wy: noise(130, 130, 2, 171), amp: px(5) }), pm = noise(8, 8, 5, 166), dirt = noise(5, 5, 6, 167), hair = cracks(4, 168, 1.4, 0.7, 4), riven = noise(20, 14, 5, 169);
  const cols = [0x88806f, 0x7d7a71, 0x91866f, 0x76746c, 0x857a66].map(hex);
  each((i, x, y) => {
    const id = st.id[i], a = shift(id, 1), b = shift(id, 2), v = hash2(id, 3), t = hash2(id, 4), g = at(grain, x + a, y + b), md = turned(mid, st.x[i], st.y[i], id, 21), bg = turned(big, st.x[i], st.y[i], id, 22), lx = st.x[i] * MM, ly = st.y[i] * MM;
    const nick = Math.max(0, at(chip, x + a, y + b) - 0.9), d = st.d[i] * MM - nick * 14, wear = 7 + 12 * hash2(id, 5), rv = at(riven, x + a, y + b), step = (Math.floor(rv * 1.4) + S(0.6, 1, rv * 1.4 - Math.floor(rv * 1.4))) * hash2(id, 6);
    const ps = hash2(pit.id[i], 9), hole = S(0.1 + 0.28 * ps * ps, 0.03, pit.d[i] / px(30)) * S(0.9, 1.6, at(pm, x + a, y + b) + ps * 0.7 + (hash2(id, 13) - 0.6)), face = 4 + (v - 0.5) * 7 + (lx * (t - 0.5) + ly * (hash2(id, 9) - 0.5)) * 0.018 + bg * 1.6 + step * 1.7 + md * 0.9 + g * 0.26 - hole * 2.6 - hair[i] * 3;
    const hs = lerp(-12, face, shoulder(d + 1.5, wear)), hm = -3 + m.h[i] * 0.9 - S(0.4, 1.4, m.lost[i]) * 4, on = S(-0.7, 0.9, hs - hm), walked = S(20, 160, d);
    ink.set(cols[Math.floor(v * 4.99)]).mix(cols[Math.floor(t * 4.99)], 0.35).mul(0.84 + 0.28 * hash2(id, 10)).warm((hash2(id, 11) - 0.3) * 0.06).mul(1 + md * 0.055 + g * 0.05 + step * 0.03 + bg * 0.04);
    ink.mix([158, 149, 132], walked * S(-0.2, 1.8, bg + md * 0.4) * 0.2 + nick * 0.3).mix([66, 60, 51], hole * 0.45 + hair[i] * 0.65);
    if (on < 1) { const r = ink.r, gg = ink.g, bb = ink.b; ink.set([98, 88, 71]).mul(0.92 + m.sand[i] * 0.09).mix([66, 70, 42], S(0.4, 1.5, m.lost[i]) * 0.6); ink.mix([r, gg, bb], on); }
    ink.mix([82, 73, 58], S(0.2, 1.9, dirt[i] + mid[i] * 0.25) * 0.4 + S(26, 0, d) * 0.22);
    s.put(i, Math.max(hs, hm), ink, lerp(0.93, 0.7 + md * 0.05 + g * 0.04 - walked * 0.1, on));
  });
  return s;
}

function slate(): Surface {
  const s = new Surface(), ink = new Ink(), rows = 14, r = makeRng(201), RH = N / rows;
  const grain = speck(1, 210), riven = noise(12, 20, 6, 211, { gain: 0.58 }), mid = noise(40, 40, 5, 212, { gain: 0.6 }), chip = noise(50, 50, 4, 213, { gain: 0.6 }), moss = noise(6, 6, 6, 214, { gain: 0.62 }), drip = noise(50, 5, 5, 215), li = lichen(130, 6, 40, noise(4, 4, 3, 216), 0, 217);
  const cols = [0x605f5e, 0x6b6860, 0x575858, 0x6e665c, 0x636261, 0x525453].map(hex);
  // Each row is a list of slates with uneven widths, tails and slips. Later rows of the image lie over earlier ones.
  const row = Array.from({ length: rows }, () => { const xs: number[] = []; let x = 0; while (x < 1) { xs.push(x); x += lerp(0.062, 0.115, r()); } if (1 - xs[xs.length - 1] < 0.045) xs.pop(); return { xs, off: r(), tail: xs.map(() => (r() - 0.5) * 0.09 + (r() < 0.06 ? 0.16 : 0)), skew: xs.map(() => (r() - 0.5) * 0.06) }; });
  const D = field(), Id = new Int32Array(N * N);
  each((i, x, y) => {
    let hBest = -1e9, dB = 0, idB = 0, lB = 0, lxB = 0;
    // A texel sees the slate of its own row, or the longer tail of the row above, whichever lies on top.
    for (let q = -1; q <= 0; q++) {
      const ry = Math.floor(y / RH) + q, k = ((ry % rows) + rows) % rows, R = row[k], ly = y / RH - ry, u = ((x / N + R.off) % 1 + 1) % 1; let j = R.xs.length - 1; while (R.xs[j] > u) j--;
      const x0 = R.xs[j], x1 = R.xs[j + 1] ?? 1, f = (u - x0) / (x1 - x0), id = k * 40 + j, a = shift(id, 1), b = shift(id, 2), n = Math.max(0, at(chip, x + a, y + b) - 0.5), tail = 1 + R.tail[j] + (f - 0.5) * R.skew[j] - Math.max(0, Math.abs(f - 0.5) - 0.36) * 0.45 * hash2(id, 5);
      const bot = (tail - ly) * RH * MM - n * 5, side = Math.min(u - x0, x1 - u) * N * MM - n * 5 - 1.6, d = Math.min(bot, side); if (d < 0) continue;
      const h = 12 * ly - 24 * (q + 1) + 24 + hash2(id, 6) * 4 + (f - 0.5) * (hash2(id, 7) - 0.5) * 9; if (h > hBest) { hBest = h; dB = d; idB = id; lB = bot; lxB = side; }
    }
    if (hBest < -1e8) { hBest = -4; dB = 0; idB = 0; lB = 0; lxB = 0; }
    const a = shift(idB, 1), b = shift(idB, 2), v = hash2(idB, 3), t = hash2(idB, 4), g = at(grain, x + a, y + b), rv = at(riven, x + a, y + b), md = at(mid, x + b, y + a), q = rv * 2.1, ledge = Math.floor(q) + S(0.72, 1, q - Math.floor(q));
    const h = hBest + ledge * 0.8 + md * 0.35 + g * 0.16 - S(5, 0, dB) * 2.4;
    ink.set(cols[Math.floor(v * 5.99)]).mix(cols[Math.floor(t * 5.99)], 0.35).mul(0.8 + 0.4 * hash2(idB, 10)).mul(1 + ledge * 0.045 + md * 0.055 + g * 0.05);
    ink.mix([102, 86, 68], S(0.9, 2.2, rv + (hash2(idB, 12) - 0.5) * 2) * 0.4).mix([128, 126, 120], S(7, 0.5, lB) * 0.35 * S(-1, 1, md)).mix([42, 41, 39], S(4, 0, lxB) * 0.45).mix([58, 56, 50], S(0.6, 2, drip[i]) * 0.35);
    const mo = S(1, 2, moss[i] + S(0.35, 0, dB / 100) * 0.6 - 0.2); ink.mix([78, 80, 52], mo * 0.7); const l = li[i]; if (l > 0.02) ink.mix(hash2(Math.floor(x / 90), Math.floor(y / 90)) < 0.2 ? [146, 130, 86] : [142, 144, 132], clamp(l) * 0.5);
    D[i] = dB; Id[i] = idB; s.put(i, h + mo * (2 + g) + l * 0.4, ink, clamp(0.68 + md * 0.05 + g * 0.05 + mo * 0.25 + l * 0.15));
  });
  s.relief = 0.75;
  return s;
}

function timber(): Surface {
  const s = new Surface(), ink = new Ink(), cols = 5, W = N / cols, r = makeRng(231);
  const wob = noise(6, 3, 4, 232), sway = noise(4, 2, 3, 233), fine = noise(N / 4, 9, 2, 234, { gain: 0.65 }), fibre = noise(80, 4, 5, 235, { gain: 0.66 }), adze = noise(9, 26, 3, 236), check = noise(80, 3, 4, 237, { gain: 0.55 }), dirt = noise(5, 4, 6, 238), pale = noise(7, 5, 5, 239), grain = noise(256, 256, 1, 240);
  const pl = Array.from({ length: cols }, () => ({ x: r() * 400 - 200, seed: r(), f: 5 + r() * 5, knots: Array.from({ length: 1 + Math.floor(r() * 2.6) }, () => ({ x: (0.22 + r() * 0.56) * W, y: r() * N, R: px(9 + r() * 17) })), tone: r(), hue: r(), lift: r(), nails: [r() * N, 0] }));
  for (const p of pl) p.nails[1] = p.nails[0] + N * 0.5;
  each((i, x, y) => {
    const xw = x + wob[i] * px(1.6), c = ((Math.floor(xw / W) % cols) + cols) % cols, p = pl[c], lx = xw - Math.floor(xw / W) * W, d = Math.min(lx, W - lx) * MM, a = shift(c, 1), b = shift(c, 2);
    // Growth rings are contours of a field that bulges round each knot.
    let k = 9, kn = 9, warp = 0;
    for (const q of p.knots) { const dx = lx - q.x, dy = (((y - q.y) % N) + N * 1.5) % N - N / 2, e = Math.hypot(dx, dy * 0.62) / q.R; warp += Math.sign(dx || 1) * q.R * 1.1 * Math.exp(-(e * e) * 0.16) * (1 - Math.exp(-Math.abs(dx) / q.R * 2)); if (e < kn) { kn = e; k = Math.hypot(dx, dy * 0.8) / q.R; } }
    const u = (lx - W / 2 + p.x - warp * 0.8 + at(sway, x + a, y + b) * px(13)) * MM, ringF = (Math.abs(u) ** 0.92) / p.f + at(wob, x + b, y + a) * 0.35, rg = ringF - Math.floor(ringF), late = S(0.45, 0.95, rg) * S(1.001, 0.95, rg);
    const fb = at(fibre, x + a, y + b), fi = at(fine, x + b, y), knot = S(1.05, 0.8, k), kr = (k * 5) % 1;
    const ck = S(1.9, 2.4, at(check, x + a, y + b) + S(0.9, 0.2, k) * 0.9), ad = at(adze, x + a, y + b);
    let nail = 0; for (const ny of p.nails) { const dy = (((y - ny + fb) % N) + N * 1.5) % N - N / 2; for (const nx of [0.16, 0.84]) nail = Math.max(nail, S(px(6), px(4.6), Math.hypot(lx - nx * W, dy))); }
    const edge = shoulder(d, 6 + 5 * p.lift);
    let h = lerp(-9, p.lift * 3, edge) + late * 0.9 + fb * 0.6 + fi * 0.34 + ad * 0.7 - ck * 4.5 + knot * (0.8 - 0.5 * kr); h = lerp(h, p.lift * 3 + 1.4, nail);
    ink.set([106, 89, 70]).mix([122, 112, 98], p.hue).mul(0.62 + p.tone * 0.36).mul(1 - late * 0.26 + fb * 0.085 + fi * 0.05 + grain[i] * 0.02);
    ink.mix([118, 112, 101], S(-0.1, 1.8, pale[i] + fb * 0.35) * 0.36).mix([62, 44, 30], knot * (0.55 + 0.3 * kr) + S(1.9, 1, k) * (1 - knot) * 0.28).mix([48, 40, 31], S(0.3, 2, dirt[i]) * 0.42 + S(12, 0, d) * 0.3).mix([30, 24, 18], ck * 0.75 + S(2.2, 0.4, d) * 0.6);
    ink.mix([54, 44, 38], nail * 0.9);
    s.put(i, h, ink, clamp(0.82 + fb * 0.04 - late * 0.05 - nail * 0.2 + ck * 0.1));
  });
  return s;
}

function plaster(): Surface {
  const s = new Surface(), ink = new Ink(), trowel = noise(7, 5, 4, 251), sweep = noise(22, 60, 4, 252, { wx: noise(4, 4, 3, 253), wy: noise(4, 4, 3, 254), amp: 14 }), sand = speck(1, 255), lump = noise(40, 40, 5, 256, { gain: 0.6 });
  const fallN = noise(5, 5, 7, 257, { gain: 0.56 }), hair = cracks(5, 258, 1.5, -0.2, 4), hair2 = cracks(11, 259, 1.1, 0.4, 5), stain = noise(26, 3, 5, 260), damp = noise(4, 4, 6, 261), coat = noise(4, 6, 5, 262), straw = noise(18, 70, 3, 263);
  each((i) => {
    // Limewash coats flake first, then the plaster itself lets go and shows the rough daub.
    const f = fallN[i] + hair[i] * 0.25, off = S(1.5, 1.56, f), rim = S(1.18, 1.5, f) * (1 - off), flake = S(0.7, 0.74, coat[i] + lump[i] * 0.22) * (1 - off), crack = Math.max(hair[i], hair2[i] * 0.6) * (1 - off);
    const face = 9 + trowel[i] * 2.2 + sweep[i] * 0.45 + lump[i] * 0.4 + sand[i] * 0.13 + rim * 1.6 - flake * 0.7 - crack * 2.4, daub = -2 + lump[i] * 2.1 + straw[i] * 0.9 + sand[i] * 0.6;
    ink.set([176, 164, 140]).mul(1 + trowel[i] * 0.022 + sweep[i] * 0.01 + lump[i] * 0.02 + sand[i] * 0.018).mix([158, 142, 113], flake * 0.6).mix([122, 107, 84], S(0.2, 2.1, stain[i] + damp[i] * 0.5) * 0.5).mix([112, 103, 84], S(0.5, 2, damp[i]) * 0.4).mix([92, 82, 66], crack * 0.6 + rim * 0.16);
    if (off > 0) { const r = ink.r, g = ink.g, b = ink.b; ink.set([134, 112, 84]).mul(1 + lump[i] * 0.09 + straw[i] * 0.06 + sand[i] * 0.05).mix([168, 148, 108], S(1.6, 2.1, straw[i]) * 0.6).mix([88, 72, 53], S(1.75, 1.56, f) * 0.4); const o = off; ink.mix([r, g, b], 1 - o); }
    s.put(i, lerp(face, daub, off), ink, 0.88 + sand[i] * 0.02 + off * 0.06);
  });
  return s;
}

function bark(): Surface {
  const s = new Surface(), ink = new Ink(), wx = noise(5, 2, 5, 301, { gain: 0.5 }), wy = noise(5, 3, 4, 302), wf = noise(40, 14, 4, 303, { gain: 0.6 }), ax = field(), ay = field();
  each((i) => { ax[i] = wx[i] * px(26) + wf[i] * px(2.6); ay[i] = wy[i] * px(60) + wf[i] * px(9); });
  // Long plates that part and rejoin, as on an old oak, crossed by shallow breaks.
  const A = cells(19, 4, 304, 1, { wx: ax, wy: ay, round: px(3), ys: 4.6 }), B = cells(34, 9, 305, 1, { wx: ax, wy: ay, round: px(1.5), ys: 2.6 }), C = cells(30, 26, 316, 1, { wx: ax, wy: ay, amp: 0.6 }), grain = speck(1, 306), fibre = noise(150, 16, 4, 307, { gain: 0.66, wx: ax }), layer = noise(20, 22, 5, 308, { gain: 0.6 }), mid = noise(40, 26, 5, 309, { gain: 0.6 });
  const moss = noise(4, 5, 6, 310, { gain: 0.6 }), li = lichen(90, 8, 50, noise(4, 4, 3, 311), 0.2, 312), tone = noise(5, 4, 4, 313), brk = noise(9, 7, 4, 314);
  each((i) => {
    const id = A.id[i], v = hash2(id, 3), e = A.e[i] * MM + wf[i] * 1.6, ridge = shoulder(Math.max(0, e - 1), 17 + 9 * v), split = S(5, 0, B.e[i] * MM + mid[i] * 0.8) * ridge, br = S(3.4, 0, C.e[i] * MM + mid[i] * 0.6) * ridge * S(0, 1, brk[i]), q = layer[i] * 1.3 + e * 0.07, scale = Math.floor(q) + S(0.65, 1, q - Math.floor(q));
    const h = ridge * (21 + 9 * v) - split * 7 - br * 4 + scale * 1.5 * ridge + fibre[i] * 1.5 + mid[i] * 0.9 + grain[i] * 0.4, high = clamp(ridge * 0.85 + scale * 0.06 - split * 0.35 - br * 0.25 + 0.04);
    ink.set([64, 51, 40]).mix([124, 114, 100], high * 0.94).mul(0.94 + 0.2 * (v - 0.5) + fibre[i] * 0.085 + grain[i] * 0.045 + mid[i] * 0.045 + tone[i] * 0.05).mix([104, 82, 60], S(0.4, 1.8, mid[i] - layer[i] * 0.5) * 0.3);
    const mo = S(0.8, 1.9, moss[i] + mid[i] * 0.25 - 0.1) * (0.3 + 0.7 * high); ink.mix([80, 83, 50], mo * 0.66); const l = li[i] * high; ink.mix([146, 150, 133], clamp(l) * 0.5);
    s.put(i, h + mo * (2 + grain[i] * 0.6) + l * 0.5, ink, 0.9 + grain[i] * 0.02);
  });
  s.relief = 0.8;
  return s;
}

/* ---- Scattered ground cover ---- */

/** Outline of a leaf: half-width at t along the midrib (0 stem, 1 tip), as a fraction of its greatest half-width. */
const OAK = (t: number): number => (t ** 0.75 * (1 - t) ** 0.42 * 1.62) * (0.66 + 0.34 * Math.abs(Math.sin(Math.PI * (t * 4.6 + 0.1))) ** 0.8);
const BEECH = (t: number): number => Math.sin(Math.PI * t ** 0.85) ** 0.85 * (0.985 + 0.015 * Math.sin(t * 120));
const HAZEL = (t: number): number => Math.sin(Math.PI * t ** 0.62) ** 0.6 * (0.96 + 0.04 * Math.sin(t * 90));
const WILLOW = (t: number): number => Math.sin(Math.PI * t ** 0.8);
interface Kind { w: (t: number) => number; len: [number, number]; asp: number; veins: number; lean: number; tones: number[] }
const KINDS: Kind[] = [
  { w: OAK, len: [75, 125], asp: 0.31, veins: 5.5, lean: 0.55, tones: [0x75624c, 0x665542, 0x85735d, 0x584a3a, 0x8c7b61, 0x6e553e] },
  { w: BEECH, len: [50, 85], asp: 0.32, veins: 8, lean: 0.75, tones: [0x7d654d, 0x6c5744, 0x8a745a, 0x5b4a3b, 0x76573d, 0x8f8066] },
  { w: HAZEL, len: [55, 90], asp: 0.42, veins: 7, lean: 0.8, tones: [0x786b55, 0x665b48, 0x8b7f60, 0x524839] },
  { w: WILLOW, len: [55, 95], asp: 0.13, veins: 11, lean: 1, tones: [0x85795f, 0x6c614c, 0x918665] },
];
function leaf(s: Surface, r: Rng, ink: Ink, noiseF: Field, veinF: Field, fresh: number, where?: Field): void {
  // Late leaves drift together where the mask is high, instead of lying about like confetti.
  let X = r() * N, Y = r() * N; if (where) for (let q = 0; q < 12 && at(where, X, Y) < r() * 2.2 - 0.6; q++) { X = r() * N; Y = r() * N; }
  const k = KINDS[r() < 0.5 ? 0 : r() < 0.62 ? 1 : r() < 0.7 ? 2 : 3], L = px(lerp(k.len[0], k.len[1], r())), W = L * k.asp * (0.85 + r() * 0.3), bend = (r() - 0.5) * 0.5, cup = (r() - 0.35) * 9, arch = (r() - 0.4) * 11, tw = (r() - 0.5) * 7, ox = r() * N, oy = r() * N, under = r() < 0.45, torn = r() < 0.35 ? 0.75 + r() * 0.7 : 9;
  const base = hex(k.tones[Math.floor(r() * k.tones.length)]), grey = 0.22 + r() * 0.4, tone = (0.5 + 0.5 * fresh) * (0.68 + r() * 0.36), hue = (r() - 0.7) * 0.08, decay = r();
  scatter(s, { x: X, y: Y, a: r() * 6.283, hx: L * 0.68, hy: W * 1.15 + Math.abs(bend) * L * 0.25 }, 0.6 + r() * 2.5, (u, v, i, q) => {
    const t0 = u / L + 0.5, y = v - bend * L * ((t0 - 0.5) ** 2 - 0.12);
    if (t0 < 0) { const a = 1.4 - Math.abs(y); if (a <= 0) return null; q.set(base).mul(tone * 0.7); return { a, h: 1.5 + arch * 0.25, r: 0.85 }; }
    const m = Math.abs(y), t = clamp(t0 - (m / L) * 0.35 * k.lean), wd = W * k.w(t), n = noiseF[(((i / N) | 0) + (oy | 0) & (N - 1)) * N + ((i + (ox | 0)) & (N - 1))], vn = veinF[(((i / N) | 0) + (ox | 0) & (N - 1)) * N + ((i + (oy | 0)) & (N - 1))], e = wd - m + n * 0.35;
    if (e <= 0 || t0 > 1) return null; if (n > torn && e > 2) return null;
    const f = (t0 - (m / L) * k.lean) * k.veins, side = Math.abs(f - Math.round(f)) * (L / k.veins) * 0.72, mid = S(1.5, 0.5, m), rib = Math.max(mid, S(1.25, 0.35, side) * 0.7 * S(0.4, 2.5, e)), rim = S(5, 0, e);
    q.set(base).mix([98, 94, 87], grey).mul(tone).warm(hue).mul(1 + n * 0.09 + vn * 0.05).mix([58, 48, 38], S(0.6, 1.9, n + rim * 0.7 * decay) * 0.55 * decay).mul(1 + rib * (under ? 0.2 : -0.13)).mul(1 - rim * 0.1);
    const z = (m / W) ** 2;
    return { a: Math.min(1, e * 0.9), h: 0.7 + cup * z + arch * 4 * (t0 - 0.5) ** 2 + tw * (y / W) * (t0 - 0.5) + n * 0.55 + rib * (under ? 0.5 : -0.35) - rim * 0.3 + Math.sin(f * 6.283) * 0.22, r: 0.8 + n * 0.04 - (under ? 0 : 0.08) };
  }, ink);
}
function stick(s: Surface, r: Rng, ink: Ink, n: Field, len: number, rad: number, c: RGB, lift = 0.5): void {
  const L = px(len), R = Math.max(0.55, px(rad)), bend = (r() - 0.5) * 0.35, k = 0.72 + r() * 0.5;
  scatter(s, { x: r() * N, y: r() * N, a: r() * 6.283, hx: L / 2, hy: R + 1 + Math.abs(bend) * L * 0.15 }, lift, (u, v, i, q) => {
    const y = v - bend * L * ((u / L) ** 2 - 0.09), e = R * (0.75 + 0.25 * S(L / 2, 0, Math.abs(u))) + 0.5 - Math.abs(y); if (e <= 0) return null;
    q.set(c).mul(k * (1 + n[i] * 0.12)); return { a: Math.min(1, e), h: Math.sqrt(Math.max(0, 1 - (y / (R + 0.5)) ** 2)) * R * MM * 1.3, r: 0.86 };
  }, ink, 1);
}
function pebble(s: Surface, r: Rng, ink: Ink, n: Field, rad: number, sunk: number): void {
  const R = px(rad * (0.5 + r() ** 2)), a = 0.65 + r() * 0.35, ph = r() * 6.28, lob = r() * 0.14, c = hex([0x8a8478, 0x77736a, 0x9a8f7c, 0x6a6a68, 0x857460][Math.floor(r() * 5)]), k = 0.8 + r() * 0.35;
  scatter(s, { x: r() * N, y: r() * N, a: r() * 6.283, hx: R * 1.25, hy: R * 1.25 }, -R * MM * sunk, (u, v, i, q) => {
    const d = Math.hypot(u, v / a) / R + lob * Math.sin(Math.atan2(v, u) * 3 + ph) + n[i] * 0.03; if (d >= 1) return null;
    q.set(c).mul(k * (1 + n[i] * 0.09)); return { a: clamp((1 - d) * R), h: Math.sqrt(1 - d * d) * R * MM * 0.75 + n[i] * 0.25, r: 0.78 };
  }, ink, 0.1);
}

function litter(): Surface {
  const s = new Surface(), ink = new Ink(), r = makeRng(331), n = noise(40, 40, 5, 332, { gain: 0.62 }), fine = speck(1, 333), big = noise(5, 5, 4, 334), hum = noise(60, 60, 4, 335, { gain: 0.7 }), drift = noise(7, 7, 4, 336);
  each((i) => { ink.set([62, 53, 43]).mul(1 + hum[i] * 0.13 + fine[i] * 0.1 + big[i] * 0.05); s.put(i, big[i] * 6 + hum[i] * 1.9 + fine[i] * 0.6, ink, 0.95); });
  for (let j = 0; j < 9000; j++) stick(s, r, ink, n, 12 + r() * 26, 0.7, r() < 0.5 ? [92, 70, 48] : [74, 60, 44], 0.2);
  for (let j = 0; j < 4200; j++) leaf(s, r, ink, n, fine, j / 4200);
  for (let j = 0; j < 90; j++) stick(s, r, ink, n, 90 + r() * 230, 1.6 + r() * 2.6, [92, 80, 64], 1);
  for (let j = 0; j < 2600; j++) stick(s, r, ink, n, 14 + r() * 28, 0.7, r() < 0.5 ? [118, 92, 62] : [94, 78, 56], 0.3);
  for (let j = 0; j < 460; j++) leaf(s, r, ink, n, fine, 0.98, drift);
  each((i) => { const m = S(0.9, 2, big[i] + n[i] * 0.4) * 0.3; for (let q = 0; q < 3; q++) s.c[i * 3 + q] = lerp(s.c[i * 3 + q], [74, 76, 42][q], m); });
  s.relief = 0.6; s.cavity = 1.5;
  return s;
}

function mud(): Surface {
  const s = new Surface(), ink = new Ink(), r = makeRng(361), big = noise(4, 4, 4, 362), clod = cells(26, 26, 363, 1, { wx: noise(10, 10, 4, 364), wy: noise(10, 10, 4, 365), amp: px(20), round: px(7) }), mid = noise(24, 24, 6, 366, { gain: 0.62 }), fine = speck(2, 367), soft = noise(12, 12, 3, 368), cm = noise(6, 6, 4, 369), crack = cells(16, 16, 370, 1, { wx: noise(12, 12, 5, 371), wy: noise(12, 12, 5, 372), amp: px(12) });
  const H = field(), press = field();
  // Old footfalls: shallow, smeared hollows with a raised lip, at every angle.
  for (let q = 0; q < 26; q++) { const cx = r() * N, cy = r() * N, a = r() * 6.28, L = px(115 + r() * 25), W = px(50), c = Math.cos(a), t = Math.sin(a), dep = 5 + r() * 8; for (let y = -L * 1.4 | 0; y < L * 1.4; y++) for (let x = -L * 1.4 | 0; x < L * 1.4; x++) { const u = (x * c + y * t) / L, v = (-x * t + y * c) / (W * (0.8 + 0.25 * Math.sin(u * 2.6 + 0.9))), d = (Math.abs(u) ** 2.6 + Math.abs(v) ** 2.6) ** 0.385 + at(mid, cx + x, cy + y) * 0.06, i = (Math.floor(cy + y) & (N - 1)) * N + (Math.floor(cx + x) & (N - 1)); press[i] += dep * (-S(1.05, 0.6, d) + 0.35 * S(1.45, 1.05, d) * S(0.85, 1.05, d)); } }
  each((i) => { const c = S(0, 1.2, cm[i] + 0.5); H[i] = big[i] * 5 + soft[i] * 3.4 + shoulder(Math.max(0, clod.e[i] * MM), 30) * (3 + 11 * hash2(clod.id[i], 4)) * c + mid[i] * 2.2 + press[i]; });
  const lvl = field(); const wide = blur(blur(H, px(70)), px(70)); each((i) => { lvl[i] = wide[i] - 3.6 + soft[i] * 0.4; });
  each((i) => {
    // Fine silt settles flat where water stood, dries, and cracks.
    const pool = S(-1.4, 1.6, lvl[i] - H[i]), dry = pool * S(2.6, 0.4, crack.e[i]) * S(-0.2, 0.8, cm[i]), h = lerp(H[i] + mid[i] * 0.4 + fine[i] * 0.45, lvl[i] + mid[i] * 0.25 + fine[i] * 0.1, pool) - dry * 1.6, rise = clamp((H[i] - wide[i]) / 14, -1, 1);
    ink.set([80, 71, 60]).mul(1 + rise * 0.2 + mid[i] * 0.095 + fine[i] * 0.085 + big[i] * 0.03).mix([92, 84, 72], pool * 0.45).mix([56, 49, 41], S(0.3, 1.8, big[i] * -1 + mid[i] * 0.3) * 0.35 + dry * 0.5).warm(cm[i] * 0.02);
    s.put(i, h, ink, lerp(0.86, 0.6, pool) + fine[i] * 0.02);
  });
  for (let j = 0; j < 1500; j++) pebble(s, r, ink, fine, 3 + r() * 4, 0.45);
  for (let j = 0; j < 130; j++) pebble(s, r, ink, fine, 9 + r() * 16, 0.55);
  for (let j = 0; j < 650; j++) stick(s, r, ink, fine, 25 + r() * 90, 0.9, [124, 112, 88], -0.2);
  for (let j = 0; j < 60; j++) stick(s, r, ink, fine, 60 + r() * 140, 2.2, [84, 70, 54], -0.6);
  for (let j = 0; j < 125; j++) leaf(s, r, ink, mid, fine, 0.75);
  s.relief = 0.8; s.cavity = 1.2;
  return s;
}

function grass(): Surface {
  const s = new Surface(), ink = new Ink(), r = makeRng(391), big = noise(5, 5, 5, 392), mid = noise(40, 40, 5, 393, { gain: 0.62 }), fine = speck(1, 394);
  each((i) => { ink.set([62, 53, 38]).mul(1 + mid[i] * 0.12 + fine[i] * 0.1); s.put(i, big[i] * 5 + mid[i] * 2 + fine[i] * 0.5, ink, 0.95); });
  const T: RGB[] = [[84, 90, 48], [98, 100, 56], [72, 82, 44], [128, 116, 74], [146, 130, 88], [112, 98, 64], [90, 96, 52]], total = 21000;
  for (let j = 0; j < total; j++) {
    const L = px(30 + r() * 95), R = px(1 + r() * 1.5), x = r() * N, y = r() * N, dry = S(-0.6, 1.4, at(big, x, y) + (r() - 0.5) * 1.6), c = T[dry > r() ? 3 + Math.floor(r() * 3) : [0, 1, 2, 6][Math.floor(r() * 4)]], k = (0.5 + 0.55 * (j / total)) * (0.8 + r() * 0.4), bend = (r() - 0.5) * 0.8, up = 4 + r() * 12;
    scatter(s, { x, y, a: r() * 6.283, hx: L / 2, hy: R + 1 + Math.abs(bend) * L * 0.15 }, 0.2, (u, v, i, q) => {
      const t = u / L + 0.5, yy = v - bend * L * ((u / L) ** 2 - 0.09), wd = R * (1 - t ** 3) + 0.35, e = wd + 0.4 - Math.abs(yy); if (e <= 0) return null;
      q.set(c).mul(k * (1 + fine[i] * 0.07 - 0.14 * S(1, 0, Math.abs(yy)) + 0.12 * t)); return { a: Math.min(1, e), h: up * t * (1.6 - t) + (1 - (yy / (wd + 0.4)) ** 2) * 0.9, r: 0.8 };
    }, ink, 2);
  }
  for (let j = 0; j < 60; j++) leaf(s, r, ink, mid, fine, 0.95);
  s.relief = 0.5; s.cavity = 1.5;
  return s;
}

function rock(): Surface {
  const s = new Surface(), ink = new Ink(), wx = noise(4, 4, 6, 421, { gain: 0.55 }), wy = noise(4, 4, 6, 422, { gain: 0.55 }), grain = speck(1, 423), mid = noise(30, 30, 6, 424, { gain: 0.62 });
  // Broken faces at three scales, sheared into a few thick beds.
  const a = crags(3, 5, 425, wx, wy, px(60)), b = crags(9, 15, 426, wx, wy, px(34)), c = crags(28, 44, 427, wx, wy, px(12)), bedN = noise(2, 6, 3, 428, { gain: 0.35, wx, wy, amp: px(30) }), hair = cracks(3, 429, 1.6, 0.6, 4), hair2 = cracks(6, 430, 1.3, 1.3, 5), stain = noise(8, 3, 5, 431), moss = noise(4, 4, 6, 432, { gain: 0.6 }), li = lichen(170, 10, 100, noise(4, 4, 3, 433), 0, 434), H = field();
  each((i) => { const q = bedN[i] * 1.5 + b[i] * 0.12, ledge = Math.floor(q) + S(0.82, 1, q - Math.floor(q)); H[i] = a[i] * 60 + b[i] * 28 + c[i] * 9 + ledge * 6 + mid[i] * 2.8 + grain[i] * 0.5 - hair[i] * 10 - hair2[i] * 5; });
  const wide = blur(H, px(30));
  each((i) => {
    const e = clamp((H[i] - wide[i]) / 14, -1, 1);
    ink.set([116, 110, 99]).mix([136, 122, 98], S(-0.5, 1.8, stain[i]) * 0.5).mix([94, 95, 94], S(-0.3, 1.5, bedN[i]) * 0.5).mul(1 + mid[i] * 0.075 + grain[i] * 0.06 + e * 0.1).mix([62, 57, 49], hair[i] * 0.55 + hair2[i] * 0.4 + S(0.1, -1, e) * 0.22).mix([72, 68, 60], S(0.6, 2.2, stain[i] * -1 + mid[i] * 0.3) * 0.4);
    const mo = S(0.6, 1.6, moss[i] - e * 0.4 + mid[i] * 0.25 - 0.6); ink.mix([80, 82, 54], mo * 0.66); const l = li[i] * (1 - mo); if (l > 0.02) ink.mix(hash2(Math.floor(moss[i] * 2), 3) < 0.2 ? [148, 134, 92] : [152, 154, 142], clamp(l) * 0.5);
    s.put(i, H[i] + mo * (2 + grain[i]) + l * 0.5, ink, 0.86 + mid[i] * 0.03 + mo * 0.08);
  });
  s.relief = 0.6;
  return s;
}

function iron(): Surface {
  const s = new Surface(), ink = new Ink(), big = noise(5, 5, 6, 451), mid = noise(30, 30, 5, 452, { gain: 0.6 }), fine = speck(1, 453), ham = cells(26, 26, 454, 1, { wx: noise(8, 8, 3, 455), wy: noise(8, 8, 3, 456), amp: px(6) }), rustN = noise(6, 6, 7, 457, { gain: 0.62 }), pit = cells(120, 120, 458, 1, { wx: noise(140, 140, 2, 460), wy: noise(140, 140, 2, 461), amp: px(1.8) }), scr = noise(8, 200, 3, 459);
  each((i) => {
    // Hammered dishes, then rust that starts in the hollows and lifts the surface.
    const dish = (ham.d[i] / px(1200 / 26)) ** 2, rust = S(0.2, 1.7, rustN[i] + dish * 0.5), p = S(0.1 + 0.3 * hash2(pit.id[i], 3) ** 3, 0.03, pit.d[i] / px(10)) * S(0, 1, rustN[i]);
    ink.set([72, 71, 73]).mul(1 + mid[i] * 0.07 + big[i] * 0.06 + S(1.4, 2.6, scr[i]) * 0.07).mix([88, 64, 50], rust * 0.8).mix([66, 42, 31], rust * S(0, 1.6, mid[i]) * 0.7).mix([116, 80, 54], rust * S(0.9, 2, fine[i] + mid[i] * 0.5) * 0.45).mix([44, 34, 30], p * 0.6);
    s.put(i, dish * 2.2 + mid[i] * 0.12 + fine[i] * 0.03 + rust * (0.35 + mid[i] * 0.25 + fine[i] * 0.16) - p * 0.7, ink, lerp(0.44 + mid[i] * 0.05 + big[i] * 0.04, 0.9, rust));
  });
  s.relief = 0.9;
  return s;
}

/** Wool and linen: threads that vary in thickness, with slubs, fuzz and wear. Characters supply the colour. */
function cloth(): Surface {
  const s = new Surface(), ink = new Ink(), t = 128, P = N / t, nx = noise(128, 10, 3, 471), ny = noise(10, 128, 3, 472), f = noise(8, 8, 5, 473), fuzz = speck(1, 474);
  each((i, x, y) => {
    const u = x / P, v = y / P, a = Math.sin(Math.PI * (u - Math.floor(u))), b = Math.sin(Math.PI * (v - Math.floor(v))), over = (Math.floor(u) + Math.floor(v)) % 2, w = a * (1 + nx[i] * 0.13), q = b * (1 + ny[i] * 0.13), h = over ? Math.max(w, q * 0.62) : Math.max(q, w * 0.62);
    ink.set([168, 164, 158]).mul(0.76 + h * 0.13 + f[i] * 0.018 + (over ? nx[i] : ny[i]) * 0.03 + fuzz[i] * 0.03);
    s.put(i, h * 1.7 + f[i] * 1.2 + fuzz[i] * 0.14, ink, 0.95);
  });
  s.relief = 0.42; s.cavity = 0.5;
  return s;
}
function leather(): Surface {
  const s = new Surface(), ink = new Ink(), wx = noise(12, 12, 4, 481), wy = noise(12, 12, 4, 482), k = cells(74, 74, 483, 1, { wx, wy, amp: px(3), round: px(0.9) }), big = noise(6, 6, 6, 484), mid = noise(30, 30, 5, 485), cr = cracks(7, 486, 1.5, -0.3, 5), fine = noise(256, 256, 2, 487), scuff = noise(9, 40, 4, 488);
  each((i) => {
    const g = shoulder(k.e[i] * MM, 3.6), sc = S(0.9, 2.2, scuff[i] + mid[i] * 0.4);
    ink.set([128, 117, 104]).mul(1 + big[i] * 0.055 + mid[i] * 0.04 + (g - 0.6) * 0.14 + fine[i] * 0.02).mix([176, 160, 138], sc * 0.35).mix([72, 62, 53], cr[i] * 0.5);
    s.put(i, g * 0.75 + mid[i] * 0.2 + big[i] * 0.5 - cr[i] * 1.1 + fine[i] * 0.03, ink, clamp(0.62 + big[i] * 0.06 + (1 - g) * 0.15 + sc * 0.14));
  });
  return s;
}

export const SURFACES: Record<string, Painter> = {
  ashlar: { size: 2048, tile: 4, paint: ashlar }, rubble: { size: 2048, tile: 3, paint: rubble }, cobble: { size: 2048, tile: 2.7, paint: cobble },
  flag: { size: 1024, tile: 3.6, paint: flag }, slate: { size: 1024, tile: 2.8, paint: slate }, timber: { size: 1024, tile: 1.5, paint: timber }, plaster: { size: 1024, tile: 5.5, paint: plaster },
  bark: { size: 1024, tile: 1.7, paint: bark }, litter: { size: 2048, tile: 2.8, paint: litter }, mud: { size: 2048, tile: 3.1, paint: mud, kb: [370, 620] }, grass: { size: 1024, tile: 2.6, paint: grass, kb: [250, 400] }, rock: { size: 1024, tile: 4, paint: rock },
  iron: { size: 1024, tile: 1.2, paint: iron }, cloth: { size: 1024, tile: 1, paint: cloth }, leather: { size: 1024, tile: 0.8, paint: leather },
};
