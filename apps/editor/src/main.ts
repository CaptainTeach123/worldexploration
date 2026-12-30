import * as THREE from 'three/webgpu';
import { TransformControls } from 'three/addons/controls/TransformControls.js';
import { clamp } from '@tln/shared/math';
import type { Weather } from '@tln/shared/protocol';
import { Obstacles } from '@tln/game/sim/obstacles';
import { CHUNK, type Placement } from '@tln/game/world/types';
import { placementId, WorldMap, type SceneFile } from '@tln/game/world/worldMap';
import { PREFABS } from '../../client/src/kit/props';
import { el } from '../../client/src/ui/hud';
import { TILES } from '../../client/src/view/library';
import { Stage } from '../../client/src/view/stage';
import './style.css';

/** Nocturne Studio: fly through the real renderer, and place, move and remove prefabs over the authored world. */
const DEFAULTS: Record<string, Record<string, number>> = { house: { w: 8, d: 9, floors: 3, style: 1 }, church: { naveW: 7, aisleW: 0.6, bays: 4, bay: 5, aisleH: 7, naveH: 7, towers: 0, ruin: 0 }, forge: { w: 13, d: 11 }, wall: { len: 12 }, tower: { r: 3.4, h: 12 }, archway: { w: 6, h: 5.5 }, fence: { len: 5.2 }, cottage: { w: 7, d: 6 }, wagon: { broken: 0 }, tent: { torn: 0 } };
const file = (await fetch('assets/scenes/world.json').then((r) => (r.ok ? r.json() : null)).catch(() => null)) as SceneFile | null;
const map = new WorldMap(file ?? undefined), added = new Set<Placement>(map.settlements.slice(map.settlements.length - (file?.placements.length ?? 0))), removed = new Set<string>(file?.removed ?? []);
const canvas = document.getElementById('view') as HTMLCanvasElement, ui = document.getElementById('studio')!, q = new URLSearchParams(location.search);
const stage = new Stage(canvas, map, 'medium', { webgl: q.has('webgl') }), cam = stage.renderer.camera, { scene } = stage.renderer;
const size = (): [number, number] => [innerWidth - 510, innerHeight];
const sky = { t: 0.3, duskAt: 25 / 45, nightAt: 30 / 45, weather: 'overcast' as Weather, wet: 0.3, gate: true };

// --- Panels ---
const list = el('div', 'list'), search = el('input'), insp = el('div'), stats = el('pre'), msg = el('div', 'msg'), prefab = el('select'), region = el('select');
search.placeholder = 'Filter objects'; PREFABS.forEach((p) => prefab.append(new Option(p, p))); map.pois.forEach((p) => region.append(new Option(p.name, p.id)));
const btn = (t: string, f: () => void): HTMLButtonElement => { const b = el('button', '', t); b.onclick = f; return b; }, field = (t: string, i: HTMLElement): HTMLElement => el('label', '', t, i);
const slider = (min: number, max: number, v: number, f: (v: number) => void): HTMLInputElement => { const i = el('input'); Object.assign(i, { type: 'range', min: String(min), max: String(max), step: '0.001' }); i.value = String(v); i.oninput = () => f(Number(i.value)); return i; };
const check = (f: (v: boolean) => void): HTMLInputElement => { const i = el('input'); i.type = 'checkbox'; i.onchange = () => f(i.checked); return i; };
const weather = el('select'); for (const w of ['clear', 'overcast', 'mist', 'rain', 'storm']) weather.append(new Option(w, w, false, w === sky.weather)); weather.onchange = () => { sky.weather = weather.value as Weather; cut = 2; };
let cut = 2;
const modes = (['translate', 'rotate', 'scale'] as const).map((m) => btn(m[0].toUpperCase() + m.slice(1), () => { gizmo.setMode(m); modes.forEach((b, i) => b.classList.toggle('on', ['translate', 'rotate', 'scale'][i] === m)); }));
ui.append(
  el('aside', 'l', el('h1', '', 'Nocturne Studio'), search, list, el('div', 'row', prefab, btn('Place', () => place())), el('div', 'row', btn('Save scene', () => void save()), btn('Undo', () => undo())), msg),
  el('aside', 'r', el('h2', '', 'Go to'), region, el('h2', '', 'Object'), el('div', 'row', ...modes), insp, el('h2', '', 'Sky'), field('Time', slider(0, 0.999, sky.t, (v) => { sky.t = v; cut = 2; })), field('Weather', weather), field('Wetness', slider(0, 1, sky.wet, (v) => { sky.wet = v; })), field('Gate open', Object.assign(check((v) => { sky.gate = v; }), { checked: true })),
    el('h2', '', 'Overlays'), field('Territories', check((v) => { terr.visible = v; })), field('Chunks', check((v) => { grid.visible = v; })), field('Navigation', check((v) => { nav.visible = v; navAt.set(1e9, 0, 0); })), el('h2', '', 'Performance'), stats));

