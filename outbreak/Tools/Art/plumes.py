"""Wings and tail for a bird whose model has folded ones: every feather by itself, with the barbs of a photographed one."""
import math, os, struct, tempfile, numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter
from figure import *
from pelt import strips, unit
from beasts import photo, smooth, v
def plume(row, light):
    """One black feather, in the grey that the game colours: the barbs of a photograph without its pattern, a pale shaft, and the blue gloss of a crow."""
    def f(u, w):
        global quills; quills = quills if 'quills' in globals() else strips(photo('feathers'), 3); l = quills(row, .05 + .95 * u, w) @ [.3, .6, .1]; l = gaussian_filter(l, .6); r = np.clip(l / (gaussian_filter(l, max(l.shape) * .045) + .004), .45, 1.9); shaft = np.exp(-(w / .055) ** 2) * (1 - u) ** .5; k = light * (.45 + .55 * r) * (1 - .30 * abs(w) ** 3) * (.80 + .25 * smooth(1, .4, u)) + .05 * shaft; dy, dx = np.gradient(r); gloss = np.clip(.5 + .5 * r, 0, 1)
        return np.stack([k * (.93 - .05 * gloss), k * (.95 - .02 * gloss), k * (1.10 + .28 * gloss)], -1), 0 * u, np.clip(-dx * .5, -.5, .5), np.clip(-dy * .5 - w * .18, -.7, .7), .40 + .10 * (1 - gloss), np.clip(.55 + .35 * r - .25 * smooth(.25, 0, u), .2, 1)
    return f
def wings():
    F = Figure(); F.share = .25; F.rows = [plume(2, .22), plume(1, .27), plume(0, .24)]; skin = dict(c=0x46464E, c2=0x2E2E36, mix=.5, rough=.5, k=.02, soft=.02, rel=(SMOOTH, 1, 0), glow=0); r = np.random.default_rng(4); F.bone('chest', (0, 0, 0)); F.bone('tail1', (0, 0, -.20), 'chest'); F.bone('tail2', (0, -.01, -.55), 'tail1'); F.bone('tail3', (0, -.02, -.95), 'tail2'); F.on('chest').style(skin); F.ball((0, 0, .02), (.05, .04, .08))
    at = lambda n: 1 - (1 - np.linspace(0, 1, n)) ** 1.7      # closer together towards the tip, which is round
    def profile(n, full): t = at(n); return np.clip((.30 + .70 * smooth(0, .25, t)) * np.sqrt(np.clip(1 - np.clip((t - full) / (1.012 - full), 0, 1) ** 2.2, 0, 1)), .02, 1)
    def feather(root, tip, wide, up, hang, row, n=5, bow=.03, full=.6, sweep=0.):
        root, tip = v(*root), v(*tip); d = tip - root; l = np.linalg.norm(d); d /= l; x = np.cross(d, v(*up)); x /= np.linalg.norm(x); u = np.cross(x, d); t = at(n); pts = root + d * (l * t)[:, None] + u * (bow * l * 4 * t * (1 - t))[:, None] + x * (sweep * l * t * t)[:, None]; F.blade(pts, profile(n, full) * wide, x, [hang(float(q)) for q in t], row, .05)
    stiff = lambda b: (lambda t: [(b, 1)]); lot = lambda: r.uniform(-1, 1)
    for s, n in ((-1, 'L'), (1, 'R')):
        F.bone('arm' + n, (s * .070, .045, .060), 'chest'); F.bone('fore' + n, (s * .270, .045, .060), 'arm' + n); F.bone('hand' + n, (s * .500, .045, .060), 'fore' + n); F.bone('tip' + n, (s * .760, .045, .050), 'hand' + n); F.on('arm' + n).style(skin); F.limb((s * .05, .035, .05), (s * .27, .044, .060), .034, .020, sq=(1, 1, 1.3)); F.on('fore' + n); F.limb((s * .27, .044, .060), (s * .50, .044, .060), .019, .012, sq=(1, 1, 1.6)); F.on('hand' + n); F.limb((s * .50, .044, .060), (s * .66, .044, .055), .011, .004, sq=(1, 1, 1.6))
        of = lambda x: stiff('arm' + n if x < .27 else 'fore' + n if x < .50 else 'hand' + n); bend = lambda t: [('hand' + n, 1 - .75 * float(smooth(.3, 1, t)) + 1e-4), ('tip' + n, .75 * float(smooth(.3, 1, t)) + 1e-4)]
        for i in range(10): t = i / 9; a = math.radians(99 - 84 * t ** .85); x = .505 + .150 * t; l = .36 + .17 * math.sin(t * 2.5) + .008 * lot(); feather((s * x, .041 - .0016 * i, .052), (s * (x + math.cos(a) * l), .041 - .0016 * i, .052 - math.sin(a) * l), .0350 - .003 * t, (0, 1, 0), bend, 0, 5, .025, .42 - .10 * t, .05 * s)
        for i in range(14): t = i / 13; x = .080 + .41 * t; feather((s * x, .040 - .0012 * i, .052), (s * (x + .030 + .03 * t + .004 * lot()), .034, .052 - .290 - .045 * t + .008 * lot()), .0275, (0, 1, 0), of(x), 0, 4, .03, .76)
        for row, (cnt, l, y, w, z0) in enumerate(((13, .165, .053, .0300, .060), (15, .105, .060, .0250, .066), (16, .068, .065, .0205, .076), (13, .048, .057, .0205, .098))):
            for i in range(cnt): t = i / (cnt - 1); x = .060 + .595 * t; e = max(0, (x - .5) / .16); m = l * (1 + .07 * lot()); feather((s * x, y - .010 * e, z0 - .012 * e), (s * (x + m * (.15 + .78 * e) + .003 * lot()), y - .007 - .008 * e, z0 - m * (1 - .45 * e)), w * (1 - .25 * e), (0, 1, 0), of(x), 1 if row else 2, 3, .07, .55)
        for i in range(10): t = i / 9; x = .085 + .55 * t; e = max(0, (x - .5) / .16); feather((s * x, .030, .070), (s * (x + .13 * (.15 + .7 * e)), .027, .070 - .14 * (1 - .4 * e)), .0320, (0, -1, 0), of(x), 1, 3, .04, .55)
        for i in range(15): t = (i % 5) / 4; k = i // 5; feather((s * (.040 + .050 * t), .078 - .016 * t - .004 * k, .070 - .045 * k), (s * (.046 + .066 * t + .005 * lot()), .068 - .016 * t - .004 * k, -.040 - .045 * k + .01 * lot()), .0165, (s * (.35 + .2 * t), 1, 0), stiff('chest' if t < .6 else 'arm' + n), 2 if i % 2 else 1, 3, .05, .70)      # over the shoulder, where wing and back meet
    tail = lambda q: [('tail1', max(1e-4, 1 - q * .8)), ('tail2', max(1e-4, q * .8))]
    for i in range(12): o = (i - 5.5) / 5.5; l = .37 - .075 * o * o; feather((o * .020, .004 - .0025 * abs(o * 5.5), -.17), (o * .165, -.018, -.17 - l), .0270 - .003 * abs(o), (0, 1, 0), tail, 0, 5, .01, .86, .05 * o)
    for i in range(11): o = (i - 5) / 5; feather((o * .030, .030 - .010 * abs(o), -.10), (o * .095, .010, -.30 + .05 * abs(o)), .0240, (0, 1, 0), stiff('tail1'), 1, 3, .05, .68)
    for i in range(7): o = (i - 3) / 3; feather((o * .025, -.030, -.10), (o * .060, -.014, -.27 + .03 * abs(o)), .0230, (0, -1, 0), stiff('tail1'), 1, 3, .05, .66)
    return F
