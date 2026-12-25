"""Packs pictures of plants into assets/foliage.webp, and paints the ones nobody has scanned: palm fronds, banana leaves and hanging vines.

    python leaves.py <pictures from plants.mjs> <Sworm's leaves.webp> <assets folder>

Prints the cell table for src/foliage.js: name, left, top, width, height in 1/16 of the picture.
"""
import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
CELLS, OLD, OUT = sys.argv[1:4]
N = 2048; U = N // 16; rng = np.random.default_rng(5)

def palm(w=1024, h=2048):
    """One frond seen from above, stalk at the bottom."""
    im = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(im); n = 74
    mid = lambda t: (w / 2 + 14 * math.sin(t * 3.0), h * (0.985 - 0.955 * t))
    for i in range(n):                                    # from the tip down, so that lower leaflets lie on top
        t = 1 - i / n
        if t < 0.10: continue
        reach = w * 0.52 * math.sin(math.pi * min(1, (1.08 - t) * 0.86 + 0.10)) ** 0.62; x0, y0 = mid(t)
        for s in (-1, 1):
            a = math.radians(24 + 44 * (1 - t) ** 0.8 + rng.uniform(-4, 4)); L = reach * rng.uniform(.88, 1.06); drop = rng.uniform(.02, .16); wide = 15 * (0.55 + 0.6 * math.sin(math.pi * (1 - t) ** 0.8)); dead = rng.random() < 0.05
            g = np.array([74, 104, 38]) * rng.uniform(.72, 1.18) + np.array([18, 10, 0]) * rng.random()
            if dead: g = np.array([128, 100, 52]) * rng.uniform(.8, 1)
            pts = []
            for k in range(13):
                u = k / 12; r = L * u; b = a - drop * u * u * 1.6; pts.append((x0 + s * math.sin(b + .25 * u) * r, y0 - math.cos(b + .25 * u) * r))
            for side, shade in ((-1, .74), (1, 1.12)):    # each leaflet is folded: one half in the light, the other not
                edge = []
                for k, (x, y) in enumerate(pts):
                    u = k / 12; q = wide * (min(1, u * 7) ** .6) * (1 - u ** 2.2) ** .8; x2, y2 = pts[min(12, k + 1)]; x1, y1 = pts[max(0, k - 1)]; tx, ty = x2 - x1, y2 - y1; l = math.hypot(tx, ty) or 1; edge.append((x - ty / l * q * side, y + tx / l * q * side))
                c = tuple(int(v) for v in np.clip(g * shade, 0, 255)); d.polygon(pts + edge[::-1], fill=(*c, 255))
            d.line(pts[:11], fill=tuple(int(v) for v in np.clip(g * 1.35, 0, 255)) + (255,), width=2)
    for i in range(60): t = i / 59; x, y = mid(t); r = 15 * (1 - t) ** .8 + 3; d.ellipse((x - r, y - r, x + r, y + r), fill=(122, 126, 62, 255)); d.ellipse((x - r * .8, y - r, x + r * .1, y + r), fill=(150, 150, 84, 255))
    return im

