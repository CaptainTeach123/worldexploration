import * as THREE from 'three/webgpu';
import { AudioEngine } from '@nocturne/engine/audio/audioEngine';
import { Profiler } from '@nocturne/engine/debug/profiler';
import { Input } from '@nocturne/engine/input/input';
import type { LightSource } from '@nocturne/engine/renderer/lightPool';
import { DynamicResolution } from '@nocturne/engine/renderer/quality';
import { clamp, damp } from '@tln/shared/math';
import { BTN, type EntityState, type GameEvent } from '@tln/shared/protocol';
import { GATE } from '@tln/game/world/gravehaven';
import { ITEMS } from '@tln/game/survival/items';
import type { ItemId, WeaponId } from '@tln/shared/protocol';
import { CLUES } from '@tln/game/quests/lore';
import { mixAmbience, SOUNDS, VOICE } from './audio';
import type { Actor, ActorState, Cast } from './characters/cast';
import type { Session } from './session';
import { BELT, Hud, touchControls } from './ui/hud';
import type { Stage } from './view/stage';
import { groundUnder, placeOverhead, ZOOM } from './view/overhead';
import { buildThing, Specks } from './view/things';
import { WEAPONS } from '@tln/game/combat/weapons';

const BINDS: Record<string, string[]> = { fwd: ['KeyW', 'ArrowUp'], back: ['KeyS', 'ArrowDown'], left: ['KeyA', 'ArrowLeft'], right: ['KeyD', 'ArrowRight'], sprint: ['ShiftLeft'], crouch: ['KeyC', 'ControlLeft'], walk: ['AltLeft'], jump: ['KeyV'], dodge: ['Space'], light: ['Mouse0'], heavy: ['KeyR', 'Mouse1'], block: ['Mouse2'], interact: ['KeyE'], lantern: ['KeyF'], camp: ['KeyB'], swap: ['KeyQ'], turnL: ['KeyZ'], turnR: ['KeyX'], close: ['Escape'], journal: ['Tab', 'KeyJ'], cook: ['KeyG'], debug: ['F3'] };
interface View { actor?: Actor; thing?: THREE.Group; light?: LightSource; kind: string; step: number; last: ActorState; /** Out of sight, so not being animated. */ away?: boolean; struck?: number }
const MONSTER = new Set(['hound', 'warden', 'voice']);

/** The running game: turns a session into pictures, sound and interface. */
export class Game {
  readonly hud: Hud; readonly input: Input; readonly prof = new Profiler();
  readonly audio: AudioEngine | null;
  /** Where the player aims, and which ground direction points up the screen. */
  yaw = 0; view = Math.PI / 4; dist = ZOOM.start;
  private readonly views = new Map<number, View>();
  private me: View | null = null;
  private readonly specks = new Specks();
  private readonly v = new THREE.Vector3(); private readonly f = new THREE.Vector3(); private readonly focus = new THREE.Vector3();
  private last = 0; private shake = 0; private danger = 0; private target: EntityState | null = null; private frame = 0; private hurt = 0;
  private readonly res: DynamicResolution; private readonly touch: HTMLElement; private debug = false; private pingT = 0; private breathT = 0; private running = true; private intro = 1;

