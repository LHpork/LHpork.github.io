"""Living shapes. A figure is a list of rounded solids that melt into each other, each on a bone. From that come: a mesh of a few thousand
triangles, two pictures that carry the fine detail (colour + glow, bend of the surface + wetness + shade), and how each point follows the bones.

Bones rest without rotation. Arms rest straight out along x, so that they can be stretched along themselves."""
import json, math, os, struct, sys, time
import numpy as np
import numba as nb
from PIL import Image
from kit import rgb, tangents, rotx, roty, rotz
CONE, BALL, BOX, RING = 0, 1, 2, 3
SMOOTH, RIBS, SKIN, FIBRE, FOLDS, CRUST, QUILT = range(7)

@nb.njit(cache=True, fastmath=True)
def hash3(x, y, z): n = (x * 374761393 + y * 668265263 + z * 1274126177) & 0xFFFFFFFF; n = ((n ^ (n >> 13)) * 1274126177) & 0xFFFFFFFF; return ((n ^ (n >> 16)) & 0xFFFF) / 65535.
@nb.njit(cache=True, fastmath=True)
def noise(x, y, z):
    i, j, k = int(math.floor(x)), int(math.floor(y)), int(math.floor(z)); u, v, w = x - i, y - j, z - k; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); w = w * w * (3 - 2 * w); r = 0.
    for a in range(2):
        for b in range(2):
            for c in range(2): r += hash3(i + a, j + b, k + c) * (u if a else 1 - u) * (v if b else 1 - v) * (w if c else 1 - w)
    return r * 2 - 1
@nb.njit(cache=True, fastmath=True)
def fbm(x, y, z, n):
    s = 0.; a = .5
    for _ in range(n): s += a * noise(x, y, z); x, y, z = x * 2.03 + 7.1, y * 2.03 - 3.7, z * 2.03 + 1.3; a *= .5
    return s
@nb.njit(cache=True, fastmath=True)
def one(q, x, y, z):
    """Distance to one solid, and how far along it (0..1) the nearest point is."""
    t = int(q[0])
    if t == CONE:
        ax, ay, az = q[1], q[2], q[3]; bx, by, bz = q[4] - ax, q[5] - ay, q[6] - az; px, py, pz = x - ax, y - ay, z - az; L = bx * bx + by * by + bz * bz + 1e-12; h = min(1., max(0., (px * bx + py * by + pz * bz) / L)); dx, dy, dz = px - bx * h, py - by * h, pz - bz * h; return math.sqrt((dx / q[9]) ** 2 + (dy / q[10]) ** 2 + (dz / q[11]) ** 2) * min(q[9], q[10], q[11]) - (q[7] + (q[8] - q[7]) * (h * h * (3 - 2 * h) if q[27] else h)), h
    px, py, pz = x - q[1], y - q[2], z - q[3]; a = q[12] * px + q[15] * py + q[18] * pz; b = q[13] * px + q[16] * py + q[19] * pz; c = q[14] * px + q[17] * py + q[20] * pz
    if t == BALL: k0 = math.sqrt((a / q[4]) ** 2 + (b / q[5]) ** 2 + (c / q[6]) ** 2); k1 = math.sqrt((a / q[4] ** 2) ** 2 + (b / q[5] ** 2) ** 2 + (c / q[6] ** 2) ** 2) + 1e-9; return k0 * (k0 - 1) / k1, (b / q[5] + 1) * .5
    if t == BOX: r = q[7]; u, v, w = abs(a) - q[4] + r, abs(b) - q[5] + r, abs(c) - q[6] + r; return math.sqrt(max(u, 0) ** 2 + max(v, 0) ** 2 + max(w, 0) ** 2) + min(max(u, v, w), 0.) - r, (b / q[5] + 1) * .5
    e = math.sqrt((a / q[9]) ** 2 + (c / q[11]) ** 2) - q[4]; return math.sqrt(e * e + (b * q[10]) ** 2) - q[5], (math.atan2(a, c) / 6.2831853 + .5)
