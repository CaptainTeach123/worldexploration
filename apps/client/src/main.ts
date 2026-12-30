import { AudioEngine } from '@nocturne/engine/audio/audioEngine';
import { FixedLoop } from '@nocturne/engine/core/loop';
import { loopbackPair, webSocketTransport, type Transport } from '@nocturne/engine/networking/transport';
import { initPhysics } from '@nocturne/engine/physics/physics';
import type { Preset } from '@nocturne/engine/renderer/quality';
import { KeyValueStore } from '@nocturne/engine/save/idb';
import { DEFAULT_CYCLE, SIM } from '@tln/shared/config';
import type { ClientMsg, ServerMsg } from '@tln/shared/protocol';
import { GameServer, type CharacterSave, type ServerTransport, type WorldSave } from '@tln/game/sim/gameServer';
import { WorldMap, type SceneFile } from '@tln/game/world/worldMap';
import { Cast } from './characters/cast';
import { Game, SOUNDS } from './game';
import { Session } from './session';
import { compose, shots, type Shot } from './showcase';
import { el } from './ui/hud';
import { Stage } from './view/stage';

/** Builds for hosts that block sockets leave out the multiplayer menu. Set VITE_SOLO=1. */
const SOLO = import.meta.env.VITE_SOLO === '1';
const q = new URLSearchParams(location.search), canvas = document.getElementById('view') as HTMLCanvasElement, ui = document.getElementById('ui')!;
const scene = (await fetch('assets/scenes/world.json').then((r) => (r.ok ? r.json() : undefined)).catch(() => undefined)) as SceneFile | undefined;
const map = new WorldMap(scene), store = new KeyValueStore('the-long-night'), touch = q.has('touch') || matchMedia('(pointer: coarse)').matches;
const recall = (k: string): string | null => { try { return localStorage.getItem(k); } catch { return null; } }, remember = (k: string, v: string): void => { try { localStorage.setItem(k, v); } catch { /* storage may be blocked */ } };
const preset = ((q.get('q') ?? recall('tln.quality')) as Preset | null) ?? (touch ? 'low' : 'high');

async function makeStage(): Promise<{ stage: Stage; cast: Cast }> {
  const stage = new Stage(canvas, map, preset, { webgl: q.has('webgl') }), cast = new Cast(stage.assets, stage.lib);
  stage.assets.onProgress = (d, t) => { progress(d / t); };
  await stage.renderer.init(); stage.renderer.setSize(innerWidth, innerHeight);
  await Promise.all([stage.init(), cast.load(), initPhysics()]);
  addEventListener('resize', () => stage.renderer.setSize(innerWidth, innerHeight));
  return { stage, cast };
}
let progress: (k: number) => void = () => {};

/** Solo play runs the real server in this page, over an in-process transport. */
async function soloServer(cycle: typeof DEFAULT_CYCLE): Promise<{ net: Transport<ClientMsg, ServerMsg>; pump(now: number): void; server: GameServer }> {
  const server = new GameServer(map, { dev: q.has('dev'), cycle, seed: Date.now() & 0xffff, persistence: q.has('fresh') ? undefined : {
    loadCharacter: async (t) => (await store.get<CharacterSave>(`c:${t}`)) ?? null, saveCharacter: (t, c) => { void store.set(`c:${t}`, structuredClone(c)); }, loadWorld: async () => (await store.get<WorldSave>('world')) ?? null, saveWorld: (w) => { void store.set('world', w); },
  } });
  await server.restore();
  const [a, b] = loopbackPair<ClientMsg, ServerMsg>(Number(q.get('lag') ?? 0)); server.connect(b as ServerTransport);
  const loop = new FixedLoop(SIM.dt, () => server.tick());
  addEventListener('pagehide', () => server.saveAll()); document.addEventListener('visibilitychange', () => { if (document.hidden) server.saveAll(); });
  return { net: a, pump: (n) => { loop.advance(n); }, server };
}

async function play(stage: Stage, cast: Cast, audio: AudioEngine | null, name: string, address: string | null): Promise<Game> {
  let net: Transport<ClientMsg, ServerMsg>, pump: (n: number) => void = () => {}, server: GameServer | null = null;
  const c = q.get('cycle')?.split(',').map(Number), cycle = c?.length === 3 ? { daylight: c[0] * 60, twilight: c[1] * 60, night: c[2] * 60 } : DEFAULT_CYCLE;
  if (address) net = await webSocketTransport(address); else { const s = await soloServer(cycle); net = s.net; pump = s.pump; server = s.server; }
  const key = address ? `tln.token.${address}` : 'tln.token.solo', session = new Session(net, map);
  await new Promise<void>((ok, no) => { session.events.on('joined', ({ token }) => { remember(key, token); ok(); }); session.events.on('refused', (w) => no(new Error(w))); session.join(name, q.has('fresh') ? undefined : recall(key) ?? undefined); setTimeout(() => no(new Error('The server did not answer.')), 8000); });
  const game = new Game(stage, cast, session, ui, canvas, { audio, touch, adaptive: !q.has('fixedres') });
  // Multiplayer reconnects by itself and resumes the same character.
  if (address) session.events.on('closed', () => { game.hud.toast('Connection lost. Reconnecting…'); let n = 0; const again = (): void => { webSocketTransport<ClientMsg, ServerMsg>(address).then((t) => { Object.assign(net, { send: t.send, close: t.close }); t.onMessage = net.onMessage; t.onClose = net.onClose; session.join(name, recall(key) ?? undefined); game.hud.toast('Reconnected.'); }).catch(() => { if (n++ < 20) setTimeout(again, 1500); else game.hud.toast('The server is gone. Reload to try again.'); }); }; setTimeout(again, 800); });
  const frame = (t: number): void => { requestAnimationFrame(frame); pump(t); game.tick(t); };
  requestAnimationFrame(frame);
  Object.assign(window, { __game: game, __server: server, __session: session });
  return game;
}

