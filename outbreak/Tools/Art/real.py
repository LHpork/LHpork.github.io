"""Animals from detailed models. Each is a free model (CC0, grab3d.com) of up to 800 000 triangles. It is fetched once, set straight on the game's
own bones, cut down to what a headset can draw, and everything that is lost in that is baked into its two pictures.

    real.py <out> <horse|stag|wolf> ...      MODELS=<folder> keeps the fetched files (default: <out>/models)"""
import hashlib, io, json, os, struct, sys, time, urllib.request, numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter, map_coordinates, binary_fill_holes, binary_closing
from scipy.spatial import cKDTree
from scipy.sparse import coo_matrix, diags
from figure import tangents, texels, write
from pelt import Pelt
HERE = os.path.dirname(os.path.abspath(__file__)); photo = lambda n: os.path.join(HERE, 'photos', n)
unit = lambda a: a / (np.linalg.norm(a, axis=-1, keepdims=True) + 1e-12)
step = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
AXIS = [('pelvis', None), ('spine', 'pelvis'), ('chest', 'spine'), ('neck', 'chest'), ('crest', 'neck'), ('head', 'crest'), ('jaw', 'head')]
LEGS = [('scap', 'chest'), ('arm', 'scap'), ('fore', 'arm'), ('mid', 'fore'), ('toe', 'mid'), ('thigh', 'pelvis'), ('shin', 'thigh'), ('hock', 'shin'), ('heel', 'hock')]
AFTER = dict(pelvis='tail1', spine='pelvis', chest='spine', neck='crest', crest='head', head='nose', jaw='chin', ear='eartip', scap='arm', arm='fore', fore='mid', mid='toe', toe='hoof', thigh='shin', shin='hock', hock='heel', heel='foot')
THICK = dict(pelvis=.13, spine=.14, chest=.14, neck=.10, crest=.08, head=.055, jaw=.012, ear=.02, tail1=.04, tail2=.05, tail3=.05, scap=.035, arm=.05, fore=.045, mid=.03, toe=.03, thigh=.07, shin=.05, hock=.035, heel=.03)
# Places on the models as they come, in metres at `scale`, seen after a turn by `yaw`: (x, y, z). Legs: left (x < 0), right.
KINDS = dict(
    horse=dict(file='arabian-horse', sha='cc5ea6800ce65fc0179bfeb4cc5442164b88db5b7df31fab2d5653b47f5ec86c', scale=.6, yaw=0, big=1.09, tris=17000,
        axis=dict(pelvis=(0, .77, -.33), spine=(0, .75, -.10), chest=(0, .74, .15), neck=(0, .86, .30), crest=(0, 1.03, .41), head=(0, 1.13, .49), jaw=(0, 1.06, .53), nose=(0, .97, .71), chin=(0, .925, .66), tail1=(0, .87, -.44), tail2=(.03, 1.04, -.53), tail3=(.05, .84, -.61), tip=(.05, .46, -.61)),
        ear=[((-.05, 1.17, .53), (-.05, 1.245, .555)), ((.05, 1.17, .53), (.05, 1.245, .555))],
        legs={n: [(-x, y, z), (x, y, z)] for n, (x, y, z) in dict(scap=(.09, .84, .18), arm=(.11, .63, .34), fore=(.115, .55, .25), mid=(.11, .31, .297), toe=(.123, .12, .302), hoof=(.13, .0, .345), thigh=(.10, .76, -.34), shin=(.135, .57, -.25), hock=(.135, .36, -.415), heel=(.164, .12, -.403), foot=(.183, 0, -.36)).items()}, eye=(.062, 1.10, .585, .017)),
    stag=dict(file='red-deer-stag', sha='9544d65b81ea057c6893f373754ff711d04f360fdb0a42406dca7f744987e480', scale=.625, yaw=0, big=1.08, tris=21000, high=1.10,
        axis=dict(pelvis=(.095, .70, -.40), spine=(.08, .68, -.14), chest=(.055, .66, .12), neck=(.045, .76, .27), crest=(.035, .92, .37), head=(.04, 1.0, .44), jaw=(.055, .935, .49), nose=(.122, .90, .655), chin=(.115, .865, .63), tail1=(.107, .78, -.55), tail2=(.13, .71, -.625), tip=(.135, .57, -.64)),
        ear=[((-.015, 1.03, .46), (-.105, 1.08, .52)), ((.10, 1.03, .41), (.235, 1.08, .37))],
        legs=dict(scap=[(-.035, .76, .19), (.13, .76, .16)], arm=[(-.05, .60, .25), (.14, .60, .21)], fore=[(-.055, .47, .16), (.143, .47, .12)], mid=[(-.043, .30, .169), (.126, .30, .12)], toe=[(-.053, .09, .19), (.136, .09, .115)], hoof=[(-.06, 0, .225), (.141, 0, .145)], thigh=[(.02, .70, -.38), (.17, .70, -.41)], shin=[(.0, .50, -.32), (.19, .50, -.40)], hock=[(.02, .33, -.43), (.173, .33, -.52)], heel=[(.008, .09, -.368), (.193, .09, -.523)], foot=[(.002, 0, -.33), (.20, 0, -.49)])),
    wolf=dict(file='wolf', sha='6c78c78bd2f420b3e32c74192872c6f0deaf64ec36f416873158a801c304e821', scale=.88, yaw=25, big=1., tris=19000,
        axis=dict(pelvis=(-.035, .72, -.40), spine=(-.085, .70, -.12), chest=(-.115, .70, .17), neck=(-.118, .76, .35), crest=(-.105, .88, .47), head=(-.075, .98, .57), jaw=(-.045, .885, .625), nose=(.045, .84, .80), chin=(.02, .80, .745), tail1=(.01, .76, -.57), tail2=(.07, .53, -.68), tail3=(.08, .36, -.75), tip=(.085, .17, -.84)),
        ear=[((-.13, 1.03, .61), (-.15, 1.15, .65)), ((-.005, 1.03, .565), (.045, 1.14, .565))],
        legs=dict(scap=[(-.20, .82, .17), (-.03, .82, .19)], arm=[(-.225, .58, .31), (-.02, .58, .34)], fore=[(-.227, .47, .20), (-.015, .47, .225)], mid=[(-.222, .21, .235), (-.021, .21, .262)], toe=[(-.229, .07, .262), (-.023, .07, .292)], hoof=[(-.249, 0, .31), (-.012, 0, .34)], thigh=[(-.12, .71, -.43), (.05, .71, -.40)], shin=[(-.13, .48, -.42), (.07, .48, -.36)], hock=[(-.105, .24, -.575), (.098, .24, -.52)], heel=[(-.128, .08, -.55), (.117, .08, -.485)], foot=[(-.153, 0, -.51), (.121, 0, -.44)])))

