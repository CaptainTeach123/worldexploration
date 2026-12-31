import type { V2 } from '@nocturne/engine/renderer/meshBuilder';
import type { Collider, Placement } from '@tln/game/world/types';
import { toWorld } from '@tln/game/world/types';
import { placementId } from '@tln/game/world/worldMap';
import { archPath } from '../../../apps/client/src/kit/gothic';

/*
 * The shops that can be entered: their rooms, doors, solids, places for goods and places for people.
 * One table for the picture and for the rules. ./rules.ts writes it to World/shops.json and Rules/Town/ShopRooms.Table.cs.
 *
 * Everything is in the space of the house: metres, x along its front, z towards the street, and the outer wall at d / 2.
 * A yaw is the way that somebody faces: 0 looks at the street, and PI at the back of the house.
 */

export type Tone3 = [number, number, number];
/** A solid from the floor to `top`. */
export type Block = ['box', x: number, z: number, hx: number, hz: number, top: number] | ['cyl', x: number, z: number, r: number, top: number];
export interface Spot { x: number; z: number; yaw: number }
export interface Work extends Spot { act: string; prop?: string }
/** A place for goods. `n` counts through the goods of the shop: the common ones first, then the rare, and -1 is kept free for what a later version sells. `out` lies on the flap before the window, and only while the shop is open. */
export interface Slot { n: number; x: number; y: number; z: number; yaw?: number; out?: boolean; hang?: boolean; s?: number }
export interface Shop {
  /** Name as in the rules, and the word for files. */
  shop: string; key: string; house: string;
  /** Size of the house, as in its placement. A test compares them. */
  w: number; d: number;
  /** Inner faces of the room and its height. */
  room: [x0: number, x1: number, z0: number, z1: number]; h: number;
  door: { x: number; w: number; h: number };
  /** Height up to which the front is a shop front. Above it the house goes on as it was built. */
  top: number;
  /** Where the arm of the sign hangs along the front, when it would hide the door from the camera beside it. */
  sign?: number;
  /** What stands out behind and beside the house, over the height of a body: the feet of its buttresses. */
  beside?: [x: number, z: number, hx: number, hz: number][];
  /** A side of the door on which the front stays a wall. */
  blind?: 'left' | 'right';
  /** A workshop that was open before there were rooms: nothing of its building is changed, and there is no door to bar. */
  open?: boolean;
  cloth: Tone3; stripe?: Tone3; paint: Tone3;
  /** Which way along x the camera of the game stands, and which way along z. Tall things belong on the other two walls. */
  camera: [number, number];
  /** Where the trader comes from in the morning: the middle of a doorway in a wall, and the way into the room. */
  back: Spot;
  blocks: Block[];
  slots: Slot[];
  /** Behind the counter, facing whoever buys. */
  counter: Spot;
  /** Before the counter, facing the trader. */
  buyer: Spot;
  /** From the inside of the front door, facing the street, where the trader bars it. */
  latch: Spot;
  works: Work[];
  /** Where customers stand and look, by the shelves. */
  looks: Spot[];
  /** Where people sit who stay for the evening. */
  seats?: Work[];
  /** What hangs from the ceiling and is never quite still: a part from ./front.ts, its hinge, and by how many degrees it leans. */
  swings?: { part: string; x: number; y: number; z: number; lean: number }[];
  /** Middle of a light, its colour, strength and reach. */
  lights: { x: number; y: number; z: number; c: Tone3; i: number; r: number }[];
}

const HP = Math.PI / 2, PI = Math.PI;