def banana(w=512, h=2048):
    """One big paddle of a leaf, torn along its veins by the wind."""
    y, x = np.mgrid[0:h, 0:w].astype(np.float32); t = 1 - y / h; u = (x - w / 2 - 10 * np.sin(t * 4)) / (w / 2)
    leaf = np.clip((t - .13) / .87, 0, 1); half = .93 * np.sin(np.pi * np.clip(leaf * .93 + .035, 0, 1)) ** .42; vein = t * 46 - np.abs(u) * 5.2; k = np.floor(vein / 2.3).astype(int) + (u > 0) * 57
    tear = rng.random(400); cut = tear[k % 400]; gap = np.abs(np.mod(vein / 2.3, 1) - .02) < (.03 + .05 * np.abs(u)); a = (np.abs(u) < half * (1 - .10 * (rng.random(400)[k % 400]))) & (leaf > 0) & ~(gap & (cut > .55) & (np.abs(u) > .35 + .5 * tear[(k + 99) % 400]))
    ribs = .5 + .5 * np.sin(vein * 2 * np.pi * 1.5); tone = (.82 + .13 * ribs + .10 * rng.random(400)[(k + 7) % 400]) * (1 - .22 * np.exp(-((np.abs(u) - .06) / .05) ** 2)); rgb = np.stack([92 * tone, 128 * tone, 42 * tone], -1); old = np.clip((np.abs(u) / np.maximum(half, .01) - .86) * 7, 0, 1) * (rng.random(400)[(k + 31) % 400] > .5); rgb = rgb * (1 - old[..., None]) + np.array([126, 98, 48]) * old[..., None]
    rib = np.abs(u) < .035 * (1.25 - t) + .008; a |= rib & (t < .97); rgb[rib] = np.array([168, 172, 96]) * (.8 + .4 * (u[rib] < 0))[:, None]
    return Image.fromarray(np.dstack([np.clip(rgb, 0, 255), a * 255]).astype(np.uint8), 'RGBA')

def vines(w=512, h=2048):
    """Creepers hanging down, to be put under branches and bridges."""
    im = Image.new('RGBA', (w, h)); d = ImageDraw.Draw(im)
    for v in range(7):
        x0 = w * (.12 + .76 * (v + rng.uniform(.1, .9)) / 7); long = h * rng.uniform(.55, .98); p = rng.uniform(0, 6); path = [(x0 + 20 * math.sin(y / 170 + p) + 7 * math.sin(y / 43 + p), y) for y in np.arange(0, long, 12)]; d.line(path, fill=(74, 62, 36, 255), width=7); d.line([(x - 2, y) for x, y in path], fill=(104, 90, 54, 255), width=2)
        for i in range(3, len(path), 2):
            x, y = path[i]; s = rng.choice([-1, 1]); a = rng.uniform(.5, 1.5) * s; L = rng.uniform(26, 50) * (1 - .4 * i / len(path)); g = np.array([78, 112, 40]) * rng.uniform(.65, 1.2); dx, dy = math.sin(a), math.cos(a)
            for side, shade in ((-1, .78), (1, 1.1)):
                e = [(x + dx * L * u - dy * side * L * .34 * math.sin(math.pi * u ** .7), y + dy * L * u + dx * side * L * .34 * math.sin(math.pi * u ** .7)) for u in np.linspace(0, 1, 8)]; d.polygon([(x, y), *e, (x + dx * L, y + dy * L)], fill=(*[int(min(255, q)) for q in g * shade], 255))
    return im

