import * as THREE from 'three/webgpu';
import { noise2 } from '@tln/shared/math';

export type V3 = readonly [number, number, number];
export type V2 = readonly [number, number];

class Buf { p: number[] = []; n: number[] = []; u: number[] = []; c: number[] = []; s: number[] = []; i: number[] = []; }

/** World size of one texture repeat, in metres, for each material key. */
export type TileTable = Record<string, number>;

/**
 * Accumulates geometry for many materials under a transform stack. UVs are generated in metres from
 * local coordinates, so masonry keeps a constant scale on every part of a building.
 */
export class MeshBuilder {
  private readonly bufs = new Map<string, Buf>();
  private b!: Buf;
  private tile = 1;
  private m = new THREE.Matrix4();
  private readonly stack: THREE.Matrix4[] = [];
  private col: [number, number, number] = [1, 1, 1];
  private readonly tmp = new THREE.Matrix4();
  private readonly v = new THREE.Vector3();
  private readonly nv = new THREE.Vector3();
  private ground: number | null = null;
  /** Darkens geometry near this height, standing in for baked occlusion and splash-back grime. Set it in the frame of the whole object: parts placed by later transforms are still measured from the same ground. */
  set grimeBase(y: number | null) { this.ground = y === null ? null : this.v.set(0, y, 0).applyMatrix4(this.m).y; }
  /** Extra vertex shade from local position, for soot under eaves, streaks below sills and the like. */
  stain: ((x: number, y: number, z: number) => number) | null = null;
  /** Multiplier for the faces being written: edges are worn pale, joints are dark. */
  private k = 1;
  sway = 0;
  /** 0 for buildings seen from afar, 1 with chamfers and the sides of mouldings, 2 with every stone and peg modelled. */
  level: 0 | 1 | 2 = 2;
  get fine(): boolean { return this.level > 0; }
  get close(): boolean { return this.level > 1; }
  /** Texture offset, to hide repetition between identical parts. */
  uvShift: [number, number] = [0, 0];

  constructor(private readonly tiles: TileTable) { this.mat(Object.keys(tiles)[0]); }

  /** Named points in final coordinates, such as chimney mouths, for effects to attach to. */
  readonly marks: { name: string; x: number; y: number; z: number }[] = [];
  mark(name: string, x: number, y: number, z: number): this { this.v.set(x, y, z).applyMatrix4(this.m); this.marks.push({ name, x: this.v.x, y: this.v.y, z: this.v.z }); return this; }

  /** Set for things that must never be cut open to show the player. Their materials get a `!` after the name. */
  whole = false;
  mat(name: string, shade = 1): this { const key = this.whole ? `${name}!` : name; let b = this.bufs.get(key); if (!b) this.bufs.set(key, (b = new Buf())); this.b = b; this.tile = this.tiles[name] ?? 1; this.col = [shade, shade, shade]; return this; }
  tint(r: number, g: number, b: number): this { this.col = [r, g, b]; return this; }
  push(): this { this.stack.push(this.m.clone()); return this; }
  pop(): this { this.m = this.stack.pop()!; return this; }
  move(x: number, y: number, z: number): this { this.m.multiply(this.tmp.makeTranslation(x, y, z)); return this; }
  rotY(a: number): this { this.m.multiply(this.tmp.makeRotationY(a)); return this; }
  rotX(a: number): this { this.m.multiply(this.tmp.makeRotationX(a)); return this; }
  rotZ(a: number): this { this.m.multiply(this.tmp.makeRotationZ(a)); return this; }
  scale(x: number, y = x, z = x): this { this.m.multiply(this.tmp.makeScale(x, y, z)); return this; }
  reset(): this { this.m.identity(); return this; }

