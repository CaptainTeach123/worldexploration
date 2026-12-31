/**
 * Writes the table of the shops for the game and for the rules: World/shops.json and Rules/Town/ShopRooms.Table.cs.
 *   npx tsx tools/unity/shops/rules.ts
 */
import { toWorld } from '@tln/game/world/types';
import { placementId } from '@tln/game/world/worldMap';
import { json, pos, put, r, UNITY, WORLD, yaw } from '../lib';
import { scene } from '../prototypes';
import { FLAP, headOf, shopBlocks, SHOPS, SILL, windows, type Spot } from './shops';

for (const s of SHOPS) for (const l of s.lights) for (const q of [s.counter, s.buyer, s.latch, ...s.works, ...s.looks, ...(s.seats ?? [])]) {
  const d = Math.hypot(l.x - q.x, l.y - 1.65, l.z - q.z); if (d < 0.75) throw new Error(`${s.key}: a light ${d.toFixed(2)} m from the head of whoever stands at ${q.x}, ${q.z}`);
}
const { map } = scene(), n = (v: number): string => (Object.is(v, -0) ? '0' : String(r(v, 4)));
const rows = SHOPS.map((s) => {
  const h = map.settlements.find((p) => (p.kind === 'house' || p.kind === 'forge') && placementId(p) === s.house)!, at = (x: number, y: number, z: number): [number, number, number] => { const [a, c] = toWorld(h.x, h.z, h.yaw, x, z); return pos(a, h.y + y, c); }, turn = (a: number): number => yaw(h.yaw + a);
  return {
    shop: s.shop, key: s.key, house: s.house, position: pos(h.x, h.y, h.z), yaw: yaw(h.yaw), isOpen: s.open, size: [r(s.w), r(s.d)],
    // Sides on which no neighbour leans, towards -x and +x.
    free: [!!h.p!.right, !!h.p!.left],
    // Of the house in Unity's space, where x runs the other way.
    room: [r(-s.room[1]), r(-s.room[0]), r(s.room[2]), r(s.room[3])], height: s.h, middle: at((s.room[0] + s.room[1]) / 2, 0, (s.room[2] + s.room[3]) / 2),
    door: { left: at(s.door.x - s.door.w / 2, 0, s.d / 2 - 0.17), right: at(s.door.x + s.door.w / 2, 0, s.d / 2 - 0.17), step: at(s.door.x, 0, s.d / 2 + 1), width: s.door.w, x: s.door.x },
    flaps: { low: at(0, SILL + 0.012, s.d / 2 + 0.03), high: at(0, headOf(s), s.d / 2 + 0.03), deep: FLAP, hasWindow: windows(s).length > 0 },
    slots: s.slots.map((q) => ({ n: q.n, position: at(q.x, q.y, q.z), yaw: turn(q.yaw ?? 0), scale: q.s ?? 1, outside: q.out ? true : undefined, hangs: q.hang ? true : undefined })),
    swings: (s.swings ?? []).map((q) => ({ part: q.part, position: at(q.x, q.y, q.z), lean: q.lean })),
    counter: s.open ? undefined : [...at(s.counter.x, 0, s.counter.z), turn(s.counter.yaw)],
    // The last one stands in the doorway and falls out over the mat.
    lights: [...s.lights, ...(s.open ? [] : [{ x: s.door.x, y: 1.75, z: s.d / 2 + 0.25, c: [1, 0.62, 0.32], i: 5, r: 4.5 }])].map((l) => ({ position: at(l.x, l.y, l.z), color: l.c, intensity: l.i, radius: l.r })),
  };
});
put(`${WORLD}shops.json`, `${json({ version: 1, shops: rows }, 3)}\n`);
const spot = (q: Spot & { act?: string; prop?: string }): string => `new Place(${n(q.x)}, ${n(q.z)}, ${n(q.yaw)}${q.act ? `, "${q.act}"` : ''}${q.prop ? `, "${q.prop}"` : ''})`, list = (l: Spot[]): string => `new[] { ${l.map(spot).join(', ')} }`;
put(`${UNITY}Rules/Town/ShopRooms.Table.cs`, `#nullable enable
namespace LongNight.Rules
{
    // Made by tools/unity/shops/rules.ts from tools/unity/shops/shops.ts. Do not edit.
    public sealed partial class ShopRoom
    {
        /// <summary>One row for each shop that can be entered. Metres in the space of its house: x along the front, z towards the street.</summary>
        private static readonly ShopRoom[] s_all =
        {
${SHOPS.map((s) => `            new ShopRoom(ShopId.${s.shop}, "${s.house}", ${s.room.map(n).join(', ')}, ${n(s.d / 2)}, ${n(s.door.x)}, ${n(s.door.w)}, ${s.open ? 'true' : 'false'},
                counter: ${spot(s.counter)}, buyer: ${spot(s.buyer)}, latch: ${spot(s.latch)}, back: ${spot(s.back)},
                works: ${list(s.works)},
                looks: ${list(s.looks)},
                seats: ${s.seats ? list(s.seats) : 'new Place[0]'},
                blocks: new[]
                {
${shopBlocks(s).map((q) => `                    ${q[0] === 'box' ? 'Block.Box' : 'Block.Round'}(${q.slice(1).map((v) => String(v)).join(', ')}),`).join('\n')}
                }),`).join('\n')}
        };
    }
}
`);
console.log(`${SHOPS.length} shops, ${SHOPS.reduce((q, s) => q + s.slots.length, 0)} places for goods, ${SHOPS.reduce((q, s) => q + shopBlocks(s).length, 0)} solids`);
