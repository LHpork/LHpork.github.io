"""Two more pictures: letters and signs as distance fields, and the shapes of smoke, fire, sparks and water.
  sheets.py <out dir>     makes letters.png (one channel) + letters.txt, puffs.png"""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont
from scipy.ndimage import distance_transform_edt as edt, gaussian_filter
HERE = os.path.dirname(os.path.abspath(__file__)); UP, SPREAD = 8, 6
FONTS = [('body', 'BarlowCondensed_500Medium.ttf', 42), ('bold', 'BarlowCondensed_700Bold.ttf', 42), ('title', 'SairaStencilOne_400Regular.ttf', 52), ('mono', 'ShareTechMono_400Regular.ttf', 36), ('typed', 'SpecialElite_400Regular.ttf', 36), ('hand', 'PermanentMarker_400Regular.ttf', 36)]
CHARS = ''.join(chr(c) for c in range(32, 127)) + '\u00d7\u00b7\u2013\u2019\u2026\u00b0'
def field(a):
    """a: a picture 8 times too large. 0.5 lies on the edge; a texel is 1 / (2 * SPREAD) of the range."""
    i = a > 127; d = edt(i) - edt(~i); h, w = d.shape; d = d[:h // UP * UP, :w // UP * UP].reshape(h // UP, UP, w // UP, UP).mean((1, 3)) / UP; return np.clip(d / (2 * SPREAD) + .5, 0, 1)
S = 512
def icon(f):
    im = Image.new('L', (S, S), 0); d = ImageDraw.Draw(im); f(D(d)); return im
class D:
    """Drawing in units of the whole sign: 0..1, y down."""
    def __init__(s, d): s.d = d
    def poly(s, *p, c=255): s.d.polygon([(x * S, y * S) for x, y in p], fill=c); return s
    def line(s, *p, w=.09, c=255):
        s.d.line([(x * S, y * S) for x, y in p], fill=c, width=int(w * S), joint='curve'); [s.disc(x, y, w / 2, c) for x, y in (p[0], p[-1])]; return s
    def disc(s, x, y, r, c=255): s.d.ellipse([(x - r) * S, (y - r) * S, (x + r) * S, (y + r) * S], fill=c); return s
    def ring(s, x, y, r, w=.08, c=255): s.d.ellipse([(x - r) * S, (y - r) * S, (x + r) * S, (y + r) * S], outline=c, width=int(w * S)); return s
    def box(s, x0, y0, x1, y1, r=.04, c=255): s.d.rounded_rectangle([x0 * S, y0 * S, x1 * S, y1 * S], r * S, fill=c); return s
    def arc(s, x, y, r, a, b, w=.08, c=255): s.d.arc([(x - r) * S, (y - r) * S, (x + r) * S, (y + r) * S], a, b, fill=c, width=int(w * S)); return s
star = lambda n, r0, r1, t=0: [(.5 + math.sin(i * math.pi / n + t) * (r0 if i % 2 == 0 else r1), .5 - math.cos(i * math.pi / n + t) * (r0 if i % 2 == 0 else r1)) for i in range(2 * n)]
ICON = dict(
    check=lambda d: d.line((.14, .52), (.40, .78), (.86, .24), w=.14), cross=lambda d: d.line((.2, .2), (.8, .8), w=.14).line((.8, .2), (.2, .8), w=.14), left=lambda d: d.line((.64, .14), (.30, .5), (.64, .86), w=.14), right=lambda d: d.line((.36, .14), (.70, .5), (.36, .86), w=.14), up=lambda d: d.line((.14, .64), (.5, .30), (.86, .64), w=.14), down=lambda d: d.line((.14, .36), (.5, .70), (.86, .36), w=.14), plus=lambda d: d.line((.5, .14), (.5, .86), w=.14).line((.14, .5), (.86, .5), w=.14), minus=lambda d: d.line((.14, .5), (.86, .5), w=.14),
    lock=lambda d: d.arc(.5, .40, .22, 180, 360, .09).box(.28, .38, .37, .52, 0).box(.63, .38, .72, .52, 0).box(.18, .48, .82, .90, .06).disc(.5, .66, .07, 0).box(.47, .68, .53, .80, .01, 0), key=lambda d: d.ring(.28, .5, .20, .09).box(.44, .455, .92, .545, .01).box(.74, .5, .81, .68, .01).box(.86, .5, .92, .64, .01), mic=lambda d: d.box(.36, .08, .64, .56, .14).arc(.5, .42, .28, 0, 180, .07).box(.465, .68, .535, .86, 0).box(.30, .84, .70, .92, .03), mute=lambda d: d.box(.36, .08, .64, .56, .14).arc(.5, .42, .28, 0, 180, .07).box(.465, .68, .535, .86, 0).box(.30, .84, .70, .92, .03).line((.12, .10), (.88, .90), w=.17, c=0).line((.12, .10), (.88, .90), w=.08),
    sound=lambda d: d.poly((.08, .36), (.26, .36), (.48, .16), (.48, .84), (.26, .64), (.08, .64)).arc(.48, .5, .20, -50, 50, .07).arc(.48, .5, .36, -50, 50, .07), person=lambda d: d.disc(.5, .28, .19).box(.17, .54, .83, .92, .18).box(.17, .78, .83, .92, .02), people=lambda d: d.disc(.34, .34, .14).box(.08, .54, .60, .86, .13).disc(.70, .30, .12).box(.64, .47, .94, .80, .10), crown=lambda d: d.poly((.10, .30), (.32, .54), (.50, .18), (.68, .54), (.90, .30), (.82, .80), (.18, .80)), gear=lambda d: d.poly(*star(8, .46, .33)).disc(.5, .5, .36).disc(.5, .5, .15, 0), flag=lambda d: d.box(.20, .08, .29, .94, .02).poly((.29, .12), (.86, .28), (.29, .52)), clock=lambda d: d.ring(.5, .5, .42, .09).line((.5, .26), (.5, .5), (.68, .60), w=.08), eye=lambda d: d.poly(*[(.5 + math.cos(a) * .46, .5 + math.sin(a) * .26 * (1 - .25 * abs(math.cos(a)))) for a in np.linspace(0, 6.283, 40)]).disc(.5, .5, .19, 0).disc(.5, .5, .10), skull=lambda d: d.disc(.5, .42, .36).box(.32, .62, .68, .92, .05).disc(.36, .44, .10, 0).disc(.64, .44, .10, 0).poly((.5, .54), (.44, .66), (.56, .66), c=0).box(.42, .78, .455, .92, 0, 0).box(.545, .78, .58, .92, 0, 0),
    heart=lambda d: d.disc(.31, .36, .22).disc(.69, .36, .22).poly((.11, .44), (.89, .44), (.5, .90)).box(.3, .30, .7, .5, 0), bio=lambda d: [d.ring(.5 + math.sin(a) * .20, .5 - math.cos(a) * .20, .23, .075) for a in (0, 2.094, 4.189)] and d.disc(.5, .5, .07, 0).ring(.5, .5, .15, .05), run=lambda d: d.disc(.62, .16, .11).line((.56, .32), (.46, .56), (.62, .70), (.56, .92), w=.10).line((.46, .56), (.30, .74), (.10, .74), w=.10).line((.56, .34), (.36, .36), (.26, .52), w=.08).line((.56, .34), (.70, .50), (.88, .46), w=.08), exit=lambda d: d.box(.12, .10, .56, .90, .02).box(.20, .18, .48, .82, 0, 0).line((.40, .5), (.90, .5), w=.09).line((.74, .32), (.92, .5), (.74, .68), w=.09), warn=lambda d: d.poly((.5, .08), (.96, .90), (.04, .90)).box(.46, .34, .54, .66, .02, 0).disc(.5, .77, .05, 0), star=lambda d: d.poly(*star(5, .48, .20)), ping=lambda d: d.disc(.5, .36, .28).poly((.27, .50), (.73, .50), (.5, .94)).disc(.5, .36, .11, 0), wifi=lambda d: d.arc(.5, .80, .58, 225, 315, .09).arc(.5, .80, .38, 225, 315, .09).disc(.5, .76, .09), hand=lambda d: d.line((.34, .56), (.30, .24), w=.11).line((.46, .5), (.45, .14), w=.11).line((.59, .5), (.61, .17), w=.11).line((.70, .56), (.77, .29), w=.10).line((.32, .72), (.14, .52), w=.11).box(.29, .44, .75, .90, .15),
    power=lambda d: d.poly((.58, .04), (.18, .56), (.46, .56), (.40, .96), (.82, .40), (.54, .40)), samples=lambda d: d.box(.34, .08, .66, .18, .03).box(.38, .14, .62, .92, .11).box(.44, .22, .56, .48, .02, 0), access=lambda d: d.box(.08, .22, .92, .78, .06).box(.16, .32, .42, .60, .02, 0).box(.50, .34, .84, .40, 0, 0).box(.50, .47, .74, .53, 0, 0).box(.16, .67, .84, .72, 0, 0), repair=lambda d: d.line((.26, .78), (.62, .40), w=.15).disc(.70, .30, .20).poly((.70, .30), (.72, .02), (1, .04), (.98, .30), c=0), synthesis=lambda d: d.box(.38, .06, .62, .14, .02).poly((.42, .12), (.58, .12), (.58, .40), (.90, .88), (.10, .88), (.42, .40)).poly((.40, .56), (.60, .56), (.76, .80), (.24, .80), c=0).disc(.44, .72, .05).disc(.56, .66, .035), lockdown=lambda d: d.poly((.5, .04), (.90, .20), (.90, .52), (.5, .96), (.10, .52), (.10, .20)).poly((.5, .15), (.80, .27), (.80, .49), (.5, .82), (.20, .49), (.20, .27), c=0).box(.46, .30, .54, .64, .01),
    stalker=lambda d: [d.line((.18 + i * .20, .10), (.28 + i * .18, .50), (.22 + i * .15, .92), w=.075) for i in range(4)] and d, howler=lambda d: d.arc(.18, .5, .20, -60, 60, .09).arc(.18, .5, .42, -52, 52, .09).arc(.18, .5, .64, -46, 46, .09).disc(.18, .5, .09), brute=lambda d: d.box(.12, .32, .88, .78, .12).box(.12, .60, .60, .92, .10).box(.29, .28, .325, .56, 0, 0).box(.48, .28, .515, .56, 0, 0).box(.67, .28, .705, .56, 0, 0), spore=lambda d: d.disc(.42, .44, .27).disc(.74, .28, .13).disc(.76, .66, .16).disc(.32, .82, .10).disc(.16, .20, .08).disc(.42, .44, .12, 0),
    decoy=lambda d: d.disc(.5, .56, .30).box(.44, .10, .56, .30, .02).ring(.5, .56, .13, .05, 0).arc(.5, .56, .44, 200, 250, .06).arc(.5, .56, .44, 290, 340, .06), flare=lambda d: d.line((.30, .90), (.56, .46), w=.16).poly(*[(.70 + (x - .5) * .62, .26 + (y - .5) * .62) for x, y in star(8, .5, .20)]), stabiliser=lambda d: d.line((.26, .74), (.62, .38), w=.20).line((.66, .34), (.92, .08), w=.05).line((.10, .90), (.26, .74), w=.07).line((.06, .78), (.22, .94), w=.07), detector=lambda d: d.ring(.5, .5, .44, .08).ring(.5, .5, .24, .05).line((.5, .5), (.80, .22), w=.06).disc(.34, .36, .07), distraction=lambda d: d.poly(*star(10, .48, .24)).disc(.5, .5, .13, 0), medkit=lambda d: d.box(.08, .26, .92, .88, .08).box(.32, .12, .68, .30, .05).box(.40, .19, .60, .27, .01, 0).box(.44, .38, .56, .76, 0, 0).box(.31, .51, .69, .63, 0, 0), note=lambda d: d.box(.18, .06, .82, .94, .04).box(.28, .22, .72, .28, 0, 0).box(.28, .37, .72, .43, 0, 0).box(.28, .52, .72, .58, 0, 0).box(.28, .67, .54, .73, 0, 0), cell=lambda d: d.box(.26, .14, .74, .94, .06).box(.40, .04, .60, .18, .02).box(.35, .30, .65, .84, .02, 0).box(.39, .56, .61, .80, .01), ring=lambda d: d.ring(.5, .5, .44, .07), dot=lambda d: d.disc(.5, .5, .42), square=lambda d: d.box(.06, .06, .94, .94, .05), shirt=lambda d: d.poly((.30, .10), (.42, .18), (.58, .18), (.70, .10), (.96, .30), (.82, .48), (.74, .42), (.74, .92), (.26, .92), (.26, .42), (.18, .48), (.04, .30)), door=lambda d: d.box(.20, .06, .80, .94, .02).box(.29, .15, .71, .94, 0, 0).poly((.29, .15), (.60, .26), (.60, .99), (.29, .94)).disc(.52, .60, .035, 0))
def letters(out):
    glyphs = []; info = []
    for name, file, size in FONTS:
        f = ImageFont.truetype(os.path.join(HERE, 'fonts', file), size * UP); a, d = f.getmetrics(); info.append(f'f {name} {size} {a / UP:.2f} {(a + d) / UP * (1.108 if name == "typed" else 1):.2f}')
        for c in CHARS:
            l, t, r, b = f.getbbox(c); w, h = r - l, b - t; adv = f.getlength(c) / UP
            if w <= 0 or h <= 0: glyphs.append((name, ord(c), None, 0, 0, adv)); continue
            p = SPREAD * UP; W, H = (int(math.ceil((w + 2 * p) / UP)) * UP, int(math.ceil((h + 2 * p) / UP)) * UP); im = Image.new('L', (W, H), 0); ImageDraw.Draw(im).text((p - l, p - t), c, 255, font=f); glyphs.append((name, ord(c), field(np.asarray(im)), l / UP - SPREAD, t / UP - SPREAD, adv))
    info.append('f icon 46 46 46')
    for i, (k, fn) in enumerate(ICON.items()): im = np.pad(np.asarray(icon(fn).resize((46 * UP, 46 * UP), Image.BILINEAR)), SPREAD * UP); glyphs.append(('icon', k, field(im), -SPREAD, -SPREAD, 46))
    W = 1024; order = sorted([g for g in glyphs if g[2] is not None], key=lambda g: -g[2].shape[0]); x = y = row = 0; put = {}
    for g in order:
        h, w = g[2].shape
        if x + w > W: x = 0; y += row; row = 0
        put[id(g)] = (x, y); x += w; row = max(row, h)
    H = 1 << math.ceil(math.log2(y + row)); sheet = np.zeros((H, W), np.uint8)
    for g in order: x, y = put[id(g)]; h, w = g[2].shape; sheet[y:y + h, x:x + w] = np.round(g[2] * 255)
    Image.fromarray(sheet).save(os.path.join(out, 'letters.png')); info.insert(0, f's {W} {H} {SPREAD}')
    for g in glyphs: x, y = put.get(id(g), (0, 0)); h, w = g[2].shape if g[2] is not None else (0, 0); info.append(f'g {g[0]} {g[1]} {x} {y} {w} {h} {g[3]:.2f} {g[4]:.2f} {g[5]:.2f}')
    open(os.path.join(out, 'letters.txt'), 'w').write('\n'.join(info) + '\n'); print('letters', W, H, len(glyphs))
def stains(n, X, Y, R, A, noise):
    """What stays on floors and walls."""
    r = np.random.default_rng(31); out = []; soft = lambda f, w: np.clip(f / w + .5, 0, 1); rim = np.clip((1 - R) * 8, 0, 1)
    def balls(c): f = np.zeros_like(R); [np.add(f, c_ * np.exp(-(((X - x) ** 2 + (Y - y) ** 2) / (s_ * s_))), out=f) for x, y, s_, c_ in c]; return f
    def wet(f, k=.09): gx, gy = np.gradient(gaussian_filter(f, 4)); shine = np.clip((gx * .8 + gy * .6) * 26 - .25, 0, 1); return np.clip(.40 + .22 * noise(9, 3, 77) + shine * .55, .12, 1), soft(f - .5, k) * rim
    for i in range(4):
        c = [(r.normal(0, .10), r.normal(0, .10), r.uniform(.12, .24), 1.) for _ in range(7)]
        for _ in range(26): a = r.uniform(0, 6.283); d = r.uniform(.25, .86); w = r.uniform(.018, .062) * (1.25 - d); [c.append((math.cos(a) * d * q, math.sin(a) * d * q, w * (.5 + .5 * q), .9)) for q in ((1, .93, .86, .78) if r.random() < .55 else (1,))]
        out.append(wet(balls(c)))
    for i in range(2):
        c = [(r.uniform(-.35, .35), .62 + r.uniform(-.1, .12), r.uniform(.07, .16), 1.) for _ in range(8)]
        for _ in range(9): x = r.uniform(-.55, .55); l = r.uniform(.3, 1.3); w = r.uniform(.016, .040); c += [(x + math.sin(q * 5 + i) * .015, .62 - q * l, w * (.8 + .5 * (q > .93)), .8) for q in np.linspace(0, 1, 28)]
        out.append(wet(balls(c), .12))
    for i in range(2): out.append(wet(np.clip(1.15 - R * 1.15 + noise(3, 4, 60 + i) * .26, 0, 1.2) * .95, .10))
    v = noise(6, 5, 70); out.append((np.clip(.16 + v * .08, .02, .4), np.clip(1.05 - R * 1.25 + v * .30, 0, 1) ** 1.4 * rim))
    g = 0; [g := np.maximum(g, np.clip(1 - np.abs((X * math.sin(a) - Y * math.cos(a)) + noise(5, 3, 80 + k) * .05) * (30 + 50 * R), 0, 1) * (X * math.cos(a) + Y * math.sin(a) > 0) * np.clip((l - R) * 6, 0, 1)) for k, (a, l) in enumerate(zip(np.linspace(0, 6.283, 9, endpoint=False) + r.uniform(-.25, .25, 9), r.uniform(.4, .95, 9)))]
    d = R + noise(7, 3, 71) * .05; out.append((np.where(d < .17, .05, .55 + .4 * np.clip(1 - np.abs(d - .24) / .07, 0, 1)), np.clip(np.maximum(soft(.25 - d, .05), g * .8), 0, 1)))
    f = balls([(r.normal(0, .3), r.normal(0, .3), r.uniform(.05, .12), .8) for _ in range(14)] + [q for _ in range(12) for a, b, e, h in [(r.uniform(0, 6.283), r.uniform(0, 6.283), r.uniform(.2, .8), r.uniform(.012, .03))] for q in [(math.cos(a + (b - 3) * .15 * t) * e * t, math.sin(a + (b - 3) * .15 * t) * e * t, h * (1.3 - t), .85) for t in np.linspace(.05, 1, 26)]]); out.append(wet(f))
    c = [(x, y, .11, .7) for x in np.linspace(-.22, .22, 5) for y in np.linspace(-.45, -.02, 5)] + [(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t, .062, .9) for x0, y0, x1, y1 in ((-.24, .02, -.34, .58), (-.08, .05, -.10, .74), (.08, .05, .12, .70), (.22, .0, .33, .52), (.24, -.30, .56, .02)) for t in np.linspace(0, 1, 9)]; q = balls(c); out.append((np.full_like(R, .5), soft(q - .55, .18) * np.clip(.65 + noise(14, 3, 90) * .7, 0, 1) * rim))
    for i in range(4): out.append(wet(balls([(r.normal(0, .36), r.normal(0, .36), r.uniform(.03, .13), .95) for _ in range(5 + i * 3)])))
    return out
def puffs(out, n=256):
    """Shapes in a sheet of 4 x 8. The upper sixteen float in the air: brightness (rgb) and cover (a). 0-3 smoke, 4-5 fire, 6-7 lightning, 8 glow, 9 spark, 10 ring, 11 drop, 12 motes, 13 splinter, 14 flare, 15 splash.
    The lower sixteen lie on something: 16-19 splashes, 20-21 streaks, 22-23 pools, 24 soot, 25 a hole in a hard wall, 26 torn threads, 27 a hand, 28-31 drops."""
    r = np.random.default_rng(8); q = (np.arange(n) + .5) / n * 2 - 1; X, Y = np.meshgrid(q, -q); R = np.hypot(X, Y); A = np.arctan2(X, Y)
    def noise(f, o=5, s=0):
        g = np.random.default_rng(s); v = 0; a = 1
        for _ in range(o): k = int(f) + 2; t = g.normal(0, 1, (k, k)); v = v + a * np.asarray(Image.fromarray(t.astype(np.float32)).resize((n, n), Image.BICUBIC)); f *= 2; a *= .55
        return v / 2
    edge = np.clip((1 - R) / .12, 0, 1); out_ = []
    for i in range(4): v = noise(4, 6, i); c = np.clip(1.15 - R * 1.25 + v * .42, 0, 1) ** 1.3 * np.clip((1 - R) / .35, 0, 1); gx, gy = np.gradient(gaussian_filter(v - R * 1.1, 3)); l = np.clip(.62 + (-gx * .9 - gy * .5) * 14, .2, 1); out_.append((l, c))
    for i in range(2): v = noise(5, 5, 10 + i); y = (Y + 1) / 2; w = .62 * np.sqrt(np.clip(y * 3, 0, 1)) * (1 - y) ** .7 + .02; c = np.clip(1 - np.abs(X + v * .22 * y) / w + v * .35, 0, 1) * np.clip((1 - y) * 4, 0, 1) * np.clip(y * 8, 0, 1); out_.append((np.clip(c * 1.6, 0, 1), np.clip(c * 1.4, 0, 1) * edge ** .3))
    for i in range(2):
        im = Image.new('L', (n * 4, n * 4), 0); d = ImageDraw.Draw(im); g = np.random.default_rng(20 + i)
        def bolt(a, b, w, k):
            if k == 0: d.line([tuple(a), tuple(b)], fill=255, width=max(1, int(w))); return
            m = (a + b) / 2 + g.normal(0, .11, 2) * np.linalg.norm(b - a); bolt(a, m, w, k - 1); bolt(m, b, w, k - 1)
            if k > 2 and g.random() < .5: e = m + (b - a) @ np.array([[.7, .7], [-.7, .7]]) * g.uniform(.3, .6) * g.choice([-1, 1]); bolt(m, e, w * .45, k - 1)
        bolt(np.array((n * 2., n * .2)), np.array((n * 2., n * 3.8)), 16, 6); a = np.asarray(im.resize((n, n), Image.LANCZOS), float) / 255; h = gaussian_filter(a, 7) * 2.2; out_.append((np.clip(a + h * .5, 0, 1), np.clip(a + h, 0, 1) * edge ** .5))
    g = np.clip(1 - R, 0, 1); out_.append((np.ones_like(R), g ** 2.2)); out_.append((np.ones_like(R), np.clip(1 - np.abs(X) * 9 / (1.05 - np.abs(Y)).clip(.05), 0, 1) ** 1.4 * np.clip((1 - np.abs(Y)) * 3, 0, 1))); out_.append((np.ones_like(R), np.exp(-((R - .80) / .055) ** 2) + np.clip(.8 - R, 0, 1) * np.clip(R - .3, 0, 1) * .8 * (R < .8)))
    d = np.hypot(X, Y + .2) / .55; out_.append((np.clip(.45 + .8 * np.exp(-((X + .18) ** 2 + (Y + .02) ** 2) * 40), 0, 1), np.clip((1 - np.hypot(X / (.42 * np.clip((.95 - Y) / 1.3, .02, 1)), (Y + .22) / .70)) * 6, 0, 1)))
    m = np.zeros_like(R); [np.maximum(m, np.clip(1 - np.hypot(X - a, Y - b) / c, 0, 1) ** 1.2, out=m) for a, b, c in zip(r.uniform(-.75, .75, 22), r.uniform(-.75, .75, 22), r.uniform(.03, .11, 22))]; out_.append((np.ones_like(R), m))
    im = Image.new('L', (n * 4, n * 4), 0); ImageDraw.Draw(im).polygon([(n * 1.6, n * .3), (n * 2.7, n * 1.5), (n * 2.3, n * 3.7), (n * 1.3, n * 2.4)], fill=255); a = np.asarray(im.resize((n, n), Image.LANCZOS), float) / 255; out_.append((np.clip(.55 + X * .5 + Y * .3, .2, 1), a)); out_.append((np.ones_like(R), np.clip(g ** 3 + np.exp(-np.abs(Y) * 40) * g ** 1.3 * .8 + np.exp(-np.abs(X) * 60) * g ** 2 * .4, 0, 1)))
    v = np.interp((A / 6.2832 + .5) * 36 % 36, np.arange(37), np.append(s := r.uniform(.25, .95, 36), s[0])); c = np.clip((v - R) * 9, 0, 1) * np.clip((R - .10) * 6, .35, 1); out_.append((np.clip(.6 + noise(8, 3, 40) * .3, .2, 1), c * edge)); [out_.append(x) for x in stains(n, X, Y, R, A, noise)]; sheet = np.zeros((n * 8, n * 4, 4), np.uint8)
    for i, (l, c) in enumerate(out_): y, x = divmod(i, 4); sheet[y * n:(y + 1) * n, x * n:(x + 1) * n] = np.dstack([np.round(np.clip(l, 0, 1) * 255)] * 3 + [np.round(np.clip(c, 0, 1) * 255)])
    Image.fromarray(sheet).save(os.path.join(out, 'puffs.png')); print('puffs', len(out_))
if __name__ == '__main__': os.makedirs(sys.argv[1], exist_ok=True); letters(sys.argv[1]); puffs(sys.argv[1])
