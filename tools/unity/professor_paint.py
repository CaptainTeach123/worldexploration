"""
The pictures of the Professor: lays her surface out anew, and paints base colour, normal and mask on it. Used by professor.py.

The generator gave one picture, with light and shade painted in and without relief. The colour is taken from it with the
broad shades removed; the relief is made from what is fine in it, from folds, and from the form of the face. The face comes
from the picture that the model was made from, since the texture had smeared it.
"""
import bpy
import numpy as np
from mathutils import Vector
from professor_shape import *

SIZE = 2048
grey = lambda c: c @ np.array([0.2126, 0.7152, 0.0722])
lin = lambda c: np.where(c <= 0.04045, c / 12.92, ((np.maximum(c, 0) + 0.055) / 1.055) ** 2.4)
srgb = lambda c: np.where(c <= 0.0031308, c * 12.92, 1.055 * np.maximum(c, 1e-9) ** (1 / 2.4) - 0.055)


def picture(path):
    """Rows from the top, as displayed."""
    i = bpy.data.images.load(str(path)); w, h = i.size; a = np.empty(w * h * 4, 'f4'); i.pixels.foreach_get(a); bpy.data.images.remove(i); return a.reshape(h, w, 4)[::-1, :, :3].astype(float)


def keep(path, a, quality=92):
    """Rows from the top. Three channels become JPG and four PNG."""
    h, w, c = a.shape; i = bpy.data.images.new(path.name, w, h, alpha=c == 4); i.alpha_mode = 'CHANNEL_PACKED' if c == 4 else 'NONE'; q = np.ones((h, w, 4), 'f4'); q[..., :c] = np.clip(a, 0, 1)[::-1]; i.pixels.foreach_set(q.ravel()); s = bpy.context.scene.render.image_settings; i.file_format = 'PNG' if c == 4 else 'JPEG'; i.filepath_raw = str(path); i.save(quality=quality if c == 3 else 100); bpy.data.images.remove(i)


def blur(a, sigma):
    """Gaussian along both axes."""
    r = max(1, int(sigma * 2.6)); k = np.exp(-0.5 * (np.arange(-r, r + 1) / sigma) ** 2); k /= k.sum(); n = [s + 2 * r for s in a.shape[:2]]
    for ax in (0, 1): f = np.fft.rfft(k, n[ax]); b = np.fft.irfft(np.fft.rfft(a, n[ax], axis=ax) * (f[:, None] if ax == 0 else f[None]).reshape([-1 if i == ax else 1 for i in range(a.ndim)]), n[ax], axis=ax); a = np.take(b, np.arange(r, r + a.shape[ax]), axis=ax)
    return a


def within(a, m, sigma):
    """A blur that takes nothing from outside of the mask."""
    w = blur(m.astype(float), sigma); return blur(a * (m if a.ndim == 2 else m[..., None]), sigma) / np.maximum(w if a.ndim == 2 else w[..., None], 1e-4)


