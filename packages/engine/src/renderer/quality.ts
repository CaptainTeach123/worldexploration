export type Preset = 'low' | 'medium' | 'high' | 'ultra';
export interface Quality {
  pixelRatio: number; samples: number; shadowMap: number; shadowRange: number; ao: boolean; bloom: boolean; godrays: boolean;
  /** Real point lights evaluated per pixel. */
  lights: number;
  /** Ground vegetation radius in metres and density multiplier. */
  grassRadius: number; grassDensity: number;
  treeRadius: number; treeDetail: number; lanternShadow: boolean;
}
export const QUALITY: Record<Preset, Quality> = {
  low: { pixelRatio: 0.7, samples: 0, shadowMap: 1024, shadowRange: 34, ao: false, bloom: true, godrays: false, lights: 4, grassRadius: 16, grassDensity: 0.35, treeRadius: 150, treeDetail: 20, lanternShadow: false },
  medium: { pixelRatio: 1, samples: 0, shadowMap: 2048, shadowRange: 44, ao: false, bloom: true, godrays: false, lights: 6, grassRadius: 24, grassDensity: 0.6, treeRadius: 210, treeDetail: 34, lanternShadow: false },
  high: { pixelRatio: 1, samples: 4, shadowMap: 2048, shadowRange: 52, ao: true, bloom: true, godrays: false, lights: 8, grassRadius: 34, grassDensity: 1, treeRadius: 270, treeDetail: 48, lanternShadow: false },
  ultra: { pixelRatio: 1.5, samples: 4, shadowMap: 4096, shadowRange: 64, ao: true, bloom: true, godrays: true, lights: 12, grassRadius: 44, grassDensity: 1.4, treeRadius: 330, treeDetail: 64, lanternShadow: true },
};

/** Lowers render resolution while the frame budget is missed, and restores it slowly. */
export class DynamicResolution {
  scale = 1;
  private ema = 16;
  private hold = 0;
  constructor(private readonly budgetMs = 16.7, private readonly min = 0.55) {}
  /** Returns true when the scale has changed. */
  update(frameMs: number): boolean {
    this.ema += (Math.min(frameMs, 100) - this.ema) * 0.05;
    if (this.hold-- > 0) return false;
    const old = this.scale;
    if (this.ema > this.budgetMs * 1.18) this.scale = Math.max(this.min, this.scale - 0.08);
    else if (this.ema < this.budgetMs * 1.04 && this.scale < 1) this.scale = Math.min(1, this.scale + 0.04);
    if (old === this.scale) return false;
    this.hold = 90;
    return true;
  }
}
