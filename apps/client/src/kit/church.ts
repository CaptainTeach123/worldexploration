import type { MeshBuilder, V2 } from '@nocturne/engine/renderer/meshBuilder';
import { makeRng, noise2, range } from '@tln/shared/math';
import { churchDims } from '@tln/game/world/church';
import type { Placement } from '@tln/game/world/types';
import { archPath, blocks, buttress, circle, corbels, gapOf, gargoyle, grow, hood, iron, masonry, mourner, parapet, pinnacle, plinth, rect, reveal, shift, skyline, soffit, stoneTone, string, tracery, type Gap, type Masonry, type Tone } from './gothic';
import { oak, wood } from './house';

/** Pale limestone of the great churches, warmer than the houses. */
const LIME: Tone = [1, 1.01, 0.99], BIG: Partial<Masonry> = { course: [0.36, 0.5], long: [0.5, 1.15], tone: LIME, proud: 1.3, vary: 0.65, lift: 0 };

/** A complete Gothic church, front facing local +Z at the origin, that can be entered. Ruined variants lose their roof. */
export function buildChurch(b: MeshBuilder, pl: Placement): void {
  const d = churchDims(pl.p ?? {}), r = makeRng(pl.seed), q = makeRng(pl.seed ^ 0x33a7), M = b.close ? 'dressed' : 'ashlar', skin = b.close ? 0.012 : 0, ruin = d.ruin > 0, { half, naveW, bay, bays, aisleH, naveH, wall: W } = d, z0 = -8, back = -d.len;
  const lit = ruin ? 0 : 1, big = d.aisleW > 2;
  b.grimeBase = 0;
  // Rain has drawn long dark streaks down the walls, and soot has settled in broad patches.
  b.stain = (x, y, z) => 0.7 + 0.3 * noise2((x + z) * 1.7 + 60, y * 0.16 + 60, 21) + 0.26 * noise2((x - z) * 0.21 + 60, y * 0.19 + 60, 22);

  // Floor.
  b.mat('flag', 0.85).quad([-half, 0.06, 0.2], [half, 0.06, 0.2], [half, 0.06, back], [-half, 0.06, back]);

  // --- Side walls, one bay at a time ---
  for (const s of [-1, 1]) for (let i = 0; i < bays; i++) {
    if (ruin && i === 3 && s === 1) continue;
    b.push().move(s * half, 0, z0 - (i + 0.5) * bay).rotY((s * Math.PI) / 2);
    const top = ruin ? aisleH * (0.55 + r() * 0.45) : aisleH, ww = bay * (big ? 0.42 : 0.3), wh = Math.min(top - 2.4, aisleH * 0.62), open = arch(ww, wh, 0, 1.9);
    const outline = ruin ? jag(-bay / 2, bay / 2, top, r) : rect(-bay / 2, 0, bay / 2, top);
    b.uvShift = [r(), 0]; b.mat(ruin ? 'rubble' : 'ashlar'); const has = wh > 1.5 && (!ruin || top > wh + 2.2), gaps: Gap[] = [], hole = has && b.close ? grow(open, 0.12) : open;
    b.extrude(outline, has ? [hole] : [], -W / 2 + skin, W / 2 - skin, { edges: ruin }); b.uvShift = [0, 0]; if (has) gaps.push(reveal(b, q, open, W / 2, ruin ? W * 0.9 : W / 2 + 0.05, { splay: 0.12, band: 0.26, proud: 0.045, roll: true, len: 0.42 }));
    masonry(b, q, { x0: -bay / 2, x1: bay / 2, y0: 0.75, y1: top, z: W / 2, gaps, ...BIG, ...(ruin ? { rough: true, top: skyline(outline), course: undefined, long: [0.25, 0.8] as [number, number] } : {}) }); if (ruin) { b.push().rotY(Math.PI); masonry(b, q, { x0: -bay / 2, x1: bay / 2, y0: 0, y1: top, z: W / 2, gaps, rough: true, top: ((t) => (x: number) => t(-x))(skyline(outline)), long: [0.25, 0.8] }); b.pop(); }
    if (!ruin) { tracery(b, 0, 1.9, ww, wh, -0.05, big ? 3 : 2, lit * 0.8); if (b.close) { b.push().rotY(Math.PI); tracery(b, 0, 1.9, ww, wh, 0.09, big ? 3 : 2, -1); masonry(b, q, { x0: -bay / 2, x1: bay / 2, y0: 0, y1: aisleH, z: W / 2, gaps: [gapOf(hole, 0.22)], ...BIG, shade: 0.9, proud: 0.9 }); blocks(b, q, hole, 0.26, W / 2 - 0.04, W / 2 + 0.03, { len: 0.38, flat: true, tie: 0.3 }); b.box(0, 1.72, W / 2 - 0.05, ww + 0.8, 0.18, 0.3, 0.05, false); b.pop(); } hood(b, 0, 1.9, ww + (b.close ? 0.76 : 0), wh + (b.close ? 0.45 : 0), W / 2, b.close ? 2 : 1); b.mat(M).box(0, 1.65, W / 2 + 0.06, ww + 0.9, 0.2, 0.34, 0.07); }
    if (b.close) plinth(b, q, -bay / 2, bay / 2, W / 2, 0.75, 0.24); else b.mat(M).box(0, 0, W / 2 + 0.12, bay, 0.75, 0.3, 0.1);
    if (!ruin) { if (b.close) { string(b, -bay / 2, bay / 2, 1.42, W / 2); string(b, -bay / 2, bay / 2, top - 0.25, W / 2, 1.7); corbels(b, -bay / 2, bay / 2, top - 0.24, W / 2, 0.62, 1); } else b.box(0, top - 0.25, W / 2 + 0.12, bay, 0.25, 0.34, 0.08); parapet(b, -bay / 2, bay / 2, top, W / 2 - 0.1, 0.8); }
    b.pop();
  }
  for (const s of [-1, 1]) for (let i = 0; i <= bays; i++) {
    b.push().move(s * (half + W / 2 - 0.1), 0, z0 - i * bay).rotY(s > 0 ? 0 : Math.PI);
    buttress(b, ruin ? aisleH * (0.4 + r() * 0.4) : aisleH + 0.6, 1.9, 1.05, pl.seed % 9973 + i);
    if (!ruin) { pinnacle(b, 0.9, aisleH + 0.4, 0, 0.72, big ? 5.2 : 3.4); if (b.close) { b.push().rotY(Math.PI / 2); gargoyle(b, 0, aisleH - 0.35, 1.35, 1); b.pop(); } }
    b.pop();
  }

  if (!ruin) {
    // --- Nave: arcade, clerestory, vault ribs, flying buttresses ---
    if (big) for (const s of [-1, 1]) {
      const x = (s * naveW) / 2;
      for (let i = 0; i < bays; i++) {
        b.push().move(x, 0, z0 - (i + 0.5) * bay).rotY((s * Math.PI) / 2);
        const ah = aisleH - 1.1, aw = bay - 1.35, cw = bay * 0.46, cy = aisleH + 3.2, ch = naveH - cy - 1.4;
        b.mat('ashlar').extrude(rect(-bay / 2, 0, bay / 2, naveH), [arch(aw, ah, 0, 0.02), arch(cw, ch, 0, cy)], b.close ? -0.438 : -0.45, 0.45, { edges: false });
        if (b.close) {
          // The nave side is what people see: real courses, voussoirs round the arcade and tracery in the clerestory.
          b.push().rotY(Math.PI); const low = arch(aw, ah, 0, 0.02), high = arch(cw, ch, 0, cy), g = [gapOf(low, 0.3), gapOf(high, 0.24)]; masonry(b, q, { x0: -bay / 2, x1: bay / 2, y0: 0, y1: aisleH + 0.42, z: 0.45, gaps: g, ...BIG, shade: 0.92, proud: 1 }); masonry(b, q, { x0: -bay / 2, x1: bay / 2, y0: aisleH + 2.92, y1: naveH - 2, z: 0.45, gaps: g, ...BIG, shade: 0.92, proud: 1 }); blocks(b, q, low, 0.34, 0.4, 0.5, { len: 0.4, bevel: 0.025, flat: true }); blocks(b, q, high, 0.26, 0.42, 0.49, { len: 0.36, flat: true }); tracery(b, 0, cy, cw, ch, 0.04, 3, -1); b.pop();
          soffit(b, q, low, -0.43, 0.43, 0.42, 0.85); soffit(b, q, high, -0.43, 0.43, 0.42, 0.85);
          for (const e of [-1, 1]) b.mat('block', 0.95).tube(low.map((p) => [p[0] * 0.975, p[1], e * 0.36] as const), low.map(() => 0.07), 6);
        }
        hood(b, 0, 0, aw, ah, 0.45, 2, 0.14); b.push().rotY(Math.PI); hood(b, 0, 0, aw, ah, 0.45, 2, 0.14); b.pop();
        tracery(b, 0, cy, cw, ch, 0, 3, lit); b.mat(M); hood(b, 0, cy, cw, ch, 0.45, 1);
        beam(b, pl.yaw, s, cw * 0.8, cy + 0.4, ch * 0.92);
        // Blind triforium.
        b.push().rotY(Math.PI); b.mat(M, 0.8); for (let k = 0; k < 5; k++) b.moulding(shift(archPath(0.85, 1.7, 1, 4), -2.1 + k * 1.05, aisleH + 0.75), -0.12, 0.45, 0.62); b.box(0, aisleH + 0.45, 0.55, bay, 0.2, 0.3, 0.05).box(0, aisleH + 2.7, 0.55, bay, 0.2, 0.3, 0.05); b.pop();
        if (b.close) { string(b, -bay / 2, bay / 2, naveH - 0.3, 0.45, 1.7); corbels(b, -bay / 2, bay / 2, naveH - 0.28, 0.45, 0.62, 1); masonry(b, q, { x0: -bay / 2, x1: bay / 2, y0: aisleH + 2.9, y1: naveH - 0.3, z: 0.45, gaps: [gapOf(arch(cw, ch, 0, cy), 0.16)], ...BIG }); } else b.mat(M).box(0, naveH - 0.3, 0.55, bay, 0.3, 0.34, 0.08); parapet(b, -bay / 2, bay / 2, naveH, 0.4, 0.95);
        b.pop();
      }
      for (let i = 0; i <= bays; i++) {
        const z = z0 - i * bay;
        // Clustered pier. It stops at a moulded capital where the arches spring, and only the shaft on the nave side runs on to the vault.
        const sp = aisleH - 1.1 - 0.894 * (bay - 1.35);
        b.mat(M, 0.9).lathe(x, z, [[0.95, 0.06], [0.95, 0.4], [0.74, 0.62], [0.56, 0.75], [0.56, sp - 0.5]], 8, false); b.lathe(x, z, [[0.6, sp - 0.52], [0.64, sp - 0.46], [0.6, sp - 0.4], [0.58, sp - 0.36], [0.78, sp - 0.08], [0.84, sp - 0.06], [0.84, sp + 0.06], [0.76, sp + 0.12], [0.3, sp + 0.13]], 12, false);
        for (let q = 0; q < 4; q++) { const a = (q * Math.PI) / 2, px = x + Math.cos(a) * 0.6, pz = z + Math.sin(a) * 0.6, inner = Math.abs(px) < naveW / 2 - 0.3; b.lathe(px, pz, [[0.2, 0.06], [0.2, 0.7], [0.13, 0.8], [0.13, inner ? naveH - 5.6 : sp - 0.42], [0.24, inner ? naveH - 5.2 : sp - 0.1]], 7); }
        if (i > 0) {
          // Flying buttress to the clerestory.
          b.push().move(s * (half + 0.9), 0, z).rotY(s > 0 ? 0 : Math.PI);
          const x1 = -(half + 0.9 - naveW / 2 - 0.4), n = 9, y0 = aisleH + 1.2, y1 = naveH - 3.4;
          const lower = Array.from({ length: n + 1 }, (_, k) => { const t = k / n; return [x1 * t, y0 + (y1 - y0) * Math.sin(t * 1.35) / Math.sin(1.35)] as const; });
          const upper = [[x1, y1 + 1.5], [0.35, y0 + 1.9], [0.35, y0]] as const;
          b.mat(M).extrude([...lower, ...upper], [], -0.3, 0.3); b.box(0.2, aisleH, 0, 1.1, y0 + 2.4 - aisleH, 0.95, 0.06); pinnacle(b, 0.2, y0 + 2.3, 0, 0.85, 4.4);
          b.pop();
        }
      }
    }
    // Vault: painted plaster webs between stone ribs.
    const vx = big ? naveW / 2 : half, spring = (big ? naveH : aisleH) - 5.4 * (big ? 1 : 0.6), rise = (big ? 4.8 : 2.6), N = 6;
    const curve = (t: number): number => spring + rise * Math.sqrt(Math.max(0, 1 - (1 - t) ** 2));
    for (const s of [-1, 1]) for (let i = 0; i < bays; i++) for (let k = 0; k < N; k++) { const a = k / N, c = (k + 1) / N, xa = s * vx * (1 - a), xc = s * vx * (1 - c), za = z0 - i * bay, zb = za - bay; b.mat('plaster', 0.55); if (s < 0) b.quad([xa, curve(a), za], [xa, curve(a), zb], [xc, curve(c), zb], [xc, curve(c), za]); else b.quad([xa, curve(a), zb], [xa, curve(a), za], [xc, curve(c), za], [xc, curve(c), zb]); }
    for (let i = 0; i <= bays; i++) for (const s of [-1, 1]) { const pts = Array.from({ length: N + 1 }, (_, k) => { const t = k / N; return [s * vx * (1 - t), curve(t) - 0.08, z0 - i * bay] as const; }); b.mat(M).tube(pts, pts.map(() => 0.17), 5); if (i < bays) for (const q of [0, 1]) { const dg = pts.map((p, k) => [p[0], p[1], z0 - (i + (q ? 1 - (k / N) * 0.5 : (k / N) * 0.5)) * bay] as const); b.tube(dg, dg.map(() => 0.12), 5); } }

    // Roofs.
    const roofLen = bays * bay + 4, cz = z0 - (bays * bay) / 2 + 0.5;
    b.push().move(0, 0, cz); roof(b, big ? naveW + 1.2 : half * 2 + 1, roofLen, big ? naveH + 0.2 : aisleH + 0.2, big ? 9.5 : half * 1.25); b.pop();
    if (big) for (const s of [-1, 1]) { b.mat('slate'); const xi = s * (naveW / 2 + 0.4), xo = s * (half + 0.2), y0 = aisleH + 0.35, y1 = aisleH + 2.8, za = z0 + 1, zb = back + 0.5, u = 0.12; b.mat(b.close ? 'hewn' : 'timber', 0.5); if (s > 0) b.quad([xo, y0 - u, zb], [xo, y0 - u, za], [xi, y1 - u, za], [xi, y1 - u, zb]); else b.quad([xo, y0 - u, za], [xo, y0 - u, zb], [xi, y1 - u, zb], [xi, y1 - u, za]); if (b.close) for (let z = za - 0.8; z > zb; z -= 1.5) wood(b, oak(q, 0.8)).hewn([xo - s * 0.4, y0 - 0.2, z], [xi, y1 - 0.25, z], 0.2, 0.18, q); b.mat('slate'); if (s > 0) b.quad([xo, y0, za], [xo, y0, zb], [xi, y1, zb], [xi, y1, za]); else b.quad([xo, y0, zb], [xo, y0, za], [xi, y1, za], [xi, y1, zb]); }

    // East wall and altar.
    const eh = big ? naveH : aisleH, ew = Math.min(naveW - 2.2, 7.5);
    b.push().move(0, 0, back).rotY(Math.PI);
    b.mat(M).extrude([[-half, 0], [half, 0], [half, aisleH], [naveW / 2, aisleH], [naveW / 2, eh], [0, eh + (big ? 9 : 5)], [-naveW / 2, eh], [-naveW / 2, aisleH], [-half, aisleH]], [arch(ew, eh - 5, 0, 3.4)], -W / 2, W / 2);
    tracery(b, 0, 3.4, ew, eh - 5, 0, 5, 0.7); if (b.close) { b.push().rotY(Math.PI); tracery(b, 0, 3.4, ew, eh - 5, 0.04, 5, -1); blocks(b, q, arch(ew, eh - 5, 0, 3.4), 0.34, W / 2 - 0.03, W / 2 + 0.05, { len: 0.44, flat: true }); b.pop(); } hood(b, 0, 3.4, ew, eh - 5, W / 2, 2); masonry(b, q, { x0: -half, x1: half, y0: 0, y1: aisleH, z: W / 2 + 0.012, gaps: [gapOf(arch(ew, eh - 5, 0, 3.4), 0.2)], ...BIG }); if (big) masonry(b, q, { x0: -naveW / 2, x1: naveW / 2, y0: aisleH, y1: eh, z: W / 2 + 0.012, gaps: [gapOf(arch(ew, eh - 5, 0, 3.4), 0.2)], ...BIG }); b.pop();
    b.mat(M).box(0, 0, back + 5.5, 7, 0.22, 6.5, 0.05).box(0, 0.22, back + 5.3, 5.4, 0.2, 4.6, 0.05).box(0, 0.4, back + 5.5, 3.3, 1.05, 1.3, 0.06);
    b.mat('cloth').tint(0.32, 0.05, 0.05).box(0, 1.46, back + 5.5, 3.4, 0.03, 1.4).quad([-0.7, 0.55, back + 6.21], [0.7, 0.55, back + 6.21], [0.7, 1.48, back + 6.21], [-0.7, 1.48, back + 6.21]);
    candles(b, -1.2, 1.5, back + 5.5, r, 4); candles(b, 1.2, 1.5, back + 5.5, r, 4);
    // Pews and floor candle stands.
    for (let i = 1; i < bays - 2; i++) for (let k = 0; k < 3; k++) for (const s of [-1, 1]) { const x = s * (naveW * 0.27), z = z0 - i * bay - k * 1.7, w = naveW * 0.3; wood(b, [0.8, 0.74, 0.66]).box(x, 0.42, z, w, 0.07, 0.42).box(x, 0.06, z - 0.22, w, 0.95, 0.06).box(x - w / 2, 0.06, z, 0.07, 0.8, 0.5).box(x + w / 2, 0.06, z, 0.07, 0.8, 0.5); }
    for (const s of [-1, 1]) for (let i = 0; i < 4; i++) candleStand(b, s * (big ? 5.2 : 4), -14 - i * 12, r);
  } else {
    // Fallen masonry, one surviving gable and an altar stub.
    b.push().move(0, 0, back).rotY(Math.PI);
    b.mat('rubble').extrude([[-half, 0], [half, 0], [half, aisleH * 0.6], [half * 0.55, aisleH], [0.4, aisleH + 4.2], [-0.3, aisleH + 3.6], [-half * 0.7, aisleH * 1.05], [-half, aisleH * 0.8]], [arch(2.6, 5, 0, 2.2)], -W / 2, W / 2);
    b.mat(M); hood(b, 0, 2.2, 2.6, 5, W / 2, 2); b.moulding(shift(archPath(1.3, 3, 1, 4), -0.65, 2.2), -0.08, -0.1, 0.1); b.box(0, 2.2, 0, 0.12, 2.6, 0.2); b.pop();
    for (let i = 0; i < 46; i++) { const s = 0.18 + r() * r() * 0.75; b.push().move((r() - 0.5) * half * 2.4, -0.05, z0 - r() * bays * bay).rotY(r() * 6).rotX((r() - 0.5) * 0.9); b.mat(r() < 0.6 ? 'ashlar' : 'rubble', 0.85).box(0, 0, 0, s * 1.5, s, s, s * 0.15, false); b.pop(); }
    b.mat(M, 0.85).box(0, 0, back + 4, 1.9, 0.95, 0.9, 0.08);
  }

  // --- West front ---
  const fw = half + (d.towers === 2 ? 0 : 0.4), gH = ruin ? aisleH * 0.8 : big ? naveH : aisleH, dh = Math.min(6.4, d.door * 1.75);
  const front = ruin ? jag(-fw, fw, gH, r) : d.towers === 2 ? rect(-naveW / 2 - 0.2, 0, naveW / 2 + 0.2, gH + 1.5) : ([[-fw, 0], [fw, 0], [fw, gH], [0, gH + half * 1.3], [-fw, gH]] as [number, number][]);
  // A broken wall ends in loose courses, not in a clean cut.
  const crest = (line: readonly (readonly [number, number])[], x0: number, x1: number, z: number, depth: number): void => { if (!b.close) return; const sky = skyline(line as V2[]); for (let x = x0 + 0.1; x < x1 - 0.1;) { const w = range(q, 0.28, 0.65), n = depth > 1.2 ? 3 : 2; for (let k = 0; k < n; k++) if (q() < 0.72) { b.uvShift = [q() * 9, q() * 9]; b.push().move(x + w / 2, sky(Math.min(x1, x + w / 2)) - 0.1, z - depth / 2 + ((k + 0.5) * depth) / n).rotY((q() - 0.5) * 0.4).rotZ((q() - 0.5) * 0.22); b.mat('dressed').tint(...stoneTone(q, 0.95)).box(0, 0, 0, w * 0.95, range(q, 0.14, 0.34), (depth / n) * 0.96, 0.035).pop(); } x += w; } b.uvShift = [0, 0]; };
  if (ruin && b.close) { crest(front, -fw, fw, -0.9, 1.8); b.push().move(0, 0, -1.8).rotY(Math.PI); masonry(b, q, { x0: -fw, x1: fw, y0: 0, y1: gH * 1.1, z: 0.012, gaps: [gapOf(arch(d.door, dh, 0, 0), 0.02)], rough: true, top: (x) => skyline(front)(-x) }); b.pop(); for (const s of [-1, 1]) { b.push().rotY((s * Math.PI) / 2); const top = skyline(front)(s * (fw - 0.05)); masonry(b, q, { x0: s > 0 ? 0 : -1.8, x1: s > 0 ? 1.8 : 0, y0: 0, y1: top + 0.1, z: fw, rough: true }); b.pop(); } }
  const rose = !ruin && big ? 3.4 : 0, ry = big ? gH - 6 : 0;
  const portal = arch(d.door + 2, dh + 1.28, 0, 0); b.mat(ruin ? 'rubble' : 'ashlar').extrude(front, [arch(d.door, dh, 0, 0), ...(rose ? [circle(0, ry, rose, 28)] : [])], -1.8, -skin);
  if (b.close) { const X = d.towers === 2 ? naveW / 2 + 0.2 : fw, tops = gH + (d.towers === 2 ? 1.5 : 0), sky = ruin ? skyline(front) : undefined, gaps = [gapOf(portal, 0.05), ...(rose ? [gapOf(circle(0, ry, rose + 0.5, 28) as V2[], 0.03)] : [])], raking = (y: number): [number, number] => { const e = y < gH ? X : X * (1 - (y - gH) / (half * 1.3)); return [-e, e]; }; masonry(b, q, { x0: -X, x1: X, y0: 0, y1: ruin ? gH * 1.1 : d.towers === 2 ? tops : gH + half * 1.3 - 0.4, z: 0, gaps, ...BIG, ...(ruin ? { rough: true, top: sky, course: undefined } : d.towers === 2 ? {} : { span: raking }) }); if (!ruin) { plinth(b, q, -X, X, 0, 0.8, 0.1, [[-d.door / 2 - 1.4, d.door / 2 + 1.4]]);  for (const s of [-1, 1]) if (!big) string(b, s > 0 ? d.door / 2 + 1.5 : -X, s > 0 ? X : -d.door / 2 - 1.5, gH * 0.62, 0, 1.2); } }
  b.mat(M); for (let i = 0; i < 5; i++) b.moulding(archPath(d.door + i * 0.5, dh + i * 0.32, 1.05), 0.24, -0.1, 0.2 + i * 0.17);
  if (!ruin) {
    // Column shafts and figures in the portal jambs.
    for (const s of [-1, 1]) for (let i = 0; i < 4; i++) { const x = s * (d.door / 2 + 0.3 + i * 0.42), z = 0.62 + i * 0.1; b.mat(M, 0.92).lathe(x, z, [[0.17, 0], [0.17, 0.5], [0.09, 0.6], [0.09, 1.1], [0.2, 1.3]], 7); if (i > 0) mourner(b, x, 1.3, z, 0.95, s * -0.3); if (b.close && i > 0) { b.mat(M, 1.05).lathe(x, z, [[0.12, 3.2], [0.25, 3.3], [0.27, 3.42], [0.2, 3.46], [0.05, 3.95], [0, 4.0]], 6, false); for (let k = 0; k < 6; k++) { const a = k * 1.047; b.lathe(x + Math.sin(a) * 0.23, z + Math.cos(a) * 0.23, [[0.035, 3.3], [0.035, 3.56], [0, 3.76]], 4, false); } } }
    
    // Gabled porch over the portal.
    const gx = d.door / 2 + 2.6, gy = dh + 1.9, gt = dh + 6.6, eye = circle(0, gy + 1.5, 0.8, 20) as [number, number][], slope = (y: number): [number, number] => { const e = gx * (1 - (y - gy) / (gt - gy)); return [-e, e]; };
    b.mat(M).extrude([[-gx, gy], [gx, gy], [0, gt]], [eye], 0.05, 0.55); if (b.close) masonry(b, q, { x0: -gx, x1: gx, y0: gy, y1: gt - 0.3, z: 0.56, gaps: [gapOf(circle(0, gy + 1.5, 0.98, 20) as V2[], 0.05)], span: slope, ...BIG, course: [0.3, 0.42], long: [0.4, 0.85] });
    b.mat(M).moulding(eye as V2[], -0.2, 0.3, 0.68, true); for (let k = 0; k < 6; k++) { const a = k * 1.047; b.moulding(circle(Math.cos(a) * 0.42, gy + 1.5 + Math.sin(a) * 0.42, 0.23, 8), -0.06, 0.2, 0.45, true); } b.mat('dark').quad([-0.8, gy + 0.7, 0.18], [0.8, gy + 0.7, 0.18], [0.8, gy + 2.3, 0.18], [-0.8, gy + 2.3, 0.18]); b.mat(M);
    b.moulding([[-gx, gy], [0, gt], [gx, gy]], 0.3, 0, 0.86); string(b, -gx - 0.2, gx + 0.2, gy - 0.12, 0.5, 1.6); b.mat(M); b.box(0, gy - 0.3, 0.28, gx * 2 + 0.2, 0.2, 0.5, 0.04, false); if (b.close) for (const s of [-1, 1]) for (let k = 1; k < 8; k++) { const t = k / 8, cx = s * (gx * (1 - t) + 0.2), cy = gy + (gt - gy) * t + 0.2; b.tube([[cx - s * 0.1, cy - 0.16, 0.42], [cx + s * 0.13, cy, 0.42], [cx + s * 0.2, cy + 0.2, 0.42], [cx + s * 0.05, cy + 0.26, 0.42]], [0.07, 0.12, 0.08, 0.02], 6); }
    pinnacle(b, 0, dh + 6.7, 0.42, 0.42, 2.4); for (const s of [-1, 1]) { pinnacle(b, s * (d.door / 2 + 2.75), dh + 0.6, 0.4, 0.7, 6.4); b.mat(M); const k = b.close ? 14 : 1, H = (dh + 0.6) / k; for (let i = 0; i < k; i++) { b.uvShift = [q() * 9, q() * 9]; b.mat(M).tint(...stoneTone(q)).box(s * (d.door / 2 + 2.75), i * H, 0.34, 0.8, H - (b.close ? 0.01 : 0), 0.9, 0.025); } b.uvShift = [0, 0]; }
    // Doors stand open.
    for (const s of [-1, 1]) { b.push().move(s * d.door / 2, 0, -0.9).rotY(s * 1.25); const w = d.door / 2 - 0.05, H = dh * 0.72; if (b.close) { const n = 6; for (let i = 0; i < n; i++) { const x0 = -s * ((w * i) / n), x1 = -s * ((w * (i + 1)) / n), a = Math.min(x0, x1) + 0.005, c = Math.max(x0, x1) - 0.005; for (const f of [0, Math.PI]) { b.uvShift = [q() * 5, q() * 5]; b.push().rotY(f); wood(b, oak(q, 0.95)).prism(rect(f ? -c : a, 0.05, f ? -a : c, H - q() * 0.02), 0, 0.055 + q() * 0.008, 0.01, { sides: true, joint: 0.4 }); b.pop(); } } b.uvShift = [0, 0]; } else b.mat('timber', 0.8).box(-s * w / 2, 0.05, 0, w, H, 0.12); iron(b, 0.65); for (const y of [0.7, dh * 0.36, dh * 0.62]) { b.box(-s * w / 2, y, 0, w, 0.09, 0.15, 0.01, false); if (b.close) for (let i = 0; i < 9; i++) for (const f of [-1, 1]) b.push().move(-s * w * (0.06 + i * 0.11), y + 0.045, f * 0.075).rotX((f * Math.PI) / 2).lathe(0, 0, [[0.026, 0], [0.018, 0.016], [0, 0.02]], 6).pop(); } b.pop(); }
  }
  if (rose) {
    b.push().move(0, ry, -0.7); b.mat('stained').tint(1.1, 1.1, 1.1).extrude(circle(0, 0, rose, 28), [], -0.04, 0, { back: true, edges: false }); b.mat(M, 1.05);
    for (let i = 0; i < 12; i++) { const a = (i / 12) * 6.2832; b.push().rotZ(a).box(0, 0.8, 0.06, 0.1, rose * 0.55, 0.16); b.moulding(shift(archPath(1.35, 1.1, 1, 4), 0, rose * 0.62), -0.09, 0, 0.16); b.pop(); }
    for (const q of [0.75, rose * 0.62]) b.moulding(circle(0, 0, q, 28), -0.11, 0, 0.18, true);
    b.pop(); for (let i = 0; i < 3; i++) b.mat(M).moulding(circle(0, ry, rose + i * 0.22, 28), -0.22, 0, 0.4 - i * 0.12, true);
    // Gallery of kings below the rose, then the gable.
    for (let i = 0; i < 9; i++) { const x = -4.6 + i * 1.15; b.moulding(shift(archPath(0.95, 2.3, 1, 4), x, ry - rose - 3.3), 0.1, 0, 0.35); mourner(b, x, ry - rose - 3.3, 0.18, 0.98, 0); }
    b.box(0, ry - rose - 3.6, 0.2, naveW, 0.3, 0.6, 0.08); parapet(b, -naveW / 2, naveW / 2, gH + 1.5, 0.05, 1.1); if (b.close) { string(b, -naveW / 2, naveW / 2, gH + 1.2, 0, 1.6); corbels(b, -naveW / 2, naveW / 2, gH + 1.22, 0, 0.62, 1.2); } b.mat(M);
    b.extrude([[-naveW / 2 + 1, gH + 1.6], [naveW / 2 - 1, gH + 1.6], [0, gH + 10.4]], [circle(0, gH + 4.3, 1, 16)], -1.2, -0.6); if (b.close) { const X = naveW / 2 - 1, y0 = gH + 1.6, g = 8.8; b.push().move(0, 0, -0.6 + 0.012); masonry(b, q, { x0: -X, x1: X, y0, y1: y0 + g - 0.4, z: 0, gaps: [gapOf(circle(0, gH + 4.3, 1.1, 16) as V2[], 0.08)], span: (y) => { const e = X * (1 - (y - y0) / g); return [-e, e]; }, ...BIG }); b.mat(M).moulding([[-X, y0], [0, y0 + g], [X, y0]], 0.3, -0.5, 0.25); b.moulding(circle(0, gH + 4.3, 1, 16), -0.24, -0.1, 0.16, true); for (let k = 0; k < 4; k++) { const a = k * 1.5708 + 0.785; b.moulding(circle(Math.cos(a) * 0.5, gH + 4.3 + Math.sin(a) * 0.5, 0.44, 10), -0.08, -0.35, -0.2, true); } b.pop(); for (const s of [-1, 1]) for (let k = 1; k < 7; k++) { const t = k / 7; b.box(s * X * (1 - t) + s * 0.16, y0 + g * t + 0.2, -0.75, 0.3, 0.34, 0.34, 0.12); } pinnacle(b, 0, y0 + g, -0.75, 0.42, 2.6); }
  }
  if (d.towers === 2 && !ruin) for (const s of [-1, 1]) { b.push().move(s * (half + 1.1 - d.tw / 2), 0, -4.2); tower(b, d.tw, d.towerH, naveH, pl.seed + s); b.pop(); }
  if (d.towers === 0 && !ruin) { b.push().move(0, 0, 0); pinnacle(b, 0, gH + half * 1.3, -0.9, 0.8, 4); b.pop(); }
  b.grimeBase = null; b.stain = null;
}