// --- Overlays ---
const line = (pts: THREE.Vector3[], c: number): THREE.Line => new THREE.Line(new THREE.BufferGeometry().setFromPoints(pts), new THREE.LineBasicMaterial({ color: c, depthTest: false, fog: false, transparent: true }));
const terr = new THREE.Group(), grid = new THREE.Group(), nav = new THREE.Group(), navAt = new THREE.Vector3(1e9, 0, 0), obstacles = new Obstacles(map);
for (const t of map.territories) terr.add(line(Array.from({ length: 97 }, (_, i) => { const a = (i / 96) * 6.2832, x = t.x + Math.sin(a) * t.radius, z = t.z + Math.cos(a) * t.radius; return new THREE.Vector3(x, map.height(x, z) + 1.5, z); }), t.creature === 'hound' ? 0xff5030 : t.creature === 'warden' ? 0x60d060 : 0xb080ff));
const drawLocal = (): void => {
  if (Math.hypot(navAt.x - cam.position.x, navAt.z - cam.position.z) < 12) return; navAt.copy(cam.position);
  grid.clear(); nav.clear(); const cx = Math.floor(cam.position.x / CHUNK), cz = Math.floor(cam.position.z / CHUNK);
  for (let i = -2; i <= 3; i++) for (const f of [(k: number): [number, number] => [(cx + i) * CHUNK, (cz - 2) * CHUNK + k * 5], (k: number): [number, number] => [(cx - 2) * CHUNK + k * 5, (cz + i) * CHUNK]]) grid.add(line(Array.from({ length: 65 }, (_, k) => { const [x, z] = f(k); return new THREE.Vector3(x, map.height(x, z) + 0.4, z); }), 0x50a0ff));
  const pts: THREE.Vector3[] = []; for (let i = -30; i <= 30; i++) for (let j = -30; j <= 30; j++) { const x = Math.round(cam.position.x) + i * 1.2, z = Math.round(cam.position.z) + j * 1.2; if (obstacles.blocked(x, z, 0.5)) pts.push(new THREE.Vector3(x, map.height(x, z) + 0.3, z)); }
  if (pts.length) { const im = new THREE.InstancedMesh(new THREE.BoxGeometry(0.5, 0.05, 0.5), new THREE.MeshBasicMaterial({ color: 0xff3020, fog: false }), pts.length); pts.forEach((p, i) => im.setMatrixAt(i, new THREE.Matrix4().makeTranslation(p.x, p.y, p.z))); im.frustumCulled = false; nav.add(im); }
};
terr.visible = grid.visible = nav.visible = false; scene.add(terr, grid, nav);

