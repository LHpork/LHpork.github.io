"""What is bent out of sounds the game has already, and what nobody can record: the pulse, deaths, mimics, a radio that is wrong. Peaks stay well below the loudest things in the game: nothing in here is meant to hurt."""
import os, subprocess
from dsp import *
BANK = os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'Assets', 'OUTBREAK', 'Resources', 'Sound')
def old(name):
    """A sound that the game has already, to be bent into another."""
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', os.path.join(BANK, name + '.ogg'), '-f', 'f32le', '-ac', '1', '-ar', str(R), '-'], capture_output=True, check=True).stdout; return np.frombuffer(raw, '<f4').astype('f8')
def bend(x, a, b, power=1.):
    """Played faster or slower as it goes: from a times to b times the speed."""
    out = []; i = 0.; n = len(x); step = np.empty(0); m = int(n / min(a, b)) + 2; k = np.linspace(0, 1, m) ** power; i = np.cumsum(a + (b - a) * k); i = i[i < n - 1]; return np.interp(i, np.arange(n), x)
def fit(x, sec): n = round(sec * R); return np.pad(x, (0, n - len(x))) if len(x) < n else x[:n]
def add(y, x, at, g=1.): i = round(at * R); m = min(len(x), len(y) - i); y[i:i + m] += x[:m] * g; return y
def near(x, wet=.12, sec=.5, bright=3500): return reverb(x, wet, sec, bright, tail=False)[:, 0]
def squelch(r, sec, lo, hi, n):
    """Wet things that let go of each other: many short bubbles whose pitch rises."""
    y = np.zeros(round(sec * R))
    for _ in range(n): d = r.uniform(.012, .05); k = np.arange(round(d * R)) / R; f = r.uniform(lo, hi); add(y, np.sin(sweep(f * (1 + 2.2 * k / d))) * np.sin(pi * k / d) ** 2, r.beta(1.1, 3) * (sec - .06), r.uniform(.2, 1))
    return y

def weapons(p):
    k = t(2.2); y = np.sin(sweep(38 + 210 * np.exp(-k * 5))) * env(len(k), .012, .5) + .4 * np.sin(sweep(620 * np.exp(-k * 2.2) + 80)) * env(len(k), .03, .35) + filt(noise(2.2), 40, 900) * env(len(k), .02, .25) * .7; p('pulse_shot_0', level(edges(near(drive(y, 1.6), .45, 2.2, 2600), .003, .6), -3), 'thing')

def voices(p):
    """How each of them shows pain, and how each of them ends. The throats are the ones they have always had."""
    r = np.random.default_rng(43)
    for c, src, a, b, sec in (('stalker', 'stalker_leap', 1.35, 1.0, .6), ('howler', 'howler_scream', 1.5, 1.05, .7), ('brute', 'brute_roar', 1.25, .85, .75), ('spore', 'spore_burst', 1.5, 1.2, .6)):
        for i in range(2): x = bend(old(f'{src}_{i}'), a, b)[:round(sec * R)]; p(f'{c}_pain_{i}', level(edges(x * env(len(x), .006, sec * .5, .1, .15), .004, .15), -4), 'voice')
    s = old('stalker_leap_2'); c = old('stalker_idle_1'); y = np.zeros(round(4.2 * R)); add(y, bend(s, 1.15, .45, .7) * 1, 0, .9)
    for a in (.55, .78, 1.0, 1.16, 1.5, 1.95): m = bend(c, r.uniform(1.3, 2.), r.uniform(.8, 1.3))[:round(r.uniform(.08, .24) * R)]; add(y, edges(m, .004, .03), a, 1.1)
    [add(y, bend(c, .7, .4)[:round(.5 * R)] * np.linspace(1, 0, round(.5 * R))[:len(bend(c, .7, .4)[:round(.5 * R)])], a, g) for a, g in ((2.9, .6), (3.55, .3))]; p('dead_stalker', level(edges(near(y, .2, 1.4), .004, .5), -3), 'voice')
    s = old('howler_scream_1'); i_ = old('howler_inhale_0'); y = np.zeros(round(4.6 * R)); add(y, bend(i_, 1.3, 1.6), 0, .5); x = bend(s, 1.05, .32, 1.6); k = np.arange(len(x)) / R; x = x * (1 - .35 * (.5 + .5 * np.sin(sweep(np.linspace(9, 3, len(x))))) * np.minimum(k, 1)); add(y, x * np.linspace(1, .25, len(x)), .35, 1); y *= env(len(y), .01, 9, 0, 1.4); p('dead_howler', level(edges(near(y, .35, 2.4), .004, .8), -3), 'voice')
    s = old('brute_roar_1'); g = old('brute_idle_2'); y = np.zeros(round(4.4 * R)); add(y, bend(s, .95, .55), 0, 1); add(y, bend(g, .8, .5) * .9, 1.35, .9); x = filt(noise(1.1), 90, 900) * env(round(1.1 * R), .2, .35); add(y, x * .4, 2.7, 1); p('dead_brute', level(edges(near(y, .2, 1.5, 2200), .004, .5), -2.5), 'voice')
    y = np.zeros(round(3.4 * R)); add(y, bend(old('spore_idle_0'), 1.2, 1.9), 0, .8); add(y, old('spore_burst_0'), .24, 1.1); add(y, squelch(r, 2., 120, 600, 80), .4, .5); add(y, filt(noise(2.4), 900, 6000) * env(round(2.4 * R), .1, .7), .35, .28); p('dead_spore', level(edges(near(y, .2, 1.2), .003, .5), -3.5), 'voice')
    # what learned to speak from the radio: the words are right, the breath is not
    for i, (src, a, b) in enumerate((('vo_i_help', .84, .74), ('vo_v_go', .80, .90), ('vo_t_stay', .92, .72), ('vo_m_come', .78, .84))):
        x = bend(old(src), a, b)[:round(4.6 * R)]; k = np.arange(len(x)) / R; x = filt(x, 320, 2900) * (1 + .5 * np.sin(2 * pi * 37 * k)) + .35 * shift(filt(old(src), 300, 2500), .5)[:len(x)].copy() if len(shift(old(src), .5)) >= len(x) else filt(x, 320, 2900) * (1 + .5 * np.sin(2 * pi * 37 * k)); y = np.zeros(len(x) + round(1.0 * R)); add(y, drive(x * 2, 2), .1, .7); add(y, bend(old('stalker_idle_0'), .8, .6), len(x) / R - .1, .35); p(f'mimic_{i}', level(edges(filt(y, 220, 4200) + filt(noise(len(y) / R), 1200, 5000)[:len(y)] * .02, .01, .3), -6), 'voice')

def dread(p):
    """What is there before anything is seen."""
    r = np.random.default_rng(45)
    for i in range(3): n = round(2.6 * R); x = filt(r.standard_normal(n), 500, 3400) * (.25 + .75 * (slow(n, 9, seed=60 + i) > .5)); w = old(('vo_w_hello', 'vo_o_nine', 'vo_t_radio')[i]); w = fit(w[::-1] if i == 1 else w, 2.6); y = x * .22 + filt(w, 450, 2300) * (.2 + .8 * (slow(n, 6, seed=70 + i) > .55)) * .8; p(f'radio_wrong_{i}', level(edges(drive(y, 2), .004, .1), -9), 'speech')
    x = old('howler_scream_2'); [p(f'far_scream_{i}', level(edges(filt(reverb(bend(x, a, b), 2.4, 5, 1100, tail=True)[:, 0], 120, 1300), .05, 1), -9), 'far') for i, (a, b) in enumerate(((.8, .55), (.95, .5)))]
