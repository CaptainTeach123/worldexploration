import type { MeshBuilder } from '@nocturne/engine/renderer/meshBuilder';
import type { Build } from './base';
import { LEFT } from './left';
import { STREET } from './street';

/**
 * Tubes of this kit that lie down: `flat` below 1 makes them lower and not narrower, and `cap` closes both ends. The kit of the
 * browser game keeps its own habits, so the builder is only lent these for the time of one thing.
 */
export function lyingDown(b: MeshBuilder, f: () => void): void {
  const tube = b.tube.bind(b);
  b.tube = (path, radii, sides, o = {}) => {
    const k = o.flat ?? 1, low = k < 1 && Math.abs(path[path.length - 1][1] - path[0][1]) < 0.7 * Math.hypot(path[path.length - 1][0] - path[0][0], path[path.length - 1][2] - path[0][2]); let p = path, q = low ? radii.map((v) => v * k) : radii;
    if (o.cap) { const d = [0, 1, 2].map((i) => path[1][i] - path[0][i]), l = Math.hypot(d[0], d[1], d[2]) || 1; p = [[path[0][0] - (d[0] / l) * 0.002, path[0][1] - (d[1] / l) * 0.002, path[0][2] - (d[2] / l) * 0.002], ...path]; q = [q[0] * 0.02, ...q]; }
    return tube(p, q, sides, low ? { ...o, flat: 1 / k } : o);
  };
  f(); b.tube = tube;
}
/** Everything that the detail pass can build, by kind. */
export const DETAIL: Record<string, Build> = Object.fromEntries(Object.entries({ ...STREET, ...LEFT }).map(([k, build]): [string, Build] => [k, (b, r, p) => lyingDown(b, () => build(b, r, p))]));
