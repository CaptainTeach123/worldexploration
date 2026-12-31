import type { MeshBuilder, V2, V3 } from '@nocturne/engine/renderer/meshBuilder';
import { range, type Rng } from '@tln/shared/math';
import type { Placement } from '@tln/game/world/types';
import { candles } from '../../../apps/client/src/kit/church';
import { archPath, bed, blocks, buttress, corbels, gableRoof, gapOf, gargoyle, grow, hood, iron, masonry, parapet, pinnacle, rect, reveal, shift, soffit, stoneTone, string, tracery } from '../../../apps/client/src/kit/gothic';
import { board, lanternHead, oak, wood } from '../../../apps/client/src/kit/house';
import { chain, spike } from '../dressing/kit/iron';
import { figure } from '../dressing/kit/mourning';

/*
 * What stands up, leans out and reaches across in the streets. The camera looks down from the height of the roofs, so tops are
 * worked hardest: ridges, cresting, moss and nests. Nothing crosses a street below 4.2 m, and the two things that carry their own
 * weight, stairs and piers, have a cap of stone inside at the height of the hip, where the cutaway shortens them.
 */
type Build = (b: MeshBuilder, r: Rng, pl: Placement) => void;
const TAU = Math.PI * 2, HIP = 0.88;
/** Height of the lanterns below the bridges. The light itself burns a little higher. */
export const LANTERN = 3.35;
/** The shafts below the ends of the eight: how far from the middle of the bridge, and up to where. */
export const SHAFTS: [deep: number, top: number][] = [[0.24, 3.24], [0.86, 3.2], [0.42, 3.2], [0.22, 3.2], [0.52, 3.2], [0.8, 3.44], [0.46, 3.2], [0.78, 3.2]];
const stone = (b: MeshBuilder, r: Rng, k = 1): MeshBuilder => { b.uvShift = [r() * 9, r() * 9]; return b.mat(b.close ? 'dressed' : 'ashlar').tint(...stoneTone(r, k, 0.6)); };
const both = (b: MeshBuilder, f: () => void): void => { for (const q of [0, Math.PI]) { b.push().rotY(q); f(); b.pop(); } };

/** A flat pointed arch from (-w/2, spring) to (w/2, spring), left to right, as `archPath` runs. */
const flatArch = (w: number, spring: number, rise: number, n = 10): V2[] => Array.from({ length: n * 2 + 1 }, (_, i): V2 => { const t = i / n - 1, a = Math.abs(t); return [(t * w) / 2, spring + rise * (0.72 * (1 - a ** 2.4) + 0.28 * (1 - a))]; });

/** The leaves of the kit stay behind when a bridge fades, so ivy that grows on one gets leaves of its own. */
function own(b: MeshBuilder, f: () => void): void {
  const bufs = (b as unknown as { bufs: Map<string, unknown> }).bufs, kept = bufs.get('leaf_ivy'), mine = bufs.get('leaf_span'); bufs.delete('leaf_ivy'); if (mine) bufs.set('leaf_ivy', mine);
  f(); const made = bufs.get('leaf_ivy'); bufs.delete('leaf_ivy'); if (made) bufs.set('leaf_span', made); if (kept) bufs.set('leaf_ivy', kept); b.mat('dressed');
}
/** Leaves out triangles that lie in the wall behind a thing, with all three corners where `hidden` holds. */
function sparing(b: MeshBuilder, hidden: (x: number, y: number, z: number) => boolean, f: () => void): void {
  const bufs = (b as unknown as { bufs: Map<string, { p: number[]; i: number[] }> }).bufs, had = new Map([...bufs].map(([k, q]) => [k, q.i.length])); f();
  for (const [k, q] of bufs) { const from = had.get(k) ?? 0, kept: number[] = []; for (let i = from; i < q.i.length; i += 3) { const t = q.i.slice(i, i + 3); if (!t.every((v) => hidden(q.p[v * 3], q.p[v * 3 + 1], q.p[v * 3 + 2]))) kept.push(...t); } q.i.length = from; for (const v of kept) q.i.push(v); }
}
/** Moss and small leaves that spill over an edge along local X at height `y`. */
function spill(b: MeshBuilder, r: Rng, x0: number, x1: number, y: number, z: number, n: number): void {
  own(b, () => { for (let i = 0; i < n; i++) { const x = range(r, x0, x1), l = range(r, 0.2, 0.9), m = b.close ? 6 : 2; for (let k = 0; k < m; k++) { const t = k / m, s = range(r, 0.26, 0.42) * (b.close ? 1 : 1.5); b.mat('leaf_ivy', range(r, 0.45, 0.95)).card(x + (r() - 0.5) * 0.3, y + 0.12 - l * t, z + 0.03 + r() * 0.08, s, s, (r() - 0.5) * 1.6, Math.PI + 0.3 + (r() - 0.4) * 0.7, [x, y - l * 0.5, z - 0.4], 0, 0.2); } } });
}
/** Droppings and a nest of twigs, where crows sit. */
function roost(b: MeshBuilder, r: Rng, x: number, y: number, z: number): void {
  const n = b.close ? 26 : 8; for (let i = 0; i < n; i++) { const a = r() * TAU, d = range(r, 0.1, 0.24), e = a + range(r, 1.2, 2); b.mat('timber').tint(0.34, 0.3, 0.25).beam([x + Math.sin(a) * d, y + r() * 0.1, z + Math.cos(a) * d], [x + Math.sin(e) * d * 1.2, y + 0.04 + r() * 0.12, z + Math.cos(e) * d * 1.2], 0.014); }
}
/** Two crows' worth of black on a ridge: hunched, beak along `turn`. */
function crow(b: MeshBuilder, x: number, y: number, z: number, turn: number): void {
  b.push().move(x, y, z).rotY(turn); b.mat('dark').tube([[0, 0.05, -0.22], [0, 0.1, -0.1], [0, 0.17, 0.04], [0, 0.26, 0.09], [0, 0.26, 0.15], [0, 0.24, 0.23]], [0.02, 0.06, 0.08, 0.05, 0.035, 0.006], b.close ? 8 : 5, { cap: true }); for (const s of [-1, 1]) b.beam([s * 0.03, 0, 0.02], [s * 0.03, 0.12, 0], 0.012); b.pop();
}