def fill(a, m):
    """Fills what the mask leaves out from what lies around it, coarse to fine."""
    if min(a.shape[:2]) < 4 or m.all(): return np.where(m[..., None], a, (a * m[..., None]).sum((0, 1)) / max(m.sum(), 1))
    h, w = (s // 2 * 2 for s in a.shape[:2]); q = lambda x: x[:h, :w].reshape(h // 2, 2, w // 2, 2, -1).sum((1, 3)); c = q(m[..., None].astype(float)); low = fill(q(a * m[..., None]) / np.maximum(c, 1e-9), c[..., 0] > 0)
    y, x = (np.clip((np.arange(n) - 0.5) / 2, 0, k - 1.001) for n, k in zip(a.shape[:2], low.shape[:2])); i, j = y.astype(int), x.astype(int); f, g = (y - i)[:, None, None], (x - j)[None, :, None]; L = np.pad(low, ((0, 1), (0, 1), (0, 0)), 'edge'); up = (L[i][:, j] * (1 - g) + L[i][:, j + 1] * g) * (1 - f) + (L[i + 1][:, j] * (1 - g) + L[i + 1][:, j + 1] * g) * f
    return np.where(m[..., None], a, up)


def sample(T, u, v):
    """Between the texels. u to the right and v down, 0 to 1."""
    h, w = T.shape[:2]; x, y = np.clip(u * w - 0.5, 0, w - 1.001), np.clip(v * h - 0.5, 0, h - 1.001); i, j = y.astype(int), x.astype(int); f, g = (y - i)[:, None], (x - j)[:, None]; return (T[i, j] * (1 - g) + T[i, j + 1] * g) * (1 - f) + (T[i + 1, j] * (1 - g) + T[i + 1, j + 1] * g) * f


rng = np.random.default_rng(3); LATTICE = rng.random((64, 64, 64))
def noise(p):
    i = np.floor(p).astype(int); f = p - i; f = f * f * (3 - 2 * f); i &= 63; k = (i + 1) & 63; g = lambda a, b, c: LATTICE[a[:, 0], b[:, 1], c[:, 2]]; x, y, z = f.T
    return ((g(i, i, i) * (1 - x) + g(k, i, i) * x) * (1 - y) + (g(i, k, i) * (1 - x) + g(k, k, i) * x) * y) * (1 - z) + ((g(i, i, k) * (1 - x) + g(k, i, k) * x) * (1 - y) + (g(i, k, k) * (1 - x) + g(k, k, k) * x) * y) * z


# --- Layout -----------------------------------------------------------------------------------------------------------

def seen(s, rays=20, far=0.6):
    """How much of the sky each triangle sees from its better side. Double-sided sheets count on both."""
    tree = s.tree(); a, b, c = (s.P[s.F[:, i]] for i in range(3)); n = unit(np.cross(b - a, c - a)); g = (a + b + c) / 3; k = np.arange(rays) + 0.5; z = 1 - k / rays; r = np.sqrt(1 - z * z); D = np.stack([r * np.cos(k * 2.39996), r * np.sin(k * 2.39996), z], 1); out = np.zeros(len(g))
    for i in range(len(g)):
        t = unit(np.cross(n[i], [0.31, 0.2, 0.9] if abs(n[i][2]) < 0.8 else [1, 0, 0.1])); M = np.stack([t, np.cross(n[i], t), n[i]], 1); W = D @ M.T; o = g[i] + n[i] * 0.0006; out[i] = sum(tree.ray_cast(Vector(o), Vector(d), far)[0] is None for d in W) / rays
    return out


def layout(s, sky):
    """New places on the picture for all charts: the old ones as they were, the face larger, and what nobody sees small."""
    U = s.U.copy(); old = (s.made == 0) | (s.made == 3); U[old, :, 1] = 1 - U[old, :, 1]
    f = s.made == 1; t, y = s.U[f][..., 0], s.U[f][..., 1]; a = np.abs(t); wide = np.sign(t) * (np.minimum(a, 1.15) + 0.35 * np.clip(a - 1.15, 0, None)) * 0.080; tall = np.where(y > 1.375, y, 1.375 - (1.375 - y) * 0.6); U[f] = np.stack([wide, tall], -1) * 0.90  # Shares of the picture for each metre: 1.8 texels for a millimetre.
    p = s.made == 2; U[p] = np.stack([s.U[p][..., 0] * 0.085, s.U[p][..., 1] * 0.045], -1)
    key, back = np.unique(np.round(np.concatenate([U.reshape(-1, 2), np.repeat(s.made, 3)[:, None]], 1), 7), axis=0, return_inverse=True); C = back.reshape(-1, 3); chart = islands(len(key), C)[C[:, 0]]; ids, at = np.unique(chart, return_inverse=True); e1, e2 = U[:, 1] - U[:, 0], U[:, 2] - U[:, 0]; size = np.abs(e1[:, 0] * e2[:, 1] - e1[:, 1] * e2[:, 0]) + 1e-12
    light = np.bincount(at, size * sky) / np.bincount(at, size); shrink = np.where((light < 0.04) & (np.bincount(at, s.made == 0) > 0), 0.4, 1.0)[at]; mid = np.stack([np.bincount(at, U[..., k].mean(1)) / np.bincount(at) for k in (0, 1)], 1)[at]; U = (U - mid[:, None]) * shrink[:, None, None] + mid[:, None]
    flat = p; step = np.where(flat, 0, at + 1)  # All plants share the swatches, so they need one chart only.
    first = np.flatnonzero(~flat); V = np.concatenate([U[first].reshape(-1, 2), np.array([[0, 0], [.085, 0], [.085, .045], [0, .045]])]); K = len(first); m = bpy.data.meshes.new('charts'); keys, inv = np.unique(np.round(np.c_[V[:3 * K], np.repeat(step[first], 3)], 7), axis=0, return_inverse=True); inv = inv.reshape(-1); n = len(keys)
    faces = [tuple(int(v) for v in q) for q in inv.reshape(-1, 3)] + [(n, n + 1, n + 2, n + 3)]; pts = np.concatenate([keys[:, :2] + 0, V[3 * K:]]); m.from_pydata(np.c_[pts, np.r_[keys[:, 2], np.zeros(4)]].tolist(), [], faces); uv = m.uv_layers.new(name='UVMap'); uv.data.foreach_set('uv', V.astype('f4').ravel()); o = bpy.data.objects.new('charts', m); bpy.context.collection.objects.link(o); bpy.context.view_layer.objects.active = o; o.select_set(True)
    if len(m.polygons) != K + 1: raise SystemExit('charts were lost')
    bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(udim_source='CLOSEST_UDIM', rotate=True, rotate_method='AXIS_ALIGNED', scale=True, merge_overlap=False, margin_method='FRACTION', margin=0.0016, shape_method='CONCAVE'); bpy.ops.object.mode_set(mode='OBJECT')
    q = np.empty(len(m.loops) * 2, 'f4'); m.uv_layers[0].data.foreach_get('uv', q); q = q.reshape(-1, 2).astype(float); out = np.empty_like(U); out[first] = q[:3 * K].reshape(-1, 3, 2); a, b, c, d = q[3 * K:]; rel = U[flat] if flat.any() else None; g = s.U[flat]; out[flat] = a + (b - a) * g[..., :1] + (d - a) * g[..., 1:]
    bpy.data.objects.remove(o); bpy.data.meshes.remove(m); scale = np.linalg.norm(b - a) / 0.085; print(f'    {len(ids)} charts, scaled by {scale:.2f}'); return out, (a, b - a, d - a), scale


def raster(U, size):
    """The triangle under each texel and where in it, for corners in 0 to 1 with v upwards. Rows from the top."""
    tri = np.full((size, size), -1); bary = np.zeros((size, size, 3), 'f4'); X = U * size; X[..., 1] = size - X[..., 1]
    for i, (a, b, c) in enumerate(X):
        lo = np.floor(np.minimum(np.minimum(a, b), c) - 0.5).astype(int).clip(0, size - 1); hi = np.ceil(np.maximum(np.maximum(a, b), c) + 0.5).astype(int).clip(0, size); D = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0])
        if abs(D) < 1e-9: continue
        x, y = np.meshgrid(np.arange(lo[0], hi[0]) + 0.5, np.arange(lo[1], hi[1]) + 0.5); v = ((x - a[0]) * (c[1] - a[1]) - (y - a[1]) * (c[0] - a[0])) / D; w = ((b[0] - a[0]) * (y - a[1]) - (b[1] - a[1]) * (x - a[0])) / D; u = 1 - v - w; e = 0.02; m = (u >= -e) & (v >= -e) & (w >= -e)
        if m.any(): r = tri[lo[1]:hi[1], lo[0]:hi[0]]; r[m] = i; bary[lo[1]:hi[1], lo[0]:hi[0]][m] = np.stack([u, v, w], -1)[m]
    return tri, bary


