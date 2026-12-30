import type { MeshBuilder, V2 } from '@nocturne/engine/renderer/meshBuilder';
import { makeRng, range } from '@tln/shared/math';
import type { Placement } from '@tln/game/world/types';
import { archPath, gableRoof, hood, parapet, pinnacle, rect, shift, tracery } from './gothic';

/** Leaded casement with frame, sill and an optional pair of shutters. The wall behind must have the opening. */
function casement(b: MeshBuilder, x: number, y: number, w: number, h: number, z: number, lit: number, shutters: boolean, stone: boolean): void {
  b.mat('pane').tint(lit, lit, lit).quad([x - w / 2, y, z - 0.12], [x + w / 2, y, z - 0.12], [x + w / 2, y + h, z - 0.12], [x - w / 2, y + h, z - 0.12]);
  b.mat(stone ? 'ashlar' : 'timber', stone ? 1 : 0.62);
  const n = Math.max(1, Math.round(w / 0.55));
  for (let i = 0; i <= n; i++) b.box(x - w / 2 + (w * i) / n, y, z - 0.06, i % n ? 0.06 : 0.1, h, 0.16);
  b.box(x, y + h, z + 0.02, w + 0.24, 0.13, 0.24, 0.02).box(x, y - 0.12, z + 0.06, w + 0.3, 0.12, 0.32, 0.03).box(x, y + h * 0.62, z - 0.05, w, 0.06, 0.12);
  if (shutters) for (const s of [-1, 1]) { b.push().move(x + s * (w / 2 + 0.06), y, z + 0.03).rotY(s * -0.35); b.mat('timber', 0.7).box(s * w * 0.26, 0, 0, w * 0.5, h, 0.05); b.mat('iron').box(s * w * 0.26, h * 0.2, 0, w * 0.5, 0.05, 0.08).box(s * w * 0.26, h * 0.76, 0, w * 0.5, 0.05, 0.08); b.pop(); }
}

/** Exposed framing over plaster: posts, rails, braces and close studding. */
function framing(b: MeshBuilder, w: number, y: number, h: number, z: number, r: () => number, holes: [number, number, number, number][]): void {
  b.mat('timber', 0.62);
  const t = 0.09;
  for (const yy of [y, y + h - 0.2]) b.box(0, yy, z + t / 2 - 0.02, w, 0.2, t + 0.05, 0.015);
  const n = Math.max(3, Math.round(w / 0.95));
  for (let i = 0; i <= n; i++) {
    const x = -w / 2 + 0.09 + ((w - 0.18) * i) / n;
    if (holes.some(([hx, , hw]) => Math.abs(x - hx) < hw / 2 + 0.04)) continue;
    b.box(x, y + 0.1, z + t / 2 - 0.02, i % n ? 0.13 : 0.19, h - 0.2, t + 0.03, 0.012);
  }
  for (const s of [-1, 1]) if (r() < 0.85) b.beam([s * (w / 2 - 0.15), y + 0.25, z + 0.03], [s * (w / 2 - 0.95 - r() * 0.3), y + h - 0.3, z + 0.03], 0.13, 0.07);
}