interface Vault { L: number; T: number; spring: number; rise: number; top: (x: number) => number; band?: number; shade?: number }
/** A wall of stone over a flat arch: courses on both faces, dressed ring, underside, and brackets on which it rests. Returns the arch. */
function vault(b: MeshBuilder, r: Rng, o: Vault): V2[] {
  const { L, T } = o, inner = flatArch(L - 0.5, o.spring, o.rise), H = L / 2, tops: V2[] = Array.from({ length: 13 }, (_, i): V2 => { const x = H - (L * i) / 12; return [x, o.top(x)]; });
  bed(b, 'ashlar', o.shade ?? 0.95, [[-H, o.spring], ...inner, [H, o.spring], ...tops], [], -T / 2 + (b.close ? 0.012 : 0), T / 2);
  // The outline is broken at the top, so each course looks up how far it may run.
  const reach = (y: number): [number, number] => { let e = 0; for (let x = H; x > 0; x -= 0.12) if (o.top(x) >= y) { e = x; break; } return [-e, e]; };
  const gap = gapOf(inner, (o.band ?? 0.34) * 0.8), high = Math.max(...tops.map((t) => t[1]));
  both(b, () => { masonry(b, r, { x0: -H, x1: H, y0: o.spring, y1: high, z: T / 2, gaps: [gap], span: reach, course: [0.24, 0.36], long: [0.4, 0.9], shade: o.shade ?? 0.95 }); blocks(b, r, inner, o.band ?? 0.34, T / 2 - 0.1, T / 2 + 0.05, { len: 0.34, bevel: 0.022, tie: 0.18 }); if (b.close) b.mat('dressed', 1.02).tube(grow(inner, 0.02).map(([x, y]): V3 => [x, y, T / 2 - 0.02]), inner.map(() => 0.045), 6); });
  soffit(b, r, inner, -T / 2 + 0.03, T / 2 - 0.03, 0.4, 0.9);
  // Three stones step out of each front and carry the foot of the arch.
  for (const s of [-1, 1]) for (let k = 0; k < 3; k++) stone(b, r, 0.95 - k * 0.05).box(s * (H - 0.05 - (0.48 - k * 0.15) / 2 + 0.12), o.spring - 0.26 * (k + 1), 0, 0.48 - k * 0.15, 0.25, T * (0.96 - k * 0.12), 0.04, false);
  b.uvShift = [0, 0]; return inner;
}
/** The two ends of a room over the street, walled up. The cutaway shows them where the house to which they lead has sunk. */
function ends(b: MeshBuilder, r: Rng, L: number, T: number, y0: number, y1: number, rise: number): void {
  const w = T / 2, p: V2[] = [[-w, y0], [w, y0], [w, y1], [0, y1 + rise], [-w, y1]], at = (y: number): [number, number] => { const e = y < y1 ? w : w * (1 - (y - y1) / rise); return [-e, e]; };
  for (const s of [-1, 1]) { b.push().rotY((s * Math.PI) / 2); bed(b, 'ashlar', 1.05, p, [], L / 2 - 0.2, L / 2); masonry(b, r, { x0: -w, x1: w, y0, y1: y1 + rise - 0.2, z: L / 2, span: at, course: [0.22, 0.32], long: [0.35, 0.8], shade: 1.08 }); b.pop(); }
}
/** Coping stones along the top of a wall over the street. */
function coping(b: MeshBuilder, r: Rng, x0: number, x1: number, y: (x: number) => number, w: number, h = 0.16): void {
  const n = Math.max(1, Math.round((x1 - x0) / (b.close ? 0.62 : 2.4))), d = (x1 - x0) / n;
  for (let i = 0; i < n; i++) { const x = x0 + (i + 0.5) * d, a = y(x - d / 2), c = y(x + d / 2); b.push().move(x, (a + c) / 2 - 0.02, 0).rotZ(Math.atan2(c - a, d)); stone(b, r, 1.08).box(0, 0, 0, Math.hypot(d, c - a) - 0.012, h, w * (0.98 + r() * 0.04), 0.035, false); b.pop(); } b.uvShift = [0, 0];
}
/** A saint in a small house of stone that hangs on a wall: bracket, two shafts, gable and spirelet. Local +Z looks out. */
function niche(b: MeshBuilder, r: Rng, y: number, z: number, k = 1, lit = true): void {
  b.push().move(0, y, z).scale(k); const w = 0.62, h = 1.25;
  for (let i = 0; i < 3; i++) stone(b, r, 0.9 - i * 0.06).box(0, -0.16 * (i + 1), 0.2 - i * 0.05, w + 0.1 - i * 0.18, 0.155, 0.46 - i * 0.12, 0.035, false);
  b.mat(b.close ? 'block' : 'ashlar', 0.34).extrude(shift(archPath(w, h + 0.1, 1.05, 4), 0, 0), [], 0, 0.02, { back: false }); for (const s of [-1, 1]) { stone(b, r, 1.02).box(s * (w / 2 + 0.03), 0, 0.27, 0.09, h * 0.72, 0.1, 0.02, false); pinnacle(b, s * (w / 2 + 0.03), h * 0.72, 0.3, 0.12, 0.72); }
  stone(b, r, 1.05).moulding(shift(archPath(w, h * 0.98, 1.05, 4), 0, 0), 0.09, 0.02, 0.36); stone(b, r, 1.08).prism([[-w / 2 - 0.1, h * 0.86], [w / 2 + 0.1, h * 0.86], [0, h * 1.62]], 0.04, 0.33, 0.03, { sides: true });
  pinnacle(b, 0, h * 1.45, 0.18, 0.16, 0.8); b.push().move(0, 0.02, 0.17); figure(b, r, 0.98, Math.floor(r() * 3)); b.pop();
  if (lit) { b.push().move(0.2, 0, 0.36).scale(0.55); candles(b, 0, 0, 0, r, 4); b.pop(); } b.pop(); b.uvShift = [0, 0];
}
/** Small lancet in a wall of `z`, leaded, with a light behind it. */
function lancet(b: MeshBuilder, r: Rng, x: number, y: number, w: number, h: number, z: number, lit: number): ReturnType<typeof gapOf> {
  const p = shift(archPath(w, h, 1.1, 4), x, y); b.mat('pane').tint(lit, lit, lit).extrude(p, [], z - 0.16, z - 0.13, { back: false, edges: false }); const g = reveal(b, r, p, z, 0.13, { splay: 0.06, band: 0.12, proud: 0.03, len: 0.24 });
  iron(b, 0.5); for (let k = 1; k * 0.3 < h; k++) b.box(x, y + k * 0.3, z - 0.11, w, 0.014, 0.014); return g;
}

// --- The seven that cross a street. Local X runs from front to front, and the origin lies on the paving in the middle. ------------------

