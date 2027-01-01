"""The wand and its 33 spells: for each a sound when it leaves the wand, for most another when it lands, and a loop for what stays. Every one is laid in
layers: something low for its weight, something in the middle that says what it is made of, and something high that says it is magic. Peaks stay below the
loudest things in the game."""
from dsp import *
from fight import old, bend, fit, add, near
from spell import chime, air, choir
def rng_(i): return np.random.default_rng(900 + i)
def low(f0, f1, sec, d, a=.002): return np.sin(sweep(f1 + (f0 - f1) * np.exp(-t(sec) * 7))) * env(round(sec * R), a, d)
def rise(f0, f1, sec): k = t(sec) / sec; return np.sin(sweep(f0 * (f1 / f0) ** (k ** 1.6))) * k ** 1.5
def whoosh(sec, lo, hi, peak, r):
    """Air that comes near and goes by."""
    n = round(sec * R); k = np.arange(n) / n; a = np.where(k < peak, (k / peak) ** 2, np.exp(-(k - peak) * 5)); return (filt(r.standard_normal(n), lo, hi * .5) * (1 - k) + filt(r.standard_normal(n), lo * 1.8, hi) * k) * a
def back(x): return x[::-1].copy()
def norm(x): return x / (np.abs(x).max() + 1e-9)
def fire(sec, r, g=1.): y = np.zeros(round(sec * R)); add(y, norm(np.tile(old('burn_loop'), 3))[:len(y)], 0, .8 * g); return y + filt(r.standard_normal(len(y)), 120, 1400) * (.5 + .5 * slow(len(y), 9, seed=3)) * .5 * g
def rocks(sec, r, n, deep=.7):
    y = np.zeros(round(sec * R)); [add(y, norm(bend(old(f'fall_heavy_{i % 2}'), deep * r.uniform(.7, 1.2), deep * r.uniform(.6, 1))), r.beta(1, 2.5) * sec * .7, r.uniform(.3, .9)) for i in range(n)]; return y
def ice(sec, r, n, hi=1.):
    y = np.zeros(round(sec * R)); [add(y, norm(bend(old(f'glass_{i % 2}'), hi * r.uniform(.9, 1.7), hi * r.uniform(.8, 1.4))), r.beta(1, 3) * sec * .6, r.uniform(.2, .7)) for i in range(n)]; return y
def thunder(sec, r, crack=1.):
    n = round(sec * R); y = filt(r.standard_normal(n), 30, 260) * (env(n, .01, sec * .35)) * (.5 + .9 * slow(n, 7, seed=5)) * 2.2; add(y, air(.5, 900, 9000, .001, .05, r), 0, 1.1 * crack); add(y, norm(old('arc_0')), 0, .7 * crack); add(y, low(140, 34, min(sec, 1.4), .45), 0, 1.3); return y
def bells(sec, notes, d=1.): y = modes(sec, tuple((f, 1 / (1 + i * .5), d / (1 + i * .25)) for i, f in enumerate(notes))); return y * env(len(y), .004, d * 1.4)
def done(p, name, y, peak, wet=.28, tail=1.6, bright=5000, k=1.2, out=.35, a=.003): p(name, level(edges(near(drive(norm(y), k), wet, tail, bright), a, out), peak), 'thing')
def mix(sec, *layers):
    y = np.zeros(round(sec * R)); [add(y, x if x.ndim == 1 else x.mean(1), at, g) for at, g, x in layers]; return y