export function buildHouse(b: MeshBuilder, pl: Placement): void {
  const p = pl.p!, r = makeRng(pl.seed), { w, d } = p, floors = p.floors, stone = p.style === 0, grand = !!p.grand, gh = grand ? 4.2 : 3.5, fh = 3.05, Z = d / 2;
  const tone = range(r, 0.72, 1.12), warm = r(), pl0: [number, number, number] = [tone * (0.95 + warm * 0.15), tone * 0.95, tone * (0.95 - warm * 0.16)];
  const lit = (): number => (r() < (pl.tag ? 0.85 : 0.42) ? range(r, 0.5, 1.15) : 0.02);
  b.grimeBase = 0; b.uvShift = [r(), r()];

  // Ground floor of masonry with a deep arched door.
  const doorX = w > 6.5 ? range(r, -1, 1) * (w / 2 - 2.3) : -w / 2 + 1.5, dw = grand ? 1.7 : 1.25, dh = grand ? 3 : 2.45;
  const slots: number[] = [];
  for (let x = -w / 2 + 1.35; x < w / 2 - 1; x += 2.1) if (Math.abs(x - doorX) > dw / 2 + 0.95) slots.push(x);
  const holes: V2[][] = [shift(archPath(dw, dh, 1.02), doorX, 0.02)], ww = grand ? 1.2 : 1, wh = grand ? 2.1 : 1.35;
  for (const x of slots) holes.push(grand || stone ? shift(archPath(ww, wh, 1.02, 4), x, 1.05) : rect(x - ww / 2, 1.05, x + ww / 2, 1.05 + wh));
  const base = stone || grand ? 'ashlar' : 'rubble';
  b.mat(base, range(r, 0.82, 1.05)).extrude(rect(-w / 2, 0, w / 2, gh), holes, Z - 0.45, Z);
  for (const s of [-1, 1]) b.push().rotY((s * Math.PI) / 2).extrude(rect(-Z, 0, Z, gh), [], w / 2 - 0.4, w / 2, { back: false, edges: false }).pop();
  b.push().rotY(Math.PI).extrude(rect(-w / 2, 0, w / 2, gh), [], Z - 0.4, Z, { back: false, edges: false }).pop();
  b.mat('ashlar'); hood(b, doorX, 0, dw, dh, Z, 2, 0.16); b.box(doorX, 0, Z + 0.32, dw + 0.8, 0.14, 0.7, 0.04);
  b.mat('timber', 0.72).extrude(shift(archPath(dw, dh, 1.02), doorX, 0.02), [], Z - 0.34, Z - 0.26, { edges: false }); b.mat('iron'); for (const y of [0.5, 1.5]) b.box(doorX, y, Z - 0.25, dw * 0.9, 0.07, 0.05);
  for (const x of slots) if (grand || stone) { tracery(b, x, 1.05, ww, wh, Z - 0.2, 2, lit(), false); b.mat('ashlar'); hood(b, x, 1.05, ww, wh, Z, 1, 0.13); } else casement(b, x, 1.05, ww, wh, Z, lit(), r() < 0.5, true);
  for (const s of [-1, 1]) { const n = Math.floor(gh / 0.44); for (let i = 0; i < n; i++) b.mat('ashlar', 1.05).box(s * (w / 2 - (i % 2 ? 0.2 : 0.3)), i * 0.44, Z - 0.04, i % 2 ? 0.4 : 0.62, 0.42, 0.18, 0.03); }

  // Upper floors project over the street.
  let y = gh, z = Z, uw = w;
  for (let f = 1; f < floors; f++) {
    const timber = !stone, out = timber ? 0.34 : 0; z += out;
    if (timber) { b.mat('timber', 0.55); for (let x = -uw / 2 + 0.3; x < uw / 2; x += 0.55) b.box(x, y - 0.18, z - 0.35, 0.16, 0.2, 1.1); for (const x of [-uw / 2 + 0.2, 0, uw / 2 - 0.2]) b.beam([x, y - 0.95, z - out - 0.02], [x, y - 0.12, z - 0.02], 0.15, 0.17); b.quad([-uw / 2, y, z - 1], [uw / 2, y, z - 1], [uw / 2, y, z], [-uw / 2, y, z]); } else { b.mat('ashlar').box(0, y - 0.1, z, uw + 0.1, 0.24, 0.3, 0.06); }
    const n = Math.max(1, Math.floor(uw / 2.35)), cw = 1.12, ch = 1.45, wins: [number, number, number, number][] = [];
    for (let i = 0; i < n; i++) wins.push([-uw / 2 + ((i + 0.5) * uw) / n, y + 0.85, cw, ch]);
    const oriel = !stone && f === 1 && uw > 6 && r() < 0.5 ? Math.floor(r() * n) : -1;
    const hs = wins.map(([x, yy, a, c]) => (stone ? shift(archPath(a * 0.85, c + 0.35, 1.02, 4), x, yy - 0.1) : rect(x - a / 2, yy, x + a / 2, yy + c)));
    b.mat(timber ? 'plaster' : 'ashlar'); if (timber) b.tint(...pl0);
    b.extrude(rect(-uw / 2, y, uw / 2, y + fh), hs, z - 0.3, z);
    for (const s of [-1, 1]) { b.mat(timber ? 'plaster' : 'ashlar'); if (timber) b.tint(...pl0); b.push().rotY((s * Math.PI) / 2).extrude(rect(s > 0 ? -z : -Z, y, s > 0 ? Z : z, y + fh), [], uw / 2 - 0.3, uw / 2, { back: false, edges: false }).pop(); }
    if (timber) b.tint(...pl0); b.push().rotY(Math.PI).extrude(rect(-uw / 2, y, uw / 2, y + fh), [], Z - 0.3, Z, { back: false, edges: false }).pop();
    if (timber) { framing(b, uw, y, fh, z, r, wins); for (const s of [-1, 1]) { b.push().rotY((s * Math.PI) / 2).move(0, 0, uw / 2 - z); b.pop(); } }
    wins.forEach(([x, yy, a, c], i) => {
      if (stone) { tracery(b, x, yy - 0.1, a * 0.85, c + 0.35, z - 0.18, 2, lit(), false); b.mat('ashlar'); hood(b, x, yy - 0.1, a * 0.85, c + 0.35, z, 1, 0.13); } else if (i === oriel) {
        const o = 0.62, l = lit(), W = a / 2 + 0.25;
        b.mat('timber', 0.6).box(x, yy - 0.5, z + o / 2, W * 2 + 0.1, 0.5, o, 0.03).box(x, yy + c, z + o / 2, W * 2 + 0.2, 0.14, o + 0.1); b.beam([x - W + 0.1, yy - 1.1, z], [x - W + 0.1, yy - 0.45, z + o - 0.1], 0.12); b.beam([x + W - 0.1, yy - 1.1, z], [x + W - 0.1, yy - 0.45, z + o - 0.1], 0.12);
        b.push().move(0, 0, 0); casement(b, x, yy, W * 2 - 0.1, c, z + o, l, false, false); for (const s of [-1, 1]) { b.push().move(x + s * W, 0, z + o / 2).rotY((s * Math.PI) / 2); casement(b, 0, yy, o - 0.1, c, 0, l, false, false); b.pop(); } b.pop();
        b.mat('slate').poly([[x - W - 0.15, yy + c + 0.12, z + o + 0.15], [x + W + 0.15, yy + c + 0.12, z + o + 0.15], [x + W * 0.6, yy + c + 0.85, z], [x - W * 0.6, yy + c + 0.85, z]]).poly([[x - W - 0.15, yy + c + 0.12, z], [x - W - 0.15, yy + c + 0.12, z + o + 0.15], [x - W * 0.6, yy + c + 0.85, z]]).poly([[x + W + 0.15, yy + c + 0.12, z + o + 0.15], [x + W + 0.15, yy + c + 0.12, z], [x + W * 0.6, yy + c + 0.85, z]]);
      } else casement(b, x, yy, a, c, z, lit(), r() < 0.45, false);
    });
    if (grand && f === 1 && r() < 0.6) { const bw = uw * 0.6; b.mat('ashlar').box(0, y + 0.02, z + 0.45, bw, 0.16, 0.95, 0.04); for (const x of [-bw / 2 + 0.3, bw / 2 - 0.3]) b.beam([x, y - 0.75, z - 0.05], [x, y + 0.02, z + 0.75], 0.18, 0.22); b.mat('iron', 0.8).box(0, y + 1.0, z + 0.88, bw, 0.06, 0.06).box(0, y + 0.25, z + 0.88, bw, 0.04, 0.04); for (let x = -bw / 2; x <= bw / 2 + 0.01; x += 0.17) b.box(x, y + 0.18, z + 0.88, 0.028, 0.95, 0.028); }
    y += fh;
  }

  // Freestanding buildings carry windows and masonry courses on every side.
  if (p.free) for (const [a, half, span] of [[Math.PI / 2, w / 2, d], [-Math.PI / 2, w / 2, d], [Math.PI, Z, w]] as const) {
    b.push().rotY(a); const n = Math.max(1, Math.floor(span / 2.6));
    for (let f = 0; f < floors; f++) for (let i = 0; i < n; i++) { const x = -span / 2 + ((i + 0.5) * span) / n, yy = f ? gh + (f - 1) * fh + 0.85 : 1.1; if (stone) { tracery(b, x, yy, 0.95, 1.6, half + 0.02, 2, lit(), false); b.mat('ashlar'); hood(b, x, yy, 0.95, 1.6, half, 1, 0.13); } else casement(b, x, yy, 1.05, 1.4, half + 0.14, lit(), r() < 0.4, false); }
    for (let f = 1; f < floors; f++) b.mat(stone ? 'ashlar' : 'timber', stone ? 1 : 0.6).box(0, gh + (f - 1) * fh - 0.1, half + 0.03, span, 0.2, 0.16, 0.04);
    b.mat('ashlar').box(0, 0, half + 0.06, span, 0.55, 0.22, 0.08); b.pop();
  }

  // Roof with a decorated gable to the street.
  const rise = uw * range(r, 0.78, 1.0), gd = Z + z, gz = (z - Z) / 2;
  b.push().move(0, 0, gz);
  const gable: V2[] = [[-uw / 2, y], [uw / 2, y], [0, y + rise]], gx = uw * 0.13, gy = y + rise * 0.22;
  b.mat(stone ? 'ashlar' : 'plaster'); if (!stone) b.tint(...pl0);
  b.extrude(gable, [rect(-gx, gy, gx, gy + gx * 2.3)], gd / 2 - 0.25, gd / 2, { edges: false }); b.push().rotY(Math.PI).extrude(gable, [], gd / 2 - 0.25, gd / 2, { back: false, edges: false }).pop();
  casement(b, 0, gy, gx * 2, gx * 2.3, gd / 2, lit(), false, stone);
  if (!stone) { b.mat('timber', 0.62); const g = gd / 2 + 0.03; b.beam([0, gy + gx * 2.3, g], [0, y + rise - 0.2, g], 0.15, 0.08); for (const s of [-1, 1]) { b.beam([s * uw * 0.3, y, g], [s * uw * 0.3, y + rise * 0.38, g], 0.14, 0.07); b.beam([s * uw * 0.44, y + 0.1, g], [s * uw * 0.2, y + rise * 0.55, g], 0.13, 0.06); } b.box(0, y - 0.05, g, uw, 0.2, 0.12); b.box(0, y + rise * 0.6, g, uw * 0.42, 0.14, 0.09); }
  if (stone) { b.mat('ashlar'); const n = 6; for (const s of [-1, 1]) for (let i = 0; i < n; i++) b.box(s * (uw / 2) * (1 - (i + 0.5) / n), y + (rise * i) / n, gd / 2 - 0.1, uw / 2 / n + 0.16, rise / n + 0.45, 0.42, 0.04); pinnacle(b, 0, y + rise, gd / 2 - 0.1, 0.36, 1.7); }
  gableRoof(b, uw, gd, y, rise, stone ? 0.08 : 0.42);
  // Chimney stack.
  const cx = (r() < 0.5 ? -1 : 1) * uw * 0.27, ch = y + rise * range(r, 0.95, 1.25), cz = -gd * range(r, 0.05, 0.3);
  b.mat(base, 0.8).box(cx, y - 0.4, cz, 0.95, ch - y + 0.4, 0.75, 0.05).box(cx, ch, cz, 1.15, 0.2, 0.95, 0.05); for (const q of [-0.22, 0.22]) b.mat('slate', 0.8).lathe(cx + q, cz, [[0.15, ch + 0.2], [0.12, ch + 0.75], [0.15, ch + 0.8]], 7);
  // Dormer.
  if (r() < 0.65) for (const s of [-1, 1]) { if (r() < 0.4) continue; const t = 0.3, dx = s * (uw / 2) * (1 - t), dy = y + rise * t; b.push().move(dx, dy, range(r, -0.1, 0.2) * gd).rotY((s * Math.PI) / 2); b.mat(stone ? 'ashlar' : 'timber', 0.75).box(0, -0.5, -0.4, 1.3, 1.75, 1.5); casement(b, 0, 0.1, 0.8, 0.95, 0.37, lit(), false, stone); b.push().move(0, 0, -0.55); gableRoof(b, 1.35, 1.8, 1.24, 1.05, 0.14, 'slate', false); b.mat('timber', 0.62).extrude([[-0.67, 1.24], [0.67, 1.24], [0, 2.25]], [], 0.8, 0.9); b.pop(); b.pop(); }
  b.pop();
  if (pl.tag) {
    // Hanging sign and door lanterns.
    const sx = doorX + dw / 2 + 0.75; b.mat('iron').beam([sx, gh - 0.55, Z], [sx, gh - 0.55, Z + 1.35], 0.05).beam([sx, gh - 1.05, Z], [sx, gh - 0.55, Z + 0.9], 0.04); b.mat('timber', 0.8).box(sx, gh - 1.5, Z + 0.85, 0.07, 0.75, 0.85, 0.02);
    for (const s of [-1, 1]) wallLantern(b, doorX + s * (dw / 2 + 0.42), 2.3, Z);
  }
  void parapet; b.grimeBase = null; b.uvShift = [0, 0];
}