@nb.njit(cache=True, fastmath=True)
def bump(q, x, y, z, h):
    """The fine relief of a solid, in metres outwards."""
    k = int(q[24]); f = q[25]; a = q[26]
    if k == SMOOTH: return 0.
    if k == RIBS: return a * (abs(math.sin(h * f * 3.14159265)) ** .7 - .6) + a * .15 * noise(x * 60, y * 60, z * 60)
    if k == SKIN: v = fbm(x * f, y * f, z * f, 4); w = 1 - abs(fbm(x * f * .45 + 9, y * f * .45, z * f * .45, 3)) * 2.6; return a * (v + .8 * max(0., w) ** 3)
    if k == FIBRE:      # strands that run along the limb: noise, stretched
        if q[0] == CONE: ux, uy, uz = q[4] - q[1], q[5] - q[2], q[6] - q[3]
        else: ux, uy, uz = (1., 0., 0.) if q[4] >= q[5] and q[4] >= q[6] else (0., 1., 0.) if q[5] >= q[6] else (0., 0., 1.)
        l = math.sqrt(ux * ux + uy * uy + uz * uz) + 1e-9; ux /= l; uy /= l; uz /= l; g = (x - q[1]) * ux + (y - q[2]) * uy + (z - q[3]) * uz; e = f * 9; g *= .86; X, Y, Z = (x - ux * g) * e, (y - uy * g) * e, (z - uz * g) * e; v = 1 - abs(fbm(X, Y, Z, 3)) * 2.6; return a * (max(0., v) ** 1.6 - .5 + .35 * fbm(x * 45, y * 45, z * 45, 3))
    if k == FOLDS: return a * (math.sin(h * f + fbm(x * 9, y * 9, z * 9, 2) * 5) * .5 + .6 * fbm(x * 26, y * 26, z * 26, 3))
    if k == CRUST: v = 1 - abs(fbm(x * f, y * f, z * f, 3)) * 2.2; return a * (max(0., v) ** 2 * -1.2 + .5 + .4 * fbm(x * f * 4, y * f * 4, z * f * 4, 3))
    c = math.sin(h * f * 3.14159265); return a * (abs(c) ** .5 - .55) + a * .2 * noise(x * 45, y * 45, z * 45)
@nb.njit(cache=True, fastmath=True)
def field(Q, x, y, z, detail):
    d = 1e3
    for i in range(len(Q)):
        q = Q[i]; e, h = one(q, x, y, z); k = q[21]
        if q[22] > 0:    # carved out
            t = max(0., min(1., .5 - .5 * (d + e) / k)); d = d + (-e - d) * t + k * t * (1 - t); continue
        if detail and e < .06: e -= bump(q, x, y, z, h)
        t = max(0., min(1., .5 + .5 * (d - e) / k)); d = d + (e - d) * t - k * t * (1 - t)
    return d
@nb.njit(cache=True, parallel=True, fastmath=True)
def many(Q, P, detail):
    o = np.empty(len(P), np.float32)
    for i in nb.prange(len(P)): o[i] = field(Q, P[i, 0], P[i, 1], P[i, 2], detail)
    return o
@nb.njit(cache=True, parallel=True, fastmath=True)
def grad(Q, P, e, detail):
    o = np.empty((len(P), 3), np.float32)
    for i in nb.prange(len(P)): x, y, z = P[i]; a = field(Q, x + e, y, z, detail) - field(Q, x - e, y, z, detail); b = field(Q, x, y + e, z, detail) - field(Q, x, y - e, z, detail); c = field(Q, x, y, z + e, detail) - field(Q, x, y, z - e, detail); l = math.sqrt(a * a + b * b + c * c) + 1e-9; o[i, 0] = a / l; o[i, 1] = b / l; o[i, 2] = c / l
    return o
