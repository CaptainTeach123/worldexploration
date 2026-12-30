import { z } from 'zod';

/**
 * Wire protocol. Client messages are untrusted and are always parsed with zod on the server.
 * Bump PROTOCOL_VERSION on any incompatible change.
 */
export const PROTOCOL_VERSION = 2;

/** Input button bits. */
export const BTN = { sprint: 1, crouch: 2, jump: 4, dodge: 8, light: 16, heavy: 32, block: 64, walk: 128 } as const;

const finite = z.number().refine(Number.isFinite);
export const InputCmd = z.object({
  /** Monotonic sequence number, used for reconciliation. */
  seq: z.number().int().nonnegative(),
  /** World-space move intent. Clamped to unit length by the simulation. */
  mx: finite.min(-1).max(1),
  mz: finite.min(-1).max(1),
  /** Aim yaw. */
  yaw: finite,
  btn: z.number().int().min(0).max(255),
});
export type InputCmd = z.infer<typeof InputCmd>;

export const ITEM_IDS = ['wood', 'rowan', 'salt', 'oil', 'bandage', 'bread', 'silver', 'tripwire', 'coin', 'bolt', 'bell',
  'yarrow', 'mushroom', 'berries', 'turnip', 'pork', 'pottage', 'stew', 'broth', 'spice', 'wine', 'relic'] as const;
export type ItemId = (typeof ITEM_IDS)[number];
export const WEAPON_IDS = ['sword', 'spear', 'axe', 'crossbow', 'knife'] as const;
export type WeaponId = (typeof WEAPON_IDS)[number];
export const CLASS_IDS = ['soldier', 'merchant', 'farmer', 'cook'] as const;
export type ClassId = (typeof CLASS_IDS)[number];
export const RECIPE_IDS = ['pottage', 'broth', 'stew'] as const;
export type RecipeId = (typeof RECIPE_IDS)[number];

const id = z.number().int().nonnegative();
export const ClientMsg = z.discriminatedUnion('t', [
  z.object({ t: z.literal('join'), v: z.number().int(), name: z.string().min(1).max(20), token: z.string().max(64).optional(), /** Only read when the character is new. */ cls: z.enum(CLASS_IDS).optional() }),
  z.object({ t: z.literal('input'), cmds: z.array(InputCmd).min(1).max(12) }),
  z.object({ t: z.literal('interact'), id }),
  z.object({ t: z.literal('use'), item: z.enum(ITEM_IDS) }),
  z.object({ t: z.literal('buy'), npc: id, item: z.union([z.enum(ITEM_IDS), z.enum(WEAPON_IDS)]) }),
  z.object({ t: z.literal('sell'), npc: id, item: z.enum(ITEM_IDS) }),
  z.object({ t: z.literal('haggle'), npc: id }),
  z.object({ t: z.literal('cook'), recipe: z.enum(RECIPE_IDS) }),
  z.object({ t: z.literal('give'), to: id, item: z.enum(ITEM_IDS) }),
  z.object({ t: z.literal('equip'), weapon: z.enum(WEAPON_IDS) }),
  z.object({ t: z.literal('lantern') }),
  z.object({ t: z.literal('camp') }),
  z.object({ t: z.literal('ping'), c: finite }),
  z.object({ t: z.literal('dev'), cmd: z.string().max(40), a: finite.optional(), b: finite.optional() }),
]);
export type ClientMsg = z.infer<typeof ClientMsg>;

export type EntityKind = 'player' | 'npc' | 'hound' | 'warden' | 'voice' | 'fire' | 'ward' | 'tripwire' | 'gather' | 'clue' | 'bolt';

/** Replicated entity state. Undefined fields are omitted from the wire. */
export interface EntityState {
  id: number;
  k: EntityKind;
  x: number; y: number; z: number;
  yaw: number;
  /** Animation or behaviour state. */
  a: string;
  /** Seconds since that state began, so that remote animation stays in phase. */
  at: number;
  /** Horizontal speed. */
  s?: number;
  hp?: number;
  /** Lantern lit, fire fuel fraction, or other kind-specific scalar. */
  l?: number;
  /** Subtype: display name, item id or clue id. */
  n?: string;
  w?: WeaponId;
  /** Appearance seed. */
  v?: number;
  /** Calling, for players. */
  c?: ClassId;
}

export interface SelfState {
  id: number;
  /** Last input sequence processed by the server. */
  ack: number;
  x: number; y: number; z: number;
  vx: number; vy: number; vz: number;
  hp: number; st: number;
  stDelay: number;
  act: string; actT: number;
  dirX: number; dirZ: number;
  /** Aim direction held by the simulation. */
  yaw: number;
  grounded: boolean;
  /** Buttons held on the last processed command, needed for edge detection when replaying. */
  prevBtn: number;
  oil: number; lantern: boolean;
  cls: ClassId;
  /** Belly, 0..100, and seconds for which a good meal still holds hunger off. */
  food: number; sated: number; hungry: boolean;
  /** Progress of a pot on the fire, 0..1. */
  cooking?: number;
  weapon: WeaponId; weapons: WeaponId[];
  inv: Partial<Record<ItemId, number>>;
}

export interface QuestState {
  stage: number;
  title: string;
  text: string;
  /** Optional map hint. */
  tx?: number; tz?: number;
}

export type Weather = 'clear' | 'overcast' | 'mist' | 'rain' | 'storm';

export interface WorldState {
  /** Position in the day cycle, 0..1. */
  t: number;
  day: number;
  weather: Weather;
  wet: number;
  gate: boolean;
}

export type GameEvent =
  | { e: 'hit'; id: number; by: number; dmg: number; x: number; y: number; z: number; r: 'hit' | 'block' | 'parry' | 'immune' }
  | { e: 'sound'; s: string; x: number; y: number; z: number; v: number }
  | { e: 'say'; id: number; name: string; text: string }
  | { e: 'toast'; text: string; to?: number }
  | { e: 'lore'; entry: string; line: number; to: number }
  | { e: 'shop'; npc: number; to: number; stock: { item: ItemId | WeaponId; price: number; /** Shown only to merchants. */ rare?: boolean }[]; /** What this trader pays for each thing carried. */ sells: { item: ItemId; price: number }[]; /** Coin the trader can still spend today. */ purse: number; /** Present for merchants. */ haggle?: { won: number; done: boolean; sour: boolean }; /** An update to a shop that is already open. */ again?: boolean }
  | { e: 'phase'; phase: Phase }
  | { e: 'death'; id: number };

export type Phase = 'day' | 'dusk' | 'night';

export type ServerMsg =
  | { t: 'welcome'; id: number; token: string; cycle: { daylight: number; twilight: number; night: number }; lore: Record<string, number[]>; tick: number }
  | { t: 'refused'; why: string }
  | { t: 'snap'; tick: number; time: number; self: SelfState; ents: EntityState[]; world: WorldState; quest: QuestState; party: { id: number; name: string; cls: ClassId; hp: number; x: number; z: number; down: boolean }[] }
  | { t: 'events'; ev: GameEvent[] }
  | { t: 'pong'; c: number };
