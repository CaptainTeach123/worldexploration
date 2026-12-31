import type { MeshBuilder } from '@nocturne/engine/renderer/meshBuilder';
import type { Placement } from '@tln/game/world/types';
import { makeRng, range } from '@tln/shared/math';
import { TILES } from '../../../apps/client/src/view/library';
import { buildProp } from '../../../apps/client/src/kit/props';
import { DETAIL } from '../detail/kit';
import { openDoor } from '../detail/open';
import { FRONTS, openShop } from '../shops/front';
import { INTERIORS } from '../shops/rooms';
import { shopOf } from '../shops/shops';
import { lanternHead } from '../../../apps/client/src/kit/house';
import { chain } from './kit/iron';
import { MOURNING } from './kit/mourning';
import { buildTuft } from './kit/trees';
import { STREETS } from '../streets/kit';

/** Materials that only the dressing uses, with the metres that one repeat covers. See tools/unity/materials.ts. */
Object.assign(TILES, { marble: 1.7, grille: 1.2, soil: 3.1, film: 1, leaf_bloom: 1, leaf_star: 1, leaf_bramble: 1, leaf_twig: 1, leaf_beard: 1 });
/** Those of the detail pass: cloth that the wind moves, silk, running water, and things that swing from a hinge. */
Object.assign(TILES, { linen: 1, web: 1, stream: 1, glaze: 1, hang_iron: 1.2, hang_board: 1.1, hang_cloth: 1, hang_wax: 1, hang_flame: 1, hang_leaf: 1 });
/** Those of the streets: the lid over houses that the cutaway sinks, and ivy on bridges. */
Object.assign(TILES, { lid: 2.8, lidstone: 1.7, lidwood: 1.5, leaf_span: 1 });

/** A few white flowers in the dark leaves that grow between them. */
function flowers(b: MeshBuilder, p: Placement): void {
  const r = makeRng(900 + (p.p?.v ?? 0) * 13), lod = b.close ? 0 : 1, n = 4;
  for (let i = 0; i < n; i++) { const a = (i / n) * 6.283 + r(), d = i ? range(r, 0.16, 0.42) : 0; b.push().move(Math.sin(a) * d, 0, Math.cos(a) * d).rotY(r() * 6.283).scale(range(r, 0.55, 0.95)); buildTuft(b, i < 2 ? 'bloom' : r() < 0.6 ? 'ivy' : 'fern', 1 + ((i + (p.p?.v ?? 0)) % 4), lod); b.pop(); }
}

/** Iron chain across a street with lanterns, and a few black ribbons. It hangs where the browser game has coloured pennants, and has its lights at the same places. */
function hanging(b: MeshBuilder, p: Placement): void {
  const r = makeRng(p.seed), L = p.p!.len, h = p.p!.h ?? 6.4, sag = L * 0.09, lamps = p.p!.lamps ?? 3, y = (t: number): number => h - sag * 4 * t * (1 - t);
  chain(b, [-L / 2, h, 0], [L / 2, h, 0], sag, 0.09);
  for (let i = 0; i < lamps; i++) { const t = (i + 1) / (lamps + 1), x = (t - 0.5) * L; chain(b, [x, y(t), 0], [x, y(t) - 0.42, 0], 0, 0.055); lanternHead(b, x, y(t) - 1.05, 0, 0.85); }
  for (let i = 0; i < L / 2.2; i++) {
    const t = 0.06 + r() * 0.88, x = (t - 0.5) * L, w = range(r, 0.035, 0.07), d = range(r, 0.5, 1.15), a = (r() - 0.5) * 0.3, k = range(r, 0.5, 1); b.mat('cloth').tint(0.05 * k, 0.045 * k, 0.05 * k);
    for (let q = 0; q < 3; q++) { const u = q / 3, v = (q + 1) / 3, z = (e: number): number => a * e + Math.sin(e * 4 + i) * 0.05; b.quad([x - w, y(t) - d * v, z(v)], [x + w, y(t) - d * v, z(v) * 0.7], [x + w, y(t) - d * u, z(u) * 0.7], [x - w, y(t) - d * u, z(u)]); }
  }
}

/** What the dressing builds in place of the browser game's version. */
export const REPLACED = ['garland'];

/** Builds anything that the world of the Unity version can hold: the kit of the browser game, and the dressing. */
export function build(b: MeshBuilder, p: Placement): void {
  if (p.kind === 'flowers') return flowers(b, p);
  if (p.kind === 'garland') return hanging(b, p);
  const own = MOURNING[p.kind] ?? DETAIL[p.kind] ?? STREETS[p.kind] ?? FRONTS[p.kind] ?? INTERIORS[p.kind];
  if (own) own(b, makeRng(p.seed), p); else buildProp(b, p);
  if (p.kind === 'house') { const s = shopOf(p); if (s) openShop(b, p, s); else openDoor(b, p); }
}
/** Dressing that is drawn as instances together with the undergrowth: each kind with its individuals. */
export const STREWN: Record<string, { list: { p: Record<string, number>; seed: number }[]; pick: (p: Placement) => number }> = {
  flowers: { list: [0, 1, 2, 3].map((v) => ({ p: { v }, seed: 1 })), pick: (p) => p.p!.v },
  kerb: { list: [11, 22, 33, 44, 55, 66].map((seed) => ({ p: { len: 2.4 }, seed })), pick: (p) => p.seed % 6 },
  roots: { list: [2.8, 2.8, 3.8, 3.8].map((l, i) => ({ p: { l }, seed: 71 + i })), pick: (p) => (p.p!.l > 3 ? 2 : 0) + (p.seed % 2) },
};
