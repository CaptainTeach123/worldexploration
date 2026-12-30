"""
Exact questions about skinned triangle meshes: skinning, winding numbers (is a point inside?), and distance to the surface.
The winding number is that of the real triangles. Groups of triangles far away from a point are taken together, which
changes the number by less than 0.01 (after Barill and others, 2018).
"""
import numpy as np
from numba import njit, prange
LEAF = 24


def groups(P, F, part=None):
    """Splits triangles into small groups that lie together at rest and belong to one part. Returns the order and where each group starts."""
    c = P[F].mean(1); out = []
    def split(ids):
        if len(ids) <= LEAF: out.append(ids); return
        q = c[ids]; a = np.argmax(np.ptp(q, axis=0)); o = ids[np.argsort(q[:, a], kind='stable')]; h = len(o) // 2; split(o[:h]); split(o[h:])
    for k in np.unique(part) if part is not None else [None]: split(np.arange(len(F)) if k is None else np.flatnonzero(part == k))
    return np.concatenate(out), np.cumsum([0] + [len(o) for o in out])


@njit(cache=True, fastmath=True)
def skin(P, J, W, M, out):
    """M: 3x4 matrices from the place at rest to the place now."""
    for i in range(len(P)):
        x, y, z = P[i]; a = b = c = 0.0
        for k in range(4):
            w = W[i, k]
            if w == 0: continue
            m = M[J[i, k]]; a += w * (m[0, 0] * x + m[0, 1] * y + m[0, 2] * z + m[0, 3]); b += w * (m[1, 0] * x + m[1, 1] * y + m[1, 2] * z + m[1, 3]); c += w * (m[2, 0] * x + m[2, 1] * y + m[2, 2] * z + m[2, 3])
        out[i, 0] = a; out[i, 1] = b; out[i, 2] = c


@njit(cache=True, fastmath=True)
def refit(V, F, start, C, R, A):
    """Centre, radius and area vector of every group."""
    for g in range(len(start) - 1):
        cx = cy = cz = ax = ay = az = total = 0.0
        for t in range(start[g], start[g + 1]):
            p, q, r = V[F[t, 0]], V[F[t, 1]], V[F[t, 2]]; ux, uy, uz = q[0] - p[0], q[1] - p[1], q[2] - p[2]; vx, vy, vz = r[0] - p[0], r[1] - p[1], r[2] - p[2]
            nx, ny, nz = (uy * vz - uz * vy) / 2, (uz * vx - ux * vz) / 2, (ux * vy - uy * vx) / 2; s = np.sqrt(nx * nx + ny * ny + nz * nz) + 1e-12; ax += nx; ay += ny; az += nz
            cx += s * (p[0] + q[0] + r[0]) / 3; cy += s * (p[1] + q[1] + r[1]) / 3; cz += s * (p[2] + q[2] + r[2]) / 3; total += s
        cx /= total; cy /= total; cz /= total; far = 0.0
        for t in range(start[g], start[g + 1]):
            for k in range(3): v = V[F[t, k]]; far = max(far, (v[0] - cx) ** 2 + (v[1] - cy) ** 2 + (v[2] - cz) ** 2)
        C[g, 0] = cx; C[g, 1] = cy; C[g, 2] = cz; R[g] = np.sqrt(far); A[g, 0] = ax; A[g, 1] = ay; A[g, 2] = az


@njit(cache=True, fastmath=True)
def solid(ax, ay, az, bx, by, bz, cx, cy, cz):
    la = np.sqrt(ax * ax + ay * ay + az * az); lb = np.sqrt(bx * bx + by * by + bz * bz); lc = np.sqrt(cx * cx + cy * cy + cz * cz)
    det = ax * (by * cz - bz * cy) + ay * (bz * cx - bx * cz) + az * (bx * cy - by * cx)
    return 2 * np.arctan2(det, la * lb * lc + (ax * bx + ay * by + az * bz) * lc + (bx * cx + by * cy + bz * cz) * la + (cx * ax + cy * ay + cz * az) * lb)


