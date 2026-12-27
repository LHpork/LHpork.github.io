"""The sounds of a fight, and of what is there before one: weapons, flesh, deaths, and what can be heard behind a wall. Peaks stay well below the loudest things in the game: nothing in here is meant to hurt."""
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
def clack(r, f, d, bright=1.): k = d * 4; return modes(k, [(f * q * r.uniform(.98, 1.02), g, d / (1 + i * .6)) for i, (q, g) in enumerate(((1, 1), (2.43, .6 * bright), (4.1, .4 * bright), (6.8, .25 * bright)))]) + filt(noise(k), 1500, 9000) * env(round(k * R), .0005, .006) * .7 * bright
def zapping(r, sec, dense):
    n = round(sec * R); g = np.interp(np.arange(n), np.arange(0, n + 220, 220), (r.random(n // 220 + 2) < dense) * r.random(n // 220 + 2)); return (np.sign(np.sin(2 * pi * 100 * np.arange(n) / R)) * .35 + filt(r.standard_normal(n), 1300, 10000)) * g

def weapons(p):
    r = np.random.default_rng(41)
    n = round(2 * R); k = np.arange(n) / R; y = (np.sign(np.sin(2 * pi * 100 * k)) * .10 + wrap_filt(r.standard_normal(n), 1800, 9000) * .5) * np.interp(k, np.linspace(0, 2, 81), np.append(q := r.random(80) ** 3, q[0])) + .20 * np.sin(2 * pi * 200 * k) + .08 * np.sin(2 * pi * 1200 * k); p('baton_loop', level(y, -8, -24), 'thing', loop=True)
    k = t(.45); y = np.sin(sweep(np.linspace(300, 1900, len(k)))) * env(len(k), .02, .16) * .25 + zapping(r, .45, .5) * env(len(k), .002, .2) + add(np.zeros(len(k)), clack(r, 620, .02), 0, .5); p('baton_on', level(edges(y, .001, .05), -6), 'thing')
    for i in range(3): k = t(.55); y = zapping(r, .55, .85) * env(len(k), .001, .16, .1, .1) + drive(np.sin(sweep(130 * np.exp(-k * 12) + 60)), 3) * env(len(k), .001, .06) * .8; p(f'zap_{i}', level(edges(near(y), .001, .08), -3), 'thing')
    for i in range(2): p(f'dry_{i}', level(edges(fit(clack(r, 1500 + 200 * i, .012), .14), .0005, .03), -9), 'hit')
    y = np.zeros(round(.5 * R)); add(y, clack(r, 700, .03), 0, .7); add(y, filt(noise(.12), 900, 5000) * env(round(.12 * R), .03, .05), .03, .5); add(y, clack(r, 430, .06), .15, 1); p('breech_open', level(edges(y, .0005, .1), -6), 'hit')
    y = np.zeros(round(.42 * R)); add(y, filt(noise(.09), 900, 5000) * env(round(.09 * R), .03, .04), 0, .4); add(y, clack(r, 380, .07), .09, 1); add(y, clack(r, 1250, .02), .13, .5); p('breech_shut', level(edges(y, .0005, .1), -5), 'hit')
    for i in range(2): y = np.zeros(round(.34 * R)); add(y, filt(noise(.10), 700, 4200) * env(round(.10 * R), .05, .03), 0, .5); add(y, clack(r, 560 + 140 * i, .035, .7), .11, 1); p(f'load_{i}', level(edges(y, .001, .08), -8), 'hit')
    k = t(1.5); y = filt(noise(1.5), 60, 3200) * env(len(k), .001, .07) * 1.2 + np.sin(sweep(150 * np.exp(-k * 14) + 44)) * env(len(k), .001, .16) + filt(noise(1.5), 1800, 7500) * env(len(k), .06, .45) * .28; p('flare_shot_0', level(edges(near(y, .3, 1.4), .001, .4), -2.5), 'thing')
    k = t(1.3); y = np.zeros(len(k)); add(y, clack(r, 210, .16, 1.2), 0, 1); y += np.sin(sweep(120 * np.exp(-k * 18) + 52)) * env(len(k), .001, .10) * 1.1 + filt(noise(1.3), 300, 3800) * env(len(k), .001, .045) + filt(noise(1.3), 2500, 8000) * env(len(k), .02, .13) * .25; m = modes(1.3, [(187, .5, .3), (311, .35, .24), (742, .2, .14)]); y += m * .5; p('bolt_shot_0', level(edges(near(y, .25, 1.2), .001, .4), -2.5), 'thing')
    for i in range(2): y = np.zeros(round(.9 * R)); add(y, clack(r, 330 + 90 * i, .12, 1.3), 0, 1); m = modes(.9, [(260, .5, .10), (1240, .5, .30), (2710, .3, .22), (3900, .2, .15)]); y += m * (1 + .5 * np.sin(2 * pi * 31 * t(.9))) * .8; p(f'bolt_hit_{i}', level(edges(near(y, .2, .9), .0005, .3), -4), 'thing')
    k = t(1.2); y = filt(noise(1.2), 1600, 9500) * env(len(k), .03, .30) + filt(noise(1.2), 200, 1200) * env(len(k), .02, .12) * .6; add(y, clack(r, 880, .02), 0, .5); p('disperse_0', level(edges(y, .002, .3), -6), 'thing')
    k = t(2.2); y = np.sin(sweep(38 + 210 * np.exp(-k * 5))) * env(len(k), .012, .5) + .4 * np.sin(sweep(620 * np.exp(-k * 2.2) + 80)) * env(len(k), .03, .35) + filt(noise(2.2), 40, 900) * env(len(k), .02, .25) * .7; p('pulse_shot_0', level(edges(near(drive(y, 1.6), .45, 2.2, 2600), .003, .6), -3), 'thing')
    k = t(1.1); y = np.sin(sweep(np.linspace(220, 740, len(k)))) * env(len(k), .08, .5) * .4 + zapping(r, 1.1, .3) * .5 * env(len(k), .02, .4); p('recharge_0', level(edges(y, .003, .3), -9), 'thing')
    n = round(3 * R); x = wrap_filt(r.standard_normal(n), 120, 1300); c = (r.random(n) > .9994).astype('f8'); c = wrap_filt(np.convolve(c, np.exp(-np.arange(300) / 60), 'same'), 900, 8000); p('burn_loop', level(x * .4 * (.6 + .8 * slow(n, 5, seed=44)) + c * 2.4, -6, -21), 'thing', loop=True)

def flesh(p):
    r = np.random.default_rng(42)
    for i in range(5): k = t(.42); y = np.sin(sweep(r.uniform(85, 125) * (1 + np.exp(-k * 50)))) * env(len(k), .001, .05) + filt(noise(.42), 250, 2600) * env(len(k), .001, .025) * .9 + squelch(r, .42, 260, 900, 16) * .35; p(f'flesh_{i}', level(edges(near(y), .0005, .06), -3), 'hit')
    for i in range(3):
        y = np.zeros(round(.5 * R)); [add(y, filt(noise(.03), 700, 5500) * env(round(.03 * R), .0005, .005), a, g) for a, g in zip(np.sort(r.uniform(0, .10, 7)), r.uniform(.4, 1, 7))]; k = t(.5); y += np.sin(sweep(95 * (1 + np.exp(-k * 40)))) * env(len(k), .001, .06) * .8 + squelch(r, .5, 200, 700, 12) * .3; p(f'bone_{i}', level(edges(near(y), .0005, .08), -3), 'hit')
    for i in range(3): p(f'gore_drop_{i}', level(edges(near(squelch(r, .3, 180, 620, 14) * .6 + filt(noise(.3), 150, 1500) * env(round(.3 * R), .001, .03)), .001, .06), -7), 'hit')
    for i in range(2):
        y = squelch(r, 1.0, 160, 760, 46) * .55; [add(y, filt(noise(.05), 500, 4500) * env(round(.05 * R), .001, .010), a, g) for a, g in zip(np.sort(r.uniform(.02, .36, 13)), r.uniform(.3, 1, 13))]; y += filt(noise(1.), 200, 1600) * env(R, .10, .12) * .5; p(f'limb_off_{i}', level(edges(near(y), .001, .2), -3), 'hit')
    for i in range(2): k = t(1.3); y = drive(np.sin(sweep(62 * np.exp(-k * 7) + 36)), 2) * env(len(k), .002, .22) + filt(noise(1.3), 60, 1100) * env(len(k), .002, .09) + squelch(r, 1.3, 140, 420, 22) * .22; add(y, y[:round(.5 * R)].copy(), .19, .35); p(f'fall_heavy_{i}', level(edges(near(y, .25, 1.2, 1800), .001, .3), -2), 'thing')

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
    for i in range(4):
        y = np.zeros(round(2.4 * R)); at = .05
        while at < 1.9:
            d = r.uniform(.10, .34); n = round(d * R); f = np.interp(np.linspace(0, 1, n), np.linspace(0, 1, 7), r.uniform(900, 2600, 7)); x = filt(r.standard_normal(n), 700, 3800) * (.35 + .65 * (np.sin(sweep(f / 26)) > .2)) * np.sin(np.linspace(0, pi, n)) ** .6; add(y, x, at, r.uniform(.4, 1)); at += d + r.choice([.03, .06, .4], p=[.5, .3, .2])
        p(f'scratch_{i}', level(edges(near(y, .25, 1), .003, .3), -7), 'thing')
    for i in range(3):   # something goes along a duct or over a ceiling
        y = np.zeros(round(2.8 * R)); at = .05; [add(y, modes(.5, [(q * r.uniform(.94, 1.06), g, d) for q, g, d in ((74, 1, .10), (143, .6, .08), (311, .25, .05), (720, .12, .03))]) + fit(filt(noise(.09), 400, 2200) * env(round(.09 * R), .01, .02) * .35, .5), a, r.uniform(.45, 1)) for a in np.cumsum(r.uniform(.12, .38, 9))[:9] if a < 2.3]; p(f'crawl_{i}', level(edges(near(y, .45, 1.8, 1500), .002, .4), -5), 'thing')
    for i in range(2):
        y = np.zeros(round(4.2 * R))
        for a, d, lo, hi, g in ((.05, 1.25, 260, 1500, .8), (1.65, 1.6, 160, 1000, 1)): n = round(d * R); x = filt(r.standard_normal(n), lo, hi) * np.sin(np.linspace(0, pi, n)) ** 1.6; x *= 1 + .5 * np.sin(sweep(np.linspace(23, 15, n))) * np.linspace(0, 1, n); add(y, x, a, g)
        y += fit(squelch(r, 2.4, 300, 800, 10), 4.2) * .10; p(f'breath_near_{i}', level(edges(near(y, .1, .6, 3000), .01, .5), -9), 'voice')
    for i in range(3): y = np.zeros(round(2.6 * R)); [add(y, clack(r, r.uniform(240, 900), r.uniform(.05, .22), .8), a, g) for a, g in zip((0, .16, .29, .52, .61, .9), (1, .5, .7, .35, .25, .15))]; p(f'metal_fall_{i}', level(edges(near(y, .5, 2.4, 3200), .001, .6), -4), 'thing')
    for i in range(3): y = np.zeros(round(3.4 * R)); [add(y, np.sin(sweep(58 * (1 + np.exp(-t(.3) * 40)))) * env(round(.3 * R), .003, .06) + filt(noise(.3), 80, 700) * env(round(.3 * R), .004, .03) * .5, .1 + a * (.52 - .05 * i) + r.uniform(0, .05), r.uniform(.6, 1)) for a in range(5 + i % 2)]; p(f'steps_far_{i}', level(edges(near(y, .6, 2.6, 900), .002, .6), -6), 'thing')
    for i in range(3): n = round(2.6 * R); x = filt(r.standard_normal(n), 500, 3400) * (.25 + .75 * (slow(n, 9, seed=60 + i) > .5)); w = old(('vo_w_hello', 'vo_o_nine', 'vo_t_radio')[i]); w = fit(w[::-1] if i == 1 else w, 2.6); y = x * .22 + filt(w, 450, 2300) * (.2 + .8 * (slow(n, 6, seed=70 + i) > .55)) * .8; p(f'radio_wrong_{i}', level(edges(drive(y, 2), .004, .1), -9), 'speech')
    for i in range(2): y = squelch(r, 2.6, 90, 420, 60) * (.4 + .6 * slow(round(2.6 * R), 3, seed=80 + i)); p(f'wet_move_{i}', level(edges(near(y, .25, 1, 1800), .02, .4), -9), 'thing')
    x = old('howler_scream_2'); [p(f'far_scream_{i}', level(edges(filt(reverb(bend(x, a, b), 2.4, 5, 1100, tail=True)[:, 0], 120, 1300), .05, 1), -9), 'far') for i, (a, b) in enumerate(((.8, .55), (.95, .5)))]