def fetch(k, folder):
    """The model as it is published. Its licence lies beside it."""
    os.makedirs(folder, exist_ok=True); p = os.path.join(folder, k['file'] + '.glb')
    if not os.path.exists(p):
        q = urllib.request.Request(f"https://grab3d.com/dl/{k['file']}/{k['file']}.glb", headers={'User-Agent': 'art-build/1.0'})
        with urllib.request.urlopen(q, timeout=120) as r: b = r.read()
        open(p + '.part', 'wb').write(b); os.replace(p + '.part', p)
    b = open(p, 'rb').read(); h = hashlib.sha256(b).hexdigest()
    if k['sha'] and h != k['sha']: raise SystemExit(f'{p} is not the model that this was made for ({h})')
    n = struct.unpack('<I', b[12:16])[0]; j = json.loads(b[20:20 + n]); d = b[28 + n:]; m = j['meshes'][0]['primitives'][0]; out = []
    for i in (m['attributes']['POSITION'], m['attributes']['NORMAL'], m['attributes']['TEXCOORD_0'], m['indices']):
        a = j['accessors'][i]; v = j['bufferViews'][a['bufferView']]; c = {'VEC3': 3, 'VEC2': 2, 'SCALAR': 1}[a['type']]; t = np.dtype({5126: '<f4', 5125: '<u4', 5123: '<u2'}[a['componentType']]); out.append(np.ndarray((a['count'], c), t, d, v.get('byteOffset', 0) + a.get('byteOffset', 0), (v.get('byteStride', c * t.itemsize), t.itemsize)).copy())
    ma = j['materials'][m['material']]; pb = ma['pbrMetallicRoughness']
    for x in (pb['baseColorTexture'], ma['normalTexture'], pb['metallicRoughnessTexture']): v = j['bufferViews'][j['images'][j['textures'][x['index']]['source']]['bufferView']]; o = v.get('byteOffset', 0); out.append(np.asarray(Image.open(io.BytesIO(d[o:o + v['byteLength']])).convert('RGB')))
    return out

def turn(a, b):
    """The shortest turn from one direction to another."""
    a, b = unit(a), unit(b); v = np.cross(a, b); c = a @ b; K = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]]); return np.eye(3) + K + K @ K / (1 + c)

