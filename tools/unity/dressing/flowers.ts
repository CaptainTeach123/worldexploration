/** Painters of the white star flower, in the terms of tools/bake-textures.ts, whose code they join when tools/unity/textures.ts borrows it. */
export const FLOWERS = String.raw`/** White flower with narrow, pointed petals, open towards the viewer. \`tilt\` foreshortens it. */
function starFlower(s: Sheet, x: number, y: number, R: number, h: number, cold: number, tilt = 1): void {
  const r = s.r, a0 = r() * 6.283, n = r() < 0.7 ? 6 : 5, c = mul(mix([188, 191, 184], [142, 158, 184], cold), 0.86 + r() * 0.14);
  for (let i = 0; i < n; i++) { const a = a0 + (i / n) * 6.283 + (r() - 0.5) * 0.16, ax = Math.cos(a), ay = Math.sin(a) * tilt; s.leaf(x, y, Math.atan2(ay, ax), R * Math.hypot(ax, ay) * (0.9 + r() * 0.2), OVATE(0.17 / Math.max(0.55, Math.hypot(ax, ay))), mul(c, 0.86 + r() * 0.14), h, { stalk: 0, lod: true, bend: (r() - 0.5) * 0.3 }); }
  s.col += \`<circle cx="\${f1(x)}" cy="\${f1(y)}" r="\${f1(R * 0.15)}" fill="\${rgb([92, 96, 62])}"/><circle cx="\${f1(x)}" cy="\${f1(y)}" r="\${f1(R * 0.08)}" fill="\${rgb([196, 178, 92])}"/>\`;
}
/** Strap-leaved plant with white star flowers on thin stems, seen from the side. It grows on graves. */
function bloom(): Sheet {
  const r = makeRng(303), s = new Sheet(r);
  for (let i = 0; i < 26; i++) { const z = i / 26, a = UP + (r() - 0.5) * 2, L = LS * (0.36 + r() * 0.42) * (1 - Math.abs(a - UP) * 0.22); s.leaf(LS * (0.5 + (r() - 0.5) * 0.18), LS - 3, a, L, OVATE(0.036 + r() * 0.016), mul(mix(hex(0x242e26), hex(0x4a5a46), r()), 0.5 + z * 0.65), 0.15 + z * 0.4, { stalk: 0, veins: 0, bend: (a - UP) * (0.5 + r() * 0.5) }); }
  for (let i = 0; i < 11; i++) { const a = UP + (r() - 0.5) * 1.25, q = wander(r, LS * (0.5 + (r() - 0.5) * 0.1), LS - 3, a, LS * (0.42 + r() * 0.42), 7, 0.16), e = q.ps[7]; if (Math.min(e[0], e[1], LS - e[0]) < 72) continue; s.stroke(q.ps, 7, hex(0x37432f), 0.5, 4); starFlower(s, e[0], e[1], 46 + r() * 22, 0.6 + (i / 11) * 0.4, r() < 0.25 ? 0.9 : r() * 0.25, 0.5 + r() * 0.5); }
  return s;
}
/** The same plant from above: a cushion of straps with a few open flowers. */
function starBed(): Sheet {
  const r = makeRng(311), s = new Sheet(r), inside = (x: number, y: number, m: number): boolean => Math.min(x, y, LS - x, LS - y) > m;
  for (let i = 0; i < 110; i++) { const z = i / 110, d = LS * 0.4 * r() ** 0.7, a = r() * 6.283, x = LS / 2 + Math.cos(a) * d, y = LS / 2 + Math.sin(a) * d, t = a + (r() - 0.5) * 2.4, L = 130 + r() * 170; if (!inside(x + Math.cos(t) * L, y + Math.sin(t) * L, 14)) continue; s.leaf(x, y, t, L, OVATE(0.06 + r() * 0.03), mul(mix(hex(0x1f2822), hex(0x43523f), r()), 0.45 + z * 0.65), 0.1 + z * 0.4, { stalk: 0, veins: 0, bend: (r() - 0.5) * 0.8 }); }
  const at: P2[] = []; for (let i = 0; i < 160 && at.length < 15; i++) { const d = LS * 0.42 * Math.sqrt(r()), a = r() * 6.283, x = LS / 2 + Math.cos(a) * d, y = LS / 2 + Math.sin(a) * d; if (!inside(x, y, 66) || at.some((q) => Math.hypot(q[0] - x, q[1] - y) < 120)) continue; at.push([x, y]); starFlower(s, x, y, 36 + r() * 26, 0.6 + (at.length / 15) * 0.4, r() < 0.22 ? 0.9 : r() * 0.3, 0.7 + r() * 0.3); }
  return s;
}
`.replaceAll('\\`', '`').replaceAll('\\${', '${');