const SPANS: ((b: MeshBuilder, r: Rng, L: number) => void)[] = [
  // 0: flying buttress. One rib that climbs from the left to the right, with pierced cresting on its back.
  (b, r, L) => {
    const H = L / 2, T = 0.7, back = (x: number): number => 5.55 + ((x + H) / L) * 1.5, inner = flatArch(L - 0.4, 4.05, 1.0).map(([x, y]): V2 => [x, y + ((x + H) / L) * 0.55]);
    bed(b, 'ashlar', 0.95, [[-H, 4], ...inner, [H, 4.6], [H, back(H)], [-H, back(-H)]], [], -T / 2 + 0.012, T / 2);
    for (const s of [-1, 1]) { b.push(); if (s < 0) b.rotY(Math.PI); const flip = (p: V2[]): V2[] => (s < 0 ? p.map(([x, y]): V2 => [-x, y]).reverse() : p), run = flip(inner), top = (x: number): number => back(s * x); masonry(b, r, { x0: -H, x1: H, y0: 4, y1: 7, z: T / 2, gaps: [gapOf(run, 0.24)], top: (x) => top(x) - 0.12, course: [0.24, 0.36], long: [0.4, 0.8], shade: 0.95 }); blocks(b, r, run, 0.3, T / 2 - 0.1, T / 2 + 0.05, { len: 0.34, bevel: 0.022, tie: 0.18 }); b.pop(); }
    soffit(b, r, inner, -T / 2 + 0.03, T / 2 - 0.03, 0.4, 0.9); coping(b, r, -H, H, back, T + 0.18, 0.17);
    // Cresting: a row of pierced trefoils that throws lace on the street, and three pinnacles.
    const n = Math.round(L / 0.62); for (let i = 0; i < n; i++) { const x = -H + 0.4 + ((L - 0.8) * (i + 0.5)) / n, y = back(x) + 0.13; b.mat(b.close ? 'block' : 'ashlar', 1.05); b.push().move(x, y, 0); b.moulding(shift(archPath(0.43, 0.62, 1.05, 3), 0, 0), 0.075, -0.07, 0.07); both(b, () => b.moulding([[-0.12, 0.2], [0, 0.34], [0.12, 0.2], [0, 0.06]], 0.045, 0, 0.05, true)); b.lathe(0, 0, [[0.05, 0.62], [0.085, 0.69], [0.03, 0.75], [0, 0.84]], 5); b.pop(); }
    for (const x of [-H + 0.55, 0.4, H - 0.55]) pinnacle(b, x, back(x) - 0.1, 0, 0.42, 1.9);
    if (b.close) both(b, () => { gargoyle(b, -H * 0.42, back(-H * 0.42) - 0.42, T / 2, 0.62); }); spill(b, r, -H + 0.2, H - 0.2, 5.7, T / 2, 7); crow(b, 1.7, back(1.7) + 0.95, 0, 0.6); crow(b, -2.1, back(-2.1) + 0.95, 0, 2.4);
    for (const s of [-1, 1]) for (let k = 0; k < 3; k++) stone(b, r, 0.92).box(s * (H - 0.17 + k * 0.05), 3.74 + (s > 0 ? 0.55 : 0) - 0.26 * k, 0, 0.44 - k * 0.12, 0.25, T * 0.94, 0.04, false); b.uvShift = [0, 0];
  },
  // 1: covered bridge, timber over a stone arch, with a steep roof of slate and three lancets on either side.
  (b, r, L) => {
    const T = 2.4, H = L / 2; vault(b, r, { L, T, spring: 3.95, rise: 0.62, top: () => 4.95 }); string(b, -H, H, 4.86, T / 2, 1.1); b.push().rotY(Math.PI); string(b, -H, H, 4.86, T / 2, 1.1); b.pop();
    const y0 = 5.05, y1 = 6.15; b.mat('dark').box(0, y0, 0, L - 0.7, y1 - y0, T - 0.5);
    both(b, () => {
      const wins = [-H * 0.55, 0, H * 0.55], lit = [0.05, 1.15, 0.02];
      b.push().move(0, 0, T / 2 - 0.06); bed(b, 'plaster', 0.8, rect(-H, y0, H, y1), wins.map((x) => shift(archPath(0.62, 0.86, 1.1, 4), x, y0 + 0.14)), -0.16, 0); if (b.close) b.mat('plaster').tint(0.62, 0.58, 0.5).extrude(rect(-H, y0, H, y1), wins.map((x) => shift(archPath(0.86, 1, 1.1, 4), x, y0 + 0.1)), -0.03, 0.004, { back: false, edges: false });
      wins.forEach((x, i) => { b.mat('pane').tint(lit[i], lit[i], lit[i]).extrude(shift(archPath(0.62, 0.86, 1.1, 4), x, y0 + 0.14), [], -0.15, -0.12, { back: false, edges: false }); b.mat(b.close ? 'hewn' : 'timber').tint(0.42, 0.38, 0.33).moulding(shift(archPath(0.62, 0.86, 1.1, 4), x, y0 + 0.14), 0.1, -0.05, 0.06); iron(b, 0.5).box(x, y0 + 0.14, -0.08, 0.03, 0.84, 0.03).box(x, y0 + 0.5, -0.08, 0.6, 0.03, 0.03); });
      const post = (x: number, w = 0.17): void => { board(b, oak(r, 0.85)).hewn([x, y0, 0.03], [x, y1, 0.03], w, 0.1, r, { ends: false, back: false }); };
      for (let i = 0; i <= 8; i++) post(-H + 0.09 + ((L - 0.18) * i) / 8 + (i % 4 ? (r() - 0.5) * 0.12 : 0)); for (const y of [y0 + 0.05, y1 - 0.06]) board(b, oak(r, 0.8)).hewn([-H, y, 0.05], [H, y, 0.05], 0.17, 0.12, r, { ends: false, back: false });
      for (const s of [-1, 1]) for (const q of [0.24, 0.8]) board(b, oak(r, 0.85)).hewn([s * H * (q - 0.14), y0 + 0.08, 0.02], [s * H * (q + 0.1), y1 - 0.1, 0.02], 0.12, 0.07, r, { ends: false, back: false });
      b.pop();
    });
    b.push().rotY(Math.PI / 2); gableRoof(b, T, L - 0.5, y1, 1.35, 0.32, 'slate', true, [0.8, 0.84, 0.92], 71); b.pop();
    ends(b, r, L - 0.02, T - 0.06, 4.9, y1, 1.2);
    // A cresting of iron along the ridge, a hatch that somebody left open, moss and a nest.
    spike(b, 1.2); for (let i = 0; i < 17; i++) { const x = -H + 0.7 + ((L - 1.4) * i) / 16; b.lathe(x, 0, [[0.014, 7.4], [0.014, 7.66], [0.05, 7.72], [0.014, 7.78], [0, 7.92]], 4, false); if (i < 16 && b.close) b.tube(Array.from({ length: 6 }, (_, k): V3 => { const a = Math.PI * (k / 5); return [x + 0.29 * (1 - Math.cos(a)) * ((L - 1.4) / 16 / 0.58), 7.44 + Math.sin(a) * 0.17, 0]; }), Array(6).fill(0.011) as number[], 4); }
    b.push().move(-2.1, 6.72, 0.72).rotX(0.84); wood(b, oak(r, 0.55)).box(0, 0, 0, 0.74, 0.06, 0.74, 0.01, false); b.mat('dark').box(0, 0.055, 0, 0.56, 0.018, 0.56); b.push().move(0, 0.06, -0.33).rotX(-1.05); wood(b, oak(r, 0.8)).box(0, 0, 0.32, 0.66, 0.045, 0.64, 0.01, false); b.pop().pop();
    roost(b, r, 2.3, 7.36, 0.12); crow(b, 1.6, 7.45, 0, 1.4); for (const s of [-1, 1]) { b.push(); if (s < 0) b.rotY(Math.PI); spill(b, r, -H + 0.3, H - 0.3, 5.0, T / 2 + 0.08, 6); b.pop(); }
  },
  // 2: pointed arch of stone on the way to the square. Four beasts, a lantern below the crown.
  (b, r, L) => {
    const H = L / 2, T = 1.2, top = (x: number): number => 6.15 + 0.85 * Math.max(0, 1 - Math.abs(x) / 2.2); vault(b, r, { L, T, spring: 3.95, rise: 1.45, top });
    coping(b, r, -H, -2.2, top, T + 0.22); coping(b, r, 2.2, H, top, T + 0.22); coping(b, r, -2.2, 0, top, T + 0.22); coping(b, r, 0, 2.2, top, T + 0.22);
    for (const s of [-1, 1]) { b.push(); if (s < 0) b.rotY(Math.PI); string(b, -H, H, 5.82, T / 2, 1); corbels(b, -H, H, 5.84, T / 2, 0.62, 0.8); for (const x of [-H * 0.62, H * 0.62]) gargoyle(b, x, 5.5, T / 2, 0.8); b.push().move(0, 6.22, T / 2 + 0.02); stone(b, r, 1.1).moulding(Array.from({ length: 10 }, (_, i): V2 => [Math.cos(i * 0.6283) * 0.34, Math.sin(i * 0.6283) * 0.34]), -0.08, -0.04, 0.07, true); b.pop(); spill(b, r, -H + 0.2, H - 0.2, 6.2, T / 2 + 0.12, 5); b.pop(); }
    for (const x of [-H + 0.75, -2.35, 2.35, H - 0.75]) pinnacle(b, x, top(x) + 0.08, 0, 0.46, 2.0); pinnacle(b, 0, 7.02, 0, 0.5, 1.9);
    crow(b, 1.4, 6.62, 0.1, 0.4); crow(b, 1.75, 6.52, -0.15, 2.8);
  },
  // 3: two half arches that meet in a carved boss with a spire above it: the gate to the square.
  (b, r, L) => {
    const H = L / 2, T = 0.62, back = (x: number): number => 5.45 + 1.15 * (1 - Math.abs(x) / H) ** 1.35, inner = flatArch(L - 0.4, 4.0, 1.35);
    bed(b, 'ashlar', 0.98, [[-H, 3.95], ...inner, [H, 3.95], ...Array.from({ length: 17 }, (_, i): V2 => { const x = H - (L * i) / 16; return [x, back(x)]; })], [], -T / 2 + 0.012, T / 2);
    both(b, () => { masonry(b, r, { x0: -H, x1: H, y0: 3.95, y1: 6.6, z: T / 2, gaps: [gapOf(inner, 0.22)], top: (x) => back(x) - 0.1, course: [0.22, 0.32], long: [0.35, 0.7] }); blocks(b, r, inner, 0.28, T / 2 - 0.1, T / 2 + 0.05, { len: 0.32, bevel: 0.02, tie: 0.2 }); if (b.close) for (const s of [-1, 1]) gargoyle(b, s * H * 0.55, back(H * 0.55) - 0.5, T / 2, 0.6); }); soffit(b, r, inner, -T / 2 + 0.03, T / 2 - 0.03, 0.4, 0.9);
    coping(b, r, -H, 0, back, T + 0.18); coping(b, r, 0, H, back, T + 0.18);
    for (const s of [-1, 1]) for (let i = 1; i < 7; i++) { const x = (s * H * i) / 7, y = back(x) + 0.12; b.mat(b.close ? 'dressed' : 'ashlar', 1.05).tube([[x, y, 0], [x - s * 0.02, y + 0.16, 0], [x + s * 0.12, y + 0.3, 0], [x + s * 0.24, y + 0.26, 0]], [0.07, 0.085, 0.075, 0.03], b.close ? 6 : 4, { cap: true }); }
    // The boss hangs below the crown, and carries the spire.
    stone(b, r, 1.05).lathe(0, 0, [[0.03, 4.4], [0.14, 4.48], [0.1, 4.56], [0.3, 4.76], [0.5, 5.02], [0.52, 5.3], [0.62, 5.42], [0.62, 6.5]], 8, false, Math.PI / 8); for (let q = 0; q < 4; q++) { b.push().rotY((q * Math.PI) / 2); hood(b, 0, 5.5, 0.5, 0.92, 0.57, 1, 0.07); b.mat('dark').extrude(shift(archPath(0.46, 0.86, 1.05, 3), 0, 5.5), [], 0.56, 0.592, { back: false }); pinnacle(b, 0.5, 6.2, 0.5, 0.2, 1.15); b.pop(); }
    pinnacle(b, 0, 6.4, 0, 0.72, 3.0); spill(b, r, -H + 0.2, -0.8, 5.7, T / 2 + 0.05, 4); spill(b, r, 0.8, H - 0.2, 5.7, T / 2 + 0.05, 4); for (const s of [-1, 1]) for (let k = 0; k < 3; k++) stone(b, r, 0.95).box(s * (H - 0.17 + k * 0.05), 3.7 - 0.26 * k, 0, 0.44 - k * 0.12, 0.25, T * 0.94, 0.04, false); b.uvShift = [0, 0];
  },
  // 4: arch with a shrine room above it. A light burns there for whoever walks below.
  (b, r, L) => {
    const H = L / 2, T = 1.9, W = 1.45, y0 = 5.35, y1 = 6.5; vault(b, r, { L, T: 1.5, spring: 3.95, rise: 0.9, top: () => 5.3 }); for (const s of [-1, 1]) { coping(b, r, s < 0 ? -H : W, s < 0 ? -W : H, () => 5.3, 1.7); b.push(); if (s < 0) b.rotY(Math.PI); parapet(b, -H + 0.1, -W, 5.42, 0.68, 0.62); parapet(b, W, H - 0.1, 5.42, 0.68, 0.62); corbels(b, -W, W, y0, 0.75, 0.5, 0.75); b.pop(); }
    stone(b, r, 0.9).box(0, y0 - 0.04, 0, W * 2 + 0.24, 0.16, T + 0.2, 0.04, false); b.mat('dark').box(0, y0, 0, W * 2 - 0.5, y1 - y0, T - 0.5);
    for (let q = 0; q < 4; q++) { const w = q % 2 ? T : W * 2, d = q % 2 ? W : T / 2; b.push().rotY((q * Math.PI) / 2); const p = shift(archPath(w * 0.5, 0.98, 1.0, 5), 0, y0 + 0.16); bed(b, 'ashlar', 1, rect(-w / 2, y0, w / 2, y1), [b.close ? grow(p, 0.06) : p], d - 0.2, d, { edges: false }); const g = reveal(b, r, p, d, 0.16, { splay: 0.06, band: 0.14, proud: 0.03, len: 0.24 }); masonry(b, r, { x0: -w / 2, x1: w / 2, y0: y0 + 0.02, y1, z: d, gaps: [g], course: [0.2, 0.3], long: [0.3, 0.6] }); tracery(b, 0, y0 + 0.16, w * 0.5, 0.98, d - 0.16, q % 2 ? 1 : 2, q % 2 ? 0.25 : 1.2); b.moulding([[-w / 2, y1], [0, y1 + 0.95 * (q % 2 ? 0.6 : 1)], [w / 2, y1]], 0.12, d - 0.12, d + 0.08); b.pop(); }
    b.push().rotY(Math.PI / 2); gableRoof(b, T, W * 2, y1, 1.05, 0.12, 'slate', true, [0.78, 0.82, 0.9], 33); b.pop(); for (const [x, z] of [[-W, -T / 2], [W, -T / 2], [-W, T / 2], [W, T / 2]]) pinnacle(b, x, y1 - 0.35, z, 0.26, 1.5); pinnacle(b, 0, 7.4, 0, 0.3, 1.4); spill(b, r, -H + 0.2, -W, 5.4, 0.86, 4); spill(b, r, W, H - 0.2, 5.4, 0.86, 4); roost(b, r, -2.9, 5.46, 0.1);
  },
  // 5: bridge of old timber that has sagged for a hundred years.
  (b, r, L) => {
    const H = L / 2, T = 1.9, y = (x: number): number => 4.72 - 0.2 * (1 - (x / H) ** 2), n = b.close ? 24 : 6;
    for (const z of [-0.8, 0, 0.8]) for (let i = 0; i < 4; i++) { const a = -H + (L * i) / 4, c = a + L / 4; wood(b, oak(r, 0.6)).hewn([a, y(a) - 0.16, z], [c, y(c) - 0.16, z], 0.2, 0.24, r, { ends: false }); }
    for (let i = 0; i < n; i++) { const x = -H + ((i + 0.5) * L) / n; if (b.close && r() < 0.04) continue; b.push().move(x, y(x), (r() - 0.5) * 0.06).rotZ((-0.4 * x) / H ** 2).rotY((r() - 0.5) * 0.05); wood(b, oak(r, range(r, 0.6, 1))).box(0, 0, 0, L / n - 0.02, 0.05, T, 0.01, false); b.pop(); }
    for (const s of [-1, 1]) {
      for (const e of [-1, 1]) { wood(b, oak(r, 0.62)).hewn([e * H, 3.65, s * 0.8], [e * (H - 1.9), y(H - 1.9) - 0.26, s * 0.8], 0.17, 0.17, r, { bow: [0, 0.12, 0] }); stone(b, r, 0.9).box(e * (H - 0.08), 3.42, s * 0.8, 0.42, 0.28, 0.36, 0.05, false); }
      for (let i = 0; i <= 5; i++) { const x = -H + 0.12 + ((L - 0.24) * i) / 5; wood(b, oak(r, 0.75)).hewn([x, y(x) - 0.1, s * (T / 2 - 0.08)], [x + (r() - 0.5) * 0.05, y(x) + 1.42, s * (T / 2 - 0.08)], 0.13, 0.13, r); }
      const m = b.close ? 30 : 6; for (let i = 0; i < m; i++) { const x = -H + 0.1 + ((i + 0.5) * (L - 0.2)) / m; if (r() < 0.06) continue; const h = 0.74 + (r() - 0.5) * 0.06, k = range(r, 0.6, 1.05); b.push().move(x, y(x) + 0.05, s * (T / 2 - 0.02)).rotZ((r() - 0.5) * 0.05); board(b, oak(r, k)).box(0, 0, 0, (L - 0.2) / m - 0.012, h, 0.03, 0.006); b.pop(); }
      for (let i = 0; i < 4; i++) { const a = -H + (L * i) / 4, c = a + L / 4; wood(b, oak(r, 0.8)).hewn([a, y(a) + 0.84, s * (T / 2 - 0.05)], [c, y(c) + 0.84, s * (T / 2 - 0.05)], 0.1, 0.14, r, { ends: false }); }
    }
    b.push().move(0, -0.12, 0).rotY(Math.PI / 2).rotX(0); gableRoof(b, T, L - 0.5, 6.05, 1.0, 0.34, 'slate', true, [1.02, 0.86, 0.74], 19); b.pop();
    ends(b, r, L - 0.02, T - 0.3, 4.75, 5.95, 0.85);
    // Rags hang from its side.
    for (const x of [-1.7, -1.35, 2.2]) b.mat('cloth').tint(0.22, 0.2, 0.17).tube([[x, 4.6, T / 2 + 0.06], [x + 0.03, 4.4, T / 2 + 0.08], [x - 0.02, 4.22, T / 2 + 0.07]], [0.05, 0.075, 0.02], 6, { flat: 0.4 }); roost(b, r, -2.2, 6.86, 0.2); crow(b, 0.9, 6.92, 0, 3.6); spill(b, r, -H + 0.2, H - 0.2, 4.72, T / 2, 6);
  },
  // 6: pointed arch with battlements, the way in from the square. Two saints look down.
  (b, r, L) => {
    const H = L / 2, T = 1.3; vault(b, r, { L, T, spring: 3.95, rise: 1.25, top: () => 5.95 }); coping(b, r, -H, H, () => 5.95, T + 0.26);
    for (const s of [-1, 1]) { b.push(); if (s < 0) b.rotY(Math.PI); string(b, -H, H, 5.7, T / 2, 1); corbels(b, -H, H, 5.72, T / 2, 0.55, 0.8); const n = 6; for (let i = 0; i < n; i++) { const x = -H + ((i + 0.5) * L) / n; for (let k = 0; k < 2; k++) stone(b, r, 1).box(x, 6.09 + k * 0.3, T / 2 - 0.12, L / n * 0.56, 0.294, 0.3, 0.03, false); stone(b, r, 1.12).box(x, 6.69, T / 2 - 0.12, L / n * 0.66, 0.1, 0.42, 0.04, false); } for (const x of [-H * 0.5, H * 0.5]) { b.push().move(x, 0, 0); niche(b, r, 4.98, T / 2 - 0.02, 0.5, false); b.pop(); } spill(b, r, -H + 0.2, H - 0.2, 6.0, T / 2 + 0.12, 5); b.pop(); }
    pinnacle(b, 0, 6.09, 0, 0.5, 1.9); for (const x of [-H + 0.5, H - 0.5]) pinnacle(b, x, 6.09, 0, 0.42, 1.6); crow(b, -1.4, 6.8, T / 2 - 0.12, 1);
  },
  // 7: stone passage with barred windows, from one house of the sick to the other.
  (b, r, L) => {
    const H = L / 2, T = 2.2, y1 = 6.35; vault(b, r, { L, T, spring: 3.95, rise: 0.55, top: () => 4.85 }); b.mat('dark').box(0, 4.9, 0, L - 0.7, y1 - 4.95, T - 0.6);
    both(b, () => { const wins = [-H * 0.6, -H * 0.2, H * 0.2, H * 0.6], holes = wins.map((x) => shift(archPath(0.46, 0.78, 1.1, 4), x, 5.2)); bed(b, 'ashlar', 0.85, rect(-H, 4.85, H, y1), holes.map((h) => (b.close ? grow(h, 0.06) : h)), T / 2 - 0.2, T / 2, { edges: false }); const gaps = wins.map((x, i) => lancet(b, r, x, 5.2, 0.46, 0.78, T / 2, i === 1 ? 0.5 : 0.02)); masonry(b, r, { x0: -H, x1: H, y0: 4.86, y1, z: T / 2, gaps, course: [0.22, 0.32], long: [0.35, 0.8], shade: 0.86 }); spike(b, 1); for (const x of wins) { for (const e of [-0.12, 0, 0.12]) b.box(x + e, 5.18, T / 2 + 0.05, 0.022, 0.8, 0.022); for (const y of [5.4, 5.68]) b.box(x, y, T / 2 + 0.05, 0.5, 0.025, 0.03); } string(b, -H, H, 4.82, T / 2, 1); corbels(b, -H, H, 4.84, T / 2, 0.7, 0.8); if (b.close) for (const s of [-1, 1]) gargoyle(b, s * H * 0.8, 6.0, T / 2, 0.55); spill(b, r, -H + 0.2, H - 0.2, 4.9, T / 2 + 0.1, 5); });
    ends(b, r, L - 0.02, T - 0.06, 4.8, y1, 0.7);
    // Slabs of stone for a roof, laid like the lid of a chest.
    b.push().rotY(Math.PI / 2); gableRoof(b, T, L - 0.5, y1, 0.8, 0.2, 'slate', true, [0.86, 0.88, 0.9], 57); b.pop(); for (const x of [-H + 0.4, H - 0.4]) pinnacle(b, x, 6.7, 0, 0.36, 1.3); roost(b, r, 1.2, 7.12, 0.1); crow(b, 0.4, 7.2, 0, 5);
  },
];

