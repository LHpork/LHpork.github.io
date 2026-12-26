"""Makes the surface textures of the facility: two sheets of 4 x 4 square layers, which Unity imports as texture arrays.
  env_albedo.jpg   colour around middle grey, to be tinted by the mesh, darkened in its hollows
  env_surface.jpg  rg = normal (y up), b = roughness. How metallic a layer is, is one number for each (METAL, and in the shader)
Photographs come from Poly Haven (CC0) and are fetched into a cache; the rest is made here. Usage: textures.py [out dir] [cache dir]"""
import os, sys
import numpy as np
from PIL import Image
from scipy import ndimage as nd
N = 1024
def norm(h, strength):
    """Height (metres * N / size) to normals, wrapping round."""
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * .5 * strength; gy = (np.roll(h, 1, 0) - np.roll(h, -1, 0)) * .5 * strength
    n = np.stack([-gx, -gy, np.ones_like(h)], -1); return n / np.linalg.norm(n, axis=-1, keepdims=True)
def noise(seed, beta=1.0, lo=1, hi=N // 2, ax=1, ay=1):
    """Tiling noise with a power spectrum f^-beta between two frequencies, mean 0 and deviation 1."""
    r = np.random.default_rng(seed); f = np.fft.fft2(r.standard_normal((N, N))); kx = np.fft.fftfreq(N) * N * ax; ky = np.fft.fftfreq(N)[:, None] * N * ay; k = np.hypot(kx, ky); k[0, 0] = 1
    f *= np.where((k >= lo) & (k <= hi), k ** -beta, 0); x = np.fft.ifft2(f).real; return (x - x.mean()) / x.std()
def s(x, a, b): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)
def cav(h, r=6): d = h - nd.gaussian_filter(h, r, mode='wrap'); return np.clip(1 + d / (d.std() * 6 + 1e-6), .45, 1)
Y, X = np.mgrid[0:N, 0:N] / N
def cells(seed, n):
    """Distance to the nearest and second nearest of n points, wrapping round."""
    from scipy.spatial import cKDTree
    p = np.random.default_rng(seed).random((n, 2)); q = np.concatenate([p + (i, j) for i in (-1, 0, 1) for j in (-1, 0, 1)]); d, i = cKDTree(q).query(np.stack([X.ravel(), Y.ravel()], 1), k=2); return d[:, 0].reshape(N, N), d[:, 1].reshape(N, N), i[:, 0].reshape(N, N) % n

METAL = [0, 0, 0, 1, .3, .85, .85, 0, 0, 0, 0, 0, 0, 0, 0, .2]
def photo(cache, name, balance=True, gain=1.0, sat=.35, contrast=1.0, rough=0.0, metal=None, bump=1.0):
    import requests
    H = {'User-Agent': 'texture-fetch'}; got = {}
    for k, o in (('Diffuse', 'd'), ('nor_gl', 'n'), ('arm', 'a')):
        p = os.path.join(cache, f'{name}_{o}.jpg')
        if not os.path.exists(p):
            os.makedirs(cache, exist_ok=True); r = requests.get('https://api.polyhaven.com/files/' + name, headers=H, timeout=30).json()[k]['1k']; open(p, 'wb').write(requests.get((r.get('jpg') or r.get('png'))['url'], headers=H, timeout=60).content)
        got[o] = np.asarray(Image.open(p).convert('RGB').resize((N, N), Image.LANCZOS), np.float32) / 255
    d = got['d'] ** 2.2; lum = d @ np.array([.21, .72, .07]); wide = nd.gaussian_filter(lum, 90, mode='wrap'); d = d / (.35 * lum.mean() + .65 * wide)[..., None]; lum = d @ np.array([.21, .72, .07]); mean = d.mean((0, 1)) if balance else np.ones(3); d = lum[..., None] + (d / mean * mean.mean() - lum[..., None]) * sat; d = np.clip(1 + (d - 1) * contrast, 0.05, 4) * .5 * gain
    n = got['n'] * 2 - 1; n[..., :2] *= bump; n /= np.linalg.norm(n, axis=-1, keepdims=True); a = got['a']; return d, a[..., 0], n, np.clip(a[..., 1] + rough, .05, 1), a[..., 2] if metal is None else np.full((N, N), metal)