// --- Selection and editing ---
const pivot = new THREE.Object3D(), ghost = new THREE.Group(); scene.add(pivot); pivot.add(ghost);
const gizmo = new TransformControls(cam, canvas); scene.add(gizmo.getHelper()); modes[0].classList.add('on');
let sel: Placement | null = null, before = ''; const history: (() => void)[] = [];
const chunkOf = (p: { x: number; z: number }): [number, number] => [Math.floor(p.x / CHUNK), Math.floor(p.z / CHUNK)];
const refresh = (p: Placement): void => { stage.world.rebuild(...chunkOf(p)); stage.world.flora.update(cam.position, true); };
/** Authored objects are never mutated. An edit removes the original and adds a copy to the scene file. */
const own = (p: Placement): Placement => { if (added.has(p)) return p; const c = structuredClone(p); removed.add(placementId(p)); map.removePlacement(p); map.addPlacement(c); added.add(c); return c; };
async function select(p: Placement | null): Promise<void> {
  sel = p; ghost.clear(); fill(); inspect();
  if (!p) { gizmo.detach(); return; }
  pivot.position.set(p.x, p.y, p.z); pivot.rotation.set(0, p.yaw, 0); pivot.scale.setScalar(p.scale); gizmo.attach(pivot);
  const parts = await stage.world.geo.request({ t: 'static', ox: 0, oz: 0, fine: false, list: [{ ...p, x: 0, y: 0, z: 0, yaw: 0, scale: 1 }], tiles: TILES });
  if (sel !== p) return; ghost.clear();
  for (const g of parts) { const m = new THREE.Mesh(g.geo, new THREE.MeshBasicMaterial({ color: 0xffa040, wireframe: true, transparent: true, opacity: 0.12, fog: false })); ghost.add(m); }
}
const commit = (): void => {
  if (!sel) return; const old = JSON.parse(before || JSON.stringify(sel)) as Placement, prev = sel, p = own(sel); Object.assign(p, { x: +pivot.position.x.toFixed(3), y: +pivot.position.y.toFixed(3), z: +pivot.position.z.toFixed(3), yaw: +pivot.rotation.y.toFixed(4), scale: +pivot.scale.x.toFixed(3) });
  map.removePlacement(p); map.addPlacement(p); refresh(old); refresh(p); if (p !== prev) { sel = p; fill(); } inspect(); before = '';
  history.push(() => { map.removePlacement(p); Object.assign(p, old); map.addPlacement(p); refresh(old); void select(p); });
};
gizmo.addEventListener('mouseDown', () => { before = JSON.stringify(sel); }); gizmo.addEventListener('mouseUp', commit);
gizmo.addEventListener('objectChange', () => { if (gizmo.mode === 'rotate') { pivot.rotation.x = pivot.rotation.z = 0; } else if (gizmo.mode === 'scale') { const a = pivot.scale; pivot.scale.setScalar(clamp([a.x, a.y, a.z].reduce((m, v) => (Math.abs(v - (sel?.scale ?? 1)) > Math.abs(m - (sel?.scale ?? 1)) ? v : m)), 0.1, 5)); } });
function place(): void {
  const d = cam.getWorldDirection(new THREE.Vector3()), k = d.y < -0.05 ? Math.min(60, (cam.position.y - map.height(cam.position.x, cam.position.z)) / -d.y) : 18, x = cam.position.x + d.x * k, z = cam.position.z + d.z * k;
  const p: Placement = { kind: prefab.value, x, y: map.height(x, z), z, yaw: 0, scale: 1, seed: Math.floor(Math.random() * 1e9), p: DEFAULTS[prefab.value] && { ...DEFAULTS[prefab.value] } };
  map.addPlacement(p); added.add(p); refresh(p); void select(p); history.push(() => { map.removePlacement(p); added.delete(p); refresh(p); void select(null); });
}
function remove(): void { if (!sel) return; const p = sel, mine = added.has(p); if (mine) added.delete(p); else removed.add(placementId(p)); map.removePlacement(p); refresh(p); void select(null); history.push(() => { map.addPlacement(p); if (mine) added.add(p); else removed.delete(placementId(p)); refresh(p); void select(p); }); }
const undo = (): void => { history.pop()?.(); };
async function save(): Promise<void> { const body: SceneFile = { version: 1, placements: [...added], removed: [...removed] }; try { const r = await fetch('__scene', { method: 'POST', body: JSON.stringify(body) }); msg.textContent = r.ok ? `Saved ${added.size} placed, ${removed.size} removed.` : `Not saved: ${await r.text()}`; } catch { msg.textContent = 'Not saved. Saving needs npm run studio.'; } }
function inspect(): void {
  insp.replaceChildren(); if (!sel) { insp.append(el('div', 'msg', 'Nothing selected. Click an object in the view or the list.')); return; }
  const num = (label: string, get: () => number, set: (v: number) => void): void => { const i = el('input'); i.type = 'number'; i.step = '0.1'; i.value = String(+get().toFixed(3)); i.onchange = () => { before = JSON.stringify(sel); set(Number(i.value)); commit(); void select(sel); }; insp.append(field(label, i)); };
  insp.append(el('div', '', `${sel.kind}${sel.tag ? `: ${sel.tag}` : ''}`)); num('X', () => sel!.x, (v) => { pivot.position.x = v; }); num('Y', () => sel!.y, (v) => { pivot.position.y = v; }); num('Z', () => sel!.z, (v) => { pivot.position.z = v; }); num('Yaw', () => sel!.yaw, (v) => { pivot.rotation.y = v; }); num('Scale', () => sel!.scale, (v) => { pivot.scale.setScalar(v); }); num('Seed', () => sel!.seed, (v) => { sel = own(sel!); sel.seed = Math.floor(v); });
  for (const k of Object.keys(sel.p ?? {})) num(k, () => sel!.p![k], (v) => { sel = own(sel!); sel.p = { ...sel.p, [k]: v }; });
  insp.append(el('div', 'row', btn('Drop to ground', () => { before = JSON.stringify(sel); pivot.position.y = map.height(pivot.position.x, pivot.position.z); commit(); }), btn('Delete', remove)));
}
function fill(): void { const f = search.value.toLowerCase(), c = cam.position; list.replaceChildren(...map.settlements.filter((p) => `${p.kind} ${p.tag ?? ''}`.toLowerCase().includes(f)).map((p) => ({ p, d: Math.hypot(p.x - c.x, p.z - c.z) })).sort((a, b) => a.d - b.d).slice(0, 120).map(({ p, d }) => { const e = el('div', p === sel ? 'on' : '', `${added.has(p) ? '+ ' : ''}${p.tag ?? p.kind}  ${d.toFixed(0)} m`); e.onclick = () => void select(p); return e; })); }
search.oninput = fill; region.onchange = () => { const p = map.pois.find((o) => o.id === region.value)!; cam.position.set(p.x + 14, map.height(p.x + 14, p.z + 22) + 9, p.z + 22); cam.lookAt(p.x, map.height(p.x, p.z) + 3, p.z); euler.setFromQuaternion(cam.quaternion); cut = 3; fill(); };