def small(p):
    for i in range(2):
        r = rng_(i); u = 1 + .07 * i
        done(p, f'cast_arcanebolt_{i}', mix(.7, (0, .9, np.sin(sweep(300 * u + 1300 * u * np.exp(-t(.3) * 9))) * env(round(.3 * R), .002, .07)), (0, .5, air(.5, 1800, 9000, .002, .06, r)), (.02, .35, chime(.6, 1500 * u, r, 4, .5))), -7, out=.15)
        done(p, f'hit_arcanebolt_{i}', mix(.7, (0, 1, low(420 * u, 90, .3, .07)), (0, .6, air(.3, 1400, 8000, .001, .04, r)), (.01, .5, bells(.6, (1244 * u, 1865 * u, 2793 * u), .15))), -7, out=.15)
        done(p, f'cast_ember_{i}', mix(.8, (0, .9, norm(bend(old('flare_start_0'), 1.5 * u, 2.1))[:round(.6 * R)] * env(round(.6 * R), .002, .16)), (0, .6, whoosh(.5, 300, 4000, .2, r))), -7, out=.2)
        done(p, f'hit_ember_{i}', mix(.9, (0, .9, low(260, 70, .4, .09)), (0, .7, air(.5, 500, 5000, .002, .09, r)), (.04, .5, fire(.8, r) * env(round(.8 * R), .01, .25))), -7, out=.25)
        done(p, f'cast_push_{i}', mix(1.1, (0, 1.2, low(150 * u, 38, .8, .2)), (0, .9, whoosh(.9, 120, 2600, .12, r)), (0, .25, bells(.8, (392, 587), .2))), -4.5)
        done(p, f'cast_fireball_{i}', mix(1.2, (0, .9, whoosh(1., 140, 2400, .22, r)), (.02, .9, norm(bend(old('flare_start_0'), .75 * u, 1.1))[:round(1. * R)] * env(round(1. * R), .01, .35)), (0, .7, low(190, 60, .5, .14)), (.05, .2, chime(.8, 900, r, 4, .6))), -5)
        done(p, f'hit_fireball_{i}', mix(2.2, (0, 1.5, low(150 * u, 30, 1.2, .34)), (0, 1, air(1.6, 70, 1500, .002, .3, r)), (0, .5, air(.4, 2000, 9000, .001, .05, r)), (.08, .6, fire(2., r) * env(round(2. * R), .05, .6)), (.05, .35, rocks(1.4, r, 3, 1.1))), -3, k=1.7, out=.6)
        done(p, f'cast_frostspike_{i}', mix(1., (0, .7, whoosh(.5, 1200, 9000, .15, r)), (0, .6, ice(.8, r, 3, 1.5 * u)), (.02, .45, chime(.9, 2100, r, 6, .5))), -6, bright=8000)
        done(p, f'hit_frostspike_{i}', mix(1.3, (0, .8, low(300, 80, .3, .06)), (0, 1, ice(1.1, r, 6, 1.1 * u)), (.03, .4, chime(1.1, 2600, r, 9, .6))), -5, bright=8000)
        z = [norm(old(f'zap_{j}')) for j in range(3)]
        done(p, f'cast_lightningstrike_{i}', mix(2., (0, 1, thunder(1.9, r)), (.0, .7, bend(z[i], .7, .5))), -3, k=1.6, out=.6)
        done(p, f'cast_chainlightning_{i}', mix(1.3, (0, 1, bend(z[i], .9, .6)), (.07, .8, bend(z[i + 1], 1.1, .7)), (.15, .6, bend(z[(i + 2) % 3], 1.3, .9)), (0, .7, low(200, 50, .5, .12)), (0, .3, chime(1., 1800, r, 5, .4))), -4, k=1.5)
        done(p, f'hit_chainlightning_{i}', mix(.7, (0, 1, bend(z[(i + 1) % 3], 1.3, 1)), (0, .5, air(.3, 2500, 10000, .001, .04, r))), -6, out=.2)
        done(p, f'hit_thunderstorm_{i}', mix(1.8, (0, 1, thunder(1.7, r, .8)), (0, .5, bend(z[i], .8, .6))), -4, k=1.5, out=.6)
        done(p, f'hit_meteorshower_{i}', mix(2., (0, 1.5, low(120, 28, 1.3, .36)), (0, 1, air(1.4, 60, 1300, .002, .28, r)), (.04, .8, rocks(1.7, r, 6, .8)), (.1, .4, fire(1.8, r) * env(round(1.8 * R), .05, .5))), -3.5, k=1.7, out=.6)
        done(p, f'hit_heavenswrath_{i}', mix(2., (0, 1, thunder(1.8, r)), (0, .6, bells(1.8, (293.7 * u, 587, 880, 1174), .5)), (0, .5, choir(1.6, (293.7, 440), r) * env(round(1.6 * R), .01, .4) * .5)), -3.5, k=1.5, out=.6)
        done(p, f'hit_divinejudgment_{i}', mix(1.7, (0, .9, low(200, 55, .7, .2)), (0, .8, bells(1.6, (440 * u, 659, 880, 1318), .5)), (0, .5, air(.9, 1500, 9000, .01, .2, r)), (0, .4, choir(1.4, (440, 659), r) * env(round(1.4 * R), .02, .35))), -5, out=.5)
