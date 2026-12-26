"""The mesh builder of the art tools. Everything the game shows that stands still is put together from these shapes.

Space: x right, y up, z forward, as in Unity. A face is wound so that cross(b - a, c - a) is its outward normal.
Each face belongs to a chart: a rectangle in metres that later gets its own bit of the light map."""
import struct
import numpy as np
import json, os
SHEET = {}
def sheet(path): SHEET.update(json.load(open(path)))
LAYER = {n: i for i, n in enumerate('concrete floor paint steel rust tread grate tile rubber wood fabric plastic growth ceiling plaster corrugated'.split())}
SIZE = np.array([2.0, 2.5, 2.0, 1.0, 1.6, .9, 1.0, 1.6, 1.0, 1.6, .5, .8, 1.2, 1.2, 2.4, 2.0])
MAINS, EMERGENCY, ALWAYS = 1, 2, 3

def rgb(h): return tuple(((h >> k & 255) / 255) ** 2.2 for k in (16, 8, 0))
class Mat:
    """A layer of the texture sheet, its colour (linear), and how brightly it shines by itself (circuit, strength 0..15)."""
    __slots__ = ('layer', 'tint', 'glow')
    def __init__(s, layer, tint=(.5, .5, .5), glow=0, circuit=ALWAYS): s.layer = LAYER[layer] if isinstance(layer, str) else layer; s.tint = rgb(tint) if isinstance(tint, int) else tuple(tint); s.glow = circuit * 16 + min(glow, 15.9) if glow else 0
    def of(s, k): return Mat(s.layer, tuple(min(1, c * k) for c in s.tint))
M = Mat
P = dict(  # the palette
    charcoal=M('paint', 0x2B3034), dark=M('paint', 0x3B4348), grey=M('paint', 0x6E777B), light=M('paint', 0x9DA5A4), white=M('paint', 0xC4C8C0), blue=M('paint', 0x4B6472), deep=M('paint', 0x2D414D), teal=M('paint', 0x2F6E6C), cyan=M('paint', 0x6E9AA2),
    amber=M('paint', 0xC98A2C), yellow=M('paint', 0xC9A134), red=M('paint', 0xA03A2E), orange=M('paint', 0xB4602E), green=M('paint', 0x5C7D55), black=M('plastic', 0x16191B), rubber=M('rubber', 0x26292B), hose=M('plastic', 0x202427),
    steel=M('steel', 0xA9AEB0), iron=M('steel', 0x5B6164), brass=M('steel', 0xA5853F), copper=M('steel', 0xA5623C), rust=M('rust', 0xB0A9A0), rustdark=M('rust', 0x7A6A60), tread=M('tread', 0x6F7678), grate=M('grate', 0x7B8486),
    concrete=M('concrete', 0x83888A), slab=M('concrete', 0x6C7274), wet=M('concrete', 0x4C5456), floor=M('floor', 0x74797A), floordark=M('floor', 0x50565A), plaster=M('plaster', 0xA7ABA2), tile=M('tile', 0xB9C2BF), tiledark=M('tile', 0x5B7377), ceiling=M('ceiling', 0xA0A5A2), corr=M('corrugated', 0x6B767B), corrdark=M('corrugated', 0x42505A),
    wood=M('wood', 0x7B5D43), wooddark=M('wood', 0x4A372B), cloth=M('fabric', 0x5E6B70), clothblue=M('fabric', 0x3F5867), clothred=M('fabric', 0x6E3B35), sheet=M('fabric', 0xA9AEA8), plastic=M('plastic', 0x8D9594), plasticdark=M('plastic', 0x32383B), plasticwhite=M('plastic', 0xC2C7C1), vinyl=M('plastic', 0x77868A), growth=M('growth', 0x9A5A5E), growthdark=M('growth', 0x5C3442), sac=M('growth', 0xB9A15A), paper=M('plastic', 0xC9C3AE))