def fledge(pos, nr, tan, uv, w, ti, bones, a, b):
    """Puts wings and tail to a body. Their pictures come to lie side by side."""
    size = a.shape[0]
    with tempfile.TemporaryDirectory() as d:
        wings().build(d, 'wings', tris=260, cell=.008, size=size); q = open(d + '/wings.obfig', 'rb').read(); n, ni, nb, _ = struct.unpack('<4I', q[4:20]); V = np.frombuffer(q, np.dtype([('p', '<f4', 3), ('n', 'i1', 4), ('t', 'i1', 4), ('u', '<u2', 2), ('i', 'u1', 4), ('w', 'u1', 4)]), n, 44); t2 = np.frombuffer(q, '<u2', ni, 44 + n * 32).reshape(-1, 3).astype(np.int64); o = 44 + n * 32 + ni * 2; b2 = [(q[o + i * 32:o + i * 32 + 16].split(b'\0')[0].decode(), struct.unpack('<3f', q[o + i * 32 + 20:o + i * 32 + 32]), struct.unpack('<i', q[o + i * 32 + 16:o + i * 32 + 20])[0]) for i in range(nb)]; a2, c2 = (np.asarray(Image.open(f'{d}/wings_{x}.png').convert('RGBA').resize((size, size), Image.LANCZOS))[::-1] for x in 'ab')
    names = [x[0] for x in bones]; out = list(bones)
    for x, p, r in b2:
        if x not in names: names.append(x); out.append((x, tuple(map(float, p)), names.index(b2[r][0])))
    W = np.zeros((len(pos) + n, len(names))); W[:len(pos), :w.shape[1]] = w
    for k in range(4): np.add.at(W, (len(pos) + np.arange(n), np.array([names.index(x[0]) for x in b2])[V['i'][:, k]]), V['w'][:, k] / 255.)
    half = lambda u, s: u * [.5, 1] + [s, 0]; return np.concatenate([pos, V['p']]), np.concatenate([nr, unit(V['n'][:, :3] / 127.)]), np.concatenate([tan, V['t'] / 127.]), np.concatenate([half(uv, 0), half(V['u'] / 65535., .5)]), W, np.concatenate([ti, t2 + len(pos)]), out, np.concatenate([a, a2], 1), np.concatenate([b, c2], 1)
