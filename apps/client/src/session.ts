import { FixedLoop } from '@nocturne/engine/core/loop';
import { Emitter } from '@nocturne/engine/core/events';
import { PoseBuffer, type Pose } from '@nocturne/engine/networking/interpolation';
import { Predictor } from '@nocturne/engine/networking/prediction';
import type { Transport } from '@nocturne/engine/networking/transport';
import { SIM } from '@tln/shared/config';
import { damp, lerp, wrapAngle } from '@tln/shared/math';
import { PROTOCOL_VERSION, type ClassId, type ClientMsg, type EntityState, type GameEvent, type InputCmd, type SelfState, type ServerMsg } from '@tln/shared/protocol';
import { CollisionWorld } from '@tln/game/sim/collision';
import { copyBody, stepBody, type Body, type MoveFn } from '@tln/game/sim/movement';
import type { WorldMap } from '@tln/game/world/worldMap';

export type Snapshot = Extract<ServerMsg, { t: 'snap' }>;
export interface Remote { state: EntityState; buf: PoseBuffer; pose: Pose; seen: number; /** Local time at which the current act began. */ actStart: number }

const bodyOf = (s: SelfState): Body => ({ x: s.x, y: s.y, z: s.z, vx: s.vx, vy: s.vy, vz: s.vz, st: s.st, stDelay: s.stDelay, act: s.act, actT: s.actT, dirX: s.dirX, dirZ: s.dirZ, yaw: s.yaw, grounded: s.grounded, prevBtn: s.prevBtn, weapon: s.weapon, cls: s.cls, hungry: s.hungry });

/** True when the server agrees with the prediction, so that nothing needs replaying. */
const sameBody = (a: Body, b: Body): boolean => { for (const k of Object.keys(b) as (keyof Body)[]) { const x = a[k], y = b[k]; if (typeof x === 'number' && typeof y === 'number' ? Math.abs(x - y) > 1e-3 : x !== y) return false; } return true; };

/** One connection to a game: prediction for the local player and interpolation for everyone else. */
export class Session {
  readonly events = new Emitter<{ game: GameEvent; joined: { token: string }; closed: string; refused: string }>();
  readonly remotes = new Map<number, Remote>();
  readonly col: CollisionWorld;
  id = 0; snap: Snapshot | null = null; lore: Record<string, number[]> = {}; cycle = { daylight: 1500, twilight: 300, night: 900 };
  ping = 0; bytesIn = 0; error = 0;
  /** Smoothed position for rendering. */
  readonly view: Pose = { x: 0, y: 0, z: 0, yaw: 0 };
  private pred: Predictor<Body, InputCmd> | null = null;
  private prev: Body | null = null;
  private readonly off = { x: 0, y: 0, z: 0 };
  private seq = 0; private gate = true; private clockOff = Infinity; private yaw = 0;
  private readonly move: MoveFn;
  private readonly loop: FixedLoop;
  private input: () => { mx: number; mz: number; yaw: number; btn: number } = () => ({ mx: 0, mz: 0, yaw: 0, btn: 0 });

  constructor(readonly net: Transport<ClientMsg, ServerMsg>, readonly map: WorldMap) {
    this.col = new CollisionWorld(map, 90); this.move = this.col.mover().move;
    this.loop = new FixedLoop(SIM.dt, () => this.step());
    net.onMessage = (m) => this.receive(m); net.onClose = (why) => this.events.emit('closed', why);
  }
  join(name: string, token?: string, cls?: ClassId): void { this.net.send({ t: 'join', v: PROTOCOL_VERSION, name, token, cls }); }
  set controls(f: Session['input']) { this.input = f; }
  get body(): Body | null { return this.pred?.state ?? null; }