class Mesh:
    def __init__(s): s.pos, s.nrm, s.tan, s.uv, s.col, s.glow, s.chart, s.st, s.idx, s.charts, s.n, s.fine, s.D = [], [], [], [], [], [], [], [], [], [], 0, 1.0, None
    # -- the basis of everything
    def chart_of(s, w, h, fine=1.0): s.charts.append((max(w, 1e-3), max(h, 1e-3), fine * s.fine)); return len(s.charts) - 1
    def add(s, pos, nrm, tan, uv, mat, chart, st, idx, layer=None):
        pos = np.asarray(pos, np.float32); n = len(pos); f = lambda a, k: np.broadcast_to(np.asarray(a, np.float32), (n, k)); s.pos.append(pos); s.nrm.append(f(nrm, 3)); s.tan.append(f(tan, 3)); L = mat.layer
        s.uv.append(np.concatenate([np.asarray(uv, np.float32) / SIZE[L], np.full((n, 1), L, np.float32)], 1)); s.col.append(f(mat.tint, 3)); s.glow.append(np.full(n, mat.glow, np.float32)); s.chart.append(np.full(n, chart, np.int32)); s.st.append(f(st, 2)); s.idx.append(np.asarray(idx, np.int64).reshape(-1, 3) + s.n); s.n += n
    def quad(s, a, b, c, d, mat, chart=None, st=None, uv=None, normal=None):
        """a-b runs along u, a-d along v. Seen from outside: a bottom left, b bottom right in a right handed drawing; the winding is worked out."""
        a, b, c, d = (np.asarray(x, float) for x in (a, b, c, d)); u = b - a; v = d - a; w, h = np.linalg.norm(u), np.linalg.norm(v)
        if w < 1e-5 or h < 1e-5: return
        n = np.cross(u, v); n /= np.linalg.norm(n) + 1e-12; flip = normal is not None and n @ np.asarray(normal) < 0; n = -n if flip else n
        if uv is None: uv = planar((a, b, c, d), n)
        if chart is None: chart = s.chart_of(w, h); st = [(0, 0), (w, 0), (w, h), (0, h)]
        s.add([a, b, c, d], n, u / w, uv, mat, chart, st, [0, 2, 1, 0, 3, 2] if flip else [0, 1, 2, 0, 2, 3])
    def box(s, c, size, mat, bevel=.008, yaw=0, rot=None, skip='', top=None, uvo=None):
        """A box with rounded edges. c: its middle. skip: faces nobody sees, of 'xXyYzZ' (small = minus side). top: another material for the upper face."""
        c = np.asarray(c, float); h = np.abs(np.asarray(size, float)) / 2; b = min(bevel, h.min() * .45); R = rot if rot is not None else roty(yaw); uvo = np.asarray(uvo if uvo is not None else (c[0] * .37 + c[1] * .11, c[2] * .53 + c[1] * .29)); fc = {}
        for ax in range(3):
            for sg in (-1, 1):
                if 'xXyYzZ'[ax * 2 + (sg > 0)] in skip: continue
                U, V = UV[ax]; n = np.zeros(3); n[ax] = sg; u = np.zeros(3); u[U] = 1; v = np.zeros(3); v[V] = 1; hu, hv = h[U] - b, h[V] - b; o = n * h[ax]; q = np.array([o - u * hu - v * hv, o + u * hu - v * hv, o + u * hu + v * hv, o - u * hu + v * hv]); w2, h2 = 2 * hu, 2 * hv; st = np.array([(0, 0), (w2, 0), (w2, h2), (0, h2)]); ch = s.chart_of(w2, h2); m = top if top is not None and ax == 1 and sg > 0 else mat; good = np.cross(u, v) @ n > 0
                uv = np.stack([q @ u, q @ v], 1) + uvo; s.add(q @ R.T + c, R @ n, R @ u, uv, m, ch, st, [0, 1, 2, 0, 2, 3] if good else [0, 2, 1, 0, 3, 2]); fc[ax, sg] = (q, st, ch, uv, R @ u, R @ n)
        if b < .002: return
        for ax in range(3):         # the edges run along ax, between the faces of the two other axes
            j, k = (ax + 1) % 3, (ax + 2) % 3
            for sj in (-1, 1):
                for sk in (-1, 1):
                    if (j, sj) not in fc or (k, sk) not in fc: continue
                    f, g = fc[j, sj], fc[k, sk]; hi, hj, hk = h[ax] - b, h[j], h[k]
                    def p(ea, on): x = np.zeros(3); x[ax] = ea * hi; x[j] = sj * (hj if on else hj - b); x[k] = sk * (hk - b if on else hk); return x
                    q = np.array([p(-1, 1), p(1, 1), p(1, 0), p(-1, 0)]); near = [int(np.argmin(((f[0] - q[t]) ** 2).sum(1))) for t in (0, 1)]; st = f[1][[near[0], near[1], near[1], near[0]]]; uv = f[3][[near[0], near[1], near[1], near[0]]].copy(); uv[2:] += b; good = np.cross(q[1] - q[0], q[3] - q[0]); out = np.zeros(3); out[j] = sj; out[k] = sk
                    s.add(q @ R.T + c, [f[5], f[5], g[5], g[5]], f[4], uv, mat, f[2], st, [0, 1, 2, 0, 2, 3] if good @ out > 0 else [0, 2, 1, 0, 3, 2])
        for sx in (-1, 1):
            for sy in (-1, 1):
                for sz in (-1, 1):
                    if any((a, q) not in fc for a, q in ((0, sx), (1, sy), (2, sz))): continue
                    g = np.array([sx, sy, sz]); q = np.array([g * (h - b * (1 - e)) for e in np.eye(3)]); f = fc[0, sx]; near = int(np.argmin(((f[0] - q[0]) ** 2).sum(1))); good = np.cross(q[1] - q[0], q[2] - q[0]) @ g > 0; s.add(q @ R.T + c, [fc[0, sx][5], fc[1, sy][5], fc[2, sz][5]], f[4], np.tile(f[3][near], (3, 1)), mat, f[2], np.tile(f[1][near], (3, 1)), [0, 1, 2] if good else [0, 2, 1])
    def lathe(s, base, profile, mat, seg=12, axis=(0, 1, 0), smooth=False, arc=(0, 1), mats=None):
        """Turns a profile [(radius, height)...] about an axis through base. Goes from bottom to top for an outside surface."""
        base = np.asarray(base, float); ay = np.asarray(axis, float); ay = ay / np.linalg.norm(ay); ax = np.cross(ay, (0, 0, 1) if abs(ay[2]) < .9 else (1, 0, 0)); ax /= np.linalg.norm(ax); az = np.cross(ax, ay); t = np.linspace(arc[0], arc[1], seg + 1) * 2 * np.pi; ring = np.cos(t)[:, None] * ax + np.sin(t)[:, None] * az; tang = -np.sin(t)[:, None] * ax + np.cos(t)[:, None] * az; pr = np.asarray(profile, float); d = np.diff(pr, axis=0); L = np.hypot(d[:, 0], d[:, 1]); sn = np.stack([d[:, 1], -d[:, 0]], 1) / (L[:, None] + 1e-9)
        for i in range(len(d)):
            if L[i] < 1e-5: continue
            (r0, y0), (r1, y1) = pr[i], pr[i + 1]; n0 = n1 = sn[i]
            if smooth: n0 = sn[i] + (sn[i - 1] if i else 0); n1 = sn[i] + (sn[i + 1] if i + 1 < len(d) else 0); n0 = n0 / np.linalg.norm(n0); n1 = n1 / np.linalg.norm(n1)
            rm = max(r0, r1); w = rm * 2 * np.pi * (arc[1] - arc[0]); m = mats[i] if mats and mats[i] is not None else mat; u = t * rm
            if w < 1e-4: continue
            pos = np.concatenate([base + ring * r0 + ay * y0, base + ring * r1 + ay * y1]); nr = np.concatenate([ring * n0[0] + ay * n0[1], ring * n1[0] + ay * n1[1]]); st = np.concatenate([np.stack([t / t[-1] * 0 + (t - t[0]) / (t[-1] - t[0]) * w, np.zeros(seg + 1)], 1), np.stack([(t - t[0]) / (t[-1] - t[0]) * w, np.full(seg + 1, L[i])], 1)]); uv = np.concatenate([np.stack([u, np.full(seg + 1, y0 if abs(d[i, 1]) > abs(d[i, 0]) else r0)], 1), np.stack([u, np.full(seg + 1, y1 if abs(d[i, 1]) > abs(d[i, 0]) else r1)], 1)]); a = np.arange(seg); k = seg + 1
            tri = np.concatenate([np.stack([a, a + k, a + 1], 1), np.stack([a + 1, a + k, a + k + 1], 1)]); ok = np.cross(pos[tri[0, 1]] - pos[tri[0, 0]], pos[tri[0, 2]] - pos[tri[0, 0]]) @ nr[0]
            if abs(ok) < 1e-12: ok = np.cross(pos[tri[seg, 1]] - pos[tri[seg, 0]], pos[tri[seg, 2]] - pos[tri[seg, 0]]) @ nr[0]
            s.add(pos, nr, np.concatenate([tang, tang]), uv, m, s.chart_of(w, L[i]), st, tri if ok > 0 else tri[:, ::-1])
    def cyl(s, base, r, h, mat, seg=12, axis=(0, 1, 0), bevel=.006, caps='bt', top=None):
        b = min(bevel, r * .4, h * .4); p = []; m = []
        if 'b' in caps: p += [(1e-4, 0), (r - b, 0)]; m += [None, None]
        else: p += [(r, 0)]; m += [None]
        if 'b' in caps: p += [(r, b)]; m += [None]
        if 't' in caps: p += [(r, h - b), (r - b, h), (1e-4, h)]; m += [None, None]; m[-1] = top
        else: p += [(r, h)]
        s.lathe(base, p, mat, seg, axis, mats=(m + [None] * len(p))[:len(p) - 1] if top is not None else None)
    def tube(s, pts, r, mat, seg=8, caps=False):
        """A pipe or hose along points, with mitred bends."""
        p = np.asarray(pts, float); d = np.diff(p, axis=0); L = np.linalg.norm(d, axis=1); d /= L[:, None]; T = np.concatenate([d[:1], d[:-1] + d[1:], d[-1:]]); T /= np.linalg.norm(T, axis=1)[:, None]; ref = np.array((0, 1, 0)) if abs(d[0][1]) < .9 else np.array((1, 0, 0)); a = np.linspace(0, 2 * np.pi, seg + 1); rings = []; nr = []; x = np.cross(ref, d[0]); x /= np.linalg.norm(x)
        for i in range(len(p)):
            x = x - T[i] * (x @ T[i]); x /= np.linalg.norm(x); y = np.cross(T[i], x); n = np.cos(a)[:, None] * x + np.sin(a)[:, None] * y; k = 1 / max(.5, abs(T[i] @ d[min(i, len(d) - 1)])); rings.append(p[i] + n * r * (k if 0 < i < len(p) - 1 else 1)); nr.append(n)
        run = np.concatenate([[0], np.cumsum(L)]); w = 2 * np.pi * r; q = np.arange(seg); k = seg + 1
        for i in range(len(d)):
            tri = np.concatenate([np.stack([q, q + 1, q + k], 1), np.stack([q + 1, q + k + 1, q + k], 1)]); pos = np.concatenate([rings[i], rings[i + 1]]); st = np.concatenate([np.stack([a / (2 * np.pi) * w, np.zeros(k)], 1), np.stack([a / (2 * np.pi) * w, np.full(k, L[i])], 1)]); uv = np.stack([np.tile(a * r, 2), np.repeat([run[i], run[i + 1]], k)], 1); ok = np.cross(pos[tri[0, 1]] - pos[tri[0, 0]], pos[tri[0, 2]] - pos[tri[0, 0]]) @ nr[i][0]
            s.add(pos, np.concatenate([nr[i], nr[i + 1]]), d[i], uv, mat, s.chart_of(w, L[i]), st, tri if ok > 0 else tri[:, ::-1])
        if caps:
            for i, g in ((0, -1), (-1, 1)): s.disc(p[i], T[i] * g, r, mat, seg)
    def disc(s, c, n, r, mat, seg=12, r2=None):
        c = np.asarray(c, float); n = np.asarray(n, float) / np.linalg.norm(n); x = np.cross(n, (0, 1, 0) if abs(n[1]) < .9 else (1, 0, 0)); x /= np.linalg.norm(x); y = np.cross(n, x); a = np.linspace(0, 2 * np.pi, seg, endpoint=False); q = np.stack([np.cos(a), np.sin(a)], 1) * r; pos = c + q[:, :1] * x + q[:, 1:] * y; idx = np.array([(0, i, i + 1) for i in range(1, seg - 1)]); s.add(pos, n, x, q, mat, s.chart_of(2 * r, 2 * r), q + r, idx if np.cross(x, y) @ n > 0 else idx[:, ::-1])
    def soup(s, pos, nrm, tri, mat, tint=None, density=1.0):
        """Any other shape, such as a growth: cut into charts by xatlas."""
        import xatlas
        pos = np.asarray(pos, np.float32); nrm = np.asarray(nrm, np.float32); tri = np.asarray(tri, np.uint32); at = xatlas.Atlas(); at.add_mesh(pos, tri, nrm); co = xatlas.ChartOptions(); co.max_iterations = 1; po = xatlas.PackOptions(); po.texels_per_unit = 24; po.padding = 1; po.bilinear = False; at.generate(co, po); vm, f, uv = at[0]; W, H = at.width / 24, at.height / 24; p = pos[vm]; n = nrm[vm]; t = np.cross((0, 1, 0), n); t = np.where(np.linalg.norm(t, axis=1)[:, None] < .05, (1, 0, 0), t); t /= np.linalg.norm(t, axis=1)[:, None]; f = f.astype(np.int64); a, b, c = p[f[:, 0]], p[f[:, 1]], p[f[:, 2]]; bad = (np.cross(b - a, c - a) * n[f[:, 0]]).sum(1) < 0; f[bad] = f[bad][:, ::-1]
        w = np.abs(n) ** 4; w /= w.sum(1)[:, None]; k = np.argmax(w, 1); q = np.where((k == 0)[:, None], p[:, [2, 1]], np.where((k == 1)[:, None], p[:, [0, 2]], p[:, [0, 1]])); s.add(p, n, t, q, mat, s.chart_of(W, H, density), uv * (W, H), f)
        if tint is not None: s.col[-1] = np.clip(np.asarray(tint, np.float32)[vm], 0, 1)
    def decal(s, c, w, h, name, n=(0, 0, 1), up=(0, 1, 0), glow=None, tint=(1, 1, 1), rough=.6, off=.004, circuit=MAINS, flip=False):
        """Something out of the decal sheet, flat on a surface. Goes into a mesh of its own, because it is see-through."""
        x, y, rw, rh, g = SHEET['rects'][name]; W, H = SHEET['size']; n = np.asarray(n, float); n = n / np.linalg.norm(n); up = np.asarray(up, float); up = up - n * (up @ n); up /= np.linalg.norm(up); u = np.cross(n, up) * (-1 if flip else 1); c = np.asarray(c, float) + n * off; a, b = u * w / 2, up * h / 2; q = np.array([c - a - b, c + a - b, c + a + b, c - a + b]); e = .5; uv = np.array([((x + e) / W, 1 - (y + rh - e) / H), ((x + rw - e) / W, 1 - (y + rh - e) / H), ((x + rw - e) / W, 1 - (y + e) / H), ((x + e) / W, 1 - (y + e) / H)])
        if s.D is None: s.D = Mesh()
        D = s.D; g = g if glow is None else glow; D.pos.append(q.astype(np.float32)); D.nrm.append(np.tile(n, (4, 1)).astype(np.float32)); D.tan.append(np.tile(u, (4, 1)).astype(np.float32)); D.uv.append(np.concatenate([uv, np.full((4, 1), rough)], 1).astype(np.float32)); D.col.append(np.tile(np.asarray(tint, np.float32), (4, 1))); D.glow.append(np.full(4, circuit * 16 + g if g else 0, np.float32)); D.chart.append(np.full(4, D.chart_of(w, h, .6), np.int32)); D.st.append(np.array([(0, 0), (w, 0), (w, h), (0, h)], np.float32)); ok = np.cross(q[1] - q[0], q[2] - q[0]) @ n > 0; D.idx.append(np.array([[0, 1, 2], [0, 2, 3]] if ok else [[0, 2, 1], [0, 3, 2]]) + D.n); D.n += 4
    # -- putting meshes together
    def bake(s):
        if len(s.pos) > 1: s.pos, s.nrm, s.tan, s.uv, s.col, s.st = ([np.concatenate(a)] for a in (s.pos, s.nrm, s.tan, s.uv, s.col, s.st)); s.glow, s.chart, s.idx = [np.concatenate(s.glow)], [np.concatenate(s.chart)], [np.concatenate(s.idx)]
        return s
    def append(s, m, at=(0, 0, 0), rot=None, scale=(1, 1, 1), shift=(0, 0)):
        if m.D is not None:
            s.D = s.D or Mesh(); s.D.append(m.D, at, rot, scale)
        if not m.n: return
        m.bake(); R = np.eye(3) if rot is None else rot; k = np.asarray(scale, float); g = float(np.cbrt(np.prod(k))); s.pos.append((m.pos[0] * k @ R.T + at).astype(np.float32)); n = m.nrm[0] / k @ R.T; s.nrm.append((n / np.linalg.norm(n, axis=1)[:, None]).astype(np.float32)); s.tan.append((m.tan[0] @ R.T).astype(np.float32)); uv = m.uv[0].copy(); uv[:, :2] = uv[:, :2] * g + shift; s.uv.append(uv); s.col.append(m.col[0]); s.glow.append(m.glow[0]); s.chart.append(m.chart[0] + len(s.charts)); s.st.append(m.st[0] * g); s.idx.append(m.idx[0] + s.n); s.charts += [(w * g, h * g, f) for w, h, f in m.charts]; s.n += m.n
    def tris(s): return sum(len(i) for i in s.idx)