def bleed(im):
    """Leaf colour runs on under the see-through parts, or a pale rim would show round every leaf from afar. Channel by channel: Pillow weighs RGBA by alpha on its own."""
    a = np.asarray(im).astype(np.float32); solid = np.where(a[..., 3] > 120, a[..., 3] / 255, 0); out = np.zeros(a.shape[:2] + (3,), np.float32); have = np.zeros(a.shape[:2], np.float32)
    blur = lambda q, r: np.asarray(Image.fromarray(q).resize((max(1, im.width // r), max(1, im.height // r)), Image.BOX).resize(im.size, Image.BILINEAR))
    for r in (1, 2, 6, 18, 60, 160):
        k = solid if r == 1 else blur(solid, r); f = np.clip(1 - have, 0, 1) * np.clip(k * 4, 0, 1); have += f
        for c in range(3): q = a[..., c] * solid; out[..., c] += (q if r == 1 else blur(q, r)) / np.maximum(k, 1e-3) * f
    out /= np.maximum(have, 1e-3)[..., None]; return Image.fromarray(np.dstack([np.clip(out, 0, 255), a[..., 3]]).astype(np.uint8), 'RGBA')

old = Image.open(OLD).convert('RGBA'); shot = lambda n: Image.open(os.path.join(CELLS, n + '_albedo.png')).convert('RGBA'); cut = lambda x, y, w, h: old.crop((x, y, x + w, y + h))
def bright(im, k, sat=1.0, tint=(1, 1, 1)): a = np.asarray(im).astype(np.float32); g = a[..., :3] @ np.array([.3, .59, .11], np.float32); c = (g[..., None] + (a[..., :3] - g[..., None]) * sat) * k * np.array(tint, np.float32); return Image.fromarray(np.dstack([np.clip(c, 0, 255), a[..., 3]]).astype(np.uint8), 'RGBA')
# name, cell (left, top, width, height in 1/16 of the picture), picture
PLAN = [
    ('crownA', (0, 0, 4, 4), bright(cut(0, 0, 1024, 1024), 1.15, 1.1, (1.0, 1, .7))), ('oak', (4, 0, 4, 4), bright(cut(1024, 1024, 1024, 1024), 1.05)), ('jac', (0, 4, 4, 4), bright(shot('jacA'), 1.25, 1.1)), ('jacB', (4, 4, 4, 4), bright(shot('jacB'), 1.15, 1.15, (.9, 1, .8))),
    ('palm', (8, 0, 4, 8), bright(palm(), 1.12)), ('banana', (12, 0, 2, 8), banana()), ('vines', (14, 0, 2, 8), vines()),
    ('fir', (0, 8, 2, 4), cut(0, 2048, 512, 1024)), ('fir2', (2, 8, 2, 4), cut(1024, 2048, 512, 1024)), ('fern', (4, 8, 1, 4), cut(1024, 3072, 256, 1024)), ('fern2', (5, 8, 1, 4), cut(1536, 3072, 256, 1024)), ('flowers', (6, 8, 2, 4), shot('peri')),
    ('bush', (8, 8, 4, 4), bright(shot('bush'), 1.05)), ('pachira', (12, 8, 4, 4), bright(shot('pach'), 1.5, .95, (1.05, 1, .8))), ('broad', (0, 12, 4, 2), bright(shot('anthA'), 1.55, .95, (1.1, 1, .8))), ('broad2', (0, 14, 4, 2), bright(shot('anthB'), 1.6, .95, (1.1, 1, .8))),
    ('calathea', (4, 12, 4, 4), bright(shot('calA'), 1.45, .95)), ('aloe', (8, 12, 4, 2), (lambda q: q.crop((0, 0, q.width, round(q.height * .42))))(shot('quiver').crop(shot('quiver').getchannel('A').getbbox()))), ('grass', (12, 12, 2, 2), cut(512, 3584, 512, 512)), ('reeds', (14, 12, 2, 2), cut(0, 3584, 512, 512)), ('nettle', (8, 14, 1, 2), cut(1792, 3072, 256, 512)), ('dry', (9, 14, 2, 2), bright(cut(512, 3584, 512, 512), 1.5, .8, (1.25, 1.02, .6))), ('tree', (11, 14, 1, 2), cut(768, 3072, 256, 512)), ('pine', (12, 14, 1, 2), cut(0, 3072, 256, 512)), ('pine2', (13, 14, 1, 2), cut(512, 3072, 256, 512)),
]
sheet = Image.new('RGBA', (N, N)); 
for name, (x, y, w, h), im in PLAN:
    box = (w * U, h * U); inner = (box[0] - 8, box[1] - 8); k = min(inner[0] / im.width, inner[1] / im.height)
    if name in ('palm', 'banana', 'vines'): k = None
    else: im = im.crop(im.getchannel('A').point(lambda v: 255 * (v > 90)).getbbox()); k = min(inner[0] / im.width, inner[1] / im.height)
    im = im.resize(inner if k is None else (max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS); cell = Image.new('RGBA', box); cell.paste(im, ((box[0] - im.width) // 2, box[1] - im.height - 4 if name != 'vines' else 4)); sheet.paste(bleed(cell), (x * U, y * U)); print(f"  {name}: [{x}, {y}, {w}, {h}],")
sheet.save(os.path.join(OUT, 'foliage.webp'), quality=86, method=6, exact=True, alpha_quality=92)