  private vert(p: V3, nn: V3, u: number, v: number): number {
    const b = this.b, k = b.p.length / 3;
    let g = this.k, green = 0;
    this.v.set(p[0], p[1], p[2]).applyMatrix4(this.m);
    if (this.ground !== null) {
      // Splash and rising damp reach an uneven height, and leave stone greener as well as darker.
      const h = this.v.y - this.ground, n = noise2(this.v.x * 0.7 + 40, this.v.z * 0.7 + this.v.y * 0.35 + 40, 7), top = 1.5 + n * 2, wall = this.nv.set(nn[0], nn[1], nn[2]).transformDirection(this.m).y ** 2;
      if (h < top) g *= 1 - 0.44 * (1 - Math.max(0, h / top) ** 0.6) * (1 - wall * 0.75);
      green = Math.max(0, 1 - Math.max(0, h) / (0.35 + n * 1.1)) * 0.2 * (1 - wall); g *= 0.86 + 0.28 * noise2(this.v.x * 0.32 + 90, this.v.y * 0.22 + this.v.z * 0.32 + 90, 11);
    }
    if (this.stain) g *= this.stain(p[0], p[1], p[2]);
    this.nv.set(nn[0], nn[1], nn[2]).transformDirection(this.m);
    b.p.push(this.v.x, this.v.y, this.v.z); b.n.push(this.nv.x, this.nv.y, this.nv.z); b.u.push(u + this.uvShift[0], v + this.uvShift[1]);
    b.c.push(this.col[0] * g * (1 - green * 0.8), this.col[1] * g, this.col[2] * g * (1 - green)); b.s.push(this.sway);
    return k;
  }
  private uvFor(p: V3, n: V3): [number, number] {
    const ax = Math.abs(n[0]), ay = Math.abs(n[1]), az = Math.abs(n[2]), t = this.tile;
    if (ay > ax && ay > az) return [p[0] / t, -p[2] / t];
    return ax > az ? [(p[2] * -Math.sign(n[0])) / t, p[1] / t] : [(p[0] * Math.sign(n[2] || 1)) / t, p[1] / t];
  }

  tri(a: V3, b: V3, c: V3): this { return this.poly([a, b, c]); }
  /** Flat convex polygon, counter-clockwise seen from the front. */
  poly(ps: V3[], uvs?: V2[]): this {
    // Summed over every edge, so that two points that coincide do not lose the face. A face with no area at all is left out, because a zero normal turns into NaN on WebGPU.
    let nx = 0, ny = 0, nz = 0;
    for (let i = 0; i < ps.length; i++) { const p = ps[i], q = ps[(i + 1) % ps.length]; nx += (p[1] - q[1]) * (p[2] + q[2]); ny += (p[2] - q[2]) * (p[0] + q[0]); nz += (p[0] - q[0]) * (p[1] + q[1]); }
    const l = Math.hypot(nx, ny, nz); if (l > 1e-9) { nx /= l; ny /= l; nz /= l; } else if (uvs) ny = 1; else return this;
    const n: V3 = [nx, ny, nz], ids = ps.map((p, i) => { const [u, v] = uvs ? uvs[i] : this.uvFor(p, n); return this.vert(p, n, u, v); });
    for (let i = 1; i < ids.length - 1; i++) this.b.i.push(ids[0], ids[i], ids[i + 1]);
    return this;
  }
  quad(a: V3, b: V3, c: V3, d: V3, uvs?: V2[]): this { return this.poly([a, b, c, d], uvs); }

  /** Box centred on x and z, resting on y. Chamfered edges catch light where `bevel` is set. */
  box(x: number, y: number, z: number, w: number, h: number, d: number, bevel = 0, skipBottom = true): this {
    const X = w / 2, Z = d / 2, y1 = y + h, e = !this.fine ? 0 : Math.min(bevel, w * 0.45, d * 0.45, h * 0.45);
    if (e <= 0) {
      this.quad([x - X, y, z + Z], [x + X, y, z + Z], [x + X, y1, z + Z], [x - X, y1, z + Z]).quad([x + X, y, z - Z], [x - X, y, z - Z], [x - X, y1, z - Z], [x + X, y1, z - Z]);
      this.quad([x + X, y, z + Z], [x + X, y, z - Z], [x + X, y1, z - Z], [x + X, y1, z + Z]).quad([x - X, y, z - Z], [x - X, y, z + Z], [x - X, y1, z + Z], [x - X, y1, z - Z]);
      this.quad([x - X, y1, z + Z], [x + X, y1, z + Z], [x + X, y1, z - Z], [x - X, y1, z - Z]);
      if (!skipBottom) this.quad([x - X, y, z - Z], [x + X, y, z - Z], [x + X, y, z + Z], [x - X, y, z + Z]);
      return this;
    }
    const xi = X - e, zi = Z - e, yi = y1 - e;
    // Sides, vertical chamfers, then the top edge.
    const ring = (yy: number, k: number): V3[] => { const a = X - k, b = Z - k; return [[x - xi, yy, z + b], [x + xi, yy, z + b], [x + a, yy, z + zi], [x + a, yy, z - zi], [x + xi, yy, z - b], [x - xi, yy, z - b], [x - a, yy, z - zi], [x - a, yy, z + zi]]; };
    const lo = ring(y, 0), mid = ring(yi, 0), top = ring(y1, e);
    for (let i = 0; i < 8; i++) { const j = (i + 1) % 8; this.k = i % 2 ? 1.22 : 1; this.quad(lo[i], lo[j], mid[j], mid[i]); if (i % 2 === 0) { this.k = 1.22; this.quad(mid[i], mid[j], top[j], top[i]); } else this.tri(mid[i], mid[j], top[i]); }
    this.k = 1;
    this.quad([x - xi, y1, z + zi], [x + xi, y1, z + zi], [x + xi, y1, z - zi], [x - xi, y1, z - zi]);
    // The chamfer leaves a slot between stacked stones, through which a missing underside would show the sky.
    if (!skipBottom || this.close) this.quad([x - X, y, z - Z], [x + X, y, z - Z], [x + X, y, z + Z], [x - X, y, z + Z]);
    return this;
  }