/** Pieces of a bridge that the cutaway takes away one by one. Shaders/NightCut.hlsl has the same numbers. */
export const PIECES = (L: number): number => (L > 10 ? 11 : 9);
/** What a bridge is made of where it is sawn through: half depth, underside, top of the wall and of the roof, and the room inside. */
interface Cut { w: number; y0: number; y1: number; ridge?: number; room?: [y0: number, y1: number]; wood?: boolean }
function sawn(v: number, L: number, x: number): Cut[] {
  const H = L / 2, a = Math.abs(x), arch = (gap: number, spring: number, rise: number): number => { const t = Math.min(1, a / ((L - gap) / 2)); return spring + rise * (0.72 * (1 - t ** 2.4) + 0.28 * (1 - t)); };
  switch (v) {
    case 0: { const t = (x + H) / L; return [{ w: 0.35, y0: arch(0.4, 4.05, 1) + t * 0.55, y1: 5.55 + t * 1.5 + 0.06 }]; }
    case 1: return [{ w: 1.18, y0: arch(0.5, 3.95, 0.62), y1: 6.15, ridge: 7.42, room: [5.12, 6.1] }];
    case 2: return [{ w: 0.6, y0: arch(0.5, 3.95, 1.45), y1: 6.2 + 0.85 * Math.max(0, 1 - a / 2.2) }];
    case 3: return [{ w: 0.31, y0: arch(0.4, 4, 1.35), y1: 5.5 + 1.15 * (1 - a / H) ** 1.35 }, ...(a < 0.6 ? [{ w: 0.34, y0: 4.95, y1: 6.45 }] : [])];
    case 4: return [{ w: 0.75, y0: arch(0.5, 3.95, 0.9), y1: 5.32 }, ...(a < 1.45 ? [{ w: 0.93, y0: 5.32, y1: 6.5, ridge: 7.5, room: [5.5, 6.5] as [number, number] }] : [])];
    case 5: { const y = 4.72 - 0.2 * (1 - (x / H) ** 2); return [{ w: 0.93, y0: y - 0.28, y1: y + 0.04, wood: true }, { w: 0.93, y0: 5.96, y1: 6.0, ridge: 6.86, wood: true }]; }
    case 6: return [{ w: 0.65, y0: arch(0.5, 3.95, 1.25), y1: 6.0 }];
    default: return [{ w: 1.08, y0: arch(0.5, 3.95, 0.55), y1: 6.35, ridge: 7.06, room: [4.98, 6.2] }];
  }
}
/** Closes every piece on both sides with the stone inside, so that a hole in a bridge shows a thick wall and no hollow shell. */
function closed(b: MeshBuilder, r: Rng, v: number, L: number): void {
  const n = PIECES(L); b.grimeBase = null;
  for (let k = 1; k < n; k++) for (const s of [-1, 1]) {
    const x = -L / 2 + (L * k) / n; b.push().rotY((s * Math.PI) / 2); const z = s * x - 0.006;
    for (const c of sawn(v, L, x)) {
      const roof = (y: number, w: number): V2[] => (c.ridge ? [[w, y], [0, c.ridge], [-w, y]] : [[w, y], [-w, y]]); b.uvShift = [r() * 9, r() * 9];
      b.mat(c.wood ? 'timber' : 'ashlar').tint(...(c.wood ? ([0.5, 0.44, 0.36] as const) : ([1.02, 1, 0.95] as const))).extrude([[-c.w, c.y0], [c.w, c.y0], ...roof(c.y1, c.w)], [], z - 0.05, z, { back: false, edges: false });
      if (c.room) b.mat('plaster').tint(0.62, 0.55, 0.45).extrude([[-c.w + 0.24, c.room[0]], [c.w - 0.24, c.room[0]], [c.w - 0.24, c.room[1]], [0, c.room[1] + (c.ridge! - c.y1) * 0.55], [-c.w + 0.24, c.room[1]]], [], z - 0.04, z + 0.004, { back: false, edges: false });
    }
    b.pop();
  }
  b.uvShift = [0, 0];
}