def spread(a, m, steps=10):
    """Carries the edge of each chart outwards, so that smaller mip levels do not mix in the background."""
    a, m = a.copy(), m.copy()
    for _ in range(steps):
        add, n = np.zeros_like(a), np.zeros(m.shape)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)): q = np.roll(m, (dy, dx), (0, 1)); add += np.roll(a, (dy, dx), (0, 1)) * q[..., None]; n += q
        new = ~m & (n > 0); a[new] = add[new] / n[new][:, None]; m |= new
    return a


# --- The face ---------------------------------------------------------------------------------------------------------

METRE = 1 / 0.0011176; MIDDLE, EYES = 571.75, 255.0  # Texels of the reference for a metre of the face, its middle, and the line of the eyes at 1.481 m.


def portrait(ref):
    """The face of the reference as skin alone: without spectacles, hair and collar, without its light, and larger."""
    x0, x1, y0, y1 = 480, 664, 170, 440; a = ref[y0:y1, x0:x1].copy(); Y, X = np.mgrid[y0:y1, x0:x1].astype(float); L = grey(a); good = (a[..., 0] > a[..., 2] * 1.22) & (L > 0.27) & (a[..., 0] > 0.36)
    for cx, cy in ((545.7, 266.8), (596.7, 266.8)):
        d = np.abs(np.hypot(X - cx, (Y - cy) * 1.10) - 16.0); good &= d > 3.0; good |= (np.hypot((X - cx), (Y - 255.5) * 1.5) < 15.5) & (Y < 262) & (d > 1.9)  # The eyes are dark and stay.
    good &= ~((np.abs(X - 571.5) < 9.5) & (np.abs(Y - 264.5) < 3.4)) & ~((np.abs(np.abs(X - 571.5) - 46) < 9) & (np.abs(Y - 262 - (46 - np.abs(X - 571.5)) * 0.35) < 4))
    brow = (np.abs(np.abs(X - 571.5) - 27) < 20) & (np.abs(Y - 242) < 7); good |= brow; good |= (np.abs(X - 571.5) < 22) & (np.abs(Y - 303) < 8); good |= (np.abs(X - 571.5) < 14) & (np.abs(Y - 286) < 6)
    edge = np.interp(Y, [170, 200, 225, 250, 285, 310, 330, 345, 440], [16, 27, 40, 47, 48, 46, 40, 34, 30]); good &= np.abs(X - 571.5) < edge; good &= Y < 372
    out = fill(a, good); low = within(grey(lin(out)), np.ones_like(L, bool), 13); mean = np.median(low[80:150, 60:125]); out = srgb(lin(out) * np.clip((mean / np.maximum(low, 1e-3)) ** 0.72, 0.6, 2.6)[..., None])
    sharp = out + (out - blur(out, 1.3)) * 0.45; alpha = np.clip(blur((good | (np.abs(X - 571.5) < edge) & (Y > 235) & (Y < 335)).astype(float), 3.5) * 1.6 - 0.6, 0, 1); return np.clip(np.dstack([sharp, alpha]), 0, 1), (x0, y0)