def middle(p):
    r = rng_(20)
    done(p, 'cast_minorheal_0', mix(1.9, (0, .7, bells(1.8, (523, 784, 1046, 1568), .6)), (.05, .5, chime(1.8, 1568, r, 14, .9)), (0, .3, air(1.6, 1500, 7000, .4, .5, r))), -7, out=.6)
    done(p, 'cast_magicshield_0', mix(1.6, (0, .8, rise(140, 420, .35)), (.3, .9, bells(1.2, (330, 495, 660, 990), .45)), (0, .5, whoosh(.9, 400, 5000, .35, r)), (.3, .4, ice(.6, r, 2, .8))), -5, out=.5)
    done(p, 'hit_magicshield_0', mix(.9, (0, 1, bells(.9, (330, 700, 1290, 2100), .25)), (0, .5, air(.3, 900, 5000, .001, .05, r)), (0, .6, low(220, 90, .3, .07))), -6, out=.25)
    done(p, 'cast_infernowave_0', mix(2.1, (0, 1, whoosh(2., 90, 1800, .3, r)), (0, 1, fire(2., r) * env(round(2. * R), .15, .8)), (0, 1.1, low(110, 34, 1.3, .4)), (.05, .5, norm(bend(old('brute_roar_0'), .5, .4))[:round(1.8 * R)])), -4, k=1.5, out=.6)
    done(p, 'cast_iceprison_0', mix(1.8, (0, .7, whoosh(.5, 800, 8000, .5, r)), (.16, 1, ice(1.5, r, 11, .8)), (.16, 1, low(180, 45, .6, .15)), (.2, .35, chime(1.5, 2000, r, 10, .7))), -4.5, bright=8000, out=.5)
    done(p, 'cast_blink_0', mix(.9, (0, 1, back(whoosh(.35, 300, 6000, .15, r))), (.34, 1, low(260, 50, .4, .1)), (.34, .6, whoosh(.5, 900, 9000, .08, r)), (.3, .4, chime(.6, 1200, r, 4, .4))), -6, out=.25)
    done(p, 'cast_meteorstrike_0', mix(1.5, (0, .9, rise(60, 210, 1.3) ), (0, .8, whoosh(1.5, 90, 2600, .85, r)), (0, .5, fire(1.5, r) * (t(1.5) / 1.5) ** 1.3)), -5, out=.15, a=.02)
    done(p, 'hit_meteorstrike_0', mix(3.6, (0, 1.9, low(105, 24, 2.2, .6)), (0, 1.1, air(2.6, 45, 1100, .002, .5, r)), (0, .6, air(.4, 1800, 9000, .001, .06, r)), (.05, 1, rocks(3., r, 14, .7)), (.1, .5, fire(3.4, r) * env(round(3.4 * R), .1, 1.2))), -2.5, k=2, out=1.2, tail=2.6, bright=3800)
    done(p, 'cast_gravitycrush_0', mix(1.9, (0, 1.1, rise(34, 120, 1.7)), (0, .6, back(air(1.7, 80, 1600, .002, .5, r))), (0, .5, norm(bend(old('creak_0'), .4, .3))[:round(1.5 * R)])), -5, out=.15, a=.02)
    done(p, 'hit_gravitycrush_0', mix(2.2, (0, 1.9, low(190, 26, 1.6, .42)), (0, .9, rocks(1.8, r, 7, .6)), (0, .5, norm(old('doorbreak_0'))[:round(1.8 * R)]), (0, .4, bells(1.6, (55, 82, 123), .6))), -3, k=1.9, out=.7)
    done(p, 'cast_thunderstorm_0', mix(3.2, (0, 1, thunder(3.1, r, .35)), (.8, .6, thunder(2.3, rng_(23), .5)), (0, .5, whoosh(2.6, 100, 1400, .5, r))), -4, k=1.4, out=1)
    done(p, 'cast_souldrain_0', mix(1.8, (0, .9, norm(bend(old('howler_inhale_0'), .6, .8))[:round(1.7 * R)]), (0, .6, choir(1.7, (98, 116.5), r) * env(round(1.7 * R), .3, .7) * .7), (0, .6, low(90, 45, 1., .35))), -5, out=.5)
