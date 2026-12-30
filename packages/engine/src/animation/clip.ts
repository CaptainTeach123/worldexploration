/** Clip data and its measurement. Pure arithmetic, shared by the importer, the game and the tests. */
export interface Gait {
  /** Ground speed at which a planted foot stands still, in rest hip heights per second. */
  speed: number;
  /** Direction of that travel in the clip, in radians from straight ahead. */
  heading: number;
  /** Cycle fractions. The left foot lands at 0. */
  lOff: number; rOn: number; rOff: number;
}
export interface RawClip { n: number; fps: number; loop?: boolean; /** Three 16-bit numbers for each joint and frame. */ q: string; h: string; gait?: Gait; contact: number; apex: number }
export interface MotionFile { version: number; joints: string[]; clips: Record<string, RawClip> }
export interface JointDef { name: string; parent: number; pos: [number, number, number]; rot: [number, number, number, number] }
type V3 = [number, number, number];

/** World positions of every joint for one frame of flat local rotations. Scale-free apart from `pos`. */
export function forward(defs: readonly { parent: number; pos: ArrayLike<number> }[], q: ArrayLike<number>, qo: number, hx: number, hy: number, hz: number, P: Float32Array, R: Float32Array): void {
  for (let j = 0; j < defs.length; j++) {
    const d = defs[j], p = d.parent, x = q[qo + j * 4], y = q[qo + j * 4 + 1], z = q[qo + j * 4 + 2], w = q[qo + j * 4 + 3], o = j * 4, i = j * 3;
    if (p < 0) { P[i] = hx; P[i + 1] = hy; P[i + 2] = hz; R[o] = x; R[o + 1] = y; R[o + 2] = z; R[o + 3] = w; continue; }
    const a = p * 4, X = R[a], Y = R[a + 1], Z = R[a + 2], W = R[a + 3], vx = d.pos[0], vy = d.pos[1], vz = d.pos[2];
    const tx = 2 * (Y * vz - Z * vy), ty = 2 * (Z * vx - X * vz), tz = 2 * (X * vy - Y * vx);
    P[i] = P[p * 3] + vx + W * tx + Y * tz - Z * ty; P[i + 1] = P[p * 3 + 1] + vy + W * ty + Z * tx - X * tz; P[i + 2] = P[p * 3 + 2] + vz + W * tz + X * ty - Y * tx;
    R[o] = W * x + X * w + Y * z - Z * y; R[o + 1] = W * y - X * z + Y * w + Z * x; R[o + 2] = W * z + X * y - Y * x + Z * w; R[o + 3] = W * w - X * x - Y * y - Z * z;
  }
}
const track = (defs: readonly JointDef[], rot: Float32Array, hips: Float32Array, names: string[]): V3[][] => {
  const n = hips.length / 3, J = defs.length, P = new Float32Array(J * 3), R = new Float32Array(J * 4), H = defs[0].pos[1], out: V3[][] = names.map(() => []), at = names.map((k) => defs.findIndex((d) => d.name === k));
  for (let f = 0; f < n; f++) { forward(defs, rot, f * J * 4, hips[f * 3] * H, hips[f * 3 + 1] * H, hips[f * 3 + 2] * H, P, R); at.forEach((j, k) => out[k].push([P[j * 3] / H, P[j * 3 + 1] / H, P[j * 3 + 2] / H])); }
  return out;
};
/** Ball and ankle of each foot through a clip, in rest hip heights. */
export interface FootTrack { toe: V3[]; ankle: V3[] }
export function footTracks(defs: readonly JointDef[], rot: Float32Array, hips: Float32Array, _fps: number): { left: FootTrack; right: FootTrack } {
  const [a, b, c, d] = track(defs, rot, hips, ['LeftToeBase', 'LeftFoot', 'RightToeBase', 'RightFoot']);
  return { left: { toe: a, ankle: b }, right: { toe: c, ankle: d } };
}
/** Which frames have the foot on the ground: its ball or its heel is at the lowest height it reaches. */
export function planted(t: FootTrack, tol = 0.022): boolean[] {
  const lo = Math.min(...t.toe.map((p) => p[1])), la = Math.min(...t.ankle.map((p) => p[1]));
  const on = t.toe.map((p, i) => p[1] - lo < tol || t.ankle[i][1] - la < tol), n = on.length;
  // Fill gaps of one or two frames, and drop contacts of a single frame.
  for (let i = 1; i < n - 2; i++) if (on[i - 1] && !on[i] && (on[i + 1] || on[i + 2])) on[i] = true;
  return on;
}
/**
 * Stride speed from planted feet only. Averaging the lower foot over flight phases counts a foot that swings
 * forward, which made characters slide by metres per second.
 */