  constructor(readonly stage: Stage, readonly cast: Cast, readonly s: Session, ui: HTMLElement, canvas: HTMLCanvasElement, o: { audio: AudioEngine | null; touch: boolean; adaptive: boolean }) {
    this.res = new DynamicResolution(stage.quality.frameMs); this.audio = o.audio; this.hud = new Hud(ui, o.touch); this.input = new Input(canvas, BINDS); this.adaptive = o.adaptive; this.touching = o.touch; this.input.free = true; canvas.style.cursor = 'crosshair';
    ui.classList.toggle('isTouch', o.touch);
    this.touch = touchControls(ui, { stick: (x, y) => { this.input.stickX = x; this.input.stickY = y; }, look: (x) => { this.input.lookX += x; }, press: (c) => this.input.press(c), release: (c) => this.input.release(c) });
    this.touch.classList.toggle('on', o.touch); this.hud.root.before(this.touch);
    stage.renderer.scene.add(this.specks.mesh); this.moon = stage.pool.add({ x: 0, y: 0, z: 0, r: 0.5, g: 0.68, b: 1, intensity: 0, radius: 9, flicker: 0, priority: 70, air: 0 });
    this.hud.onUse = (item) => s.net.send({ t: 'use', item }); this.hud.onEquip = (weapon) => s.net.send({ t: 'equip', weapon }); this.hud.onCook = (recipe) => s.net.send({ t: 'cook', recipe }); this.hud.onGive = (to, item) => s.net.send({ t: 'give', to, item }); this.hud.stock = (i) => { const me = s.snap?.self; return !me ? 0 : i in ITEMS ? me.inv[i as ItemId] ?? 0 : me.weapons.includes(i as WeaponId) ? 1 : 0; }; this.hud.onClose = () => { this.input.enabled = true; if (!o.touch) this.input.lock(); };
    s.controls = () => this.command();
    s.events.on('game', (e) => this.onEvent(e));
    // Thunder follows the flash at the speed of sound.
    stage.onThunder = (m) => { setTimeout(() => this.audio?.flat('stomp', 0.75 - m / 1600, 0.3), (m / 343) * 1000); };
    if (this.audio) this.audio.occlusion = (x, y, z) => { const c = { x: s.view.x, y: s.view.y + 1.6, z: s.view.z }, d = Math.hypot(x - c.x, y - c.y, z - c.z); if (d < 1 || d > 90) return d > 90 ? 0.5 : 0; return s.col.phys.raycast(c.x, c.y, c.z, (x - c.x) / d, (y - c.y) / d, (z - c.z) / d, d) < d - 1 ? 0.75 : 0; };
  }
  private readonly adaptive: boolean; private touching = false;
  stop(): void { this.running = false; this.hud.root.remove(); this.touch.remove(); this.stage.pool.remove(this.moon); }

  private command(): { mx: number; mz: number; yaw: number; btn: number } {
    const i = this.input, on = (a: string): number => (i.held(a) ? 1 : 0), x = on('right') - on('left') + (i.enabled ? i.stickX : 0), y = on('fwd') - on('back') - (i.enabled ? i.stickY : 0), s = Math.sin(this.view), c = Math.cos(this.view), l = Math.max(1, Math.hypot(x, y)), mx = (s * y - c * x) / l, mz = (c * y + s * x) / l;
    this.aim(mx, mz);
    let btn = 0; for (const [k, b] of Object.entries(BTN)) if (this.taps.has(k) || i.held(k)) btn |= b;
    this.taps.clear();
    return { mx, mz, yaw: this.yaw, btn };
  }
  /** With a mouse, aim where it points. By touch, aim at the nearest creature in reach of the weapon, or else straight ahead. */
  private aim(mx: number, mz: number): void {
    const { view, snap } = this.s;
    if (!this.touching) {
      const p = groundUnder(this.stage.renderer.camera, this.input.px, this.input.py, view.y + 1); if (p && Math.hypot(p.x - view.x, p.z - view.z) > 0.4) this.yaw = Math.atan2(p.x - view.x, p.z - view.z);
      return;
    }
    let best = snap && WEAPONS[snap.self.weapon].ranged ? 24 : 7, at: number | null = null;
    for (const r of this.s.remotes.values()) if (MONSTER.has(r.state.k)) { const dx = r.pose.x - view.x, dz = r.pose.z - view.z, d = Math.hypot(dx, dz); if (d < best) { best = d; at = Math.atan2(dx, dz); } }
    if (at !== null) this.yaw = at; else if (Math.hypot(mx, mz) > 0.15) this.yaw = Math.atan2(mx, mz);
  }
  private readonly taps = new Set<string>();

