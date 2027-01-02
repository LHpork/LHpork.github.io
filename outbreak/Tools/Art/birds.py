"""The birds that magic calls, from detailed models (CC0, grab3d.com). They come standing; here they are laid out flying, on the bones that Familiar.cs looks for.

The firebird is a whole one: trunk, wings, tail and crest. The crow has its wings folded: its head and trunk are used, and wings and tail of single feathers are put to it.

    birds.py <out> <phoenix|raven> ...      MODELS=<folder> keeps the fetched files (default: <out>/models)"""
import os, sys, time, numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, map_coordinates, binary_fill_holes, binary_closing
from scipy.spatial import cKDTree
from scipy.sparse import coo_matrix, diags
from figure import tangents, texels, write
from real import fetch, unit, step
v = lambda *a: np.array(a, float)
def frame(along, up): a = unit(v(*along)); u = v(*up); u = unit(u - a * (u @ a)); return np.stack([a, u, np.cross(a, u)], 1)

# name: bone it hangs on, where it is in the model, the next place; what is up there; where it is to point, and what is up then; the bone that carries it in the game
def side(s, sh, el, wr, ti, up): n = 'R' if s > 0 else 'L'; return {'arm' + n: ('chest', sh, el, up, (s, .02, 0), (0, 1, 0)), 'fore' + n: ('arm' + n, el, wr, up, (s, 0, 0), (0, 1, 0)), 'hand' + n: ('fore' + n, wr, tuple(np.add(wr, ti) / 2), up, (s, 0, 0), (0, 1, 0)), 'tip' + n: ('hand' + n, tuple(np.add(wr, ti) / 2), ti, up, (s, 0, 0), (0, 1, 0))}
def leg(n, hip, knee, foot): return {'thigh' + n: ('chest', hip, knee, (0, 0, 1), (0, -.42, -.9), (0, -.9, .42), 'chest'), 'shin' + n: ('thigh' + n, knee, foot, (0, 0, 1), (0, .02, -1), (0, -1, -.02), 'chest'), 'foot' + n: ('shin' + n, foot, tuple(np.add(foot, (0, 0, .2))), (0, 1, 0), (0, -.55, -.83), (0, -.83, .55), 'chest')}
KINDS = dict(
    phoenix=dict(file='phoenix', sha='44802f73ea1ee3c7d9a64924d35d7307ee2532bdbdbb81b46bfcccdc81306e3c', big=.70, tris=15000, size=1536, bones=dict(
        chest=(None, (-.21, 1.22, .50), (-.20, 1.50, .50), (0, .3, -1), (0, .10, 1), (0, 1, -.10)), neck=('chest', (-.20, 1.50, .50), (-.20, 1.68, .42), (0, -.3, -1), (0, .36, 1), (0, 1, -.36)), crest=('neck', (-.20, 1.68, .42), (-.20, 1.84, .42), (0, 0, -1), (0, .5, 1), (0, 1, -.5)), head=('crest', (-.20, 1.84, .42), (-.12, 1.79, .74), (0, 1, 0), (0, -.06, 1), (0, 1, .06)),
        tail1=('chest', (-.24, .93, .28), (-.32, .68, .0), (0, .7, -.7), (0, -.03, -1), (0, 1, -.03)), tail2=('tail1', (-.32, .68, .0), (-.40, .46, -.38), (0, .8, -.5), (0, -.02, -1), (0, 1, -.02)), tail3=('tail2', (-.40, .46, -.38), (-.44, .44, -.82), (0, 1, 0), (0, 0, -1), (0, 1, 0)),
        **side(1, (.02, 1.42, .47), (.30, 1.58, .39), (.50, 1.85, .28), (.85, 2.43, .0), (-.28, -.24, -1)), **side(-1, (-.44, 1.42, .44), (-.60, 1.60, .20), (-.72, 1.90, -.10), (-.80, 2.42, -.46), (.85, -.40, -.75)), **leg('R', (-.02, .80, .44), (.03, .46, .36), (.08, .12, .40)), **leg('L', (-.42, .80, .44), (-.47, .46, .36), (-.53, .12, .40)))),
    raven=dict(file='crow', sha='8304daad3d672dce57f22c74b8bb383df83529551515a5cc71c09bb47ef10f30', big=1.30, tris=2000, size=1024, bones=dict(
        chest=(None, (0, .235, .075), (0, .33, .145), (0, .75, -.66), (0, .05, 1), (0, 1, -.05)), neck=('chest', (0, .33, .145), (0, .365, .15), (.42, .1, -.9), (0, .30, 1), (0, 1, -.30)), crest=('neck', (0, .365, .15), (0, .40, .145), (.85, .1, -.5), (0, .34, 1), (0, 1, -.34)), head=('crest', (0, .40, .145), (-.11, .385, .14), (0, 1, 0), (0, -.03, 1), (0, 1, .03)))))
