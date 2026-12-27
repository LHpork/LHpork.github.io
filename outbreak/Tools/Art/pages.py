"""Makes pictures of the game's screens from what the tests write down (OUTBREAK_PAGES=<dir> Tools/Sim/t.sh GameTests).
   pages.py <dir> <letters.png> <out dir> [scale]        Same arithmetic as Assets/OUTBREAK/Shaders/Panel.shader."""
import sys, os, struct, glob
import numpy as np
from PIL import Image
def clamp(x): return np.clip(x, 0, 1)
def draw(path, sdf, scale):
    b = open(path, 'rb').read(); w, h, unit, n = struct.unpack_from('<fffi', b); q = np.frombuffer(b, np.dtype([('f', '<f4', 9), ('c', '<u4')]), n, 16); W, H = int(w * scale), int(h * scale); im = np.zeros((H, W, 3), np.float32) + np.array([.10, .12, .13]); sh, sw = sdf.shape
    for i in range(0, n, 4):
        f = q['f'][i:i + 4]; c = int(q['c'][i]); col = np.array([c >> 16 & 255, c >> 8 & 255, c & 255]) / 255; a = (c >> 24) / 255; P = np.stack([(f[:, 0] / unit + w / 2) * scale, (h / 2 - f[:, 1] / unit) * scale], 1); lo = np.maximum(np.floor(P.min(0)).astype(int), 0); hi = np.minimum(np.ceil(P.max(0)).astype(int) + 1, (W, H))
        if a == 0 or (hi <= lo).any(): continue
        y, x = np.mgrid[lo[1]:hi[1], lo[0]:hi[0]]; p = np.stack([x + .5, y + .5], -1) - P[0]; e1, e2 = P[1] - P[0], P[3] - P[0]; l1, l2 = e1 @ e1, e2 @ e2
        if l1 < 1e-9 or l2 < 1e-9: continue
        s, t = p @ e1 / l1, p @ e2 / l2; inside = (s >= 0) & (s <= 1) & (t >= 0) & (t <= 1); u = f[0, 3] + (f[1, 3] - f[0, 3]) * s; v = f[0, 4] + (f[3, 4] - f[0, 4]) * t; mode, r, sx, sy = f[0, 8], f[0, 7], f[0, 5], f[0, 6]; px = 1 / scale
        if mode < .5:
            U, V = np.clip(u * sw - .5, 0, sw - 1.001), np.clip(v * sh - .5, 0, sh - 1.001); i0, j0 = U.astype(int), V.astype(int); fx, fy = U - i0, V - j0; d = (sdf[j0, i0] * (1 - fx) + sdf[j0, i0 + 1] * fx) * (1 - fy) + (sdf[j0 + 1, i0] * (1 - fx) + sdf[j0 + 1, i0 + 1] * fx) * fy; k = clamp((d - .5) * 2 * r / px + .5)
        elif mode < 3.5:
            dx, dy = np.abs(u) - sx + r, np.abs(v) - sy + r; d = np.hypot(np.maximum(dx, 0), np.maximum(dy, 0)) + np.minimum(np.maximum(dx, dy), 0) - r
            if mode >= 2: line = (mode - 2) * 100; d = np.abs(d + line / 2) - line / 2
            k = clamp(.5 - d / px)
        else:
            d = np.hypot(u, v); k = clamp(.5 + (sx - d) / px) * (clamp(.5 + (d - sy) / px) if sy > 0 else 1); ang = (np.arctan2(u, -v) / (2 * np.pi)) % 1; k = k * (1 if r >= .999 else ang <= r)
        k = (k * inside * a)[..., None]; im[lo[1]:hi[1], lo[0]:hi[0]] = im[lo[1]:hi[1], lo[0]:hi[0]] * (1 - k) + col * k
    return Image.fromarray((np.clip(im, 0, 1) * 255).astype(np.uint8))
if __name__ == '__main__':
    d, letters, out = sys.argv[1:4]; scale = float(sys.argv[4]) if len(sys.argv) > 4 else .5; os.makedirs(out, exist_ok=True); sdf = np.asarray(Image.open(letters).convert('L')).astype(np.float32) / 255
    for f in sorted(glob.glob(d + '/*.page')): draw(f, sdf, scale).save(os.path.join(out, os.path.basename(f)[:-5] + '.png'))
