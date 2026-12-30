import { clamp } from '@tln/shared/math';
import type { AudioEngine } from '@nocturne/engine/audio/audioEngine';

export const SOUNDS = ['amb_day', 'amb_night', 'amb_city', 'fire', 'rain', 'bell', 'howl', 'growl', 'bite', 'groan', 'stomp', 'shriek', 'branch', 'swing', 'flesh', 'parry', 'gate', 'gate_call', 'step_stone', 'step_earth', 'voice_hello', 'voice_lost', 'voice_closer', 'voice_innkeep', 'voice_captain', 'voice_priest', 'voice_sister', 'narration', 'step_stone2', 'step_stone3', 'step_earth2', 'step_earth3', 'swing2', 'swing3', 'flesh2', 'flesh3', 'branch2', 'branch3'];
/** Reach in metres and gain for each world sound. */
export const VOICE: Record<string, [reach: number, gain: number]> = { howl: [260, 1], bell: [600, 0.9], gate: [90, 0.8], gate_call: [110, 1], groan: [120, 1.1], stomp: [70, 1.2], shriek: [120, 0.9], branch: [38, 0.7], growl: [32, 0.9], bite: [26, 0.9], swing: [16, 0.4], flesh: [26, 0.7], parry: [36, 0.8], voice_hello: [75, 1.1], voice_lost: [75, 1.1], voice_closer: [30, 1.1], voice_innkeep: [75, 1.1], voice_captain: [75, 1.1], voice_priest: [75, 1.1], voice_sister: [75, 1.1] };

export interface Mood { day: number; night: number; city: number; indoor: number; rain: number; danger: number }
/** Mixes the ambient beds. Birdsong is the player's warning system: it fails before anything arrives. */
export function mixAmbience(a: AudioEngine, m: Mood): void {
  const out = 1 - m.indoor * 0.8;
  a.bed('amb_day', clamp(m.day * (1 - m.city * 0.75)) * 0.5 * out);
  // Even the night insects stop when something is close.
  a.bed('amb_night', clamp(m.night * (1 - m.city * 0.6)) * 0.55 * out * (1 - m.danger * 0.9));
  a.bed('amb_city', m.city * (0.12 + m.day * 0.33) * out); a.bed('rain', m.rain * 0.55 * (1 - m.indoor * 0.6));
  a.wind(0.012 + m.night * 0.02 + m.rain * 0.05 + m.danger * 0.02, 1 - m.indoor * 0.8);
  a.dread(m.danger);
  a.reverb(m.indoor > 0.4 ? 0.55 : m.city > 0.5 ? 0.16 : 0.09);
}
