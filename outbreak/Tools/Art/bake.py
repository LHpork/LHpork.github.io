"""Works out the light of a level, for two states: with the mains on, and on the red emergency lamps. Both also hold what no power cut can touch.

  bake.py <build dir> <texture dir> <out dir> [texels per metre] [pages] [quality]

Out come, for the game:  light_mains_N.png, light_emergency_N.png   what falls on every surface (value = (texel)^2 * 4)
                         reflect_mains.png, reflect_emergency.png   what every room looks like from its middle, as 256 octahedral tiles: room * 4 + blur
                         probes.bytes                               light for what moves: ambient cubes on a grid in every room
                         rooms/<room>.obmesh, rooms/<room>_d.obmesh the meshes with their place in the light maps"""
import json, math, os, pickle, struct, sys, time
from concurrent.futures import ThreadPoolExecutor
import numpy as np
import numba as nb
from PIL import Image
from embreex import rtcore_scene as rs
from embreex.mesh_construction import TriangleMesh
import kit
from kit import *
from facility import *
RANGE = 4.0; AIR = np.array((.011, .014, .016), np.float32);     # the last bit of light that keeps black from being empty
CPUS = os.cpu_count(); T0 = time.time()
def log(*a): print(f'{time.time() - T0:6.1f}s', *a, flush=True)
MEAN = {}

@nb.njit(cache=True)
def raster(tri, st, pos, nrm, col, emi, X, Y, W, H, turn, cw, ch, page, chart, size, P, N, C, E, ID):
    for t in range(len(tri)):
        a, b, c = tri[t]; k = chart[a]; sx, sy = (H[k] if turn[k] else W[k]) / cw[k], (W[k] if turn[k] else H[k]) / ch[k]; q = np.empty((3, 2))
        for i, v in enumerate((a, b, c)): q[i, 0], q[i, 1] = st[v, 0] * sx, st[v, 1] * sy
        d = (q[1, 0] - q[0, 0]) * (q[2, 1] - q[0, 1]) - (q[2, 0] - q[0, 0]) * (q[1, 1] - q[0, 1])
        if abs(d) < 1e-9: continue
        x0, x1 = int(max(0, math.floor(q[:, 0].min() - .5))), int(min((H[k] if turn[k] else W[k]) - 1, math.ceil(q[:, 0].max()))); y0, y1 = int(max(0, math.floor(q[:, 1].min() - .5))), int(min((W[k] if turn[k] else H[k]) - 1, math.ceil(q[:, 1].max())))
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                px, py = x + .5, y + .5; u = ((px - q[0, 0]) * (q[2, 1] - q[0, 1]) - (q[2, 0] - q[0, 0]) * (py - q[0, 1])) / d; v = ((q[1, 0] - q[0, 0]) * (py - q[0, 1]) - (px - q[0, 0]) * (q[1, 1] - q[0, 1])) / d; e = -1e-4
                if u < e or v < e or u + v > 1 - e: continue
                tx, ty = (y, x) if turn[k] else (x, y); g = (page[k] * size + Y[k] + ty) * size + X[k] + tx; w = 1 - u - v; ID[g] = k
                for i in range(3): P[g, i] = pos[a, i] * w + pos[b, i] * u + pos[c, i] * v; N[g, i] = nrm[a, i] * w + nrm[b, i] * u + nrm[c, i] * v; C[g, i] = col[a, i]; E[g, i] = emi[a, i]