def great(p):
    r = rng_(40)
    done(p, 'cast_dragonfire_0', mix(2., (0, 1, norm(bend(old('brute_roar_0'), .62, .5))[:round(1.9 * R)]), (0, .6, norm(bend(old('howler_scream_0'), .45, .36))[:round(1.8 * R)] * env(round(1.8 * R), .05, .7)), (.05, 1, fire(1.9, r) * env(round(1.9 * R), .1, .8)), (0, 1, low(95, 36, 1.2, .4))), -3.5, k=1.6, out=.6)
    done(p, 'cast_frozenapocalypse_0', mix(3.4, (0, 1.5, low(130, 30, 1.6, .45)), (0, 1, whoosh(3., 200, 7000, .2, r)), (.05, 1, ice(2.9, r, 26, .7)), (.1, .4, choir(2.8, (110, 164.8, 220), r) * env(round(2.8 * R), .1, 1.) * .6), (.2, .3, chime(3., 1900, r, 18, .9))), -3, k=1.4, out=1, bright=7000)
    done(p, 'cast_blackhole_0', mix(2.8, (0, 1.2, back(low(120, 28, 1.3, .5))), (1.2, 1.6, low(70, 24, 1.5, .6)), (0, .7, back(air(1.3, 100, 3000, .002, .4, r))), (1.2, .5, choir(1.5, (55, 58.3, 82.4), r) * env(round(1.5 * R), .02, .6))), -4, k=1.5, out=.6)
    done(p, 'hit_blackhole_0', mix(2.4, (0, .8, back(whoosh(.4, 200, 6000, .1, r))), (.38, 1.8, low(240, 26, 1.7, .45)), (.38, .8, air(1.5, 80, 5000, .001, .2, r)), (.4, .5, chime(1.8, 1100, r, 12, .8))), -3, k=1.7, out=.8)
    done(p, 'cast_resurrection_0', mix(3.6, (0, .7, choir(3.4, (146.8, 220, 293.7, 370), r) * env(round(3.4 * R), .7, 1.3)), (.1, .8, bells(3.2, (293.7, 440, 587, 740, 1174), 1.2)), (.2, .4, chime(3., 1480, r, 20, 1.)), (0, .5, fire(3.2, r) * env(round(3.2 * R), .6, 1.)), (.3, .5, norm(bend(old('stalker_leap_0'), 1.5, 1.9))[:round(.9 * R)])), -4.5, out=1.1)
    done(p, 'hit_resurrection_0', mix(2., (0, 1, bells(1.9, (587, 880, 1174, 1760), .7)), (0, .6, whoosh(1.4, 500, 6000, .3, r)), (0, .5, norm(old('heart')))), -5, out=.7)
    done(p, 'cast_meteorshower_0', mix(3., (0, 1, rise(38, 130, 2.6)), (0, .9, whoosh(3., 70, 1800, .7, r)), (.3, .6, rocks(2.4, r, 5, .5)), (0, .5, fire(3., r) * (t(3.) / 3))), -4, out=.5, a=.03)
    done(p, 'cast_arcanetornado_0', mix(2.6, (0, 1, whoosh(2.5, 120, 3000, .45, r)), (0, .7, norm(bend(old('spell_vortex_0'), .7, 1.))[:round(2.3 * R)]), (.1, .4, chime(2.3, 1300, r, 16, .7)), (0, .9, low(80, 40, 1.5, .5))), -4, out=.7)
    k = t(3.); tick = np.zeros(len(k)); at = 0.; gap = .09
    while at < 2.4: add(tick, modes(.12, ((1900, 1, .02), (3100, .6, .012), (880, .5, .03))), at, 1); gap *= 1.24; at += gap
    done(p, 'cast_timestop_0', mix(3., (0, .8, tick), (0, 1.4, low(160, 24, 2.2, .7)), (0, .7, back(air(.5, 300, 7000, .002, .2, r))), (.45, .6, bells(2.4, (220, 311, 440, 622), 1.1)), (0, .5, norm(bend(old('spell_barrier_0'), 1., .3))[:round(2.8 * R)])), -4, out=.9)
    done(p, 'hit_timestop_0', mix(1.6, (0, 1, back(mix(1.2, (0, 1, tick[:round(1.2 * R)])))), (.9, .9, low(120, 60, .5, .15)), (.2, .5, back(bells(1., (440, 622), .5)))), -6, out=.3)
    done(p, 'cast_divineprotection_0', mix(2.8, (0, .8, bells(2.7, (196, 392, 587, 784, 1174), 1.2)), (0, .6, choir(2.5, (196, 293.7, 392), r) * env(round(2.5 * R), .15, 1.)), (0, .8, low(150, 55, .9, .25)), (.1, .3, chime(2.4, 1568, r, 12, .9))), -4.5, out=.9)
