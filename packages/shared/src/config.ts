/** Tunable game configuration. Nothing in here may be hardcoded elsewhere. */
export interface DayCycleConfig {
  /** Durations in real seconds. */
  daylight: number;
  twilight: number;
  night: number;
}

export const DEFAULT_CYCLE: DayCycleConfig = { daylight: 25 * 60, twilight: 5 * 60, night: 15 * 60 };

export const SIM = {
  /** Movement and simulation tick rate. Client prediction uses the same step. */
  tickRate: 30,
  dt: 1 / 30,
  /** Snapshots are sent every N ticks. */
  snapshotEvery: 2,
  /** Remote entities are rendered this far in the past. */
  interpolationDelayMs: 140,
  /** Maximum inputs processed per tick, so that a burst cannot become a speed hack. */
  maxInputsPerTick: 3,
  inputBudgetMax: 12,
  interestRadius: 160,
  maxPlayers: 4,
} as const;

export const MOVE = {
  walk: 1.7,
  /** Normal travel speed. The expedition length is validated against this. */
  travel: 3.4,
  sprint: 5.7,
  crouch: 1.3,
  block: 1.5,
  dodge: 8.2,
  dodgeTime: 0.42,
  dodgeInvuln: [0.05, 0.28] as const,
  accel: 14,
  gravity: 18,
  jump: 5.2,
  radius: 0.34,
  height: 1.78,
} as const;

export const STAMINA = {
  max: 100,
  regen: 24,
  regenDelay: 0.7,
  /** Sprinting costs little on roads, so travel stays an adventure rather than a chore. */
  sprint: 9,
  dodge: 22,
  jump: 10,
  light: 16,
  heavy: 32,
  blockHit: 24,
} as const;

export const HUNGER = {
  max: 100,
  /** Lost per second. An empty belly takes a little longer than one full day and night. */
  drain: 100 / (52 * 60),
  /** Running empties it faster. */
  sprint: 1.6,
  farmer: 0.75,
  /** Below this, breath returns slowly and rest does not heal. */
  weak: 20,
  weakRegen: 0.55,
  /** Health lost per second at zero, and the point where that stops. Hunger wears you down but never kills. */
  starve: 0.12, starveFloor: 25,
  cookTime: 4,
} as const;

export const SURVIVAL = {
  lanternOilMax: 100,
  /** Oil per second. A full lantern lasts a little less than one night. */
  lanternBurn: 100 / (13 * 60),
  /** Tuned with tools/soak.ts: a full pack of wood lasts from dusk to dawn in dry weather, and not in rain. */
  fireFuelPerWood: 112,
  fireFuelMax: 560,
  fireStartWood: 3,
  fireRadius: 9,
  wardRadius: 5.5,
  wardDuration: 420,
  bleedOut: 60,
  reviveTime: 3.5,
} as const;