  /** A straight beam between two points. */
  beam(a: V3, b: V3, w: number, d = w): this {
    const dir = new THREE.Vector3(b[0] - a[0], b[1] - a[1], b[2] - a[2]), l = dir.length();
    this.push(); this.m.multiply(new THREE.Matrix4().compose(new THREE.Vector3(...a), new THREE.Quaternion().setFromUnitVectors(new THREE.Vector3(0, 1, 0), dir.normalize()), new THREE.Vector3(1, 1, 1)));
    this.box(0, 0, 0, w, l, d, 0, false);
    return this.pop();
  }

  /** Extrude an outline in the XY plane from z0 to z1. Holes get reveals, so openings have real depth. */
  extrude(outline: V2[], holes: V2[][], z0: number, z1: number, o: { back?: boolean; edges?: boolean } = {}): this {
    const P = outline.map((p) => new THREE.Vector2(p[0], p[1])), H = holes.map((h) => h.map((p) => new THREE.Vector2(p[0], p[1])));
    if (THREE.ShapeUtils.isClockWise(P)) P.reverse();
    for (const h of H) if (!THREE.ShapeUtils.isClockWise(h)) h.reverse();
    const all = [P, ...H].flat(), tris = THREE.ShapeUtils.triangulateShape(P, H), t = this.tile;
    const face = (z: number, nz: number): void => {
      const ids = all.map((p) => this.vert([p.x, p.y, z], [0, 0, nz], (p.x * nz) / t, p.y / t));
      for (const f of tris) if (nz > 0) this.b.i.push(ids[f[0]], ids[f[1]], ids[f[2]]); else this.b.i.push(ids[f[2]], ids[f[1]], ids[f[0]]);
    };
    face(z1, 1); if (o.back !== false) face(z0, -1);
    const edge = (l: THREE.Vector2[]): void => { for (let i = 0; i < l.length; i++) { const a = l[i], b = l[(i + 1) % l.length]; this.quad([a.x, a.y, z1], [a.x, a.y, z0], [b.x, b.y, z0], [b.x, b.y, z1]); } };
    if (o.edges !== false) edge(P);
    H.forEach(edge);
    return this;
  }

