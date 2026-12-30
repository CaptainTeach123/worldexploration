/** A placed object. The client turns `kind` into geometry, the server turns it into colliders. */
export interface Placement {
  kind: string;
  x: number; y: number; z: number;
  yaw: number;
  scale: number;
  seed: number;
  p?: Record<string, number>;
  /** Free-form label, such as a sign on a building. */
  tag?: string;
}
export type Collider =
  | { t: 'box'; x: number; y: number; z: number; hx: number; hy: number; hz: number; yaw: number }
  | { t: 'cyl'; x: number; y: number; z: number; r: number; hh: number };

export interface LightSpot { x: number; y: number; z: number; r: number; g: number; b: number; intensity: number; radius: number; kind: 'lamp' | 'torch' | 'candle' | 'forge' | 'window' }

export interface Poi { id: string; name: string; x: number; z: number; radius: number; /** Distance along the road in metres. */ s: number }

export const CHUNK = 64;
export const chunkKey = (cx: number, cz: number): string => `${cx},${cz}`;

/** Rotate a local offset by yaw. Local +Z is the front of every object. */
export function toWorld(ox: number, oz: number, yaw: number, lx: number, lz: number): [number, number] {
  const s = Math.sin(yaw), c = Math.cos(yaw);
  return [ox + lx * c + lz * s, oz - lx * s + lz * c];
}
