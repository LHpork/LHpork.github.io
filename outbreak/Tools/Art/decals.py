"""Draws everything that is painted, stuck, printed or spilled onto the facility, and what its screens show, into one sheet (decals.png) with a list of
where each thing is (decals.json: name -> x, y, width, height in the sheet, glow). Usage: decals.py out-dir level.json..."""
import json, math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont
from scipy import ndimage as nd
HERE = os.path.dirname(os.path.abspath(__file__)); W = 4096; H = 2048
def font(n, s): return ImageFont.truetype(os.path.join(HERE, 'fonts', {'title': 'SairaStencilOne_400Regular', 'text': 'BarlowCondensed_500Medium', 'bold': 'BarlowCondensed_700Bold', 'type': 'SpecialElite_400Regular', 'chalk': 'PermanentMarker_400Regular', 'mono': 'ShareTechMono_400Regular'}[n] + '.ttf'), int(s))
R = np.random.default_rng(909)
def noise(h, w, beta=1.2, lo=1, hi=1e9):
    f = np.fft.fft2(R.standard_normal((h, w))); k = np.hypot(np.fft.fftfreq(w) * max(w, h), np.fft.fftfreq(h)[:, None] * max(w, h)); k[0, 0] = 1; x = np.fft.ifft2(f * np.where((k >= lo) & (k <= hi), k ** -beta, 0)).real; return (x - x.mean()) / x.std()