THICK = dict(chest=.24, neck=.13, crest=.12, head=.12, tail1=.15, tail2=.16, tail3=.18, thigh=.13, shin=.05, foot=.06)

def hold(kind, bones, pos, tri):
    """Which bone holds what. A feather of a wing belongs to the bone that its root sits on."""
    names = list(bones); D = np.zeros((len(pos), len(names))); wing = np.zeros(len(pos), int)
    if kind == 'phoenix': wing = np.where((pos[:, 1] > .92) & (pos[:, 2] > -.62), np.sign(pos[:, 0] + .20) * (abs(pos[:, 0] + .20) > .25 + .10 * step(1.35, 1.0, pos[:, 1])), 0).astype(int)
    for i, n in enumerate(names):
        a, b = v(*bones[n][1]), v(*bones[n][2]); e = b - a; h = np.clip(((pos - a) @ e) / (e @ e), 0, 1); D[:, i] = np.linalg.norm(pos - a - h[:, None] * e, axis=1) - (THICK.get(n, THICK.get(n[:-1], .03)) if kind == 'phoenix' else .0)
        w = n[:-1] in ('arm', 'fore', 'hand', 'tip')
        if w: D[wing != (1 if n[-1] == 'R' else -1), i] = 9
        elif (wing != 0).any(): D[wing != 0, i] = 9
        if n[:4] == 'tail': D[(pos[:, 2] > .30) | (pos[:, 1] > 1.0), i] += .3
        if n[:-1] in ('thigh', 'shin', 'foot'): D[(pos[:, 2] < .22) | ((pos[:, 0] + .22) * (1 if n[-1] == 'R' else -1) < 0), i] += .4
        if n[:-1] in ('shin', 'foot'): D[pos[:, 1] > .55, i] += .4
        if n in ('neck', 'crest', 'head') and kind == 'phoenix': D[pos[:, 1] < 1.42, i] += .3
    for s, c in ((1, 'R'), (-1, 'L')):
        on = np.flatnonzero(wing == s)
        if not len(on): continue
        a, e, w, t = (v(*bones[x + c][1]) for x in ('arm', 'fore', 'hand', 'tip')); f = frame(t - a, bones['arm' + c][3]); q = (pos[on] - a) @ f; back = np.maximum(-q[:, 2] * s, 0); L = [(x - a) @ f[:, 0] for x in (a, e, w, t)]; along = q[:, 0] - .25 * back; mid = [(L[0] + L[1]) / 2, (L[1] + L[2]) / 2, (L[2] + L[3]) / 2, L[3] + .25]
        for x, m in zip(('arm', 'fore', 'hand', 'tip'), mid): D[on, names.index(x + c)] = abs(along - m)
    soft = .016 if kind == 'phoenix' else .006; W = np.exp(-(D - D.min(1, keepdims=True)) / soft); W /= W.sum(1, keepdims=True); i, j = np.concatenate([tri[:, [0, 1]], tri[:, [1, 2]], tri[:, [2, 0]]]).T; A = coo_matrix((np.ones(len(i) * 2), (np.r_[i, j], np.r_[j, i])), (len(pos),) * 2).tocsr(); A.data[:] = 1; A = diags(1 / np.maximum(np.asarray(A.sum(1)).ravel(), 1)) @ A
    for _ in range(16): W = .5 * W + .5 * (A @ W)
    return names, W

def pose(bones, big):
    """Where every bone goes: each keeps its length and hangs on the one before."""
    R, was, will = {}, {}, {}
    for n, (p, a, b, up, d, u, *_) in bones.items(): R[n] = frame(d, u) @ frame(np.subtract(b, a), up).T; was[n] = v(*a); will[n] = v(0, 0, 0) if p is None else will[p] + R[p] @ (was[n] - was[p])
    return R, was, {n: q * big for n, q in will.items()}

