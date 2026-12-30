/**
 * Web Audio engine: positional one-shots, looping beds, synthesised wind and a shared reverb.
 * Occlusion is a low-pass filter whose cutoff the caller derives from geometry.
 */
export class AudioEngine {
  readonly ctx = new AudioContext();
  private readonly master = this.ctx.createGain();
  private readonly dry = this.ctx.createGain();
  private readonly wet = this.ctx.createGain();
  private readonly buffers = new Map<string, AudioBuffer>();
  private readonly beds = new Map<string, { g: GainNode; src: AudioBufferSourceNode }>();
  private readonly loops = new Map<string, { g: GainNode; p: PannerNode; src: AudioBufferSourceNode }>();
  private windGain: GainNode; private windFilter: BiquadFilterNode; private droneGain: GainNode;
  /** Returns 0 for a clear path and 1 for fully occluded. */
  occlusion: (x: number, y: number, z: number) => number = () => 0;

  constructor(private readonly base: string) {
    const { ctx } = this, comp = ctx.createDynamicsCompressor(), conv = ctx.createConvolver();
    this.master.gain.value = 0.85; this.dry.connect(this.master); this.wet.connect(conv).connect(this.master); this.master.connect(comp).connect(ctx.destination); this.wet.gain.value = 0.1;
    // Stone-hall impulse: exponentially decaying noise that darkens over time.
    const n = ctx.sampleRate * 2.6, ir = ctx.createBuffer(2, n, ctx.sampleRate);
    for (let c = 0; c < 2; c++) { const d = ir.getChannelData(c); let lp = 0; for (let i = 0; i < n; i++) { const t = i / n, k = 0.55 * (1 - t) + 0.05; lp += ((Math.random() * 2 - 1) - lp) * k; d[i] = lp * (1 - t) ** 3.2; } }
    conv.buffer = ir;
    const len = ctx.sampleRate * 6, nb = ctx.createBuffer(1, len, ctx.sampleRate), d = nb.getChannelData(0); let b = 0; for (let i = 0; i < len; i++) { b = (b + 0.02 * (Math.random() * 2 - 1)) / 1.02; d[i] = b * 3.5 * Math.min(1, i / 4000, (len - i) / 4000); }
    const ws = ctx.createBufferSource(); ws.buffer = nb; ws.loop = true; this.windFilter = ctx.createBiquadFilter(); this.windFilter.type = 'bandpass'; this.windFilter.frequency.value = 420; this.windFilter.Q.value = 0.7; this.windGain = ctx.createGain(); this.windGain.gain.value = 0;
    const lfo = ctx.createOscillator(), lg = ctx.createGain(); lfo.frequency.value = 0.09; lg.gain.value = 190; lfo.connect(lg).connect(this.windFilter.frequency); lfo.start(); ws.connect(this.windFilter).connect(this.windGain).connect(this.dry); ws.start();
    // Dread is felt more than heard: two detuned sub tones that beat slowly.
    this.droneGain = ctx.createGain(); this.droneGain.gain.value = 0; for (const f of [41, 43.3]) { const o = ctx.createOscillator(); o.frequency.value = f; o.type = 'sine'; o.connect(this.droneGain); o.start(); } this.droneGain.connect(this.dry);
  }
  async load(names: readonly string[]): Promise<void> {
    await Promise.all(names.map(async (n) => { try { const r = await fetch(`${this.base}${n}.mp3`); this.buffers.set(n, await this.ctx.decodeAudioData(await r.arrayBuffer())); } catch { console.warn(`Sound unavailable: ${n}`); } }));
  }
  private readonly lastPick = new Map<string, number>();
  /** Chooses among name, name2, name3 and so on, never the same take twice running. */
  private take(name: string): AudioBuffer | undefined {
    const all = [name, `${name}2`, `${name}3`].filter((n) => this.buffers.has(n)); if (all.length < 2) return this.buffers.get(name);
    let i = Math.floor(Math.random() * all.length); if (i === this.lastPick.get(name)) i = (i + 1) % all.length;
    this.lastPick.set(name, i); return this.buffers.get(all[i]);
  }
  resume(): void { void this.ctx.resume(); }
  set volume(v: number) { this.master.gain.setTargetAtTime(v, this.ctx.currentTime, 0.05); }