@nb.njit(cache=True, parallel=True, fastmath=True)
def paint(Q, C, P, N):
    """Colour (3), glow, roughness, shade for points on the surface."""
    o = np.zeros((len(P), 6), np.float32)
    for i in nb.prange(len(P)):
        x, y, z = P[i]; w = 0.; low = 1e3; sf = 1.
        for j in range(len(Q)):
            if Q[j, 22] > 0: continue
            e, h = one(Q[j], x, y, z)
            if e < low: low = e; sf = Q[j, 23]
        for j in range(len(Q)):
            e, h = one(Q[j], x, y, z); q = Q[j]
            if q[22] > 0:
                if q[22] > 1: t = math.exp(-abs(e) / .006) * 6; w += t; o[i, 0] += t * C[j, 0]; o[i, 1] += t * C[j, 1]; o[i, 2] += t * C[j, 2]; o[i, 3] += t * C[j, 3]; o[i, 4] += t * C[j, 4]
                continue
            t = math.exp(-(e - low) / min(q[23], sf))
            if t < 1e-4: continue
            b = bump(q, x, y, z, h) / (q[26] + 1e-6) if q[24] else 0.; v = fbm(x * 11 + j, y * 11, z * 11, 4); m = max(0., min(1., .5 + v * 1.5 - b * .35)) * C[j, 8]; s = 1 + b * .22; w += t
            for c in range(3): o[i, c] += t * max(0., (C[j, c] * (1 - m) + C[j, 5 + c] * m) * s)
            o[i, 3] += t * C[j, 3] * (max(0., min(1., .55 - b * .9)) if C[j, 9] else 1.); o[i, 4] += t * max(.08, min(1., C[j, 4] + v * .14 - b * .05))
        for c in range(5): o[i, c] /= w
        s = 0.; t = .008; u = 1.
        for _ in range(5): s += u * max(0., (t - field(Q, x + N[i, 0] * t, y + N[i, 1] * t, z + N[i, 2] * t, 0)) / t); t *= 2.1; u *= .8
        o[i, 5] = max(0., min(1., 1 - s * .42))
    return o
@nb.njit(cache=True, parallel=True, fastmath=True)
def land(Q, P, N, h):
    """From just above the rough mesh down to the finely shaped surface."""
    o = P.copy()
    for i in nb.prange(len(P)):
        t = h; x, y, z = P[i]; a, b, c = N[i]; ok = False
        for _ in range(48):
            d = field(Q, x + a * t, y + b * t, z + c * t, 1)
            if abs(d) < 2e-4: ok = True; break
            t -= d * .7
            if t < -h: break
        if ok: o[i, 0] = x + a * t; o[i, 1] = y + b * t; o[i, 2] = z + c * t
    return o
@nb.njit(cache=True)
def texels(tri, uv, size, pos, nrm, tan, P, N, T, S):
    for t in range(len(tri)):
        a, b, c = tri[t]; ax, ay, bx, by, cx, cy = uv[a, 0] * size, uv[a, 1] * size, uv[b, 0] * size, uv[b, 1] * size, uv[c, 0] * size, uv[c, 1] * size; d = (bx - ax) * (cy - ay) - (cx - ax) * (by - ay)
        if abs(d) < 1e-9: continue
        for y in range(max(0, int(min(ay, by, cy) - 1)), min(size, int(max(ay, by, cy) + 2))):
            for x in range(max(0, int(min(ax, bx, cx) - 1)), min(size, int(max(ax, bx, cx) + 2))):
                px, py = x + .5, y + .5; u = ((px - ax) * (cy - ay) - (cx - ax) * (py - ay)) / d; v = ((bx - ax) * (py - ay) - (px - ax) * (by - ay)) / d; w = 1 - u - v; out = -min(u, v, w)
                if out > .35 or out * math.sqrt(abs(d)) > 1.6: continue
                g = y * size + x
                if S[g] <= max(out, 0) and S[g] < 1e8: continue
                S[g] = max(out, 0)
                for i in range(3): P[g, i] = pos[a, i] * w + pos[b, i] * u + pos[c, i] * v; N[g, i] = nrm[a, i] * w + nrm[b, i] * u + nrm[c, i] * v
                for i in range(4): T[g, i] = tan[a, i] * w + tan[b, i] * u + tan[c, i] * v if i < 3 else tan[a, 3]