def made(lum, h, strength, rough, metal=0.0, colour=(1, 1, 1), ao=None):
    f = lambda v: np.broadcast_to(np.asarray(v, np.float32), (N, N)); c = np.asarray(colour, np.float32); c = c if c.ndim == 3 else np.broadcast_to(c, (N, N, 3)); return f(lum)[..., None] * c, cav(h) if ao is None else ao, norm(h, strength), np.clip(f(rough), .04, 1), f(metal)

def layers(cache):
    wear = noise(5, 1.4, 2, 400); fine = noise(6, .3, 60); brush = noise(7, .6, 4, 500, .06, 1); scr = np.abs(noise(8, .9, 3, 500, 1, .25)); L = []
    L.append(('concrete', 2.0, photo(cache, 'concrete_wall_007', contrast=1.1)))
    L.append(('floor', 2.5, photo(cache, 'garage_floor', contrast=1.15, rough=-.12)))
    d, a, n, r, m = photo(cache, 'green_metal_rust', contrast=1.0, sat=.5, metal=0); r = np.clip(r * .75 + .06 * wear * .5, .25, .8); L.append(('paint', 2.0, (d, a, n, r, m)))
    L.append(('steel', 1.0, made(.5 + .035 * brush + .02 * wear, brush * .25 + .2 * fine, .12, .34 + .05 * brush + .05 * wear, 1)))
    d, a, n, r, m = photo(cache, 'rusty_metal_02', balance=False, sat=.8); L.append(('rust', 1.6, (d, a, n, np.clip(r, .45, 1), m * .6)))
    # tread plate: raised lozenges, turned by turns
    k = 12; u, v = X * k, Y * k; i, j = np.floor(u), np.floor(v); fu, fv = u - i - .5, v - j - .5; flip = ((i + j) % 2) * 2 - 1; p, q = (fu + flip * fv) * .7071, (fu * flip - fv) * .7071 * 1; bump = s(1 - np.hypot(p / .13, q / .52), 0, .35); L.append(('tread', .9, made(.44 + .1 * bump + .03 * wear, bump * 5 + .15 * fine, .55, .5 - .16 * bump + .05 * wear, .85)))
    # grating: bars with dark between them
    k = 24; u = np.abs((X * k) % 1 - .5); v = np.abs((Y * k / 3) % 1 - .5) * 3; bar = np.maximum(s(.5 - u, .02, .14) * 0 + s(u, .30, .38), s(v, 1.30, 1.40)); L.append(('grate', 1.0, made(.03 + .5 * bar + .03 * wear * bar, bar * 9, .7, .95 - .5 * bar, bar * .85, ao=.25 + .75 * bar)))
    # wall tiles with grout, some of them cracked or a shade off
    k = 8; u, v = X * k, Y * k; i, j = np.floor(u).astype(int), np.floor(v).astype(int); e = np.minimum(np.minimum(u % 1, 1 - u % 1), np.minimum(v % 1, 1 - v % 1)); t = s(e, .012, .05); rr = np.random.default_rng(9).random((k, k)); shade = rr[j % k, i % k]; d1, d2, ci = cells(11, 260); crack = s(d2 - d1, .0, .0035); crk = np.where(shade > .84, crack, 1); L.append(('tile', 1.6, made((.36 + .15 * t) * (.94 + .1 * shade) * (.6 + .4 * crk) + .012 * wear * (1 - .5 * t), t * 5 * (.5 + .5 * crk) + .1 * wear, .5, .85 - .62 * t * crk + .04 * wear, 0)))
    # rubber floor with studs
    k = 20; u, v = X * k % 1 - .5, Y * k % 1 - .5; stud = s(.36 - np.hypot(u, v), 0, .09); L.append(('rubber', 1.0, made(.46 + .07 * stud + .03 * wear, stud * 4 + .2 * fine, .5, .72 - .1 * stud + .05 * wear, 0)))
    L.append(('wood', 1.6, photo(cache, 'grey_oak_veneer_01', contrast=1.5, sat=.8, rough=-.05, metal=0)))
    L.append(('fabric', .5, photo(cache, 'poly_wool_herringbone', contrast=1.2, rough=.1, metal=0)))
    L.append(('plastic', .8, made(.5 + .012 * wear + .006 * fine - .05 * s(scr, 2.6, 3.4), .25 * fine - 1.0 * s(scr, 2.6, 3.4), .1, .46 + .05 * wear + .1 * s(scr, 2.3, 3.2), 0)))
    # growth: swollen cells with a net of veins between them
    d1, d2, ci = cells(21, 170); e = d2 - d1; vein = 1 - s(e, .0, .03); b1, b2, bi = cells(22, 1400); pores = s(b1, .004, .013); h = 9 * np.sqrt(np.clip(e, 0, .06)) * 4 + 1.6 * pores + .5 * noise(23, 1.6, 4, 300) + 4 * vein * s(noise(24, 1.8, 2, 40), -.3, .8); tone = np.random.default_rng(25).random(170)[ci]; lum = .3 + .3 * s(e, 0, .05) * (.8 + .4 * tone) + .04 * noise(26, 1.2, 3, 200); col = np.stack([1.05 + .1 * tone + .35 * vein, 1 - .1 * tone - .1 * vein, .92 + .1 * tone - .05 * vein], -1); L.append(('growth', 1.2, made(lum * (.7 + .3 * pores), h, .5, .52 - .25 * s(e, 0, .05) + .1 * (1 - pores), 0, col)))
    # ceiling panels with holes punched in them
    k = 32; u, v = X * k % 1 - .5, Y * k % 1 - .5; hole = s(np.hypot(u, v), .15, .22); e = np.minimum(np.minimum(X, 1 - X), np.minimum(Y, 1 - Y)); rim = s(e, .012, .02); hole = np.where(e > .045, hole, 1); L.append(('ceiling', 1.2, made((.12 + .4 * hole) * (.5 + .5 * rim) + .015 * wear, hole * 3 + rim * 4, .6, .9 - .15 * hole, 0, ao=.35 + .65 * hole * rim)))
    d, a, n, r, m = photo(cache, 'worn_mossy_plasterwall', contrast=.85, sat=.45, metal=0); L.append(('plaster', 2.4, (d, a, n, r, m)))
    u = X * 10 % 1; w = s(np.abs(u - .5), .14, .26); L.append(('corrugated', 2.0, made(.44 + .08 * w + .03 * wear - .04 * s(wear, 1, 2), w * 26 + .15 * fine, .35, .55 + .06 * wear, .25)))
    return L

if __name__ == '__main__':
    out = sys.argv[1] if len(sys.argv) > 1 else '.'; cache = sys.argv[2] if len(sys.argv) > 2 else os.path.join(out, 'cache'); L = layers(cache); assert len(L) == 16
    A = np.zeros((N * 4, N * 4, 3), np.uint8); B = np.zeros_like(A)
    for i, (name, size, (d, a, n, r, m)) in enumerate(L):
        y, x = divmod(i, 4); q = np.s_[y * N:(y + 1) * N, x * N:(x + 1) * N]; A[q] = np.clip(np.clip(d * np.asarray(a)[..., None], 0, 1) ** (1 / 2.2) * 255 + .5, 0, 255); B[q] = np.clip(np.stack([n[..., 0] * .5 + .5, n[..., 1] * .5 + .5, r], -1) * 255 + .5, 0, 255)
    os.makedirs(out, exist_ok=True); Image.fromarray(A).save(os.path.join(out, 'env_albedo.jpg'), quality=91, subsampling=0); Image.fromarray(B).save(os.path.join(out, 'env_surface.jpg'), quality=93, subsampling=0)
    print(' '.join(f'{n}:{s}' for n, s, _ in L))
