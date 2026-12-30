/**
 * Writes World/day.json: how one day and night look. The game (Game/Day) and the pictures of ./picture.py both read it.
 *   npx tsx tools/unity/detail/day.ts
 *
 * Each moment is placed by the phase it belongs to and by its share of that phase, never by the clock, so the curve fits any
 * length of day. Between moments every value follows a curve without overshoot, through the end of the night into the next dawn.
 * Light is in lux and nits, and `ev` is the exposure for ISO 100. Colours are linear and have a brightness near 1.
 */
import { json, put, WORLD } from '../lib';

type RGB = [number, number, number];
interface Moment {
  name: string; phase: 'dawn' | 'day' | 'dusk' | 'night'; at: number;
  /** Direct light at its full strength. The height of the sun and the moon takes it away near the horizon. */
  sunLux: number; sunColor: RGB; moonLux: number; moonColor: RGB;
  /** The sky, which also lights everything that lies in shade: overhead, half way up, and at the horizon. */
  skyNits: number; skyTop: RGB; skyMiddle: RGB; skyLow: RGB;
  /** Metres after which fog leaves 37% of the light, the height in which it lies, and its own colour. */
  fogMetres: number; fogHeight: number; fogColor: RGB;
  /** Ground mist from 0 to 1, and how high it stands in metres. */
  mist: number; mistHeight: number;
  ev: number; contrast: number; saturation: number; shadowTint: RGB; lightTint: RGB;
  /** Rime and dew on what faces the sky, smoke from the hearths, and motes that hang in the light. */
  frost: number; dew: number; smoke: number; motes: number;
}
const MOMENTS: Moment[] = [
  { name: 'First grey', phase: 'dawn', at: 0, sunLux: 0.2, sunColor: [1, 0.55, 0.34], moonLux: 2, moonColor: [0.76, 0.86, 1], skyNits: 3.2, skyTop: [0.62, 0.76, 1], skyMiddle: [0.72, 0.8, 0.92], skyLow: [0.86, 0.78, 0.8], fogMetres: 124, fogHeight: 17, fogColor: [0.72, 0.8, 0.94], mist: 0.95, mistHeight: 3.4, ev: 1.13, contrast: 20, saturation: -16, shadowTint: [0.92, 0.99, 1.08], lightTint: [1, 0.98, 0.97], frost: 1, dew: 0.75, smoke: 0.35, motes: 0.1 },
  { name: 'Sunrise', phase: 'dawn', at: 0.62, sunLux: 210, sunColor: [1, 0.55, 0.27], moonLux: 0.3, moonColor: [0.62, 0.76, 1], skyNits: 33, skyTop: [0.5, 0.68, 1], skyMiddle: [0.78, 0.76, 0.88], skyLow: [1.2, 0.78, 0.56], fogMetres: 156, fogHeight: 20, fogColor: [0.95, 0.84, 0.76], mist: 1, mistHeight: 4.2, ev: 4.4, contrast: 17, saturation: -8, shadowTint: [0.88, 0.95, 1.14], lightTint: [1.08, 0.99, 0.88], frost: 0.85, dew: 1, smoke: 0.7, motes: 0.55 },
  { name: 'The mist burns off', phase: 'day', at: 0.1, sunLux: 760, sunColor: [1, 0.76, 0.52], moonLux: 0.05, moonColor: [0.62, 0.76, 1], skyNits: 141, skyTop: [0.6, 0.75, 1], skyMiddle: [0.82, 0.86, 0.94], skyLow: [1.05, 0.94, 0.82], fogMetres: 300, fogHeight: 24, fogColor: [0.96, 0.92, 0.86], mist: 0.55, mistHeight: 5.6, ev: 6.37, contrast: 12, saturation: -10, shadowTint: [0.92, 0.97, 1.09], lightTint: [1.05, 1, 0.92], frost: 0.35, dew: 0.8, smoke: 1, motes: 0.8 },
  { name: 'Forenoon', phase: 'day', at: 0.3, sunLux: 1250, sunColor: [1, 0.88, 0.72], moonLux: 0.05, moonColor: [0.62, 0.76, 1], skyNits: 224, skyTop: [0.68, 0.8, 1], skyMiddle: [0.86, 0.91, 0.98], skyLow: [0.98, 0.96, 0.9], fogMetres: 520, fogHeight: 28, fogColor: [0.9, 0.93, 0.95], mist: 0.08, mistHeight: 5, ev: 7.22, contrast: 15, saturation: -9, shadowTint: [0.95, 0.99, 1.06], lightTint: [1.02, 1, 0.96], frost: 0.08, dew: 0.25, smoke: 0.7, motes: 0.5 },
  { name: 'Noon', phase: 'day', at: 0.52, sunLux: 1420, sunColor: [1, 0.9, 0.76], moonLux: 0.05, moonColor: [0.62, 0.76, 1], skyNits: 262, skyTop: [0.72, 0.83, 1], skyMiddle: [0.92, 0.94, 0.96], skyLow: [0.96, 0.96, 0.94], fogMetres: 600, fogHeight: 30, fogColor: [0.88, 0.92, 0.95], mist: 0.02, mistHeight: 4, ev: 7.46, contrast: 16, saturation: -10, shadowTint: [0.97, 1, 1.03], lightTint: [1.01, 1, 0.97], frost: 0, dew: 0, smoke: 0.55, motes: 0.35 },
  { name: 'Afternoon', phase: 'day', at: 0.8, sunLux: 1180, sunColor: [1, 0.83, 0.62], moonLux: 0.05, moonColor: [0.62, 0.76, 1], skyNits: 211, skyTop: [0.66, 0.78, 1], skyMiddle: [0.87, 0.89, 0.95], skyLow: [1.03, 0.93, 0.8], fogMetres: 500, fogHeight: 27, fogColor: [0.95, 0.91, 0.84], mist: 0.02, mistHeight: 3, ev: 7.11, contrast: 16, saturation: -7, shadowTint: [0.94, 0.98, 1.08], lightTint: [1.04, 1, 0.93], frost: 0, dew: 0, smoke: 0.6, motes: 0.7 },
  { name: 'Long shadows', phase: 'dusk', at: 0.05, sunLux: 640, sunColor: [1, 0.62, 0.32], moonLux: 0.05, moonColor: [0.62, 0.76, 1], skyNits: 100, skyTop: [0.52, 0.66, 1], skyMiddle: [0.86, 0.8, 0.82], skyLow: [1.25, 0.8, 0.52], fogMetres: 340, fogHeight: 23, fogColor: [1, 0.83, 0.68], mist: 0.12, mistHeight: 1.6, ev: 5.85, contrast: 15, saturation: -8, shadowTint: [0.92, 0.96, 1.08], lightTint: [1.09, 0.99, 0.86], frost: 0, dew: 0.08, smoke: 0.9, motes: 1 },
  { name: 'Sunset', phase: 'dusk', at: 0.42, sunLux: 170, sunColor: [1, 0.36, 0.15], moonLux: 0.1, moonColor: [0.62, 0.76, 1], skyNits: 21, skyTop: [0.46, 0.58, 0.94], skyMiddle: [0.8, 0.7, 0.76], skyLow: [1.45, 0.68, 0.44], fogMetres: 230, fogHeight: 20, fogColor: [0.88, 0.75, 0.7], mist: 0.35, mistHeight: 1.7, ev: 3.8, contrast: 16, saturation: -12, shadowTint: [0.92, 0.96, 1.08], lightTint: [1.08, 0.98, 0.88], frost: 0, dew: 0.2, smoke: 1, motes: 0.6 },
  { name: 'Blue hour', phase: 'dusk', at: 0.86, sunLux: 0.4, sunColor: [1, 0.34, 0.16], moonLux: 2, moonColor: [0.8, 0.88, 1], skyNits: 3.4, skyTop: [0.46, 0.62, 1.0], skyMiddle: [0.68, 0.76, 0.9], skyLow: [0.84, 0.77, 0.77], fogMetres: 190, fogHeight: 17, fogColor: [0.78, 0.82, 0.88], mist: 0.46, mistHeight: 2, ev: 1.4, contrast: 23, saturation: -24, shadowTint: [0.93, 0.98, 1.07], lightTint: [1.03, 0.99, 0.98], frost: 0.05, dew: 0.4, smoke: 0.9, motes: 0.15 },
  { name: 'Moonrise', phase: 'night', at: 0.14, sunLux: 0.05, sunColor: [1, 0.34, 0.16], moonLux: 15, moonColor: [0.92, 0.92, 0.94], skyNits: 1.55, skyTop: [0.56, 0.72, 1], skyMiddle: [0.68, 0.8, 0.98], skyLow: [0.78, 0.8, 0.88], fogMetres: 175, fogHeight: 15, fogColor: [0.84, 0.86, 0.9], mist: 0.72, mistHeight: 2.5, ev: 1.45, contrast: 26, saturation: -16, shadowTint: [0.9, 0.98, 1.1], lightTint: [1.03, 1, 0.95], frost: 0.2, dew: 0.5, smoke: 0.6, motes: 0.1 },
  { name: 'Deep night', phase: 'night', at: 0.5, sunLux: 0.05, sunColor: [1, 0.34, 0.16], moonLux: 20, moonColor: [0.76, 0.87, 1.02], skyNits: 1.45, skyTop: [0.55, 0.72, 1.02], skyMiddle: [0.66, 0.79, 0.98], skyLow: [0.72, 0.8, 0.92], fogMetres: 205, fogHeight: 14, fogColor: [0.84, 0.88, 0.93], mist: 0.62, mistHeight: 2.2, ev: 1.6, contrast: 27, saturation: -22, shadowTint: [0.93, 0.99, 1.07], lightTint: [1.02, 1, 0.96], frost: 0.55, dew: 0.4, smoke: 0.3, motes: 0.05 },
  { name: 'The hour of the wolf', phase: 'night', at: 0.86, sunLux: 0.05, sunColor: [1, 0.45, 0.25], moonLux: 12, moonColor: [0.72, 0.86, 1.04], skyNits: 1.3, skyTop: [0.54, 0.72, 1.02], skyMiddle: [0.64, 0.78, 0.98], skyLow: [0.68, 0.78, 0.93], fogMetres: 140, fogHeight: 15, fogColor: [0.82, 0.87, 0.95], mist: 0.82, mistHeight: 2.8, ev: 1.2, contrast: 25, saturation: -24, shadowTint: [0.92, 0.99, 1.08], lightTint: [1.01, 1, 0.98], frost: 0.85, dew: 0.5, smoke: 0.12, motes: 0.05 },
];
put(`${WORLD}day.json`, `${json({
  version: 1,
  /** Paths over the sky. `azimuth` runs from north over east, `top` is the greatest height, all in degrees. `fade` is the height below which the light dies away. */
  sun: { rise: { phase: 'dawn', at: 0.4 }, set: { phase: 'dusk', at: 0.6 }, azimuth: [84, 276], top: 41, fade: 7 },
  moon: { rise: { phase: 'night', at: 0.0 }, set: { phase: 'night', at: 0.985 }, azimuth: [102, 252], top: 47, fade: 11 },
  /** The first and the last window and lamp, as shares of their phases. Used only where the rules say nothing about a house. */
  windows: { from: { phase: 'day', at: 0.93 }, to: { phase: 'dusk', at: 0.95 }, outFrom: { phase: 'night', at: 0.2 }, outTo: { phase: 'night', at: 0.8 }, last: 0.24 },
  lamps: { from: { phase: 'dusk', at: 0.12 }, to: { phase: 'dusk', at: 0.8 }, outFrom: { phase: 'dawn', at: 0.35 }, outTo: { phase: 'dawn', at: 0.95 } },
  moments: MOMENTS,
}, 2)}\n`);
console.log(`${MOMENTS.length} moments`);