  /** Strip of rectangular section that follows a 2D path: arch mouldings, tracery and string courses. */
  moulding(path: V2[], width: number, z0: number, z1: number, closed = false, sides = true): this {
    // Written for strips that lie to the right of travel. The other side is the same strip travelled backwards.
    if (width > 0) return this.moulding([...path].reverse(), -width, z0, z1, closed, sides);
    const n = path.length, off: V2[] = path.map((p, i) => {
      const a = path[closed ? (i + n - 1) % n : Math.max(0, i - 1)], b = path[closed ? (i + 1) % n : Math.min(n - 1, i + 1)], dx = b[0] - a[0], dy = b[1] - a[1], l = Math.hypot(dx, dy) || 1;
      return [(-dy / l) * width, (dx / l) * width];
    });
    for (let i = 0; i < (closed ? n : n - 1); i++) {
      const j = (i + 1) % n, a = path[i], b = path[j], c: V2 = [b[0] + off[j][0], b[1] + off[j][1]], d: V2 = [a[0] + off[i][0], a[1] + off[i][1]];
      if (!this.fine) { this.quad([a[0], a[1], z1], [d[0], d[1], z1], [c[0], c[1], z1], [b[0], b[1], z1]); continue; }
      // Splayed on both arrises, as a mason would run it.
      const t = 0.26, e = Math.min(Math.abs(z1 - z0) * 0.55, Math.abs(width) * 0.34), zm = z1 - e, mix = (p: V2, q: V2, k: number): V2 => [p[0] + (q[0] - p[0]) * k, p[1] + (q[1] - p[1]) * k], ai = mix(a, d, t), di = mix(a, d, 1 - t), bi = mix(b, c, t), ci = mix(b, c, 1 - t);
      this.k = 1.1; this.quad([ai[0], ai[1], z1], [di[0], di[1], z1], [ci[0], ci[1], z1], [bi[0], bi[1], z1]); this.k = 0.92;
      this.quad([a[0], a[1], zm], [ai[0], ai[1], z1], [bi[0], bi[1], z1], [b[0], b[1], zm]).quad([di[0], di[1], z1], [d[0], d[1], zm], [c[0], c[1], zm], [ci[0], ci[1], z1]); this.k = 1; if (!sides) continue; this.k = 0.72;
      this.quad([a[0], a[1], z0], [a[0], a[1], zm], [b[0], b[1], zm], [b[0], b[1], z0]);
      this.quad([d[0], d[1], zm], [d[0], d[1], z0], [c[0], c[1], z0], [c[0], c[1], zm]); this.k = 1;
    }
    return this;
  }

  /**
   * One stone, plank or tile: a convex outline in the XY plane, counter-clockwise, with a rounded front at z1. Without `sides` the
   * edge slopes straight back to z0, which costs little and suits masonry that stands only slightly proud of its joints.
   */
  prism(ps: V2[], z0: number, z1: number, bevel: number, o: { sides?: boolean; joint?: number; round?: number } = {}): this {
    const n = ps.length, t = this.tile; let cx = 0, cy = 0; for (const p of ps) { cx += p[0] / n; cy += p[1] / n; }
    if (!this.fine) { this.poly(ps.map((p) => [p[0], p[1], z1] as const)); if (o.sides) for (let i = 0; i < n; i++) { const a = ps[i], b = ps[(i + 1) % n]; this.quad([a[0], a[1], z1], [a[0], a[1], z0], [b[0], b[1], z0], [b[0], b[1], z1]); } return this; }
    const out = ps.map((p, i): V2 => { const a = ps[(i + n - 1) % n], b = ps[(i + 1) % n], ax = p[1] - a[1], ay = a[0] - p[0], bx = b[1] - p[1], by = p[0] - b[0], la = Math.hypot(ax, ay) || 1, lb = Math.hypot(bx, by) || 1, x = ax / la + bx / lb, y = ay / la + by / lb, d = Math.max(0.5, (x * x + y * y) / 2); return [x / d, y / d]; });
    const rd = o.round ?? 0.3, ring = (z: number, inset: number, side: number, face: number, shade: number): number[] => { this.k = shade; const r = ps.map((p, i) => { const l = Math.hypot(out[i][0], out[i][1]) || 1, nx = (out[i][0] / l) * side, ny = (out[i][1] / l) * side, q = Math.hypot(nx, ny, face) || 1, x = p[0] - out[i][0] * inset, y = p[1] - out[i][1] * inset; return this.vert([x, y, z], [nx / q, ny / q, face / q], (x + z1 - z) / t, (y + (z1 - z) * 0.7) / t); }); this.k = 1; return r; };
    const band = (a: number[], b: number[]): void => { for (let i = 0; i < n; i++) { const j = (i + 1) % n; this.b.i.push(a[i], a[j], b[j], a[i], b[j], b[i]); } };
    const front = ring(z1, bevel, rd, 1, 1.05), joint = o.joint ?? 0.6;
    if (n > 8) { this.k = 1; const c = this.vert([cx, cy, z1], [0, 0, 1], cx / t, cy / t); for (let i = 0; i < n; i++) this.b.i.push(front[i], front[(i + 1) % n], c); } else for (let i = 1; i < n - 1; i++) this.b.i.push(front[0], front[i], front[i + 1]);
    if (!o.sides) { band(ring(z0, 0, 1, 0.55, joint), front); return this; }
    band(ring(z1 - bevel, 0, 1, 0.9, 1.12), front); band(ring(z0, 0, 1, 0, joint), ring(z1 - bevel, 0, 1, 0, 0.95));
    return this;
  }

