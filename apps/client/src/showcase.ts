import * as THREE from 'three/webgpu';
import type { ClassId, WeaponId, Weather } from '@tln/shared/protocol';
import { makeRng } from '@tln/shared/math';
import type { WorldMap } from '@tln/game/world/worldMap';
import type { Cast } from './characters/cast';
import type { Stage } from './view/stage';
import { leaveOverhead, placeOverhead, ZOOM } from './view/overhead';
import { buildThing } from './view/things';

export interface Shot { cam: [number, number, number]; look: [number, number, number]; t: number; weather: Weather; wet?: number; fov?: number; /** Heights are relative to the ground under each point. */ ground?: boolean; gate?: boolean; actors?: { kind: string; cls?: ClassId; look?: number; at: [number, number]; yaw: number; act: string; t: number; speed?: number; lantern?: boolean; weapon?: WeaponId }[]; fire?: [number, number]; /** Light carried at the camera, as in play. */ lantern?: boolean; /** Lightning at the moment of the picture. */ flash?: number; /** Seen from above, with this point in the middle. Needs ?iso. */ iso?: { at: [number, number]; yaw?: number; zoom?: number } }
const DUSK = 25 / 45, NIGHT = 30 / 45;

/** Repeatable compositions for visual regression tests and review. */
export function shots(map: WorldMap): Record<string, Shot> {
  const at = (s: number, off = 0): [number, number] => { const p = map.terrain.road.at(s); return [p.x - p.dz * off, p.z + p.dx * off]; };
  const along = (s: number, d: number, h: number, lh: number, t: number, weather: Weather, off = 0, wet?: number): Shot => { const a = at(s, off), b = at(s + d); return { cam: [a[0], h, a[1]], look: [b[0], lh, b[1]], t, weather, wet, ground: true }; };
  const poi = (id: string, dx: number, dz: number, h: number, lh: number, t: number, weather: Weather): Shot => { const p = map.pois.find((q) => q.id === id)!; return { cam: [p.x + dx, h, p.z + dz], look: [p.x, lh, p.z], t, weather, ground: true }; };
  const N = 0.82, D = 0.3, T = (DUSK + NIGHT) / 2 - 0.005, ab = map.terrain.abbey;
  return {
    square_day: { cam: [-13, 2.6, -25], look: [4, 11, 26], t: D, weather: 'overcast', ground: true, fov: 62 },
    forest_dawn: { ...along(1960, 30, 2, 3, 0.045, 'mist'), fov: 60 }, forest_rain: { ...along(2240, 26, 2, 2.4, 0.42, 'rain', 0, 1), fov: 60 }, storm_night: { cam: [9, 2.4, -190], look: [-6, 16, -118], t: N, weather: 'storm', wet: 1, ground: true, fov: 60, flash: 0.75 }, cathedral_day: { cam: [1.5, 2.4, 31], look: [-1.5, 8, 82], t: 0.16, weather: 'clear', ground: true, fov: 66 },
    snow_day: { cam: [ab.x + 9, 2.4, ab.z + 33], look: [ab.x - 5, 9, ab.z], t: 0.4, weather: 'rain', ground: true, fov: 62 }, river_dusk: { cam: [map.terrain.bridge.x + 26, 3, map.terrain.bridge.z + 27], look: [map.terrain.bridge.x - 6, 0.6, map.terrain.bridge.z - 4], t: T, weather: 'overcast', ground: true, fov: 58 }, camp_mist: { ...along(1246, 14, 1.9, 1.2, N, 'mist', 0, 0.6), fov: 58, fire: at(1254, 0.4), actors: [{ kind: 'player', at: at(1251.5, 2), yaw: 0.6, act: 'move', t: 0, weapon: 'sword' }, { kind: 'player', at: at(1256.5, -1.6), yaw: 3.4, act: 'move', t: 0, weapon: 'spear' }] },
    highland: { ...along(map.terrain.road.length - 620, 160, 4, 40, 0.42, 'clear', 5), fov: 56 },
    market_day: { cam: [-9, 2.3, -26], look: [3, 4.2, 4], t: 0.36, weather: 'clear', ground: true, fov: 64 }, street_day: { cam: [1.8, 2, -96], look: [-0.6, 6.4, -50], t: 0.36, weather: 'clear', ground: true, fov: 62 },
    market_night: { cam: [15, 2.4, 12], look: [-6, 4, -14], t: N, weather: 'mist', wet: 0.7, ground: true, fov: 62 }, side_street: { cam: [30, 2, -4.2], look: [70, 4.5, -2.6], t: T, weather: 'clear', wet: 0.4, ground: true, fov: 60 },
    street_night: { cam: [-1.6, 2.1, -100], look: [0.6, 7.5, -40], t: N, weather: 'mist', wet: 0.8, ground: true },
    square_night: { cam: [-15, 2.2, -24], look: [5, 9, 26], t: N, weather: 'rain', wet: 1, ground: true, fov: 62 },
    street_dusk: { cam: [2.4, 1.9, -36], look: [-0.5, 5, -118], t: T, weather: 'clear', wet: 0.4, ground: true },
    cathedral_inside: { cam: [1.5, 2.4, 31], look: [-0.4, 8, 82], t: N, weather: 'clear', ground: true, fov: 66 },
    gate_outside: { cam: [7, 2.4, -172], look: [0, 9, -118], t: T, weather: 'overcast', ground: true },
    road_day: along(1700, 26, 2, 2.6, D, 'mist'), road_night: { ...along(1240, 26, 1.9, 2.2, N, 'mist', 0, 0.7), lantern: true },
    bridge_dusk: { ...along(2940, 60, 3.4, 1, T, 'overcast', 13), fov: 58 },
    chapel_night: { ...poi('chapel', 17, 21, 2.6, 4, N, 'clear'), lantern: true }, stones_dusk: poi('stones', -13, 9, 2.2, 3.5, T, 'mist'), cottage_day: poi('cottage', 11, 11, 2, 2.4, D, 'overcast'),
    abbey_far: { ...along(map.terrain.road.length - 330, 200, 3.5, 24, 0.4, 'overcast', 6), fov: 48 }, abbey_court: { cam: [ab.x + 5, 2.4, ab.z + 37], look: [ab.x - 1, 11, ab.z], t: T, weather: 'clear', ground: true, fov: 64 },
    lineup: { cam: [0.5, 1.9, -11.5], look: [0.5, 1.15, -20], t: D, weather: 'overcast', ground: true, fov: 50, actors: [
      { kind: 'player', at: [-3.2, -17], yaw: 0, act: 'move', t: 0, weapon: 'sword', lantern: true }, { kind: 'player', at: [-1.7, -17], yaw: 0.5, act: 'light1', t: 0.26, weapon: 'sword' }, { kind: 'player', at: [0, -17], yaw: 0.9, act: 'move', t: 0, speed: 3.4, weapon: 'spear' }, { kind: 'npc', look: 5, at: [1.5, -17], yaw: 0, act: 'move', t: 0 },
      { kind: 'npc', look: 21, at: [2.8, -17], yaw: 0, act: 'move', t: 0, speed: 1.05 }, { kind: 'npc', look: 20, at: [4, -17], yaw: -0.3, act: 'move', t: 0 }] },
    creatures: { cam: [0, 2.0, -9], look: [0, 1.7, -20], t: D, weather: 'overcast', ground: true, fov: 55, actors: [{ kind: 'hound', at: [-3.6, -14.5], yaw: 0.7, act: 'stare', t: 1 }, { kind: 'hound', at: [-1.6, -16], yaw: 1.4, act: 'run', t: 1, speed: 7 }, { kind: 'voice', at: [1.2, -15], yaw: 0, act: 'beckon', t: 1 }, { kind: 'voice', at: [2.9, -15.5], yaw: -0.4, act: 'rend', t: 0.45 }, { kind: 'warden', at: [0, -24], yaw: 0, act: 'walk', t: 1, speed: 2 }] },
    // Close views, where materials and models have to hold up.
    near_trunk: { ...along(1706, 3.2, 1.7, 1.5, D, 'overcast', -5.2), fov: 55 }, near_ground: { ...along(1690, 2.6, 1.5, 0.1, D, 'overcast', -2.6), fov: 55 }, near_brush: { ...along(1990, 5, 1.1, 0.7, 0.36, 'clear', -5), fov: 55 },
    near_wall: { cam: [2.2, 1.7, -70], look: [6.4, 2.1, -73.5], t: 0.36, weather: 'clear', ground: true, fov: 55 }, near_house: { cam: [-1.5, 1.8, -74], look: [-6.2, 3.4, -78], t: 0.36, weather: 'overcast', ground: true, fov: 60 }, canopy_day: { ...along(1960, 9, 1.8, 9, 0.36, 'clear', -2), fov: 66 },
    near_people: { cam: [2.2, 1.65, -14.7], look: [2.2, 1.35, -17], t: D, weather: 'overcast', ground: true, fov: 46, actors: [{ kind: 'player', at: [1, -16.8], yaw: 0.15, act: 'move', t: 0, weapon: 'sword' }, { kind: 'npc', look: 5, at: [1.9, -17], yaw: 0, act: 'move', t: 0 }, { kind: 'npc', look: 21, at: [2.7, -16.9], yaw: 0, act: 'move', t: 0 }, { kind: 'npc', look: 20, at: [3.5, -17], yaw: -0.2, act: 'move', t: 0 }] },
    ...Object.fromEntries(Object.entries({
      iso_square: { at: [-6, -16], t: 0.36, weather: 'overcast' }, iso_street: { at: [1, -74], t: N, weather: 'mist', wet: 0.8 }, iso_church: { at: [0, 44], t: N, weather: 'clear' }, iso_road: { at: at(1246), t: 0.36, weather: 'overcast' }, iso_night: { at: at(1250), t: N, weather: 'mist', wet: 0.7, fire: at(1253, 1.6) }, iso_rain: { at: [-8, -6], t: N, weather: 'storm', wet: 1 }, iso_gate: { at: [0, -128], t: T, weather: 'overcast' },
    } as const).map(([k, v]) => [k, { cam: [0, 0, 0], look: [0, 0, 1], t: v.t, weather: v.weather, wet: 'wet' in v ? v.wet : 0.4, fire: 'fire' in v ? v.fire : undefined, iso: { at: v.at as [number, number] }, actors: [{ kind: 'player', cls: 'soldier', at: v.at as [number, number], yaw: 2.4, act: 'move', t: 0, weapon: 'sword', lantern: v.t > 0.6 }, { kind: k === 'iso_road' || k === 'iso_night' ? 'hound' : 'npc', look: 22, at: [v.at[0] + 4.5, v.at[1] + 2.5], yaw: 4, act: k.includes('night') ? 'stare' : 'move', t: 1 }] } satisfies Shot])),
    iso_company: { cam: [0, 0, 0], look: [0, 0, 1], t: N, weather: 'clear', wet: 0.8, iso: { at: [-6, -16], zoom: 12 }, actors: [{ kind: 'player', cls: 'soldier', at: [-7.6, -16.6], yaw: 3.6, act: 'move', t: 0, weapon: 'sword', lantern: true }, { kind: 'player', cls: 'merchant', at: [-6.3, -15.2], yaw: 3.9, act: 'move', t: 0, weapon: 'knife' }, { kind: 'player', cls: 'farmer', at: [-5, -16.6], yaw: 4.2, act: 'move', t: 0, weapon: 'axe', lantern: true }, { kind: 'player', cls: 'cook', at: [-6.1, -17.7], yaw: 3.7, act: 'move', t: 0, weapon: 'knife' }] },
    moonlit_field: { cam: [-60, 7, -300], look: [0, 22, -40], t: 0.86, weather: 'clear', ground: true },
  };
}