@nb.njit(cache=True, parallel=True)
def smooth_charts(img, ok, X, Y, W, H, page, size, sig, times):
    """Softens the light inside each chart, never across charts."""
    out = img.copy(); r = int(math.ceil(sig * 2)); g = np.exp(-np.arange(-r, r + 1) ** 2 / (2 * sig * sig))
    for k in nb.prange(len(X)):
        if W[k] < 3 and H[k] < 3: continue
        for _ in range(times):
            for ax in range(2):
                n = W[k] if ax == 0 else H[k]; m = H[k] if ax == 0 else W[k]; line = np.empty((n, 3)); good = np.empty(n)
                for j in range(m):
                    for i in range(n):
                        t = (page[k] * size + Y[k] + (j if ax == 0 else i)) * size + X[k] + (i if ax == 0 else j); good[i] = ok[t]
                        for c in range(3): line[i, c] = out[t, c]
                    for i in range(n):
                        w = 0.; s0 = 0.; s1 = 0.; s2 = 0.
                        for q in range(-r, r + 1):
                            if 0 <= i + q < n and good[i + q]: f = g[q + r]; w += f; s0 += f * line[i + q, 0]; s1 += f * line[i + q, 1]; s2 += f * line[i + q, 2]
                        t = (page[k] * size + Y[k] + (j if ax == 0 else i)) * size + X[k] + (i if ax == 0 else j)
                        if w > 0 and good[i]: out[t, 0] = s0 / w; out[t, 1] = s1 / w; out[t, 2] = s2 / w
    return out
@nb.njit(cache=True, parallel=True)
def fill(img, ok, X, Y, W, H, page, size):
    """Texels that lie inside something else take the light of their neighbours."""
    for k in nb.prange(len(X)):
        o = (page[k] * size + Y[k]) * size + X[k]; todo = 0
        for j in range(H[k]):
            for i in range(W[k]): todo += not ok[o + j * size + i]
        for _ in range(64):
            if todo == 0 or todo == W[k] * H[k]: break
            new = []
            for j in range(H[k]):
                for i in range(W[k]):
                    t = o + j * size + i
                    if ok[t]: continue
                    s = np.zeros(3); n = 0
                    for dj in range(-1, 2):
                        for di in range(-1, 2):
                            if 0 <= i + di < W[k] and 0 <= j + dj < H[k]:
                                q = o + (j + dj) * size + i + di
                                if ok[q]: s += img[q]; n += 1
                    if n: new.append((t, s[0] / n, s[1] / n, s[2] / n))
            if not new: break
            for t, a, b, c in new: img[t, 0] = a; img[t, 1] = b; img[t, 2] = c; ok[t] = True; todo -= 1
@nb.njit(cache=True, parallel=True)
def frames(n, uv, out):
    for i in nb.prange(len(n)):
        x, y, z = n[i]; r = math.sqrt(uv[i, 0]); a = uv[i, 1] * 2 * math.pi; lx, ly, lz = r * math.cos(a), r * math.sin(a), math.sqrt(max(0., 1 - uv[i, 0])); s = 1. if z >= 0 else -1.; q = -1 / (s + z); b = x * y * q
        out[i, 0] = lx * (1 + s * x * x * q) + ly * b + lz * x; out[i, 1] = lx * s * b + ly * (s + y * y * q) + lz * y; out[i, 2] = -lx * s * x - ly * y + lz * z