  private onEvent(e: GameEvent): void {
    const { audio, hud } = this, now = performance.now();
    if (e.e === 'sound' && e.s.startsWith('say_')) void audio?.speak(e.s, e.x, e.y, e.z, 1.2); else if (e.e === 'sound') { const [reach, g] = VOICE[e.s] ?? [40, 0.8]; audio?.play(e.s, e.x, e.y, e.z, g * e.v, reach); if (e.s === 'stomp') this.shake = Math.max(this.shake, clamp(1.1 - Math.hypot(e.x - this.s.view.x, e.z - this.s.view.z) / 40) * 0.5); }
    else if (e.e === 'say') hud.speak(e.name, e.text, now); else if (e.e === 'toast') hud.toast(e.text); else if (e.e === 'lore') hud.toast('Your journal has a new line.');
    else if (e.e === 'hit') { this.specks.burst(e.x, e.y, e.z, e.r === 'hit' ? 16 : 12, e.r === 'hit' ? 'blood' : e.r === 'immune' ? 'dust' : 'spark'); if (e.id === this.s.id && hud.open) hud.close(); if (e.id === this.s.id && e.r === 'hit') { this.hurt = 1; this.shake = 0.45; } else if (e.by === this.s.id) this.shake = Math.max(this.shake, 0.12); if (e.r === 'immune' && e.by === this.s.id) hud.toast('The blow finds almost nothing.'); }
    else if (e.e === 'death') { const v = this.views.get(e.id); if (v && MONSTER.has(v.kind)) this.specks.burst(v.last.x, v.last.y + 1, v.last.z, 60, 'dust'); }
    else if (e.e === 'shop') { const n = this.s.remotes.get(e.npc)?.state.n ?? 'Trade'; const { net } = this.s, { npc } = e; hud.onBuy = (item) => net.send({ t: 'buy', npc, item }); hud.onSell = (item) => net.send({ t: 'sell', npc, item }); hud.onHaggle = () => net.send({ t: 'haggle', npc }); if (hud.shop(n, e, () => this.s.snap?.self.inv.coin ?? 0) && !e.again) { document.exitPointerLock?.(); this.input.enabled = false; } }
    else if (e.e === 'phase') { if (e.phase === 'dusk') hud.toast('The birds have stopped.'); if (e.phase === 'day') hud.toast('Dawn.'); }
  }

  private viewOf(e: EntityState): View {
    let v = this.views.get(e.id);
    if (v) return v;
    v = { kind: e.k, step: 0, last: { x: e.x, y: e.y, z: e.z, yaw: e.yaw, speed: 0, act: e.a, actT: 0, lantern: false } };
    if (e.k === 'player' || e.k === 'npc' || MONSTER.has(e.k)) { v.actor = this.cast.spawn(e.k, e.v ?? 0, e.c); this.stage.renderer.scene.add(v.actor.root); } else { v.thing = buildThing(this.stage.lib, e.k, e.n ?? '', e.id); v.thing.position.set(e.x, e.y, e.z); v.thing.rotation.y = e.yaw; this.stage.renderer.scene.add(v.thing); }
    if (e.k === 'fire') v.light = this.stage.pool.add({ x: e.x, y: e.y + 0.75, z: e.z, g: 0.48, b: 0.15, intensity: 26, radius: 20, flicker: 0.3, priority: 12, air: 0.28 });
    if (e.k === 'clue') v.light = this.stage.pool.add({ x: e.x, y: e.y + 0.6, z: e.z, intensity: 4, radius: 5, flicker: 0.2, air: 0.6 });
    this.views.set(e.id, v);
    return v;
  }
  private drop(id: number, v: View): void { v.actor?.dispose(); v.thing?.removeFromParent(); if (v.light) this.stage.pool.remove(v.light); if (v.kind === 'fire') this.audio?.loop(`f${id}`, 'fire', 0, 0, 0, 0); this.views.delete(id); }