class Figure:
    def __init__(s): s.q, s.c, s.b, s.bones, s.nb = [], [], [], {}, []; s.blades, s.rows, s.pelt, s.share, s.coat = [], [], None, .86, None; s.now = None; s.st = dict(c=0x808080, c2=None, mix=0, glow=0, rough=.6, k=.03, soft=.012, rel=(SMOOTH, 1, 0), pulse=0)
    def bone(s, name, p, parent=None): s.bones[name] = len(s.nb); s.nb.append((name, tuple(p), s.bones[parent] if parent else -1)); s.now = name
    def on(s, name): s.now = name; return s
    def style(s, *sets, **k): [s.st.update(d) for d in sets]; s.st = {**s.st, **k}; return s
    def _put(s, t, v, **k):
        st = {**s.st, **k}; q = np.zeros(28); q[0] = t; q[1:1 + len(v)] = v; q[9:12] = st.get('sq', (1, 1, 1)); R = np.asarray(st.get('rot', np.eye(3))); q[12:21] = R.reshape(-1); q[21] = max(1e-4, st['k']); q[22] = st.get('cut', 0); q[23] = st['soft']; q[24:27] = st['rel']; q[27] = st.get('swell', 0); col = lambda c: rgb(c) if isinstance(c, int) else c; c = col(st['c']); c2 = col(st['c2']) if st['c2'] is not None else c; s.q.append(q); s.c.append([*c, st['glow'], st['rough'], *c2, st['mix'], st['pulse']]); s.b.append(s.bones[k.get('bone', s.now)])
    def limb(s, a, b, ra, rb, /, **k): s._put(CONE, [*a, *b, ra, rb], **k)
    def ball(s, at, r, /, **k): r = (r,) * 3 if np.isscalar(r) else r; s._put(BALL, [*at, *r], **k)
    def box(s, at, h, r=.01, /, **k): s._put(BOX, [*at, *h, r], **k)
    def ring(s, at, R, r, /, **k): s._put(RING, [*at, R, r], **k)
    def cut(s, how, /, *a, **k): getattr(s, how)(*a, **{'cut': 1, **k})
    def path(s, pts, r, /, **k):
        r = np.linspace(r[0], r[1], len(pts)) if not np.isscalar(r) else [r] * len(pts)
        for i in range(len(pts) - 1): s.limb(pts[i], pts[i + 1], r[i], r[i + 1], **k)
    def blade(s, pts, half, side, hang, row=0, cup=.12):
        """A feather or a strip of cloth: a thin leaf along points, seen from both sides. half: how wide it is at each point; side: across it; hang: for each point the bones it follows, [(bone, weight), ...]; row: which of the painted rows it wears."""
        p = np.asarray(pts, float); n = len(p); w = np.broadcast_to(np.asarray(half, float), n); d = np.gradient(p, axis=0); d /= np.linalg.norm(d, axis=1)[:, None] + 1e-9; x = np.broadcast_to(np.asarray(side, float), (n, 3)); x = x - d * (x * d).sum(1)[:, None]; x /= np.linalg.norm(x, axis=1)[:, None] + 1e-9; s.blades.append((p, w, x, np.cross(x, d), [[(s.bones[b], k) for b, k in h] for h in hang], row, cup))
    def tufts(s, pos, nr, uv, tri, top, ww, size):
        """Fur that stands off the body: each tuft is a slip of the skin's own picture, lifted at its tip, so that colour and hair run on into it. s.coat: (how many, flow(p), length(p, n), how far it lifts)."""
        many_, flow, long, lift = s.coat; rng = np.random.default_rng(5); a, b, c = pos[tri[:, 0]], pos[tri[:, 1]], pos[tri[:, 2]]; area = np.linalg.norm(np.cross(b - a, c - a), axis=1); mid = (a + b + c) / 3; l = long(mid, nr[tri].mean(1)); p = area * np.clip(l, 0, 1) ** .25 * (l > .008); i = rng.choice(len(tri), many_ * 2, p=p / p.sum()); q = rng.dirichlet((1, 1, 1), len(i)); mix = lambda m: (m[tri[i]] * q[..., None]).sum(1); P, N, U = mix(pos), mix(nr), mix(uv); N /= np.linalg.norm(N, axis=1)[:, None]; F = flow(P); F = F - N * (F * N).sum(1)[:, None]; F /= np.linalg.norm(F, axis=1)[:, None] + 1e-9; F += np.cross(N, F) * rng.normal(0, .22, (len(i), 1)); L = long(P, N) * rng.uniform(.6, 1.25, len(i)); X = np.cross(F, N); X /= np.linalg.norm(X, axis=1)[:, None]; w = L * rng.uniform(.15, .24, len(i))
        e1, e2, u0 = pos[tri[i, 1]] - pos[tri[i, 0]], pos[tri[i, 2]] - pos[tri[i, 0]], uv[tri[i, 0]]; d1, d2 = uv[tri[i, 1]] - u0, uv[tri[i, 2]] - u0
        def to(d):      # a step on the skin as a step in its picture
            A, B, C, D, E = (e1 * e1).sum(1), (e1 * e2).sum(1), (e2 * e2).sum(1), (d * e1).sum(1), (d * e2).sum(1); det = A * C - B * B + 1e-18; return d1 * ((C * D - B * E) / det)[:, None] + d2 * ((A * E - B * D) / det)[:, None]
        near = np.zeros((size * size, 3)); z = np.full(size * size, 1e9); texels(tri, uv.astype(float), size, pos, nr, np.zeros((len(pos), 4)), near, np.zeros((size * size, 3)), np.zeros((size * size, 4)), z); un, us = to(F), to(X); slip = []
        for along, across in ((0, -1), (0, 1), (.55, -.8), (.55, .8), (1., 0)): slip.append((P + F * (L * along * .93)[:, None] + X * (w * across)[:, None] + N * (L * lift * along ** 1.5 - .004 * (along == 0))[:, None], U + un * (L * along * .8)[:, None] + us * (w * across)[:, None], along))
        good = np.ones(len(i), bool)
        for g, t, along in slip: k = np.clip((t * size).astype(int), 0, size - 1); k = k[:, 1] * size + k[:, 0]; good &= (z[k] < 1e8) & (np.linalg.norm(near[k] - P, axis=1) < L * 1.5 + .01)
        k = np.flatnonzero(good)[:many_]; n = len(k); pick = top[tri[i[k], q[k].argmax(1)]], ww[tri[i[k], q[k].argmax(1)]]; rep = lambda m: np.repeat(m, 5, 0); t = np.array([[0, 2, 1], [1, 2, 3], [2, 4, 3]]); t = np.concatenate([t, t[:, ::-1]]); nn = np.stack([N[k] + F[k] * .25 * g[2] + X[k] * x for g, x in zip(slip, (-.3, .3, -.3, .3, 0))], 1).reshape(-1, 3)
        return np.stack([g[0][k] for g in slip], 1).reshape(-1, 3), nn / np.linalg.norm(nn, axis=1)[:, None], np.stack([g[1][k] for g in slip], 1).reshape(-1, 2), rep(pick[0]), rep(pick[1]), (t[None] + np.arange(n)[:, None, None] * 5).reshape(-1, 3)
    def leaves(s, used):
        """The points and triangles of all blades; their pictures lie in rows above `used`."""
        P, N, U, I, W, T = [], [], [], [], [], []; rows = max(1, len(s.rows)); high = (1 - used) / rows
        for p, w, x, up, hang, row, cup in s.blades:
            n = len(p); u = np.linspace(.004, .996, n)
            for face in (1, -1):
                o = sum(map(len, P)); pts = np.stack([p - x * w[:, None], p + up * (w * cup)[:, None], p + x * w[:, None]], 1).reshape(-1, 3); nr = np.stack([up - x * cup * 1.6, up, up + x * cup * 1.6], 1).reshape(-1, 3) * face; P.append(pts + nr * .0006); N.append(nr / np.linalg.norm(nr, axis=1)[:, None]); U.append(np.stack([np.repeat(u, 3), np.tile([used + high * (row + .05), used + high * (row + .5), used + high * (row + .95)], n)], 1)); b, k = np.zeros((n, 4), int), np.zeros((n, 4))
                for i, h in enumerate(hang):
                    for j, (q, v) in enumerate(h[:4]): b[i, j] = q; k[i, j] = v
                I.append(np.repeat(b, 3, 0)); W.append(np.repeat(k / k.sum(1, keepdims=True), 3, 0))
                for i in range(n - 1):
                    for c in range(2): a = o + i * 3 + c; q = [(a, a + 3, a + 1), (a + 1, a + 3, a + 4)]; T += [t if face > 0 else t[::-1] for t in q]
        T = np.array(T); P, N, U, I, W = map(np.concatenate, (P, N, U, I, W)); f = np.cross(P[T[:, 1]] - P[T[:, 0]], P[T[:, 2]] - P[T[:, 0]]); wrong = (f * N[T].mean(1)).sum(1) < 0; T[wrong] = T[wrong][:, ::-1]; return P, N, U, I, W, T
    def build(s, out, name, tris=8000, cell=.008, size=1024, first=(), mask=False, parts=None, scale=1.):
        """scale: how many times larger it is written than it was sculpted. first: bones whose triangles come first in the file, so that they can be drawn alone (one's own arms)."""
        from skimage.measure import marching_cubes
        import pyfqmr, xatlas
        t0 = time.time(); Q = np.array(s.q); C = np.array(s.c); B = np.array(s.b); lo, hi = [], []
        for q in Q:
            if q[22] > 0: continue
            r = max(q[7], q[8]) if q[0] == CONE else max(q[4:7]) if q[0] != RING else q[4] + q[5]; p = np.array([q[1:4], q[4:7]]) if q[0] == CONE else q[1:4][None]; r *= max(1, *q[9:12]); lo.append(p.min(0) - r); hi.append(p.max(0) + r)
        lo, hi = np.min(lo, 0) - .03, np.max(hi, 0) + .03; n = np.ceil((hi - lo) / cell / 4).astype(int) * 4 + 1; ax = [lo[i] + np.arange(n[i]) * cell for i in range(3)]; G = np.stack(np.meshgrid(*[a[::4] for a in ax], indexing='ij'), -1).reshape(-1, 3); v = many(Q, G, 0).reshape([len(a[::4]) for a in ax]); full = np.repeat(np.repeat(np.repeat(v, 4, 0), 4, 1), 4, 2)[:n[0], :n[1], :n[2]]; full = full.copy(); near = np.abs(full) < cell * 9; idx = np.argwhere(near); full[near] = many(Q, lo + idx * cell, 0); pos, tri, _, _ = marching_cubes(full, 0, spacing=(cell,) * 3); pos = pos + lo; m = pyfqmr.Simplify(); m.setMesh(pos, tri[:, ::-1]); m.simplify_mesh(target_count=tris, aggressiveness=5, preserve_border=True, verbose=False); pos, tri, _ = m.getMesh(); pos = pos.astype(np.float64); tri = tri.astype(np.int64)
        for _ in range(3): pos -= grad(Q, pos, .004, 0) * many(Q, pos, 0)[:, None] * .8
        if len(first): keep = None
        nr = grad(Q, pos, .010, 0); f = np.cross(pos[tri[:, 1]] - pos[tri[:, 0]], pos[tri[:, 2]] - pos[tri[:, 0]]); wrong = (f * nr[tri].mean(1)).sum(1) < 0; tri = tri[:, ::-1] if wrong.mean() > .5 else tri
        at = xatlas.Atlas(); at.add_mesh(pos.astype(np.float32), tri.astype(np.uint32), nr.astype(np.float32)); co = xatlas.ChartOptions(); co.max_cost = 4.; po = xatlas.PackOptions(); po.resolution = size; po.padding = 3; po.bilinear = True; at.generate(co, po); vm, ti, uv = at[0]; ti = ti.astype(np.int64); pos, nr = pos[vm], nr[vm]; uv = np.clip(uv * [at.width, at.height] / size, 0, 1) if max(at.width, at.height) <= size else uv * [at.width, at.height] / max(at.width, at.height)
        used = s.share if s.blades else 1.; uv = uv * [1, used]
        # weights
        w = np.zeros((len(pos), len(s.nb)))
        D = np.full((len(pos), len(s.nb)), 1e3); S = np.full(len(s.nb), .02)
        for j, q in enumerate(Q):
            if q[22] > 0: continue
            e = ones(q, pos); D[:, B[j]] = np.minimum(D[:, B[j]], e); S[B[j]] = min(S[B[j]], q[23] * 1.6)
        low = D.min(1, keepdims=True); w = np.exp(-(D - low) / (np.minimum(S[None], S[D.argmin(1)][:, None]) + .004)); top = np.argsort(-w, 1)[:, :4]; ww = np.take_along_axis(w, top, 1); ww[ww < .04] = 0; ww /= ww.sum(1, keepdims=True)
        # order
        main = top[np.arange(len(top)), 0]; arm = 0
        if first: F = np.isin(main, [s.bones[b] for b in first]); inn = F[ti].all(1); ti = np.concatenate([ti[inn], ti[~inn]]); arm = int(inn.sum())
        solid = len(ti)
        if s.blades: bp, bn, bu, bb, bw, bt = s.leaves(used); ti = np.concatenate([ti, bt + len(pos)]); pos, nr, uv, top, ww = np.concatenate([pos, bp]), np.concatenate([nr, bn]), np.concatenate([uv, bu]), np.concatenate([top, bb]), np.concatenate([ww, bw])
        if s.coat: cp, cn, cu, cb, cw, ct = s.tufts(pos, nr, uv, ti[:solid], top, ww, size); ti = np.concatenate([ti, ct + len(pos)]); pos, nr, uv, top, ww = np.concatenate([pos, cp]), np.concatenate([nr, cn]), np.concatenate([uv, cu]), np.concatenate([top, cb]), np.concatenate([ww, cw])
        tt, tw = tangents(pos, nr, np.concatenate([uv, np.zeros((len(uv), 1))], 1), ti); tan = np.concatenate([tt, np.where(tw < 0, -1, 1)[:, None]], 1)
        n2 = size * size; P, N, T = np.zeros((n2, 3)), np.zeros((n2, 3)), np.zeros((n2, 4)); Z = np.full(n2, 1e9); texels(ti[:solid], uv.astype(float), size, pos, nr, tan, P, N, T, Z); ok = np.flatnonzero(Z < 1e8); p, nn, t = P[ok], N[ok], T[ok]; nn /= np.linalg.norm(nn, axis=1)[:, None]; hit = land(Q, p, nn, .02); g = grad(Q, hit, .0016, 1); c = paint(Q, C, hit, g); g, c = s.pelt(hit, nn, g, c) if s.pelt else (g, c); tx = t[:, :3] - nn * (t[:, :3] * nn).sum(1)[:, None]; tx /= np.linalg.norm(tx, axis=1)[:, None] + 1e-9; bt = np.cross(nn, tx) * t[:, 3:]; a = np.zeros((size, size, 4), np.uint8); b = np.zeros((size, size, 4), np.uint8); b[..., :2] = 128; b[..., 2] = 200; b[..., 3] = 255
        A = np.concatenate([np.sqrt(np.clip(c[:, :3], 0, 1)) if not mask else np.clip(c[:, :3], 0, 1), np.clip(c[:, 3:4], 0, 1)], 1); BB = np.stack([(g * tx).sum(1) * .5 + .5, (g * bt).sum(1) * .5 + .5, np.clip(c[:, 4], 0, 1), c[:, 5]], 1); yy, xx = ok // size, ok % size; a[yy, xx] = np.round(A * 255); b[yy, xx] = np.round(np.clip(BB, 0, 1) * 255); done = np.zeros((size, size), bool); done[yy, xx] = True
        for _ in range(6):      # colours run over the edges of the charts, for the smaller mip levels
            for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)): s2 = np.roll(done, (dy, dx), (0, 1)) & ~done; a[s2] = np.roll(a, (dy, dx), (0, 1))[s2]; b[s2] = np.roll(b, (dy, dx), (0, 1))[s2]; done |= s2
        for i, paints in enumerate(s.rows):      # the painted rows: along the leaf from left to right, across it from bottom to top
            y0, y1 = int(size * (used + (1 - used) * i / len(s.rows))), int(size * (used + (1 - used) * (i + 1) / len(s.rows))); u, v = np.meshgrid((np.arange(size) + .5) / size, np.linspace(-1.11, 1.11, y1 - y0)); col, glow, nx, ny, rough, shade = paints(u, v); a[y0:y1] = np.round(np.clip(np.concatenate([np.sqrt(np.clip(col, 0, 1)), glow[..., None]], -1), 0, 1) * 255); b[y0:y1] = np.round(np.clip(np.stack([nx * .5 + .5, ny * .5 + .5, rough, shade], -1), 0, 1) * 255)
        os.makedirs(out, exist_ok=True); Image.fromarray(a[::-1]).save(os.path.join(out, name + '_a.png')); Image.fromarray(b[::-1]).save(os.path.join(out, name + '_b.png')); write(os.path.join(out, name + '.obfig'), pos * scale, nr, tan, uv, top, ww, ti, [(b, tuple(np.array(q) * scale), k) for b, q, k in s.nb], arm); print(f'{name}: {len(ti)} triangles, {len(pos)} points, {len(s.nb)} bones, {len(Q)} solids, {time.time() - t0:.1f}s', flush=True)