export function measureStride(left: FootTrack, right: FootTrack, fps: number, loop: boolean, whole = false, pick = 1): Gait & { start: number; cycle: number } {
  const n = left.toe.length, L = planted(left), R = planted(right), vx: number[] = [], vz: number[] = [];
  for (const [t, on] of [[left, L], [right, R]] as const) for (let f = 1; f < n; f++) if (on[f] && on[f - 1]) {
    // Whichever part of the foot is lower carries the weight.
    const lo = Math.min(...t.toe.map((p) => p[1])), la = Math.min(...t.ankle.map((p) => p[1])), s = t.toe[f][1] - lo <= t.ankle[f][1] - la ? t.toe : t.ankle;
    vx.push((s[f][0] - s[f - 1][0]) * fps); vz.push((s[f][2] - s[f - 1][2]) * fps);
  }
  const med = (v: number[]): number => { const s = [...v].sort((a, b) => a - b), a = Math.floor(s.length * 0.25), b = Math.max(a + 1, Math.ceil(s.length * 0.75)); return s.slice(a, b).reduce((p, q) => p + q, 0) / (b - a || 1); };
  const x = vx.length ? med(vx) : 0, z = vz.length ? med(vz) : 0;
  const m = loop ? n - 1 : n, on = (a: boolean[], i: number): boolean => a[((i % m) + m) % m], lands = (a: boolean[]): number[] => [...Array(m).keys()].filter((i) => on(a, i) && !on(a, i - 1) && on(a, i + 1));
  const ls = lands(L), start = whole ? 0 : (ls.length > 2 ? ls[pick] : ls[0]) ?? 0, next = whole ? m : ls.length > 1 ? ls[(ls.indexOf(start) + 1) % ls.length] : start + m, cycle = whole ? m : next > start ? next - start : next + m - start;
  let lOff = 0; while (lOff < cycle && on(L, start + lOff)) lOff++;
  let r = 0; for (let i = 0; i < cycle; i++) if (on(R, start + i) && !on(R, start + i - 1) && on(R, start + i + 1)) { r = i; break; }
  let rl = 0; while (rl < cycle && on(R, start + r + rl)) rl++;
  return { speed: Math.hypot(x, z), heading: Math.atan2(-x, -z), lOff: lOff / cycle, rOn: r / cycle, rOff: (r + rl) / cycle, start, cycle };
}
/** The moment at which the right hand moves fastest, and the moment before it at which the hand is furthest wound up. */
export function contactTime(defs: readonly JointDef[], rot: Float32Array, hips: Float32Array, fps: number): { contact: number; apex: number } {
  const [h] = track(defs, rot, hips, ['RightHand']); let best = 0, c = 0; const v = h.map((p, i) => (i ? Math.hypot(p[0] - h[i - 1][0], p[1] - h[i - 1][1], p[2] - h[i - 1][2]) : 0));
  v.forEach((s, i) => { if (s > best) { best = s; c = i; } });
  let a = c; while (a > 1 && v[a] > best * 0.22) a--;
  return { contact: c / fps, apex: a / fps };
}

const b64 = (a: Int16Array): string => Buffer.from(a.buffer, a.byteOffset, a.byteLength).toString('base64');
const r4 = (v: number): number => Math.round(v * 1e4) / 1e4;
/** Largest component dropped, and its index kept in the low bits of the first two numbers. */
export function encodeClip(rot: Float32Array, hips: Float32Array, J: number, from: number, fps: number, loop: boolean, gait: Gait | null, t: { contact: number; apex: number }): RawClip {
  const n0 = hips.length / 3, n = Math.max(2, Math.round(((n0 - 1) * fps) / from) + 1), q = new Int16Array(n * J * 3), h = new Int16Array(n * 3);
  for (let i = 0; i < n; i++) {
    const x = (i * (n0 - 1)) / (n - 1), f = Math.min(n0 - 2, Math.floor(x)), k = x - f;
    for (let c = 0; c < 3; c++) h[i * 3 + c] = Math.round((hips[f * 3 + c] * (1 - k) + hips[f * 3 + 3 + c] * k) * 8192);
    for (let j = 0; j < J; j++) {
      const a = (f * J + j) * 4, b = a + J * 4, v = [0, 1, 2, 3].map((c) => rot[a + c]), w = [0, 1, 2, 3].map((c) => rot[b + c]), s = v.reduce((p, z, c) => p + z * w[c], 0) < 0 ? -1 : 1, o = v.map((z, c) => z * (1 - k) + w[c] * s * k), l = Math.hypot(...o);
      let m = 0; for (let c = 1; c < 4; c++) if (Math.abs(o[c]) > Math.abs(o[m])) m = c;
      const g = o[m] < 0 ? -1 / l : 1 / l; let z = 0;
      for (let c = 0; c < 4; c++) if (c !== m) { let e = Math.round((o[c] * g / Math.SQRT1_2) * 32766); if (z < 2) e = (e & ~1) | ((m >> z) & 1); q[(i * J + j) * 3 + z++] = Math.max(-32768, Math.min(32767, e)); }
    }
  }
  return { n, fps: ((n - 1) * from) / (n0 - 1), ...(loop ? { loop } : {}), q: b64(q), h: b64(h), ...(gait ? { gait: { speed: r4(gait.speed), heading: r4(gait.heading), lOff: r4(gait.lOff), rOn: r4(gait.rOn), rOff: r4(gait.rOff) } } : {}), contact: r4(t.contact), apex: r4(t.apex) };
}
const words = (s: string): Int16Array => { const b = atob(s), a = new Uint8Array(b.length); for (let i = 0; i < b.length; i++) a[i] = b.charCodeAt(i); return new Int16Array(a.buffer); };
export function decodeClip(r: RawClip, J: number): { rot: Float32Array; hips: Float32Array } {
  const q = words(r.q), h = words(r.h), rot = new Float32Array(r.n * J * 4), hips = new Float32Array(h.length);
  for (let i = 0; i < h.length; i++) hips[i] = h[i] / 8192;
  for (let i = 0; i < r.n * J; i++) {
    const a = q[i * 3], b = q[i * 3 + 1], m = (a & 1) | ((b & 1) << 1); let z = 0, s = 0;
    for (let c = 0; c < 4; c++) if (c !== m) { const v = (q[i * 3 + z++] / 32766) * Math.SQRT1_2; rot[i * 4 + c] = v; s += v * v; }
    rot[i * 4 + m] = Math.sqrt(Math.max(0, 1 - s));
  }
  return { rot, hips };
}
