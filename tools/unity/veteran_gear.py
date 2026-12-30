"""
Makes what the Veteran carries: his rapier with its sheath, and the launcher that hangs where his left forearm was.
    python tools/unity/veteran_gear.py [folder for film strips]
Needs numpy. Writes unity/Assets/LongNight/Art/Characters/Gear/<name>.lnm as gear.py does. The rapier has its grip at the
origin and its point along +Y. The launcher has the elbow at the origin and the hook along +Y, and the side of the thumb at +Z.
"hook_arm_out" is the same while the hook is out. With a folder it also writes the plain form that Tests/Motion/Strips draws.
"""
import math, sys, uuid
from pathlib import Path
import numpy as np
sys.path.insert(0, str(Path(__file__).resolve().parent))
from gear import OUT, TAU, Thing, V, sheath, unit


def rapier():
    t = Thing()
    # A long blade of a flattened diamond, stiff at the hilt and like a needle at the point.
    t.tube('steel', [(0, 0.05, 0), (0, 0.10, 0), (0, 0.45, 0), (0, 0.85, 0), (0, 0.99, 0), (0, 1.03, 0)], [0.0115, 0.0125, 0.0100, 0.0070, 0.0042, 0.0004], 4, flat=0.5)
    t.tube('iron', [(-0.115, 0.050, 0), (-0.05, 0.043, 0), (0, 0.041, 0), (0.05, 0.043, 0), (0.115, 0.050, 0)], [0.0075, 0.0055, 0.0065, 0.0055, 0.0075], 7)
    # The swept hilt: two rings round the root of the blade, and a bow over the knuckles.
    for side in (-1, 1): t.tube('iron', [(math.cos(a) * 0.036, 0.062 + math.sin(a) * 0.012 * side, math.sin(a) * 0.036 + side * 0.012) for a in np.linspace(0, TAU, 17)], 0.0036, 5, across=(0, 1, 0), caps=False)
    t.tube('iron', [(0.100, 0.046, 0), (0.092, 0.01, 0.004), (0.072, -0.04, 0.006), (0.040, -0.078, 0.004), (0.010, -0.092, 0)], 0.0042, 6)
    t.tube('iron', [(0.060, 0.044, 0), (0.045, 0.075, 0.022), (0, 0.092, 0.030), (-0.045, 0.075, 0.022), (-0.060, 0.044, 0)], 0.0036, 5)
    t.tube('leather', [(0, 0.036, 0), (0, 0.0, 0), (0, -0.045, 0), (0, -0.082, 0)], [0.0125, 0.0148, 0.0140, 0.0115], 9)
    for y in np.linspace(-0.07, 0.03, 9): t.tube('iron', [(0, y - 0.0016, 0), (0, y, 0), (0, y + 0.0016, 0)], [0.0140, 0.0158, 0.0140], 9, caps=False)
    t.turned('iron', [(0.002, -0.128), (0.014, -0.124), (0.021, -0.110), (0.017, -0.094), (0.008, -0.084)], 10)
    t.save('rapier')
    sheath('rapier_sheath', (-0.10, -0.62, -0.78), (0, -0.78, 0.62), 0.085, 1.045, 0.021, 0.0105)


def claw(t, y, turn, spread, long):
    """One of four claws: out from the shank, and back again to a point."""
    o = V(math.cos(turn), 0, math.sin(turn))
    line = [V(0, y, 0) + o * 0.006, V(0, y + long * 0.20, 0) + o * spread * 0.45, V(0, y + long * 0.10, 0) + o * spread * 0.92, V(0, y - long * 0.16, 0) + o * spread * 1.10, V(0, y - long * 0.40, 0) + o * spread * 1.02]
    t.tube('iron', line, [0.0085, 0.0095, 0.0085, 0.0065, 0.0006], 6)