export const STREETS: Record<string, Build> = {
  span: (b, r, pl) => {
    const v = pl.p!.v, crown = [5.3, 4.55, 5.35, 4.42, 4.8, 4.36, 5.15, 4.45][v]; SPANS[v](b, r, pl.p!.len); closed(b, r, v, pl.p!.len);
    // Slender shafts stand below the brackets, so that the end in the near row still rests on something when its house has sunk.
    const [deep, foot] = SHAFTS[v], H = pl.p!.len / 2; b.grimeBase = 0;
    for (const s of [-1, 1]) for (const z of [-deep, deep]) stone(b, r, 0.98).lathe(s * (H - 0.08), z, [[0.17, 0], [0.17, 0.2], [0.12, 0.28], [0.085, 0.36], [0.085, 1.62], [0.125, 1.67], [0.125, 1.74], [0.085, 1.8], [0.085, foot - 0.3], [0.11, foot - 0.26], [0.1, foot - 0.2], [0.17, foot - 0.05], [0.17, foot]], b.close ? 8 : 5); b.grimeBase = null; b.uvShift = [0, 0];
    // Each carries the lantern that a chain across the street held before.
    chain(b, [0, crown, 0], [0, LANTERN + 0.95, 0], 0, 0.07); lanternHead(b, 0, LANTERN, 0, 1.25);
  },
  /** Eight-sided stair that climbs a front, with slits that follow the steps inside. Local -Z is the wall. `n`: 1 with a saint on it. */
  stair: (b, r, pl) => {
    const R = 1.25, N = 8, ap = R * Math.cos(Math.PI / N), side = 2 * R * Math.sin(Math.PI / N), H = 8.4; b.grimeBase = 0;
    for (let q = 0; q < N; q++) {
      b.push().rotY((q * TAU) / N); const z = ap, slits = [1.7 + (q % 4) * 0.62, 5.2 + (q % 4) * 0.62].filter((_, i) => (q + i) % 2 === 0), holes = slits.map((y) => rect(-0.08, y, 0.08, y + 0.72));
      bed(b, 'ashlar', 0.95, rect(-side / 2, 0, side / 2, H), b.close ? slits.map((y) => rect(-0.12, y - 0.03, 0.12, y + 0.76)) : holes, z - 0.22, z, { back: false, edges: false }); for (const y of slits) b.mat('pane').tint(0.7, 0.7, 0.7).quad([-0.08, y, z - 0.18], [0.08, y, z - 0.18], [0.08, y + 0.72, z - 0.18], [-0.08, y + 0.72, z - 0.18]);
      const gaps = slits.map((y) => { const p = rect(-0.08, y, 0.08, y + 0.72); return { x: 0, y0: y - 0.1, y1: y + 0.84, half: () => 0.2, p }; }); for (const g of gaps) for (const [x, y, w, h] of [[-0.14, g.y0 + 0.1, 0.12, 0.74], [0.14, g.y0 + 0.1, 0.12, 0.74], [0, g.y0 - 0.02, 0.42, 0.12], [0, g.y0 + 0.83, 0.42, 0.14]]) stone(b, r, 1.12).box(x, y, z - 0.06, w - 0.008, h - 0.008, 0.2, 0.02, false);
      if (q !== 4) { masonry(b, r, { x0: -side / 2 + 0.02, x1: side / 2 - 0.02, y0: 0.72, y1: H, z, gaps, course: [0.3, 0.42], long: [0.32, 0.6] }); if (b.close) for (let k = 0; k < 2; k++) stone(b, r, 0.9).box(((k - 0.5) * side) / 2, 0, z + 0.02, side / 2 - 0.01, 0.7, 0.16, 0.05); string(b, -side / 2 - 0.03, side / 2 + 0.03, 3.72, z, 0.85); string(b, -side / 2 - 0.03, side / 2 + 0.03, H - 0.2, z, 1.2); corbels(b, -side / 2, side / 2, H - 0.18, z, 0.45, 0.8); }
      // Shafts on the corners, so that each edge catches the light.
      b.push().rotY(Math.PI / N); b.mat(b.close ? 'dressed' : 'ashlar', 1.08).lathe(0, R - 0.01, [[0.075, 0.7], [0.075, H - 0.25]], b.close ? 7 : 4); b.pop().pop();
    }
    // Slates in courses up to the finial, for the shadow that it throws.
    const rows = b.close ? 11 : 1; for (let i = 0; i < rows; i++) { const a = i / rows, c = (i + 1) / rows, y = (t: number): number => H + 0.05 + 2.7 * t, q = (t: number): number => (R + 0.22) * (1 - t) ** 1.08 + 0.03; b.mat('slate').tint(0.78 + r() * 0.14, 0.82 + r() * 0.14, 0.92 + r() * 0.12).lathe(0, 0, [[q(a) + 0.035, y(a)], [q(c), y(c)]], N, false, Math.PI / N); b.mat('slate', 0.4).lathe(0, 0, [[q(a) - 0.04, y(a) - 0.02], [q(a) + 0.035, y(a)]], N, false, Math.PI / N); } spike(b, 1.2).lathe(0, 0, [[0.05, H + 2.6], [0.11, H + 2.72], [0.03, H + 2.82], [0.03, H + 3.1], [0, H + 3.5]], 6).box(0, H + 3.12, 0, 0.36, 0.04, 0.04);
    b.mat(b.close ? 'dressed' : 'ashlar', 0.5).lathe(0, 0, [[ap - 0.02, HIP], [0, HIP + 0.002]], N, false, Math.PI / N);
    if (pl.p?.n) niche(b, r, 2.25, ap + 0.02, 0.95); b.grimeBase = null; if (b.close) spill(b, r, -0.4, 0.4, 3.9, ap + 0.06, 2);
  },
  /** Buttress against a front with set-offs, a small gable and a spout. Local +Z looks at the street. */
  pier: (b, r, pl) => {
    b.grimeBase = 0; sparing(b, (x, y, z) => Math.abs(z) < 0.004 || Math.abs(y - 1.2233) < 0.002 || Math.abs(y - 2.4567) < 0.002, () => { b.push().rotY(-Math.PI / 2); buttress(b, 3.7, 1.0, 0.8, pl.seed); b.pop(); }); b.push().move(0, 2.55, 0); for (const s of [-1, 1]) stone(b, r, 1).box(s * 0.36, 0, 0.62, 0.1, 0.62, 0.1, 0.02); stone(b, r, 1.08).prism([[-0.46, 0.6], [0.46, 0.6], [0, 1.4]], 0.2, 0.68, 0.03, { sides: true }); pinnacle(b, 0, 1.12, 0.42, 0.22, 1.1); b.pop();
    if (b.close) gargoyle(b, 0, 3.2, 0.42, 0.62); else b.mat('ashlar', 0.8).box(0, 3.2, 0.8, 0.14, 0.16, 0.6); b.mat(b.close ? 'dressed' : 'ashlar', 0.5).quad([-0.39, HIP, 0.98], [0.39, HIP, 0.98], [0.39, HIP, 0.02], [-0.39, HIP, 0.02]); b.grimeBase = null;
  },
  /** Bay window of the first floor on carved brackets. Local +Z looks at the street, z = 0 is the front. */
  oriel: (b, r, pl) => {
    const w = pl.p?.w ?? 1.9, D = pl.p?.d ?? 0.9, y0 = 3.95, y1 = 6.0, f = w / 2 - 0.38, sides: [V2, V2][] = [[[-w / 2, 0], [-f, D]], [[-f, D], [f, D]], [[f, D], [w / 2, 0]]], lit = 0.9;
    const plan = (y: number, k: number): V3[] => [[-w / 2 * k, y, 0], [-f * k, y, D * k], [f * k, y, D * k], [w / 2 * k, y, 0]];
    // Five courses step out of the wall, each a little further and carved along its edge.
    for (let i = 0; i < 5; i++) { const k0 = 0.2 + i * 0.17, k1 = k0 + 0.13, a = plan(y0 - 0.8 + i * 0.16, k0), c = plan(y0 - 0.8 + (i + 1) * 0.16 - 0.012, k1); stone(b, r, 0.82 + i * 0.06); for (let k = 0; k < 3; k++) b.quad(a[k], a[k + 1], c[k + 1], c[k]); b.poly([...c].reverse()); }
    for (const [y, h, k] of [[y0, 0.14, 1.06], [y1 - 0.12, 0.16, 1.06]] as const) { stone(b, r, 1.08); const lo = plan(y, k), hi = plan(y + h, k); for (let i = 0; i < 3; i++) b.quad(lo[i], lo[i + 1], hi[i + 1], hi[i]); b.poly([...hi]); b.poly([...lo].reverse()); }
    for (const [a, c] of sides) { const L = Math.hypot(c[0] - a[0], c[1] - a[1]), t = Math.atan2(-(c[1] - a[1]), c[0] - a[0]), n = L > 1 ? 2 : 1; b.push().move((a[0] + c[0]) / 2, 0, (a[1] + c[1]) / 2).rotY(t); const p = Array.from({ length: n }, (_, i) => shift(archPath((L - 0.16) / n - 0.1, 1.42, 1.05, 4), -L / 2 + 0.08 + ((L - 0.16) / n) * (i + 0.5), y0 + 0.3)); bed(b, 'ashlar', 1.02, rect(-L / 2, y0 + 0.12, L / 2, y1 - 0.1), b.close ? p.map((h) => shift(grow(h, 0.018), 0, -0.02)) : p, -0.12, 0, { edges: false }); if (b.close) { b.mat('dressed', 0.98).extrude(rect(-L / 2, y0 + 0.12, L / 2, y1 - 0.1), p.map((h) => shift(grow(h, 0.012), 0, -0.012)), -0.05, 0.002, { back: false, edges: false }); for (const h of p) b.moulding(h, 0.042, -0.04, 0.035); } for (const h of p) { b.mat('pane').tint(lit, lit, lit).extrude(h, [], -0.1, -0.085, { back: false, edges: false }); } iron(b, 0.5); for (let k = 1; k < 4; k++) b.box(0, y0 + 0.3 + k * 0.34, -0.07, L - 0.2, 0.013, 0.013); b.pop(); }
    for (const [x, z] of [[-f, D], [f, D]]) b.mat(b.close ? 'dressed' : 'ashlar', 1.12).lathe(x, z, [[0.06, y0 + 0.1], [0.06, y1 - 0.1]], b.close ? 7 : 4);
    // A half cone of slates with a finial, and a row of small teeth below it.
    const apex: V3 = [0, y1 + 1.05, 0.02], rows = b.close ? 6 : 1; for (let i = 0; i < rows; i++) { const at = (t: number, k: number, lip: number): V3 => { const p = plan(y1 + 0.03, 1.14)[k]; return [p[0] + (apex[0] - p[0]) * t, p[1] + (apex[1] - p[1]) * t + lip, p[2] + (apex[2] - p[2]) * t]; }; for (let k = 0; k < 3; k++) { b.mat('slate').tint(0.76 + r() * 0.16, 0.8 + r() * 0.16, 0.9 + r() * 0.14).quad(at(i / rows, k, 0.03), at(i / rows, k + 1, 0.03), at((i + 1) / rows, k + 1, 0), at((i + 1) / rows, k, 0)); } } pinnacle(b, 0, y1 + 0.85, 0.12, 0.14, 0.8); b.uvShift = [0, 0];
  },
  /** Saint on a corner of two streets: a clustered shaft, the figure under a canopy at the height of a lamp, wax and ribbons below. */
  corner: (b, r) => {
    b.grimeBase = 0; stone(b, r, 0.92).box(0, 0, 0, 0.78, 0.2, 0.78, 0.05); stone(b, r, 1).box(0, 0.2, 0, 0.62, 0.16, 0.62, 0.05); for (const [x, z] of [[-0.14, -0.14], [0.14, -0.14], [-0.14, 0.14], [0.14, 0.14]]) b.mat(b.close ? 'dressed' : 'ashlar', 1.04).lathe(x, z, [[0.15, 0.36], [0.11, 0.46], [0.105, 1.42], [0.15, 1.52]], b.close ? 9 : 5); for (let k = 0; k < 2; k++) stone(b, r, 1.06).box(0, 1.52 + k * 0.14, 0, 0.62 + k * 0.16, 0.14, 0.62 + k * 0.16, 0.04, false);
    b.push().move(0, 1.8, 0); figure(b, r, 1.15, 2); b.pop(); for (const [x, z] of [[-0.3, -0.3], [0.3, -0.3], [-0.3, 0.3], [0.3, 0.3]]) { b.mat(b.close ? 'dressed' : 'ashlar', 1.05).lathe(x, z, [[0.035, 1.8], [0.03, 3.05]], 6); pinnacle(b, x, 3.0, z, 0.12, 0.75); }
    for (let q = 0; q < 4; q++) { b.push().rotY((q * Math.PI) / 2); stone(b, r, 1.08).prism([[-0.34, 3.02], [0.34, 3.02], [0, 3.62]], 0.26, 0.34, 0.02, { sides: true }); b.pop(); } b.mat('slate', 0.85).lathe(0, 0, [[0.5, 3.12], [0.03, 4.15]], 4, false, Math.PI / 4); spike(b, 1.2).lathe(0, 0, [[0.02, 4.1], [0.06, 4.2], [0.015, 4.28], [0, 4.6]], 6).box(0, 4.36, 0, 0.24, 0.03, 0.03);
    b.push().move(0, 0.2, 0.36).scale(0.7); candles(b, 0, 0, 0, r, 7); b.pop(); for (const a of [0.4, 1.7, 3.6]) b.mat('cloth').tint(0.32, 0.29, 0.24).tube([[Math.sin(a) * 0.24, 1.42, Math.cos(a) * 0.24], [Math.sin(a) * 0.3, 1.15, Math.cos(a) * 0.3], [Math.sin(a) * 0.27, 0.86, Math.cos(a) * 0.27]], [0.02, 0.03, 0.012], 5, { flat: 0.4 }); b.grimeBase = null; b.uvShift = [0, 0];
  },
  /** Ironwork that reaches over the pavement. `v`: 0 lamp on a chain, 1 cage, 2 spikes and a banner's rag, 3 scrolls alone. z = 0 is the wall, y = 0 the paving. */
  ironarm: (b, r, pl) => {
    const v = pl.p?.v ?? 0, y = 3.3, L = 1.35; spike(b, 1.1).box(0, y - 0.5, 0.02, 0.09, 0.95, 0.03, 0.01).beam([0, y + 0.3, 0], [0, y + 0.34, L], 0.05).beam([0, y - 0.42, 0.02], [0, y + 0.3, L * 0.72], 0.035);
    const curl = (z: number, yy: number, R: number, turn: number, s = 1): void => { if (b.close) b.tube(Array.from({ length: 12 }, (_, i): V3 => { const t = i / 11, a = turn + s * t * 6.4, q = R * (1 - t * 0.78); return [0, yy + Math.sin(a) * q, z + Math.cos(a) * q]; }), Array.from({ length: 12 }, (_, i) => 0.019 - i * 0.0009), 5); }; curl(0.3, y + 0.1, 0.17, -1.2); curl(0.62, y + 0.2, 0.11, 2.4, -1); curl(L - 0.02, y + 0.46, 0.12, -1.6, -1); b.lathe(0, L, [[0.03, y + 0.3], [0.055, y + 0.36], [0.02, y + 0.44], [0, y + 0.62]], 6);
    for (let i = 0; i < 5; i++) b.lathe(0, 0.2 + i * 0.22, [[0.014, y + 0.33], [0.03, y + 0.43], [0, y + 0.6]], 4, false); b.mat('dark'); const X = [0, y + 0.32, L - 0.12] as V3;
    if (v === 0) { chain(b, X, [X[0], X[1] - 0.42, X[2]], 0, 0.055); lanternHead(b, 0, y - 0.98, X[2], 1.1); }
    if (v === 1) { chain(b, X, [X[0], X[1] - 0.3, X[2]], 0, 0.055); spike(b, 1.2); const n = 8, base = y - 0.95; for (let i = 0; i < n; i++) { const a = (i / n) * TAU, s = Math.sin(a) * 0.2, c = Math.cos(a) * 0.2; b.tube([[0, y + 0.02, X[2]], [s, y - 0.12, X[2] + c], [s, base, X[2] + c]], [0.012, 0.012, 0.012], 4); } for (const h of [base, y - 0.5, y - 0.12]) b.tube(Array.from({ length: 13 }, (_, i): V3 => [Math.sin((i / 12) * TAU) * 0.2, h, X[2] + Math.cos((i / 12) * TAU) * 0.2]), Array(13).fill(0.014) as number[], 4); b.lathe(0, X[2], [[0.2, base], [0, base + 0.01]], 10); b.mat('marble').tint(1.5, 1.38, 1.1).tube([[-0.08, base + 0.03, X[2]], [0.02, base + 0.16, X[2] + 0.03], [0.0, base + 0.3, X[2] - 0.02]], [0.04, 0.06, 0.05], 7, { cap: true }); }
    if (v === 2) { spike(b, 1.15); for (let i = 0; i < 7; i++) { const a = (i / 6 - 0.5) * 2.2; b.beam([0, y + 0.3, 0.05], [Math.sin(a) * 0.55, y + 0.3 + Math.cos(a) * 0.25, 0.35], 0.022); } b.mat('cloth').tint(0.2, 0.05, 0.045); const w = 0.5; for (let k = 0; k < 4; k++) { const a = y + 0.3 - k * 0.33, c = a - 0.33 * (k === 3 ? 0.6 : 1), q = (t: number): number => Math.sin(t * 3.1 + 1) * 0.05; b.quad([0.01 + q(k + 1), c, L * 0.4 + w], [0.01 + q(k + 1), c + (k === 3 ? 0.14 : 0), L * 0.4 - 0.1], [0.01 + q(k), a, L * 0.4 - 0.1], [0.01 + q(k), a, L * 0.4 + w]); } }
  },
  /** Roof turret with a spire. From the street it is only a shadow. The origin lies on the paving below it. */
  turret: (b, r, pl) => {
    const y = pl.p?.y ?? 9.5, R = 0.95; b.mat('ashlar', 0.9).lathe(0, 0, [[R, y - 2], [R, y + 3.1], [R + 0.16, y + 3.2], [R + 0.16, y + 3.4]], 8, false); for (let q = 0; q < 8; q++) { b.push().rotY((q * TAU) / 8); b.mat('dark').extrude(shift(archPath(0.4, 1.5, 1.05, 3), 0, y + 1.2), [], R * 0.924, R * 0.93, { back: false, edges: false }); b.pop(); b.push().rotY(((q + 0.5) * TAU) / 8).move(0, y + 3.2, R); pinnacle(b, 0, 0, 0, 0.2, 1.1); b.pop(); }
    b.mat('slate', 0.85).lathe(0, 0, [[R + 0.14, y + 3.35], [R * 0.55, y + 5.2], [0.04, y + 8.2]], 8, false); spike(b, 1).lathe(0, 0, [[0.03, y + 8.1], [0.12, y + 8.3], [0.02, y + 8.4], [0.02, y + 9]], 5).box(0, y + 8.62, 0, 0.5, 0.05, 0.05);
  },
  /** Channel that runs from gutter to gutter under a bridge, sunk between two rows of worn stone. Local X runs across the street. */
  sluice: (b, r, pl) => {
    const L = pl.p!.len, N = Math.max(1, Math.round(L / 0.7)); for (const s of [-1, 1]) for (let i = 0; i < N; i++) { const x0 = -L / 2 + (L * i) / N, x1 = x0 + L / N, h = 0.03 + r() * 0.01; stone(b, r, 0.85); const z0 = s * 0.03, z1 = s * 0.13, z2 = s * 0.24, q = (za: number, zb: number, a: number, c: number): void => { if (s > 0) b.quad([x0 + 0.006, c, zb], [x1 - 0.006, c, zb], [x1 - 0.006, a, za], [x0 + 0.006, a, za]); else b.quad([x0 + 0.006, a, za], [x1 - 0.006, a, za], [x1 - 0.006, c, zb], [x0 + 0.006, c, zb]); }; q(z0, z1, 0.006, h); q(z1, z2, h, h - 0.004); }
    for (let i = 0; i < N; i += 1 + (r() < 0.4 ? 1 : 0)) { const x0 = -L / 2 + (L * i) / N, x1 = x0 + L / N; b.mat('film').quad([x0, 0.012, 0.05], [x1, 0.012, 0.05], [x1, 0.012, -0.05], [x0, 0.012, -0.05]); } b.uvShift = [0, 0];
  },
  /**
   * Gate of iron at the mouth of a street: two piers of stone, and a pointed arch of bars and scrolls between them with a lantern below
   * its crown. It has no leaves. Local X runs across the street.
   */
  gateway: (b, r, pl) => {
    const L = pl.p!.len, H = L / 2 - 0.4, y0 = 2.95; b.grimeBase = 0;
    for (const s of [-1, 1]) {
      b.push().move(s * H, 0, 0); stone(b, r, 0.9).box(0, 0, 0, 0.8, 0.3, 0.8, 0.05); stone(b, r, 0.98).box(0, 0.3, 0, 0.7, 0.14, 0.7, 0.05); for (let k = 0; k < 6; k++) stone(b, r, 1).box(0, 0.44 + k * 0.4, 0, 0.6, 0.392, 0.6, 0.03);
      for (let q = 0; q < 4; q++) { b.push().rotY((q * Math.PI) / 2); b.mat('dark').extrude(shift(archPath(0.26, 1.3, 1.1, 3), 0, 1.05), [], 0.3, 0.318, { back: false, edges: false }); b.mat(b.close ? 'dressed' : 'ashlar', 1.08).moulding(shift(archPath(0.26, 1.3, 1.1, 3), 0, 1.05), 0.06, 0.28, 0.34); stone(b, r, 1.08).prism([[-0.36, 2.98], [0.36, 2.98], [0, 3.62]], 0.26, 0.37, 0.02, { sides: true }); pinnacle(b, 0.31, 2.98, 0.31, 0.15, 0.85); b.pop(); }
      stone(b, r, 1.1).box(0, 2.84, 0, 0.8, 0.15, 0.8, 0.05, false); b.grimeBase = null; pinnacle(b, 0, 2.98, 0, 0.44, 2.15); b.grimeBase = 0; b.pop();
    }
    b.grimeBase = null; b.uvShift = [0, 0];
    // Two bows with a lattice between them, thorns on top, and a scroll at each springing.
    const w = H - 0.3, low = flatArch(w * 2, y0 + 0.15, 1.55, 9), high = flatArch(w * 2, y0 + 0.62, 1.75, 9), bar = (ps: V2[], q: number): void => { spike(b, 1.15).tube(ps.map(([x, y]): V3 => [x, y, 0]), ps.map(() => q), b.close ? 6 : 4); }; bar(low, 0.035); bar(high, 0.028);
    for (let i = 0; i < low.length; i++) { const [x, y] = high[i]; b.beam([low[i][0], low[i][1], 0], [x, y, 0], 0.022); if (i && b.fine) b.beam([low[i - 1][0], low[i - 1][1], 0], [x, y, 0], 0.016).beam([high[i - 1][0], high[i - 1][1], 0], [low[i][0], low[i][1], 0], 0.016); b.lathe(x, 0, [[0.014, y], [0.014, y + 0.16], [0.038, y + 0.22], [0, y + 0.42]], 4, false); }
    for (const s of [-1, 1]) if (b.close) b.tube(Array.from({ length: 14 }, (_, i): V3 => { const a = (i / 13) * 6.8, q = 0.34 * (1 - (i / 13) * 0.8); return [s * (w - 0.42 + Math.cos(a) * q), y0 - 0.05 + Math.sin(a) * q, 0]; }), Array.from({ length: 14 }, (_, i) => 0.02 - i * 0.0008), 5);
    const top = y0 + 2.37; b.lathe(0, 0, [[0.03, top - 0.05], [0.09, top + 0.08], [0.03, top + 0.2], [0.02, top + 0.62], [0, top + 0.8]], 6).box(0, top + 0.4, 0, 0.34, 0.045, 0.045); crow(b, -1.35, y0 + 1.95, 0, 0.8);
    chain(b, [0, y0 + 1.72, 0], [0, LANTERN + 0.95, 0], 0, 0.07); lanternHead(b, 0, LANTERN, 0, 1.25);
  },
  /** Teeth of a portcullis, chains and two saints for the arch that stands on the main street already. Local X runs across. */
  teeth: (b, r) => {
    for (const s of [-1, 1]) { b.push(); if (s < 0) b.rotY(Math.PI); for (const e of [-1, 1]) { b.push().move(e * 5.05, 0, 0); niche(b, r, 2.4, 0.64, 0.9); b.pop(); } b.pop(); }
    spike(b, 1.1); for (let i = 0; i < 21; i++) { const x = -4 + i * 0.4, y = 4.95 + 1.2 * (1 - (Math.abs(x) / 4.6) ** 2.2); b.beam([x, y + 0.9, 0], [x, y, 0], 0.07); b.lathe(x, 0, [[0, y - 0.3], [0.055, y - 0.05], [0.05, y]], 4, false); } for (const h of [5.5, 6.0]) b.box(0, h, 0, 9 - (h - 5.5) * 4, 0.07, 0.06);
    for (const s of [-1, 1]) chain(b, [s * 3.2, 6.1, 0.35], [s * 4.75, 4.5, 0.5], 0.35, 0.09); crow(b, 1.9, 8.5, 0.1, 2);
    // What the cutaway shows of the arch when it stands before the player: two stumps with a cap.
    for (const s of [-1, 1]) b.mat(b.close ? 'dressed' : 'ashlar', 0.6).quad([s * 5.35 - 0.52, HIP, 0.58], [s * 5.35 + 0.52, HIP, 0.58], [s * 5.35 + 0.52, HIP, -0.58], [s * 5.35 - 0.52, HIP, -0.58]);
  },
  /** What is left of every house as the cutaway shows it: the thick walls to the hip, and between them a floor with beams and rubble. */
  lid: (b, r) => lids(b, r),
};