export function wallLantern(b: MeshBuilder, x: number, y: number, z: number): void {
  b.mat('iron').beam([x, y + 0.42, z], [x, y + 0.42, z + 0.34], 0.035); lanternHead(b, x, y, z + 0.32, 0.75);
}
/** Glazed iron lantern head, hanging or standing. */
export function lanternHead(b: MeshBuilder, x: number, y: number, z: number, s: number): void {
  b.mat('iron').box(x, y, z, 0.3 * s, 0.05 * s, 0.3 * s).lathe(x, z, [[0.24 * s, y + 0.44 * s], [0.06 * s, y + 0.62 * s], [0.03 * s, y + 0.75 * s]], 4, false, Math.PI / 4);
  for (const a of [-1, 1]) for (const c of [-1, 1]) b.box(x + a * 0.13 * s, y, z + c * 0.13 * s, 0.025 * s, 0.45 * s, 0.025 * s);
  b.mat('flame').tint(0.55, 0.55, 0.55).lathe(x, z, [[0.1 * s, y + 0.08 * s], [0.115 * s, y + 0.2 * s], [0.09 * s, y + 0.38 * s]], 6);
}

export function buildForge(b: MeshBuilder, pl: Placement): void {
  const w = pl.p!.w, d = pl.p!.d, r = makeRng(pl.seed), X = w / 2;
  b.grimeBase = 0;
  b.mat('rubble').extrude(rect(-X, 0, X, 5.2), [], -d / 2, -d / 2 + 0.5); for (const s of [-1, 1]) b.push().rotY((s * Math.PI) / 2).extrude(rect(s > 0 ? -d / 2 : -d / 2, 0, s > 0 ? d / 2 : 0, 5.2), [], X - 0.5, X).pop();
  b.mat('flag', 0.7).quad([-X, 0.05, d / 2], [X, 0.05, d / 2], [X, 0.05, -d / 2], [-X, 0.05, -d / 2]);
  b.mat('timber', 0.6); for (let i = 0; i < 4; i++) { const x = -X + 0.3 + ((w - 0.6) * i) / 3; b.box(x, 0, d / 2 - 0.3, 0.32, 4.7, 0.32, 0.04).beam([x, 3.6, d / 2 - 0.3], [x + (i < 2 ? 0.95 : -0.95), 4.7, d / 2 - 0.3], 0.18); } b.box(0, 4.7, d / 2 - 0.3, w, 0.35, 0.4, 0.03).box(0, 4.9, 0, w, 0.25, 0.3);
  gableRoof(b, w, d, 5.2, 5.2, 0.6); b.mat('timber', 0.65).extrude([[-X, 5.2], [X, 5.2], [0, 10.4]], [rect(-0.7, 6.2, 0.7, 8)], d / 2 - 0.25, d / 2);
  // Hearth and hood.
  b.mat('ashlar', 0.75).box(-1.5, 0, -d / 2 + 1.8, 2.6, 1.15, 1.8, 0.08); b.poly([[-2.9, 2.5, -d / 2 + 2.8], [-0.1, 2.5, -d / 2 + 2.8], [-0.9, 5, -d / 2 + 1.4], [-2.1, 5, -d / 2 + 1.4]]).poly([[-2.9, 2.5, -d / 2 + 0.5], [-2.9, 2.5, -d / 2 + 2.8], [-2.1, 5, -d / 2 + 1.4], [-2.1, 5, -d / 2 + 0.5]]).poly([[-0.1, 2.5, -d / 2 + 2.8], [-0.1, 2.5, -d / 2 + 0.5], [-0.9, 5, -d / 2 + 0.5], [-0.9, 5, -d / 2 + 1.4]]); b.box(-1.5, 4.8, -d / 2 + 0.95, 1.3, 7.5, 1.1, 0.06);
  b.mat('ember'); for (let i = 0; i < 26; i++) b.box(-1.5 + (r() - 0.5) * 1.8, 1.1, -d / 2 + 1.8 + (r() - 0.5) * 1.1, 0.16, 0.1 + r() * 0.1, 0.16, 0.03);
  // Anvil on its stump, racks and quench barrel.
  b.mat('bark', 0.8).lathe(1.4, 0.5, [[0.36, 0], [0.32, 0.55], [0, 0.56]], 9); b.mat('iron').box(1.4, 0.56, 0.5, 0.28, 0.14, 0.34, 0.03).box(1.4, 0.7, 0.5, 0.18, 0.1, 0.24).box(1.4, 0.8, 0.5, 0.3, 0.17, 0.66, 0.03).lathe(1.4, 0.5, [[0, 0]], 3); b.tube([[1.4, 0.89, 0.8], [1.4, 0.92, 1.05], [1.4, 0.96, 1.2]], [0.11, 0.07, 0.01], 7);
  barrel(b, 0.4, -1.4, 0, 0.9); b.mat('timber', 0.6).box(3.8, 1.1, -d / 2 + 0.75, 3.2, 0.08, 0.35).box(3.8, 2, -d / 2 + 0.7, 3.2, 0.08, 0.2); b.mat('steel'); for (let i = 0; i < 7; i++) { const x = 2.5 + i * 0.42; b.box(x, 1.2, -d / 2 + 0.72, 0.055, 1.05, 0.015); b.mat('leather', 0.6).box(x, 2.25, -d / 2 + 0.72, 0.045, 0.22, 0.045); b.mat('steel').box(x, 2.23, -d / 2 + 0.72, 0.24, 0.04, 0.05); }
  wallLantern(b, -X + 0.35, 2.6, d / 2); b.grimeBase = null;
}
export function barrel(b: MeshBuilder, x: number, z: number, y: number, h: number): void {
  const R = h * 0.36; b.mat('timber', 0.78).lathe(x, z, [[R * 0.82, y], [R, y + h * 0.35], [R, y + h * 0.65], [R * 0.82, y + h]], 14); b.lathe(x, z, [[R * 0.78, y + h - 0.05], [0, y + h - 0.05]], 14, false); b.mat('iron'); for (const t of [0.12, 0.32, 0.68, 0.88]) { const q = R * (t < 0.3 || t > 0.7 ? 0.9 : 0.99) + 0.012; b.lathe(x, z, [[q, y + h * t - 0.025], [q, y + h * t + 0.025]], 14); }
}