export const SHOPS: Shop[] = [
  {
    shop: 'Baker', key: 'baker', house: 'house@10.7,-38.9', w: 7.7864, d: 10.5277, room: [-3.4, 3.5, -1.55, 4.84], h: 3.0, door: { x: 1.519, w: 1.7, h: 2.6 }, top: 3.6,
    cloth: [0.62, 0.37, 0.1], paint: [1.25, 0.72, 0.24], camera: [-1, 1], back: { x: 2.2, z: -1.55, yaw: 0 },
    blocks: [
      ['box', -1.4, 1.775, 2.0, 0.325, 0.95], ['box', -1.7, -1.05, 1.15, 0.5, 3], ['box', -3.08, 0.35, 0.3, 0.62, 0.72], ['box', 0.45, -1.2, 0.85, 0.33, 0.85],
      ['box', 3.28, 0.95, 0.24, 2.0, 2.2], ['cyl', 3.02, 4.2, 0.34, 0.75], ['cyl', 3.12, 3.45, 0.3, 0.6], ['box', -2.35, 4.45, 0.95, 0.34, 0.5],
    ],
    slots: [
      { n: 0, x: -3.0, y: 0.955, z: 1.78 }, { n: 1, x: -2.25, y: 0.955, z: 1.78 }, { n: 2, x: -1.55, y: 0.955, z: 1.8 }, { n: 3, x: -0.9, y: 0.955, z: 1.8 }, { n: 0, x: -0.22, y: 0.955, z: 1.78 },
      ...[0.42, 0.86, 1.3, 1.74].flatMap((y, j) => [-0.6, 0.3, 1.2, 2.1].map((z, i): Slot => ({ n: j === 0 ? [1, 3, 1, 2][i] : j === 3 && i === 1 ? 2 : 0, x: 3.26, y, z: z + 0.2, yaw: -HP }))),
      { n: 1, x: -2.85, y: 0.5, z: 4.42 }, { n: 3, x: -1.9, y: 0.5, z: 4.42 },
      { n: 4, x: -2.6, y: 0.3, z: 1.75, s: 0.7 }, { n: 5, x: -1.0, y: 0.3, z: 1.75, s: 0.7 },
      { n: 0, x: -2.7, y: 0.87, z: 5.66, out: true }, { n: 1, x: -1.9, y: 0.87, z: 5.66, out: true }, { n: 0, x: -1.1, y: 0.87, z: 5.66, out: true }, { n: 2, x: -0.3, y: 0.87, z: 5.68, out: true },
    ],
    counter: { x: -0.9, z: 1.05, yaw: 0 }, buyer: { x: -0.7, z: 2.55, yaw: PI }, latch: { x: 1.5, z: 4.2, yaw: 0 },
    works: [
      { x: -1.7, z: 0.0, yaw: PI, act: 'oven' }, { x: 0.45, z: -0.42, yaw: PI, act: 'knead' }, { x: 2.55, z: 1.0, yaw: HP, act: 'stack' }, { x: -2.4, z: 0.42, yaw: -HP, act: 'knead' },
    ],
    looks: [{ x: 2.5, z: 2.3, yaw: HP }, { x: -2.2, z: 3.6, yaw: 0 }],
    swings: [{ part: 'shoplamp', x: 0.6, y: 2.97, z: 2.7, lean: 1.2 }],
    lights: [{ x: -1.25, y: 2.3, z: 0.45, c: [1, 0.5, 0.2], i: 18, r: 7.4 }, { x: 1.2, y: 2.4, z: 2.9, c: [1, 0.7, 0.4], i: 10, r: 7 }, { x: 1.9, y: 2.3, z: 0.6, c: [1, 0.66, 0.36], i: 9, r: 5.5 }],
  },
  {
    shop: 'Apothecary', key: 'apothecary', house: 'house@-32.5,11.0', w: 14, d: 11, room: [-3.6, 4.4, -1.15, 5.08], h: 3.5, door: { x: 2.137, w: 1.7, h: 2.6 }, top: 3.6, blind: 'left',
    cloth: [0.13, 0.3, 0.17], paint: [0.42, 0.85, 0.5], camera: [1, -1], back: { x: -3.6, z: -0.45, yaw: HP },
    blocks: [
      ['box', -1.325, 1.3, 0.325, 1.8, 0.98], ['box', -3.4, 2.7, 0.2, 2.35, 3], ['box', -1.9, 4.88, 1.3, 0.2, 2.7], ['box', 0.15, 4.72, 0.6, 0.36, 1.9],
      ['box', 3.5, 1.0, 0.36, 0.42, 1.05], ['box', 1.9, -0.9, 1.2, 0.22, 0.46], ['cyl', 4.0, -0.7, 0.3, 0.7],
    ],
    slots: [
      ...[-0.22, 0.42, 1.06, 1.7, 2.34].map((z, n): Slot => ({ n, x: -1.33, y: 0.985, z, yaw: HP })),
      ...[0.98, 1.42, 1.86, 2.3].flatMap((y, j) => [0.95, 1.75, 2.55, 3.35, 4.1].map((z, i): Slot => ({ n: (i * 2 + j) % 5, x: -3.39, y, z, yaw: HP, s: 0.85 }))),
      { n: 5, x: -1.4, y: 0.32, z: 0.4, yaw: HP, s: 0.7 }, { n: 6, x: -1.4, y: 0.32, z: 1.9, yaw: HP, s: 0.7 },
    ],
    counter: { x: -2.25, z: 1.3, yaw: HP }, buyer: { x: -0.35, z: 1.3, yaw: -HP }, latch: { x: 2.1, z: 4.3, yaw: 0 },
    works: [{ x: -2.25, z: 0.3, yaw: HP, act: 'grind' }, { x: -2.6, z: 2.6, yaw: -HP, act: 'stack' }, { x: 0.15, z: 3.9, yaw: 0, act: 'drip' }, { x: -2.25, z: 2.2, yaw: HP, act: 'write' }],
    looks: [{ x: 1.0, z: 2.6, yaw: -HP }, { x: 2.5, z: 0.6, yaw: HP }],
    swings: [{ part: 'shoplamp', x: -1.3, y: 3.35, z: 2.9, lean: 1.4 }],
    lights: [{ x: -1.3, y: 2.4, z: 2, c: [1, 0.7, 0.36], i: 17, r: 7.6 }, { x: 2.3, y: 2.5, z: 1.8, c: [0.55, 0.85, 0.6], i: 8, r: 7 }],
  },
  {
    shop: 'Innkeep', key: 'tavern', house: 'house@-33.0,-17.0', w: 15, d: 12, room: [-5, 6.6, -2.45, 5.58], h: 3.5, door: { x: 2.02, w: 1.7, h: 2.6 }, top: 3.6, blind: 'left',
    cloth: [0.36, 0.06, 0.05], paint: [0.95, 0.22, 0.16], camera: [1, -1], back: { x: -5, z: -1.35, yaw: HP },
    blocks: [
      ['box', -2.275, 0.9, 0.325, 2.4, 1.08], ['box', -4.62, 2.2, 0.38, 2.35, 2.9], ['cyl', 3.3, 1.3, 0.82, 0.5], ['box', 5.75, 4.15, 0.8, 0.78, 0.8], ['box', 5.75, -1.5, 0.8, 0.78, 0.8], ['box', 2.9, -1.6, 0.8, 0.78, 0.8], ['box', 0.2, -1.6, 0.8, 0.78, 0.8],
      ['box', -0.9, 5.36, 1.6, 0.2, 0.55],
    ],
    slots: [
      ...[-1.1, -0.35, 0.4, 1.15, 1.9, 2.65].map((z, n): Slot => ({ n, x: -2.28, y: 1.085, z, yaw: HP })),
      ...[2.02, 2.46].flatMap((y, j) => [0.3, 1.05, 1.8, 2.55, 3.3, 4.05].map((z, i): Slot => ({ n: [0, 4, 1, 5, 2, 4, 1, 5, 0, 4, 2, 5][i + j * 6], x: -4.7, y, z, yaw: HP, s: 0.85 }))),
      { n: 3, x: -4.4, y: 0.03, z: 4.9, yaw: HP }, { n: 3, x: 4.45, y: 0.03, z: 1.0, yaw: 0 }, { n: 6, x: -2.35, y: 0.3, z: 0.2, yaw: HP, s: 0.8 }, { n: 7, x: -2.35, y: 0.3, z: 1.2, yaw: HP, s: 0.7 }, { n: 8, x: -2.35, y: 0.3, z: 2.2, yaw: HP, s: 0.7 },
    ],
    counter: { x: -3.3, z: 0.9, yaw: HP }, buyer: { x: -1.25, z: 0.9, yaw: -HP }, latch: { x: 2.0, z: 4.7, yaw: 0 },
    works: [{ x: -3.35, z: 2.2, yaw: -HP, act: 'tap' }, { x: -3.3, z: -0.3, yaw: HP, act: 'wipe' }, { x: 3.3, z: 2.75, yaw: PI, act: 'stoke' }, { x: 4.3, z: 3.5, yaw: HP, act: 'wipe', prop: 'mug' }],
    looks: [{ x: -1.2, z: 2.2, yaw: -HP }, { x: 4.55, z: 0.3, yaw: -1.0 }],
    seats: [{ x: 2.3, z: 2.55, yaw: 2.4, act: 'seated', prop: 'mug' }, { x: 4.52, z: 2.55, yaw: -2.35, act: 'seated', prop: 'mug' }, { x: 1.95, z: 0.3, yaw: 1.0, act: 'seated', prop: 'mug' }],
    swings: [{ part: 'shoplamp', x: -2.2, y: 3.35, z: 2.7, lean: 1.6 }, { part: 'shoplamp', x: 5.4, y: 3.35, z: 0.8, lean: 1.6 }],
    lights: [{ x: 3.3, y: 1.9, z: 1.3, c: [1, 0.5, 0.2], i: 34, r: 9.5 }, { x: -2.2, y: 2.5, z: 1.5, c: [1, 0.68, 0.38], i: 22, r: 7.5 }, { x: -3.9, y: 2.35, z: 3.4, c: [1, 0.68, 0.38], i: 8, r: 5.5 }],
  },
  {
    shop: 'Smith', key: 'smith', house: 'forge@32.5,-17.0', w: 13, d: 11, room: [-6, 6, -5, 5.5], h: 2.8, door: { x: 0, w: 5, h: 4 }, top: 0, open: true,
    cloth: [0.16, 0.16, 0.17], paint: [0.5, 0.5, 0.55], camera: [-1, 1], back: { x: 0, z: 5.5, yaw: 0 },
    blocks: [['box', 5.72, 0.1, 0.28, 2.2, 2.1], ['box', 4.0, 3.9, 1.2, 0.36, 0.92]],
    slots: [
      { n: 0, x: 5.62, y: 0.12, z: -1.7, yaw: -HP, hang: true }, { n: 0, x: 5.62, y: 0.12, z: -1.35, yaw: -HP, hang: true }, { n: 0, x: 5.62, y: 0.12, z: -1.0, yaw: -HP, hang: true }, { n: 1, x: 5.62, y: 0.95, z: -0.5, yaw: -HP, hang: true }, { n: 1, x: 5.62, y: 0.95, z: -0.05, yaw: -HP, hang: true }, { n: 2, x: 5.6, y: 1.2, z: 0.6, yaw: -HP, hang: true }, { n: 2, x: 5.6, y: 1.2, z: 1.3, yaw: -HP, hang: true },
      { n: 3, x: 5.62, y: 0.42, z: 0.6, yaw: -HP }, { n: 4, x: 5.62, y: 0.42, z: 1.4, yaw: -HP }, { n: 3, x: 3.2, y: 0.925, z: 3.9 }, { n: 4, x: 3.95, y: 0.925, z: 3.9 }, { n: 5, x: 4.55, y: 0.3, z: 3.85, s: 0.7 }, { n: 6, x: 3.6, y: 0.3, z: 3.85, s: 0.7 },
    ],
    counter: { x: 4.0, z: 3.0, yaw: 0 }, buyer: { x: 3.9, z: 4.85, yaw: PI }, latch: { x: 0, z: 4.5, yaw: 0 }, works: [{ x: 1.4, z: -0.3, yaw: 0, act: 'hammer' }], looks: [{ x: 4.7, z: 0.4, yaw: HP }],
    lights: [{ x: 3.6, y: 2.4, z: 0.6, c: [1, 0.66, 0.34], i: 18, r: 8 }, { x: 4.5, y: 2, z: -1, c: [1, 0.62, 0.3], i: 10, r: 5 }],
  },
  {
    shop: 'Pawnbroker', key: 'pawnbroker', house: 'house@-53.0,6.5', beside: [[-2.72, -5.74, 0.17, 0.09]], w: 7.4597, d: 10.9342, room: [-3.3, 3.2, -1.55, 5.05], h: 3.0, door: { x: -1.311, w: 1.6, h: 2.2 }, top: 3.2,
    cloth: [0.035, 0.035, 0.04], stripe: [0.62, 0.59, 0.52], paint: [0.24, 0.24, 0.27], camera: [1, 1], back: { x: -1.75, z: -1.55, yaw: 0 },
    blocks: [['box', 0.8, 1.275, 2.4, 0.325, 1.9], ['box', 1.2, -1.36, 1.9, 0.19, 2.2], ['box', -3.08, 2.3, 0.22, 1.25, 2.1], ['cyl', 2.75, 4.5, 0.3, 0.9], ['box', 2.88, 3.2, 0.32, 0.6, 0.62]],
    slots: [
      { n: 0, x: -0.9, y: 1.005, z: 1.12 }, { n: 1, x: 0.2, y: 1.005, z: 1.12 }, { n: 2, x: 1.2, y: 1.005, z: 1.12 }, { n: 0, x: 2.2, y: 1.005, z: 1.12 },
      { n: 1, x: 0.0, y: 0.52, z: -1.34 }, { n: 2, x: 1.2, y: 0.52, z: -1.34 }, { n: 0, x: 0.0, y: 0.98, z: -1.34 }, { n: 1, x: 2.4, y: 0.98, z: -1.34 }, { n: 2, x: 0.0, y: 1.44, z: -1.34 },
      { n: -1, x: 1.2, y: 0.98, z: -1.34 }, { n: -1, x: 1.2, y: 1.44, z: -1.34 }, { n: -1, x: 2.4, y: 1.44, z: -1.34 },
      { n: 3, x: 0.4, y: 0.3, z: 0.95, s: 0.7 }, { n: 4, x: 1.6, y: 0.3, z: 0.95, s: 0.7 },
      { n: 2, x: 0.4, y: 0.87, z: 5.86, out: true }, { n: 0, x: 1.3, y: 0.87, z: 5.86, out: true }, { n: 2, x: 2.3, y: 0.87, z: 5.86, out: true },
    ],
    counter: { x: 0.6, z: 0.4, yaw: 0 }, buyer: { x: 0.6, z: 2.25, yaw: PI }, latch: { x: -1.35, z: 4.3, yaw: 0 },
    works: [{ x: 1.2, z: -0.6, yaw: PI, act: 'stack' }, { x: 1.9, z: 0.4, yaw: 0, act: 'weigh' }, { x: -0.4, z: 0.4, yaw: 0, act: 'write' }, { x: 0.2, z: -0.6, yaw: PI, act: 'wipe' }],
    looks: [{ x: -2.2, z: 2.6, yaw: -HP }, { x: 1.7, z: 3.4, yaw: HP }],
    swings: [{ part: 'shopscales', x: -0.35, y: 2.75, z: 1.05, lean: 1.1 }, { part: 'shoplamp', x: -1.15, y: 2.97, z: 1.3, lean: 0.9 }],
    lights: [{ x: 1.3, y: 2.45, z: 1.2, c: [1, 0.68, 0.38], i: 20, r: 7.4 }, { x: -1.2, y: 2.4, z: 2.9, c: [0.64, 0.74, 0.92], i: 20, r: 7.4 }, { x: -1.8, y: 2.4, z: 1.4, c: [1, 0.72, 0.44], i: 9, r: 5 }],
  },
  {
    shop: 'Merchant', key: 'merchant', house: 'house@10.3,-69.6', beside: [[2.74, -5.06, 0.13, 0.05], [0.86, -5.08, 0.17, 0.05], [3.74, -4.18, 0.17, 0.07], [3.68, -3.14, 0.13, 1.0], [3.64, 0.92, 0.07, 3.05]], sign: -3.2, w: 7.1203, d: 9.7145, room: [-3.1, 3.1, -1.7, 4.437], h: 3.0, door: { x: -1.183, w: 1.6, h: 2.2 }, top: 3.2,
    cloth: [0.1, 0.17, 0.33], paint: [0.42, 0.62, 1.05], camera: [-1, 1], back: { x: -0.85, z: -1.7, yaw: 0 },
    blocks: [['box', 1.4, 1.2, 1.7, 0.31, 0.95], ['box', 1.6, -1.47, 1.45, 0.23, 2.2], ['box', -2.76, -0.55, 0.32, 0.85, 0.95], ['cyl', -2.75, 1.55, 0.3, 1.0], ['box', 2.78, 3.1, 0.3, 1.0, 0.95]],
    slots: [
      ...[0, 0.58, 1.16, 1.74, 2.32, 2.84].map((x, n): Slot => ({ n, x: x + 0.0, y: 0.955, z: 1.2, s: n === 5 ? 0.9 : 1 })),
      ...[0.42, 0.86, 1.3, 1.74].flatMap((y, j) => [0.55, 1.25, 1.95, 2.65].map((x, i): Slot => ({ n: [0, 2, 0, 4, 1, 3, 5, 1, 4, 2, 1, 3, 5, 1, 4, 5][j * 4 + i], x, y, z: -1.45 }))),
      { n: 6, x: 0.6, y: 0.3, z: 0.95, s: 0.7 }, { n: 7, x: 1.8, y: 0.3, z: 0.95, s: 0.7 }, { n: 0, x: 0.4, y: 0.87, z: 5.24, out: true }, { n: 2, x: 1.3, y: 0.87, z: 5.24, out: true }, { n: 4, x: 2.2, y: 0.87, z: 5.24, out: true },
    ],
    counter: { x: 1.2, z: 0.4, yaw: 0 }, buyer: { x: 1.0, z: 2.15, yaw: PI }, latch: { x: -1.2, z: 3.75, yaw: 0 },
    works: [{ x: 1.6, z: -0.7, yaw: PI, act: 'stack' }, { x: 2.4, z: 0.4, yaw: 0, act: 'write' }, { x: -1.9, z: -0.5, yaw: -HP, act: 'bundle' }, { x: 0.3, z: 0.4, yaw: 0, act: 'weigh' }],
    looks: [{ x: 1.9, z: 3.1, yaw: HP }, { x: -1.9, z: 1.9, yaw: -HP }],
    swings: [{ part: 'shoplamp', x: 2.3, y: 2.97, z: 1.2, lean: 1.8 }],
    lights: [{ x: 1.8, y: 2.45, z: 1.25, c: [1, 0.68, 0.38], i: 18, r: 7.2 }, { x: -0.9, y: 2.4, z: 2.8, c: [0.64, 0.74, 0.92], i: 11, r: 7 }, { x: 1.7, y: 2.4, z: 2.5, c: [1, 0.72, 0.42], i: 8, r: 5 }],
  },
  {
    shop: 'Chandler', key: 'chandler', house: 'house@68.7,6.5', beside: [[1, -5.64, 0.11, 0.07], [-0.8, -5.72, 0.19, 0.11]], w: 9.4275, d: 10.9029, room: [-4.2, 2.3, -1.15, 5.03], h: 3.0, door: { x: -1.279, w: 1.6, h: 2.2 }, top: 3.2,
    cloth: [0.62, 0.55, 0.4], paint: [1.5, 1.3, 0.9], camera: [1, 1], back: { x: 1.65, z: -1.15, yaw: 0 },
    blocks: [['box', -1.7, 1.475, 2.5, 0.325, 0.95], ['cyl', -3.55, -0.5, 0.48, 0.85], ['cyl', -1.9, -0.55, 0.5, 2.1], ['box', -3.98, 3.3, 0.22, 1.3, 1.15], ['box', 1.9, 3.6, 0.36, 0.7, 0.7]],
    slots: [
      { n: 0, x: -3.7, y: 0.955, z: 1.48 }, { n: 1, x: -2.9, y: 0.955, z: 1.48 }, { n: 2, x: -2.1, y: 0.955, z: 1.48 }, { n: 3, x: -1.3, y: 0.955, z: 1.48 }, { n: 0, x: -0.5, y: 0.955, z: 1.48 }, { n: 2, x: 0.3, y: 0.955, z: 1.48 },
      { n: 1, x: 1.9, y: 0.72, z: 3.2 }, { n: 2, x: 1.9, y: 0.72, z: 3.95 }, { n: 4, x: -2.4, y: 0.3, z: 1.35, s: 0.7 },
      { n: 0, x: 0.3, y: 0.87, z: 5.84, out: true }, { n: 3, x: 1.1, y: 0.87, z: 5.84, out: true }, { n: 1, x: 1.8, y: 0.87, z: 5.84, out: true }, { n: 2, x: -3.6, y: 0.87, z: 5.84, out: true }, { n: 0, x: -2.8, y: 0.87, z: 5.84, out: true },
    ],
    counter: { x: -1.5, z: 0.65, yaw: 0 }, buyer: { x: -1.3, z: 2.45, yaw: PI }, latch: { x: -1.3, z: 4.3, yaw: 0 },
    works: [{ x: -1.9, z: 0.35, yaw: PI, act: 'dip' }, { x: -3.4, z: 0.45, yaw: PI, act: 'stir' }, { x: -0.4, z: -0.3, yaw: PI, act: 'stack' }, { x: -0.3, z: 0.65, yaw: 0, act: 'write' }],
    looks: [{ x: -3.05, z: 3.2, yaw: -HP }, { x: 0.8, z: 3.1, yaw: HP }],
    lights: [{ x: -1.2, y: 2.4, z: 1.3, c: [1, 0.72, 0.38], i: 18, r: 7.4 }, { x: -3, y: 2.45, z: 3.1, c: [1, 0.74, 0.42], i: 8, r: 6.6 }],
  },
];