UV = {0: (2, 1), 1: (0, 2), 2: (0, 1)}
def planar(q, n): q = np.asarray(q, float); k = int(np.argmax(np.abs(n))); return q[:, [2, 1]] if k == 0 else q[:, [0, 2]] if k == 1 else q[:, [0, 1]]
def roty(a): c, s = np.cos(a), np.sin(a); return np.array([[c, 0, s], [0, 1, 0], [-s, 0, c]])
def rotx(a): c, s = np.cos(a), np.sin(a); return np.array([[1, 0, 0], [0, c, -s], [0, s, c]])
def rotz(a): c, s = np.cos(a), np.sin(a); return np.array([[c, -s, 0], [s, c, 0], [0, 0, 1]])
def quat(q): x, y, z, w = q; return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)], [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)], [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])

def pack(charts, density, size):
    """Lays the charts out on square pages. Returns page, x, y, w, h in texels. Texels are never shared, and lookups stay between texel centres, so no gaps are needed."""
    c = np.array(charts, float); w = np.maximum(1, np.ceil(c[:, 0] * density * c[:, 2] - .2)).astype(int); h = np.maximum(1, np.ceil(c[:, 1] * density * c[:, 2] - .2)).astype(int); turn = h > w; W, H = np.where(turn, h, w), np.where(turn, w, h); W = np.minimum(W, size); H = np.minimum(H, size); order = np.lexsort((-W, -H)); page = np.zeros(len(c), int); X = np.zeros(len(c), int); Y = np.zeros(len(c), int); shelves = []; top = [0]
    for i in order:     # shelves of falling height; a chart goes on the first shelf with room for it
        for sh in shelves:
            if sh[3] + W[i] <= size and H[i] <= sh[2] and H[i] >= sh[2] * .5 - 1: break
        else:
            pg = next((k for k, t in enumerate(top) if t + H[i] <= size), None)
            if pg is None: top.append(0); pg = len(top) - 1
            sh = [pg, top[pg], H[i], 0]; shelves.append(sh); top[pg] += H[i]
            if len(shelves) > 40: shelves = [q for q in shelves if q[3] < size - 2][-40:]
        page[i], X[i], Y[i] = sh[0], sh[3], sh[1]; sh[3] += W[i]
    return page, X, Y, W, H, turn, top

