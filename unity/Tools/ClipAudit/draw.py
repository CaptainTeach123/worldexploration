"""Plain pictures of a place as the camera of the game sees it, drawn from the exported meshes. The things in question are orange and blue."""
import math
import numpy as np
from PIL import Image
import scene as S

SUN = np.array([-0.45, 0.8, 0.4]); SUN = SUN / np.linalg.norm(SUN)


def picture(s, at, turn=0.0, d=16.0, a=None, b=None, size=(900, 600), reach=None, cut=False, person=True, trees=True, marks=(), pitch=None, region=None):
    at = np.array(at, 'f8'); g = region or S.Region(s, at[0], at[2], reach or max(9, d * 0.95), trees=trees); w, h = size; p = S.CAM if pitch is None else pitch
    cam = np.array([at[0] + math.sin(turn) * d * math.cos(p), at[1] + d * math.sin(p), at[2] + math.cos(turn) * d * math.cos(p)]); f = (at - cam) / d; right = np.cross([0, 1.0, 0], f); right /= np.linalg.norm(right); up = np.cross(f, right)
    y, x = np.mgrid[0:h, 0:w]; k = math.tan(math.radians(13)); r = f + right * ((x.ravel() + 0.5 - w / 2) / (h / 2) * k)[:, None] - up * ((y.ravel() + 0.5 - h / 2) / (h / 2) * k)[:, None]; r /= np.linalg.norm(r, axis=1, keepdims=True); o = np.repeat(cam[None], len(r), 0)
    # Front faces only, as in the game. What stands before the subject and hides it is seen through.
    who = {id(i): n for n, i in enumerate(g.items)}; same = lambda i: next((n for n, q in enumerate(g.items) if i is not None and q.group == i.group and q.index == i.index and q.name == i.name), -9); A, B = same(a), same(b); near = d - 2.5
    def skip(kk, ww, n, q):
        s_ = (n * r[kk]).sum(1) > 0
        if cut: v = (q - cam) @ f; s_ |= (np.linalg.norm(q - cam - v[:, None] * f, axis=1) < 3) & (v < d * 0.95) & (q[:, 1] > at[1] - 0.4) & (ww != -1) & (ww != A) & (ww != B)
        return s_
    t, own, n = g.through(o, r, 60, skip); hit = own > -2; q = o + r * np.where(hit, t, 0)[:, None]; light = np.clip(n @ SUN, 0, 1); sh, _, _ = g.cast(q + n * 0.01, SUN, 30); lit = light * np.where(np.isfinite(sh), 0.25, 1) * 0.75 + 0.25 + 0.1 * n[:, 1]
    c = np.full((len(r), 3), 0.08); base = np.full((len(r), 3), 0.62); base[own == -1] = (0.36, 0.40, 0.33); base[own == A] = (0.95, 0.5, 0.12); base[own == B] = (0.2, 0.5, 0.95); c[hit] = (base * lit[:, None])[hit]
    if person is not False and person is not None:
        e = np.array(at if person is True else person, 'f8'); m = np.zeros(len(r), bool); z = np.full(len(r), np.inf)
        for y0 in np.linspace(0.34, 1.46, 24): oc = cam - (e + [0, y0, 0]); bq = r @ oc; di = bq * bq - (oc @ oc - 0.34 ** 2); z = np.minimum(z, np.where(di > 0, -bq - np.sqrt(np.maximum(di, 0)), np.inf))
        m = z < np.where(hit, t, np.inf); c[m] = c[m] * 0.3 + np.array([0.1, 0.8, 0.3]) * 0.7
    for q in marks: v = np.array(q) - cam; zz = v @ f; px = int(w / 2 + v @ right / zz / k * h / 2); py = int(h / 2 - v @ up / zz / k * h / 2); yy, xx = np.ogrid[0:h, 0:w]; ring = np.abs(np.hypot(yy - py, xx - px) - 14) < 1.6; c.reshape(h, w, 3)[ring] = (1, 0, 0.2)
    return Image.fromarray((np.clip(c, 0, 1).reshape(h, w, 3) ** 0.8 * 255).astype('u1'))


def sheet(pictures, labels, across=3):
    from PIL import ImageDraw
    w, h = pictures[0].size; rows = (len(pictures) + across - 1) // across; out = Image.new('RGB', (w * across, (h + 22) * rows)); d = ImageDraw.Draw(out)
    for k, (p, l) in enumerate(zip(pictures, labels)): x, y = k % across * w, k // across * (h + 22); out.paste(p, (x, y + 22)); d.text((x + 6, y + 5), l, fill=(255, 235, 200))
    return out
