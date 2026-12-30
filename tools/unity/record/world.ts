import { makeRng, range } from '@tln/shared/math';
import { Obstacles } from '@tln/game/sim/obstacles';
import { buildForage, openGround } from '@tln/game/world/forage';
import type { Collider, LightSpot, Placement } from '@tln/game/world/types';
import { placementId, type WorldMap } from '@tln/game/world/worldMap';
import { Hash, write } from './write';

const hashPlacement = (h: Hash, p: Placement): Hash => {
  h.text(p.kind).exact(p.x, p.y, p.z, p.yaw, p.scale).whole(p.seed).text(p.tag ?? '');
  for (const k of Object.keys(p.p ?? {}).sort()) h.text(k).exact(p.p![k]);
  return h;
};
const row = (c: Collider): (string | number)[] => (c.t === 'box' ? ['box', c.x, c.y, c.z, c.hx, c.hy, c.hz, c.yaw] : ['cyl', c.x, c.y, c.z, c.r, c.hh]);
const hashColliders = (cs: readonly Collider[]): number => { const h = new Hash(); for (const c of cs) for (const v of row(c)) if (typeof v === 'string') h.text(v); else h.exact(v); return h.value; };
const hashLight = (h: Hash, l: LightSpot): Hash => h.exact(l.x, l.y, l.z, l.r, l.g, l.b, l.intensity, l.radius).text(l.kind);

export function recordWorld(map: WorldMap): void {
  const t = map.terrain, r = makeRng(77), o = new Obstacles(map);
  /** Half of the places are anywhere and half are close to the road, where the ground is most worked. */
  const place = (i: number): [number, number] => { if (i % 2) return [range(r, -1300, 1300), range(r, -5200, 300)]; const p = t.road.beside(range(r, 0, t.road.length), range(r, -80, 80)); return [p.x, p.z]; };
  const chunks: [number, number][] = []; for (let cx = -7; cx <= 7; cx++) for (let cz = -77; cz <= 2; cz += 3) chunks.push([cx, cz]);
  const lights = new Hash(); for (const l of map.lights) hashLight(lights, l);
  write('world', {
    road: { length: t.road.length, abbey: [t.abbey.x, t.abbey.z], bridge: [t.bridge.s, t.bridge.x, t.bridge.y, t.bridge.z, t.bridge.yaw], river: t.riverY },
    /** [distance along, offset, x, z, yaw, height of the road] */
    waysides: Array.from({ length: 60 }, (_, i) => { const s = (i / 59) * t.road.length, off = i % 2 ? 7.5 : -31, b = t.road.beside(s, off); return [s, off, b.x, b.z, b.yaw, t.roadY(s)]; }),
    /** [x, z, height, slope, distance from river, forest, region, distance to road or -1, distance along] */
    ground: Array.from({ length: 700 }, (_, i) => { const [x, z] = place(i), h = t.road.nearest(x, z); return [x, z, map.height(x, z), t.slope(x, z), t.riverDist(x, z), map.forest(x, z), map.region(x, z), h?.d ?? -1, h?.s ?? -1]; }),
    /** [x, z, radius, blocked] */
    blocked: Array.from({ length: 1500 }, (_, i) => { const [x, z] = i % 3 ? place(0) : [range(r, -115, 115), range(r, -115, 115)], q = [0, 0.35, 0.55, 1.3][i % 4]; return [x, z, q, o.blocked(x, z, q) ? 1 : 0]; }),
    settlements: { count: map.settlements.length, hash: map.settlements.reduce(hashPlacement, new Hash()).value },
    placements: map.settlements.map((p) => [placementId(p), hashPlacement(new Hash(), p).value]),
    lights: { count: map.lights.length, hash: lights.value },
    /** [chunk x, chunk z, trees and rocks, their hash, solids, their hash] */
    chunks: chunks.map(([cx, cz]) => { const s = map.scatter(cx, cz), c = map.colliders(cx, cz); return [cx, cz, s.length, s.reduce(hashPlacement, new Hash()).value, c.length, hashColliders(c)]; }),
    /** Some chunks in full, to show what differs when a hash does. */
    solids: [[0, 0], [0, -2], [-5, -10], [2, -34], [3, -58], [0, -75]].map(([cx, cz]) => ({ chunk: [cx, cz], solids: map.colliders(cx, cz).map(row) })),
    landmarks: map.pois, territories: map.territories, clues: map.clues, gather: map.gather,
    forage: buildForage(map).map((g) => { const q = openGround(o, g.x, g.z); return { ...g, openX: q.x, openZ: q.z }; }),
  });
}
