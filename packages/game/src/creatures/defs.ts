import type { Senses } from '@nocturne/engine/ai/perception';
import type { StateTable } from '@nocturne/engine/ai/hfsm';
import { hound } from './hound';
import { voice } from './voice';
import { warden } from './warden';
import type { Beast } from './beast';

export interface CreatureDef {
  kind: 'hound' | 'warden' | 'voice';
  hp: number; radius: number; height: number;
  senses: Senses;
  states: StateTable<Beast>;
  initial: string;
  /** Damage multiplier for a hit, given the weapon and whether it is silvered. */
  hurt(b: Beast, weapon: string, silvered: boolean): number;
}
export const CREATURES: Record<CreatureDef['kind'], CreatureDef> = {
  hound: { kind: 'hound', hp: 95, radius: 0.55, height: 1.2, senses: { sight: 46, fov: 4.2, hearing: 1.5, lightUse: 0.4 }, states: hound, initial: 'prowl', hurt: (_b, _w, silver) => (silver ? 1.7 : 0.28) },
  warden: { kind: 'warden', hp: 620, radius: 1.3, height: 5.5, senses: { sight: 34, fov: 6.2, hearing: 0.8, lightUse: 0.7 }, states: warden, initial: 'rooted', hurt: (_b, w) => (w === 'axe' ? 1.3 : 0.35) },
  voice: { kind: 'voice', hp: 80, radius: 0.45, height: 2.3, senses: { sight: 60, fov: 6.2, hearing: 2.2, lightUse: 0.6 }, states: voice, initial: 'drift', hurt: (b) => (b.fsm.state === 'bared' ? 2 : 0.08) },
};