  private receive(m: ServerMsg): void {
    if (m.t === 'welcome') { this.id = m.id; this.lore = m.lore; this.cycle = m.cycle; this.seq = 0; this.pred = null; this.events.emit('joined', { token: m.token }); } else if (m.t === 'refused') this.events.emit('refused', m.why);
    else if (m.t === 'events') for (const e of m.ev) { if (e.e === 'lore') (this.lore[e.entry] ??= []).push(e.line); this.events.emit('game', e); } else if (m.t === 'pong') this.ping = lerp(this.ping || performance.now() - m.c, performance.now() - m.c, 0.2);
    else if (m.t === 'snap') this.onSnap(m);
  }
  private onSnap(m: Snapshot): void {
    this.snap = m;
    const now = performance.now(); this.clockOff = Math.min(this.clockOff + 0.05, now - m.time);
    if (m.world.gate !== this.gate) { this.gate = m.world.gate; this.col.setGate(m.world.gate); }
    const auth = bodyOf(m.self);
    if (!this.pred) { this.col.update([auth]); this.pred = new Predictor(auth, (b, c) => stepBody(b, c, this.move), copyBody, sameBody); this.prev = copyBody(auth); this.off.x = this.off.y = this.off.z = 0; } else if (m.self.hp <= 0) { this.pred.pending.length = 0; this.pred.state = auth; this.prev = copyBody(auth); } else {
      if (Math.hypot(auth.x - this.pred.state.x, auth.z - this.pred.state.z) > 12) this.col.update([auth]);
      const before = this.pred.reconcile(auth, m.self.ack), after = this.pred.state, dx = before.x - after.x, dy = before.y - after.y, dz = before.z - after.z, d = Math.hypot(dx, dy, dz);
      this.error = d;
      if (d > 0.001) this.pred.corrections++;
      // Hide small corrections and accept large ones, such as teleports.
      if (d < 3) { this.off.x += dx; this.off.y += dy; this.off.z += dz; } else { this.off.x = this.off.y = this.off.z = 0; this.prev = copyBody(after); }
    }
    for (const e of m.ents) {
      let r = this.remotes.get(e.id);
      if (!r) this.remotes.set(e.id, (r = { state: e, buf: new PoseBuffer(), pose: { x: e.x, y: e.y, z: e.z, yaw: e.yaw }, seen: 0, actStart: 0 }));
      if (r.state.a !== e.a || r.seen === 0 || e.at < now / 1000 - r.actStart - 0.35) r.actStart = now / 1000 - e.at;
      r.state = e; r.seen = m.tick; r.buf.push(m.time, e);
    }
    for (const [id, r] of this.remotes) if (r.seen !== m.tick) this.remotes.delete(id);
  }
  private step(): void {
    if (!this.pred || !this.snap || this.snap.self.hp <= 0) return;
    const i = this.input(), c: InputCmd = { seq: ++this.seq, mx: +i.mx.toFixed(3), mz: +i.mz.toFixed(3), yaw: +wrapAngle(i.yaw).toFixed(3), btn: i.btn };
    Object.assign(this.prev!, this.pred.state);
    this.pred.apply(c); this.net.send({ t: 'input', cmds: [c] });
  }
  update(now: number, dt: number): void {
    const a = this.loop.advance(now), p = this.pred?.state;
    if (p && this.prev) {
      this.col.update([p], 1);
      const k = Math.exp(-dt * 12); this.off.x *= k; this.off.y *= k; this.off.z *= k;
      const q = this.prev, far = Math.hypot(p.x - q.x, p.z - q.z) > 2;
      this.view.x = (far ? p.x : lerp(q.x, p.x, a)) + this.off.x; this.view.z = (far ? p.z : lerp(q.z, p.z, a)) + this.off.z; this.view.y = damp(this.view.y, (far ? p.y : lerp(q.y, p.y, a)) + this.off.y, Math.abs(this.view.y - p.y) > 2 ? 1000 : 22, dt);
      this.yaw += wrapAngle(q.yaw + wrapAngle(p.yaw - q.yaw) * a - this.yaw) * (1 - Math.exp(-dt * 24)); this.view.yaw = this.yaw;
    }
    const t = now - this.clockOff - SIM.interpolationDelayMs;
    for (const r of this.remotes.values()) r.buf.sample(t, r.pose);
  }
  pingNow(): void { this.net.send({ t: 'ping', c: performance.now() }); }
}