  /** Advance and draw one frame. */
  tick(now: number): void {
    if (!this.running) return;
    const dt = clamp((now - (this.last || now)) / 1000, 0, 0.1), { s, stage, input } = this; this.last = now; this.frame++;
    const t0 = performance.now(), snap = s.snap;
    if (this.input.enabled) { this.turn -= input.lookX * 0.003; if (input.hit('turnL')) this.turn += Math.PI / 4; if (input.hit('turnR')) this.turn -= Math.PI / 4; this.dist = clamp(this.dist + input.wheel * 1.6, ZOOM.near, ZOOM.far); for (const k of Object.keys(BTN)) if (input.hit(k)) this.taps.add(k); }
    s.update(now, dt);
    if (!snap || !s.body) { input.endFrame(); return; }
    if (this.frame < 3) this.yaw = snap.self.yaw;
    const { self } = snap, b = s.body, ground = (x: number, z: number): number => stage.map.height(x, z), bridge = stage.map.terrain.bridge, onDeck = Math.hypot(s.view.x - bridge.x, s.view.z - bridge.z) < 28;

    // Local character.
    if (!this.me) { const a = this.cast.spawn('player', s.id, self.cls); this.touch.classList.toggle('isCook', self.cls === 'cook'); this.me = { actor: a, kind: 'player', step: 0, last: { x: 0, y: 0, z: 0, yaw: 0, speed: 0, act: 'move', actT: 0, lantern: false }, light: stage.pool.add({ x: 0, y: 0, z: 0, intensity: 24, radius: 16, flicker: 0.1, priority: 60, air: 0.22, on: false }) }; stage.renderer.scene.add(a.root); }
    const speed = self.hp > 0 ? Math.hypot(b.vx, b.vz) : 0, crouch = input.held('crouch') && b.act === 'move';
    this.pose(this.me, { x: s.view.x, y: s.view.y, z: s.view.z, yaw: s.view.yaw, speed, act: self.hp > 0 ? b.act : 'down', actT: self.hp > 0 ? b.actT : self.actT, lantern: self.lantern, weapon: self.weapon, crouch, vx: b.vx, vz: b.vz, airborne: !b.grounded && Math.abs(b.vy) > 1.6, gaze: this.yaw, gazeUp: 0 }, dt, onDeck ? null : ground, true);

    // Everyone and everything else.
    let near = 1e9; stage.world.fires.length = 0;
    for (const [id, r] of s.remotes) {
      const e = r.state, v = this.viewOf(e);
      if (v.actor) { this.pose(v, { x: r.pose.x, y: r.pose.y, z: r.pose.z, yaw: r.pose.yaw, speed: e.s ?? 0, act: e.a, actT: now / 1000 - r.actStart, lantern: !!e.l && e.k === 'player', weapon: e.k === 'player' ? e.w : undefined, vx: r.vx, vz: r.vz, talk: e.a === 'talk', hp: e.hp }, dt, onDeck || Math.hypot(r.pose.x - s.view.x, r.pose.z - s.view.z) > 30 ? null : ground, false); if (MONSTER.has(e.k)) near = Math.min(near, Math.hypot(r.pose.x - s.view.x, r.pose.z - s.view.z) - (e.k === 'warden' ? 10 : 0)); }
      else if (v.thing) { v.thing.position.set(r.pose.x, r.pose.y, r.pose.z); if (e.k === 'fire') { const k = clamp((e.l ?? 0) * 2.4, 0, 1); v.light!.on = k > 0; v.light!.intensity = 9 + 19 * k; if (k > 0) { stage.world.fires.push({ x: e.x, y: e.y + 0.12, z: e.z, s: 0.65 + 0.5 * k }); if (Math.random() < dt * 7) this.specks.burst(e.x, e.y + 0.5, e.z, 1, 'ember'); } this.audio?.loop(`f${id}`, 'fire', e.x, e.y + 0.4, e.z, k > 0 ? 0.9 : 0); } }
    }
    for (const [id, v] of this.views) if (!s.remotes.has(id)) this.drop(id, v);
    this.specks.update(dt);
    if (this.frame % 20 === 0) this.cast.soak(clamp(stage.now.rain * (1 - stage.indoor(this.focus)) * 1.2));
    // Breath hangs in the air at night and in the high country.
    if (now > this.breathT && self.hp > 0) { this.breathT = now + (speed > 4 ? 1300 : 3300); if (stage.night > 0.55 || s.view.y > 88) { const f = s.view.yaw; this.specks.burst(s.view.x + Math.sin(f) * 0.24, s.view.y + 1.62, s.view.z + Math.cos(f) * 0.24, 5, 'breath'); } }

    // Interaction.
    this.target = null; let bd = 3.3;
    if (self.hp > 0) for (const r of s.remotes.values()) { const e = r.state; if (!(e.k === 'npc' || e.k === 'clue' || e.k === 'gather' || e.k === 'fire' || (e.k === 'player' && (e.hp ?? 1) <= 0))) continue; const dx = r.pose.x - s.view.x, dz = r.pose.z - s.view.z, d = Math.hypot(dx, dz) - (d2(dx, dz, this.yaw) ? 0.7 : 0); if (d < bd) { bd = d; this.target = e; } }
    this.hud.setPrompt(this.target && !this.hud.open && !this.hud.speaking ? promptFor(this.target) + (this.target.k === 'fire' && self.cls === 'cook' && !this.touching ? ' · G to cook' : '') : null);
    this.keys();

    this.camera(dt);
    const sky = { t: snap.world.t, duskAt: s.cycle.daylight / this.cycle, nightAt: (s.cycle.daylight + s.cycle.twilight) / this.cycle, weather: snap.world.weather, wet: snap.world.wet, gate: snap.world.gate };
    this.focus.set(s.view.x, s.view.y, s.view.z);
    stage.update(sky, this.focus, dt, this.frame < 4);
    this.danger = damp(this.danger, stage.night > 0.3 ? clamp(1.25 - near / 42) : 0, 1.2, dt); this.hurt = Math.max(0, this.hurt - dt * 1.3); this.intro = Math.max(0, this.intro - dt * 0.5);
    const fx = stage.renderer.fx; fx.hurt.value = clamp(this.hurt * 0.8 + (self.hp < 35 && self.hp > 0 ? 0.3 + 0.15 * Math.sin(now / 260) : 0)); fx.grey.value = damp(fx.grey.value, self.hp <= 0 ? 1 : 0, 2, dt); fx.fade.value = this.intro;
    if (this.audio) { const cam = stage.renderer.camera; cam.getWorldDirection(this.f); this.audio.listener(s.view.x, s.view.y + 1.6, s.view.z, this.f.x, 0, this.f.z); const city = clamp((150 - Math.hypot(s.view.x, s.view.z)) / 40), day = clamp(1 - Math.max(0, snap.world.t - sky.duskAt + 0.02) * 30) * clamp(snap.world.t * 60); mixAmbience(this.audio, { day, night: stage.night, city, indoor: stage.indoor(this.focus), rain: stage.now.rain, danger: this.danger }); }
    this.hud.update(snap, self, b.st, sky.duskAt, sky.nightAt, this.cycle, now);
    this.prof.add('update', performance.now() - t0);
    const t1 = performance.now(); stage.render(); this.prof.add('render', performance.now() - t1); this.prof.add('frame', dt * 1000);
    if (this.adaptive && this.frame > 120 && this.res.update(dt * 1000)) { stage.renderer.resolutionScale = this.res.scale; stage.renderer.setSize(innerWidth, innerHeight); }
    if (now > this.pingT) { this.pingT = now + 2000; s.pingNow(); }
    if (this.debug && this.frame % 15 === 0) { const i = stage.renderer.three.info, p = this.prof; this.hud.dbg.textContent = `${stage.renderer.backend}  ${(1000 / Math.max(1, p.stats('frame').avg)).toFixed(0)} fps  p95 ${p.stats('frame').p95.toFixed(1)} ms\nupdate ${p.stats('update').avg.toFixed(2)}  submit ${p.stats('render').avg.toFixed(2)} ms\ndraws ${i.render.drawCalls}  tris ${(i.render.triangles / 1e6).toFixed(2)}M\ngeometries ${i.memory.geometries}  textures ${i.memory.textures}\nping ${s.ping.toFixed(0)} ms  error ${s.error.toFixed(3)} m\nentities ${s.remotes.size}  scale ${this.res.scale.toFixed(2)}\npos ${s.view.x.toFixed(0)}, ${s.view.y.toFixed(0)}, ${s.view.z.toFixed(0)}  road ${stage.map.terrain.road.nearest(s.view.x, s.view.z)?.s.toFixed(0) ?? '-'}`; }
    input.endFrame();
  }
  private get cycle(): number { const c = this.s.cycle; return c.daylight + c.twilight + c.night; }

