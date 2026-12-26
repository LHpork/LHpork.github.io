"""Shapes that were not made by anybody: swollen lumps out of distance fields, and vines."""
import numpy as np
from kit import *
def waves(seed, n=5, f=9):
    r = np.random.default_rng(seed); k = r.normal(0, 1, (n, 3)); k *= (f * 1.8 ** np.arange(n) / np.linalg.norm(k, axis=1))[:, None]; ph = r.uniform(0, 6.28, (n, 3)); amp = .5 ** np.arange(n)
    def g(p):
        v = 0
        for i in range(n): q = p @ k[i]; w = p @ np.roll(k[i], 1); v = v + amp[i] * np.sin(q + ph[i, 0] + 1.3 * np.sin(w * .7 + ph[i, 1]))
        return v
    return g
def blob(m, balls, seed, layer='growth', cell=.05, tint=0xA06060, rough=False, squash=(1, 1, 1), floor=False, wall=False):
    from skimage.measure import marching_cubes
    c = np.array([b[0] for b in balls], float); r = np.array([b[1] for b in balls], float); sq = np.array(squash, float); lo = (c - r[:, None] * 1.35).min(0) - cell * 2; hi = (c + r[:, None] * 1.35).max(0) + cell * 2
    if floor: lo[1] = -cell * .5
    if wall: lo[2] = -cell * .5
    n = np.ceil((hi - lo) / cell).astype(int) + 1; ax = [lo[i] + np.arange(n[i]) * cell for i in range(3)]; G = np.stack(np.meshgrid(*ax, indexing='ij'), -1).reshape(-1, 3); w = waves(seed, 4 if rough else 3, 7); k = .10 * r.mean() / .3
    def f(p):
        d = np.stack([np.linalg.norm((p - a) / sq, axis=1) - b for a, b in zip(c, r)], 1); lowest = d.min(1); e = -np.log(np.exp(-np.clip((d - lowest[:, None]) / k, 0, 60)).sum(1)) * k + lowest; return e + (.045 if rough else .02) * w(p) * min(1, r.mean() / .25)
    v = f(G).reshape(n); pos, tri, _, _ = marching_cubes(v, 0, spacing=(cell,) * 3); pos = pos + lo; e = cell * .4; g = np.stack([f(pos + e * np.eye(3)[i]) - f(pos - e * np.eye(3)[i]) for i in range(3)], 1); nr = g / (np.linalg.norm(g, axis=1)[:, None] + 1e-9); base = np.array(rgb(tint)); t = np.clip(waves(seed + 1, 3, 5)(pos) * .25 + .85 + .25 * nr[:, 1], .4, 1.4)[:, None] * base; bad = (np.cross(pos[tri[:, 1]] - pos[tri[:, 0]], pos[tri[:, 2]] - pos[tri[:, 0]]) * nr[tri[:, 0]]).sum(1) < 0; tri = tri.copy(); tri[bad] = tri[bad][:, ::-1]; m.soup(pos, nr, tri, Mat(layer, tint), t)
def smooth(p, n):
    p = np.asarray(p, float); q = np.concatenate([[2 * p[0] - p[1]], p, [2 * p[-1] - p[-2]]]); out = []
    for i in range(1, len(q) - 2):
        for t in np.linspace(0, 1, n, endpoint=False): out.append(.5 * ((2 * q[i]) + (-q[i - 1] + q[i + 1]) * t + (2 * q[i - 1] - 5 * q[i] + 4 * q[i + 1] - q[i + 2]) * t * t + (-q[i - 1] + 3 * q[i] - 3 * q[i + 1] + q[i + 2]) * t ** 3))
    return np.array(out + [q[-2]])
def vines(m, paths, r, mat):
    for i, p in enumerate(paths): m.tube(smooth(p, 4), r * (.7 + .5 * ((i * 37) % 10) / 10), P[mat] if isinstance(mat, str) else mat, 6)