  /** Run a profile of [distance to the left of travel, z] points along a 2D path with mitred corners: hoods, strings, cornices and copings. The profile runs from the near edge to the far one. */
  sweep(path: V2[], profile: V2[], closed = false): this {
    const n = path.length, off = path.map((p, i): V2 => { const a = path[closed ? (i + n - 1) % n : Math.max(0, i - 1)], b = path[closed ? (i + 1) % n : Math.min(n - 1, i + 1)], nrm = (u: V2, v: V2): V2 => { const x = v[0] - u[0], y = v[1] - u[1], l = Math.hypot(x, y); return l < 1e-6 ? [0, 0] : [-y / l, x / l]; }, q = nrm(a, p), w = nrm(p, b), x = q[0] + w[0], y = q[1] + w[1], d = Math.max(0.35, (x * x + y * y) / (q[0] || q[1] ? (w[0] || w[1] ? 2 : 1) : 1)); return [x / d, y / d]; });
    const at = (i: number, k: number): V3 => [path[i][0] + off[i][0] * profile[k][0], path[i][1] + off[i][1] * profile[k][0], profile[k][1]];
    let l = 0; const len = [0]; for (let i = 1; i <= (closed ? n : n - 1); i++) { const a = path[i - 1], b = path[i % n]; l += Math.hypot(b[0] - a[0], b[1] - a[1]); len.push(l); }
    let v = 0; for (let k = 0; k < profile.length - 1; k++) { const w = Math.hypot(profile[k + 1][0] - profile[k][0], profile[k + 1][1] - profile[k][1]); for (let i = 0; i < (closed ? n : n - 1); i++) { const j = (i + 1) % n, t = this.tile; this.quad(at(i, k), at(j, k), at(j, k + 1), at(i, k + 1), [[len[i] / t, v / t], [len[i + 1] / t, v / t], [len[i + 1] / t, (v + w) / t], [len[i] / t, (v + w) / t]]); } v += w; }
    return this;
  }
  /** Skin between two paths of equal length at different depths, such as the splay of a reveal. Shades run from the first to the second. */
  loft(a: V2[], za: number, b: V2[], zb: number, sa = 1, sb = 0.6): this {
    for (let i = 0; i < a.length - 1; i++) {
      const p: V3[] = [[a[i][0], a[i][1], za], [b[i][0], b[i][1], zb], [b[i + 1][0], b[i + 1][1], zb], [a[i + 1][0], a[i + 1][1], za]], ux = p[1][0] - p[0][0], uy = p[1][1] - p[0][1], uz = zb - za, vx = p[3][0] - p[0][0], vy = p[3][1] - p[0][1];
      const nx = -uz * vy, ny = uz * vx, nz = ux * vy - uy * vx, l = Math.hypot(nx, ny, nz) || 1, N: V3 = [nx / l, ny / l, nz / l], id = p.map((q, k) => { this.k = k === 0 || k === 3 ? sa : sb; const [u, v] = this.uvFor(q, N); return this.vert(q, N, u, v); });
      this.b.i.push(id[0], id[1], id[2], id[0], id[2], id[3]);
    }
    this.k = 1; return this;
  }