@nb.njit(cache=True)
def ones(q, P):
    o = np.empty(len(P))
    for i in range(len(P)): o[i] = one(q, P[i, 0], P[i, 1], P[i, 2])[0]
    return o
def write(path, pos, nr, tan, uv, bi, bw, tri, bones, arm):
    """'OBF1', points, indices, bones, indices that belong to the arms, bounds; points of 32 bytes; indices of 2 bytes; bones: name (16 bytes), parent, place."""
    n = len(pos); v = np.zeros(n, np.dtype([('p', '<f4', 3), ('n', 'i1', 4), ('t', 'i1', 4), ('u', '<u2', 2), ('i', 'u1', 4), ('w', 'u1', 4)])); v['p'] = pos; v['n'][:, :3] = np.round(nr * 127); v['t'][:, :3] = np.round(tan[:, :3] * 127); v['t'][:, 3] = np.where(tan[:, 3] < 0, -127, 127); v['u'] = np.round(np.clip(uv, 0, 1) * 65535); w = np.round(bw * 255).astype(int); w[:, 0] += 255 - w.sum(1); v['i'] = np.where(w > 0, bi, 0); v['w'] = w
    with open(path, 'wb') as f: f.write(struct.pack('<4sIIII6f', b'OBF1', n, tri.size, len(bones), arm * 3, *pos.min(0), *pos.max(0))); f.write(v.tobytes()); f.write(tri.astype('<u2').tobytes()); [f.write(struct.pack('<16si3f', b.encode()[:16], p, *c)) for b, c, p in bones]