def s(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def flat(rgb, a): a = np.asarray(a, float); return np.dstack([np.full(a.shape, c / 255) for c in rgb] + [np.clip(a, 0, 1)])
def tone(c, a): return np.dstack([c, np.clip(a, 0, 1)])
def draw(w, h, f, scale=3):
    im = Image.new('L', (w * scale, h * scale), 0); f(ImageDraw.Draw(im), scale); return np.asarray(im.resize((w, h), Image.LANCZOS), float) / 255
def worn(a, amount=.5): h, w = a.shape; n = noise(h, w, 1.0, 3) + .5 * noise(h, w, .3, 30); return a * (1 - amount * s(n, .7, 1.5)) * (.93 + .07 * s(noise(h, w, .5), -1, 1))
def textmask(t, w, h, f='title', fill=.86, align='c'):
    ts = t.split('\n'); size = h * 3 * fill / len(ts); ft = font(f, size)
    wide = max(ft.getlength(x) for x in ts)
    if wide > w * 3 * .97: size *= w * 3 * .97 / wide; ft = font(f, size)
    im = Image.new('L', (w * 3, h * 3), 0); d = ImageDraw.Draw(im)
    for i, x in enumerate(ts): d.text((w * 1.5 if align == 'c' else 6, h * 3 * (i + .5) / len(ts)), x, 255, ft, anchor='mm' if align == 'c' else 'lm')
    return np.asarray(im.resize((w, h), Image.LANCZOS), float) / 255
OUT = {}
def put(name, img, glow=0): OUT[name] = (np.clip(img, 0, 1), glow)

# ---- signs
AMBER, WHITE, CYAN, RED, DARK = (214, 150, 52), (205, 210, 202), (120, 205, 214), (178, 52, 40), (24, 28, 31)
def title(t, w, h, amount=.55): put('title:' + t, flat(WHITE, worn(textmask(t, w, h), amount) * .92))
def arrow(t, w, h):
    m = t[0] if t[0] in '<' else t[-1] if t[-1] in '>^v' else ''; word = t.strip('<>^v ') if m else t; bg = draw(w, h, lambda d, k: d.rounded_rectangle((k, k, (w - 1) * k, (h - 1) * k), 7 * k, 255)); q = h * .62; left = m == '<'; tw = w - (q + 26 if m else 16); tx = np.zeros((h, w)); x0 = int(w - tw - 6) if left else 10; tx[:, x0:x0 + int(tw) - 6] = textmask(word, int(tw) - 6, h, 'bold', .72)
    if m:
        cx = q * .62 + 6 if left else w - q * .62 - 6; cy = h / 2; ang = {'<': math.pi, '>': 0, '^': -math.pi / 2, 'v': math.pi / 2}[m]; pts = [(-.45, -.12), (0, -.12), (0, -.42), (.5, 0), (0, .42), (0, .12), (-.45, .12)]; pl = [(cx + q * (x * math.cos(ang) - y * math.sin(ang)), cy + q * (x * math.sin(ang) + y * math.cos(ang))) for x, y in pts]; tx = np.maximum(tx, draw(w, h, lambda d, k: d.polygon([(x * k, y * k) for x, y in pl], 255)))
    n = s(noise(h, w, 1), -2, 2)[..., None]; c = np.array([38, 52, 60]) / 255 * (.8 + .4 * n); c = c + tx[..., None] * (np.array([228, 232, 224]) / 255 - c); put('arrow:' + t, tone(c * (.85 + .15 * n), worn(bg, .3)))
def number(t, w, h): put('number:' + t, flat(AMBER if len(t) < 3 else WHITE, worn(textmask(t, w, h, 'title', .95), .6) * .9))
def warning(t, w, h):
    n = s(noise(h, w, 1), -2, 2); bg = draw(w, h, lambda d, k: d.rounded_rectangle((k, k, (w - 1) * k, (h - 1) * k), 8 * k, 255)); c = np.ones((h, w, 3)) * np.array([204, 152, 46]) / 255 * (.8 + .35 * n[..., None]); r = w * .36; cx, cy = w / 2, h * .38; tri = draw(w, h, lambda d, k: d.polygon([(cx * k, (cy - r) * k), ((cx + r * 1.05) * k, (cy + r * .82) * k), ((cx - r * 1.05) * k, (cy + r * .82) * k)], 255)); inner = draw(w, h, lambda d, k: d.polygon([(cx * k, (cy - r * .72) * k), ((cx + r * .78) * k, (cy + r * .66) * k), ((cx - r * .78) * k, (cy + r * .66) * k)], 255)); sym = draw(w, h, SYM['bolt' if 'VOLT' in t else 'ear' if 'HEAR' in t else 'bio'](cx, cy + r * .22, r * .40)); ink = np.clip(tri - inner + sym, 0, 1); band = np.zeros((h, w)); y = int(h * .72); band[y:int(h * .95), int(w * .06):int(w * .94)] = 1; tx = np.zeros((h, w)); tx[y:y + int(h * .23), int(w * .08):int(w * .08) + int(w * .84)] = textmask(t.replace(' ', '\n') if len(t) > 11 else t, int(w * .84), int(h * .23), 'bold', .8); c = c * (1 - ink[..., None] * .88) * (1 - band[..., None] * .88) + tx[..., None] * .8; put('warning:' + t, tone(c, worn(bg, .25)))
def bio(cx, cy, r):
    def f(d, k):
        for i in range(3): a = -math.pi / 2 + i * 2 * math.pi / 3; x, y = cx + math.cos(a) * r * .5, cy + math.sin(a) * r * .5; q = r * .56; d.ellipse([(x - q) * k, (y - q) * k, (x + q) * k, (y + q) * k], fill=255)
        for i in range(3): a = -math.pi / 2 + i * 2 * math.pi / 3; x, y = cx + math.cos(a) * r * .68, cy + math.sin(a) * r * .68; q = r * .43; d.ellipse([(x - q) * k, (y - q) * k, (x + q) * k, (y + q) * k], fill=0)
        q = r * .16; d.ellipse([(cx - q) * k, (cy - q) * k, (cx + q) * k, (cy + q) * k], fill=0)
        for i in range(3): a = -math.pi / 2 + i * 2 * math.pi / 3; d.line([(cx + math.cos(a) * r * .2) * k, (cy + math.sin(a) * r * .2) * k, (cx + math.cos(a) * r * 1.2) * k, (cy + math.sin(a) * r * 1.2) * k], 0, int(r * .14 * k))
        q = r * .52; d.arc([(cx - q) * k, (cy - q) * k, (cx + q) * k, (cy + q) * k], 0, 360, 255, int(r * .13 * k))
    return f
def bolt(cx, cy, r): return lambda d, k: d.polygon([((cx + x * r) * k, (cy + y * r) * k) for x, y in ((.15, -1.2), (-.55, .15), (-.05, .15), (-.25, 1.1), (.6, -.3), (.08, -.3), (.4, -1.2))], 255)
def ear(cx, cy, r): return lambda d, k: (d.arc([(cx - .7 * r) * k, (cy - r) * k, (cx + .7 * r) * k, (cy + .6 * r) * k], 160, 20, 255, int(.22 * r * k)), d.rounded_rectangle([(cx - .95 * r) * k, (cy - .35 * r) * k, (cx - .45 * r) * k, (cy + .6 * r) * k], .15 * r * k, 255), d.rounded_rectangle([(cx + .45 * r) * k, (cy - .35 * r) * k, (cx + .95 * r) * k, (cy + .6 * r) * k], .15 * r * k, 255))
SYM = dict(bio=bio, bolt=bolt, ear=ear)
def poster(t, w, h, i):
    pal = [((36, 58, 66), (222, 214, 190), (190, 96, 52)), ((196, 186, 156), (44, 54, 58), (160, 54, 40)), ((58, 84, 78), (226, 218, 196), (212, 154, 60)), ((150, 58, 44), (232, 222, 200), (38, 42, 46)), ((205, 196, 170), (40, 66, 74), (52, 120, 118))][i % 5]; bg, ink, acc = (np.array(c) / 255 for c in pal); c = np.ones((h, w, 3)) * bg; cx, cy = w / 2, h * .40; r = w * .33; full = lambda m, col: c * (1 - m[..., None]) + m[..., None] * col
    c = full(draw(w, h, lambda d, k: d.ellipse([(cx - r) * k, (cy - r) * k, (cx + r) * k, (cy + r) * k], 255)), acc)
    if 'BITE' in t or 'COUGH' in t: m = draw(w, h, lambda d, k: [d.arc([(cx - q * r) * k, (cy - q * r * .7) * k, (cx + q * r) * k, (cy + q * r * .7) * k], a, a + 11, 255, int(9 * k)) for q in (.62,) for a in range(0, 360, 20)])
    elif 'SAFE' in t: m = draw(w, h, lambda d, k: d.polygon([((cx + x * r) * k, (cy + y * r) * k) for x, y in ((-.6, -.55), (0, -.8), (.6, -.55), (.52, .2), (0, .8), (-.52, .2))], 255))
    elif 'SUIT' in t: m = draw(w, h, lambda d, k: (d.ellipse([(cx - .4 * r) * k, (cy - .75 * r) * k, (cx + .4 * r) * k, (cy + .05 * r) * k], 255), d.rounded_rectangle([(cx - .55 * r) * k, (cy + .1 * r) * k, (cx + .55 * r) * k, (cy + .85 * r) * k], .25 * r * k, 255), d.ellipse([(cx - .25 * r) * k, (cy - .55 * r) * k, (cx + .25 * r) * k, (cy - .12 * r) * k], 0)))
    else: m = draw(w, h, lambda d, k: (d.ellipse([(cx - .62 * r) * k, (cy - .62 * r) * k, (cx + .62 * r) * k, (cy + .62 * r) * k], 255), d.ellipse([(cx - .22 * r) * k, (cy - .22 * r) * k, (cx + .22 * r) * k, (cy + .22 * r) * k], 0), d.rectangle([(cx - .08 * r) * k, (cy - .9 * r) * k, (cx + .08 * r) * k, (cy + .9 * r) * k], 255)))
    c = full(m, ink); y = int(h * .70); q = int(h * .19); m = np.zeros((h, w)); words = t.split(' '); half = (len(words) + 1) // 2; m[y:y + q, int(w * .07):int(w * .07) + int(w * .86)] = textmask(' '.join(words[:half]) + '\n' + ' '.join(words[half:]), int(w * .86), q, 'bold', .9); c = full(m, ink); m = np.zeros((h, w)); m[int(h * .92):int(h * .92) + 14, int(w * .1):int(w * .1) + int(w * .8)] = textmask('SITE 09 OCCUPATIONAL HEALTH', int(w * .8), 14, 'text', .9); c = full(m, ink); n = noise(h, w, 1.2, 2); c = c * (.82 + .1 * n[..., None]); fold = s(np.abs(np.arange(h) / h - .5), 0, .006)[:, None, None]; c = c * (.86 + .14 * fold); a = np.ones((h, w)); yy, xx = np.mgrid[0:h, 0:w]; e = np.minimum(np.minimum(xx, w - 1 - xx), np.minimum(yy, h - 1 - yy)); a = s(e + 2.5 * noise(h, w, 1.0, 4), 1, 3.5); corner = (w - xx) + yy; a *= s(corner + 6 * noise(h, w, 1.5, 3), w * .13, w * .15); put('poster:' + t, tone(np.clip(c, 0, 1), a))

# ---- what was spilled
def blood(w, h, m, dark=.0): n = noise(h, w, 1.2, 3); thick = s(m, .25, .9); c = np.dstack([.30 - .16 * thick + .03 * n, .030 - .012 * thick + .006 * n, .022 - .008 * thick + .004 * n]); return tone(np.clip(c * (1 - dark), 0, 1), s(m, .12, .34) * .94)
def blobs(w, h, pts): yy, xx = np.mgrid[0:h, 0:w]; m = np.zeros((h, w)); [np.maximum(m, 0, m) if r <= 0 else np.add(m, np.exp(-(((xx - x) / r) ** 2 + ((yy - y) / (r * e)) ** 2) * 2), m) for x, y, r, e in pts]; return m
def trail(w, h):
    yy, xx = np.mgrid[0:h, 0:w]; t = yy / h; c = w * (.5 + .1 * np.sin(t * 7) + .05 * np.sin(t * 17)); half = w * (.20 + .06 * np.sin(t * 11 + 1)); q = np.abs(xx - c) / half; streak = nd.gaussian_filter1d(R.standard_normal((h, w)), h * .12, axis=0); streak /= streak.std(); m = s(1.1 - q, 0, .6) * (.55 + .4 * streak) * s(1 - t, 0, .3) + .6 * s(1 - q, .3, 1) * s(.2 - t, 0, .2); pts = [(R.uniform(.1, .9) * w, R.uniform(0, 1) * h, R.uniform(.01, .035) * w, R.uniform(1, 2)) for _ in range(40)]; return blood(w, h, m * .9 + blobs(w, h, pts))
def smear(w, h): yy, xx = np.mgrid[0:h, 0:w] / np.array([h, w]).reshape(2, 1, 1); st = nd.gaussian_filter1d(R.standard_normal((h, w)), w * .16, axis=1); st /= st.std(); y0 = .32 + .3 * xx ** 1.4; band = s(.2 - np.abs(yy - y0), 0, .16); m = band * (.75 + .4 * st) * s(1 - xx, 0, .55) + .9 * s(.22 - np.hypot((xx - .13) * 1.5, yy - .33), 0, .12); dr = np.zeros((h, w)); [dr.__iadd__(np.where(yy > .3, s(.007 - np.abs(xx - x), 0, .005) * s(y - yy, 0, .06), 0)) for x, y in ((.1, .8), (.16, .95), (.2, .66), (.31, .74), (.42, .6))]; return blood(w, h, m + dr)
HAND = [(0, .10, .30, 1.05), (-.28, -.42, .095, 2.9), (-.095, -.54, .10, 3.0), (.095, -.52, .10, 2.9), (.29, -.40, .085, 2.6), (.42, .02, .10, 2.0)]
def hands(w, h):
    m = np.zeros((h, w))
    for (x, y, k, a) in ((.2, .38, .17, -.3), (.47, .56, .18, .12), (.78, .36, .16, .35), (.63, .8, .14, -.1)):
        q = blobs(400, 400, [(200 + p[0] * 200, 210 + p[1] * 200, p[2] * 200 * (1.0 if i == 0 else .9), p[3]) for i, p in enumerate(HAND)]); im = Image.fromarray(np.uint8(np.clip(q, 0, 1) * 255)).rotate(math.degrees(a), Image.BICUBIC); z = int(k * w * 2.2); im = im.resize((z, z)); x0, y0 = int(x * w - z / 2), int(y * h - z / 2); t = Image.new('L', (w, h), 0); t.paste(im, (x0, y0)); m = np.maximum(m, np.asarray(t) / 255.)
        yy, xx = np.mgrid[0:h, 0:w]; m += .5 * s(.02 * w - np.abs(xx - x * w - 4), 0, 5) * s(yy - y * h, 0, 6) * s((y + .33) * h - yy, 0, h * .2)
    return blood(w, h, m * (.8 + .18 * noise(h, w, .6, 6)))
def claws(w, h):
    yy, xx = np.mgrid[0:h, 0:w] / np.array([h, w]).reshape(2, 1, 1); m = np.zeros((h, w)); e = np.zeros((h, w))
    for i in range(4): x0 = .2 + .19 * i + R.uniform(-.02, .02); c = x0 + .16 * (yy - .5) + .05 * np.sin(yy * 4 + i); q = np.clip((yy - .05 - .03 * i) / (.86 - .05 * i), 0, 1); wd = .026 * np.sin(np.pi * q) ** .6; d = np.abs(xx - c) + .006 * noise(h, w, .6, 10); m = np.maximum(m, s(wd - d, 0, .010)); e = np.maximum(e, s(wd * 1.7 - d, 0, .012))
    c = np.where((m > .5)[..., None], np.array([.03, .035, .04]), np.array([.62, .64, .62])); return tone(c, np.maximum(m * .97, e * .55))
def tally(w, h):
    def f(d, k):
        for r in range(3):
            y0 = h * (.06 + .32 * r); x = w * .04
            while x < w * .9:
                for i in range(5):
                    j = lambda: R.uniform(-2, 2) * k
                    if i < 4: d.line([(x + i * 9) * k + j(), y0 * k + j(), (x + i * 9 + 1) * k + j(), (y0 + h * .24) * k + j()], 255, int(2.4 * k))
                    else: d.line([(x - 5) * k + j(), (y0 + h * .2) * k, (x + 35) * k, (y0 + h * .04) * k + j()], 255, int(2.4 * k))
                x += 56 + R.uniform(-4, 6)
    m = draw(w, h, f); return flat((206, 208, 198), m * (.55 + .35 * s(noise(h, w, .5, 8), -.7, 1)))
def puddle(w, h, col, edge, a=.9, glow=0): yy, xx = np.mgrid[0:h, 0:w]; q = np.hypot((xx / w - .5) * 2, (yy / h - .5) * 2) + .17 * noise(h, w, 1.7, 2, 40); m = s(.86 - q, 0, .06); rim = s(.86 - q, 0, .05) * s(q - .60, 0, .2); c = np.array(col)[None, None] * (1 - rim[..., None]) + np.array(edge)[None, None] * rim[..., None]; return tone(c * (.9 + .1 * noise(h, w, 1.2, 3)[..., None]), m * a)
def stain(w, h): yy, xx = np.mgrid[0:h, 0:w]; q = np.hypot((xx / w - .5) * 2, (yy / h - .5) * 2); m = s(1 - q + .3 * noise(h, w, 1.6, 2), 0, .9) * (.5 + .3 * noise(h, w, 1.1, 5)); return flat((26, 24, 20), np.clip(m, 0, 1) * .75)
def stripes(w, h, period=None, wear=.7): yy, xx = np.mgrid[0:h, 0:w]; p = period or h * 1.0; k = ((xx + yy) / p) % 1; st = s(np.abs(k - .5), .24, .26); c = np.array([200, 148, 40])[None, None] / 255 * st[..., None] + np.array([22, 24, 26])[None, None] / 255 * (1 - st[..., None]); return tone(c * (.85 + .12 * noise(h, w, 1)[..., None]), worn(np.ones((h, w)), wear) * .95)
def ring(w, h): yy, xx = np.mgrid[0:h, 0:w]; r = np.hypot(xx - w / 2, yy - h / 2) / (w / 2); a = np.arctan2(yy - h / 2, xx - w / 2) / (2 * np.pi) * 28 % 1; m = s(r, .84, .85) * s(.985 - r, 0, .01); st = s(np.abs(a - .5), .24, .27); c = np.array([200, 148, 40])[None, None] / 255 * st[..., None] + np.array([22, 24, 26])[None, None] / 255 * (1 - st[..., None]); return tone(c, worn(m, .6) * .92)
def waterline(w, h): yy, xx = np.mgrid[0:h, 0:w]; y = yy / h; n = noise(h, w, 1.4, 2); m = s(y - .25 - .07 * n, 0, .12) * .55 + .35 * s(.02 - np.abs(y - .3 - .03 * n), 0, .02); c = np.array([.10, .12, .085])[None, None] + .02 * noise(h, w, .8, 5)[..., None]; return tone(np.clip(c, 0, 1), m * s(1 - y, 0, .15))
def drain(w, h): yy, xx = np.mgrid[0:h, 0:w] / w - .5; r = np.hypot(xx, yy); bars = s(np.abs((xx * 11) % 1 - .5), .2, .3); c = np.where(r > .42, .34, .30 * bars + .01); return tone(np.dstack([c, c * 1.03, c * 1.04]), s(.49 - r, 0, .01))
def frost(w, h): yy, xx = np.mgrid[0:h, 0:w] / np.array([h, w]).reshape(2, 1, 1); e = np.minimum(np.minimum(xx, 1 - xx), np.minimum(yy, 1 - yy)); m = s(.26 - e + .07 * noise(h, w, 1.0, 5), 0, .26); return flat((205, 226, 232), m * .8)
def drips(w, h):
    yy, xx = np.mgrid[0:h, 0:w] / np.array([h, w]).reshape(2, 1, 1); m = np.zeros((h, w))
    for _ in range(26): x = R.uniform(.03, .97); l = R.uniform(.2, 1); q = R.uniform(.006, .022); m = np.maximum(m, s(q - np.abs(xx - x - .01 * np.sin(yy * 9 + x * 40)), 0, q) * s(l - yy, 0, l) * R.uniform(.3, .8))
    return tone(np.dstack([np.full((h, w), v) for v in (.23, .115, .05)]), m * (.8 + .2 * noise(h, w, .7, 5)))
def creep(w, h):        # thin growth that feels its way over a surface
    n = np.abs(noise(h, w, 1.5, 3, 60)); f = np.abs(noise(h, w, 1.2, 8, 120)); yy, xx = np.mgrid[0:h, 0:w]; q = np.hypot((xx / w - .5) * 2, (yy / h - .5) * 2); m = np.maximum(s(.13 - n, 0, .10), .8 * s(.10 - f, 0, .08)) * s(1.02 - q, 0, .45) + .9 * s(.42 - q + .15 * noise(h, w, 1.4, 3), 0, .3); c = np.array([.33, .10, .12])[None, None] * (1 + .25 * noise(h, w, 1, 4)[..., None]); return tone(np.clip(c, 0, 1), m)

# ---- screens. They are drawn as light: black is dark.
def screen(name, w, h, f, col=(120, 230, 240), glow=2.2): im = Image.new('RGB', (w * 2, h * 2), (4, 9, 11)); d = ImageDraw.Draw(im); f(d, w * 2, h * 2, col); im = im.resize((w, h), Image.LANCZOS); a = np.asarray(im, float) / 255; bl = nd.gaussian_filter(a, (5, 5, 0)) * .7; put('screen:' + name, tone(np.clip(a + bl, 0, 1) * (.88 + .12 * (np.arange(h) % 4 < 2))[:, None, None], np.ones((h, w))), glow)
def sc_text(lines):
    def f(d, w, h, c): z = h * .8 / len(lines); z = min(z, z * w * .9 / max(font('mono', z).getlength(x) for x in lines)); [d.text((w * .05, h * (.08 + i * .84 / len(lines))), x, c if i else (255, 255, 255), font('mono', z)) for i, x in enumerate(lines)]
    return f
def sc_wave(d, w, h, c): [d.line([0, h * i / 6, w, h * i / 6], (14, 44, 48), 2) for i in range(7)]; [d.line([w * i / 10, 0, w * i / 10, h], (14, 44, 48), 2) for i in range(11)]; t = np.linspace(0, 1, 500); y = .5 + .33 * np.exp(-((t * 5 % 1 - .4) / .05) ** 2) * np.sin(t * 300) * np.exp(-((t - .5) / .5) ** 4) + .02 * np.sin(t * 90); d.line([(a * w, b * h) for a, b in zip(t, y)], c, 4); d.text((w * .03, h * .03), 'EAR 4   HEARTBEAT   09', c, font('mono', h * .09))
def sc_map(L): return lambda d, w, h, c: sc_map_(L, d, w, h, c)
def sc_map_(L, d, w, h, c):
    x0, z0, x1, z1 = L['bounds'][0][0], L['bounds'][0][2], L['bounds'][1][0], L['bounds'][1][2]; k = min(w * .95 / (x1 - x0), h * .86 / (z1 - z0)); q = lambda x, z: (w / 2 + (x - (x0 + x1) / 2) * k, h * .54 - (z - (z0 + z1) / 2) * k)
    for r in L['rooms']:
        if r['min'][1] < -1: continue
        a, b = q(r['min'][0], r['max'][2]), q(r['max'][0], r['min'][2]); d.rectangle([a, b], (10, 40, 46), c, 3)
    d.text((w * .03, h * .02), 'SITE 09  MAIN LEVEL', (255, 255, 255), font('mono', h * .07))
def sc_bars(d, w, h, c): v = R.uniform(.15, .95, 14); [d.rectangle([w * (.05 + i * .065), h * (.92 - .7 * x), w * (.095 + i * .065), h * .92], c if x < .8 else (255, 110, 60)) for i, x in enumerate(v)]; d.text((w * .05, h * .05), 'CORE LOAD  %', c, font('mono', h * .1))
def sc_cells(d, w, h, c):
    for i in range(60): x, y, r = R.uniform(0, w), R.uniform(0, h), R.uniform(.02, .08) * h; d.ellipse([x - r, y - r, x + r, y + r], None, c, 3); d.ellipse([x - r * .3, y - r * .3, x + r * .3, y + r * .3], (200, 90, 90))
    d.rectangle([w * .55, h * .08, w * .95, h * .3], (4, 9, 11), c, 3); d.text((w * .58, h * .11), 'GROWTH +212%', (255, 120, 90), font('mono', h * .09))
def sc_face(d, w, h, c): d.ellipse([w * .3, h * .1, w * .7, h * .85], None, c, 5); [d.ellipse([w * x - 26, h * .4 - 26, w * x + 26, h * .4 + 26], c) for x in (.41, .59)]; [d.line([0, h * i / 40, w, h * i / 40], (4, 9, 11), 3) for i in range(41)]; d.text((w * .03, h * .88), 'SUBJECT 0417  AWAKE', (255, 140, 90), font('mono', h * .08))
def sc_cam(d, w, h, c):
    for i in range(6): x, y = i % 3 * w / 3, i // 3 * h / 2; d.rectangle([x + 6, y + 6, x + w / 3 - 6, y + h / 2 - 6], (12, 30, 34) if i != 4 else (20, 6, 6), c, 3); vx, vy = x + w / 6, y + h / 5; [d.line([a, b, vx, vy], (40, 100, 106), 3) for a, b in ((x + 6, y + 6), (x + w / 3 - 6, y + 6), (x + 6, y + h / 2 - 6), (x + w / 3 - 6, y + h / 2 - 6))]; d.rectangle([vx - 34, vy - 20, vx + 34, vy + 30], (10, 20, 24), (40, 100, 106), 3); d.text((x + 14, y + 10), f'CAM {i + 1}', c, font('mono', h * .06))
    d.text((w * .37, h * .72), 'NO SIGNAL', (255, 80, 60), font('mono', h * .08))

def build(levels):
    seen = set(); posters = 0
    for L in levels:
        for d in L['decals']:
            t, x = d['type'], d.get('text'); key = (t, x)
            if x is None or key in seen: continue
            seen.add(key); px = 150 if t in ('arrow', 'number') else 200 if t in ('warning',) else 250 if t == 'poster' else 84; w, h = int(d['width'] * px), int(d['height'] * px); w = max(48, min(560, w)); h = max(28, min(h, 400)); h = max(28, int(w * d['height'] / d['width']))
            if t == 'title': title(x, w, h, .7 if x in ('IT LISTENS',) else .5)
            elif t == 'arrow': arrow(x, w, h)
            elif t == 'number': number(x, w, h)
            elif t == 'warning': warning(x, w, h)
            elif t == 'poster': poster(x, w, h, posters); posters += 1
    put('bloodtrail', trail(256, 640)); put('bloodsmear', smear(420, 280)); put('handprints', hands(420, 320)); put('claws', claws(320, 320)); put('tally', tally(360, 260)); put('stain', stain(256, 256)); put('chemspill', puddle(320, 256, (.10, .22, .05), (.35, .62, .12)), .5); put('oil', puddle(256, 220, (.012, .013, .016), (.03, .03, .035), .95)); put('blood', blood(256, 256, blobs(256, 256, [(128, 128, 64, 1)] + [(128 + R.normal(0, 52), 128 + R.normal(0, 52), R.uniform(3, 15), R.uniform(.7, 1.4)) for _ in range(46)]))); put('hazard', stripes(512, 64)); put('hazardband', stripes(512, 80)); put('hazardring', ring(512, 512)); put('lane', flat(AMBER, worn(np.ones((32, 512)), .85) * .8)); put('waterline', waterline(512, 128)); put('drain', drain(160, 160)); put('frost', frost(256, 256)); put('drips', drips(300, 256)); put('creep', creep(384, 384))
    site = levels[0]; screen('map', 420, 300, sc_map(site)); screen('wave', 320, 180, sc_wave); screen('text', 320, 220, sc_text(['SITE 09 / SECURITY', '> 04:12 DOOR C-S FORCED', '> 04:12 NO CARD USED', '> 04:13 EAR 4 OPEN', '> 04:13 EAR 4 OPEN', '> 04:15 WHO IS CALLING', '> _'])); screen('bars', 260, 180, sc_bars); screen('cells', 280, 200, sc_cells); screen('face', 260, 200, sc_face); screen('cams', 480, 280, sc_cam); screen('red', 260, 160, sc_text(['LOCKDOWN', 'ALL STAFF', 'REMAIN SILENT']), (255, 90, 70)); screen('green', 200, 120, sc_text(['PUMP 2', 'PRESSURE 0.4', 'NOMINAL']), (130, 255, 150)); screen('amber', 200, 120, sc_text(['STANDBY', 'MAINS LOST', 'CALL 0909']), (255, 180, 80))
    # small things on machines
    def label(n, t, w, h, bg, ink): m = textmask(t, w - 8, h, 'bold', .7); a = draw(w, h, lambda d, k: d.rounded_rectangle((k, k, (w - 1) * k, (h - 1) * k), 4 * k, 255)); c = np.ones((h, w, 3)) * np.array(bg) / 255; mm = np.zeros((h, w)); mm[:, 4:4 + m.shape[1]] = m; c = c * (1 - mm[..., None]) + mm[..., None] * np.array(ink) / 255; put('label:' + n, tone(c * (.9 + .08 * noise(h, w, 1)[..., None]), a))
    label('danger', 'DANGER', 150, 44, (168, 48, 38), (236, 232, 222)); label('keep', 'KEEP CLOSED', 170, 40, (196, 148, 46), (24, 24, 24)); label('bio', 'BIOHAZARD', 170, 40, (206, 190, 60), (20, 20, 20)); label('serial', 'ANT-09-2214', 150, 30, (190, 194, 188), (30, 34, 36)); label('oxygen', 'O2  RETURN', 150, 40, (60, 108, 120), (230, 234, 228)); label('subject', 'SUBJECT', 140, 40, (212, 210, 198), (30, 34, 36)); label('cargo', 'SITE 09 / FRAGILE', 240, 48, (190, 184, 166), (120, 40, 32))
    def gauge(d, k): c = 48 * k; d.ellipse([2 * k, 2 * k, 94 * k, 94 * k], 235); d.ellipse([7 * k, 7 * k, 89 * k, 89 * k], 200); [d.line([c + 38 * k * math.cos(a), c + 38 * k * math.sin(a), c + 30 * k * math.cos(a), c + 30 * k * math.sin(a)], 20, int(2.4 * k)) for a in np.linspace(math.radians(140), math.radians(400), 11)]; d.line([c, c, c + 34 * k * math.cos(-.6), c + 34 * k * math.sin(-.6)], 60, int(3 * k)); d.ellipse([c - 6 * k, c - 6 * k, c + 6 * k, c + 6 * k], 40)
    g = draw(96, 96, gauge); put('gauge', tone(np.dstack([g, g * .98, g * .92]), s(g, .02, .1)))
    def keys(d, k): [d.rounded_rectangle([(6 + i * 20) * k, (6 + j * 20) * k, (22 + i * 20) * k, (22 + j * 20) * k], 3 * k, 210) for i in range(3) for j in range(4)]
    g = draw(68, 88, keys); put('keypad', tone(np.dstack([.08 + .5 * g, .09 + .55 * g, .1 + .55 * g]), np.ones((88, 68))))
    def papers(w, h):
        im = Image.new('RGBA', (w * 2, h * 2), (0, 0, 0, 0))
        for i in range(7):
            p = Image.new('RGBA', (int(w * .62), int(w * .84)), (205, 200, 182, 255)); d = ImageDraw.Draw(p); d.text((16, 14), ['INCIDENT', 'INTAKE FORM', 'TRANSFER', 'AUTOPSY', 'ROSTER', 'MEMO', 'SUBJECT'][i], (40, 40, 44), font('type', 26)); [d.line([16, 58 + j * 15, 16 + R.uniform(.5, .9) * w * .55, 58 + j * 15], (90, 92, 96), 3) for j in range(int(w * .05))]; p = p.rotate(R.uniform(-60, 60), Image.BICUBIC, expand=True); im.alpha_composite(p, (int(R.uniform(0, w * 2 - p.width)), int(R.uniform(0, max(1, h * 2 - p.height)))))
        return np.asarray(im.resize((w, h), Image.LANCZOS), float) / 255
    put('papers', papers(300, 260))
    put('arrow', flat(AMBER, worn(draw(120, 180, lambda d, k: d.polygon([(x * 120 * k, y * 180 * k) for x, y in ((.5, .04), (.94, .40), (.68, .40), (.68, .96), (.32, .96), (.32, .40), (.06, .40))], 255)), .8) * .85))

def lay(out, old=None):
    """old: the folder of a sheet that is in use already. What is on it stays where it is, so that finished rooms need not be built again."""
    sheet = np.zeros((H, W, 4), np.float32); rect = {}; G = 4; shelves = []; top = 0
    if old and os.path.exists(os.path.join(old, 'decals.json')):
        was = json.load(open(os.path.join(old, 'decals.json'))); px = np.asarray(Image.open(os.path.join(old, 'decals.png')).convert('RGBA'), np.float32) / 255; assert was['size'] == [W, H]
        for n, (x, y, w, h, glow) in was['rects'].items(): sheet[y:y + h, x:x + w] = px[y:y + h, x:x + w]; rect[n] = [x, y, w, h, glow]; top = max(top, y + h + G)
    order = sorted((n for n in OUT if n not in rect), key=lambda n: -OUT[n][0].shape[0])
    for n in order:
        a, glow = OUT[n]; h, w = a.shape[:2]
        for sh in shelves:
            if sh[2] + w + G <= W and h <= sh[1]: break
        else:
            assert top + h + G <= H, 'The sheet is full'
            sh = [top, h, 0]; shelves.append(sh); top += h + G
        y, x = sh[0], sh[2]; sheet[y:y + h, x:x + w] = a; rect[n] = [x, y, w, h, glow]; sh[2] += w + G
    al = sheet[..., 3]; i = nd.distance_transform_edt(al < .02, return_distances=False, return_indices=True); sheet[..., :3] = sheet[..., :3][i[0], i[1]]      # colour goes on under what cannot be seen, so that edges stay clean
    im = Image.fromarray(np.uint8(sheet * 255 + .5), 'RGBA'); im.save(os.path.join(out, 'decals.png'), optimize=False); json.dump({'size': [W, H], 'rects': rect}, open(os.path.join(out, 'decals.json'), 'w')); print(len(rect), 'decals, used', round(top / H, 2))
if __name__ == '__main__': build([json.load(open(f)) for f in sys.argv[2:]]); lay(sys.argv[1], os.environ.get('KEEP'))