def paint_face(por, at, x, y, theta, tone):
    """Colour for places on the skin of the head. `x` and `y` are those of the face before it was scaled."""
    a, (x0, y0) = por, at; h, w = a.shape[:2]; px = (x * METRE + MIDDLE - x0 + 0.5) / w; up = 0.0024 * bell(np.abs(x) - 0.013, 0.013) * bell(y - 1.4995, 0.0085) + 0.0016 * bell(np.abs(x) - 0.021, 0.006) * bell(y - 1.4285, 0.006); py = (EYES - (y - up - 1.481) * METRE - y0 + 0.5) / h;  # The inner ends of the brows go up a little, which takes the frown away, and so do the corners of the mouth.
    c = sample(a, px, np.clip(py, 0, 0.74)); side = ramp(np.abs(theta), np.radians(42), np.radians(66)); low = ramp(1.392 - y, 0, 0.03)
    p = np.stack([theta * 0.08, y, np.zeros_like(y)], 1); f = (noise(p * 900 + 3) - 0.5) * 0.045 + (noise(p * 170 + 9) - 0.5) * 0.06; k = np.maximum(np.maximum(side, low), 1 - c[:, 3])[:, None]; c = c[:, :3] * (1 - k) + tone * k; blush = bell(np.abs(x) - 0.040, 0.020) * bell(y - 1.452, 0.016) + 0.7 * bell(x, 0.010) * bell(y - 1.4530, 0.008)
    # Lashes and the edge of the lids, brows with grey in them, and the line between the lips, which are finer than the reference shows.
    e = np.abs(x) - 0.0272; lid = 1.4845 - 42 * (e + 0.0005) ** 2; dark = bell(y - lid, 0.0010) * ramp(0.0125 - np.abs(e), 0, 0.003) * 0.60 + bell(y - 1.4262 - 0.35 * x * x / 0.0225, 0.0009) * ramp(0.024 - np.abs(x), 0, 0.008) * 0.35; iris = ramp(0.0046 - np.hypot(e + 0.0008, y - 1.4803), 0, 0.0008); pupil = ramp(0.0019 - np.hypot(e + 0.0008, y - 1.4803), 0, 0.0007); spark = ramp(0.0009 - np.hypot(x - np.sign(x) * 0.0264 - 0.0013, y - 1.4822), 0, 0.0005); white = ramp(0.0098 - np.abs(e), 0, 0.003) * ramp(lid - y, 0.0002, 0.0012) * ramp(y - 1.4764 - 20 * e * e, 0, 0.0009)
    c = c * (1 + f[:, None]) * (1 + np.array([0.045, -0.05, -0.05]) * blush[:, None]) * (1 - np.array([0.045, 0.095, 0.105]) * ramp(1.385 - y, 0, 0.06)[:, None]); c = c * (1 - 0.75 * white[:, None]) + np.array([.66, .62, .57]) * 0.75 * white[:, None]; c = c * (1 - iris[:, None] * white[:, None]) + np.array([.27, .33, .27]) * iris[:, None] * white[:, None]; c *= 1 - 0.92 * (pupil * white)[:, None]; c = c + (np.array([.95, .93, .88]) - c) * (spark * 0.85)[:, None]; return c * (1 - dark[:, None] * np.array([.80, .90, .95]))