  /**
   * A squared timber between two points: waney edges, a slight bow, uneven section and pale end grain. The grain runs along it.
   * `w` is measured across and `d` towards local Z, as with `beam`.
   */
  hewn(a: V3, b: V3, w: number, d: number, r: () => number, o: { bow?: V3; taper?: number; rough?: number; ends?: boolean; back?: boolean; seg?: number } = {}): this {
    const dir = new THREE.Vector3(b[0] - a[0], b[1] - a[1], b[2] - a[2]), l = dir.length();
    this.push(); this.m.multiply(new THREE.Matrix4().compose(new THREE.Vector3(...a), new THREE.Quaternion().setFromUnitVectors(new THREE.Vector3(0, 1, 0), dir.normalize()), new THREE.Vector3(1, 1, 1)));
    if (!this.close) { if (!o.bow) return this.box(0, 0, 0, w, l, d, 0, false).pop(); }
    const seg = o.bow ? 5 : (o.seg ?? Math.max(1, Math.min(4, Math.round(l / 1.1)))), rough = o.rough ?? 0.012, t = this.tile, us = r() * 7, vs = r() * 7, bend = (r() - 0.5) * Math.min(0.05, l * 0.012), bend2 = (r() - 0.5) * Math.min(0.03, l * 0.008), rows: number[][] = [], bow = new THREE.Vector3();
    if (o.bow) bow.set(...o.bow).applyQuaternion(new THREE.Quaternion().setFromUnitVectors(new THREE.Vector3(0, 1, 0), dir).invert());
    const e = Math.min(w, d) * 0.16, s2 = 0.7071, N8: V2[] = [[0, 1], [s2, s2], [1, 0], [s2, -s2], [0, -1], [-s2, -s2], [-1, 0], [-s2, s2]];
    const cuts = [0, 1, 2, 3].map(() => e * (0.5 + r() * 1.3));
    for (let i = 0; i <= seg; i++) {
      const v = i / seg, q = Math.sin(v * Math.PI), k = 1 - (o.taper ?? 0) * v, X = (w / 2) * k + (r() - 0.5) * rough, Z = (d / 2) * k + (r() - 0.5) * rough, ox = bend * q + bow.x * q, oy = bow.y * q, oz = bend2 * q + bow.z * q, c = cuts.map((u) => Math.min(u * (0.8 + r() * 0.4), X * 0.7, Z * 0.7));
      // Corners in order: +x+z, +x-z, -x-z, -x+z. Each is two points, one on either face.
      const P: V2[] = [[X - c[0], Z], [X, Z - c[0]], [X, -Z + c[1]], [X - c[1], -Z], [-X + c[2], -Z], [-X, -Z + c[2]], [-X, Z - c[3]], [-X + c[3], Z]], row: number[] = [];
      for (let f = 0; f < 8; f++) { const p = P[(f + 7) % 8], g = P[f], nn: V3 = [N8[f][0], 0, N8[f][1]]; this.k = f % 2 ? 1.16 : 1; const u0 = us + (f * 0.13); row.push(this.vert([p[0] + ox, l * v + oy, p[1] + oz], nn, u0, vs + (l * v) / t), this.vert([g[0] + ox, l * v + oy, g[1] + oz], nn, u0 + Math.hypot(g[0] - p[0], g[1] - p[1]) / t, vs + (l * v) / t)); }
      rows.push(row);
      if ((o.ends ?? true) && (i === 0 || i === seg)) { const s = i ? 1 : -1; this.k = 0.62; const cn = this.vert([ox, l * v + oy + s * 0.004, oz], [0, s, 0], us, vs); this.k = 1.35; const ids = P.map((p) => this.vert([p[0] + ox, l * v + oy, p[1] + oz], [0, s, 0], us + p[0] / t, vs + p[1] / t)); for (let f = 0; f < 8; f++) { const j = (f + 1) % 8; if (s > 0) this.b.i.push(cn, ids[f], ids[j]); else this.b.i.push(cn, ids[j], ids[f]); } }
    }
    this.k = 1;
    for (let i = 0; i < seg; i++) for (let f = 0; f < 8; f++) { if (f === 4 && o.back === false) continue; const p = rows[i][f * 2], q = rows[i][f * 2 + 1], g = rows[i + 1][f * 2 + 1], h = rows[i + 1][f * 2]; this.b.i.push(p, q, g, p, g, h); }
    return this.pop();
  }