/** Render one shot and leave it on screen. */
export async function compose(stage: Stage, cast: Cast, s: Shot, frames = 2): Promise<void> {
  const c = stage.renderer.camera, y = (p: [number, number, number]): number => (s.ground ? Math.max(stage.map.height(p[0], p[2]), 0) : 0) + p[1];
  c.position.set(s.cam[0], y(s.cam), s.cam[2]); c.fov = s.fov ?? 54; c.updateProjectionMatrix(); c.lookAt(s.look[0], y(s.look), s.look[2]); c.updateMatrixWorld(true);
  if (s.iso) placeOverhead(c, new THREE.Vector3(s.iso.at[0], stage.map.height(...s.iso.at), s.iso.at[1]), s.iso.yaw ?? Math.PI / 4, s.iso.zoom ?? ZOOM.start); else leaveOverhead(c);
  const dir = c.getWorldDirection(new THREE.Vector3()), f = s.iso ? new THREE.Vector3(s.iso.at[0], stage.map.height(...s.iso.at), s.iso.at[1]) : c.position.clone().addScaledVector(dir, 12);
  const sky = { t: s.t, duskAt: DUSK, nightAt: NIGHT, weather: s.weather, wet: s.wet ?? 0.35, gate: s.gate ?? true };
  const lamp = s.lantern ? stage.pool.add({ x: c.position.x + dir.x * 3.4 + dir.z * 0.5, y: c.position.y - 0.7, z: c.position.z + dir.z * 3.4 - dir.x * 0.5, intensity: 22, radius: 15, priority: 50, air: 0.2, flicker: 0 }) : null;
  stage.time = 40; stage.world.flora.update(c.position, true); stage.update(sky, f, 0, true);
  for (let i = 0; i < 600 && stage.world.pending > 0; i++) { await new Promise((r) => setTimeout(r, 25)); stage.update(sky, f, 0, true); }
  await stage.assets.ready();
  const cast_ = (s.actors ?? []).map((a) => {
    const o = cast.spawn(a.kind, a.look, a.cls), y0 = stage.map.height(a.at[0], a.at[1]), st = { x: a.at[0], y: y0, z: a.at[1], yaw: a.yaw, speed: a.speed ?? 0, act: a.act, actT: a.t, lantern: !!a.lantern, weapon: a.weapon };
    stage.renderer.scene.add(o.root); for (let i = 0; i < 40; i++) o.update(st, 1 / 30, (x, z) => stage.map.height(x, z));
    const p = new THREE.Vector3(), l = o.lamp(p) ? stage.pool.add({ x: p.x, y: p.y, z: p.z, intensity: 24, radius: 15, priority: 40, air: 0.35, flicker: 0 }) : null;
    return () => { o.dispose(); if (l) stage.pool.remove(l); };
  });
  const camp = s.fire ? { at: [s.fire[0], stage.map.height(...s.fire), s.fire[1]] as const, thing: buildThing(stage.lib, 'fire', '', 3), light: stage.pool.add({ x: s.fire[0], y: stage.map.height(...s.fire) + 0.75, z: s.fire[1], g: 0.48, b: 0.15, intensity: 26, radius: 20, priority: 30, flicker: 0, air: 0.28 }) } : null;
  if (camp) { camp.thing.position.set(...camp.at); stage.renderer.scene.add(camp.thing); stage.world.fires.push({ x: camp.at[0], y: camp.at[1] + 0.12, z: camp.at[2], s: 1.1 }); }
  for (let i = 0; i < frames; i++) { if (s.flash) { stage.sky.strike(c.position, makeRng(12), Math.atan2(dir.x, dir.z) + 0.42); stage.sky.flash = s.flash; } stage.update(sky, f, 0, true); stage.render(); await new Promise((r) => requestAnimationFrame(r)); }
  stage.sky.flash = 0;
  if (camp) { camp.thing.removeFromParent(); stage.pool.remove(camp.light); stage.world.fires.length = 0; }
  if (lamp) stage.pool.remove(lamp);
  cast_.forEach((f) => f());
}