// --- Fly camera ---
const keys = new Set<string>(), euler = new THREE.Euler(0, 0, 0, 'YXZ'); let drag = false, moved = 0;
addEventListener('keydown', (e) => { if (e.target instanceof HTMLInputElement) return; if (e.code === 'Delete') remove(); if (e.code === 'KeyZ' && (e.ctrlKey || e.metaKey)) undo(); keys.add(e.code); }); addEventListener('keyup', (e) => keys.delete(e.code));
canvas.addEventListener('pointerdown', () => { drag = true; moved = 0; }); addEventListener('pointerup', () => { drag = false; });
addEventListener('pointermove', (e) => { if (!drag || gizmo.dragging) return; moved += Math.abs(e.movementX) + Math.abs(e.movementY); euler.y -= e.movementX * 0.003; euler.x = clamp(euler.x - e.movementY * 0.003, -1.5, 1.5); cam.quaternion.setFromEuler(euler); });
canvas.addEventListener('click', (e) => {
  if (moved > 4) return; const r = canvas.getBoundingClientRect(), ray = new THREE.Raycaster(); ray.setFromCamera(new THREE.Vector2(((e.clientX - r.left) / r.width) * 2 - 1, -((e.clientY - r.top) / r.height) * 2 + 1), cam);
  const hit = ray.intersectObject(stage.world.root, true).find((h) => !(h.object instanceof THREE.InstancedMesh)); if (!hit) return; let best: Placement | null = null, bd = 9;
  for (const p of map.settlements) { const reach = Math.max(p.p?.w ?? 0, p.p?.len ?? 0, p.p?.d ?? 0) / 2, d = Math.hypot(p.x - hit.point.x, p.z - hit.point.z) - reach; if (d < bd) { bd = d; best = p; } } void select(best);
});

await stage.init(); stage.renderer.setSize(...size()); addEventListener('resize', () => stage.renderer.setSize(...size()));
cam.position.set(12, 31, -26); cam.lookAt(-2, 29, 26); euler.setFromQuaternion(cam.quaternion); fill(); inspect();
const focus = new THREE.Vector3(), v = new THREE.Vector3(); let last = performance.now(), n = 0, ema = 16;
const frame = (t: number): void => {
  requestAnimationFrame(frame); const dt = Math.min(0.1, (t - last) / 1000); last = t; ema += (dt * 1000 - ema) * 0.05; const sp = (keys.has('ShiftLeft') ? 60 : 14) * dt, on = (k: string): number => (keys.has(k) ? 1 : 0);
  v.set(on('KeyD') - on('KeyA'), on('KeyE') - on('KeyQ'), on('KeyS') - on('KeyW')).multiplyScalar(sp).applyQuaternion(cam.quaternion); cam.position.add(v); cam.updateMatrixWorld(true);
  focus.copy(cam.position); if (grid.visible || nav.visible) drawLocal(); stage.update(sky, focus, dt, cut > 0); if (cut > 0) cut--; stage.render();
  if (++n % 30 === 0) { const i = stage.renderer.three.info; stats.textContent = `${stage.renderer.backend}  ${ema.toFixed(1)} ms/frame\ndraws ${i.render.drawCalls}\ntriangles ${(i.render.triangles / 1e6).toFixed(2)} M\ngeometries ${i.memory.geometries}\nchunks pending ${stage.world.pending}\nat ${cam.position.x.toFixed(0)}, ${cam.position.y.toFixed(0)}, ${cam.position.z.toFixed(0)}`; }
};
requestAnimationFrame(frame);
Object.assign(window, { __studio: { map, stage, select, place, remove, undo, save, added, removed, region, ready: true } });