  /** A wall cut into panels around rectangular openings [x0, y0, x1, y1], so that it can bulge and carry stains. `out` gives the bulge in metres. */
  sheet(x0: number, y0: number, x1: number, y1: number, z: number, holes: readonly (readonly [number, number, number, number])[], step: number, out: (x: number, y: number) => number, depth = 0.25): this {
    const cuts = (a: number, b: number, at: number[]): number[] => { const k = [a, b, ...at.filter((v) => v > a + 0.01 && v < b - 0.01)].sort((p, q) => p - q), o: number[] = []; for (let i = 0; i < k.length - 1; i++) { const n = this.close ? Math.max(1, Math.round((k[i + 1] - k[i]) / step)) : 1; for (let j = 0; j < n; j++) o.push(k[i] + ((k[i + 1] - k[i]) * j) / n); } o.push(b); return o; };
    const X = cuts(x0, x1, holes.flatMap((h) => [h[0], h[2]])), Y = cuts(y0, y1, holes.flatMap((h) => [h[1], h[3]])), t = this.tile, e = 0.05;
    const id = Y.map((y) => X.map((x) => { const dx = (out(x + e, y) - out(x - e, y)) / (2 * e), dy = (out(x, y + e) - out(x, y - e)) / (2 * e), l = Math.hypot(dx, dy, 1); return this.vert([x, y, z + out(x, y)], [-dx / l, -dy / l, 1 / l], x / t, y / t); }));
    for (let j = 0; j < Y.length - 1; j++) for (let i = 0; i < X.length - 1; i++) { const mx = (X[i] + X[i + 1]) / 2, my = (Y[j] + Y[j + 1]) / 2; if (holes.some((h) => mx > h[0] && mx < h[2] && my > h[1] && my < h[3])) continue; this.b.i.push(id[j][i], id[j][i + 1], id[j + 1][i + 1], id[j][i], id[j + 1][i + 1], id[j + 1][i]); }
    for (const [a, c, d, g] of holes) { const p: V2[] = [[a, c], [a, g], [d, g], [d, c], [a, c]]; this.loft(p, z + 0.01, p, z - depth, 0.85, 0.45); }
    return this;
  }

  /** Surface of revolution. Profile points are [radius, y], from bottom to top. */
  lathe(x: number, z: number, profile: V2[], sides: number, smooth = true, turn = 0): this {
    if (!this.fine && smooth) sides = Math.max(4, sides >> 1);
    for (let i = 0; i < profile.length - 1; i++) {
      const [r0, y0] = profile[i], [r1, y1] = profile[i + 1], sl = Math.hypot(r1 - r0, y1 - y0) || 1, ny = (r0 - r1) / sl, nr = (y1 - y0) / sl, per = Math.max(1, Math.round((Math.max(r0, r1) * Math.PI * 2) / this.tile)), v0 = y0 / this.tile, v1 = v0 + sl / this.tile;
      for (let k = 0; k < sides; k++) {
        const a0 = turn + (k / sides) * Math.PI * 2, a1 = turn + ((k + 1) / sides) * Math.PI * 2, s0 = Math.sin(a0), c0 = Math.cos(a0), s1 = Math.sin(a1), c1 = Math.cos(a1), u0 = (k / sides) * per, u1 = ((k + 1) / sides) * per;
        const am = (a0 + a1) / 2, n0: V3 = smooth ? [s0 * nr, ny, c0 * nr] : [Math.sin(am) * nr, ny, Math.cos(am) * nr], n1: V3 = smooth ? [s1 * nr, ny, c1 * nr] : n0;
        const A = this.vert([x + s0 * r0, y0, z + c0 * r0], n0, u0, v0), B = this.vert([x + s1 * r0, y0, z + c1 * r0], n1, u1, v0), C = this.vert([x + s1 * r1, y1, z + c1 * r1], n1, u1, v1), D = this.vert([x + s0 * r1, y1, z + c0 * r1], n0, u0, v1);
        if (r0 > 1e-4) this.b.i.push(A, B, C);
        if (r1 > 1e-4) this.b.i.push(A, C, D);
      }
    }
    return this;
  }

