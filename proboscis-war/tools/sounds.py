"""Cuts recorded sounds into one file, assets/sounds.mp3, and writes src/samples.js, which says where each of them is.
The recordings were made with ElevenLabs' sound effects (one mp3 each, named as below) and are not kept here.
    python3 tools/sounds.py folder-with-recordings
A short click at the start of the file tells the game how much silence a browser has put in front of it."""
import subprocess, sys
import numpy as np

RATE, src = 44100, sys.argv[1]


def read(name):
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', f'{src}/{name}.mp3', '-ac', '1', '-ar', str(RATE), '-f', 'f32le', '-'], capture_output=True, check=True).stdout
    return np.frombuffer(raw, dtype=np.float32).copy()


def cut(x, a, b, fade=0.05):
    y = x[int(a * RATE):int(b * RATE)].copy(); n = min(len(y), int(fade * RATE)); y[-n:] *= np.linspace(1, 0, n) ** 1.5; y[:40] *= np.linspace(0, 1, 40); return y


def onset(x, a=0.0, b=None, part=0.12):
    """Where a sound really begins: a hair before it first gets loud."""
    y = np.abs(x[int(a * RATE):int((b or len(x) / RATE) * RATE)]); return a + max(0, int(np.argmax(y > y.max() * part)) / RATE - 0.004)


def loud(x, push=1.0, peak=0.92):
    """As loud as it goes. push: how much of the body comes up behind the first crack."""
    x = x / np.abs(x).max(); return np.tanh(x * push) / np.tanh(push) * peak


def ring(x, a, b, over=0.35):
    """A piece that ends where it began, so that it can go round and round."""
    n = int(over * RATE); y = x[int(a * RATE):int(b * RATE) + n].copy(); k = np.linspace(0, 1, n); y[:n] = y[:n] * np.sqrt(k) + y[-n:] * np.sqrt(1 - k); return y[:-n]


S = {}
for name, length, push in [('m4', 1.1, 3.2), ('ak', 1.1, 2.6), ('sniper', 2.9, 3.0), ('shotgun', 1.3, 2.4), ('heavy', 1.1, 2.6), ('pistol', 0.7, 2.6), ('rocket', 1.9, 1.6), ('thump', 0.6, 1.8), ('blast', 3.4, 2.4)]:
    x = read(name); t = onset(x, part=0.5 if name == 'ak' else 0.12); S[name] = loud(cut(x, t, min(len(x) / RATE, t + length), length * 0.35), push)
x = read('thunder'); t = onset(x); S['thunder'] = loud(cut(x, t, 6.6, 2.5), 1.6)
x = read('pump'); S['pump'] = loud(cut(x, onset(x, part=0.06), 0.62), 1.3)
x = read('clang'); S['clang'] = loud(cut(x, onset(x), 1.0, 0.5), 1.6)
x = read('whizz'); S['whizz'] = loud(cut(x, 1.3, 1.9, 0.2), 1.5)
x = read('reload'); S['out'] = loud(cut(x, onset(x, 0, 1, 0.08), 0.4), 1.2); S['in'] = loud(cut(x, onset(x, 1.7, 2.5, 0.08), 2.5), 1.2); S['bolt'] = loud(cut(x, onset(x, 2.52, 3, 0.05), 2.95), 1.2)
for name, times in {'mud': [(0, 0.45), (0.9, 1.35), (1.7, 2.2), (2.6, 3.1)], 'step': [(0, 0.5), (0.75, 1.15), (1.6, 2.1), (3.2, 3.6)], 'brass': [(0.2, 0.66), (0.67, 0.98), (0.98, 1.6)], 'splash': [(0.2, 0.72), (0.72, 1.25), (1.25, 1.9)]}.items():
    x = read({'step': 'steps', 'splash': 'swim'}.get(name, name))
    for i, (a, b) in enumerate(times): S[f'{name}{i}'] = loud(cut(x, onset(x, a, b, 0.05), b, 0.15), 1.3)
for name, a, b in [('rain', 0.5, 9.5), ('battle', 0.5, 15.5), ('heli', 0.3, 3.9), ('boat', 0.4, 5.2), ('tank', 0.4, 5.2)]: S[name] = loud(ring(read(name), a, b), 1.2, 0.7)

out, table, at = [np.zeros(int(0.1 * RATE), np.float32), np.r_[np.full(20, 0.9), np.full(20, -0.9)].astype(np.float32), np.zeros(int(0.15 * RATE), np.float32)], {}, 0
at = sum(map(len, out))
for name, y in S.items():
    table[name] = [round((at / RATE) - 0.1, 4), round(len(y) / RATE, 4)]; gap = np.zeros(int(0.08 * RATE), np.float32); out += [y.astype(np.float32), gap]; at += len(y) + len(gap)
subprocess.run(['ffmpeg', '-v', 'error', '-y', '-f', 'f32le', '-ar', str(RATE), '-ac', '1', '-i', '-', '-b:a', '72k', '-map_metadata', '-1', 'assets/sounds.mp3'], input=np.concatenate(out).tobytes(), check=True)
open('src/samples.js', 'w').write('// Where each sound is in assets/sounds.mp3, in seconds after the click at its start: [from, how long]. Written by tools/sounds.py.\nexport const SAMPLES = {\n' + ''.join(f'  {k}: [{a}, {b}],\n' for k, (a, b) in table.items()) + '};\n')
print(len(S), 'sounds,', round(at / RATE, 1), 's')