class Baker:
    def __init__(s, build, tex, density, size, pages, quality):
        kit.sheet(os.path.join(tex, 'decals.json')); s.L = L = pickle.load(open(os.path.join(build, 'level.pkl'), 'rb')); s.size, s.q = size, quality; alb = Image.open(os.path.join(tex, 'env_albedo.jpg')).resize((4, 4), Image.BOX); s.mean = (np.asarray(alb, float).reshape(16, 3) / 255) ** 2.2
        A = Mesh(); s.span = []; charts = []; s.owner = []
        for i, m in enumerate(L.mesh):
            for k in (m, m.D):
                if k is None: s.span.append(None); continue
                s.span.append((k, len(charts))); charts += k.charts; s.owner += [i] * len(k.charts)
        s.charts = charts
        while True:
            s.page, s.X, s.Y, s.W, s.H, s.turn, top = pack(charts, density, size)
            if len(top) <= pages: break
            density *= .975
        s.pages = pages; log(len(charts), 'charts,', round(density, 1), 'texels per metre, pages', top); s.cw = np.array([c[0] for c in charts]); s.ch = np.array([c[1] for c in charts]); n = size * size * pages; s.P = np.zeros((n, 3), np.float32); s.N = np.zeros((n, 3), np.float32); s.C = np.zeros((n, 3), np.float32); s.E = np.zeros((n, 3), np.float32); s.ID = np.full(n, -1, np.int32); s.circuit = {}
        V, I, s.tc = [], [], []; s.lm = {}; base = 0; s.triuv = []; s.tricol = []; s.triglow = []
        for i, sp in enumerate(s.span):
            if sp is None: continue
            m, c0 = sp; m.bake(); m.lm = s.uv(m, c0)
            if i % 2: continue      # decals catch light, but neither block nor give it
            idx = m.idx[0]; V.append(m.pos[0][idx]); s.triuv.append(m.lm[1][idx]); lay = m.uv[0][idx[:, 0], 2].astype(int); s.tricol.append(np.clip(m.col[0][idx[:, 0]] * s.mean[lay] * 2, 0, .85)); s.triglow.append(m.glow[0][idx[:, 0]])
        s.tv = np.concatenate(V).astype(np.float32); s.triuv = np.concatenate(s.triuv); s.tricol = np.concatenate(s.tricol).astype(np.float32); s.triglow = np.concatenate(s.triglow); s.trin = np.cross(s.tv[:, 1] - s.tv[:, 0], s.tv[:, 2] - s.tv[:, 0]); s.trin /= np.linalg.norm(s.trin, axis=1)[:, None] + 1e-12; s.emb = [rs.EmbreeScene()]; TriangleMesh(s.emb[0], s.tv); log(len(s.tv), 'triangles')
        for sp in s.span:
            if sp is None: continue
            m, c0 = sp; lay = m.uv[0][:, 2].astype(int); d = m.uv[0][0, 2] < 1 and False; col = np.clip(m.col[0] * s.mean[np.clip(lay, 0, 15)] * 2, 0, .85); raster(m.idx[0], m.st[0].astype(np.float64), m.pos[0], m.nrm[0], col.astype(np.float32), col.astype(np.float32), s.X, s.Y, s.W, s.H, s.turn, s.cw, s.ch, s.page, (m.chart[0] + c0).astype(np.int64), size, s.P, s.N, s.C, s.E, s.ID)
        s.used = s.ID >= 0; s.at = np.flatnonzero(s.used); s.N /= np.linalg.norm(s.N, axis=1)[:, None] + 1e-9; log('texels', len(s.at), 'of', n)
    def uv(s, m, c0):
        k = m.chart[0] + c0; a = m.st[0][:, 0] / s.cw[k]; b = m.st[0][:, 1] / s.ch[k]; a, b = np.where(s.turn[k], b, a), np.where(s.turn[k], a, b); w, h = s.W[k], s.H[k]; x = s.X[k] + .5 + np.clip(a, 0, 1) * (w - 1); y = s.Y[k] + .5 + np.clip(b, 0, 1) * (h - 1); return s.page[k], np.stack([x, y + s.page[k] * s.size], 1).astype(np.float32)
    def cast(s, o, d, far=None, shadow=False):
        """Many rays at once, over all cores."""
        n = len(o); step = 1 << 18; out = [None] * ((n + step - 1) // step)
        def one(i): a = slice(i * step, min(n, (i + 1) * step)); f = np.full(a.stop - a.start, 1e30, np.float32) if far is None else far[a]; out[i] = s.emb[0].run(o[a].astype(np.float32), d[a].astype(np.float32), f, query='OCCLUDED' if shadow else 'INTERSECT', output=None if shadow else 1)
        with ThreadPoolExecutor(CPUS) as x: list(x.map(one, range(len(out))))
        return np.concatenate(out) if shadow else {k: np.concatenate([q[k] for q in out]) for k in ('u', 'v', 'tfar', 'primID')}
    # ---- straight from the lamps
    def lamps(s, circuits):
        out = []
        for l in s.L.d['lights']:
            if l['circuit'] not in circuits or l['power'] <= 0: continue
            p = np.array(l['position'], float); t = l['kind']; w = l['power']; d = np.array(l['direction'], float); f = np.array((math.sin(l['yaw']), 0, math.cos(l['yaw']))); high = max(1, (s.L.R[l['room']]['max'][1] - s.L.R[l['room']]['min'][1]) / 4.5)
            if t == 'Tube': out.append((p - (0, .08, 0), f * l['length'] * .5, .06, w * .152, (0, -1, 0), 'half'))
            elif t == 'Spot': out.append((p + d * .1, f * 0, .10, w * .21 * high, d, 'spot'))
            elif t == 'Lamp': out.append((p - (0, .1, 0), f * 0, .06, w * .075, d, 'all'))
            elif t == 'Emergency': out.append((p + f * .12, np.cross(f, (0, 1, 0)) * .1, .04, w * .25, d, 'wide'))
            elif t == 'Beacon': out.append((p, f * 0, .05, w * .06, d, 'all'))
            elif t == 'Bio': out.append((p, f * 0, .2, w * .05, d, 'all'))
            elif t == 'Screen': out.append((p + f * .06, np.cross(f, (0, 1, 0)) * .3, .1, w * .16, f, 'half'))
            out[-1] += (np.array(l['color']), l['range'] * 1.5)
        return out
    def direct(s, pos, nrm, lamps, spp, rng, cube=False):
        """Light from the lamps on points with normals. spp: how many bits of each lamp are looked at."""
        out = np.zeros((len(pos), 3), np.float32); order = np.argsort(np.floor(pos[:, 0] / 4) * 4096 + np.floor(pos[:, 2] / 4), kind='stable'); pos, nrm = pos[order], nrm[order]; cell = np.floor(pos[:, 0] / 4) * 4096 + np.floor(pos[:, 2] / 4); cut = np.flatnonzero(np.diff(cell)) + 1; cut = np.concatenate([[0], cut, [len(pos)]]); lo = np.array([pos[a:b].min(0) for a, b in zip(cut[:-1], cut[1:])]); hi = np.array([pos[a:b].max(0) for a, b in zip(cut[:-1], cut[1:])]); res = np.zeros_like(out)
        for p, half, rad, power, d, kind, col, reach in lamps:
            near = np.linalg.norm(np.maximum(0, np.maximum(lo - p, p - hi)), axis=1) < reach; sel = np.concatenate([np.arange(cut[i], cut[i + 1]) for i in np.flatnonzero(near)] or [np.zeros(0, int)])
            if not len(sel): continue
            v = p - pos[sel]; good = ((v * nrm[sel]).sum(1) > -np.linalg.norm(half) - rad) & ((v * v).sum(1) < reach * reach); sel = sel[good]
            if not len(sel): continue
            got = np.zeros(len(sel), np.float32); u0 = rng.random((len(sel), 1), np.float32)
            for k in range(spp):
                j = ((k + u0) / spp * 2 - 1); q = p + half * j + rng.normal(0, .5, (len(sel), 3)).astype(np.float32) * rad; v = q - pos[sel]; r2 = (v * v).sum(1) + .02; r = np.sqrt(r2); v /= r[:, None]; c = (v * nrm[sel]).sum(1); e = -(v @ np.asarray(d, float)); shape = np.clip(e, 0, 1) * .9 + .1 if kind == 'half' else np.clip((e - .5) / .3, 0, 1) ** 1.2 if kind == 'spot' else np.clip((e + .15) / .5, 0, 1) if kind == 'wide' else 1.; x = r / reach; win = np.clip(1 - x ** 4, 0, 1) ** 2; g = np.clip(c, 0, 1) * shape * win * power / r2; w = np.flatnonzero(g > 2e-4)
                if len(w): hit = s.cast(pos[sel[w]] + nrm[sel[w]] * .006, v[w], (r[w] - .03).astype(np.float32), True); g[w[hit >= 0]] = 0; got[w] += g[w] / spp
            res[sel] += got[:, None] * col
        out[order] = res; return out
    def look(s, o, d, light, circuits, colour=True):
        """What a ray sees: the light on what it hits, times its colour, and what shines by itself. Also how far, and whether from behind."""
        h = s.cast(o, d); p = h['primID']; hit = p >= 0; q = np.where(hit, p, 0); back = hit & ((s.trin[q] * d).sum(1) > 0); w = 1 - h['u'] - h['v']; uv = s.triuv[q]; t = uv[:, 0] * w[:, None] + uv[:, 1] * h['u'][:, None] + uv[:, 2] * h['v'][:, None]; ix = np.clip(t.astype(np.int64), 0, (s.size - 1, s.size * s.pages - 1)); L = light[ix[:, 1] * s.size + ix[:, 0]] * s.tricol[q]; g = s.triglow[q]; k = np.floor(g / 16).astype(int); on = np.isin(k, circuits); L = L + (np.clip(g - k * 16, 0, 1.2) * on * .55)[:, None] * s.tricol[q]; L[~hit | back] = 0; return L, h['tfar'], back
    def solve(s, circuits, codes):
        rng = np.random.default_rng(5); lamps = s.lamps(circuits); log(circuits, len(lamps), 'lamps'); D = np.zeros((len(s.P), 3), np.float32); D[s.at] = s.direct(s.P[s.at], s.N[s.at], lamps, 4 if s.q > 1 else 2, rng); log('direct light')
        jj, ii = s.at // s.size, s.at % s.size; k = s.ID[s.at]; coarse = (((ii - s.X[k]) % 2 == 0) & (((jj - s.page[k] * s.size) - s.Y[k]) % 2 == 0)); co = s.at[coarse]; total = D.copy(); ok = s.used.copy()
        for turn, rays in ((0, 16), (1, 112 if s.q > 1 else 24)):
            n = len(co); acc = np.zeros((n, 3), np.float32); back = np.zeros(n, np.float32); lum = np.zeros((n, 3), np.float32); base = rng.random((n, 2), np.float32); step = 8
            for r in range(0, rays, step):
                o = np.repeat(co, step); u = np.empty((n * step, 2), np.float32); a = np.tile(np.arange(r, r + step), n); u[:, 0] = (np.repeat(base[:, 0], step) + a * .7548776662) % 1; u[:, 1] = (np.repeat(base[:, 1], step) + a * .5698402910) % 1; d = np.empty((n * step, 3), np.float32); frames(s.N[o], u, d); L, _, b = s.look(s.P[o] + s.N[o] * .006, d, total, codes); acc += np.minimum(L, 3).reshape(n, step, 3).sum(1); back += b.reshape(n, step).sum(1)
            acc /= np.maximum(rays - back, 1)[:, None]; bad = back > rays * .35; ind = np.zeros((len(s.P), 3), np.float32); good = np.zeros(len(s.P), bool); ind[co] = acc; good[co[~bad]] = True
            if turn == 0: s.bad = None
            inside = np.zeros(len(s.P), bool); inside[co[bad]] = True; fill(ind, good, s.X, s.Y, s.W, s.H, s.page, s.size); ind = smooth_charts(ind, good, s.X, s.Y, s.W, s.H, s.page, s.size, 2.2 if s.q > 1 else 1.8, 2); ind *= 1.55; ind[s.used] += AIR; total = D + ind; log('bounce', turn + 1)
        # whoever is buried takes over from the neighbours
        ok = s.used.copy(); ok[co[bad]] = False
        for dx, dy in ((1, 0), (0, 1), (1, 1)): t = co[bad] + dx + dy * s.size; t = t[t < len(ok)]; same = s.ID[t] == s.ID[np.minimum(t - dx - dy * s.size, len(ok) - 1)]; dark = D[t].max(1) <= 1e-4; ok[t[same & dark]] = False
        d2 = smooth_charts(D, ok, s.X, s.Y, s.W, s.H, s.page, s.size, .75, 1); total = d2 + ind; total[~ok] = 0; fill(total, ok, s.X, s.Y, s.W, s.H, s.page, s.size); return total, lamps
    # ---- for what moves
    def probes(s, states):
        """Ambient cubes. The file: per room origin, step, counts; then for every probe and state six colours (order: -x +x -y +y -z +z)."""
        rng = np.random.default_rng(9); heads, pts = [], []
        for r in s.L.R:
            lo, hi = np.array(r['min'], float), np.array(r['max'], float); d = hi - lo; n = np.maximum(1, np.ceil(d / (2.0, 1.7, 2.0)).astype(int)); n = np.minimum(n, (16, 8, 40)); step = d / n; heads.append((lo + step / 2, step, n, len(pts) and sum(len(p) for p in pts))); g = np.stack(np.meshgrid(*[np.arange(k) for k in n], indexing='ij'), -1).reshape(-1, 3); pts.append(lo + step / 2 + g * step)
        P = np.concatenate(pts).astype(np.float32); N = len(P); m = 128; i = np.arange(m) + .5; ph = np.arccos(1 - 2 * i / m); th = np.pi * (1 + 5 ** .5) * i; dirs = np.stack([np.cos(th) * np.sin(ph), np.cos(ph), np.sin(th) * np.sin(ph)], 1).astype(np.float32); out = []; axes = np.array([(-1, 0, 0), (1, 0, 0), (0, -1, 0), (0, 1, 0), (0, 0, -1), (0, 0, 1)], np.float32); W = np.clip(dirs @ axes.T, 0, None); W /= W.sum(0)
        # a probe inside something moves to the nearest open spot
        h = s.cast(np.repeat(P, m, 0), np.tile(dirs, (N, 1))); b = ((h['primID'] >= 0) & ((s.trin[np.maximum(h['primID'], 0)] * np.tile(dirs, (N, 1))).sum(1) > 0)).reshape(N, m); f = np.where(b, h['tfar'].reshape(N, m), 1e9); j = f.argmin(1); stuck = b.mean(1) > .3; P[stuck] += dirs[j[stuck]] * (np.minimum(f[np.arange(N), j], 3)[stuck] + .12)[:, None]; log(N, 'probes,', int(stuck.sum()), 'moved')
        for (light, lamps, codes) in states:
            L, _, b = s.look(np.repeat(P, m, 0), np.tile(dirs, (N, 1)), light, codes); L = np.minimum(L, 3).reshape(N, m, 3); E = np.einsum('nmc,ma->nac', L, W); E += s.direct(np.repeat(P, 6, 0), np.tile(axes, (N, 1)), lamps, 4, rng).reshape(N, 6, 3); out.append(np.clip(np.sqrt(E / RANGE) * 255 + .5, 0, 255).astype(np.uint8))
        b = struct.pack('<4sII', b'OBP1', len(heads), N)
        for o, st, n, start in heads: b += struct.pack('<6f4i', *o, *st, *[int(x) for x in n], int(start))
        return b + np.stack(out, 1).tobytes(), P
    def reflections(s, light, codes, N=128):
        """Octahedral pictures of the rooms, each in four degrees of blur."""
        def octa(n, border):    # directions of the texels; the outermost ring repeats across the edge, so that filtering finds the right neighbour
            q = (np.arange(n) + .5 - border) / (n - 2 * border) * 2 - 1; X, Y = np.meshgrid(q, q)
            fx = np.where(np.abs(X) > 1, np.sign(X) * 2 - X, X); fy = np.where(np.abs(X) > 1, -Y, Y); X2 = np.where(np.abs(fy) > 1, -fx, fx); Y2 = np.where(np.abs(fy) > 1, np.sign(fy) * 2 - fy, fy); Z = 1 - np.abs(X2) - np.abs(Y2); t = np.clip(-Z, 0, None); X3 = X2 - np.sign(X2) * t; Y3 = Y2 - np.sign(Y2) * t; v = np.stack([X3, Z, Y3], -1); return v / np.linalg.norm(v, axis=-1, keepdims=True)
        D = octa(N, 1).reshape(-1, 3).astype(np.float32); D2 = octa(48, 0).reshape(-1, 3).astype(np.float32); sheet = np.zeros((16 * N, 16 * N, 3), np.uint8); area = 1 / (np.abs(D2).sum(1) ** 3); K = []
        for p in (90, 18, 4): c = np.clip(D @ D2.T, 0, 1) ** p * area; K.append((c / c.sum(1, keepdims=True)).astype(np.float32))
        eyes = []; rng = np.random.default_rng(2)
        for i, r in enumerate(s.L.R):
            lo, hi = np.array(r['min'], float), np.array(r['max'], float); eye = (lo + hi) / 2; eye[1] = min(eye[1], lo[1] + 2.2)
            for _ in range(60):     # not inside a machine
                h = s.cast(np.tile(eye, (32, 1)), D2[::72]); b = (h['primID'] >= 0) & ((s.trin[np.maximum(h['primID'], 0)] * D2[::72]).sum(1) > 0)
                if b.mean() < .05 and np.median(h['tfar']) > min(1., (hi - lo).min() * .3): break
                eye = lo + (hi - lo) * rng.uniform(.25, .75, 3)
            eyes.append(eye.tolist())
            o = np.tile(eye, (len(D), 1)); acc = 0
            for k in range(3): d = D + rng.normal(0, .006, D.shape).astype(np.float32); L, _, _ = s.look(o, d / np.linalg.norm(d, axis=1)[:, None], light, codes); acc = acc + np.minimum(L, 4) / 3
            src, _, _ = s.look(np.tile(eye, (len(D2), 1)), D2, light, codes); src = np.minimum(src, 4)
            for j, a in enumerate([acc] + [k @ src for k in K]): y, x = divmod(i * 4 + j, 16); sheet[y * N:(y + 1) * N, x * N:(x + 1) * N] = np.clip(np.sqrt(a / RANGE) * 255 + .5, 0, 255).reshape(N, N, 3)
        return sheet, eyes
    def write(s, out, tex):
        """The images are upside down for Unity, whose first row is at the bottom."""
        os.makedirs(os.path.join(out, 'rooms'), exist_ok=True); info = {'id': s.L.d['id'], 'pages': s.pages, 'rooms': []}; states = []
        for name, circuits, codes in (('mains', ('Mains', 'Always'), (1, 3)), ('emergency', ('Emergency', 'Always'), (2, 3))):
            light, lamps = s.solve(circuits, codes); states.append((light, lamps, codes)); np.save(os.path.join(out, f'{name}.npy'), light.astype(np.float16)) if os.environ.get('KEEP') else None; im = np.clip(np.sqrt(light / RANGE) * 255 + .5, 0, 255).astype(np.uint8).reshape(s.pages, s.size, s.size, 3); [Image.fromarray(im[p][::-1]).save(os.path.join(out, f'light_{name}_{p}.png')) for p in range(s.pages)]; sheet, eyes = s.reflections(light, codes); Image.fromarray(sheet[::-1]).save(os.path.join(out, f'reflect_{name}.png')); log('reflections')
        data, _ = s.probes(states); open(os.path.join(out, 'probes.bytes'), 'wb').write(data)
        for i, r in enumerate(s.L.R):
            n = 0
            for k, sp in enumerate(s.span[i * 2:i * 2 + 2]):
                if sp is None: continue
                m, c0 = sp; page, uv = m.lm; uv = np.stack([uv[:, 0] / s.size, (uv[:, 1] % s.size) / s.size], 1); m.st = [np.zeros((m.n, 2))]
                if k: m.uv[0][:, 2] = m.uv[0][:, 2]
                n += save(os.path.join(out, 'rooms', r['name'] + ('_d' if k else '') + '.obmesh'), m, uv, 0, page)[1]
            info['rooms'].append(dict(name=r['name'], eye=eyes[i], triangles=n))
        json.dump(info, open(os.path.join(out, 'info.json'), 'w')); log('written')
if __name__ == '__main__':
    a = sys.argv; Baker(a[1], a[2], float(a[4]) if len(a) > 4 else 17, int(os.environ.get('SIZE', '2048')), int(a[5]) if len(a) > 5 else 2, int(a[6]) if len(a) > 6 else 2).write(a[3], a[2])