/** Houses under the lid, set by ./plan.ts before anything is built. In the browser's space. */
export const HOMES: { x: number; z: number; yaw: number; w: number; d: number; left: boolean; right: boolean }[] = [];
/** The floor between the walls lies this much lower than their tops. LN_LOW in Shaders/NightCut.hlsl takes away what would stand up through it. */
const FLOOR = HIP - 0.375;
function lids(b: MeshBuilder, r: Rng): void {
  const bufs = (b as unknown as { bufs: Map<string, { p: number[]; c: number[]; s: number[] }> }).bufs, plain = (m: string): void => { b.uvShift = [r() * 9, r() * 9]; b.mat(m); };
  for (const h of HOMES) {
    const had = new Map([...bufs].map(([k, q]) => [k, q.p.length])); b.push().move(h.x, 0, h.z).rotY(h.yaw); const X = h.w / 2, Z = h.d / 2, F = 0.45, S = 0.25;
    plain('lid'); b.quad([-X + S * 0.5, FLOOR, Z - F * 0.6], [X - S * 0.5, FLOOR, Z - F * 0.6], [X - S * 0.5, FLOOR, -Z + S * 0.5], [-X + S * 0.5, FLOOR, -Z + S * 0.5]);
    // Stones along one wall, each of its own height. `n` looks out of the house, `off` is how far that wall stands from the middle.
    const run = (n: V2, a: number, c: number, off: number, wide: number, both = false): void => {
      for (let t = a; t < c - 0.02;) {
        let e = t + range(r, 0.45, 1.05); if (c - e < 0.35) e = c; const q = r(), up = q < 0.24 ? range(r, 0.05, 0.13) : q < 0.33 ? -range(r, 0.06, 0.16) : r() * 0.02, inn = wide * range(r, 0.86, 1.1), out = r() < 0.16 ? range(r, 0.03, 0.09) : 0, y = HIP + up, g = 0.008, P = (l: number, o: number, yy: number): V3 => [n[1] * l + n[0] * o, yy, -n[0] * l + n[1] * o], a0 = t + g, a1 = e - g, o1 = off - out, o0 = off - inn; plain('lidstone');
        b.quad(P(a0, o0, y), P(a0, o1, y), P(a1, o1, y), P(a1, o0, y)).quad(P(a1, o0, FLOOR), P(a0, o0, FLOOR), P(a0, o0, y), P(a1, o0, y));
        if (Math.abs(up) > 0.03 || both) { const f = both ? FLOOR : HIP - 0.18; b.quad(P(a0, o0, f), P(a0, o1, f), P(a0, o1, y), P(a0, o0, y)).quad(P(a1, o1, f), P(a1, o0, f), P(a1, o0, y), P(a1, o1, y)).quad(P(a0, o1, f), P(a1, o1, f), P(a1, o1, y), P(a0, o1, y)); }
        t = e;
      }
    };
    run([0, 1], -X, X, Z, F); run([0, -1], -X, X, Z, S); run([1, 0], -Z + S, Z - F, X, S * (h.right ? 1 : 0.6)); run([-1, 0], -Z + S, Z - F, X, S * (h.left ? 1 : 0.6));
    // One wall across the house with a doorway in it, and beams from there to the front. Some have come down.
    const at = -Z + h.d * range(r, 0.36, 0.5), door = range(r, -X * 0.5, X * 0.5); run([0, 1], -X + S, door - 0.55, at, 0.26, true); run([0, 1], door + 0.55, X - S, at, 0.26, true);
    const n = Math.max(4, Math.round((h.w - 1) / 1.15)); for (let i = 0; i < n; i++) { const x = -X + 0.7 + ((h.w - 1.4) * i) / (n - 1), q = r(); if (q < 0.12) continue; const z1 = Z - F, z0 = q < 0.32 ? z1 - (z1 - at) * range(r, 0.25, 0.6) : at; plain('lidwood'); b.push().move(x, FLOOR - 0.03, (z0 + z1) / 2).rotY((r() - 0.5) * 0.03).box(0, 0, 0, range(r, 0.15, 0.21), range(r, 0.17, 0.23), z1 - z0, 0); b.pop(); }
    // The foot of the chimney on one party wall, with its black flue, and what fell from it.
    const s = r() < 0.5 ? -1 : 1, cz = at - (at + Z) * 0.45, cx = s * (X - S - 0.32); plain('lidstone'); for (const [x, z, w, d] of [[0, 0.42, 0.72, 0.2], [0, -0.42, 0.72, 0.2], [0.26, 0, 0.2, 0.64], [-0.26, 0, 0.2, 0.64]]) b.box(cx + x, FLOOR, cz + z, w, HIP + range(r, 0.14, 0.26) - FLOOR, d, 0); plain('lid'); b.quad([cx - 0.16, FLOOR + 0.05, cz + 0.32], [cx + 0.16, FLOOR + 0.05, cz + 0.32], [cx + 0.16, FLOOR + 0.05, cz - 0.32], [cx - 0.16, FLOOR + 0.05, cz - 0.32]);
    for (let k = 0; k < 3; k++) { const px = range(r, -X + 0.9, X - 0.9), pz = range(r, -Z + 0.8, Z - 0.9); for (let i = 0; i < 6; i++) { const w = range(r, 0.12, 0.4); plain(r() < 0.8 ? 'lidstone' : 'lidwood'); b.push().move(Math.max(-X + 0.5, Math.min(X - 0.5, px + (r() - 0.5) * 1.3)), FLOOR - 0.05, Math.max(-Z + 0.5, Math.min(Z - 0.7, pz + (r() - 0.5) * 1.1))).rotY(r() * 3).rotX((r() - 0.5) * 0.5).box(0, 0, 0, w, w * range(r, 0.5, 0.8), w * range(r, 0.6, 1.1), 0); b.pop(); } }
    b.pop();
    // Colours are data here: the way of the front, and the place inside of the house, in Unity's space. The shader reads them.
    const co = Math.cos(h.yaw), si = Math.sin(h.yaw); for (const [m, q] of bufs) for (let v = (had.get(m) ?? 0) / 3; v < q.p.length / 3; v++) { const dx = q.p[v * 3] - h.x, dz = q.p[v * 3 + 2] - h.z; q.c[v * 3] = 0.5 - si * 0.5; q.c[v * 3 + 1] = 0.5 + co * 0.5; q.c[v * 3 + 2] = (dx * si + dz * co) / 16 + 0.5; q.s[v] = 0.5 - (dx * co - dz * si) / 16; }
  }
  b.uvShift = [0, 0];
}