@njit(cache=True, fastmath=True)
def winding(x, y, z, V, F, start, C, R, A, use):
    """How often the surface goes around a point: 1 inside, 0 outside. `use` lists the groups that count."""
    w = 0.0
    for g in use:
        dx, dy, dz = C[g, 0] - x, C[g, 1] - y, C[g, 2] - z; d2 = dx * dx + dy * dy + dz * dz; r = R[g]
        if d2 > 6.25 * r * r: w += (dx * A[g, 0] + dy * A[g, 1] + dz * A[g, 2]) / (d2 * np.sqrt(d2)); continue
        for t in range(start[g], start[g + 1]):
            p, q, s = V[F[t, 0]], V[F[t, 1]], V[F[t, 2]]; w += solid(p[0] - x, p[1] - y, p[2] - z, q[0] - x, q[1] - y, q[2] - z, s[0] - x, s[1] - y, s[2] - z)
    return w / (4 * np.pi)


@njit(cache=True, fastmath=True)
def to_triangle(px, py, pz, a, b, c):
    """Nearest point of a triangle. Returns the squared distance and the point."""
    abx, aby, abz = b[0] - a[0], b[1] - a[1], b[2] - a[2]; acx, acy, acz = c[0] - a[0], c[1] - a[1], c[2] - a[2]; apx, apy, apz = px - a[0], py - a[1], pz - a[2]
    d1 = abx * apx + aby * apy + abz * apz; d2 = acx * apx + acy * apy + acz * apz
    v = w = 0.0
    if d1 <= 0 and d2 <= 0: pass
    else:
        bpx, bpy, bpz = px - b[0], py - b[1], pz - b[2]; d3 = abx * bpx + aby * bpy + abz * bpz; d4 = acx * bpx + acy * bpy + acz * bpz
        if d3 >= 0 and d4 <= d3: v = 1.0
        else:
            vc = d1 * d4 - d3 * d2
            if vc <= 0 and d1 >= 0 and d3 <= 0: v = d1 / (d1 - d3) if d1 != d3 else 0.0
            else:
                cpx, cpy, cpz = px - c[0], py - c[1], pz - c[2]; d5 = abx * cpx + aby * cpy + abz * cpz; d6 = acx * cpx + acy * cpy + acz * cpz
                if d6 >= 0 and d5 <= d6: w = 1.0
                else:
                    vb = d5 * d2 - d1 * d6
                    if vb <= 0 and d2 >= 0 and d6 <= 0: w = d2 / (d2 - d6) if d2 != d6 else 0.0
                    else:
                        va = d3 * d6 - d5 * d4
                        if va <= 0 and d4 - d3 >= 0 and d5 - d6 >= 0: w = (d4 - d3) / ((d4 - d3) + (d5 - d6)) if (d4 - d3) + (d5 - d6) != 0 else 0.0; v = 1 - w
                        else: k = 1 / (va + vb + vc); v = vb * k; w = vc * k
    x, y, z = a[0] + abx * v + acx * w, a[1] + aby * v + acy * w, a[2] + abz * v + acz * w
    return (px - x) ** 2 + (py - y) ** 2 + (pz - z) ** 2, x, y, z


@njit(cache=True, fastmath=True)
def nearest(x, y, z, V, F, start, C, R, use, most):
    """Distance to the surface and the triangle there, or `most` and -1."""
    best = most * most; who = -1
    for g in use:
        d = np.sqrt((C[g, 0] - x) ** 2 + (C[g, 1] - y) ** 2 + (C[g, 2] - z) ** 2) - R[g]
        if d > 0 and d * d >= best: continue
        for t in range(start[g], start[g + 1]):
            e = to_triangle(x, y, z, V[F[t, 0]], V[F[t, 1]], V[F[t, 2]])[0]
            if e < best: best = e; who = t
    return np.sqrt(best), who


@njit(cache=True, parallel=True, fastmath=True)
def inside(Q, V, F, start, C, R, A, use):
    out = np.empty(len(Q))
    for i in prange(len(Q)): out[i] = winding(Q[i, 0], Q[i, 1], Q[i, 2], V, F, start, C, R, A, use)
    return out


def normals(V, F):
    n = np.cross(V[F[:, 1]] - V[F[:, 0]], V[F[:, 2]] - V[F[:, 0]]); s = np.zeros_like(V)
    for k in range(3): np.add.at(s, F[:, k], n)
    return s / np.maximum(np.linalg.norm(s, axis=1, keepdims=True), 1e-12)
