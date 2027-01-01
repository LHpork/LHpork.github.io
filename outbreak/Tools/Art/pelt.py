"""Lays photographs of fur, hide and cloth on a sculpted body.

Small round pieces of the picture are put all over the skin, each turned the way the hair grows there, and melt into each other. Nothing is stretched, and no seam shows."""
import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, map_coordinates
from scipy.spatial import cKDTree
def unit(a): return a / (np.linalg.norm(a, axis=-1, keepdims=True) + 1e-9)

class Pelt:
    def __init__(s, path, tile, flow, texel, border=.1, bump=1., own=0., deep=1., ember=False, piece=.055, seed=3, over=.515):
        """tile: how much of the body the whole picture covers; flow(p): which way the hair lies; texel: how large a dot of the body's own picture is; own: how much of the photograph's colour is kept (0: only its light and dark); deep: how strong light and dark are."""
        im = Image.open(path).convert('RGB'); w, h = im.size; im = im.crop((int(w * border), int(h * border), int(w * (1 - border)), int(h * (1 - border)))); tile *= 1 - 2 * border; n = int(min(im.size[0], tile / texel * 1.15)); im = im.resize((n, n), Image.LANCZOS); a = (np.asarray(im) / 255.) ** 2.2; s.n = n; s.tile = tile; s.flow = flow; s.own = own; s.deep = deep; s.ember = ember; s.piece = piece; s.seed = seed; s.over = over
        lum = a @ [.3, .6, .1]; s.glow = np.clip((a[..., 0] - a[..., 2] * 1.6 - .05) * 3.2, 0, 1) if ember else lum * 0; even = gaussian_filter(lum, n * .09, mode='reflect') + 1e-4; ratio = lum / even * (1 - .0); s.ratio = np.clip(ratio, .12, 3.2); s.rgb = a / a.mean((0, 1)).max() if ember is None else a; s.mean = a.reshape(-1, 3).mean(0); H = np.sqrt(np.clip(s.ratio, 0, 2.5)); s.hx = np.gradient(H, axis=1) * bump * n / 300; s.hy = np.gradient(H, axis=0) * bump * n / 300
    def __call__(s, p, n, g, c):
        on = np.flatnonzero(c[:, 4] > s.over)
        if not len(on): return g, c
        P, N = p[on], n[on]; rng = np.random.default_rng(s.seed); pick = rng.permutation(len(P)); keep = []; cells = {}
        for i in pick[:60000]:      # centres of the pieces, evenly strewn
            k = tuple((P[i] / (s.piece * .75)).astype(int)); q = (k, N[i].argmax() * 2 + (N[i].max() > -N[i].min()))
            if k in cells and any(N[j] @ N[i] > .3 for j in cells[k]): continue
            cells.setdefault(k, []).append(i); keep.append(i)
        C, CN = P[keep], unit(N[keep]); F = s.flow(C); F = unit(F - CN * (F * CN).sum(1)[:, None]); X = np.cross(F, CN); off = rng.uniform(.5 - .22, .5 + .22, (len(C), 2)); K = 5; d, j = cKDTree(np.concatenate([C, CN * .05], 1)).query(np.concatenate([P, N * .05], 1), K); j = np.minimum(j, len(C) - 1); wob = .35 * np.sin(P[:, [0]] * 170 + j) * np.sin(P[:, [1]] * 190 + j * 2) * np.sin(P[:, [2]] * 180 + j * 3); w = np.exp(-((d / s.piece) ** 2 - (d[:, :1] / s.piece) ** 2) * 5 + wob * 2); w[(N[:, None] * CN[j]).sum(2) < .1] = 0; w[:, 0] += 1e-6; w /= w.sum(1, keepdims=True); out = np.zeros((len(P), 7)); G = np.zeros_like(P)
        for k in range(K):
            q = P - C[j[:, k]]; u = (off[j[:, k], 0] + (q * X[j[:, k]]).sum(1) / s.tile) * s.n; v = (off[j[:, k], 1] + (q * F[j[:, k]]).sum(1) / s.tile) * s.n; at = [v, u]; f = lambda m: map_coordinates(m, at, order=1, mode='mirror'); W = w[:, k]
            out[:, 0] += W * f(s.ratio); out[:, 1] += W * f(s.glow); G += W[:, None] * (X[j[:, k]] * f(s.hx)[:, None] + F[j[:, k]] * f(s.hy)[:, None])
            for ch in range(3): out[:, 2 + ch] += W * f(s.rgb[..., ch])
        r = out[:, :1] ** s.deep; c = c.copy(); g = g.copy(); base = c[on, :3] * r; c[on, :3] = base * (1 - s.own) + out[:, 2:5] * s.own; g[on] = unit(g[on] - G); c[on, 5] *= np.clip(.45 + .55 * out[:, 0], .3, 1); c[on, 4] = np.clip(c[on, 4] + .12 * (1 - out[:, 0]), .25, 1)
        if s.ember: c[on, 3] = out[:, 1]; c[on, :3] = np.maximum(c[on, :3], out[:, 1:2] * np.array([[.95, .30, .05]]))
        return g, c

def strips(path, rows, border=.0):
    """Photographs of things that lie across the picture on black (feathers), each pulled out to fill a whole strip. rows: so many of them, one above the other. Gives back f(u, v) -> colour (linear), light and dark of its relief."""
    im = np.asarray(Image.open(path).convert('RGB')) / 255.; h, w, _ = im.shape; out = []
    for r in range(rows):
        q = im[h * r // rows:h * (r + 1) // rows]; m = gaussian_filter(q.max(2), 1.2) > .11; cols = np.flatnonzero(m.sum(0) > 2); x0, x1 = cols[0], cols[-1]; top = np.array([np.flatnonzero(m[:, x])[0] if m[:, x].any() else -1 for x in range(x0, x1 + 1)], float); low = np.array([np.flatnonzero(m[:, x])[-1] if m[:, x].any() else -1 for x in range(x0, x1 + 1)], float); ok = top >= 0; i = np.arange(len(top)); top = gaussian_filter(np.interp(i, i[ok], top[ok]), len(i) / 150); low = gaussian_filter(np.interp(i, i[ok], low[ok]), len(i) / 150); out.append((q ** 2.2, x0, x1, top, low))
    def take(r, u, v):
        q, x0, x1, top, low = out[r]; x = np.clip(u, 0, 1) * (x1 - x0); t, l = np.interp(x, np.arange(len(top)), top), np.interp(x, np.arange(len(low)), low); y = (t + l) / 2 + np.clip(v, -1, 1) * (l - t) / 2 * .93; c = np.stack([map_coordinates(q[..., k], [y, x + x0], order=1, mode='nearest') for k in range(3)], -1); return c
    return take
