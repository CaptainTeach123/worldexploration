export type Preset = 'low' | 'medium' | 'high' | 'ultra';
export interface Quality {
  /** Largest texture side kept in memory, draw distance for loose props, frames between shadow updates, and the frame time to aim for. */
  textureMax: number; propRadius: number; shadowEvery: number; frameMs: number;
  pixelRatio: number; samples: number; shadowMap: number; shadowRange: number; ao: boolean; bloom: boolean; shafts: boolean;
  /** Real point lights evaluated per pixel. */
  lights: number;
  /** Ground vegetation radius in metres and density multiplier. */
  grassRadius: number; grassDensity: number;
  treeRadius: number; treeDetail: number; lanternShadow: boolean;
  /** Shadow cascades and their reach in metres. One cascade uses shadowRange alone. */
  cascades: number; cascadeFar: number;
  /** Buildings within this many metres use their full mesh. */
  buildingDetail: number;
  /** Marching steps for volumetric mist. Zero paints mist on surfaces instead. */
  volumeSteps: number;
  /** Depth in paving, and fine second-scale relief. */
  parallax: boolean; detail: boolean;
  /** Steps of the relief march on paving, shadow edges that widen with distance, and short shadows traced on screen where things touch. */
  reliefSteps: number; softShadow: boolean; contact: boolean;
  /** Screen-space reflections in wet ground. */
  reflect: boolean; smaa: boolean; sharpen: number;
}
export const QUALITY: Record<Preset, Quality> = {
  low: { textureMax: 768, propRadius: 70, shadowEvery: 3, frameMs: 25, pixelRatio: 0.7, samples: 0, shadowMap: 1024, shadowRange: 34, ao: false, bloom: true, shafts: false, lights: 4, grassRadius: 16, grassDensity: 0.35, treeRadius: 150, treeDetail: 20, lanternShadow: false, cascades: 1, cascadeFar: 0, buildingDetail: 40, volumeSteps: 0, parallax: false, detail: false, reliefSteps: 0, softShadow: false, contact: false, reflect: false, smaa: false, sharpen: 0 },
  medium: { textureMax: 1024, propRadius: 110, shadowEvery: 2, frameMs: 20, pixelRatio: 1, samples: 0, shadowMap: 2048, shadowRange: 44, ao: false, bloom: true, shafts: true, lights: 6, grassRadius: 24, grassDensity: 0.6, treeRadius: 210, treeDetail: 34, lanternShadow: false, cascades: 1, cascadeFar: 0, buildingDetail: 75, volumeSteps: 9, parallax: false, detail: true, reliefSteps: 0, softShadow: false, contact: false, reflect: false, smaa: false, sharpen: 0.35 },
  high: { textureMax: 2048, propRadius: 170, shadowEvery: 1, frameMs: 16.7, pixelRatio: 1, samples: 4, shadowMap: 2048, shadowRange: 52, ao: true, bloom: true, shafts: true, lights: 8, grassRadius: 34, grassDensity: 1, treeRadius: 270, treeDetail: 48, lanternShadow: false, cascades: 2, cascadeFar: 120, buildingDetail: 105, volumeSteps: 14, parallax: true, detail: true, reliefSteps: 14, softShadow: true, contact: true, reflect: true, smaa: true, sharpen: 0.5 },
  ultra: { textureMax: 2048, propRadius: 260, shadowEvery: 1, frameMs: 16.7, pixelRatio: 1.5, samples: 4, shadowMap: 4096, shadowRange: 64, ao: true, bloom: true, shafts: true, lights: 12, grassRadius: 44, grassDensity: 1.4, treeRadius: 330, treeDetail: 64, lanternShadow: true, cascades: 3, cascadeFar: 220, buildingDetail: 170, volumeSteps: 24, parallax: true, detail: true, reliefSteps: 24, softShadow: true, contact: true, reflect: true, smaa: true, sharpen: 0.5 },
};

/** Lowers render resolution while the frame budget is missed, and restores it slowly. */
export class DynamicResolution {
  scale = 1;
  private ema = 16;
  private hold = 0;
  constructor(private readonly budgetMs = 16.7, private readonly min = 0.6) {}
  /** Returns true when the scale has changed. */
  update(frameMs: number): boolean {
    this.ema += (Math.min(frameMs, 100) - this.ema) * 0.05;
    if (this.hold-- > 0) return false;
    const old = this.scale;
    if (this.ema > this.budgetMs * 1.18) this.scale = Math.max(this.min, this.scale - 0.1);
    else if (this.ema < this.budgetMs * 0.8 && this.scale < 1) this.scale = Math.min(1, this.scale + 0.1);
    if (old === this.scale) return false;
    // Each change reallocates every render target, which is a visible hitch. Change seldom, and never to and fro.
    this.hold = this.scale < old ? 120 : 600;
    return true;
  }
}
