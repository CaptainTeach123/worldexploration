"""
Reads the exported files back, following World/FORMAT.md and nothing else. Used by check.py and preview.py.
"""
import json, zlib
from pathlib import Path
import numpy as np

BASE = Path(__file__).resolve().parents[2] / 'unity/Assets/LongNight'


class Mesh: pass


def read(path):
    raw = Path(path).read_bytes(); assert raw[:4] == b'LNM1'
    size = int.from_bytes(raw[4:8], 'little'); d = zlib.decompress(raw[8:], -15); assert len(d) == size
    n = int.from_bytes(d[:4], 'little'); head = json.loads(d[4:4 + n]); at = 4 + n; b = np.frombuffer(d, 'u1'); lods = []

    def plane(count, width):
        nonlocal at
        v = sum(b[at + count * k: at + count * (k + 1)].astype('u8') << np.uint64(8 * k) for k in range(width)); at += count * width
        return np.cumsum(v, dtype='u8') & np.uint64((1 << (8 * width)) - 1)
    lo, size3 = np.array(head['boundsMin']), np.array(head['boundsSize'])
    for l in head['lods']:
        c = l['vertices']; m = Mesh(); m.parts = l['parts']
        m.p = np.stack([plane(c, 2) for _ in range(3)], 1) / 65535 * size3 + lo
        e = np.stack([plane(c, 2) for _ in range(2)], 1) / 65535 * 2 - 1; z = 1 - np.abs(e).sum(1); t = np.maximum(-z, 0)[:, None]
        xy = e + np.where(e >= 0, -t, t); m.n = np.column_stack([xy, z]); m.n /= np.linalg.norm(m.n, axis=1, keepdims=True)
        q = np.stack([plane(c, 2) for _ in range(2)], 1) / 65535; m.uv = np.zeros_like(q)
        for p in m.parts: s = slice(p['vertexStart'], p['vertexStart'] + p['vertexCount']); m.uv[s] = q[s] * p['uvSize'] + p['uvMin']
        col = np.stack([plane(c, 1) for _ in range(4)], 1) / 255; m.c = np.column_stack([col[:, :3] ** 2 * head['colorMax'], col[:, 3]])
        m.i = plane(l['indices'], 4).astype('i8').reshape(-1, 3); lods.append(m)
    assert at == len(d), 'bytes left over'
    return head, lods


catalog = lambda: json.loads((BASE / 'Art/Meshes/catalog.json').read_text())['meshes']
materials = lambda: json.loads((BASE / 'Art/materials.json').read_text())