# --- Everything -------------------------------------------------------------------------------------------------------

PALETTE = {'brass': ((.50, .37, .17), (.72, .57, .30)), 'stem': ((.24, .21, .12), (.35, .32, .19)), 'fern': ((.17, .20, .10), (.34, .37, .20)), 'sage': ((.25, .28, .21), (.47, .51, .41)), 'lavender': ((.26, .21, .29), (.48, .41, .54)), 'straw': ((.38, .30, .16), (.66, .55, .33)), 'rust': ((.29, .15, .10), (.53, .31, .20)), 'cap': ((.30, .17, .12), (.48, .32, .22)), 'gill': ((.50, .43, .34), (.72, .65, .53)), 'moss': ((.18, .20, .09), (.37, .38, .18)), 'wool': ((.21, .20, .115), (.28, .265, .155)), 'cream': ((.50, .43, .31), (.74, .68, .55))}  # Dried, so none is as bright as in the field.
# How bright each stuff is against the generated picture, how much of its broad shade goes, relief of what is fine and of folds, and smoothness.
STUFF = {SKIN: (0.86, 0.6, 0.35, 0.3, 0.42), HAIR: (1, 0.5, 1.5, 0.8, 0.36), SHAWL: (1.40, 0.75, 1.9, 0.8, 0.12), DRESS: (1.22, 0.65, 1.0, 1.5, 0.17), LEATHER: (1.12, 0.6, 1.0, 1.0, 0.36), HAT: (1.28, 0.6, 1.4, 0.9, 0.15), BUNDLE: (1.25, 0.4, 2.0, 0.8, 0.18), PLANT: (1.25, 0.2, 1.2, 0.6, 0.20), BRASS: (1, 0, 0, 0, 0.62)}


def shade(s, T):
    """The broad light that is painted on: brightness of each kind of stuff, smoothed over the surface. A share of the mean for every corner."""
    old = (s.made == 0) & (s.kind != SKIN) | (s.made == 0) & (np.abs(s.P[s.F].mean(1)[:, 0]) > 0.2); c = np.zeros(len(s.F))
    for a in ([1 / 3] * 3, [.6, .2, .2], [.2, .6, .2], [.2, .2, .6]): q = np.einsum('i,nij->nj', a, s.U); c += grey(lin(sample(T, q[:, 0], q[:, 1]))) / 4
    out = np.ones((len(s.F), 3)); area = s.areas()
    for k in range(BRASS):
        m = np.flatnonzero(old & (s.kind == k))
        if len(m) < 40: continue
        F = s.F[m]; w = np.zeros(len(s.P)); v = w.copy(); [np.add.at(w, F[:, i], area[m]) for i in range(3)]; [np.add.at(v, F[:, i], area[m] * np.log(c[m] + 0.004)) for i in range(3)]; on_ = w > 0; v[on_] /= w[on_]; mean = neighbours(F, len(s.P))
        for _ in range(30): v = np.where(on_, 0.4 * v + 0.6 * mean(v[:, None])[:, 0], 0)
        mid = np.average(v[on_], weights=w[on_]); out[m] = np.exp(v[F] - mid)
    return out