/** Outline of the front door. A low one keeps its full width up to the shoulders. */
export const doorArch = (s: Shop, n = 7): V2[] => archPath(s.door.w, s.door.h, s.door.h < 2.4 ? 0.68 : 1, n);

const byHouse = new Map(SHOPS.map((s, i) => [s.house, { s, i }]));
export const shopOf = (p: Placement): Shop | undefined => (p.kind === 'house' || p.kind === 'forge' ? byHouse.get(placementId(p))?.s : p.kind === 'shoproom' ? SHOPS[p.p!.v] : undefined);

/** What stands in the way in and round a shop: the house without its room, and the furniture. The way through the front door stays open. */
export function shopBlocks(s: Shop): Block[] {
  if (s.open) return s.blocks;
  const W = s.w / 2, D = s.d / 2, [x0, x1, z0, z1] = s.room, T = 10, box = (a: number, b: number, c: number, e: number, top: number): Block => ['box', (a + b) / 2, (c + e) / 2, (b - a) / 2, (e - c) / 2, top];
  const a = s.door.x - s.door.w / 2, b = s.door.x + s.door.w / 2;
  return [box(-W, a, z1, D, T), box(b, W, z1, D, T), box(-W, x0, z0, z1, T), box(x1, W, z0, z1, T), box(-W, W, -D, z0, T), ...windows(s).map(([p, q]) => box(p + 0.05, q - 0.05, D, D + FLAP, 0.87)), ...(s.beside ?? []).map(([x, z, hx, hz]): Block => ['box', x, z, hx, hz, 5]), ...s.blocks];
}
/** How far the lowered flap of the window reaches over the pavement, and the height of its hinge. */
export const FLAP = 0.72, SILL = 0.86;
/** The stretches of the front, left and right of the door, that are open windows. */
export function windows(s: Shop): [number, number][] {
  if (s.open) return [];
  const lo = Math.max(-s.w / 2 + 0.55, s.room[0] + 0.1), hi = Math.min(s.w / 2 - 0.55, s.room[1] - 0.1), a = s.door.x - s.door.w / 2 - 0.22, b = s.door.x + s.door.w / 2 + 0.22, out: [number, number][] = [];
  if (a - lo > 1 && s.blind !== 'left') out.push([lo, a]); if (hi - b > 1 && s.blind !== 'right') out.push([b, hi]); return out;
}
export const headOf = (s: Shop): number => s.top - 0.95;
export function shopSolids(s: Shop, p: Placement): Collider[] {
  return shopBlocks(s).map((q): Collider => { const [x, z] = toWorld(p.x, p.z, p.yaw, q[1], q[2]); return q[0] === 'box' ? { t: 'box', x, y: p.y + q[5] / 2, z, hx: q[3], hy: q[5] / 2, hz: q[4], yaw: p.yaw } : { t: 'cyl', x, y: p.y + q[4] / 2, z, r: q[3], hh: q[4] / 2 }; });
}