  private readonly frustum = new THREE.Frustum(); private readonly ball = new THREE.Sphere(); private readonly mat = new THREE.Matrix4(); private beast = 1e9; private beastNext = 1e9;
  private readonly slope: [number, number] = [0, 0]; private readonly spot: [number, number] = [0, 0];
  /** What the feet of the local player stand on, including steps and floors. */
  private readonly floor = (x: number, z: number): number => { const y = this.s.view.y + 0.6; return y - this.s.col.phys.raycast(x, y, z, 0, -1, 0, 1.3); };
  private pose(v: View, st: ActorState, dt: number, ground: ((x: number, z: number) => number) | null, own: boolean): void {
    const cam = this.stage.renderer.camera, eye = this.s.view, d = Math.hypot(st.x - eye.x, st.z - eye.z), actor = v.actor!;
    if (own) { this.mat.multiplyMatrices(cam.projectionMatrix, cam.matrixWorldInverse); this.frustum.setFromProjectionMatrix(this.mat); this.beast = this.beastNext; this.beastNext = 1e9; } else if (MONSTER.has(v.kind)) this.beastNext = Math.min(this.beastNext, Math.hypot(st.x - this.s.view.x, st.z - this.s.view.z));
    // Nobody pays for a body that cannot be seen. Near ones keep a margin, because their shadows may still show.
    if (!own && v.kind !== 'player') {
      const big = v.kind === 'warden' ? 4 : 1.3; this.ball.center.set(st.x, st.y + big * 0.8, st.z); this.ball.radius = big + (d < 16 ? 2.5 : 0.4);
      const away = !this.frustum.intersectsSphere(this.ball); actor.root.visible = !away;
      if (away) { v.away = true; v.last = st; if (v.light) v.light.on = st.lantern; this.tread(v, st, dt, own); return; }
      if (v.away) { v.away = false; actor.wake(); }
    }
    const far = v.kind === 'warden' ? 0.35 : 1; st.lod = own || d * far < 20 ? 0 : d * far < 42 ? 1 : 2;
    if (own) { st.struck = this.hurt > 0.35 ? (1 - this.hurt) / 1.3 : undefined; if (st.act !== 'down') ground = this.floor; } else {
      // Legs follow the motion on the screen, not the number in the last snapshot.
      if (st.vx !== undefined && v.kind !== 'player' || st.act === 'move' || st.act === 'crouch') st.speed = Math.hypot(st.vx ?? 0, st.vz ?? 0);
      if (st.hp !== undefined && v.last.hp !== undefined && st.hp < v.last.hp - 0.02) v.struck = 0; else if (v.struck !== undefined) v.struck += dt; if (v.struck !== undefined && v.struck < 0.6) st.struck = v.struck;
      if (ground && Math.abs(ground(st.x, st.z) - st.y) > 0.3) ground = null;
      if (v.kind === 'npc' && Math.hypot(st.x - this.s.view.x, st.z - this.s.view.z) < 4) { this.spot[0] = this.s.view.x; this.spot[1] = this.s.view.z; st.look = this.spot; }
    }
    st.alert = v.kind === 'player' && this.beast < 28;
    if (st.act === 'down') { const h = this.stage.map; this.slope[0] = Math.atan2(h.height(st.x, st.z - 0.7) - h.height(st.x, st.z + 0.7), 1.4); this.slope[1] = Math.atan2(h.height(st.x + 0.7, st.z) - h.height(st.x - 0.7, st.z), 1.4); st.slope = this.slope; }
    actor.update(st, dt, ground); v.last = st;
    if (st.lantern) { v.light ??= this.stage.pool.add({ x: 0, y: 0, z: 0, intensity: 24, radius: 16, priority: 30, flicker: 0.1, air: 0.4 }); if (actor.lamp(this.v)) { v.light.x = this.v.x; v.light.y = this.v.y; v.light.z = this.v.z; } }
    if (v.light) v.light.on = st.lantern;
    this.tread(v, st, dt, own);
  }
  /** Footsteps follow distance travelled, on the surface underfoot. */
  private tread(v: View, st: ActorState, dt: number, own: boolean): void {
    if (st.speed > 0.6 && st.act !== 'dodge' && v.kind !== 'voice') { v.step += st.speed * dt; const stride = v.kind === 'hound' ? 0.8 : 0.72 + st.speed * 0.16; if (v.step > stride && v.kind !== 'warden') { v.step = 0; if (!own && Math.hypot(st.x - this.s.view.x, st.z - this.s.view.z) > 26) return; const hard = this.stage.map.isSanctuary(st.x, st.z) || (this.stage.map.terrain.road.nearest(st.x, st.z)?.d ?? 9) < 2.4; this.audio?.play(hard ? 'step_stone' : 'step_earth', st.x, st.y, st.z, (own ? 0.34 : 0.5) * clamp(st.speed / 4, 0.25, 1) * (st.crouch || st.act === 'crouch' ? 0.35 : 1), own ? 12 : 24, v.kind === 'hound' ? 1.25 : 1); } }
  }
  private keys(): void {
    const { input: i, s, hud } = this;
    if (hud.open) { if (i.hit('close')) hud.close(); else if (i.hit('fwd')) hud.step(-1); else if (i.hit('back')) hud.step(1); }
    if (i.hit('journal')) { if (hud.open) hud.close(); else { document.exitPointerLock?.(); i.enabled = false; hud.journal(s.lore, () => s.snap!.self, s.snap!.quest, () => s.snap!.party.filter((p) => { const r = s.remotes.get(p.id); return r && !p.down && Math.hypot(r.pose.x - s.view.x, r.pose.z - s.view.z) < 4; }).map((p) => ({ id: p.id, name: p.name }))); } }
    if (i.hit('debug')) { this.debug = !this.debug; hud.dbg.classList.toggle('hidden', !this.debug); }
    if (!i.enabled) return;
    if (i.hit('interact') && this.target) { const id = this.target.id; s.net.send({ t: 'interact', id }); }
    if (i.hit('lantern')) s.net.send({ t: 'lantern' }); if (i.hit('camp')) s.net.send({ t: 'camp' });
    if (i.hit('cook') && s.snap!.self.hp > 0) { if (s.snap!.self.cls !== 'cook') hud.toast('You would only burn it. That is work for a cook.'); else { document.exitPointerLock?.(); i.enabled = false; hud.cookery(() => s.snap!.self, () => [...s.remotes.values()].some(({ state: e }) => e.k === 'fire' && (e.l ?? 0) > 0 && Math.hypot(e.x - s.view.x, e.z - s.view.z) < 3.5)); } }
    if (i.hit('swap')) { const w = s.snap!.self.weapons, n = w[(w.indexOf(s.snap!.self.weapon) + 1) % w.length]; s.net.send({ t: 'equip', weapon: n }); }
    BELT.slice(0, 10).forEach((item, k) => { if (this.input.hit(`slot${k}`)) s.net.send({ t: 'use', item }); });
  }
  /** A little moonlight always finds the player, so that they and whatever is upon them can be read against the dark. */
  private readonly moon: LightSource;
  private turn = Math.PI / 4; private readonly eye = new THREE.Vector3();
  private camera(dt: number): void {
    const { view } = this.s, e = this.eye; this.view += (this.turn - this.view) * (1 - Math.exp(-dt * 7)); this.shake = Math.max(0, this.shake - dt * 1.6);
    // The view leads a little towards the aim, so that more is seen of what lies ahead.
    const lead = this.touching ? 0 : 1.6, tx = view.x + Math.sin(this.yaw) * lead * Math.min(1, Math.hypot(this.input.px, this.input.py)), tz = view.z + Math.cos(this.yaw) * lead * Math.min(1, Math.hypot(this.input.px, this.input.py));
    if (e.distanceToSquared(this.v.set(tx, view.y, tz)) > 400) e.copy(this.v); else e.lerp(this.v, 1 - Math.exp(-dt * 9));
    const back = 1.6, m = this.moon; m.x = view.x - Math.sin(this.view) * back; m.z = view.z - Math.cos(this.view) * back; m.y = view.y + 3.4; m.intensity = 15 * this.stage.night; m.on = m.intensity > 0.5;
    placeOverhead(this.stage.renderer.camera, e, this.view, this.dist, this.shake ** 2 * 0.5);
  }
}
BELT.slice(0, 10).forEach((_, k) => { BINDS[`slot${k}`] = [`Digit${(k + 1) % 10}`]; });
const d2 = (dx: number, dz: number, yaw: number): boolean => dx * Math.sin(yaw) + dz * Math.cos(yaw) > 0;
function promptFor(e: EntityState): string { return e.k === 'npc' ? `Speak with ${e.n}` : e.k === 'clue' ? `Read: ${CLUES[e.n!].title}` : e.k === 'gather' ? `Gather ${ITEMS[e.n as ItemId].name.toLowerCase()}` : e.k === 'fire' ? 'Feed the fire' : `Help ${e.n} up`; }
export { GATE, SOUNDS };