if (q.has('shots')) {
  const { stage, cast } = await makeStage(), table = shots(map);
  Object.assign(window, { __stage: stage, __cast: cast, __shots: Object.keys(table), __compose: (n: string | Shot) => compose(stage, cast, typeof n === 'string' ? table[n] : n), __info: () => ({ backend: stage.renderer.backend, ...stage.renderer.three.info.render, mem: stage.renderer.three.info.memory, flora: stage.world.flora.counts() }), __ready: true });
} else if (q.has('auto')) {
  const { stage, cast } = await makeStage(); await import('./ui/style.css'); await play(stage, cast, null, q.get('auto') || 'Traveller', q.get('server'));
} else await title();

async function title(): Promise<void> {
  const name = el('input'), addr = el('input'), qual = el('select'), solo = el('button', 'go', 'Walk alone'), join = el('button', 'go', 'Join a company'), note = el('p', 'note'), field = (t: string, i: HTMLElement): HTMLElement => el('label', '', el('span', '', t), i);
  name.value = recall('tln.name') ?? ''; name.placeholder = 'Traveller'; name.maxLength = 20; addr.value = recall('tln.server') ?? ''; addr.placeholder = 'ws://localhost:8787'; addr.autocapitalize = 'off'; addr.spellcheck = false;
  for (const p of ['low', 'medium', 'high', 'ultra']) { const o = el('option', '', p[0].toUpperCase() + p.slice(1)); o.value = p; o.selected = p === preset; qual.append(o); }
  qual.onchange = () => { remember('tln.quality', qual.value); location.reload(); };
  const box = el('div', 'screen', el('h1', '', 'The Long Night'), el('p', 'ask', 'Where will you be when the sun sets?'), el('div', 'menu', field('Name', name), ...(SOLO ? [] : [field('Server', addr)]), field('Detail', qual), solo, ...(SOLO ? [] : [join])), note);
  ui.append(box); solo.disabled = join.disabled = true; note.textContent = 'Lighting the lamps…';
  progress = (k) => { note.textContent = `Lighting the lamps… ${Math.round(k * 100)}%`; };
  try {
    const { stage, cast } = await makeStage();
    await compose(stage, cast, shots(map).street_night, 1);
    let live = true; const t0 = performance.now(), c = stage.renderer.camera, p0 = c.position.clone(), sky = { t: 0.82, duskAt: 0.555, nightAt: 0.667, weather: 'mist' as const, wet: 0.8, gate: false };
    const drift = (t: number): void => { if (!live) return; requestAnimationFrame(drift); const k = (t - t0) / 1000; c.position.set(p0.x + Math.sin(k * 0.13) * 0.35, p0.y + Math.sin(k * 0.21) * 0.06, p0.z + Math.min(k * 0.12, 22)); stage.update(sky, c.position.clone().setZ(c.position.z + 10), 1 / 60); stage.render(); };
    requestAnimationFrame(drift);
    solo.disabled = join.disabled = false; progress = () => {};
    note.textContent = touch ? 'Left thumb walks. Right thumb looks. Headphones help.' : 'WASD to walk, mouse to look, left button strikes, right button guards. F lights the lantern, B builds a fire, E speaks and gathers, Tab opens the journal.';
    const begin = async (address: string | null): Promise<void> => {
      solo.disabled = join.disabled = true; note.className = 'note'; note.textContent = address ? 'Knocking…' : 'Opening the gate…';
      const who = name.value.trim() || 'Traveller'; remember('tln.name', who); if (address) remember('tln.server', address);
      const audio = new AudioEngine('assets/audio/'); audio.resume(); const sounds = audio.load(SOUNDS);
      try { const g = await play(stage, cast, audio, who, address); live = false; box.remove(); if (!touch) g.input.lock(); void sounds.then(() => audio.flat('narration', 0.9)); } catch (e) { solo.disabled = join.disabled = false; note.className = 'note err'; note.textContent = e instanceof Error ? e.message : String(e); }
    };
    solo.onclick = () => void begin(null); join.onclick = () => void begin(addr.value.trim() || addr.placeholder);
    Object.assign(window, { __ready: true });
  } catch (e) { note.className = 'note err'; note.textContent = `The game could not start on this device. ${e instanceof Error ? e.message : ''}`; console.error(e); }
}