def last(p):
    r = rng_(60)
    done(p, 'cast_solarflare_0', mix(3.2, (0, 1.6, low(170, 30, 1.8, .5)), (0, 1, air(2.6, 120, 4000, .004, .45, r)), (.02, .8, fire(3., r) * env(round(3. * R), .05, 1.)), (0, .6, choir(2.6, (220, 277, 330, 440), r) * env(round(2.6 * R), .02, .9)), (0, .4, bells(2.8, (440, 660, 880), 1.))), -3, k=1.7, out=1)
    done(p, 'cast_heavenswrath_0', mix(3.2, (0, .8, choir(3., (146.8, 220, 293.7, 440), r) * env(round(3. * R), .25, 1.1)), (.1, 1, thunder(3., r, .6)), (0, .6, bells(3., (146.8, 293.7, 440, 587), 1.3)), (0, .7, rise(60, 180, .5))), -3.5, k=1.4, out=1)
    done(p, 'cast_voidcollapse_0', mix(3.4, (0, .9, back(whoosh(1.1, 120, 7000, .1, r))), (0, 1., norm(bend(old('glass_0'), .4, .25))[:round(2.4 * R)]), (1., 1.8, low(150, 22, 2.2, .7)), (1., .6, choir(2.3, (49, 51.9, 73.4, 77.8), r) * env(round(2.3 * R), .01, .9)), (1., .6, rocks(2.2, r, 9, .5))), -3.5, k=1.6, out=1)
    done(p, 'hit_voidcollapse_0', mix(3., (0, .9, back(air(.5, 200, 7000, .001, .2, r))), (.48, 2, low(260, 22, 2.2, .6)), (.48, 1, air(2., 60, 4500, .001, .3, r)), (.5, .7, rocks(2.3, r, 10, .6)), (.5, .5, ice(2., r, 8, .5))), -2.5, k=1.9, out=1, tail=2.4)
    wing = np.zeros(round(2.4 * R)); [add(wing, whoosh(.5, 90, 1500, .45, r), .55 * i, 1 - .2 * i) for i in range(4)]
    done(p, 'cast_celestialwings_0', mix(2.6, (0, 1, wing), (0, .6, chime(2.4, 1174, r, 18, 1.)), (0, .6, bells(2.4, (294, 440, 659, 880), .9)), (0, .4, choir(2.2, (294, 440), r) * env(round(2.2 * R), .2, .8))), -5, out=.8)
    done(p, 'cast_supernova_0', mix(1.3, (0, 1, rise(70, 900, 1.15)), (0, .9, back(air(1.15, 200, 8000, .002, .4, r))), (0, .5, rise(140, 1350, 1.15))), -6, out=.04, a=.02)
    done(p, 'hit_supernova_0', mix(4.6, (0, 2, low(220, 20, 3.4, .9)), (0, 1.1, air(3.8, 40, 2600, .002, .8, r)), (0, .6, air(.6, 2000, 10000, .001, .1, r)), (.05, .6, choir(4., (110, 138.6, 164.8, 220, 277), r) * env(round(4. * R), .05, 1.5)), (.1, .5, chime(4., 1318, r, 30, 1.3))), -2, k=1.9, out=1.8, tail=3)
    g = ice(3., r, 14, .45)
    done(p, 'cast_realitybreak_0', mix(3.6, (0, 1.2, norm(bend(old('glass_0'), .55, .4))[:round(2.2 * R)]), (0, 1, g), (0, 1.5, low(200, 25, 1.6, .5)), (.1, .6, back(choir(2.6, (82.4, 87.3, 123.5), r) * env(round(2.6 * R), .01, .8))), (.3, .5, norm(bend(old('spell_barrier_0'), .5, 1.6))[:round(2.6 * R)])), -3.5, k=1.5, out=1)
    done(p, 'hit_realitybreak_0', mix(3., (0, 1.9, low(300, 24, 2., .5)), (0, 1.2, ice(2.6, r, 20, .6)), (0, .7, air(1.8, 100, 7000, .001, .25, r)), (.05, .5, chime(2.6, 950, r, 16, .9))), -2.5, k=1.7, out=1)
    done(p, 'cast_divinejudgment_0', mix(4.4, (0, 1, choir(4.2, (110, 164.8, 220, 277, 330), r) * env(round(4.2 * R), .5, 1.7)), (0, .8, bells(4., (110, 220, 330, 440, 660), 1.9)), (1.6, .7, bells(2.6, (110, 220, 330, 440), 1.5)), (0, .9, low(90, 40, 1.5, .5))), -4, out=1.4, tail=2.8)
    done(p, 'cast_planetarydevastation_0', mix(3.2, (0, 1.3, rise(22, 74, 3.1)), (0, 1, filt(r.standard_normal(round(3.1 * R)), 30, 420) * (t(3.1) / 3.1) ** 1.5 * 2), (.2, .7, rocks(2.8, r, 10, .5)), (0, .6, choir(3., (55, 58.3, 82.4, 110), r) * (t(3.) / 3)), (0, .5, norm(bend(old('creak_0'), .3, .2))[:round(2.6 * R)])), -3.5, k=1.4, out=.15, a=.05)
    done(p, 'hit_planetarydevastation_0', mix(5.6, (0, 2.2, low(90, 18, 4.4, 1.2)), (0, 1.3, air(4.8, 30, 1400, .002, 1.1, r)), (0, .7, air(.7, 1500, 9000, .001, .1, r)), (.05, 1.2, rocks(5., r, 26, .55)), (.3, .5, fire(5., r) * env(round(5. * R), .2, 1.8)), (.15, .8, norm(bend(old('doorbreak_0'), .5, .4))[:round(3. * R)])), -1.8, k=2.1, out=2.2, tail=3, bright=3600)
    done(p, 'cast_godform_0', mix(4.6, (0, .9, rise(55, 220, 1.1)), (1.05, 1.8, low(200, 32, 2.2, .7)), (1.05, 1, choir(3.4, (146.8, 185, 220, 293.7, 440), r) * env(round(3.4 * R), .02, 1.6)), (1.05, .8, bells(3.4, (146.8, 293.7, 440, 587, 880), 1.6)), (1.1, .5, chime(3.3, 1174, r, 26, 1.2)), (1.05, .6, thunder(3., r, .6))), -3, k=1.5, out=1.5, tail=2.8)
