import type { MeshBuilder } from '@nocturne/engine/renderer/meshBuilder';
import type { Placement } from '@tln/game/world/types';
import { makeRng, range } from '@tln/shared/math';
import { TILES } from '../../../apps/client/src/view/library';
import { buildProp } from '../../../apps/client/src/kit/props';
import { DETAIL } from '../detail/kit';
import { openDoor } from '../detail/open';
import { MOURNING } from './kit/mourning';
import { buildTuft } from './kit/trees';

/** Materials that only the dressing uses, with the metres that one repeat covers. See tools/unity/materials.ts. */
Object.assign(TILES, { marble: 1.7, grille: 1.2, soil: 3.1, film: 1, leaf_bloom: 1, leaf_star: 1, leaf_bramble: 1, leaf_twig: 1, leaf_beard: 1 });
/** Those of the detail pass: cloth that the wind moves, silk, running water, and things that swing from a hinge. */
Object.assign(TILES, { linen: 1, web: 1, stream: 1, glaze: 1, hang_iron: 1.2, hang_board: 1.1, hang_cloth: 1, hang_wax: 1, hang_flame: 1, hang_leaf: 1 });

/** A clump of white flowers with what grows between them. */
function flowers(b: MeshBuilder, p: Placement): void {
  const r = makeRng(900 + (p.p?.v ?? 0) * 13), lod = b.close ? 0 : 1, n = 4;
  for (let i = 0; i < n; i++) { const a = (i / n) * 6.283 + r(), d = i ? range(r, 0.16, 0.42) : 0; b.push().move(Math.sin(a) * d, 0, Math.cos(a) * d).rotY(r() * 6.283).scale(range(r, 0.55, 0.95)); buildTuft(b, i === 3 && r() < 0.5 ? 'ivy' : 'bloom', 1 + ((i + (p.p?.v ?? 0)) % 4), lod); b.pop(); }
}

/** Builds anything that the world of the Unity version can hold: the kit of the browser game, and the dressing. */
export function build(b: MeshBuilder, p: Placement): void {
  if (p.kind === 'flowers') return flowers(b, p);
  const own = MOURNING[p.kind] ?? DETAIL[p.kind];
  if (own) own(b, makeRng(p.seed), p); else buildProp(b, p);
  if (p.kind === 'house') openDoor(b, p);
}
/** Dressing that is drawn as instances together with the undergrowth: each kind with its individuals. */
export const STREWN: Record<string, { list: { p: Record<string, number>; seed: number }[]; pick: (p: Placement) => number }> = {
  flowers: { list: [0, 1, 2, 3].map((v) => ({ p: { v }, seed: 1 })), pick: (p) => p.p!.v },
  kerb: { list: [11, 22, 33, 44, 55, 66].map((seed) => ({ p: { len: 2.4 }, seed })), pick: (p) => p.seed % 6 },
  roots: { list: [2.8, 2.8, 3.8, 3.8].map((l, i) => ({ p: { l }, seed: 71 + i })), pick: (p) => (p.p!.l > 3 ? 2 : 0) + (p.seed % 2) },
};
