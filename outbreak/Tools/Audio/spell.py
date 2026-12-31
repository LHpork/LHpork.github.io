"""What magic sounds like: glass that is struck, air that is torn, a choir that nobody has recorded. All of it is made here; peaks stay below the loudest things in the game."""
from dsp import *
from fight import old, bend, fit, add, near
def chime(sec, base, r, n=9, d=1.):
    """Many small bells on a scale that never sounds wrong."""
    y = np.zeros(round(sec * R)); scale = [1, 1.125, 1.25, 1.5, 1.6875, 2, 2.25, 2.5, 3]
    for i in range(n): f = base * scale[int(r.integers(len(scale)))]; x = modes(.7, ((f, 1, .30 * d), (f * 2.76, .4, .14 * d), (f * 5.4, .16, .06 * d))); add(y, x * env(len(x), .002, .3 * d), r.beta(1, 2.2) * max(.01, sec - .72), r.uniform(.25, .8))
    return y
def air(sec, lo, hi, a, d, r): n = round(sec * R); return filt(r.standard_normal(n), lo, hi) * env(n, a, d)
def choir(sec, notes, r, wrap=False):
    """Voices without words: saws through three throats, each a little out of tune."""
    n = round(sec * R); y = np.zeros(n)
    for f in notes:
        for k in range(3): c = round(f * (1 + r.uniform(-.004, .004)) * sec) / sec if wrap else f * (1 + r.uniform(-.005, .005)); y += saw(np.full(n, c), sec, .5) * (.7 + .3 * slow(n, 3, wrap=wrap, seed=int(f * 7 + k)))
    q = wrap_filt if wrap else filt; return q(y, 420, 760) + .6 * q(y, 900, 1300) + .25 * q(y, 2300, 2900)
