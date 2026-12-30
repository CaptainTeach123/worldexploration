import { clamp, fbm2, lerp, noise2, smoothstep } from '@tln/shared/math';
import { Road } from './road';

export const CITY = { x: 0, z: 0, radius: 150 };
export const RIVER_Z = -2150;

/**
 * Analytic terrain. Any height can be evaluated anywhere without loading data, which is what lets
 * the headless server and every client agree on the ground under each player.
 */
export class Terrain {
  readonly road = new Road();
  private readonly profile: Float32Array;
  readonly cityY: number;
  readonly abbeyY: number;
  readonly riverY: number;
  readonly abbey: { x: number; z: number };
  readonly bridge: { s: number; x: number; z: number; y: number; yaw: number };
  static readonly PSTEP = 4;

  constructor() {
    const { road } = this;
    const end = road.at(road.length);
    this.abbey = { x: end.x, z: end.z - 30 };
    const n = Math.ceil(road.length / Terrain.PSTEP) + 1;
    const raw = new Float32Array(n);
    for (let i = 0; i < n; i++) { const p = road.at(i * Terrain.PSTEP); raw[i] = this.wild(p.x, p.z); }
    this.cityY = 24;
    const out = new Float32Array(n), W = 34;
    for (let i = 0; i < n; i++) {
      let sum = 0, w = 0;
      for (let k = -W; k <= W; k += 2) { const j = clamp(i + k, 0, n - 1), g = Math.exp(-((k / 16) ** 2)); sum += raw[j] * g; w += g; }
      out[i] = sum / w;
    }
    this.abbeyY = 118;
    let bs = 0, bd = Infinity;
    for (const p of road.pts) { const d = Math.abs(p.z - this.riverLine(p.x)); if (d < bd) { bd = d; bs = p.s; } }
    const L = road.length;
    const bridgeY = out[Math.round(bs / Terrain.PSTEP)];
    for (let i = 0; i < n; i++) {
      const s = i * Terrain.PSTEP;
      out[i] = lerp(this.cityY, out[i], smoothstep(130, 420, s));
      out[i] = lerp(bridgeY, out[i], smoothstep(24, 110, Math.abs(s - bs)));
      out[i] = lerp(out[i], this.abbeyY, smoothstep(L - 760, L - 40, s));
    }
    this.profile = out;
    this.riverY = bridgeY - 5.2;
    const b = road.at(bs);
    this.bridge = { s: bs, x: b.x, z: b.z, y: bridgeY, yaw: Math.atan2(b.dx, b.dz) };
  }

  riverLine(x: number): number {
    return RIVER_Z + 46 * Math.sin(x / 170 + 0.6) + 26 * Math.sin(x / 61);
  }
  riverDist(x: number, z: number): number { return Math.abs(z - this.riverLine(x)) * 0.92; }

  /** Untouched land before roads and settlements. */
  private wild(x: number, z: number): number {
    let h = 14 + fbm2(x / 380, z / 380, 3, 11) * 44 + (fbm2(x / 74, z / 74, 3, 23) - 0.5) * 11;
    const side = smoothstep(420, 1100, Math.abs(x)), north = smoothstep(-3700, -5000, z);
    const ridge = 1 - Math.abs(noise2(x / 210, z / 210, 5) * 2 - 1);
    h += (side * 150 + north * 90) * (0.35 + 0.9 * ridge * ridge);
    return h;
  }

  roadY(s: number): number {
    const f = clamp(s / Terrain.PSTEP, 0, this.profile.length - 1.001), i = Math.floor(f);
    return lerp(this.profile[i], this.profile[i + 1], f - i);
  }

  height(x: number, z: number): number {
    const dc = Math.hypot(x - CITY.x, z - CITY.z);
    if (dc < CITY.radius - 12) return this.cityY;
    let h = this.wild(x, z);

    // The crag of Saint Veyr: a plateau with cliffs, reached by the road along a spine.
    const da = Math.hypot(x - this.abbey.x, (z - this.abbey.z) * 0.9);
    if (da < 420) {
      const rough = ((noise2(x / 21, z / 21, 71) - 0.5) * 26 + (noise2(x / 7, z / 7, 72) - 0.5) * 9) * smoothstep(52, 80, da);
      h = lerp(h, this.abbeyY - 78 + (h - 40) * 0.25, smoothstep(420, 180, da));
      h = lerp(h, this.abbeyY + rough * 0.4, smoothstep(88 + rough, 62 + rough * 0.4, da));
    }
    const rh = this.road.nearest(x, z);
    if (rh) {
      const y = this.roadY(rh.s);
      const nearCrag = smoothstep(this.road.length - 620, this.road.length - 300, rh.s);
      const outer = lerp(56, 30, nearCrag);
      // Slightly sunken track with raised verges.
      const bank = 0.45 * smoothstep(3, 6.5, rh.d) * (1 - smoothstep(9, 22, rh.d));
      h = lerp(y + bank, h, smoothstep(5, outer, rh.d));
    }
    const rd = this.riverDist(x, z);
    if (rd < 60) {
      const bank = lerp(Math.max(h, this.riverY + 1.2), h, smoothstep(26, 60, rd));
      h = lerp(this.riverY - 1.9, bank, smoothstep(5, 19, rd));
    }
    if (dc < CITY.radius + 60) h = lerp(this.cityY, h, smoothstep(CITY.radius - 12, CITY.radius + 60, dc));
    return h;
  }

  slope(x: number, z: number): number {
    const e = 1.5;
    return Math.hypot(this.height(x + e, z) - this.height(x - e, z), this.height(x, z + e) - this.height(x, z - e)) / (2 * e);
  }
}
