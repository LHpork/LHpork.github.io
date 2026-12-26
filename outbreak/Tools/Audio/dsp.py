"""Small tools for making sound out of numbers. Everything is 44.1 kHz float32; loops wrap round, so that they have no seam."""
import os, subprocess
import numpy as np
from scipy.signal import butter, sosfilt, sosfiltfilt, fftconvolve
R = 44100; pi = np.pi; rng = np.random.default_rng(9)
db = lambda v: 10 ** (v / 20)
def t(sec): return np.arange(round(sec * R)) / R
def noise(sec): return rng.standard_normal(round(sec * R)).astype('f8')
def filt(x, lo=None, hi=None, order=2):
    if lo and hi: s = butter(order, [lo, min(hi, 21000)], 'band', fs=R, output='sos')
    elif lo: s = butter(order, lo, 'high', fs=R, output='sos')
    else: s = butter(order, min(hi, 21000), 'low', fs=R, output='sos')
    return sosfilt(s, x, axis=0)
def wrap_filt(x, lo=None, hi=None, order=2): n = min(len(x), 2 * R); return filt(np.concatenate([x[-n:], x]), lo, hi, order)[n:]
def env(n, a, d, s=0., r=.01, hold=0.):
    """Attack, hold, decay (exponential), and a release at the very end."""
    k = np.arange(n) / R; e = np.where(k < a, k / max(a, 1e-5), np.where(k < a + hold, 1, s + (1 - s) * np.exp(-(k - a - hold) / max(d, 1e-5)))); q = min(n, round(r * R)); e[n - q:] *= np.linspace(1, 0, q); return e
def sweep(f, sec=None):
    """The phase of a tone whose pitch follows f (Hz, an array or a number)."""
    f = np.broadcast_to(f, round(sec * R)) if sec else np.asarray(f); return np.cumsum(f) / R * 2 * pi
def saw(f, sec, bright=1.0):
    """A saw without the harsh aliases: summed partials."""
    n = round(sec * R); out = np.zeros(n); ph = sweep(f, sec); top = float(np.max(f)); k = 1
    while k * top < 14000 * bright and k < 60: out += np.sin(ph * k) / k; k += 1
    return out * .6
def modes(sec, parts, d=1.0):
    """Struck metal: partials of (Hz, loudness, seconds to die away)."""
    k = t(sec); return sum(g * np.sin(2 * pi * f * k + rng.uniform(0, 6)) * np.exp(-k / (q * d)) for f, g, q in parts)
def slow(n, rate, lo=0., hi=1., wrap=True, seed=None):
    """A lazily wandering value, rate changes a second."""
    r = np.random.default_rng(seed) if seed is not None else rng; m = max(2, int(round(n / R * rate))); p = r.uniform(lo, hi, m); p = np.append(p, p[0] if wrap else p[-1]); x = np.linspace(0, m, n, endpoint=False); i = x.astype(int); f = x - i; f = f * f * (3 - 2 * f); return p[i] * (1 - f) + p[i + 1] * f
_ir = {}
def room(sec=2.5, bright=5000, pre=.012, seed=1):
    """The answer of a room: noise that dies away, the high parts first. Two ears."""
    key = (sec, bright, pre, seed)
    if key not in _ir:
        r = np.random.default_rng(seed); n = round(sec * 1.4 * R); k = np.arange(n) / R; out = np.zeros((n, 2))
        for lo, hi, q in ((60, 300, 1.15), (300, 1200, 1.0), (1200, 4000, .72), (4000, 12000, .42)):
            g = min(1, (bright / lo) ** 1.0) if lo > bright else 1; out += filt(r.standard_normal((n, 2)), lo, hi) * (np.exp(-6.9 * k / (sec * q)) * g)[:, None]
        for i in range(9): j = int((pre + r.uniform(0, .07)) * R); out[j, r.integers(2)] += r.uniform(-1, 1) * 9
        out = np.concatenate([np.zeros((round(pre * R), 2)), out]); _ir[key] = out / np.sqrt((out ** 2).sum() / 2)
    return _ir[key]
def stereo(x, pan=0.): x = np.asarray(x); a = (pan + 1) * pi / 4; return np.stack([x * np.cos(a), x * np.sin(a)], 1) * 1.414 if x.ndim == 1 else x
def reverb(x, wet=.3, sec=2.5, bright=5000, loop=False, tail=True, seed=1):
    x = stereo(x); h = room(sec, bright, seed=seed)
    if loop: n = len(x); H = np.zeros((n, 2)); [np.add.at(H, (np.arange(len(h)) % n, c), h[:, c]) for c in (0, 1)]; w = np.fft.irfft(np.fft.rfft(x, axis=0) * np.fft.rfft(H, axis=0), n, axis=0); return x * (1 - wet * .5) + w * wet
    w = fftconvolve(x, h, axes=0); y = np.zeros((len(w), 2)); y[:len(x)] = x * (1 - wet * .5); y += w * wet; return y if tail else y[:len(x)]
def put(track, x, at, gain=1., pan=0.):
    """Adds a sound to a loop at a time in seconds; what runs over the end comes in again at the beginning."""
    x = stereo(x, pan) * gain; n = len(track); i = round(at * R) % n; np.add.at(track, (np.arange(i, i + len(x)) % n), x)
def drive(x, k=2.): return np.tanh(x * k) / np.tanh(k)
def level(x, peak=-1.5, rms=None):
    x = np.asarray(x, 'f8'); x = x - x.mean(0)
    if rms is not None: x = x * (db(rms) / max(1e-9, np.sqrt((x ** 2).mean()))); p = np.abs(x).max(); return np.tanh(x / db(peak)) * db(peak) if p > db(peak) else x
    return x * (db(peak) / max(1e-9, np.abs(x).max()))
def edges(x, a=.003, b=.02):
    x = np.array(x, 'f8'); i, j = min(round(a * R), len(x) // 3), min(round(b * R), len(x) // 2); w = np.ones(len(x)); w[:i] = np.linspace(0, 1, i); w[len(x) - j:] *= np.linspace(1, 0, j); return x * (w[:, None] if x.ndim == 2 else w)
def shift(x, k):
    """Plays faster (k > 1, higher) or slower (lower)."""
    n = int(len(x) / k); i = np.arange(n) * k; return np.interp(i, np.arange(len(x)), x) if x.ndim == 1 else np.stack([np.interp(i, np.arange(len(x)), x[:, c]) for c in (0, 1)], 1)
def save(out, name, x, q=5):
    x = np.asarray(x, '<f4'); ch = 1 if x.ndim == 1 else 2; f = os.path.join(out, name + '.ogg'); os.makedirs(os.path.dirname(f), exist_ok=True)
    subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', str(R), '-ac', str(ch), '-i', '-', '-c:a', 'libvorbis', '-q:a', str(q), f], input=x.tobytes(), check=True)