def launcher(is_out):
    t = Thing()
    # A cup of boiled leather over the stump, laced along the outside, with an iron rim.
    t.turned('leather', [(0.050, -0.135), (0.056, -0.12), (0.060, -0.05), (0.056, 0.02), (0.048, 0.055), (0.0, 0.058)], 14)
    for y in (-0.118, -0.045, 0.030): t.tube('iron', [(0, y - 0.010, 0), (0, y, 0), (0, y + 0.010, 0)], [0.0605, 0.0625, 0.0605] if y < 0 else [0.0555, 0.0575, 0.0545], 14, caps=False)
    for k in range(5): y = -0.10 + k * 0.030; t.tube('straw', [(-0.0600, y, -0.014), (-0.0660, y + 0.010, 0), (-0.0600, y + 0.020, 0.014)], 0.0022, 4)
    # Two cheeks of iron from the cup to the muzzle, and the stock between them.
    for x in (-1, 1): t.box('iron', (x * 0.043, 0.125, 0), (0.007, 0.19, 0.040))
    t.tube('timber', [(0, 0.05, -0.012), (0, 0.16, -0.014), (0, 0.27, -0.010)], [0.026, 0.023, 0.019], 8)
    # The drum of thin chain lies across, with a crank and a pawl.
    for x in (-0.034, 0.034): t.tube('iron', [(x - 0.004, 0.118, 0.032), (x + 0.004, 0.118, 0.032)], 0.053, 16)
    for k in range(6): x = -0.025 + k * 0.010; t.tube('steel', [(x, 0.118 + math.cos(a) * 0.040, 0.032 + math.sin(a) * 0.040) for a in np.linspace(0, TAU, 15)], 0.0052, 5, across=(1, 0, 0), caps=False, colour=(0.45, 0.45, 0.48))
    t.tube('iron', [(0.040, 0.118, 0.032), (0.062, 0.118, 0.032), (0.064, 0.150, 0.058), (0.092, 0.152, 0.060)], [0.006, 0.0065, 0.0055, 0.0075], 6)
    # The steel bow that throws it, short and thick, and the muzzle with its ring.
    t.tube('steel', [(-0.115, 0.205, -0.008), (-0.060, 0.248, -0.008), (0, 0.262, -0.008), (0.060, 0.248, -0.008), (0.115, 0.205, -0.008)], [0.0045, 0.0085, 0.0105, 0.0085, 0.0045], 6, flat=0.7)
    t.tube('straw', [(-0.112, 0.206, -0.004), (0, 0.170, 0.006), (0.112, 0.206, -0.004)], 0.0026, 4)
    t.tube('iron', [(0, 0.225, 0.006), (0, 0.300, 0.006), (0, 0.318, 0.006)], [0.0205, 0.0205, 0.0245], 10, caps=False)
    if not is_out:
        t.tube('iron', [(0, 0.29, 0.006), (0, 0.40, 0.006), (0, 0.415, 0.006)], [0.0085, 0.0085, 0.0110], 7)
        for k in range(4): claw(t, 0.405, k * TAU / 4 + 0.4, 0.052, 0.13)
    t.save('hook_arm_out' if is_out else 'hook_arm')


def strips(folder):
    """The plain form of strip_mesh.py: triangles without shared corners, with a colour in the place of a material."""
    from lnm import read
    tone = dict(steel=(0.75, 0.76, 0.80), iron=(0.42, 0.42, 0.45), timber=(0.42, 0.30, 0.20), leather=(0.30, 0.20, 0.14), straw=(0.55, 0.45, 0.30))
    for name in ('rapier', 'rapier_sheath', 'hook_arm', 'hook_arm_out'):
        _, lods = read(OUT / f'{name}.lnm'); m = lods[0]; i = m.i.ravel(); n = len(i); c = np.ones((len(m.p), 3))
        for p in m.parts: c[p['vertexStart']:p['vertexStart'] + p['vertexCount']] = tone.get(p['material'], (0.5, 0.5, 0.5))
        joints = np.zeros((n, 4), '<i4'); weights = np.zeros((n, 4), '<f4'); weights[:, 0] = 1
        with open(Path(folder) / f'{name}.mesh', 'wb') as f: f.write(np.array([n], '<i4').tobytes()); [f.write(a.tobytes()) for a in (m.p[i].astype('<f4'), m.uv[i].astype('<f4'), (c[i] * m.c[i, :3]).astype('<f4'), joints, weights, np.full((512, 512, 3), 255, 'u1'))]


if __name__ == '__main__':
    rapier(); launcher(False); launcher(True)
    for name in ('rapier', 'rapier_sheath', 'hook_arm', 'hook_arm_out'):
        meta = OUT / f'{name}.lnm.meta'
        if not meta.exists(): meta.write_text((OUT / 'scabbard.lnm.meta').read_text().replace((OUT / 'scabbard.lnm.meta').read_text().split('guid: ')[1][:32], uuid.uuid5(uuid.NAMESPACE_URL, 'long night gear ' + name).hex, 1), newline='\n')
    if len(sys.argv) > 1: strips(sys.argv[1])
