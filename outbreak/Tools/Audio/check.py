"""Looks at the finished sounds: python3 check.py <Resources/Sound> [picture.png names...]. Finds clipping, silence, late starts and loops that click."""
import os, subprocess, sys, numpy as np
from concurrent.futures import ThreadPoolExecutor
from dsp import R
out = sys.argv[1]; rows = [l.split() for l in open(os.path.join(out, 'bank.txt')).read().split('\n')[1:] if l]
def read(n, ears): return np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', os.path.join(out, n + '.ogg'), '-f', 'f32le', '-'], capture_output=True, check=True).stdout, '<f4').reshape(-1, ears)
def look(r):
    x = read(r[0], int(r[4])); bad = []; p = np.abs(x).max(); d = np.abs(np.diff(x, axis=0)).max(1); e = np.abs(x).max(1)
    if (np.abs(x) > .999).sum() > 60: bad.append(f'clips {(np.abs(x) > .999).sum()}')
    if p < .08 and r[0] not in ('ui_hover',): bad.append(f'quiet {p:.3f}')
    if abs(x.mean()) > .01: bad.append(f'offset {x.mean():.3f}')
    if abs(len(x) / R - float(r[3])) > (.002 if r[2] == '1' else .03): bad.append(f'length {len(x) / R:.3f} for {r[3]}')
    if r[2] == '1':
        j = np.abs(x[0] - x[-1]).max(); usual = np.percentile(d, 99.9)
        if j > usual * 1.6 + .01: bad.append(f'seam {j:.3f} against {usual:.3f}')
    elif r[1] in ('hit', 'thing', 'self', 'ui') and np.argmax(e > p * .1) / R > .06: bad.append(f'late {np.argmax(e > p * .1) / R:.3f}')
    if r[2] == '0' and e[-20:].max() > .06 * p: bad.append(f'cut end {e[-20:].max() / p:.2f}')
    return r[0], bad
if __name__ == '__main__':
    if len(sys.argv) > 2:
        from PIL import Image, ImageDraw
        from scipy.signal import stft
        names = sys.argv[3:]; c = 4; W, H = 460, 150; big = Image.new('L', (W * c, H * ((len(names) + c - 1) // c))); D = ImageDraw.Draw(big); by = {r[0]: r for r in rows}
        for i, n in enumerate(names):
            x = read(n, int(by[n][4])).mean(1); f, t, Z = stft(x, R, nperseg=4096, noverlap=3072 if len(x) < 300000 else 2048); P = 20 * np.log10(np.abs(Z) + 1e-7); h = H - 18; k = np.searchsorted(f, np.geomspace(28, 14000, h + 1)); im = np.stack([P[max(1, k[q]):max(k[q + 1], k[q] + 1)].max(0) for q in range(h)][::-1]); im = im[:, np.linspace(0, im.shape[1] - 1, W - 6).astype(int)]
            big.paste(Image.fromarray((np.clip((im + 90) / 72, 0, 1) * 255).astype('u1')), ((i % c) * W, (i // c) * H + 15)); D.text(((i % c) * W + 2, (i // c) * H + 1), f'{n} {by[n][3]}s rms {by[n][5]} peak {by[n][6]}', fill=255)
        big.save(sys.argv[2]); sys.exit()
    with ThreadPoolExecutor(4) as ex: found = [(n, b) for n, b in ex.map(look, rows) if b]
    for n, b in found: print(n, '; '.join(b))
    print(len(rows), 'sounds,', len(found), 'with something to look at')