  /** Tube along a path with varying radius: branches, roots, limbs and horns. `flat` squashes the section. */
  tube(path: V3[], radii: number[], sides: number, o: { cap?: boolean; lump?: (i: number, k: number) => number; flat?: number } = {}): this {
    const n = path.length, T = new THREE.Vector3(), N1 = new THREE.Vector3(), B1 = new THREE.Vector3(), rows: number[][] = [];
    let prev: THREE.Vector3 | null = null, len = 0;
    const per = Math.max(1, Math.round((radii[0] * Math.PI * 2) / this.tile));
    for (let i = 0; i < n; i++) {
      const a = path[Math.max(0, i - 1)], b = path[Math.min(n - 1, i + 1)], p = path[i];
      T.set(b[0] - a[0], b[1] - a[1], b[2] - a[2]).normalize();
      if (!prev) { N1.set(Math.abs(T.y) > 0.9 ? 1 : 0, Math.abs(T.y) > 0.9 ? 0 : 1, 0); } else N1.copy(prev);
      N1.addScaledVector(T, -N1.dot(T)).normalize(); prev = N1.clone(); B1.crossVectors(T, N1);
      if (i) { const q = path[i - 1]; len += Math.hypot(p[0] - q[0], p[1] - q[1], p[2] - q[2]); }
      const row: number[] = [];
      for (let k = 0; k <= sides; k++) {
        const an = (k / sides) * Math.PI * 2, c = Math.cos(an), s = Math.sin(an) * (o.flat ?? 1), r = radii[i] * (o.lump ? o.lump(i, k % sides) : 1);
        const nx = N1.x * c + B1.x * s, ny = N1.y * c + B1.y * s, nz = N1.z * c + B1.z * s;
        row.push(this.vert([p[0] + nx * r, p[1] + ny * r, p[2] + nz * r], [nx, ny, nz], (k / sides) * per, len / this.tile));
      }
      rows.push(row);
    }
    for (let i = 0; i < n - 1; i++) for (let k = 0; k < sides; k++) { const a = rows[i][k], b = rows[i][k + 1], c = rows[i + 1][k + 1], d = rows[i + 1][k]; this.b.i.push(a, b, c, a, c, d); }
    if (o.cap) { const p = path[n - 1], c = this.vert(p, [T.x, T.y, T.z], 0, 0); for (let k = 0; k < sides; k++) this.b.i.push(rows[n - 1][k], rows[n - 1][k + 1], c); }
    return this;
  }

  /** Raw vertices and faces, for organic shapes that work out their own normals. Uses the current material and tint. */
  point(p: V3, n: V3, u: number, v: number, sway = 0): number { this.sway = sway; const k = this.vert(p, n, u, v); this.sway = 0; return k; }
  face(a: number, b: number, c: number): this { this.b.i.push(a, b, c); return this; }

  /** Crossed or single foliage card whose normals point away from a centre, for soft crown shading. */
  card(x: number, y: number, z: number, w: number, h: number, yaw: number, pitch: number, centre: V3, sway0 = 0, sway1 = 1): this {
    const e = new THREE.Matrix4().makeRotationFromEuler(new THREE.Euler(pitch, yaw, 0, 'YXZ')), pts: [number, number, number, number, number][] = [[-w / 2, 0, 0, 0, sway0], [w / 2, 0, 1, 0, sway0], [w / 2, h, 1, 1, sway1], [-w / 2, h, 0, 1, sway1]], ids: number[] = [];
    for (const [px, py, u, v, s] of pts) {
      const q = new THREE.Vector3(px, py, 0).applyMatrix4(e), P: V3 = [x + q.x, y + q.y, z + q.z], nn = new THREE.Vector3(P[0] - centre[0], P[1] - centre[1], P[2] - centre[2]).normalize();
      this.sway = s; ids.push(this.vert(P, [nn.x, nn.y, nn.z], u, v));
    }
    this.sway = 0; this.b.i.push(ids[0], ids[1], ids[2], ids[0], ids[2], ids[3]);
    return this;
  }

  get triangles(): number { let t = 0; for (const b of this.bufs.values()) t += b.i.length / 3; return t; }
  /** One geometry for each material that was used. */
  build(): Map<string, THREE.BufferGeometry> {
    const out = new Map<string, THREE.BufferGeometry>();
    for (const [k, b] of this.bufs) {
      if (!b.i.length) continue;
      const g = new THREE.BufferGeometry();
      g.setAttribute('position', new THREE.Float32BufferAttribute(b.p, 3)); g.setAttribute('normal', new THREE.Float32BufferAttribute(b.n, 3)); g.setAttribute('uv', new THREE.Float32BufferAttribute(b.u, 2)); g.setAttribute('color', new THREE.Float32BufferAttribute(b.c, 3));
      if (b.s.some((s) => s)) g.setAttribute('sway', new THREE.Float32BufferAttribute(b.s, 1));
      g.setIndex(b.i); g.computeBoundingSphere(); g.computeBoundingBox();
      out.set(k, g);
    }
    return out;
  }
}
