/**
 * Writes Art/materials.json, which says what each material name in the meshes stands for, and the shared noise texture.
 *   npx tsx tools/unity/materials.ts
 */
import { existsSync, readFileSync } from 'node:fs';
import sharp from 'sharp';
import { noiseTexture } from '@nocturne/engine/renderer/env';
import type { SurfaceDef } from '@nocturne/engine/renderer/materials';
import { ART, borrow, json, put, r } from './lib';

const { SURF, TILES } = borrow('apps/client/src/view/library.ts', 'const SURF', '/** Every material in the game', ['SURF', 'TILES']) as { SURF: Record<string, SurfaceDef>; TILES: Record<string, number> };
const { SCULPT } = borrow('apps/client/src/view/worldView.ts', 'const SCULPT', '/** Sculpted props arrive', ['SCULPT']) as { SCULPT: Record<string, unknown> };
/** As in WorldView.loadStatics: relief that lies on a wall casts no shadow of its own. */
const SHADOWLESS = ['flame', 'wax', 'ember', 'pane', 'stained', 'leaf_ivy', 'iron', 'flag', 'beam', 'block', 'board', 'leaf_beard'];
const has = (f: string): string | undefined => { if (!existsSync(`${ART}Textures/${f}`)) return undefined; return `Textures/${f}`; };
const set = (dir: string, t: string): Record<string, string | undefined> => { const o = { base: has(`${dir}/${t}_base.jpg`) ?? has(`${dir}/${t}_base.png`), normal: has(`${dir}/${t}_normal.jpg`), mask: has(`${dir}/${t}_mask.png`), height: has(`${dir}/${t}_height.jpg`) }; if (!o.base) throw new Error(`Bake ${t} first`); return o; };
const lin = (v: number): number => (v <= 0.04045 ? v / 12.92 : ((v + 0.055) / 1.055) ** 2.4), rgb = (h: number): number[] => [(h >> 16) & 255, (h >> 8) & 255, h & 255].map((v) => r(lin(v / 255)));
const out: Record<string, Record<string, unknown>> = {};
const used = new Set((JSON.parse(readFileSync(`${ART}Meshes/catalog.json`, 'utf8')) as { meshes: { materials: string[] }[] }).meshes.flatMap((m) => m.materials));
for (const [k, s] of Object.entries(SURF)) out[k] = { kind: 'surface', ...set('Surfaces', s.tex), tile: s.tile, uvInMetres: true, vertexColour: true, castShadows: !SHADOWLESS.includes(k), doubleSided: !!s.doubleSided, metallic: s.metal ?? 0, roughness: s.rough ?? 1, normalStrength: s.normal ?? 1, tint: rgb(s.tint ?? 0xffffff), moss: s.moss, porous: s.porous, puddles: s.puddles, hideRepeat: s.loose, grain: s.grain };
// The dressing: polished dark stone, iron that casts a shadow, open earth and standing water. See tools/unity/dressing.
out.marble = { ...out.dressed, normalStrength: 0.42, moss: 0.3, roughness: 0.92 }; out.grille = { ...out.iron, castShadows: true, roughness: 0.8 }; out.soil = { ...out.timber, ...set('Surfaces', 'mud'), tile: 3.1, moss: 0.08, porous: 0.6 };
out.film = { kind: 'plain', vertexColour: true, castShadows: false, color: [0.0065, 0.0075, 0.0085], roughness: 0.3, metallic: 0 };
// The detail pass: see tools/unity/detail. A sway below 0 swings the whole mesh about its origin, by that many radians in a full wind.
out.linen = { ...out.cloth, sway: 0.16 }; out.stream = { ...out.film, roughness: 0.06, flow: 0.55 }; out.glaze = { ...out.film, color: [0.0195, 0.0225, 0.0255], roughness: 0.14 };
for (const [k, from, reach] of [['hang_iron', 'grille', 0.16], ['hang_board', 'board', 0.16], ['hang_cloth', 'cloth', 0.16]] as const) out[k] = { ...out[from], castShadows: true, sway: -reach };
const SWAY: Record<string, number> = { leaf_grass: 0.16, leaf_fern: 0.08, leaf_ivy: 0.05, leaf_litter: 0, leaf_bramble: 0.06, leaf_twig: 0.12, leaf_bloom: 0.07, leaf_star: 0.04 };
for (const k of ['oak', 'bough', 'ivy', 'pine', 'fern', 'grass', 'bramble', 'twig', 'litter', 'beard', 'bloom', 'star'].map((q) => `leaf_${q}`)) out[k] = { kind: 'foliage', ...set('Foliage', k), uvInMetres: false, vertexColour: true, castShadows: !SHADOWLESS.includes(k), doubleSided: true, metallic: 0, roughness: 0.8, alphaCutoff: 0.4, sway: SWAY[k] ?? 0.2, instanceTint: true };
out.stained = { kind: 'glass', base: has('Surfaces/glass_base.jpg'), tile: TILES.stained, uvInMetres: true, castShadows: false, metallic: 0, roughness: 0.16, albedo: 0.35, emission: 'base times vertex red times window brightness' };
out.pane = { kind: 'glass', tile: 1, uvInMetres: true, castShadows: false, metallic: 0, roughness: 0.16, albedo: 0.12, emission: 'leaded panes times vertex red times window brightness', glow: [0.95, 0.43, 0.12], lead: [0.03, 0.02, 0.015] };
out.wax = { kind: 'plain', vertexColour: true, castShadows: false, color: rgb(0xc9b891), roughness: 0.6, metallic: 0, emissive: rgb(0x3a1c08), emissiveStrength: 0.6 };
out.dark = { kind: 'plain', vertexColour: false, castShadows: true, color: rgb(0x050506), roughness: 0.9, metallic: 0 };
out.flame = { kind: 'unlit', vertexColour: true, castShadows: false, color: [1, 0.55, 0.2], strength: 2.6, flicker: 0.18 };
out.ember = { kind: 'plain', castShadows: false, color: rgb(0x120a07), roughness: 1, metallic: 0, emissive: [1, 0.22, 0.04], emissiveStrength: 14, emission: 'noise cubed' };
out.hang_wax = { ...out.wax, sway: -0.16 }; out.hang_flame = { ...out.flame, sway: -0.16 }; out.hang_leaf = { ...out.leaf_bramble, castShadows: true, sway: -0.16 };
out.web = { ...out.leaf_twig, ...set('Foliage', 'web'), castShadows: false, roughness: 0.4, alphaCutoff: 0.32, sway: 0.03, instanceTint: false };
out.beam = { kind: 'beam', castShadows: false, note: 'Shaft of daylight behind a church window. uv.y runs 0 at the glass to 1 at the far end, which the shader pushes 17 m along the sunlight. Vertex colour red and green times 2 minus 1 are the x and z of the direction into the room, in world space of Unity.' };
for (const k of Object.keys(SCULPT)) out[k] = { kind: 'sculpt', ...set('Sculpts', k), uvInMetres: false, vertexColour: false, castShadows: true, metallic: 0, roughness: 1 };
for (const k of ['soldier_body', 'merchant_body', 'farmer_body', 'cook_body', 'professor_body', 'veteran_body', 'marrow_body', 'saint_body', 'hunter_body', 'townsman_body', 'townswoman_body', 'guard_body', 'voice_body', 'warden_body', 'hound_hide']) out[k] = { kind: 'character', ...set('Characters', k), uvInMetres: false, castShadows: true, doubleSided: true, metallic: 1, roughness: 1, maskBlue: '1 on cloth, 0 on skin' };
// The small demons of tools/unity/fiends.py. What glows on them has a picture of its own.
for (const k of ['ribling_body', 'murmur_shroud_body', 'murmur_drowned_body', 'crawler_body']) out[k] = { kind: 'character', ...set('Characters', k), uvInMetres: false, castShadows: true, doubleSided: true, metallic: 1, roughness: 1, maskBlue: '1 on cloth, 0 on skin', glowMap: `Textures/Characters/${k}_glow.png` };
out.hound_eyes = { kind: 'unlit', castShadows: false, color: [1, 0.618, 0.218], strength: 5.5 };
// The streets: a lid over houses that the cutaway sinks, ivy that goes with the bridge on which it grows, and paving that was laid anew. See tools/unity/streets.
out.lid = { ...out.slate, vertexColour: false, castShadows: false, tint: [0.8, 0.83, 0.9], moss: 0.05, lid: true, cut: 0 }; out.lidwood = { ...out.timber, vertexColour: false, castShadows: false, lid: true, cut: 0 }; out.lidstone = { ...out.dressed, vertexColour: false, castShadows: false, tint: [1, 1, 1], moss: 0.12, lid: true, cut: 0 };
out.leaf_span = { ...out.leaf_ivy };
// What the cutaway does with a whole thing. -1: the vertices say it, see tools/unity/streets/cut.ts. Leaves keep all of their alpha for the wind.
for (const [k, m] of Object.entries(out)) if (m.cut === undefined && m.kind !== 'character' && m.kind !== 'beam' && (m.kind !== 'foliage' || k === 'hang_leaf' || k === 'leaf_span')) m.cut = -1;
Object.assign(out.m_knight, { cut: 1 }); for (const k of ['m_stallfood', 'm_stallcloth', 'm_horsecart']) out[k].cut = 4; for (const k of ['m_fountain', 'm_gargoyle']) out[k].cut = 0;
for (const k of used) if (!out[k]) throw new Error(`No material for ${k}`);
/** Six dyes for townsfolk, as in Cast.cloth: a factor on the base colour, which already holds the tone of the model. */
const dyes = Array.from({ length: 6 }, (_, n) => { const t = 0.78 + 0.44 * (n / 5); return [r(t * (0.9 + (0.25 * ((n * 5) % 7)) / 7)), r(t), r(t * (0.8 + (0.35 * ((n * 3) % 5)) / 5))]; });
put(`${ART}materials.json`, `${json({
  version: 1, noise: 'Textures/noise.png', marks: { base: 'Textures/Decals/ground_base.png', across: 4, wet: [0, 1, 2, 15] }, wallMarks: { base: 'Textures/Decals/wall_base.png', across: 4 }, materials: out,
  terrain: { layers: [{ name: 'grass', ...set('Surfaces', 'grass'), tile: 2.6 }, { name: 'litter', ...set('Surfaces', 'litter'), tile: 2.8, weight: 'litter', from: 0.3, to: 0.7 }, { name: 'mud', ...set('Surfaces', 'mud'), tile: 3.1, weight: 'track', from: 0.22, to: 0.78 }, { name: 'cobble', ...set('Surfaces', 'cobble'), tile: 2.7, weight: 'paving', from: 0.36, to: 0.72 }, { name: 'rock', ...set('Surfaces', 'rock'), tile: 5, weight: 'steepness', from: 0.86, to: 0.7 }] },
  dyes: { factors: dyes, choice: 'dye = ((look * 47) mod 17) mod 6' },
  people: { guard: 'look 1, 5 or 6', townswoman: 'look 2 or 9, or look >= 20 with look mod 5 = 1 or 3', townsman: 'every other look', callings: { soldier: 'soldier', merchant: 'merchant', farmer: 'farmer', cook: 'cook', professor: 'professor', veteran: 'veteran' } },
}, 3)}\n`);
const nz = noiseTexture().image as { data: Uint8Array; width: number };
put(`${ART}Textures/noise.png`, await sharp(Buffer.from(nz.data), { raw: { width: nz.width, height: nz.width, channels: 4 } }).flip().removeAlpha().png({ compressionLevel: 9 }).toBuffer());
console.log(Object.keys(out).length, 'materials;', [...used].length, 'used by meshes');