def paint(s, U, frame, scale, T, ref, folder, name):
    """Writes the three pictures."""
    tri, bary = raster(U, SIZE); m = tri >= 0; t = tri[m]; b = bary[m].astype(float); print('    covered', round(float(m.mean()), 3)); look = lambda V: np.einsum('nk,nkc->nc', b, V[t]); src = look(s.U); P = look(s.P[s.F]); kind = s.kind[t]; made = s.made[t]; c = sample(T, src[:, 0], src[:, 1]); H = np.zeros(len(t))
    # Lace where the dress was painted into its holes, and what is darned: knitting from the middle of the back.
    q = (made == 3) | (made == 4); back = (s.kind == SHAWL) & (s.made == 0); g = s.P[s.F].mean(1); tree = s.tree(back); f = np.flatnonzero(back)
    if q.any():
        whole = [s.U[f[i]].mean(0) for i in np.flatnonzero((np.abs(g[f, 0]) < 0.12) & (g[f, 2] < -0.05) & (g[f, 1] > 1.22) & (g[f, 1] < 1.36))]; mid = np.median(whole, 0); c[q] = sample(T, mid[0] + np.mod(P[q, 0] * 0.42, 0.05) - 0.025, mid[1] + np.mod(P[q, 1] * 0.42, 0.05) - 0.025)
    # The herbs at the belt were painted on the apron as well, where they stay when the bundle swings. Plain leather from the lower part of the apron goes over them.
    q = np.flatnonzero((made == 0) & np.isin(kind, (LEATHER, PLANT)) & (P[:, 0] < -0.075) & (P[:, 0] > -0.26) & (P[:, 1] > 0.42) & (P[:, 1] < 0.93) & (P[:, 2] > 0.10)); r_, g_, b_ = c[q].T; straw = ramp(g_ / np.maximum(r_, 0.02), 0.735, 0.80) * ramp(1 - b_ / np.maximum(g_, 0.02), 0.18, 0.30)
    if len(q):
        spot = np.zeros((SIZE, SIZE)); mm_ = np.zeros((SIZE, SIZE), bool); ij = np.argwhere(m)[q]; spot[ij[:, 0], ij[:, 1]] = straw; mm_[ij[:, 0], ij[:, 1]] = True; share = np.clip(within(spot, mm_, 9)[ij[:, 0], ij[:, 1]] * 3.2 - 0.5, 0, 1); plain = np.flatnonzero((s.kind == LEATHER) & (s.made == 0) & (g[:, 1] < 0.64) & (g[:, 1] > 0.30) & (g[:, 2] > 0.15)); leather = s.tree(plain); sheet = np.zeros((96, 96, 3)); known = np.zeros((96, 96), bool)
        for a in range(96):
            for e in range(96):
                h = leather.ray_cast(Vector((-0.02 + 0.13 * a / 95, 0.445 + 0.13 * e / 95, 0.8)), Vector((0, 0, -1)))
                if h[0] is None: continue
                f_ = plain[h[2]]; A, B, C_ = s.P[s.F[f_]]; w = np.linalg.lstsq(np.stack([A, B, C_], 1), np.array(h[0]), rcond=None)[0]; uv = w @ s.U[f_]; sheet[e, a] = sample(T, uv[:1], uv[1:]); known[e, a] = True
        sheet = fill(sheet, known); fold = lambda x: 1 - np.abs(np.mod(x / 0.13, 2) - 1); new = sample(sheet, fold(P[q, 0] + 0.31), fold(P[q, 1])); grain = 1 + 0.16 * (noise(P[q] * 700) - 0.5) + 0.12 * (noise(P[q] * 260) - 0.5); c[q] = c[q] * (1 - share[:, None]) + new * grain[:, None] * share[:, None]; print('    leather over', int((share > 0.5).sum()), 'texels of painted herbs')
    L = np.ones(len(t)); sh = np.einsum('nk,nk->n', b, shade(s, T)[t])
    for k, (tone, away, *_ ) in STUFF.items(): i = (kind == k) & ((made == 0) | (made >= 3)); L[i] = tone / np.maximum(sh[i], 0.2) ** away
    base = lin(c) * L[:, None]
    # What the generator painted black, under edges and in linings, is shade as well, and occlusion does that now.
    for k in (SHAWL, DRESS, LEATHER, HAT, PLANT):
        i = (kind == k) & (made != 2); v = grey(base[i]); least = 0.50 * np.median(v) if i.any() else 0; hue = np.median(base[i][v > least], 0) / np.median(v) if i.any() else 0; lack = np.clip(1 - v / max(least, 1e-6), 0, 1)[:, None]; base[i] = base[i] * (1 - lack) + (hue * least * (0.72 + 0.28 * v[:, None] / max(least, 1e-6))) * lack
    # Hair: auburn, with grey running back from the brow, in strands.
    i = kind == HAIR; p = P[i]; x, z = p[:, 0] - grow(np.array([FACE_X, 0, 0]))[0], p[:, 2]; th = np.arctan2(x, z); wave = th * 0.10 + 0.0022 * np.sin(p[:, 1] * 95 + th * 2.5) + 0.003 * np.sin(p[:, 1] * 41 + th); st = lambda f, y: noise(np.stack([wave * f, p[:, 1] * y, np.full(len(p), 0.7)], 1)); strands = 0.72 * st(620, 14) + 0.28 * st(300, 6); part = np.clip(0.95 * bell(th, 0.95) * ramp(z, -0.03, 0.09) * (0.45 + 1.0 * st(430, 5)), 0, 0.92);  # The grey has no edge: more and more single strands of it towards the brow.
    old = grey(base[i]); old = np.clip(old / np.median(old), 0.6, 1.5) ** 0.5
    hair = lin(np.array([.40, .262, .165])) * (1 - part[:, None]) + lin(np.array([.57, .535, .49])) * part[:, None]; base[i] = hair * ((0.36 + 0.98 * strands) * old)[:, None]; H[i] = (strands - 0.5) * 0.9
    # Skin of head, neck and breast.
    i = made == 1; th, y = src[i, 0], src[i, 1]; R = head(th, y); fx = R * np.sin(th); por, at = portrait(ref); arm = (kind == SKIN) & (made == 0) & (np.abs(P[:, 0]) > 0.2); tone = np.median(srgb(base[arm]), 0); here = np.median(por[95:140, 50:135, :3].reshape(-1, 3), 0); por[..., :3] = np.clip(por[..., :3] * (tone / here) ** 0.8, 0, 1); base[i] = lin(paint_face(por, at, fx, y, th, tone)); Rf = head(th, y); flat = np.linalg.norm(P[i][:, [0, 2]] / SCALE - [FACE_X, FACE_Z / SCALE], axis=1); H[i] = np.clip(Rf - flat, -0.003, 0.003) * 1000 * 1.0
    # Swatches for plants and brass.
    i = made == 2; inside = b[i]; q = src[i]; sw = np.clip((q[:, 0] * len(SWATCH)).astype(int), 0, len(SWATCH) - 1); names = list(SWATCH); lo, hi = np.array([PALETTE[n][0] for n in names])[sw], np.array([PALETTE[n][1] for n in names])[sw]; k = np.clip(q[:, 1], 0, 1)[:, None]; base[i] = lin(lo + (hi - lo) * k) 
    img = np.zeros((SIZE, SIZE, 3)); img[m] = np.clip(base, 0.0012, 0.86)
    # The whole patch of swatches is painted, since the triangles there lie over one another.
    a, right, up = frame; Y, X = np.mgrid[0:SIZE, 0:SIZE]; q = np.stack([(X + 0.5) / SIZE, 1 - (Y + 0.5) / SIZE], -1) - a; u, v = q @ right / (right @ right), q @ up / (up @ up); box = (u > -0.01) & (u < 1.01) & (v > -0.02) & (v < 1.02); sw = np.clip((u[box] * len(SWATCH)).astype(int), 0, len(SWATCH) - 1); lo, hi = np.array([PALETTE[n][0] for n in names])[sw], np.array([PALETTE[n][1] for n in names])[sw]; img[box] = lin(lo + (hi - lo) * np.clip(v[box], 0, 1)[:, None]); cover = m | box; K = np.full((SIZE, SIZE), -1); K[m] = kind; K[box] = np.where(sw == SWATCH['brass'], BRASS, PLANT)
    # Relief.
    h = np.zeros((SIZE, SIZE)); mm = 1000 / (0.79 * SIZE / 2048) / 1000 / scale  # Millimetres of cloth in one texel.
    l = np.zeros((SIZE, SIZE)); l[m] = np.log(grey(base) + 0.01); fine, wide = l - within(l, m, 2.2), within(l, m, 2.0) - within(l, m, 13); gain = np.zeros((SIZE, SIZE, 3))
    for k, q in STUFF.items(): gain[K == k] = q[2:]
    extra = np.zeros((SIZE, SIZE)); extra[m] = H; h = (fine * gain[..., 0] + wide * gain[..., 1] * 2.2) * 1.0; h[K == HAIR] = extra[K == HAIR] * 1.1; face_ = np.zeros((SIZE, SIZE), bool); face_[m] = made == 1; h[face_] = extra[face_] / 0.62 + fine[face_] * 0.35; h[box] = 0; h = np.where(m, h, within(h, m, 1.5))
    sx = np.zeros_like(h); sy = np.zeros_like(h); ok = m & np.roll(m, 1, 1) & np.roll(m, -1, 1); sx[ok] = ((np.roll(h, -1, 1) - np.roll(h, 1, 1)) / 2)[ok]; ok = m & np.roll(m, 1, 0) & np.roll(m, -1, 0); sy[ok] = ((np.roll(h, 1, 0) - np.roll(h, -1, 0)) / 2)[ok]; soft = 1 / np.sqrt(1 + (sx ** 2 + sy ** 2) / 0.9); n = unit(np.stack([-sx * soft, -sy * soft, np.ones_like(h)], -1))
    # Mask: metal, occlusion, 1 on cloth and 0 on skin, smoothness.
    ao = occlusion(s, U); smooth = gain[..., 2] + np.clip(wide * 0.25 + fine * 0.2, -0.10, 0.10); wear = np.zeros((SIZE, SIZE)); skin = K == SKIN; shiny = np.zeros((SIZE, SIZE))
    if face_.any(): r = np.zeros(len(t)); q = made == 1; e = np.abs(fx) - 0.0272; r[q] = 0.42 * ramp(0.0098 - np.abs(e), 0, 0.003) * bell(src[q, 1] - 1.4803, 0.0035) + 0.10 * bell(fx, 0.02) * bell(src[q, 1] - 1.4256, 0.006) + 0.07 * bell(fx, 0.008) * bell(src[q, 1] - 1.455, 0.012); shiny[m] = r
    metal = np.where(K == BRASS, 0.9, 0); mask = np.stack([metal, ao, np.where(skin, 0.0, 1.0), np.clip(smooth + shiny, 0.05, 0.86)], -1)
    small = lambda a: a.reshape(SIZE // 2, 2, SIZE // 2, 2, -1).mean((1, 3)); mask = small(spread(mask, cover)); mask = np.round(mask * 31) / 31; mask[..., 1] = np.maximum(mask[..., 1], 16 / 31)
    keep(folder / f'{name}_base.jpg', srgb(spread(img, cover))); keep(folder / f'{name}_normal.jpg', spread(n, cover) * 0.5 + 0.5); keep(folder / f'{name}_mask.png', mask)
    for k in STUFF: q = img[K == k]; print('   ', ['skin', 'hair', 'shawl', 'dress', 'leather', 'hat', 'bundle', 'plants', 'brass'][k], 'colour', srgb(q.mean(0)).round(3), 'light', round(float(np.median(grey(q))), 4)) if len(q) else None
    print('    occlusion from', mask[..., 1].min().round(3), 'to', mask[..., 1].max().round(3))


def occlusion(s, U, size=512, rays=40, far=0.20):
    """How open each place is to the sky, with the arms where they hang, from 0.52 to 1."""
    tri, bary = raster(U, size); m = tri >= 0; t = tri[m]; P = np.einsum('nk,nkc->nc', bary[m].astype(float), s.P[s.F[t]]); N = np.zeros_like(s.P); f = np.cross(s.P[s.F[:, 1]] - s.P[s.F[:, 0]], s.P[s.F[:, 2]] - s.P[s.F[:, 0]]); [np.add.at(N, s.F[:, i], f) for i in range(3)]; N = unit(np.einsum('nk,nkc->nc', bary[m].astype(float), unit(N)[s.F[t]])); fn = unit(f)[t]; tree = s.tree(); k = np.arange(rays) + 0.5; r = np.sqrt(k / rays); D = np.stack([r * np.cos(k * 2.39996), r * np.sin(k * 2.39996), np.sqrt(1 - k / rays)], 1)
    a = unit(np.cross(N, np.where(np.abs(N[:, 1:2]) < 0.8, [[0, 1.0, 0]], [[1.0, 0, 0]]))); b = np.cross(N, a); out = np.ones(len(P)); O = P + fn * 0.0012; plant = np.isin(s.kind[t], (PLANT, BRASS)) & (s.made[t] == 2)
    for i in np.flatnonzero(~plant):
        o = Vector(O[i]); hit = 0.0; W = D[:, :1] * a[i] + D[:, 1:2] * b[i] + D[:, 2:] * N[i]
        for d in W:
            h = tree.ray_cast(o, Vector(d), far)[3]
            if h is not None: hit += 1 - h / far
        out[i] = 1 - hit / rays
    img = np.ones((size, size)); img[m] = out; img = within(img, m, 0.8); img = spread(np.where(m, img, 0)[..., None], m, 6)[..., 0]; k = SIZE // size; y, x = np.mgrid[0:SIZE, 0:SIZE]; return np.clip(0.52 + 0.48 * sample(img[..., None], ((x + 0.5) / SIZE).ravel(), ((y + 0.5) / SIZE).ravel())[:, 0].reshape(SIZE, SIZE) ** 1.1, 0.52, 1)
