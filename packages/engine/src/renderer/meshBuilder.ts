import * as THREE from 'three/webgpu';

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
  /** Darkens geometry near this local height, standing in for baked occlusion and splash-back grime. */
  grimeBase: number | null = null;
  sway = 0;
  /** When false, chamfers and hidden faces of mouldings are left out. Used for buildings seen from afar. */
  fine = true;
  /** Texture offset, to hide repetition between identical parts. */
  uvShift: [number, number] = [0, 0];

  constructor(private readonly tiles: TileTable) { this.mat(Object.keys(tiles)[0]); }

  /** Named points in final coordinates, such as chimney mouths, for effects to attach to. */
  readonly marks: { name: string; x: number; y: number; z: number }[] = [];
  mark(name: string, x: number, y: number, z: number): this { this.v.set(x, y, z).applyMatrix4(this.m); this.marks.push({ name, x: this.v.x, y: this.v.y, z: this.v.z }); return this; }

  mat(key: string, shade = 1): this { let b = this.bufs.get(key); if (!b) this.bufs.set(key, (b = new Buf())); this.b = b; this.tile = this.tiles[key] ?? 1; this.col = [shade, shade, shade]; return this; }
  tint(r: number, g: number, b: number): this { this.col = [r, g, b]; return this; }
  push(): this { this.stack.push(this.m.clone()); return this; }
  pop(): this { this.m = this.stack.pop()!; return this; }
  move(x: number, y: number, z: number): this { this.m.multiply(this.tmp.makeTranslation(x, y, z)); return this; }
  rotY(a: number): this { this.m.multiply(this.tmp.makeRotationY(a)); return this; }
  rotX(a: number): this { this.m.multiply(this.tmp.makeRotationX(a)); return this; }
  rotZ(a: number): this { this.m.multiply(this.tmp.makeRotationZ(a)); return this; }
  scale(x: number, y = x, z = x): this { this.m.multiply(this.tmp.makeScale(x, y, z)); return this; }
  reset(): this { this.m.identity(); return this; }

  private vert(p: V3, n: V3, u: number, v: number): number {
    const b = this.b, k = b.p.length / 3;
    let g = 1;
    if (this.grimeBase !== null) { const h = p[1] - this.grimeBase; g = h < 2.6 ? 0.55 + 0.45 * Math.max(0, h / 2.6) ** 0.6 : 1; }
    this.v.set(p[0], p[1], p[2]).applyMatrix4(this.m); this.nv.set(n[0], n[1], n[2]).transformDirection(this.m);
    b.p.push(this.v.x, this.v.y, this.v.z); b.n.push(this.nv.x, this.nv.y, this.nv.z); b.u.push(u + this.uvShift[0], v + this.uvShift[1]);
    b.c.push(this.col[0] * g, this.col[1] * g, this.col[2] * g); b.s.push(this.sway);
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
    const [a, b, c] = ps, ux = b[0] - a[0], uy = b[1] - a[1], uz = b[2] - a[2], vx = c[0] - a[0], vy = c[1] - a[1], vz = c[2] - a[2];
    let nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
    const l = Math.hypot(nx, ny, nz) || 1; nx /= l; ny /= l; nz /= l;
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
    for (let i = 0; i < 8; i++) { const j = (i + 1) % 8; this.quad(lo[i], lo[j], mid[j], mid[i]); if (i % 2 === 0) this.quad(mid[i], mid[j], top[j], top[i]); }
    this.quad([x - xi, y1, z + zi], [x + xi, y1, z + zi], [x + xi, y1, z - zi], [x - xi, y1, z - zi]);
    if (!skipBottom) this.quad([x - X, y, z - Z], [x + X, y, z - Z], [x + X, y, z + Z], [x - X, y, z + Z]);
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
  moulding(path: V2[], width: number, z0: number, z1: number, closed = false): this {
    const n = path.length, off: V2[] = path.map((p, i) => {
      const a = path[closed ? (i + n - 1) % n : Math.max(0, i - 1)], b = path[closed ? (i + 1) % n : Math.min(n - 1, i + 1)], dx = b[0] - a[0], dy = b[1] - a[1], l = Math.hypot(dx, dy) || 1;
      return [(-dy / l) * width, (dx / l) * width];
    });
    for (let i = 0; i < (closed ? n : n - 1); i++) {
      const j = (i + 1) % n, a = path[i], b = path[j], c: V2 = [b[0] + off[j][0], b[1] + off[j][1]], d: V2 = [a[0] + off[i][0], a[1] + off[i][1]];
      this.quad([a[0], a[1], z1], [d[0], d[1], z1], [c[0], c[1], z1], [b[0], b[1], z1]);
      if (!this.fine) continue;
      this.quad([a[0], a[1], z0], [a[0], a[1], z1], [b[0], b[1], z1], [b[0], b[1], z0]);
      this.quad([d[0], d[1], z1], [d[0], d[1], z0], [c[0], c[1], z0], [c[0], c[1], z1]);
    }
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
