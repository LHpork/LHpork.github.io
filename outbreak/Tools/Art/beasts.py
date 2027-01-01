"""The animals that magic calls: a horse of embers, a stag, a wolf of frost, something under a hood, and a firebird. beasts.py <out dir> [name...]

All look along +z and stand on y = 0; the withers of whatever walks are 1 high. The names of the bones are what Familiars.cs looks for."""
import sys
from figure import *
from pelt import Pelt, strips
from scipy.ndimage import map_coordinates
PHOTOS = os.environ.get('PHOTOS', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'photos')); photo = lambda n: os.path.join(PHOTOS, n + '.jpg')
def grows(p):
    """Which way the hair of an animal lies: back from the nose, down the neck, along the trunk, down the legs."""
    y, z = p[:, 1], p[:, 2]; leg = np.clip((.66 - y) / .12, 0, 1); neck = np.clip((z - .30) / .12, 0, 1) * (1 - leg); d = np.stack([p[:, 0] * .6, -.35 - 1.6 * leg - .35 * neck, -1 + .9 * leg + .25 * neck], 1); return d
def v(*a): return np.array(a, float)
def sides(f): f(-1, 'L'); f(1, 'R')
def smooth(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def grain(u, v, n, seed=0): return many_noise(np.stack([u.ravel() * n + seed, v.ravel() * n, np.full(u.size, seed * 1.7)], 1)).reshape(u.shape)
@nb.njit(parallel=True)
def many_noise(P):
    o = np.empty(len(P))
    for i in nb.prange(len(P)): o[i] = fbm(P[i, 0], P[i, 1], P[i, 2], 4)
    return o

def legs(F, s, n, p, skin, horn):
    """One front and one hind leg. p: places of the joints (height, ahead), how wide apart, and how thick. Muscle above, sinew below."""
    x, t = p['apart'], p['thick']; J = lambda y, z, dx=0.: v(s * (x + dx), y, z)
    sc, sh, el, kn, fe, ho = [J(*q) for q in p['fore']]; F.bone('scap' + n, sc, 'chest'); F.bone('arm' + n, sh, 'scap' + n); F.bone('fore' + n, el, 'arm' + n); F.bone('mid' + n, kn, 'fore' + n); F.bone('toe' + n, fe, 'mid' + n)
    hi, st, hk, hf, hh = [J(*q) for q in p['hind']]; F.bone('thigh' + n, hi, 'pelvis'); F.bone('shin' + n, st, 'thigh' + n); F.bone('hock' + n, hk, 'shin' + n); F.bone('heel' + n, hf, 'hock' + n); out = v(s, 0, 0); ahead = v(0, 0, 1); up = v(0, 1, 0); m = p['muscle']
    # the shoulder blade and its two muscles, the arm, the forearm with the bundles that end above the knee
    F.on('scap' + n).style(skin, k=.055, soft=.04); F.limb(sc + out * .005, sh + up * .05, .040 * m, .056 * m, sq=(1, 1, 1.5), k=.07); F.limb(sc * (1, 1, 1) + v(0, -.02, -.075), el + v(0, .06, -.02), .036 * m, .050 * m, sq=(1, 1, 1.35), k=.06); F.on('arm' + n).style(k=.045, soft=.03); F.ball(sh + v(0, -.005, -.005), (.050 * m, .066 * m, .060 * m)); F.limb(sh + up * .01, el + v(0, .01, .01), .052 * m, .048 * m, sq=(1, 1, 1.3)); F.ball(el + v(0, .05, -.055), (.038 * m, .060 * m, .052 * m), k=.04)
    F.on('fore' + n).style(k=.028, soft=.016); mid = el * .62 + kn * .38; F.limb(el + up * .01, kn, .050 * t, .027 * t, sq=(1, 1, 1.2), swell=1); F.limb(el + v(s * .010, -.01, .022), mid + v(s * .006, -.05, .016), .032 * t * m, .016 * t, k=.022); F.limb(el + v(-s * .004, -.01, -.030), mid + v(0, -.06, -.018), .028 * t * m, .014 * t, k=.022); F.ball(el + v(0, .012, -.048), (.018, .026, .018), k=.03)
    F.on('mid' + n).style(k=.016, soft=.010); F.ball(kn, (.031 * t, .036 * t, .033 * t)); F.ball(kn + v(0, .0, -.026 * t), (.014 * t, .020 * t, .014 * t), k=.014); F.limb(kn + v(0, -.02, .004), fe + v(0, .01, .002), .0205 * t, .0185 * t, k=.014); F.limb(kn + v(0, -.02, -.022 * t), fe + v(0, .02, -.022 * t), .0105 * t, .0115 * t, k=.007)
    F.on('thigh' + n).style(k=.060, soft=.04); F.ball(hi + v(s * .012, -.02, -.02), (.066 * m, .125 * m, .118 * m)); F.limb(hi + v(s * .015, .03, .03), st + v(s * .008, .03, .0), .060 * m, .050 * m, sq=(1, 1, 1.5)); F.limb(hi + v(s * .004, -.01, -.095), (st + hk) / 2 + v(0, .03, -.028), .056 * m, .034 * m, sq=(1, 1, 1.45), k=.06); F.limb(hi + v(-s * .01, -.06, -.02), (st + hk) / 2 + v(0, .03, -.005), .055 * m, .036 * m, k=.05); F.ball(st + v(s * .010, .008, .012), (.040 * m, .052 * m, .042 * m), k=.04)
    F.on('shin' + n).style(k=.028, soft=.018); F.limb(st, hk, .060 * t * m, .024 * t, sq=(1, 1, 1.3), swell=1); F.limb(st + v(s * .012, -.03, .020), (st + hk) / 2 + v(s * .004, -.03, .018), .030 * t * m, .014 * t, k=.022); F.limb((st + hk) / 2 + v(0, .03, -.026), hk + v(0, .032, -.040 * t), .020 * t, .0110 * t, k=.030)
    F.on('hock' + n).style(k=.016, soft=.010); F.ball(hk + v(0, -.005, 0), (.030 * t, .042 * t, .036 * t)); F.limb(hk + v(0, .0, -.012), hk + v(0, .034, -.046 * t), .018 * t, .0135 * t, k=.016); F.limb(hk + v(0, -.02, 0), hf + v(0, .01, 0), .0225 * t, .0190 * t, k=.014); F.limb(hk + v(0, .01, -.036 * t), hf + v(0, .02, -.022 * t), .0105 * t, .0115 * t, k=.007)
    for a, b, bone in ((fe, ho, 'toe'), (hf, hh, 'heel')):
        F.on(bone + n)
        if p['foot'] == 'paw':
            F.style(skin, k=.014, soft=.007); F.limb(a, b + v(0, .012, .0), .026 * t, .030 * t); F.ball(b + v(0, .012, .008), (.038, .026, .048), k=.016)
            for i, (q, z) in enumerate(((-.027, .032), (-.010, .050), (.010, .050), (.027, .032))): c = b + v(q, .006, z); F.style(skin, k=.008, soft=.004); F.ball(c, (.0125, .0165, .024)); F.style(horn, k=.003, soft=.002, rel=(SMOOTH, 1, 0)); F.path([c + v(0, .004, .016), c + v(0, .0, .032), c + v(0, -.010, .040)], (.0052, .0014)); F.style(skin)
        else:
            w = p['foot']; F.style(k=.014, soft=.008); F.ball(a + v(0, 0, -.004), (.026 * t, .030 * t, .030 * t)); F.limb(a, b + v(0, .040, -.012), .0215 * t, .0225 * t); F.ball(a + v(0, -.012, -.028 * t), (.014 * t, .018 * t, .013 * t), k=.012); F.ring(b + v(0, .046, -.006), .024 * w, .007, k=.008, rot=rotx(.35)); F.style(horn, k=.004, soft=.003, rel=(RIBS, 5, .0008))
            if p.get('split'): [F.limb(b + v(q * .0145, .038, -.006), b + v(q * .016, .008, .022), .0150 * w, .0175 * w, sq=(1, 1, 1.45)) for q in (-1, 1)]; F.style(skin, k=.006); [F.ball(a + v(q * .013, -.016, -.030 * t), (.007, .011, .007), **horn) for q in (-1, 1)]
            else: F.limb(b + v(0, .040, -.008), b + v(0, .010, .010), .0270 * w, .0385 * w, sq=(1, 1, 1.12)); F.cut('box', b + v(0, -.045, .0), (.09, .045, .11), .002, k=.002)

def spine(F, p, skin):
    """Trunk and neck. What a ribcage, a belly, loins and a neck with its crest and throat look like under a hide."""
    F.bone('pelvis', p['root']); F.bone('spine', p['back'], 'pelvis'); F.bone('chest', p['rib'], 'spine'); a, b, c = [v(*q) for q in p['neck']]; F.bone('neck', a, 'chest'); F.bone('crest', b, 'neck'); F.bone('head', c, 'crest'); F.style(skin, k=.07, soft=.05)
    for bone, at, r in p['trunk']: F.on(bone); F.ball(at, r)
    for i in range(7):      # ribs, only just
        z = .17 - i * .058; w = p['ribs'] * (1 - .018 * (i - 2) ** 2); [(F.on('chest' if i < 3 else 'spine'), F.path([(s * w * .55, .90, z + .03), (s * w, .78, z), (s * w * .95, .69, z - .012)], .006, k=.045, soft=.03)) for s in (-1, 1)]
    w, hi, n0, n1, n2 = p['necks']; F.on('neck').style(k=.065, soft=.045); F.limb(a + v(0, -.02, -.05), b, n0, n1, sq=(1, hi, hi)); F.limb(a + v(0, -.10, .015), b + v(0, -.05, .025), n0 * .72, n1 * .7, sq=(1, 1.3, 1.3)); F.on('crest'); F.limb(b, c + v(0, -.015, -.02), n1, n2, sq=(1, hi, hi)); F.style(k=.03, soft=.03); [(F.on('neck'), F.limb(a + v(s * n0 * .62, -.11, .05), b + v(s * n1 * .62, -.035, .035), .026 * w, .020 * w), F.on('crest'), F.limb(b + v(s * n1 * .62, -.035, .035), c + v(s * n2 * .6, -.05, .0), .020 * w, .016 * w)) for s in (-1, 1)]; return a, b, c

def eye(F, at, r, lid, s, glow=0., c=0x080605):
    """An eye with its lids, set into the skull."""
    F.style(lid, k=.010, soft=.004); F.ball(at + v(-s * r * .35, 0, 0), (r * 1.25, r * 1.30, r * 1.45)); F.style(c=c, c2=c, mix=0, glow=glow, rough=.06, k=.001, soft=.0012, rel=(SMOOTH, 1, 0)); F.ball(at + v(s * r * .30, .0, .1 * r), (r * .88, r * .78, r * 1.02)); F.style(lid, glow=0, k=.005, soft=.003, rel=(SMOOTH, 1, 0)); F.path([at + v(s * r * .62, -.05 * r, -r * 1.35), at + v(s * r * 1.02, r * .72, -r * .45), at + v(s * r * .98, r * .80, r * .45), at + v(s * r * .48, .1 * r, r * 1.5)], r * .30); F.path([at + v(s * r * .62, -.05 * r, -r * 1.35), at + v(s * r * .92, -r * .66, -r * .3), at + v(s * r * .84, -r * .66, r * .5), at + v(s * r * .48, .1 * r, r * 1.5)], r * .24)

def tail(F, pts, parent='pelvis'):
    for i, q in enumerate(pts): F.bone(f'tail{i + 1}', q, f'tail{i}' if i else parent)

def horse():
    """Burnt black and cracked, with the fire still in it."""
    F = Figure(); F.pelt = Pelt(photo('ember'), .62, grows, .0016, border=.0, own=.85, bump=1.3, ember=True, piece=.10, over=.42); skin = dict(c=0x17110E, c2=0x060505, mix=.7, rough=.52, glow=0., pulse=0, rel=(SKIN, 30, .0012)); fine = skin; horn = dict(c=0x0B0908, c2=0x1E1612, mix=.6, rough=.35, glow=.25, pulse=1)
    a, b, H = spine(F, dict(root=(0, .86, -.34), back=(0, .88, -.10), rib=(0, .84, .14), neck=[(0, .87, .34), (0, 1.07, .53), (0, 1.25, .675)], ribs=.150, necks=(1, 2.05, .082, .058, .044),
        trunk=[('pelvis', (0, .835, -.37), (.128, .135, .165)), ('pelvis', (0, .90, -.30), (.072, .068, .17)), ('spine', (0, .745, -.12), (.155, .175, .24)), ('pelvis', (0, .74, -.27), (.125, .130, .14)), ('spine', (0, .90, -.10), (.070, .060, .20)), ('chest', (0, .755, .10), (.150, .190, .22)), ('chest', (0, .76, .27), (.118, .165, .135)), ('chest', (0, .935, .19), (.040, .058, .135)), ('chest', (.052, .68, .37), (.056, .075, .052)), ('chest', (-.052, .68, .37), (.056, .075, .052))]), skin)
    def head(s, n):
        F.on('head').style(fine, k=.020, soft=.012); F.ball(H + v(s * .036, -.085, .070), (.024, .070, .066), rot=rotx(.3)); F.limb(H + v(s * .036, -.040, .085), H + v(s * .026, -.150, .215), .012, .008, k=.018); F.limb(H + v(s * .030, .010, .070), H + v(s * .046, -.012, .120), .016, .013, k=.018); eye(F, H + v(s * .050, -.030, .112), .0165, fine, s, .9, 0xFFB040); F.style(fine, k=.010, soft=.006); F.ball(H + v(s * .024, -.212, .305), (.019, .026, .024)); F.cut('ball', H + v(s * .036, -.212, .318), (.012, .017, .011), k=.007, rot=rotx(.5)); F.bone('ear' + n, H + v(s * .034, .045, .0), 'head'); F.style(fine, k=.010, soft=.005); q = H + v(s * .034, .045, .0); F.path([q, q + v(s * .010, .045, .006), q + v(s * .006, .088, .016), q + v(-s * .002, .118, .024)], (.019, .004), sq=(1, 1, .8)); F.cut('limb', q + v(s * .012, .030, .018), q + v(s * .004, .088, .028), .011, .004, k=.005)
    F.on('head').style(fine, k=.030, soft=.02); F.ball(H + v(0, .005, .035), (.050, .050, .072)); F.limb(H + v(0, -.005, .085), H + v(0, -.165, .262), .040, .027, sq=(1, 1, 1.1)); F.limb(H + v(0, -.085, .080), H + v(0, -.205, .235), .030, .020, sq=(1, 1.3, 1.3)); F.ball(H + v(0, -.212, .290), (.032, .036, .036)); F.ball(H + v(0, -.243, .300), (.025, .014, .022), k=.014); F.bone('jaw', H + v(0, -.10, .06), 'head'); F.on('jaw'); F.limb(H + v(0, -.155, .110), H + v(0, -.245, .255), .026, .016, k=.018); F.ball(H + v(0, -.256, .268), (.021, .015, .020), k=.012); sides(head)
    F.on('head').style(fine, k=.004); F.cut('path', [H + v(-.040, -.222, .250), H + v(-.022, -.240, .322), H + v(.022, -.240, .322), H + v(.040, -.222, .250)], .0035, k=.006)
    p = dict(apart=.098, thick=1.0, muscle=1.0, foot=1.0, fore=[(.94, .20, -.055), (.70, .375, -.010), (.575, .235, -.002), (.335, .250, -.012), (.120, .250, -.014), (.0, .285, -.014)], hind=[(.80, -.355, -.012), (.600, -.240, .004), (.395, -.430, -.016), (.120, -.420, -.018), (.0, -.385, -.018)])
    tail(F, [(0, .90, -.53), (0, .78, -.60), (0, .62, -.63)]); F.on('tail1').style(skin, k=.03, soft=.02); F.path([(0, .91, -.49), (0, .86, -.57), (0, .76, -.605)], (.030, .012)); sides(lambda s, n: legs(F, s, n, p, skin, horn)); return F, dict(tris=11000, cell=.0075, size=1536)

def antlers(F, H, c):
    def one(s, n):
        q = H + v(s * .030, .050, -.010); F.on('head').style(c, k=.010, soft=.005, rel=(FIBRE, 5, .0016)); F.ring(q, .016, .006, rot=rotz(-s * .35)); beam = [q + v(s * x, y, z) for x, y, z in ((0, 0, 0), (.060, .080, -.060), (.135, .190, -.115), (.190, .320, -.115), (.205, .440, -.060), (.180, .540, .005))]; F.path(beam, (.0150, .0060), k=.006)
        for i, d in ((0, (.030, .050, .150)), (1, (.050, .060, .140)), (2, (.040, .110, .120)), (3, (.070, .125, -.050)), (4, (.075, .100, -.055)), (4, (-.040, .125, .075))): o = beam[i] * .7 + beam[i + 1] * .3; d = v(s * d[0], d[1], d[2]); F.path([o, o + d * .5 + v(0, -.010, .008), o + d * .9 + v(0, .012, 0), o + d * 1.05 + v(0, .030, -.006)], (.0100, .0022), k=.006)
    sides(one)

def stag():
    """Red deer in its winter coat, with a mane at the throat."""
    F = Figure(); F.pelt = Pelt(photo('fur'), .34, grows, .0016, bump=1.1, deep=.75, piece=.045); skin = dict(c=0xB9B4AC, c2=0x6E6861, mix=.55, rough=.62, rel=(FIBRE, 9, .0010)); fine = {**skin, 'rel': (FIBRE, 12, .0005)}; horn = dict(c=0x3A332E, c2=0x15110F, mix=.5, rough=.35); bone_ = dict(c=0xD8CFBE, c2=0x6A5B4A, mix=.6, rough=.5)
    a, b, H = spine(F, dict(root=(0, .88, -.33), back=(0, .88, -.10), rib=(0, .85, .13), neck=[(0, .87, .31), (0, 1.06, .445), (0, 1.245, .535)], ribs=.112, necks=(.85, 1.75, .068, .050, .036),
        trunk=[('pelvis', (0, .845, -.35), (.100, .112, .145)), ('pelvis', (0, .90, -.29), (.056, .052, .15)), ('spine', (0, .775, -.12), (.120, .138, .23)), ('pelvis', (0, .775, -.26), (.098, .105, .13)), ('spine', (0, .895, -.10), (.055, .048, .19)), ('chest', (0, .765, .09), (.122, .172, .20)), ('chest', (0, .77, .25), (.098, .150, .120)), ('chest', (0, .925, .17), (.036, .050, .12)), ('chest', (0, .70, .33), (.066, .085, .055))]), skin)
    F.on('neck').style(skin, k=.03, soft=.03, rel=(FIBRE, 6, .007)); F.limb((0, .78, .40), b + v(0, -.095, .045), .050, .038, sq=(1, 1.4, 1.2)); F.on('crest'); F.limb(b + v(0, -.095, .045), H + v(0, -.100, .015), .036, .022, sq=(1, 1.4, 1.2))
    def head(s, n):
        F.on('head').style(fine, k=.018, soft=.010); F.ball(H + v(s * .026, -.050, .060), (.020, .044, .050), rot=rotx(.5)); eye(F, H + v(s * .040, -.006, .090), .0145, fine, s); F.style(fine, k=.008, soft=.005); F.limb(H + v(s * .030, -.018, .112), H + v(s * .024, -.032, .140), .006, .004, c=0x2A2420, k=.006); F.cut('ball', H + v(s * .0150, -.098, .2525), (.0070, .0065, .008), k=.005); F.bone('ear' + n, H + v(s * .040, .030, -.020), 'head'); q = H + v(s * .040, .030, -.020); F.path([q, q + v(s * .050, .022, -.012), q + v(s * .098, .042, -.018), q + v(s * .140, .052, -.014)], (.013, .005), sq=(1, 1.9, .75), swell=0, k=.010); F.cut('path', [q + v(s * .030, .014, .010), q + v(s * .075, .036, .004), q + v(s * .115, .048, -.002)], (.0125, .005), sq=(1, 1.7, .6), k=.005)
    F.on('head').style(fine, k=.024, soft=.015); F.ball(H + v(0, .010, .030), (.043, .046, .062)); F.limb(H + v(0, .005, .080), H + v(0, -.078, .225), .0320, .0190, sq=(1, 1, 1.05)); F.limb(H + v(0, -.045, .065), H + v(0, -.105, .205), .0230, .0145, sq=(1, 1.2, 1.2)); F.style(c=0x14110F, c2=0x0A0808, mix=.4, rough=.16, rel=(SKIN, 90, .0006), k=.012, soft=.004); F.ball(H + v(0, -.092, .242), (.0190, .0165, .0150)); F.bone('jaw', H + v(0, -.060, .050), 'head'); F.on('jaw').style(fine, k=.014, soft=.01); F.limb(H + v(0, -.080, .080), H + v(0, -.122, .215), .0180, .0110); sides(head); antlers(F, H, bone_)
    F.on('head').style(fine, k=.004); F.cut('path', [H + v(-.030, -.094, .170), H + v(-.018, -.112, .232), H + v(.018, -.112, .232), H + v(.030, -.094, .170)], .0026, k=.005)
    p = dict(apart=.076, thick=.78, muscle=.90, foot=.80, split=1, fore=[(.93, .19, -.040), (.715, .340, -.006), (.600, .225, 0), (.345, .235, -.008), (.120, .232, -.010), (.0, .262, -.010)], hind=[(.82, -.335, -.010), (.630, -.235, .004), (.410, -.435, -.010), (.120, -.410, -.012), (.0, -.380, -.012)])
    tail(F, [(0, .92, -.49), (0, .87, -.55)]); F.on('tail1').style(skin, k=.02, soft=.02); F.path([(0, .925, -.47), (0, .89, -.545), (0, .82, -.575)], (.026, .012), sq=(1, 1, .6)); sides(lambda s, n: legs(F, s, n, p, skin, horn)); return F, dict(tris=12000, cell=.0065, size=1536)

def wolf():
    """A grey wolf in winter. Its fur makes half of it."""
    F = Figure(); F.pelt = Pelt(photo('fur'), .62, grows, .0016, bump=1.6, deep=1.1, piece=.06); skin = dict(c=0xB4B8BC, c2=0x6C7884, mix=.75, rough=.60, rel=(FIBRE, 5, .0060)); fine = {**skin, 'rel': (FIBRE, 9, .0016)}; back = {**skin, 'c': 0x8E9AA6, 'c2': 0x3E4852}; horn = dict(c=0x1C1A1C, c2=0x0A0A0B, mix=.5, rough=.3)
    a, b, H = spine(F, dict(root=(0, .86, -.42), back=(0, .88, -.16), rib=(0, .84, .12), neck=[(0, .88, .32), (0, .97, .47), (0, 1.055, .60)], ribs=.103, necks=(1.1, 1.35, .100, .088, .066),
        trunk=[('pelvis', (0, .83, -.43), (.112, .118, .150)), ('spine', (0, .785, -.18), (.112, .125, .24)), ('pelvis', (0, .78, -.34), (.095, .100, .12)), ('chest', (0, .755, .07), (.128, .172, .22)), ('chest', (0, .77, .26), (.116, .158, .14)), ('chest', (0, .69, .33), (.085, .100, .080))]), skin)
    F.style(back, k=.05, soft=.035); [(F.on(n), F.limb(p, q, .060, .060, sq=(1, .8, 1))) for n, p, q in (('pelvis', (0, .895, -.50), (0, .905, -.30)), ('spine', (0, .905, -.30), (0, .905, -.05)), ('chest', (0, .905, -.05), (0, .935, .24)), ('neck', (0, .935, .24), b + v(0, .070, -.03)))]
    F.on('neck').style(skin, k=.05, soft=.035, rel=(FIBRE, 4, .011)); [F.ball((s * .070, .86, .40), (.068, .105, .080)) for s in (-1, 1)]; F.ball((0, .78, .42), (.072, .100, .060)); F.on('crest'); [F.ball(H + v(s * .066, -.040, -.030), (.046, .078, .062)) for s in (-1, 1)]
    def head(s, n):
        F.on('head').style(fine, k=.022, soft=.012); F.ball(H + v(s * .050, -.030, .055), (.040, .046, .052)); F.limb(H + v(s * .022, .024, .105), H + v(s * .050, .022, .070), .014, .012, k=.016); eye(F, H + v(s * .037, .004, .116), .0112, {**fine, 'c': 0x3A4048}, s, .9, 0x8FE8FF); F.style(fine, k=.008, soft=.005); F.ball(H + v(s * .017, -.048, .212), (.0180, .0180, .040)); F.cut('ball', H + v(s * .0105, -.0355, .2640), (.0058, .0050, .0075), k=.003); F.bone('ear' + n, H + v(s * .046, .050, .010), 'head'); q = H + v(s * .046, .050, .010); F.style({**back, 'rel': (FIBRE, 9, .0016)}, k=.014, soft=.006); F.path([q + v(0, -.010, 0), q + v(s * .010, .040, -.004), q + v(s * .014, .088, -.004), q + v(s * .014, .114, -.002)], (.030, .005), sq=(1.35, 1, .8)); F.style(c=0x4A4444, k=.005); F.cut('path', [q + v(s * .006, .012, .020), q + v(s * .013, .055, .013), q + v(s * .014, .092, .008)], (.020, .005), sq=(1.3, 1, .9), k=.006)
    F.on('head').style(fine, k=.030, soft=.016); F.ball(H + v(0, .012, .035), (.064, .056, .074)); F.ball(H + v(0, .006, .095), (.042, .032, .040)); F.limb(H + v(0, -.012, .110), H + v(0, -.036, .236), .0330, .0220, sq=(1, 1, 1)); F.style(c=0x0C0B0D, c2=0x1A181A, mix=.4, rough=.14, rel=(SKIN, 120, .0006), k=.005, soft=.003); F.ball(H + v(0, -.030, .262), (.0150, .0120, .0115)); F.bone('jaw', H + v(0, -.055, .060), 'head'); F.on('jaw').style(fine, k=.014, soft=.008); F.limb(H + v(0, -.066, .070), H + v(0, -.078, .214), .0300, .0150, k=.02); sides(head)
    F.on('head').style(c=0x14090A, rough=.3, k=.004); F.cut('path', [H + v(-.040, -.062, .120), H + v(-.020, -.068, .245), H + v(.020, -.068, .245), H + v(.040, -.062, .120)], .0045, k=.006); F.style(c=0xE8E2D2, c2=0xB8AA90, mix=.5, rough=.25, k=.001, soft=.001, rel=(SMOOTH, 1, 0)); [F.limb(H + v(s * .0165, -.058, .236), H + v(s * .0165, -.084, .238), .0046, .0009) for s in (-1, 1)]; F.on('jaw'); [F.limb(H + v(s * .0120, -.074, .218), H + v(s * .0140, -.052, .222), .0038, .0009) for s in (-1, 1)]
    p = dict(apart=.082, thick=.98, muscle=.94, foot='paw', fore=[(.92, .20, -.030), (.690, .345, -.008), (.540, .225, -.004), (.215, .245, -.010), (.085, .250, -.010), (.0, .275, -.010)], hind=[(.80, -.420, -.008), (.550, -.300, .004), (.280, -.510, -.010), (.085, -.490, -.010), (.0, -.465, -.010)])
    tail(F, [(0, .885, -.56), (0, .80, -.70), (0, .69, -.80)]); F.style(back, k=.03, soft=.02, rel=(FIBRE, 4, .012)); q = [v(0, .88, -.54), v(0, .82, -.67), v(0, .72, -.78), v(0, .58, -.86), v(0, .46, -.89)]; w = (.036, .058, .066, .050, .010); [(F.on(f'tail{min(3, i + 1)}'), F.limb(q[i], q[i + 1], w[i], w[i + 1])) for i in range(4)]; sides(lambda s, n: legs(F, s, n, p, skin, horn)); return F, dict(tris=12000, cell=.0075, size=1536)
def cloth(u, v):
    """A rag: the photograph, along it, darker and thinner towards its edges."""
    global rag; rag = rag if 'rag' in globals() else Pelt(photo('cloth'), 1, None, .0012, border=0); n = rag.n; at = [(u * .9 + .05) * n, (v * .10 + .5) * n]; k = map_coordinates(rag.ratio, at, order=1, mode='mirror'); e = smooth(.75, 1., abs(v)); c = np.stack([map_coordinates(rag.rgb[..., q], at, order=1, mode='mirror') for q in range(3)], -1) * (1.5 - .6 * e)[..., None]; return c, 0 * u, np.clip(-map_coordinates(rag.hy, at, order=1, mode='mirror') * 1.5, -1, 1), np.clip(-map_coordinates(rag.hx, at, order=1, mode='mirror') * 1.5, -1, 1), np.clip(.86 + 0 * u, 0, 1), np.clip(.4 + .6 * k, 0, 1)
def plume(row, tint, hot):
    """One feather: the photograph of a real one. Towards its tip it burns."""
    def f(u, v):
        global quills; quills = quills if 'quills' in globals() else strips(photo('feathers'), 3); c = quills(row, .05 + .95 * u, v); l = c @ [.3, .6, .1]; g = np.clip(hot * (c[..., 0] * 1.1 - c[..., 2]) * smooth(.15, 1., u + .2), 0, 1); dy, dx = np.gradient(np.sqrt(l)); return c * np.array(tint), g, np.clip(-dx * 5, -.8, .8), np.clip(-dy * 2.2 - v * .1, -.8, .8), .45 + 0 * u, np.clip(.5 + 1.2 * np.sqrt(l), 0, 1)
    return f

def shade():
    """Something tall under a hood, in rags that were a cloak once. It has hands, and hardly a face. It never touches the floor."""
    F = Figure(); F.rows = [cloth]; F.pelt = Pelt(photo('cloth'), .75, lambda p: np.stack([p[:, 0] * 0, -1 + 0 * p[:, 1], p[:, 0] * 0], 1) + (abs(p[:, 0]) > .22)[:, None] * np.array([[0, 1, 0]]) + (abs(p[:, 0]) > .22)[:, None] * np.stack([np.sign(p[:, 0]), 0 * p[:, 0], 0 * p[:, 0]], 1), .0014, border=.0, bump=1.5, own=.35, piece=.12); r = np.random.default_rng(5); rag = dict(c=0x1B1C20, c2=0x08090B, mix=.7, rough=.88, rel=(FIBRE, 5, .0060)); skin = dict(c=0x7F8C88, c2=0x38413F, mix=.8, rough=.26, rel=(SKIN, 34, .0022)); H = v(0, 1.60, .035)
    F.bone('chest', (0, 1.36, 0)); F.bone('head', (0, 1.52, 0), 'chest'); F.bone('hem', (0, 1.06, 0), 'chest'); F.bone('low', (0, .78, 0), 'hem')
    for n, a in (('F', 0), ('B', math.pi), ('L', -math.pi / 2), ('R', math.pi / 2)):
        for i, (y, w) in enumerate(((.92, .17), (.58, .22), (.24, .25))): F.bone(f'rag{n}{i + 1}', (math.sin(a) * w * 1.1, y, math.cos(a) * w * .8), f'rag{n}{i}' if i else 'hem')
    for s, n in ((-1, 'L'), (1, 'R')): F.bone('arm' + n, (s * .165, 1.40, 0), 'chest'); F.bone('fore' + n, (s * .46, 1.40, 0), 'arm' + n); F.bone('hand' + n, (s * .75, 1.40, 0), 'fore' + n)
    # the cloak: shoulders, and folds that fall from them
    F.on('chest').style(rag, k=.07, soft=.05); F.ball((0, 1.37, -.01), (.175, .085, .105)); F.limb((0, 1.36, 0), (0, 1.10, 0), .125, .135, sq=(1.25, 1, 1)); F.on('hem'); F.limb((0, 1.12, 0), (0, .80, 0), .135, .155, sq=(1.25, 1, 1)); F.on('low'); F.limb((0, .80, 0), (0, .56, -.01), .150, .115, sq=(1.25, 1, 1))
    for i in range(17):
        a = i / 17 * 2 * math.pi + r.uniform(-.1, .1); q = lambda y, w: (math.sin(a) * w * 1.25, y, math.cos(a) * w); F.style(k=.030, soft=.03); F.on('chest'); F.path([q(1.38, .10), q(1.22, .128), q(1.06, .140)], (.016, .020)); F.on('hem'); F.path([q(1.06, .140), q(.90, .150), q(.76, .160)], (.020, .024)); F.on('low'); F.path([q(.76, .160), q(.62, .150), q(.50 + r.uniform(-.05, .05), .140)], (.024, .006))
    # the hood, its rim, and what is in it
    F.on('head').style(rag, k=.035, soft=.02); F.ball(H + v(0, .030, -.025), (.118, .150, .145)); F.limb(H + v(0, .125, -.02), H + v(0, .150, -.14), .050, .020, k=.06); F.limb(H + v(0, .150, -.14), H + v(0, .07, -.23), .022, .008, k=.03); F.ball(H + v(0, -.10, -.03), (.130, .085, .110)); F.cut('ball', H + v(0, -.010, .110), (.088, .122, .150), k=.02); F.style(k=.012); F.path([H + v(math.sin(a) * .098, -.005 + math.cos(a) * .135, .068 + .035 * math.cos(a)) for a in np.linspace(-2.5, 2.5, 13)], .0125)
    F.style(skin, k=.016, soft=.006); F.ball(H + v(0, .010, -.010), (.066, .085, .070)); F.limb(H + v(0, -.03, .020), H + v(0, -.085, .030), .045, .030); [(F.ball(H + v(s * .036, -.010, .042), (.018, .012, .020)), F.cut('ball', H + v(s * .026, .018, .066), (.019, .017, .020), k=.010)) for s in (-1, 1)]; F.cut('ball', H + v(0, -.064, .070), (.016, .024, .026), k=.008)
    def side(s, n):
        y = 1.40; F.on('arm' + n).style(rag, k=.05, soft=.03); F.limb((s * .15, y, 0), (s * .46, y, 0), .075, .068); F.on('fore' + n); F.limb((s * .46, y, 0), (s * .66, y - .015, 0), .068, .088, sq=(1, 1.15, 1)); F.cut('limb', (s * .60, y - .008, 0), (s * .74, y - .02, 0), .050, .088, k=.01); [F.path([(s * .48, y + math.cos(a) * .066, math.sin(a) * .066), (s * .66, y - .01 + math.cos(a) * .098, math.sin(a) * .088)], (.010, .014), k=.02) for a in np.linspace(0, 5.6, 9)]
        F.style(skin, k=.014, soft=.008, rel=(FIBRE, 6, .0022)); F.limb((s * .50, y, .006), (s * .745, y, .006), .020, .0155); F.limb((s * .50, y, -.012), (s * .745, y, -.010), .017, .0125); F.on('hand' + n); F.ball((s * .795, y, 0), (.048, .0165, .036), rel=(SKIN, 50, .0014)); F.limb((s * .735, y, 0), (s * .77, y, 0), .019, .020)
        for f, z, d, l in (('thumb', .034, v(.70, -.10, .72), (.052, .046)), ('index', .026, v(1, 0, .13), (.078, .074)), ('mid', .0, v(1, 0, .0), (.088, .082)), ('ring', -.026, v(1, 0, -.15), (.076, .072))):
            d = d * v(s, 1, 1); d /= np.linalg.norm(d); a = v(s * (.765 if f == 'thumb' else .835), y, z); b = a + d * l[0]; c = b + d * l[1]; F.bone(f + '1' + n, a, 'hand' + n); F.bone(f + '2' + n, b, f + '1' + n); F.on('hand' + n).style(skin, k=.010, soft=.004, rel=(SKIN, 70, .0009)); F.limb(a - d * .05, a, .0085, .0095); F.on(f + '1' + n); F.ball(a, .0125, k=.008); F.limb(a, b, .0092, .0084); F.ball(b, .0112, k=.008); F.on(f + '2' + n); F.limb(b, c, .0080, .0062); F.ball(b + d * l[1] * .52, .0092, k=.007); F.style(c=0x2A2622, c2=0x0E0C0B, mix=.5, rough=.25, k=.003, soft=.002, rel=(SMOOTH, 1, 0)); F.limb(c - d * .006 + v(0, .003, 0), c + d * .020, .0056, .0012)
        for i in range(8):      # what hangs from the sleeve
            x = .30 + .047 * i + r.uniform(-.015, .015); l = r.uniform(.22, .48) * (1.1 if x > .45 else .8); z = r.uniform(-.06, .06); b = 'arm' + n if x < .46 else 'fore' + n; pts = [(s * (x + .02 * math.sin(t * 5 + i)), y - .045 - l * t, z + .03 * math.sin(t * 6 + i * 2)) for t in np.linspace(0, 1, 7)]; F.blade(pts, np.array((.030, .036, .034, .030, .024, .016, .002)) * r.uniform(.8, 1.3), (s, 0, r.uniform(-.6, .6)), [[(b, 1)]] * 7, 0, .25)
    sides(side); ring = 'FRBL'
    for layer, count, y0, l0 in ((0, 15, 1.02, .78), (1, 17, .84, .80), (2, 11, .68, .62)):      # the rags of the cloak, in three layers
        for i in range(count):
            a = (i + .5 * layer) / count * 2 * math.pi + r.uniform(-.08, .08); l = l0 * r.uniform(.70, 1.25); w0 = .158 + .004 * layer; out = v(math.sin(a) * 1.25, 0, math.cos(a)); wave = r.uniform(0, 6); pts, hang = [], []
            for t in np.linspace(0, 1, 9): y = y0 - l * t; pts.append(out * (w0 + .06 * t + .018 * math.sin(t * 7 + wave)) + v(0, y, 0) + v(math.cos(a), 0, -math.sin(a)) * .025 * math.sin(t * 5 + wave * 2)); f = a / (math.pi / 2); k = int(f) % 4; g = f - int(f); c = np.clip((.98 - y) / .34, 0, 2.99); j = int(c); h = [(f'rag{ring[q % 4]}{j + 1}', e) for q, e in ((k, 1 - g), (k + 1, g))]; m = float(smooth(0, .30, t)); hang.append([(b, e * m + 1e-4) for b, e in h] + [('hem' if y > .80 else 'low', 1 - m + 1e-4)])
            F.blade(pts, np.array((.040, .047, .048, .046, .042, .037, .029, .018, .002)) * r.uniform(.75, 1.30), v(math.cos(a), 0, -math.sin(a)), hang, 0, .30)
    return F, dict(tris=9000, cell=.0075, size=1024)

def bird(lite):
    """A firebird, half eagle, half peacock: every feather is there. Or, lite, a raven in grey, which takes any colour. The wings rest straight out along x."""
    F = Figure(); ash, gold, red = (.30, .035, .010), (1., .46, .08), (.75, .10, .012)
    if lite: ash, gold, red, down_ = (.20, .20, .21), (.62, .62, .64), (.34, .34, .36), dict(c=0x8A8A8E, c2=0x4A4A4E, glow=.05)
    F.share = .7 if lite else .64; F.rows = [plume(2, (1, 1, 1), .1)] * 3 if lite else [plume(0, (1, 1, 1), .9), plume(1, (1.2, 1, 1), .6), plume(0, (1, .8, .6), 1.)]; r = np.random.default_rng(8); down = dict(c=0xC2461A, c2=0x6E1608, mix=.6, rough=.55, glow=.30, pulse=1, rel=(FIBRE, 9, .0016)); down.update(down_ if lite else {}); H, C = (v(0, .135, .300), v(0, .085, .205)) if lite else (v(0, .245, .325), v(0, .155, .240)); th = 1.35 if lite else 1
    F.bone('chest', (0, 0, 0)); F.bone('neck', (0, .060, .150), 'chest'); F.bone('crest', C, 'neck'); F.bone('head', H, 'crest'); F.bone('tail1', (0, .0, -.20), 'chest'); F.bone('tail2', (0, -.01, -.55), 'tail1'); F.bone('tail3', (0, -.02, -.95), 'tail2')
    F.on('chest').style(down, k=.05, soft=.04); F.ball((0, -.005, .03), (.088, .098, .165)); F.ball((0, -.030, .085), (.074, .082, .105)); F.limb((0, .0, -.08), (0, .005, -.24), .062, .020); F.on('neck').style(k=.035, soft=.03); F.limb((0, .045, .135), C, .058 * th, .034 * th); F.on('crest'); F.limb(C, H + v(0, -.010, -.008), .034 * th, .029 * th)
    F.on('head').style(down, k=.014, soft=.008, rel=(FIBRE, 12, .0008)); F.ball(H + v(0, .006, .006), (.0315, .0320, .0410)); F.ball(H + v(0, .0, .034), (.0210, .0200, .0240)); F.style(c=0x4A4A50 if lite else 0xE7A63C, c2=0x1A1A1E if lite else 0x6A3A10, mix=.35, rough=.22, k=.005, soft=.003, rel=(SMOOTH, 1, 0), glow=.1); F.path([H + v(0, .006, .045), H + v(0, .008, .066), H + v(0, -.002, .084), H + v(0, -.020, .090)], (.0135, .0016), sq=(1, 1.15, 1)); F.limb(H + v(0, -.008, .040), H + v(0, -.013, .070), .0095, .0030); F.style(c=0x120603, k=.002, glow=0); F.cut('path', [H + v(-.014, -.004, .040), H + v(0, -.004, .076), H + v(.014, -.004, .040)], .0016, k=.002)
    [eye(F, H + v(s * .0225, .0095, .0240), .0085, {**down, 'c': 0x5A1608}, s, .9, 0xFFE9A0) for s in (-1, 1)]
    def profile(n, full=.5, tip=.5): t = np.linspace(0, 1, n); return np.clip((.22 + .78 * smooth(0, .22, t)) * (1 - smooth(full, 1.02, t) ** 1.5 * (1 - 0)) + .0, .012, 1)
    def feather(root, tip_, wide, up, hang, row, n=8, bow=.04, full=.5, sweep=0.):
        n = max(3, (n + 1) // 2) if lite else n; root, tip_ = v(*root), v(*tip_); d = tip_ - root; l = np.linalg.norm(d); d /= l; x = np.cross(d, v(*up)); x /= np.linalg.norm(x); u = np.cross(x, d); t = np.linspace(0, 1, n); pts = root + d * (l * t)[:, None] + u * (bow * l * 4 * t * (1 - t))[:, None] + x * (sweep * l * t * t)[:, None]; F.blade(pts, profile(n, full) * wide, x, [hang(float(q)) for q in t], row, .10)
    stiff = lambda b: (lambda t: [(b, 1)])
    Q = np.array(F.q); skinned = lambda p, out: p + out * -float(many(Q, p[None], 0)[0])
    def tile(p, out, back, l, w, bone, row=1):      # one of the small ones that cover it like tiles: its root on the skin, its tip a little off it
        for _ in range(4): p = skinned(p, out)
        q = p + back * l
        for _ in range(4): q = skinned(q, out)
        feather(p + out * .0015, q + out * .0085, w, out, stiff(bone), row, 4, .05, .6)
    for i in range(0 if lite else 300): z = -.16 + .33 * ((i * .618034) % 1); a = i * 2.39996; out = v(math.sin(a), math.cos(a), 0); tile(v(0, -.008, z) + out * .09, out, v(0, 0, -1), .058, .0175, 'chest')
    for i in range(0 if lite else 190): t = (i / 190) ** .9; c = v(0, .040, .125) * (1 - t) + v(0, .205, .290) * t; a = i * 2.39996; d = v(0, .165, .165) / .2333; x = v(1, 0, 0); y = np.cross(d, x); out = x * math.sin(a) + y * math.cos(a); tile(c + out * .05, out, -d, .046 - .018 * t, .0135 - .0055 * t, 'neck' if t < .6 else 'crest')
    for i in range(0 if lite else 60): t = i / 60; a = i * 2.39996; out = v(math.sin(a), math.cos(a), 0); tile(H + v(0, .004, .020 - .035 * t) + out * .03, out, v(0, -.25, -1), .020, .0068, 'head')
    for i in range(0 if lite else 7): o = (i - 3) / 3; feather(H + v(o * .012, .026, -.008), H + v(o * .045, .105 - .020 * abs(o), -.080 + .01 * abs(o)), .0065, (0, .5, -1), stiff('head'), 2, 7, -.12, .75)
    def wing(s, n):
        F.bone('arm' + n, (s * .070, .045, .060), 'chest'); F.bone('fore' + n, (s * .270, .045, .060), 'arm' + n); F.bone('hand' + n, (s * .500, .045, .060), 'fore' + n); F.bone('tip' + n, (s * .760, .045, .050), 'hand' + n); F.on('arm' + n).style(down, k=.03, soft=.025); F.limb((s * .05, .04, .05), (s * .27, .045, .060), .038, .022, sq=(1, 1, 1.5)); F.on('fore' + n); F.limb((s * .27, .045, .060), (s * .50, .045, .060), .021, .014, sq=(1, 1, 1.5)); F.on('hand' + n); F.limb((s * .50, .045, .060), (s * .66, .045, .055), .0135, .005, sq=(1, 1, 1.5)); F.on('thigh' + n) if 0 else None
        bend = lambda b: (lambda t: [(b, 1 - .75 * float(smooth(.3, 1, t)) + 1e-4), ('tip' + n, .75 * float(smooth(.3, 1, t)) + 1e-4)])
        for i in range(10):      # the ten that carry it
            t = i / 9; a = math.radians(100 - 88 * t ** .85); x = .505 + .150 * t; l = .36 + .17 * math.sin(t * 2.5); feather((s * x, .041 - .0016 * i, .052), (s * (x + math.sin(math.radians(90) - a) * l if 0 else x + math.cos(a) * l), .041 - .0016 * i, .052 - math.sin(a) * l), .0235, (0, 1, 0), bend('hand' + n), 0, 10, .025, .72 - .22 * t, .03 * s)
        for i in range(13): t = i / 12; x = .105 + .385 * t; b = 'arm' + n if x < .27 else 'fore' + n; feather((s * x, .040 - .0012 * i, .052), (s * (x + .030 + .03 * t), .034, .052 - .285 - .045 * t), .0265, (0, 1, 0), stiff(b), 0, 7, .03, .70)
        for row, (cnt, l, y, w, z0) in enumerate(((12, .155, .053, .0300, .058), (12, .090, .061, .0260, .064)) if lite else ((20, .155, .053, .0210, .058), (22, .095, .061, .0165, .064), (24, .055, .066, .0120, .072))):      # three rows that cover their roots, above; one below
            for i in range(cnt): t = i / (cnt - 1); x = .085 + .575 * t; b = 'arm' + n if x < .27 else 'fore' + n if x < .50 else 'hand' + n; e = max(0, (x - .5) / .16); feather((s * x, y, z0 - .004 * row), (s * (x + l * (.15 + .75 * e)), y - .006, z0 - l * (1 - .45 * e)), w, (0, 1, 0), stiff(b), 1 if row else 2, 5, .05, .6)
        for i in range(0 if lite else 18): t = i / 17; x = .085 + .55 * t; b = 'arm' + n if x < .27 else 'fore' + n if x < .50 else 'hand' + n; e = max(0, (x - .5) / .16); feather((s * x, .030, .060), (s * (x + .12 * (.15 + .7 * e)), .026, .060 - .12 * (1 - .4 * e)), .0200, (0, -1, 0), stiff(b), 1, 5, .04, .6)
        F.on('chest').style(down, k=.02, soft=.015); F.limb((s * .035, -.060, -.03), (s * .038, -.105, -.075), .026, .013); F.style(c=0x3A3A40 if lite else 0xB98A3A, c2=0x141418 if lite else 0x3A2208, mix=.5, rough=.35, rel=(CRUST, 90, .0008), k=.006, glow=0); F.limb((s * .038, -.105, -.075), (s * .038, -.110, -.150), .0078, .0066); [F.path([(s * .038, -.110, -.148), (s * .038 + d * .018, -.122, -.178), (s * .038 + d * .022, -.140, -.190)], (.0060, .0020)) for d in (-1, 0, 1)]
    sides(wing); tail_ = lambda t, l: (lambda q: [(f'tail{1 if q < .33 else 2 if q < .66 else 3}', 1)] if 0 else [('tail1', max(1e-4, 1 - q * l * 2.2)), ('tail2', max(1e-4, 1 - abs(q * l - .45) * 2.6)), ('tail3', max(1e-4, (q * l - .45) * 2.2))])
    for i in range(11): o = (i - 5) / 5; l = .36 - .07 * abs(o) if lite else 1.25 - .55 * abs(o); feather((o * .020, .004 - .003 * abs(i - 5), -.20), (o * (.17 if lite else .34), -.02, -.20 - l), .026 - .004 * abs(o), (0, 1, 0), tail_(0, l), 2 if i % 2 else 0, 14, .01, .82, .05 * o)
    for i in range(13): o = (i - 6) / 6; feather((o * .030, .016 - .002 * abs(i - 6), -.17), (o * .15, .005, -.43 + .07 * abs(o)), .024, (0, 1, 0), stiff('tail1'), 1, 7, .03, .7)
    return F, dict(tris=1300 if lite else 4500, cell=.006 if lite else .005, size=512 if lite else 1536)
ALL = dict(horse=horse, stag=stag, wolf=wolf, shade=shade, phoenix=lambda: bird(False), raven=lambda: bird(True))
if __name__ == '__main__':
    for n in sys.argv[2:] or ALL: F, k = ALL[n](); k['size'] = int(os.environ.get('SIZE', k['size'])); F.build(sys.argv[1], n, **k)