def fewer(P, T, count):
    import pyfqmr
    _, first, same = np.unique(np.round(P / 1e-5).astype(np.int64), axis=0, return_index=True, return_inverse=True); t = same.reshape(-1)[T]; t = t[(t[:, 0] != t[:, 1]) & (t[:, 1] != t[:, 2]) & (t[:, 0] != t[:, 2])]; s = pyfqmr.Simplify(); s.setMesh(P[first], t); s.simplify_mesh(target_count=count, aggressiveness=4, preserve_border=False, verbose=False); pos, tri, _ = s.getMesh(); pos, tri = pos.astype(float), tri.astype(np.int64); use = np.unique(tri); new = np.zeros(len(pos), int); new[use] = np.arange(len(use)); return pos[use], new[tri]
def normals(pos, tri, same=None):
    f = np.cross(pos[tri[:, 1]] - pos[tri[:, 0]], pos[tri[:, 2]] - pos[tri[:, 0]]); n = np.zeros_like(pos); same = np.arange(len(pos)) if same is None else same; [np.add.at(n, same[tri[:, i]], f) for i in range(3)]; return unit(n[same])

def body(kind, models):
    import xatlas
    k = KINDS[kind]; P, N, U, T, col, bump, mr = fetch(k, models); T = T.reshape(-1, 3).astype(np.int64); P, N, U = P.astype(float), N.astype(float), U.astype(float); bones = k['bones']; size = k['size']; full = T
    if kind == 'raven': c = P[T].mean(1); T = T[~(((c[:, 1] < .112) & (c[:, 2] > -.02)) | (c @ v(0, .55, .83) < .035))]      # without legs, and without the ends of the folded wings
    pos, tri = fewer(P, T, k['tris']); nr = normals(pos, tri); names, W = hold(kind, bones, pos, tri)
    flat = pos.copy(); h = v(*bones['head'][1]); flat = h + (flat - h) * (1 + .7 * W[:, names.index('head')])[:, None]; x = xatlas.Atlas(); x.add_mesh(flat.astype(np.float32), tri.astype(np.uint32), nr.astype(np.float32)); co = xatlas.ChartOptions(); co.max_cost = 5.; po = xatlas.PackOptions(); po.resolution = size; po.padding = 4; po.bilinear = True; x.generate(co, po); vm, ti, uv = x[0]; ti = ti.astype(np.int64); uv = uv * [x.width, x.height] / max(x.width, x.height, size); pos, nr, W = pos[vm], nr[vm], W[vm]
    tt, tw = tangents(pos, nr, np.concatenate([uv, np.zeros((len(uv), 1))], 1), ti); tan = np.concatenate([tt, np.where(tw < 0, -1, 1)[:, None]], 1)
    # every dot of the picture looks up the nearest place on the fine model
    n2 = size * size; TP, TN, TT, Z = np.zeros((n2, 3)), np.zeros((n2, 3)), np.zeros((n2, 4)), np.full(n2, 1e9); texels(ti, uv.astype(float), size, pos, nr, tan, TP, TN, TT, Z); ok = np.flatnonzero(Z < 1e8); p, nn, tg = TP[ok], unit(TN[ok]), TT[ok]; A, B, C = P[T[:, 0]], P[T[:, 1]], P[T[:, 2]]; fine = unit(np.cross(B - A, C - A)); _, near = cKDTree((A + B + C) / 3).query(p, 8, workers=3); best = np.full(len(p), 9.); hit = np.zeros(len(p), np.int64); bary = np.zeros((len(p), 3)); scale = np.ptp(P, 0).max()
    for c in range(near.shape[1]):
        i = near[:, c]; e1, e2, q = B[i] - A[i], C[i] - A[i], p - A[i]; d11, d12, d22, d1, d2 = (e1 * e1).sum(1), (e1 * e2).sum(1), (e2 * e2).sum(1), (q * e1).sum(1), (q * e2).sum(1); m = d11 * d22 - d12 * d12 + 1e-20; b = np.clip((d22 * d1 - d12 * d2) / m, 0, 1); g = np.clip((d11 * d2 - d12 * d1) / m, 0, 1); o = np.maximum(b + g, 1); b /= o; g /= o; d = np.linalg.norm(q - e1 * b[:, None] - e2 * g[:, None], axis=1) + .01 * scale * ((fine[i] * nn).sum(1) < .1); m = d < best; best[m] = d[m]; hit[m] = i[m]; bary[m] = np.stack([1 - b - g, b, g], 1)[m]
    mix = lambda a: (a[T[hit]] * bary[..., None]).sum(1); u = mix(U); hh, hw = col.shape[:2]; at = [(u[:, 1] % 1) * hh - .5, (u[:, 0] % 1) * hw - .5]; take = lambda m: np.stack([map_coordinates(m[..., i], at, np.float32, order=1, mode='wrap') for i in range(3)], 1) / 255.
    rgb = take(col) ** 2.2; nb = take(bump) * 2 - 1; rough = take(mr)[:, 1]; gn = unit(mix(N)); e1, e2 = B[hit] - A[hit], C[hit] - A[hit]; d1, d2 = U[T[hit, 1]] - U[T[hit, 0]], U[T[hit, 2]] - U[T[hit, 0]]; r = np.sign(d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1])[:, None]; tx = (e1 * d2[:, 1:] - e2 * d1[:, 1:]) * r; ty = -(e2 * d1[:, :1] - e1 * d2[:, :1]) * r; tx = unit(tx - gn * (tx * gn).sum(1)[:, None]); ty = unit(ty - gn * (ty * gn).sum(1)[:, None]); g = unit(tx * nb[:, :1] + ty * nb[:, 1:2] + gn * np.maximum(nb[:, 2:], .05)); g = unit(g + nn * np.maximum(.15 - (g * nn).sum(1), 0)[:, None])
    c = scale / 200; lo = P.min(0) - 12 * c; n = np.ceil((P.max(0) + 12 * c - lo) / c).astype(int); V = np.zeros(n, bool); V[tuple(((P - lo) / c).astype(int).T)] = True; V = binary_closing(V, iterations=2); V = np.stack([binary_fill_holes(V[:, :, i]) for i in range(n[2])], 2) | V; V = gaussian_filter(V.astype(np.float32), 2.2); shade = np.clip(1.12 - 1.4 * np.maximum(map_coordinates(V, ((p + nn * 2.3 * c - lo) / c).T - .5, order=1) - .10, 0), .35, 1); lum = rgb @ [.3, .6, .1]; even = (map_coordinates(gaussian_filter(col.astype(np.float32) @ [.3, .6, .1], 14), at, order=1, mode='wrap') / 255) ** 2.2; detail = np.clip(lum / (even + .004), .2, 2.5); glow = np.zeros(len(p))
    if kind == 'phoenix': yellow = step(.16, .62, rgb[:, 1] / (rgb[:, 0] + .02)) * step(.10, .5, lum); legs = W[:, [names.index(x) for x in names if x[:-1] in ('shin', 'foot')]].sum(1); horn = np.clip(legs[cKDTree(pos).query(p, 1)[1]] * 2, 0, 1); horn = np.maximum(horn, step(.10, .03, np.linalg.norm(p - v(-.13, 1.81, .68), axis=1))); rgb = rgb ** np.array([1.15, 1.35, 1.3]) * [1.05, .80, .6] * np.clip(detail, .4, 1.8)[:, None] ** .6 * (1 - .45 * horn)[:, None]; glow = np.clip((.16 + .62 * yellow) * np.clip(detail, .5, 1.3) * (1 - horn), 0, .9); rough = np.clip(rough, .45, 1)
    else: beak = step(.085, .065, np.linalg.norm(p - v(-.11, .385, .14), axis=1)) * step(-.045, -.058, p[:, 0]); rgb = np.array([.90, .93, 1.22]) * (.215 * np.clip(lum / lum.mean(), .05, 6) ** .42)[:, None]; rgb = rgb * (1 - .55 * beak)[:, None]; rough = np.clip(rough * .9, .36, .8) * (1 - .25 * beak)
    # into the flying pose
    R, was, will = pose(bones, k['big']); put = np.stack([(pos - was[n_]) @ R[n_].T * k['big'] + will[n_] for n_ in names], 1); pos = (put * W[..., None]).sum(1)
    if kind == 'phoenix': far = step(-.28, -.75, pos[:, 2]) * (abs(pos[:, 0]) < .55); pos[:, 1] = pos[:, 1] * (1 - .68 * far) - .02 * far; pos[:, 2] -= .30 * far * np.clip(-pos[:, 2] - .28, 0, 1)      # the ends of its tail stand up when it sits; in flight they stream
    if kind == 'raven':     # the folded wings lie close to it, as far as they are still there
        z = pos[:, 2]; w = np.interp(z, [-.30, -.20, -.08, .04, .14, .20], [.030, .055, .082, .092, .088, .30]); h = np.interp(z, [-.30, -.20, -.08, .04, .14, .20], [.022, .045, .072, .085, .088, .30]); mid = np.interp(z, [-.30, -.08, .1], [.005, 0, .0]); q = np.stack([pos[:, 0] / w, (pos[:, 1] - mid) / h], 1); rr = np.linalg.norm(q, axis=1); new = np.where(rr > .9, .9 + .22 * (1 - np.exp(-(rr - .9) / .5)), rr) / np.maximum(rr, 1e-6); pos[:, 0] *= new; pos[:, 1] = mid + (pos[:, 1] - mid) * new
    _, same = np.unique(vm, return_inverse=True); nr = normals(pos, ti, same.reshape(-1)); tt, tw2 = tangents(pos, nr, np.concatenate([uv, np.zeros((len(uv), 1))], 1), ti); tan2 = np.concatenate([tt, tan[:, 3:]], 1)
    tx = unit(tg[:, :3] - nn * (tg[:, :3] * nn).sum(1)[:, None]); bt = np.cross(nn, tx) * tg[:, 3:]; a = np.zeros((size, size, 4), np.uint8); b = np.zeros((size, size, 4), np.uint8); b[..., :2] = 128; b[..., 2] = 170; b[..., 3] = 255; yy, xx = ok // size, ok % size; a[yy, xx] = np.round(np.concatenate([np.sqrt(np.clip(rgb, 0, 1)), glow[:, None]], 1) * 255); b[yy, xx] = np.round(np.clip(np.stack([(g * tx).sum(1) * .5 + .5, (g * bt).sum(1) * .5 + .5, rough, shade * np.clip(.65 + .35 * detail, .5, 1)], 1), 0, 1) * 255); done = np.zeros((size, size), bool); done[yy, xx] = True
    for _ in range(7):
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)): q = np.roll(done, (dy, dx), (0, 1)) & ~done; a[q] = np.roll(a, (dy, dx), (0, 1))[q]; b[q] = np.roll(b, (dy, dx), (0, 1))[q]; done |= q
    real = [n_ for n_ in names if len(bones[n_]) < 7]; w = np.zeros((len(pos), len(real)))
    for i, n_ in enumerate(names): w[:, real.index(n_ if n_ in real else bones[n_][6])] += W[:, i]
    out = [(n_, tuple(will[n_]), real.index(bones[n_][0]) if bones[n_][0] else -1) for n_ in real]; return pos, nr, tan2, uv, w, ti, out, a, b