const arch = (w: number, h: number, x: number, y: number): [number, number][] => shift(archPath(w, h, 1.05), x, y) as [number, number][];
function jag(x0: number, x1: number, h: number, r: () => number): [number, number][] {
  const n = 7, out: [number, number][] = [[x0, 0], [x1, 0]];
  for (let i = 0; i <= n; i++) out.push([x1 + ((x0 - x1) * i) / n, h * (0.72 + r() * 0.36)]);
  return out;
}
/** Sunbeam prism. Every vertex sits on the window, and the shader pushes the far end along the light. Colour carries the wall's outward direction. */
function beam(b: MeshBuilder, yaw: number, s: number, w: number, y: number, h: number): void {
  b.mat('beam').tint(Math.cos(yaw) * s * 0.5 + 0.5, -Math.sin(yaw) * s * 0.5 + 0.5, 0);
  const c: [number, number][] = [[-w / 2, y], [w / 2, y], [w / 2, y + h * 0.8], [0, y + h], [-w / 2, y + h * 0.8]];
  for (let i = 0; i < 5; i++) { const p = c[i], q = c[(i + 1) % 5]; for (let k = 0; k < 4; k++) b.quad([p[0], p[1], -0.5], [q[0], q[1], -0.5], [q[0], q[1], -0.5], [p[0], p[1], -0.5], [[i / 5, k / 4], [(i + 1) / 5, k / 4], [(i + 1) / 5, (k + 1) / 4], [i / 5, (k + 1) / 4]]); }
}
function roof(b: MeshBuilder, w: number, d: number, y: number, rise: number): void {
  const X = w / 2 + 0.25, Z = d / 2, L = Math.hypot(X, rise), T = 2.8;
  const rows = b.close ? Math.round(L / 0.55) : 1, segs = b.close ? Math.max(2, Math.round((2 * Z) / 3)) : 1, h = b.close ? 0.045 : 0, r = makeRng(Math.round(w * 100)), P = (s: number, u: number, t: number, e: number): [number, number, number] => [s * (X * (1 - u) + (e * rise) / L), y + rise * u + (e * X) / L + (b.close ? Math.sin(t * 9 + u * 5 + s) * 0.03 * Math.sin(u * Math.PI) : 0), -Z + 2 * Z * t], uv = (s: number, t: number, u: number): [number, number] => [((t - 0.5) * 2 * Z * -s) / T, (u * L) / T];
  for (const s of [-1, 1]) for (let k = 0; k < rows; k++) for (let i = 0; i < segs; i++) { const u0 = k / rows, u1 = (k + 1) / rows, t0 = i / segs, t1 = (i + 1) / segs, e = h * (0.7 + r() * 0.6), q = b.close ? 0.86 + r() * 0.24 : 1, a = P(s, u0, t0, e), c = P(s, u0, t1, e), f = P(s, u1, t1, 0), g = P(s, u1, t0, 0); b.mat('slate', q); if (s > 0) b.quad(c, a, g, f, [uv(s, t1, u0), uv(s, t0, u0), uv(s, t0, u1), uv(s, t1, u1)]); else b.quad(a, c, f, g, [uv(s, t0, u0), uv(s, t1, u0), uv(s, t1, u1), uv(s, t0, u1)]); if (b.close) { b.mat('slate', 0.5); const m = P(s, u0, t0, -0.01), n = P(s, u0, t1, -0.01); if (s > 0) b.quad(n, m, a, c); else b.quad(m, n, c, a); } }
  iron(b, 0.8); const n = Math.round((2 * Z) / 0.9); for (let i = 0; i < n; i++) { const z = -Z + (i + 0.5) * ((2 * Z) / n); b.box(0, y + rise - 0.1, z, 0.1, 0.35, (2 * Z) / n); b.lathe(0, z, [[0.09, y + rise + 0.2], [0.14, y + rise + 0.36], [0, y + rise + 0.75]], 4, false); }
}
function tower(b: MeshBuilder, w: number, h: number, naveH: number, seed: number): void {
  const M = b.close ? 'dressed' : 'ashlar', q0 = makeRng(seed);
  const levels = [0, 11, naveH, h];
  for (let l = 0; l < 3; l++) {
    const y = levels[l], H = levels[l + 1] - y, belfry = l === 2, ww = belfry ? w * 0.27 : w * 0.24, wh = Math.min(H - 3, belfry ? H - 3.5 : 7);
    for (let q = 0; q < 4; q++) {
      b.push().rotY((q * Math.PI) / 2).move(0, y, w / 2 - 0.5);
      const holes = belfry ? [arch(ww, wh, -w * 0.19, 1.8), arch(ww, wh, w * 0.19, 1.8)] : [arch(ww, wh, 0, 2)];
      b.mat('ashlar').extrude(rect(-w / 2, 0, w / 2, H), holes, -0.5, b.close ? 0.488 : 0.5, { edges: false }); masonry(b, q0, { x0: -w / 2 + 0.7, x1: w / 2 - 0.7, y0: 0, y1: H, z: 0.5, gaps: holes.map((g) => gapOf(g, 0.16)), ...BIG, long: [0.45, 0.95], lift: y });
      if (belfry) for (const x of [-w * 0.19, w * 0.19]) { /* The bell chamber is dark: without this the sky shows straight through both walls. */ b.mat('dark').quad([x - ww * 0.7, 1.6, -0.75], [x + ww * 0.7, 1.6, -0.75], [x + ww * 0.7, wh + 2.1, -0.75], [x - ww * 0.7, wh + 2.1, -0.75]); wood(b, [0.42, 0.4, 0.38]); for (let k = 0; k < wh / 0.55 - 1; k++) { b.push().move(x, 2 + k * 0.55, 0).rotX(0.7).box(0, 0, 0, ww, 0.05, 0.6, 0, false).pop(); } b.mat(M); hood(b, x, 1.8, ww, wh, 0.5, 2, 0.14); } else { tracery(b, 0, 2, ww, wh, 0, 2, 0.5); b.mat(M); hood(b, 0, 2, ww, wh, 0.5, 2, 0.15); }
      b.mat(M).box(0, H - 0.35, 0.6, w + 0.5, 0.4, 0.45, 0.1); if (b.close) { if (l === 2) corbels(b, -w / 2 + 0.8, w / 2 - 0.8, H - 0.36, 0.5, 0.6, 1.4); else string(b, -w / 2, w / 2, H * 0.62, 0.5, 1.2); if (!l) plinth(b, q0, -w / 2, w / 2, 0.5, 0.9, 0.14); }
      if (!belfry && l === 1) for (let k = 0; k < 5; k++) b.moulding(shift(archPath(0.9, 1.5, 1, 3), -w / 2 + (k + 0.5) * (w / 5), H - 2.2), -0.1, 0.5, 0.64);
      b.pop();
    }
  }
  for (const sx of [-1, 1]) for (const sz of [-1, 1]) {
    if (b.close) { const n = Math.round(h / 0.6); for (let k = 0; k < n; k++) { const y = (k * h) / n, W = y < h * 0.55 ? 1.5 : 1.15, e = (q0() - 0.5) * 0.02; b.uvShift = [q0() * 9, q0() * 9]; const t = stoneTone(q0, 1); b.mat('dressed').tint(t[0] * LIME[0], t[1] * LIME[1], t[2] * LIME[2]).box(sx * w / 2, y, sz * w / 2, W + e, h / n + 0.002, W - e, 0.022); } b.uvShift = [0, 0]; b.mat('dressed', 1.04).box(sx * w / 2, h * 0.55 - 0.1, sz * w / 2, 1.62, 0.22, 1.62, 0.1, false).box(sx * w / 2, 0, sz * w / 2, 1.75, 0.95, 1.75, 0.1); } else b.mat('ashlar').box(sx * w / 2, 0, sz * w / 2, 1.5, h * 0.55, 1.5, 0.12).box(sx * w / 2, h * 0.55, sz * w / 2, 1.15, h * 0.45, 1.15, 0.1);
    pinnacle(b, sx * w / 2, h, sz * w / 2, 1.05, 7.5);
  }
  for (let q = 0; q < 4; q++) { b.push().rotY((q * Math.PI) / 2); parapet(b, -w / 2 + 0.5, w / 2 - 0.5, h, w / 2, 1.2); b.pop(); }
  // Broached spire with lucarnes and crockets.
  const S = 21, R = w * 0.5;
  const tiers = b.close ? 26 : 1; b.mat('slate').lathe(0, 0, [[R, h + 0.2], [R * 0.86, h + 1.6]], 8, false, Math.PI / 8); for (let k = 0; k < tiers; k++) { const f = (t: number): number => R * 0.86 + (0.12 - R * 0.86) * t, a = k / tiers, c = (k + 1) / tiers, lift = b.close ? 0.045 : 0; b.mat('slate', 0.9 + q0() * 0.18).lathe(0, 0, [[f(a) + lift, h + 1.6 + (S - 1.6) * a], [f(c), h + 1.6 + (S - 1.6) * c]], 8, false, Math.PI / 8); }
  for (let q = 0; q < 8; q++) { const a = (q / 8) * 6.2832 + Math.PI / 8; b.mat(M); for (let k = 1; k < 13; k++) { const t = k / 13, rr = R * 0.86 * (1 - t) + 0.12; b.box(Math.sin(a) * rr, h + 1.6 + (S - 1.6) * t, Math.cos(a) * rr, 0.24 * (1.2 - t), 0.3, 0.24 * (1.2 - t), 0.07); } }
  for (let q = 0; q < 4; q++) { b.push().rotY((q * Math.PI) / 2).move(0, h + 1.8, R * 0.66); b.mat(M).extrude([[-0.8, 0], [0.8, 0], [0.8, 2.2], [0, 4], [-0.8, 2.2]], [arch(0.8, 1.9, 0, 0.3)], -1, 0.35); b.pop(); }
  iron(b).lathe(0, 0, [[0.13, h + S - 0.4], [0.32, h + S], [0.06, h + S + 0.4], [0.05, h + S + 2.6], [0, h + S + 2.8]], 6); b.box(0, h + S + 1.7, 0, 1.1, 0.12, 0.12);
}
export function candles(b: MeshBuilder, x: number, y: number, z: number, r: () => number, n: number): void {
  for (let i = 0; i < n; i++) { const px = x + (r() - 0.5) * 0.5, pz = z + (r() - 0.5) * 0.35, h = 0.08 + r() * 0.24; b.mat('wax').lathe(px, pz, [[0.032, y], [0.028, y + h], [0, y + h + 0.004]], 6); b.mat('flame').lathe(px, pz, [[0.003, y + h + 0.01], [0.013, y + h + 0.035], [0, y + h + 0.085]], 5); }
}
export function candleStand(b: MeshBuilder, x: number, z: number, r: () => number): void {
  iron(b).lathe(x, z, [[0.3, 0.06], [0.06, 0.14], [0.035, 0.3], [0.035, 1.35], [0.12, 1.42], [0.36, 1.46], [0.38, 1.52], [0.3, 1.53], [0, 1.53]], 8);
  candles(b, x, 1.53, z, r, 7);
}
