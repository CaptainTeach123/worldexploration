"""
The curve of World/day.json in Python, for pictures. Game/Day/DayCurve.cs does the same sums, and Tests/Day compares the two
through Tests/Day/Fixtures/day-samples.json, which this file writes:
    python tools/unity/detail/day.py
"""
import bisect, json, math
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
DATA = json.loads((ROOT / 'unity/Assets/LongNight/World/day.json').read_text())
ORDER = ['dawn', 'day', 'dusk', 'night']
LOG = {'sunLux', 'moonLux', 'skyNits', 'fogMetres'}


class Day:
    """`starts` are the shares of the cycle at which dawn, day, dusk and night begin."""
    def __init__(self, seconds=(45, 315, 75, 285)):
        total = sum(seconds); self.length = [s / total for s in seconds]; self.start = [sum(self.length[:i]) for i in range(4)]
        self.keys = sorted(((self.when(m), m) for m in DATA['moments']), key=lambda k: k[0]); self.t = [k[0] for k in self.keys]

    def when(self, m): i = ORDER.index(m['phase']); return self.start[i] + m['at'] * self.length[i]

    def value(self, name, t, part=None):
        n = len(self.keys); f = (lambda v: math.log2(v)) if name in LOG else (lambda v: v)
        y = [f(m[name] if part is None else m[name][part]) for _, m in self.keys]; i = bisect.bisect_right(self.t, t) - 1
        at = lambda k: (self.t[k % n] + math.floor(k / n), y[k % n])
        slope = lambda k: (at(k + 1)[1] - at(k)[1]) / (at(k + 1)[0] - at(k)[0])
        def tangent(k):
            a, b = slope(k - 1), slope(k)
            if a * b <= 0: return 0.0
            h0, h1 = at(k)[0] - at(k - 1)[0], at(k + 1)[0] - at(k)[0]; w1, w2 = 2 * h1 + h0, h1 + 2 * h0; return (w1 + w2) / (w1 / a + w2 / b)
        x0, y0 = at(i); x1, y1 = at(i + 1); h = x1 - x0; u = (t - x0) / h; m0, m1 = tangent(i) * h, tangent(i + 1) * h
        v = (2 * u ** 3 - 3 * u ** 2 + 1) * y0 + (u ** 3 - 2 * u ** 2 + u) * m0 + (3 * u ** 2 - 2 * u ** 3) * y1 + (u ** 3 - u ** 2) * m1
        return 2 ** v if name in LOG else v

    def all(self, t): return {k: ([self.value(k, t, i) for i in range(3)] if isinstance(v, list) else self.value(k, t)) for k, v in DATA['moments'][0].items() if k not in ('name', 'phase', 'at')}

    def path(self, name, t):
        """Azimuth and height in degrees, and the share of its light that gets over the horizon."""
        p = DATA[name]; a, b = self.when(p['rise']), self.when(p['set']); u = (t - a) % 1 / ((b - a) % 1)
        if u <= 0 or u >= 1: return p['azimuth'][0 if u <= 0 else 1], 0.0, 0.0
        el = p['top'] * math.sin(math.pi * u) ** 0.8; k = min(1, el / p['fade']); return p['azimuth'][0] + (p['azimuth'][1] - p['azimuth'][0]) * u, el, k * k * (3 - 2 * k)


def towards(az, el):
    """Where the light stands, in Unity's space: north is -Z and east is -X."""
    a, e = math.radians(az), math.radians(el); return (-math.sin(a) * math.cos(e), math.sin(e), -math.cos(a) * math.cos(e))


if __name__ == '__main__':
    d = Day(); rows = []
    for i in range(48):
        t = (i + 0.37) / 48; v = d.all(t); s, m = d.path('sun', t), d.path('moon', t)
        rows.append([t, v['sunLux'], v['sunColor'][1], v['moonLux'], v['skyNits'], v['skyLow'][2], v['fogMetres'], v['mist'], v['ev'], v['saturation'], v['frost'], *s, *m])
    out = ROOT / 'unity/Tests/Day/Fixtures/day-samples.json'; out.parent.mkdir(parents=True, exist_ok=True); out.write_text('{"rows":[\n' + ',\n'.join(json.dumps(r) for r in rows) + '\n]}\n')
    # A strip of numbers to look at: how bright a grey wall in the sun and in the shade comes out, against the exposure.
    for i in range(24):
        t = i / 24; v = d.all(t); s, m = d.path('sun', t), d.path('moon', t); sun = v['sunLux'] * s[2] * max(0.2, math.sin(math.radians(s[1]))); moon = v['moonLux'] * m[2] * max(0.2, math.sin(math.radians(m[1]))); k = 0.14 / math.pi / (1.2 * 2 ** v['ev']); e = v['skyNits'] * math.pi
        print(f"{t * 720 / 60:5.2f} min  sun {s[1]:5.1f} {sun:8.2f}  moon {m[1]:5.1f} {moon:5.2f}  shade {e * k:.3f}  lit {(e + sun + moon) * k:.3f}  ev {v['ev']:.2f} mist {v['mist']:.2f}")