  listener(x: number, y: number, z: number, fx: number, fy: number, fz: number): void {
    const l = this.ctx.listener, t = this.ctx.currentTime;
    if (l.positionX) { l.positionX.setTargetAtTime(x, t, 0.02); l.positionY.setTargetAtTime(y, t, 0.02); l.positionZ.setTargetAtTime(z, t, 0.02); l.forwardX.setTargetAtTime(fx, t, 0.02); l.forwardY.setTargetAtTime(fy, t, 0.02); l.forwardZ.setTargetAtTime(fz, t, 0.02); } else { l.setPosition(x, y, z); l.setOrientation(fx, fy, fz, 0, 1, 0); }
  }
  private panner(x: number, y: number, z: number, reach: number): PannerNode { return new PannerNode(this.ctx, { panningModel: 'HRTF', distanceModel: 'inverse', refDistance: Math.max(1.5, reach * 0.06), maxDistance: reach, rolloffFactor: 1.1, positionX: x, positionY: y, positionZ: z }); }
  play(name: string, x: number, y: number, z: number, gain = 1, reach = 40, pitch = 1): void {
    const buf = this.take(name); if (!buf || this.ctx.state !== 'running') return;
    const s = this.ctx.createBufferSource(), g = this.ctx.createGain(), f = this.ctx.createBiquadFilter(), p = this.panner(x, y, z, reach), o = this.occlusion(x, y, z);
    s.buffer = buf; s.playbackRate.value = pitch * (0.96 + Math.random() * 0.08); g.gain.value = gain * (1 - o * 0.45); f.type = 'lowpass'; f.frequency.value = 18000 * (1 - o) + 700 * o;
    s.connect(f).connect(g).connect(p); p.connect(this.dry); p.connect(this.wet); s.start(); s.onended = () => { p.disconnect(); };
  }
  /** Fetch on first use, then play. For the many spoken lines that a session may never reach. */
  async speak(name: string, x: number, y: number, z: number, gain = 1, reach = 24): Promise<void> { if (!this.buffers.has(name)) await this.load([name]); this.play(name, x, y, z, gain, reach); }
  /** Non-positional, for interface and narration. */
  flat(name: string, gain = 1, pitch = 1): void { const buf = this.buffers.get(name); if (!buf) return; const s = this.ctx.createBufferSource(), g = this.ctx.createGain(); s.buffer = buf; s.playbackRate.value = pitch; g.gain.value = gain; s.connect(g).connect(this.dry); s.start(); }
  bed(name: string, gain: number): void {
    let b = this.beds.get(name);
    if (!b) { const buf = this.buffers.get(name); if (!buf || gain < 0.01) return; const src = this.ctx.createBufferSource(), g = this.ctx.createGain(); src.buffer = buf; src.loop = true; g.gain.value = 0; src.connect(g).connect(this.dry); src.start(0, Math.random() * buf.duration); this.beds.set(name, (b = { g, src })); }
    b.g.gain.setTargetAtTime(gain, this.ctx.currentTime, 1.2);
  }
  /** Keyed positional loops, such as campfires. A gain of zero removes one. */
  loop(key: string, name: string, x: number, y: number, z: number, gain: number, reach = 28): void {
    let l = this.loops.get(key);
    if (gain <= 0) { if (l) { l.src.stop(); l.p.disconnect(); this.loops.delete(key); } return; }
    if (!l) { const buf = this.buffers.get(name); if (!buf) return; const src = this.ctx.createBufferSource(), g = this.ctx.createGain(), p = this.panner(x, y, z, reach); src.buffer = buf; src.loop = true; src.connect(g).connect(p); p.connect(this.dry); src.start(0, Math.random() * buf.duration); this.loops.set(key, (l = { g, p, src })); }
    l.g.gain.setTargetAtTime(gain, this.ctx.currentTime, 0.2);
  }
  wind(gain: number, open: number): void { this.windGain.gain.setTargetAtTime(gain * open * 6, this.ctx.currentTime, 1); }
  dread(k: number): void { this.droneGain.gain.setTargetAtTime(k * 0.11, this.ctx.currentTime, 1.6); }
  reverb(k: number): void { this.wet.gain.setTargetAtTime(k, this.ctx.currentTime, 0.6); }
}