def rest(p):
    r = rng_(80); n = round(4 * R); k = np.arange(n) / R; loop = lambda name, y, rms, peak=-9: p(name, level(y, peak, rms), 'thing', loop=True); W = lambda lo, hi: wrap_filt(r.standard_normal(n), lo, hi); fl = norm(fit(np.tile(old('burn_loop'), 3), 4.) * np.minimum(1, np.minimum(k, 4 - k) * 8)); tone = lambda *f: sum(np.sin(2 * pi * round(x * 4) / 4 * k + i) for i, x in enumerate(f)) / len(f)
    grow = dict(arcane=mix(1.2, (0, .8, rise(220, 880, 1.15)), (0, .4, chime(1.2, 1500, r, 8, .4)), (0, .4, back(air(1.15, 800, 6000, .002, .4, r)))), fire=mix(1.2, (0, 1, fire(1.2, r) * (t(1.2) / 1.2) ** 1.4), (0, .7, rise(70, 170, 1.15)), (0, .4, back(air(1.15, 200, 2500, .002, .4, r)))), frost=mix(1.2, (0, .7, back(ice(1.15, r, 7, 1.4))), (0, .5, back(air(1.15, 2500, 10000, .002, .4, r))), (0, .3, rise(500, 1400, 1.15))), storm=mix(1.2, (0, .9, norm(np.tile(old('arc_loop'), 3))[:round(1.2 * R)] * (t(1.2) / 1.2) ** 1.3), (0, .6, rise(90, 360, 1.15))), void=mix(1.2, (0, 1, rise(42, 130, 1.15)), (0, .7, back(air(1.15, 90, 2000, .002, .4, r))), (0, .4, back(choir(1.15, (73.4, 77.8), r) * env(round(1.15 * R), .01, .5)))), light=mix(1.2, (0, .7, choir(1.2, (293.7, 440), r) * (t(1.2) / 1.2) ** 1.3), (0, .5, chime(1.2, 1760, r, 9, .6)), (0, .4, rise(294, 588, 1.15))))
    for name, y in grow.items(): done(p, f'gather_{name}_0', y, -8, out=.06, a=.03, wet=.18, tail=.9)
    loop('weave_dragonfire', fl + 1.1 * norm(W(50, 420)) * (.6 + .4 * np.sin(2 * pi * 3.5 * k)) + .5 * norm(W(700, 3600)), -19, -7); loop('weave_void', norm(tone(41, 43.5, 61.5, 82)) + .5 * norm(W(60, 500)) * (.5 + .5 * np.sin(2 * pi * .75 * k)) + .25 * norm(W(900, 3000)) * (.5 + .5 * np.sin(2 * pi * 1.25 * k + 1)), -21)
    rain = norm(W(2200, 9000)) * .5 + norm(W(700, 2200)) * .25; loop('weave_storm', rain + .9 * norm(W(35, 200)) * (.35 + .65 * slow(n, 2, wrap=True, seed=4)), -22); loop('weave_wind', norm(W(140, 900)) * (.55 + .45 * np.sin(2 * pi * 1.25 * k)) + .5 * norm(W(900, 3600)) * (.5 + .5 * np.sin(2 * pi * 1.25 * k + 1.5)) + .3 * tone(110, 165), -20)
    loop('weave_soul', norm(choir(4., (98, 103.75, 146.75), r, True)) + .5 * norm(W(300, 1100)) * (.5 + .5 * np.sin(2 * pi * 2.5 * k)), -23); loop('weave_rift', norm(tone(55, 58.25, 110, 116.5)) * (.6 + .4 * np.sin(2 * pi * 1.5 * k)) + .35 * norm(W(3000, 9000)) * (np.sin(2 * pi * 6 * k) > .2) + .4 * norm(W(80, 600)), -22); loop('weave_holy', norm(choir(4., (146.75, 220, 293.75, 440), r, True)) + .4 * tone(146.75, 293.75, 440, 587.25), -22)
    tk = np.zeros(n); [add(tk, modes(.3, ((1400, 1, .04), (2300, .5, .03), (620, .6, .08))), a, g) for a, g in ((.02, 1), (1.02, .7), (2.02, 1), (3.02, .7))]; loop('weave_time', tk + .30 * tone(110, 116.5, 220) + .12 * norm(W(200, 900)), -25)
    done(p, 'react_0', mix(1.5, (0, 1.3, low(240, 42, .9, .24)), (0, .8, air(.9, 300, 6000, .001, .14, r)), (0, .6, bells(1.3, (466, 698, 932, 1397), .35)), (0, .5, ice(1.2, r, 4, 1.))), -4, k=1.6, out=.4); done(p, 'art_off_0', mix(1.3, (0, .8, back(chime(1., 1046, r, 10, .6))), (.1, .5, air(1., 1200, 7000, .05, .3, r)), (0, .4, low(300, 120, .5, .15))), -9, out=.4)
    done(p, 'wand_out_0', mix(.9, (0, .7, norm(old('hand_fabric_0'))), (.05, .6, whoosh(.35, 900, 7000, .4, r)), (.2, .6, chime(.65, 1568, r, 4, .5))), -9, out=.25); done(p, 'wand_away_0', mix(.7, (0, .6, whoosh(.3, 700, 5000, .3, r)), (.2, .9, norm(old('hand_fabric_0'))), (.22, .5, norm(old('hand_wood_0')))), -11, out=.2)
    ui = lambda name, y, peak: p(name, level(edges(near(norm(y), .25, 1.2, 6000), .002, .3), peak), 'ui')
    ui('art_turn', mix(.35, (0, 1, bells(.34, (1174, 1760), .07)), (0, .25, air(.1, 2500, 9000, .001, .02, r))), -14); ui('art_empty', mix(.5, (0, 1, low(200, 110, .4, .09)), (.02, .5, air(.3, 400, 2000, .002, .05, r))), -11)
    ui('art_unlock', mix(2.2, *[(.11 * i, .8, bells(1.5, (f, f * 2, f * 3), .45)) for i, f in enumerate((587, 740, 880, 1174))], (.3, .4, chime(1.8, 2349, r, 14, .7))), -7); ui('art_level', mix(1.9, *[(.09 * i, .8, bells(1.4, (f, f * 2.01), .4)) for i, f in enumerate((440, 659, 880))], (.1, .35, chime(1.5, 1760, r, 9, .6))), -8)
    ui('art_rank', mix(4.4, (0, .7, rise(110, 440, .7)), (.65, 1.2, low(180, 48, 1.4, .4)), *[(.65 + .13 * i, .7, bells(3., (f, f * 1.5, f * 2), 1.1)) for i, f in enumerate((294, 440, 587, 880))], (.65, .8, choir(3.4, (146.8, 220, 293.7, 370), r) * env(round(3.4 * R), .08, 1.3)), (.8, .4, chime(3.2, 1174, r, 24, 1.1))), -5)