def build(kind, out, size=1536):
    import pyfqmr, xatlas
    k = KINDS[kind]; t0 = time.time(); P, N, U, T, col, bump_, mr = fetch(k, os.environ.get('MODELS', os.path.join(out, 'models'))); T = T.reshape(-1, 3).astype(np.int64); a = np.radians(k['yaw']); R = np.array([[np.cos(a), 0, -np.sin(a)], [0, 1, 0], [np.sin(a), 0, np.cos(a)]]); P = P.astype(float) * k['scale'] @ R; N = N.astype(float) @ R; U = U.astype(float)
    # the bones, where they are in the model, and where they stand when it is set straight
    ax = {n: np.array(p, float) for n, p in k['axis'].items()}; tails = [n for n in ('tail1', 'tail2', 'tail3') if n in ax]; after = {**AFTER, **dict(zip(tails, tails[1:] + ['tip']))}; names, parent, was, will, ends, goal = [], [], [], [], [], []; line = {'pelvis': ax['pelvis'] * [0, 1, 1]}
    def straight(n, prev): d = ax[n] - ax[prev]; line[n] = line[prev] + np.array([0, d[1], np.copysign(np.hypot(d[0], d[2]), d[2])])
    for n, q in [('spine', 'pelvis'), ('chest', 'spine'), ('neck', 'chest'), ('crest', 'neck'), ('head', 'crest'), ('jaw', 'head'), ('nose', 'head'), ('chin', 'jaw'), ('tail1', 'pelvis')] + [(after[n], n) for n in tails]: straight(n, q)
    def bone(n, p, w, e, l, g): names.append(n); parent.append(names.index(p) if p else -1); was.append(np.array(w, float)); ends.append(np.array(e, float)); will.append(np.array(l, float)); goal.append(np.array(g, float))
    for n, p in AXIS: bone(n, p, ax[n], ax[after[n]], line[n], line[after[n]])
    facing = ax['nose'] - ax['head']; yaw = np.arctan2(facing[0], facing[2]); level = np.array([[np.cos(yaw), 0, -np.sin(yaw)], [0, 1, 0], [np.sin(yaw), 0, np.cos(yaw)]]); q = np.array([[level @ (np.array(p) - ax['head']) for p in e] for e in k['ear']]); m = (q[0] * [-1, 1, 1] + q[1]) / 2
    for s, e, c in ((-1, k['ear'][0], 'L'), (1, k['ear'][1], 'R')): bone('ear' + c, 'head', e[0], e[1], line['head'] + m[0] * [s, 1, 1], line['head'] + m[1] * [s, 1, 1])
    for i, n in enumerate(tails): bone(n, tails[i - 1] if i else 'pelvis', ax[n], ax[after[n]], line[n], line[after[n]])
    mid = {n: np.array([(b[0] - a[0]) / 2, (a[1] + b[1]) / 2, (a[2] + b[2]) / 2]) for n, (a, b) in k['legs'].items()}
    for i, (s, c) in enumerate(((-1, 'L'), (1, 'R'))):
        for n, p in LEGS: bone(n + c, p + ('' if p in ('chest', 'pelvis') else c), k['legs'][n][i], k['legs'][after[n]][i], mid[n] * [s, 1, 1], mid[after[n]] * [s, 1, 1])
    was, will, ends, goal = map(np.array, (was, will, ends, goal)); turns = np.array([turn(ends[i] - was[i], goal[i] - will[i]) for i in range(len(names))])
    # fewer triangles
    _, first, same = np.unique(np.round(P / 1e-5).astype(np.int64), axis=0, return_index=True, return_inverse=True); same = same.reshape(-1); t = same[T]; t = t[(t[:, 0] != t[:, 1]) & (t[:, 1] != t[:, 2]) & (t[:, 0] != t[:, 2])]; s = pyfqmr.Simplify(); s.setMesh(P[first], t); s.simplify_mesh(target_count=k['tris'], aggressiveness=4, preserve_border=True, verbose=False); pos, tri, _ = s.getMesh(); pos = pos.astype(float); tri = tri.astype(np.int64); use = np.unique(tri); new = np.zeros(len(pos), int); new[use] = np.arange(len(use)); pos, tri = pos[use], new[tri]
    f = np.cross(pos[tri[:, 1]] - pos[tri[:, 0]], pos[tri[:, 2]] - pos[tri[:, 0]]); nr = np.zeros_like(pos); [np.add.at(nr, tri[:, i], f) for i in range(3)]; nr = unit(nr)
    # which bone holds what: the nearest, each as thick as its part of the body; then evened out over the skin
    thick = np.array([THICK[n if n in THICK else n[:-1]] for n in names]); D = np.zeros((len(pos), len(names)))
    for i in range(len(names)): e = ends[i] - was[i]; h = np.clip(((pos - was[i]) @ e) / (e @ e), 0, 1); D[:, i] = np.linalg.norm(pos - was[i] - h[:, None] * e, axis=1) - thick[i]
    at = names.index; low_ = pos[:, 1] < ax['chest'][1] - .22
    for i, n in enumerate(names):
        if n in ('pelvis', 'spine', 'chest', 'neck'): D[low_, i] += .2 * step(ax['chest'][1] - .22, ax['chest'][1] - .40, pos[low_, 1])
        if n[-1] in 'LR' and n[:3] != 'ear': side = pos[:, 0] - np.interp(pos[:, 2], *zip(*sorted((ax[q][2], ax[q][0]) for q in ('pelvis', 'spine', 'chest', 'neck')))); D[(side > .01) if n[-1] == 'L' else (side < -.01), i] += .12
    D[pos[:, 1] > ax['neck'][1] + .05][:, [i for i, n in enumerate(names) if n[-1] in 'LR' and n[:3] != 'ear']] += .2
    if 'high' in k: D[pos[:, 1] > k['high'], at('head')] = -1
    W = np.exp(-(D - D.min(1, keepdims=True)) / .016); W /= W.sum(1, keepdims=True); i, j = np.concatenate([tri[:, [0, 1]], tri[:, [1, 2]], tri[:, [2, 0]]]).T; A = coo_matrix((np.ones(len(i) * 2), (np.r_[i, j], np.r_[j, i])), (len(pos),) * 2).tocsr(); A.data[:] = 1; A = diags(1 / np.maximum(np.asarray(A.sum(1)).ravel(), 1)) @ A
    for _ in range(10): W = .5 * W + .5 * (A @ W)
    if 'high' in k: W[pos[:, 1] > k['high']] = np.eye(len(names))[at('head')]
    top = np.argsort(-W, 1)[:, :4]; ww = np.take_along_axis(W, top, 1); ww[ww < .04] = 0; ww /= ww.sum(1, keepdims=True)
    # its picture is laid out anew; the head gets more of it
    grow = 1 + .8 * (W[:, at('head')] + W[:, at('jaw')])[:, None]; flat = pos.copy(); flat = ax['head'] + (flat - ax['head']) * grow; x = xatlas.Atlas(); x.add_mesh(flat.astype(np.float32), tri.astype(np.uint32), nr.astype(np.float32)); co = xatlas.ChartOptions(); co.max_cost = 5.; po = xatlas.PackOptions(); po.resolution = size; po.padding = 4; po.bilinear = True; x.generate(co, po); vm, ti, uv = x[0]; ti = ti.astype(np.int64); uv = uv * [x.width, x.height] / max(x.width, x.height, size); pos, nr, top, ww = pos[vm], nr[vm], top[vm], ww[vm]
    tt, tw = tangents(pos, nr, np.concatenate([uv, np.zeros((len(uv), 1))], 1), ti); tan = np.concatenate([tt, np.where(tw < 0, -1, 1)[:, None]], 1)
    # every dot of the picture looks up the nearest place on the fine model
    n2 = size * size; TP, TN, TT, Z = np.zeros((n2, 3)), np.zeros((n2, 3)), np.zeros((n2, 4)), np.full(n2, 1e9); texels(ti, uv.astype(float), size, pos, nr, tan, TP, TN, TT, Z); ok = np.flatnonzero(Z < 1e8); p, nn, tg = TP[ok], unit(TN[ok]), TT[ok]
    A, B, C = P[T[:, 0]], P[T[:, 1]], P[T[:, 2]]; fine = unit(np.cross(B - A, C - A)); _, near = cKDTree((A + B + C) / 3).query(p, 8, workers=3); best = np.full(len(p), 9.); hit = np.zeros(len(p), np.int64); bary = np.zeros((len(p), 3))
    for c in range(near.shape[1]):
        i = near[:, c]; e1, e2, v = B[i] - A[i], C[i] - A[i], p - A[i]; d11, d12, d22, d1, d2 = (e1 * e1).sum(1), (e1 * e2).sum(1), (e2 * e2).sum(1), (v * e1).sum(1), (v * e2).sum(1); q = d11 * d22 - d12 * d12 + 1e-20; b = np.clip((d22 * d1 - d12 * d2) / q, 0, 1); g = np.clip((d11 * d2 - d12 * d1) / q, 0, 1); o = np.maximum(b + g, 1); b /= o; g /= o; d = np.linalg.norm(v - e1 * b[:, None] - e2 * g[:, None], axis=1) + .012 * ((fine[i] * nn).sum(1) < .1); m = d < best; best[m] = d[m]; hit[m] = i[m]; bary[m] = np.stack([1 - b - g, b, g], 1)[m]
    mix = lambda a: (a[T[hit]] * bary[..., None]).sum(1); u = mix(U); hh, hw = col.shape[:2]; at_ = [(u[:, 1] % 1) * hh - .5, (u[:, 0] % 1) * hw - .5]; take = lambda m: np.stack([map_coordinates(m[..., i], at_, np.float32, order=1, mode='wrap') for i in range(3)], 1) / 255.
    rgb = take(col) ** 2.2; nb = take(bump_) * 2 - 1; rough = take(mr)[:, 1]; gn = unit(mix(N)); e1, e2 = B[hit] - A[hit], C[hit] - A[hit]; d1, d2 = U[T[hit, 1]] - U[T[hit, 0]], U[T[hit, 2]] - U[T[hit, 0]]; r = np.sign(d1[:, 0] * d2[:, 1] - d2[:, 0] * d1[:, 1])[:, None]; tx = (e1 * d2[:, 1:] - e2 * d1[:, 1:]) * r; ty = -(e2 * d1[:, :1] - e1 * d2[:, :1]) * r; tx = unit(tx - gn * (tx * gn).sum(1)[:, None]); ty = unit(ty - gn * (ty * gn).sum(1)[:, None]); g = unit(tx * nb[:, :1] + ty * nb[:, 1:2] + gn * np.maximum(nb[:, 2:], .05)); g = unit(g + nn * np.maximum(.15 - (g * nn).sum(1), 0)[:, None])
    # how much sky each place sees: from a blurred block of the body
    c = .012; lo = P.min(0) - .15; n = np.ceil((P.max(0) + .15 - lo) / c).astype(int); V = np.zeros(n, bool); V[tuple(((P - lo) / c).astype(int).T)] = True; V = binary_closing(V, iterations=2); V = np.stack([binary_fill_holes(V[:, :, i]) for i in range(n[2])], 2) | V; V = gaussian_filter(V.astype(np.float32), 2.2); shade = np.clip(1.12 - 1.5 * np.maximum(map_coordinates(V, ((p + nn * .028 - lo) / c).T - .5, order=1) - .10, 0), .25, 1); fineshade = gaussian_filter(col.astype(np.float32) @ [.3, .6, .1], 14); lum = rgb @ [.3, .6, .1]; even = map_coordinates(fineshade, at_, order=1, mode='wrap') / 255; even = even ** 2.2; detail = np.clip(lum / (even + .004), .2, 2.5)
    near_ = cKDTree(pos).query(p, 1)[1]; held = np.zeros((len(pos), len(names))); np.put_along_axis(held, top, ww, 1); held = held[near_]; glow = np.zeros(len(p))
    if kind == 'horse':      # coal on the outside, fire within: the hide is torn, mane and tail burn
        hair = np.clip(held[:, [at(n) for n in tails]].sum(1) * 1.3, 0, 1); hair = np.maximum(hair, step(.50, .66, even) * (p[:, 1] > .80) * step(.40, .375, p[:, 2] - .13 * step(1.06, 1.16, p[:, 1])) * (p[:, 2] > .02)); sub = np.clip(detail, .3, 2.2); coal = (.010 + .030 * sub[:, None] ** 1.5 * np.array([1., .93, .88])) * (.75 + .9 * even[:, None])
        flow = lambda q: np.stack([q[:, 0] * .3, -.5 - 1.2 * step(.62, .46, q[:, 1]), -1 + .8 * step(.62, .46, q[:, 1])], 1); e = np.concatenate([np.zeros((len(p), 4)) + .01, np.full((len(p), 2), 1.)], 1); ge, ce = Pelt(photo('ember.jpg'), .70, flow, .0012, border=0, own=1, bump=1.2, ember=True, piece=.11)(p, nn, nn, e); from beasts import many_noise as noise; z = noise(p * 5.5 + 50) * .6 + noise(p * 13 + 70) * .4; z = (z - z.mean()) * .28 / z.std(); z = step(-.02, .26, z + .20 * step(.45, .0, p[:, 1]) - .30 * step(.40, .55, p[:, 2])) * (1 - hair)
        col_ = coal * (1 - .75 * z[:, None]) + ce[:, :3] * .75 * z[:, None]; glow = ce[:, 3] * z; g = unit(g + (ge - nn) * z[:, None]); root = np.clip(1.15 * held[:, at('tail3')] + .5 * held[:, at('tail2')] + .8 * step(1.10, .84, p[:, 1]) * (p[:, 2] > 0), 0, 1); strand = np.clip((sub - .55) * 1.1, 0, 1); burn = hair * (.18 + .75 * root) * (.05 + .80 * strand ** 1.5); col_ = col_ * (1 - hair[:, None]) + hair[:, None] * (np.array([.03, .016, .01]) * sub[:, None] + np.array([1., .30, .045]) * burn[:, None]); glow = np.maximum(glow, burn * .85); rough = .36 + .25 * z + .2 * hair
        x, y, zz, r = k['eye']; on = step(r, r * .55, np.linalg.norm((p * [1, 1, 1]) * [0, 1, 1] - [0, y, zz], axis=1)) * (abs(p[:, 0]) > .03) * step(.10, .03, lum); glow = np.maximum(glow, on); col_ = col_ * (1 - on[:, None]) + np.array([1, .5, .08]) * on[:, None]; rgb = col_
    if kind == 'stag': grey = lum[:, None] * np.array([1.02, 1., .97]); rgb = (rgb * .28 + grey * .72); rgb = rgb * (.30 / rgb.mean()) ** .75; rgb = rgb / (1 + .35 * rgb)
    rgb = np.clip(rgb, 0, 1); rough = np.clip(rough, .42 if kind == 'horse' else .18, 1)
    tx = unit(tg[:, :3] - nn * (tg[:, :3] * nn).sum(1)[:, None]); bt = np.cross(nn, tx) * tg[:, 3:]; a = np.zeros((size, size, 4), np.uint8); b = np.zeros((size, size, 4), np.uint8); b[..., :2] = 128; b[..., 2] = 170; b[..., 3] = 255; yy, xx = ok // size, ok % size; a[yy, xx] = np.round(np.concatenate([np.sqrt(rgb), np.clip(glow, 0, 1)[:, None]], 1) * 255); b[yy, xx] = np.round(np.clip(np.stack([(g * tx).sum(1) * .5 + .5, (g * bt).sum(1) * .5 + .5, rough, shade * np.clip(.7 + .3 * detail, .6, 1)], 1), 0, 1) * 255); done = np.zeros((size, size), bool); done[yy, xx] = True
    for _ in range(7):
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)): q = np.roll(done, (dy, dx), (0, 1)) & ~done; a[q] = np.roll(a, (dy, dx), (0, 1))[q]; b[q] = np.roll(b, (dy, dx), (0, 1))[q]; done |= q
    # set straight, and as large as the others
    w = np.zeros((len(pos), len(names))); np.put_along_axis(w, top, ww, 1); put = np.einsum('bij,nbj->nbi', turns, pos[:, None] - was[None]) + will[None]; pos = (put * w[..., None]).sum(1); way = lambda v: unit((np.einsum('bij,nj->nbi', turns, v) * w[..., None]).sum(1)); nr = way(nr); tan = np.concatenate([way(tan[:, :3]), tan[:, 3:]], 1); big = k['big']; pos *= big; will = will * big; low = pos[:, 1].min(); pos[:, 1] -= low; will[:, 1] -= low
    os.makedirs(out, exist_ok=True); Image.fromarray(a[::-1]).save(f'{out}/{kind}_a.png', optimize=True); Image.fromarray(b[::-1]).resize((1024, 1024), Image.BOX).save(f'{out}/{kind}_b.png', optimize=True); write(f'{out}/{kind}.obfig', pos, nr, tan, uv, top, ww, ti, [(n, tuple(q), p_) for n, q, p_ in zip(names, will, parent)], 0); print(f'{kind}: {len(ti)} triangles, {len(pos)} points, {len(names)} bones, {pos.min(0).round(2)} {pos.max(0).round(2)}, off {np.percentile(best, [50, 99]).round(4)}, {time.time() - t0:.1f}s', flush=True)

if __name__ == '__main__':
    for n in sys.argv[2:]: build(n, sys.argv[1], int(os.environ.get('SIZE', 1280)))