def four(w): top = np.argsort(-w, 1)[:, :4]; top = np.pad(top, ((0, 0), (0, 4 - top.shape[1]))); ww = np.take_along_axis(w, top, 1); ww[ww < .04] = 0; return top, ww / ww.sum(1, keepdims=True)
def build(kind, out):
    t0 = time.time(); os.makedirs(out, exist_ok=True); pos, nr, tan, uv, w, ti, bones, a, b = body(kind, os.environ.get('MODELS', os.path.join(out, 'models')))
    if kind == 'raven':
        from plumes import fledge
        pos, nr, tan, uv, w, ti, bones, a, b = fledge(pos, nr, tan, uv, w, ti, bones, a, b)
    top, ww = four(w); Image.fromarray(a[::-1]).save(f'{out}/{kind}_a.png', optimize=True); q = Image.fromarray(b[::-1]); q = q.resize((q.width * 2 // 3, q.height * 2 // 3), Image.BOX) if kind == 'phoenix' else q; q.save(f'{out}/{kind}_b.png', optimize=True); write(f'{out}/{kind}.obfig', pos, nr, tan, uv, top, ww, ti, bones, 0); print(f'{kind}: {len(ti)} triangles, {len(pos)} points, {len(bones)} bones, {pos.min(0).round(2)} {pos.max(0).round(2)}, {time.time() - t0:.1f}s', flush=True)
if __name__ == '__main__':
    for n in sys.argv[1 + 1:] or KINDS: build(n, sys.argv[1])