def tangents(p, n, uv, idx):
    a, b, c = idx.T; e1, e2 = p[b] - p[a], p[c] - p[a]; u1, u2 = uv[b, :2] - uv[a, :2], uv[c, :2] - uv[a, :2]; det = u1[:, 0] * u2[:, 1] - u2[:, 0] * u1[:, 1]; r = np.where(np.abs(det) > 1e-12, 1 / np.where(det == 0, 1, det), 0)[:, None]; T = (e1 * u2[:, 1:] - e2 * u1[:, 1:]) * r; B = (e2 * u1[:, :1] - e1 * u2[:, :1]) * r; t = np.zeros_like(p, dtype=float); bt = np.zeros_like(t)
    for k in (a, b, c): np.add.at(t, k, T); np.add.at(bt, k, B)
    t -= n * (t * n).sum(1)[:, None]; l = np.linalg.norm(t, axis=1); f = np.cross(n, np.where(np.abs(n[:, 1:2]) < .9, (0, 1, 0), (1, 0, 0))); t = np.where((l < 1e-6)[:, None], f, t); t /= np.linalg.norm(t, axis=1)[:, None] + 1e-9; return t, np.where((np.cross(n, t) * bt).sum(1) < 0, -1, 1)

def save(path, mesh, lm=None, flags=0, page=None):
    """The .obmesh file: what the importer and the player read. Little endian: magic, version, flags, counts, bounds, vertices, triangles.
    vertex: position f32 x 3 | normal i8 x 4 | tangent i8 x 4 | colour u8 x 4 (square root of linear; a = page of the light map * 85) | uv f16 x 4 (u, v, layer, glow) | light map u16 x 2"""
    m = mesh.bake(); p, n, t, uv, col = m.pos[0], m.nrm[0], m.tan[0], m.uv[0], m.col[0]; N = len(p); v = np.zeros(N, np.dtype([('p', '<f4', 3), ('n', 'i1', 4), ('t', 'i1', 4), ('c', 'u1', 4), ('u', '<f2', 4), ('l', '<u2', 2)])); v['p'] = p; v['n'][:, :3] = np.round(np.clip(n, -1, 1) * 127); tt, tw = tangents(p, n, uv, m.idx[0]); v['t'][:, :3] = np.round(tt * 127); v['t'][:, 3] = np.where(tw < 0, -127, 127); v['c'][:, :3] = np.round(np.sqrt(np.clip(col, 0, 1)) * 255); v['c'][:, 3] = 0 if page is None else page * 85; base = np.floor(uv[:, :2].min(0)); v['u'][:, :2] = uv[:, :2] - base; v['u'][:, 2] = uv[:, 2]; v['u'][:, 3] = m.glow[0]
    if lm is not None: v['l'] = np.round(np.clip(lm, 0, 1) * 65535)
    i = m.idx[0]; wide = N > 65535
    with open(path, 'wb') as f: f.write(struct.pack('<4sHHII6f', b'OBM1', 1, (1 if wide else 0) | (2 if lm is not None else 0) | flags << 4, N, i.size, *p.min(0), *p.max(0))); f.write(v.tobytes()); f.write(i.astype('<u4' if wide else '<u2').tobytes())
    return N, i.size // 3
