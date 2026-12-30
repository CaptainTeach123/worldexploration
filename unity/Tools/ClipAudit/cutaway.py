"""What still stands between the camera and the player after the cut, by the formula of Shaders/NightSurface.hlsl."""
import math
import numpy as np
import scene as S
from solids import away

# Game/World/Cutaway.cs: metres opened round the line of sight, outside and under a roof, and the height above which a church is lifted off.
RADIUS, INDOORS, CEILING = 3.1, 5.2, 4.4


def places(s):
    """200 points where people walk: streets, churches, bridge, road, abbey."""
    out = []; W = s.w
    def add(name, x, z):
        # Where nobody can stand, the nearest place where somebody can.
        for r in (0, 0.5, 1, 1.5, 2):
            for a in np.linspace(0, 6.2832, 9)[:-1]:
                u, v = x + math.sin(a) * r, z + math.cos(a) * r
                if all(c[9] - c[8] < 0.8 or away(c, u, v) > 0.37 for c in s.solids if abs(c[2] - u) < 30 and abs(c[3] - v) < 30): out.append((name, u, v)); return
    for z in np.linspace(-122, -28, 40): add('main street', 1.0 if int(z) % 2 else -1.2, z)
    for x in np.linspace(28, 98, 16): add('side street', x, -3.0); add('side street', -x, -3.0)
    for a in np.linspace(0, 2 * math.pi, 16, endpoint=False): add('square', math.sin(a) * 15, -3 + math.cos(a) * 15)
    churches = [i for i in s.items if i.kind == 'church']
    for c in churches:
        n = 12; d = c.shape; long = -(d.get('bays', 8) * d.get('bay', 6)) - 6
        for k in range(n): q = c.out(np.array([[0.0 if k % 3 else (3.2 if k % 2 else -3.2), 0, long * (k + 0.7) / n]]))[0]; add('church ' + c.name[-2:], q[0], q[2])
    b = W['bridge']; a = math.radians(b['yaw'])
    for k in np.linspace(-26, 26, 12): add('bridge', b['position'][0] + math.sin(a) * k, b['position'][2] + math.cos(a) * k)
    for p in s.road[np.linspace(20, len(s.road) - 30, 48).astype(int)]: add('road', p[0], p[2])
    ax, _, az = W['abbey']['centre']
    k = 0
    while len(out) < 200: k += 1; t = k * 2.4; r = 6 + (k * 1.5) % 26; add('abbey', ax + math.sin(t) * r * 0.6, az + 22 + math.cos(t) * r * 0.5)
    return out


BODY = np.array([(dx, h) for h in (0.15, 0.5, 0.9, 1.3, 1.65) for dx in (-0.2, 0, 0.2)])


def measure(s, place, turns=(0, 45, 90, 135, 180, 225, 270, 315), d=16.0):
    """Worst share of the body that stays hidden over the turns of the camera, by whom, with and without the cut."""
    name, x, z = place; g = S.Region(s, x, z, 17); y = float(s.ground.height(x, z)); t, w, n = g.cast(np.array([[x, y + 1.6, z]]), np.array([0, -1.0, 0]), 4)
    if np.isfinite(t[0]) and n[0, 1] > 0.7: y = max(y, y + 1.6 - float(t[0]))
    roof = next((i for i in g.items if i.kind == 'church' and (i.lo[[0, 2]] < [x, z]).all() and (i.hi[[0, 2]] > [x, z]).all()), None); worst = None; radius = INDOORS if roof is not None else RADIUS
    for turn in turns:
        a = math.radians(turn); cam = S.eye((x, y, z), a, d); focus = np.array([x, y + 1, z]); v = focus - cam; L = v @ v; side = np.array([math.cos(a), 0, -math.sin(a)]); q = np.array([x, y, z]) + side * BODY[:, :1] + np.array([0, 1, 0]) * BODY[:, 1:]; r = q - cam; far = np.linalg.norm(r, axis=1); r = r / far[:, None]
        # Unity shows front faces only.
        def skip(cut):
            def f(k, w, n, p):
                back = (n * r[k]).sum(1) > 0
                if not cut: return back
                along = (p - cam) @ v / L; away = np.linalg.norm(p - cam - v * along[:, None], axis=1); R = radius * (0.45 + 0.55 * np.clip(along, 0, 1)); tree = np.array([o >= 0 and g.items[o].group == 'tree' for o in w]); q_ = np.clip((0.92 - along) / 0.22, 0, 1); R = np.where(tree, np.maximum(R, 13 * along * q_ * q_ * (3 - 2 * q_)), R)
                c = np.clip((R - away) / (R * 0.38), 0, 1) * np.clip((0.965 - along) * 22, 0, 1) * np.clip((p[:, 1] - focus[1] + 0.45) * 2.2, 0, 1)
                # Houses on the side of the camera are drawn as a plan.
                home = np.array([o >= 0 and g.items[o].kind == 'house' for o in w]); rear = np.array([o >= 0 and -math.cos(math.radians(g.items[o].yaw) - a) > 0.25 for o in w]); ahead = (p[:, 0] - x) * math.sin(a) + (p[:, 2] - z) * math.cos(a); c = np.maximum(c, home * np.clip((ahead - 1.2 + 17.2 * rear) * 0.8, 0, 1) * np.clip((p[:, 1] - focus[1] + 0.1) * 1.8, 0, 1))
                if roof is not None: c = np.maximum(c, np.clip((p[:, 1] - (y + CEILING)) * 1.4, 0, 1))
                return back | ((c > 0.5) & (w != -1))
            return f
        T, W, _ = g.through(cam[None] + 0 * q, r, far - 0.25, skip(True)); hid = W > -2; T0, W0, _ = g.through(cam[None] + 0 * q, r, far - 0.25, skip(False))
        row = dict(name=name, at=np.array([x, y, z]), turn=turn, hidden=float(hid.mean()), before=float((W0 > -2).mean()), by='ground' if hid.any() and np.bincount(W[hid] + 1).argmax() == 0 else g.items[np.bincount(W[hid] + 1).argmax() - 1] if hid.any() else None)
        if worst is None or row['hidden'] > worst['hidden']: worst = row
    return worst