def spells(p):
    r = np.random.default_rng(77)
    for i in range(3):
        k = t(1.3); y = np.zeros(len(k)); [add(y, np.sin(sweep(500 * f * np.exp(-t(.5) * 4) + 160 * f)) * env(round(.5 * R), .004, .12), j * .07, .8) for j, f in enumerate((1, 1.12, 1.26))]; y += air(1.3, 900, 7000, .01, .16, r) * .5 + chime(1.3, 1400 * (1 + .06 * i), r, 7, .7) * .5 + modes(1.3, ((92, .6, .12),)) ; p(f'spell_missiles_{i}', level(edges(near(y, .25, 1.2, 6000), .003, .25), -4), 'thing')
        y = np.zeros(round(.9 * R)); add(y, np.sin(sweep(900 * np.exp(-t(.35) * 12) + 70)) * env(round(.35 * R), .001, .09), 0, 1); y += air(.9, 1500, 9000, .001, .07, r) * .6 + chime(.9, 1900, r, 5, .5) * .5; p(f'spell_hit_{i}', level(edges(near(y, .25, .9, 6000), .001, .2), -4), 'thing')
    k = t(2.0); w = np.sin(sweep(60 + 190 * k / 2)) * env(len(k), .35, .8) * .8; y = w + filt(r.standard_normal(len(k)), 200, 2600) * env(len(k), .5, .5) * .9; add(y, bend(old('flare_start_0'), .7, 1.1)[:round(1.6 * R)], .1, .8); y += chime(2., 2200, r, 12, .5) * .35; p('spell_vortex_0', level(edges(near(y, .3, 1.6), .02, .4), -4), 'thing')
    n = round(4 * R); k = np.arange(n) / R; b = wrap_filt(r.standard_normal(n), 90, 700) * (.6 + .4 * np.sin(2 * pi * 1.5 * k)) + .5 * wrap_filt(r.standard_normal(n), 700, 3000) * (.5 + .5 * np.sin(2 * pi * 1.5 * k + 2)); f = fit(np.tile(old('burn_loop'), 3), 4.); f = f * np.minimum(1, np.minimum(k, 4 - k) * 8); b = b / np.abs(b).max() + .35 * f / np.abs(f).max(); put(st := stereo(b), chime(3.2, 2400, r, 10, .5) * .16, 0); p('vortex_loop', level(st[:, 0], -7, -20), 'thing', loop=True)
    y = np.zeros(round(2.6 * R)); add(y, np.sin(sweep(170 * np.exp(-t(1.6) * 4) + 34)) * env(round(1.6 * R), .002, .5), 0, 1.2); y += air(2.6, 60, 1800, .002, .4, r) * .9 + air(2.6, 2500, 11000, .002, .18, r) * .45 + chime(2.6, 1700, r, 22, .8) * .5; p('vortex_burst_0', level(edges(near(drive(y, 1.4), .35, 2.2, 4000), .002, .7), -3), 'thing')
    y = np.zeros(round(2.4 * R)); add(y, choir(2.2, (110, 130.8, 164.8), r) * env(round(2.2 * R), .35, .9), 0, .5); add(y, bend(old('howler_inhale_0'), .7, .9)[:round(2. * R)], .05, .5); y += air(2.4, 200, 900, .4, .6, r) * .5; p('spell_hands_0', level(edges(near(y / np.abs(y).max(), .5, 2.6, 2600), .02, .6), -5), 'thing')
    y = choir(4., (110, 116.5, 164.75), r, True); y = y / np.abs(y).max() + .4 * wrap_filt(r.standard_normal(n), 250, 900) * slow(n, 2, .2, 1, seed=9); p('hands_loop', level(y, -9, -23), 'thing', loop=True)
    z = [old(f'zap_{i}') for i in range(3)]
    for i in range(3):
        y = np.zeros(round(1.5 * R)); [add(y, bend(z[(i + j) % 3], .75 - .1 * j, .5), .05 * j, 1 - .2 * j) for j in range(3)]; add(y, old(f'arc_{i}'), 0, .7); add(y, np.sin(sweep(120 * np.exp(-t(.8) * 5) + 40)) * env(round(.8 * R), .001, .25), 0, .7); y += air(1.5, 1200, 8000, .001, .10, r) * .5; p(f'spell_chains_{i}', level(edges(near(drive(y / np.abs(y).max(), 1.5), .25, 1.4, 5000), .001, .4), -3.5), 'thing')
    y = np.zeros(round(3. * R)); add(y, modes(2.8, ((146.8, 1, 1.4), (293.7, .7, 1.1), (440, .5, .9), (587.3, .5, .8), (880, .3, .6), (1174.7, .2, .5))) * env(round(2.8 * R), .02, 1.2), 0, .7); add(y, choir(2.6, (146.8, 220, 293.7), r) * env(round(2.6 * R), .25, 1.), 0, .35); y += chime(3., 1174, r, 14, 1.) * .25; p('spell_barrier_0', level(edges(near(y, .45, 2.6, 6000), .01, .8), -4.5), 'thing')
    y = choir(4., (146.75, 220, 293.75), r, True); y = y / np.abs(y).max() + .5 * sum(np.sin(2 * pi * f * np.arange(n) / R) for f in (146.75, 220, 440)) / 3; p('barrier_loop', level(y, -10, -24), 'thing', loop=True)
    for i, f in enumerate((1, 1.12)): p(f'barrier_hit_{i}', level(edges(near(modes(1.2, ((293.7 * f, 1, .35), (740 * f, .6, .22), (1318 * f, .4, .16), (2217 * f, .25, .1))) * env(round(1.2 * R), .001, .4) + air(1.2, 800, 5000, .001, .05, r) * .4, .3, 1.4), .001, .3), -5), 'thing')
    y = chime(1.8, 1760, r, 18, .7)[::1] + air(1.8, 2000, 9000, .02, .4, r) * .15; p('spell_over_0', level(edges(near(y, .4, 1.8), .003, .5), -8), 'thing')
    y = modes(.5, ((1174.7, 1, .12), (1760, .6, .10), (3520, .2, .05))) * env(round(.5 * R), .002, .15); p('spell_turn_0', level(edges(near(y, .2, .6), .002, .1), -10), 'thing')
