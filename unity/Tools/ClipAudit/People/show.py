"""
Pictures of single moments: as large as in the game, close by, and close by with every part of the body in one colour.
    python show.py <work folder> <picture> <run>:<frame>[:<finding>] ...      a run is a file name in <work folder>/run without its ending
"""
import re, sys
from pathlib import Path
import numpy as np
import measure as M, draw as D
from PIL import Image
_f, _r, _g = {}, {}, {}


def figure(work, kind): return _f.setdefault(kind, None) or _f.__setitem__(kind, M.Figure(Path(work) / 'mesh', kind)) or _f[kind]
def mesh_of(name): return {'buckets': 'bucket', 'pole': 'lamp_pole'}.get(name, name)


def gear(work, name, fig=None):
    name = mesh_of(name)
    """Weapons are drawn as large as whoever holds them, as CharacterView does. The lantern keeps its size."""
    size = 1.0 if fig is None else fig.stature / 1.86; key = name, round(size, 3)
    if key not in _g: _g[key] = M.Gear(Path(work) / 'mesh', name, scale=size, step=0.018 * max(1, size))
    return _g[key]
def run_of(work, name):
    if name not in _r: _r.clear(); _r[name] = M.read(Path(work) / 'run' / f'{name}.bin')
    return _r[name]


def things_at(work, name, frame, plain=False):
    kind, weapon, lamp, programme, seed = name.split('_'); fig = figure(work, kind); run = run_of(work, name); q = run['joints'][frame]; V = fig.pose(q[:, :3], q[:, 3:]).copy(); out = D.person(fig, V, plain); w = None
    weapon = 'crook' if kind == 'saint' else weapon
    if weapon != '-' and run['flags'][frame] & 2: w = gear(work, weapon, fig); g = run['weapon'][frame]; out.append(D.gear(w, M.follow(w.P, g[:3], g[3:]), (0.9, 0.15, 0.1) if plain else None))
    if run['flags'][frame] & 4: l = gear(work, 'lantern'); g = run['lantern'][frame]; out.append(D.gear(l, M.follow(l.P, g[:3], g[3:]), (0.9, 0.7, 0.1) if plain else None))
    slope, rise = M.ground_of(programme); at, a = run['place'][frame], run['facing'][frame]
    def ground(X, Z): z = at[2] - X * np.sin(a) + Z * np.cos(a); return (slope * z if not rise else np.floor(z / 0.4) * rise) - at[1]
    out.append(D.floor(ground)); return fig, run, V, out


def seen(fig, things, target, spot, azimuth, radius):
    """Pixels, at the size of the game, in which one thing passes into another near a spot: the line that a player sees."""
    color, depth, who, at = D.shot(things, target, azimuth, size=(420, 420)); part = np.where(who >= 10 ** 6, 99, np.where(who >= 0, fig.tpart[np.clip(who, 0, len(fig.tpart) - 1)], -1)); n = 0
    near = np.linalg.norm(at - spot, axis=-1) < radius
    for a, b in ((np.s_[1:], np.s_[:-1]), ((slice(None), np.s_[1:]), (slice(None), np.s_[:-1]))): n += (near[a] & (part[a] != part[b]) & (part[a] >= 0) & (part[b] >= 0) & ((part[a] == 99) | (part[b] == 99) | (abs(part[a] - part[b]) > 0)) & (abs(depth[a] - depth[b]) < 0.012 * fig.size)).sum()
    return int(n)


def tile(work, name, frame, finding=None, size=360):
    fig, run, V, things = things_at(work, name, frame); lamp = gear(work, 'lantern') if name.split('_')[2] == '1' else None; w = 'crook' if name.startswith('saint') else name.split('_')[1]; w = gear(work, w, fig) if w != '-' and (Path(work) / f'mesh/gear_{w}.npz').exists() else None
    found = next(M.frames(fig, run, w, lamp, name.split('_')[3], which=[frame]))[1]; finding = finding or (max(found, key=lambda k: found[k][0] if k != 'cloth stretched' else 0) if found else None); hit = found.get(finding); spot = np.array(hit[2:5]) if hit else V.mean(0); target = np.array([V[:, 0].mean(), 0.5 * fig.height, V[:, 2].mean()])
    best = max(range(0, 360, 45), key=lambda a: seen(fig, things, target, spot, a, 0.16 * fig.size)); count = seen(fig, things, target, spot, best, 0.16 * fig.size)
    a = D.shot(things, target, best, distance=16 * max(1, fig.size * 0.7), size=(size, size), span=None if fig.size < 1.4 else 1.5 * fig.height)[0]; b = D.shot(things, spot, best, distance=6, pitch=25, size=(size, size), span=0.8 * fig.size)[0]; plain = things_at(work, name, frame, True)[3]; c = D.shot(plain, spot, best, distance=6, pitch=25, size=(size, size), span=0.8 * fig.size)[0]
    return D.label(np.concatenate([a, b, c], 1), [f'{name} frame {frame}: {run["names"][run["scene"][frame]]} {run["time"][frame]:.2f} s', f'{finding}: {hit[0] * 100:.1f} cm, line of {count} px' if hit else 'nothing found']), found, count


if __name__ == '__main__':
    rows = []
    for a in sys.argv[3:]: q = a.split(':'); t, found, _ = tile(sys.argv[1], q[0], int(q[1]), q[2] if len(q) > 2 else None); rows.append(np.asarray(t)); print(a, {k: round(v[0], 3) for k, v in sorted(found.items(), key=lambda x: -x[1][0])})
    if len(rows) % 2 and len(rows) > 1: rows.append(np.zeros_like(rows[0]))
    img = np.concatenate([np.concatenate(rows[i:i + (2 if len(rows) > 1 else 1)], 1) for i in range(0, len(rows), 2)]); Image.fromarray(img).save(sys.argv[2], quality=88)
