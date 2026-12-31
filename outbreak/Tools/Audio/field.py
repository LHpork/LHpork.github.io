"""Field recordings (field.opus; field.txt says where each begins and whose it is; all CC0, see ASSETS.md) made into the rooms, machines, blows and tools of the game."""
import os, subprocess
import numpy as np
from dsp import *
from cuts import trim, snap, ring, peaks
from fight import fit, add, near
HERE = os.path.dirname(os.path.abspath(__file__)); _all = None
def rec(name, a=0., b=None):
    global _all
    if _all is None:
        x = np.frombuffer(subprocess.run(['ffmpeg', '-v', 'error', '-i', os.path.join(HERE, 'field.opus'), '-ac', '1', '-ar', str(R), '-f', 'f32le', '-'], capture_output=True, check=True).stdout, '<f4')
        _all = x, {l.split()[0]: tuple(int(q) for q in l.split()[1:3]) for l in open(os.path.join(HERE, 'field.txt')) if l.strip()}
    p, n = _all[1][name]; x = _all[0][p:p + n].astype('f8'); return x[round(a * R):None if b is None else round(b * R)]
def mix(sec, *parts):
    """Laid over each other: (sound, begins at, loudness), each as loud as the next at 1."""
    y = np.zeros(round(sec * R)); [add(y, x / max(1e-9, np.abs(x).max()), at, g) for x, at, g in parts]; return y
def one(x): return x / x.std()
def hit(name, pitch=1., lo=None, hi=None, k=.1): x = shift(snap(trim(rec(name), 46), k), pitch); return filt(x, lo, hi) if lo or hi else x
def under(f, sec, d, drop=1.2): k = t(sec); return np.sin(sweep(f * (1 + drop * np.exp(-k * 14)))) * np.exp(-k / d) * np.minimum(k / .004, 1)      # weight below a blow
def cloud(x, sec, seed, piece=2.4):
    """A long even stretch out of a short one: pieces of it from anywhere, laid over each other, that close in a circle."""
    r = np.random.default_rng(seed); n = round(sec * R); m = round(piece * R); w = np.sin(np.linspace(0, np.pi, m)); count = round(sec / piece * 2); y = np.zeros(n)
    for i in range(count): a = int(r.integers(0, max(1, len(x) - m))); np.add.at(y, (np.arange(m) + round(i * n / count)) % n, fit(x[a:], piece) * w)
    return y
def bed(x, sec, seed=1, pitch=1., lo=None, hi=None):
    """A steady recording as a loop for two ears: two stretches of it, so that it is wide."""
    x = shift(x, pitch) if pitch != 1 else x; c = 1.5; n = round((sec + c) * R); far = max(0, len(x) - n); a, b = (ring(x[p:p + n], c) if len(x) >= n else cloud(x, sec, seed + p) for p in (0, far or 1)); y = np.stack([a + .35 * b, b + .35 * a], 1); y = y[:round(sec * R)]
    if lo or hi: y = wrap_filt(y, lo, hi)
    return y / y.std()
def far(tr, sounds, count, gain, seed, wet=1.4, sec=4, bright=1800):
    """Single things somewhere else in the building."""
    r = np.random.default_rng(seed); s = len(tr) / R; at = (np.arange(count) + r.uniform(.1, .9, count)) * s / count
    for i in range(count): x = sounds[int(r.integers(len(sounds)))]; x = shift(x, r.uniform(.85, 1.12)); put(tr, reverb(x / np.abs(x).max(), wet, sec, bright), at[i], gain * r.uniform(.35, 1), r.uniform(-.9, .9))
def drops():
    """Every drop of water there is, one by one."""
    return [edges(e, .002, .08) for n, k in (('drops', 26), ('dripecho', 26), ('dripmetal', 26)) for e in peaks(rec(n), gap=.10, under=k, tail=.10, floor=-70) if len(e) < .9 * R]
def creaks():
    return [edges(trim(x, 24), .02, .2) for x in (rec('hinge1', .7, 1.8), rec('hinge1', 2.2, 5), rec('hinge3', .2, 2.7), rec('hinge4', 1.6, 4.4), rec('creak1', 2, 2.6), rec('creak1', 3.5, 4.2), rec('creak2', .1, .8), rec('creak2', 3., 4.), rec('dock', 2.2, 3.2))]
def clangs(): return [snap(rec(n)) for n in ('metal12', 'bang6', 'clank', 'metalslam', 'bang8', 'lid4', 'shelf1', 'metal10')]

# How loud each kind is to an ear (see ear), so that the sounds of one kind match and none stands above what the game was mixed for.
LOUD = dict(arc_loop=38, bandage=33, baton_loop=34, baton_on=33, bolt_hit=35, bolt_shot=36, bone=35, breath_near=36, breech_open=32, breech_shut=33, burn_loop=36, cart=33, crank_loop=35, crawl=32, creak=33, disperse=38, distant=38, door=37, door_motor=33, drag=32, drip=31, drop=31, dry=27, fall_heavy=34, flare_shot=36, flesh=35, glass=41, gore_drop=31,
    hide_curtain=31, hide_sheet=30, hide_vines=31, hide_wardrobe=33, hide_cupboard=33, hide_drawer=33, hide_fridge=33, hide_oven=35, hide_drum=34, hide_machine=35, hide_panel=34, hide_hatch=36, hide_stall=33, hide_shut=34,
    hand_fabric=26, hand_glass=34, hand_plastic=28, inject=32, lift_loop=36, limb_off=39, load=30, metal_fall=39, power_down=36, power_up=35, recharge=30, room_dark=20, room_duct=25, room_facility=23, room_growth=25, room_lab=23, room_reactor=24, room_tunnel=24, scratch=36, siren_loop=37, slam=37, socket_in=35, spark=33, splash=37, steps_far=30, throw=30, water_loop=30, wet_move=33, wind_loop=35, zap=35)
def ear(x):
    """The loudest third of a second as an ear weighs it: little of the lows, most of the middle."""
    x = x if x.ndim == 1 else x.mean(1); n = 2205; k = max(1, len(x) // n); x = np.pad(x, (0, max(0, n - len(x))))[:k * n].reshape(k, n); f = np.fft.rfftfreq(n, 1 / R) ** 2 + 1e-9
    a = 12194. ** 2 * f ** 2 / ((f + 20.6 ** 2) * np.sqrt((f + 107.7 ** 2) * (f + 737.9 ** 2)) * (f + 12194. ** 2)); e = np.sort((np.abs(np.fft.rfft(x * np.hanning(n), axis=1)) ** 2 * a ** 2).sum(1))[::-1]; return 10 * np.log10(e[:6].mean() + 1e-12)
def mixed(p):
    """Passes each sound on at the loudness of their kind. The highest peaks give way, never by more than a little."""
    def put_(name, x, kind, loop=False):
        x = np.asarray(x); g = LOUD[name.rstrip('0123456789').rstrip('_')] - ear(x); top = db(-1.2); g = min(g, 20 * np.log10(top / np.abs(x).max()) + 6); y = x * db(g); m = np.abs(y).max()
        if m > top * .7: k = top * .7; y = np.where(np.abs(y) > k, np.sign(y) * (k + (top - k) * np.tanh((np.abs(y) - k) / (top - k))), y)
        p(name, y, kind, loop)
    return put_

def rooms(p):
    p = mixed(p)
    S = 24; c = clangs(); d = drops(); k = creaks()
    x = bed(rec('airvent'), S) + .40 * bed(rec('bathfan'), S, lo=300) + .25 * bed(rec('acunit'), S, lo=90); far(x, c, 4, 2.4, 1); far(x, [shift(q, .6) for q in k], 1, .8, 2); p('room_facility', level(x, -5, -26), 'room', loop=True)          # ventilation, and a building round it
    x = bed(rec('fridge'), S) + .30 * bed(rec('compfan'), S) + .30 * bed(rec('smallfan'), S, lo=500) + .16 * bed(rec('emroom'), S, lo=140); far(x, [snap(rec(n)) for n in ('button1', 'ratchet1', 'inter1')], 4, .5, 3, .5, 1.2, 5000); p('room_lab', level(x, -5, -28), 'room', loop=True)      # coolers, small electronics
    x = bed(rec('wind2'), S, 5, lo=45, hi=500) * .8 + .5 * bed(rec('wind1'), S, 6, .7, hi=900) * (.4 + .9 * slow(S * R, .3, seed=7))[:, None]; far(x, d, 30, 1.9, 8, .9, 2.6, 6000); far(x, c, 3, 1.4, 9, 2, 6, 1200); p('room_tunnel', level(x, -4, -25), 'room', loop=True)       # wind far off, drips
    x = bed(rec('largefan'), S, 1, .55) + .6 * bed(rec('furnace'), S, 2, .5) + .45 * bed(rec('train2'), S, 3, .6, hi=700) + .30 * bed(rec('acunit'), S, 4, .75) + .22 * bed(rec('machine4'), S, 5, .7, lo=200); q = np.arange(len(x)) / R; x *= (1 + .22 * np.sin(2 * pi * q * 17 / S))[:, None]; far(x, c, 3, 2.2, 10); p('room_reactor', level(x, -4, -22), 'room', loop=True)     # a big slow machine
    w = [edges(e, .01, .1) for n in ('goosh1', 'goosh3', 'goosh2') for e in peaks(filt(shift(rec(n), .62), 130, 4500), gap=.08, under=17, tail=.12, floor=-60) if .08 * R < len(e) < 2.2 * R]; x = bed(rec('airvent'), S, 1, .6) * .8 + .22 * bed(rec('goosh1'), S, 2, .5, 150, 1800); far(x, w, 26, 1.6, 11, .5, 1.2, 3500); far(x, [shift(rec('bubbles', a, a + 1.2), .7) for a in (.5, 2, 4)], 5, .5, 12, .6, 1.5, 3000)
    q = np.arange(len(x)) / R; x += (np.sin(2 * pi * round(47 * S) / S * q) * 1.2 * (.5 + .5 * np.sin(2 * pi * q * 8 / S)) ** 3)[:, None]; p('room_growth', level(x, -5, -26), 'room', loop=True)      # something alive in the walls
    x = bed(rec('fakethunder'), S, 1, .8) * .55 * (.3 + .9 * slow(S * R, .25, seed=13))[:, None] + .6 * bed(rec('wind1'), S, 2, .55, hi=420) + .10 * bed(rec('fridge'), S, 3, lo=300); far(x, [shift(q, .55) for q in k], 4, 1.1, 14, .9, 3, 2200); far(x, c, 3, 1.5, 15, 2, 6, 1000); far(x, d, 5, 1.1, 16, 1, 2.6, 5000); p('room_dark', level(x, -5, -27), 'room', loop=True)                     # the power is out: nothing runs, everything settles
    x = bed(rec('airvent'), S, 3, .9) + .6 * bed(rec('bathfan'), S, 4, .8, 180); x = x * .8 + .5 * wrap_filt(x, 170, 240) + .35 * wrap_filt(x, 390, 520); far(x, [filt(snap(rec(n)), 150) for n in ('sheet3', 'sheet6', 'shelf2')], 3, .9, 17, .8, 1.6, 1800); p('room_duct', level(x, -5, -26), 'room', loop=True)       # inside a pipe of sheet metal
    x = bed(rec('water2'), 6, 1, lo=90) + .7 * bed(rec('water3'), 6, 2, lo=150) + .35 * bed(rec('water1'), 6, 3, lo=300) + .25 * bed(rec('sink'), 6, 4, lo=900); p('water_loop', level(x, -5, -21), 'room', loop=True)
    x = bed(rec('wind1'), 5, 1, 1.1, 60) + .8 * bed(rec('wind2'), 5, 2, 1.3, 50); p('wind_loop', level(x, -5, -20), 'room', loop=True)          # round your ears when you are fast
    r = np.random.default_rng(18); good = sorted(d, key=lambda e: -len(e))[:40]
    for i in range(7): e = good[int(r.integers(len(good)))]; p(f'drip_{i}', level(edges(fit(near(np.pad(shift(e, r.uniform(.75, 1.1)), (0, R)), .5, 1.8, 6000), 1.2), .001, .4), -8), 'thing')
    for i, (q, f) in enumerate(zip(k, (.5, .42, .45, .6, .55, .5, .6, .5, .7))): y = np.pad(shift(q, f), (0, R)); p(f'creak_{i}', level(edges(near(y, .5, 2.2, 2600), .02, .6), -7), 'thing')

def machines(p):
    p = mixed(p)
    def turn(sec, *parts): return ring(sum(g * one(fit_loop(filt(shift(rec(n), f), lo, hi), sec + .8)) for n, f, lo, hi, g in parts), .8)[:round(sec * R)]
    def fit_loop(x, sec): return x[:round(sec * R)] if len(x) >= sec * R else cloud(x, sec, 5, 1.2)
    p('door_motor', level(turn(4, ('spin', .95, 40, 3000, 1), ('chairwheel', .6, 120, 4000, .5), ('machine4', .8, 300, 5000, .18)), -6, -20), 'thing', loop=True)
    p('lift_loop', level(turn(4, ('train1', .62, 40, 2600, 1), ('dehum', .7, 35, 400, .7), ('wash', .8, 50, 2500, .35), ('rattle1', .8, 250, 5000, .3)), -5, -18), 'thing', loop=True)
    c = sorted(peaks(rec('ratchet1'), gap=.03, under=20, tail=.05) + peaks(rec('ratchet2'), gap=.03, under=20, tail=.05), key=lambda e: -np.abs(e).max())[:7]; x = np.zeros((round(1.225 * R), 2)); b = hit('thunk3', 1.6, 90)[:round(.12 * R)]
    for i, e in enumerate(c): e = shift(snap(e), .62 + .02 * (i % 3)); put(x, edges(e / np.abs(e).max(), .001, .02), .01 + i * .175, .8); put(x, edges(b / np.abs(b).max(), .002, .05), .012 + i * .175, .4)
    p('crank_loop', level(x[:, 0], -5), 'thing', loop=True)
    # current: what a coil hears beside a running computer, torn by the mains
    e = np.concatenate([rec('tower1', .2, 5), rec('tower2', .3, 7)]); n = round(3 * R); r = np.random.default_rng(56); b = np.interp(np.arange(n), np.arange(0, n + 500, 500), np.append(q := (r.random(n // 500 + 1) > .4) * r.random(n // 500 + 1) ** .7, q[0])[:n // 500 + 2]); q = np.arange(n) / R
    s = [snap(a) for a in peaks(filt(rec('crackle'), 900), gap=.03, under=16, tail=.03)]; x = one(ring(e[:n + R // 2], .5)[:n]) * (.55 + .45 * np.sign(np.sin(2 * pi * 100 * q))) * b + .25 * one(ring(rec('emroom', 1, 4.5), .5)[:n]); y = np.stack([x, x], 1); [put(y, a / np.abs(a).max() * 4, r.uniform(0, 3), r.uniform(.3, 1)) for a in s[:26]]; p('arc_loop', level(y[:, 0], -6, -21), 'thing', loop=True)
    for i in range(4):
        y = one(filt(e[round((.4 + i * 1.7) * R):][:round(.7 * R)], 500)) * .16 * np.exp(-t(.7) / .11); [add(y, a / np.abs(a).max(), at, g) for a, at, g in zip([s[int(j)] for j in r.integers(0, len(s), 9)], np.append(0, np.sort(r.beta(1, 3, 8) * .5)), np.append(1, r.uniform(.2, .8, 8)))]; p(f'spark_{i}', level(edges(near(y, .15, .6, 6000), .0005, .15), -5), 'thing')
    for i, (a, b, g) in enumerate((('metalslam', 'bang9', .62), ('metal12', 'bang1', .55), ('metalslam', 'cannon2', .5))): y = mix(2.4, (hit(a, g), 0, 1), (hit(b, g + .1), 0, .8), (under(38, 2.4, .32), 0, .75), (hit('metal07', .5), .015, .4)); p(f'slam_{i}', level(edges(drive(reverb(y / np.abs(y).max(), .45, 2.4, 1900, tail=False)[:, 0], 1.6), .001, .5), -.8), 'thing')
    x = shift(rec('engineoff'), .72); y = mix(4.6, (edges(x, .004, 1.4), .12, 1), (hit('metalslam', .7), 0, .7), (hit('bang3', .7), .02, .5), (hit('thunk2', .7), 3.2, .5), (shift(trim(rec('hinge2', 3.6, 4.6)), .3), 2.6, .12)); p('power_down', level(edges(reverb(y, .4, 3, 1700, tail=False)[:, 0], .004, 1), -1.5), 'far')
    y = np.zeros(round(4 * R)); [add(y, mix(1.2, (hit(a, f), 0, 1), (hit('thunk2', f), 0, .8)), at, g) for a, f, at, g in (('metalclose', .8, 0, 1), ('inter2', .7, .42, .75), ('metalclose', .9, .8, .8), ('inter2', .8, 1.05, .6))]; x = shift(rec('motoron', 1.2, 5), .55); x = x[:round(3.4 * R)]; add(y, edges(x / np.abs(x).max(), .3, 1.4), .6, .4); add(y, one(shift(rec('emroom', 0, 5), 1)[:round(3.2 * R)]) * np.minimum(t(3.2) / 1.5, 1) * .05, .8); p('power_up', level(edges(y, .001, .9), -2), 'far')
    x = rec('siren1', 2.0, 2.98); x = np.tile(ring(x, .3), 14); n = round(4.6 * R); q = np.arange(n) / R; f = .80 + .19 * np.sin(2 * pi * q / 4 - pi / 2); i = np.cumsum(f); y = np.interp(i, np.arange(len(x)), x); z = rec('siren2', 3.2, 4.9); z = np.tile(ring(z, .4), 9); y = one(y) + .6 * one(np.interp(np.cumsum(f * .985), np.arange(len(z)), z)); y = ring(y, .6); w = reverb(y, .5, 2.6, 2600, loop=True)[:, 0]; p('siren_loop', level(wrap_filt(w, 200, 3200), -5, -18), 'far', loop=True)      # an old siren on a wall, turning up and down
    x = sum(g * one(cloud(filt(rec(n), lo, 9000), 3, s_, 1.4)) for n, lo, g, s_ in (('fire1', 90, 1, 1), ('fire2', 60, .6, 2))); y = np.stack([x, x], 1); f = [snap(a) for a in peaks(filt(rec('fire3'), 700), gap=.03, under=22, tail=.03)] + s[:12]; [put(y, a / np.abs(a).max() * 5, r.uniform(0, 3), r.uniform(.2, 1)) for a in f]; p('burn_loop', level(y[:, 0], -6, -21), 'thing', loop=True)

def things(p):
    p = mixed(p)
    for i, a in enumerate(('chairroll1', 'chairroll2', 'chairroll3', 'chairwheel', 'chairroll2')):          # a wheeled trolley, going past
        x = trim(rec(a), 30); x = shift(x, .8 + .05 * i); m = round(.62 * R); s = (len(x) - m) * (i + 1) // 7; y = one(edges(filt(x[s:s + m], 90, 5000), .08, .2)); q = trim(filt(rec('rattle1', .6 + i * .5, 1.4 + i * .5), 300)); add(y, edges(one(q), .01, .1), .03, .5); p(f'cart_{i}', level(edges(near(y, .15, .7), .05, .2), -6), 'thing')
    for i, (a, f) in enumerate((('chairroll1', .5), ('drawer', .6), ('bin2', .7), ('chairroll3', .45))): x = filt(shift(rec(a, .5, 1.5), f), 50, 2600)[:round(.75 * R)]; q = filt(shift(rec('sawscrape1', .4 + .3 * i, 1.4 + .3 * i), .4), 120, 2400)[:round(.75 * R)]; y = one(fit(edges(x, .05, .2), .8)) + .55 * one(fit(edges(q, .05, .2), .8)); p(f'drag_{i}', level(edges(near(y, .2, .8, 2400), .04, .25), -6), 'thing')
    for i, (a, b) in enumerate((('metalfall1', 'metalfall3'), ('metalfall4', 'lid3'), ('metalfall3', 'clank'), ('lid1', 'metalfall2'), ('metal12', 'lid6'))): p(f'metal_fall_{i}', level(edges(near(mix(2.8, (hit(a, .85), 0, 1), (hit(b, .75), .16 + .05 * i, .55)), .5, 2.4, 3600), .001, .7), -4), 'thing')
    for i, (a, f) in enumerate((('metalfall4', .9), ('case1', .8), ('plastic7', .9), ('drawershut', 1.), ('thunk3', 1.1))): p(f'drop_{4 + i}', level(edges(fit(hit(a, f, 60), .75), .002, .15), -5), 'thing')
    for i, (a, b) in enumerate((('window', (.7, 1.9)), ('window', (2.95, 4.6)), ('glassbreak', (0, 1.4)), ('glassboom', (0, 1.2)))): y = mix(3.6, (snap(rec(a, *b)), 0, 1), (hit('shatter1'), .03, .5), (hit('glassfall2'), .30, .30), (hit('glassfall4'), .55, .22), (hit('glassfall3', .95), .95, .13)); p(f'glass_{2 + i}', level(edges(near(y, .3, 1.8, 6000), .001, .8), -1.5), 'thing')
    for i, (a, f) in enumerate((('glasshit1', .8), ('glasshit2', .75), ('glassfall1', .7), ('glasshit1', .68), ('glasshit2', .62))): p(f'hand_glass_{i}', edges(fit(mix(.4, (hit(a, f), 0, .5), (hit('thunk3', 1.7 - .08 * i, 90), 0, .8)), .4), .001, .08), 'hit')
    cloth = [e for n in ('fabric2', 'fabric3', 'fabric4', 'fabric1') for e in peaks(filt(rec(n), 60), gap=.06, under=12, tail=.06, floor=-60) if .06 * R < len(e) < 1.2 * R]; cloth = sorted(cloth, key=lambda e: -np.abs(e).max())[:6]
    for i, a in enumerate(('carpet0', 'carpet1', 'carpet3', 'carpet0', 'carpet1')): p(f'hand_fabric_{i}', level(edges(mix(.34, (hit(a, .8 + .08 * i), 0, 1), (edges(cloth[i], .004, .05), .01, .5)), .001, .08), -6), 'hit')
    for i, (a, f) in enumerate((('plastic6', .9), ('plastic7', 1.), ('plastic8', .95), ('case3', .8), ('case2', .8))): p(f'hand_plastic_{i}', level(edges(fit(hit(a, f, 70), .32), .001, .08), -4), 'hit')
    for i, (a, f) in enumerate((('splash8', .8), ('splash7', .85), ('splash11', .75), ('splash5', .7))): p(f'splash_{2 + i}', level(edges(near(mix(1.8, (hit(a, f), 0, 1), (hit('splash1', .8), .12, .4), (hit('slime10', .7), 0, .4)), .2, 1.), .002, .6), -3), 'thing')
    for i, (a, b) in enumerate((('tape2', 'fabric3'), ('tape1', 'fabric4'))): y = mix(1.3, (edges(trim(filt(rec(a, 0, 1.0), 120), 26), .02, .1), 0, 1), (edges(filt(rec(b, .2, .9), 90), .05, .1), .5, .8)); p(f'bandage_{i}', level(edges(y, .01, .15), -8), 'thing')
    y = mix(.8, (hit('spring3', 1.1), 0, .8), (edges(filt(rec('air2', 0, .5), 900), .03, .3), .07, .45), (hit('button1', 1.2), .5, .35)); p('inject_0', level(edges(y, .001, .1), -6), 'thing')
    p('socket_in', level(edges(near(mix(1.5, (hit('metalclose', .8), 0, 1), (hit('thunk2', .9), 0, .8), (hit('wrench7', .7), .16, .4), (under(44, 1.5, .2), 0, .4)), .2, 1.), .001, .4), -3), 'thing')
    for i, (a, f) in enumerate((('swish1', .7), ('swish3', .75), ('swish6', .7))): p(f'throw_{i}', level(edges(fit(shift(trim(rec(a)), f), .6), .01, .1), -9), 'thing')
    for i, (a, b) in enumerate((('metalopen', 'metalclose'), ('hinge5', 'metalslam'))): y = mix(2.2, (hit('metalopen', .7), 0, .6), (edges(one(filt(shift(rec('chairroll2', .3, 1.6), .7), 80, 4000)), .1, .3), .1, .5), (hit(b, .65), 1.25, 1), (under(48, .8, .14), 1.25, .5)); p(f'door_{2 + i}', level(edges(near(y, .3, 1.4, 2600), .004, .4), -3), 'thing')

def weapons(p):
    p = mixed(p)
    e = rec('tower4', .5, 14); h = [snap(a) for a in peaks(filt(rec('crackle'), 900), gap=.03, under=16, tail=.03)]; r = np.random.default_rng(41); n = round(2 * R); q = np.arange(n) / R
    g = np.interp(np.arange(n), np.linspace(0, n, 61), np.append(k := .25 + r.random(60) ** 3, k[0])); x = one(ring(filt(e, 700)[:n + R // 2], .5)[:n]) * g * (.6 + .4 * np.sign(np.sin(2 * pi * 100 * q))) + .35 * one(ring(rec('phone1', 3, 5.5), .5)[:n]); p('baton_loop', level(x, -8, -24), 'thing', loop=True)
    y = mix(.6, (hit('button2', 1.2), 0, .5), (edges(one(filt(rec('tower2', 1, 1.5), 900)) * np.linspace(.2, 1, round(.5 * R)), .02, .2), .05, .5), (h[0], .09, .6)); p('baton_on', level(edges(y, .001, .08), -6), 'thing')
    for i in range(3):
        y = one(filt(e[round((1 + 3 * i) * R):][:round(.6 * R)], 500)) * .22 * np.exp(-t(.6) / .14) * (.55 + .45 * np.sign(np.sin(2 * pi * 100 * t(.6)))); [add(y, h[int(j)] / np.abs(h[int(j)]).max(), at, w) for j, at, w in zip(r.integers(0, len(h), 14), np.append(0, np.sort(r.beta(1, 2.2, 13) * .42)), np.append(1, r.uniform(.3, .9, 13)))]
        add(y, hit('slap2', .8, 60), 0, .5); add(y, under(62, .3, .07), 0, .6); p(f'zap_{i}', level(edges(near(y), .0005, .1), -3), 'thing')
    y = mix(1.2, (edges(filt(shift(rec('phone3', 2, 4.2), 1.6), 200), .2, .4), 0, .6), (hit('button1', 1.1), 0, .5), (edges(filt(rec('tower1', 6, 7.2), 1200), .3, .3), .1, .3)); p('recharge_0', level(edges(y, .003, .3), -9), 'thing')
    for i, a in enumerate(('wrench2', 'button1')): p(f'dry_{i}', level(edges(fit(hit(a, 1.05), .16), .0005, .05), -9), 'hit')
    p('breech_open', level(edges(mix(.55, (hit('spring1'), 0, .6), (hit('inter1', .9), .15, 1), (hit('wrench7', .9), .17, .35)), .0005, .1), -6), 'hit'); p('breech_shut', level(edges(mix(.5, (hit('ratchet1'), 0, .3), (hit('inter2', .95), .09, 1), (hit('spring5', .9), .10, .45)), .0005, .1), -5), 'hit')
    for i, (a, b) in enumerate((('inter1', 'button2'), ('metalclose', 'wrench2'))): p(f'load_{i}', level(edges(mix(.45, (edges(filt(rec('sawscrape1', .8, .95), 400), .02, .05), 0, .3), (hit(a, 1.1), .11, 1), (hit(b), .13, .4)), .001, .1), -8), 'hit')
    y = mix(1.7, (hit('cannon3', .85), 0, 1), (under(52, .7, .1), 0, .6), (edges(filt(rec('air1', 0, 1.5), 900), .05, 1), .04, .30), (hit('spring3'), 0, .3)); p('flare_shot_0', level(edges(near(y, .3, 1.4), .001, .4), -2.5), 'thing')
    y = mix(1.4, (hit('spring5', .6), 0, 1), (hit('bang8', 1.1), 0, .8), (hit('thunk2', 1.1), 0, .6), (edges(shift(snap(rec('wobble2')), .7), .001, .5), .005, .35), (edges(rec('air2', 0, .4), .002, .3), .01, .25)); p('bolt_shot_0', level(edges(near(y, .25, 1.2), .0005, .4), -2.5), 'thing')
    for i, (a, w) in enumerate((('metalhit2', 'wobble5'), ('metalhit5', 'wobble2'))): p(f'bolt_hit_{i}', level(edges(near(mix(1.4, (hit(a, .8), 0, 1), (hit('thunk3', 1.2), 0, .7), (edges(snap(rec(w)), .001, .6), .004, .4)), .2, .9), .0005, .5), -4), 'thing')      # it stands in the wall and sings
    y = mix(1.4, (edges(shift(rec('air1'), .8), .02, .7), .01, 1), (edges(filt(shift(rec('air2'), .5), 150, 3000), .01, .5), 0, .6), (hit('spring1'), 0, .4)); p('disperse_0', level(edges(y, .002, .4), -6), 'thing')

def flesh(p):
    """A melon came to harm for this."""
    p = mixed(p)
    wet = [snap(e) for n in ('goosh1', 'goosh2', 'goosh3', 'goosh5') for e in peaks(filt(rec(n), 160), gap=.05, under=14, tail=.08, floor=-60) if .05 * R < len(e) < .9 * R]; wet = sorted(wet, key=lambda e: -np.abs(e).max())[:24]; r = np.random.default_rng(42); some = lambda: edges(shift(wet[int(r.integers(len(wet)))], r.uniform(.65, .95)), .003, .06)
    for i, (a, b) in enumerate((('slap2', 'mud2'), ('slap1', 'slime4'), ('hammer', 'mud17'), ('slap3', 'slime15'), ('slap2', 'mud13'))): p(f'flesh_{i}', level(edges(near(mix(.55, (hit(a, .8, 45), 0, 1), (hit(b, .85, 60), .004, .7), (under(68, .4, .05), 0, .55), (some(), .05, .45))), .0005, .1), -3), 'hit')
    for i, (a, b) in enumerate((('crack1', 'crack6'), ('crack2', 'crack5'), ('crack3', 'crack4'), ('crack4', 'crack1'))): p(f'bone_{i}', level(edges(near(mix(.6, (hit(a, .75), .004, 1), (hit(b, .7), .05, .6), (hit('hammer', .8), 0, .7), (under(60, .4, .05), 0, .5), (some(), .08, .35))), .0005, .1), -3), 'hit')
    for i, a in enumerate(('mud10', 'mud25', 'mud23', 'slime13')): p(f'gore_drop_{i}', level(edges(near(mix(.4, (hit(a, .85), 0, 1), (some(), .03, .5))), .001, .08), -7), 'hit')
    for i, a in enumerate(('rip1', 'rip2')): y = mix(1.2, (edges(filt(shift(trim(rec(a), 30), .75), 90), .002, .2), 0, 1), (hit('crack1', .7), .04, .8), (hit('crack3', .65), .17, .7), (hit('crack2', .7), .30, .5), (hit('mud19', .75), .34, .8), *((some(), r.uniform(.05, .8), .5) for _ in range(5))); p(f'limb_off_{i}', level(edges(near(y), .001, .25), -3), 'hit')
    for i, (a, b) in enumerate((('thud1', 'mud19'), ('thud2', 'mud17'), ('thud1', 'mud4'))): y = mix(1.4, (hit(a, .95), 0, 1), (hit('fabric2', .8), .01, .35), (hit(b, .7), .02, .5), (hit('shelf2', .7), 0, .4), (hit('thud2', 1.1), .21, .4), (hit('slap3', .7), .23, .25), (some(), .3, .2)); p(f'fall_heavy_{i}', level(edges(near(y, .25, 1.2, 1800), .001, .4), -2), 'thing')
    for i in range(4): y = np.zeros(round(2.8 * R)); at = .05; [add(y, one(some()) * np.sin(pi * (j + .5) / 9), .05 + j * .27 + r.uniform(0, .1), r.uniform(.4, 1)) for j in range(9)]; add(y, one(edges(filt(shift(rec('goosh1', 1 + i, 3 + i), .55), 110, 1500), .3, .6)), 0, .35); p(f'wet_move_{i}', level(edges(near(y, .25, 1, 2200), .02, .4), -9), 'thing')

def dread(p):
    """What is there before anything is seen."""
    p = mixed(p)
    r = np.random.default_rng(45); nails = [edges(filt(shift(trim(rec(n, a, b), 30), f), 300, 7000), .03, .1) for n, a, b, f in (('scrape2', .3, 1.2, .5), ('scrape3', .4, 1.4, .45), ('scrape3', 2, 3, .42), ('sawscrape1', .5, 1.6, .7), ('sawscrape2', .3, 1.1, .6), ('scrape3', 3.4, 4.4, .5))]
    for i in range(4):
        y = np.zeros(round(2.6 * R)); at = .05
        while at < 1.9: x = nails[int(r.integers(len(nails)))]; d = r.uniform(.14, .42); a = int(r.integers(0, max(1, len(x) - round(d * R)))); add(y, edges(one(x[a:a + round(d * R)]), .03, .06), at, r.uniform(.4, 1)); at += d + r.choice([.03, .06, .4], p=[.5, .3, .2])
        p(f'scratch_{i}', level(edges(near(y, .25, 1), .003, .3), -7), 'thing')
    plate = [filt(hit(n, f), 60, 2600) for n, f in (('sheet3', .5), ('sheet6', .5), ('shelf1', .8), ('shelf2', .8), ('thunk3', .8), ('metal07', .6))]
    for i in range(3): y = np.zeros(round(2.9 * R)); [add(y, (q := plate[int(r.integers(len(plate)))]) / np.abs(q).max(), a, r.uniform(.4, 1)) for a in np.cumsum(r.uniform(.14, .38, 9)) if a < 2.4]; add(y, one(edges(filt(shift(rec('fabric4', .2, 2.4), .9), 100, 1800), .1, .5)), .1, .05); p(f'crawl_{i}', level(edges(near(y, .45, 1.8, 1500), .002, .4), -5), 'thing')      # something goes along a duct or over a ceiling
    a = [trim(x, 30) for x in (rec('beast', 0, 2.3), rec('beast', 2.35, 4.8), rec('scared', 1.1, 2.3), rec('breathing', 1.7, 3), rec('breathing', 3.3, 4.8))]
    for i, (u, v, f) in enumerate(((0, 1, .72), (2, 0, .62), (3, 1, .55))): y = np.zeros(round(5.2 * R)); add(y, edges(one(shift(a[u], f))[:round(2.4 * R)], .15, .5), .05, .8); add(y, edges(one(shift(a[v], f * .92))[:round(2.6 * R)], .2, .9), 2.45, 1); p(f'breath_near_{i}', level(edges(near(filt(y, 90), .1, .6, 3000), .01, .5), -9), 'voice')
    st = [snap(e) for n in ('steps1', 'steps2', 'steps3') for e in peaks(rec(n), gap=.10, under=20, tail=.10, floor=-60)]; st = sorted(st, key=lambda e: -np.abs(e).max())[:14]
    for i in range(3): y = np.zeros(round(4 * R)); [add(y, mix(.5, (shift(st[int(r.integers(len(st)))], .7), 0, .8), (hit('stairs', .8, 50, 900)[:round(.3 * R)], 0, .6)), .1 + j * (.56 - .05 * i) + r.uniform(0, .05), r.uniform(.6, 1)) for j in range(5 + i % 2)]; p(f'steps_far_{i}', level(edges(filt(reverb(y, 1.1, 2.8, 1400, tail=False)[:, 0], 60, 1800), .002, .6), -6), 'thing')
    for i, (n, f, a, b) in enumerate((('bang6', .5, 0, 1.4), ('thunder', .75, 0, 5), ('fakethunder', .9, 2, 9), ('metalslam', .4, 0, .6))): x = snap(rec(n, a, b)) if i in (0, 3) else trim(rec(n, a, b)); y = reverb(np.pad(shift(x, f), (0, 3 * R)), 1.8, 6, 1300, tail=True)[:, 0]; p(f'distant_{6 + i}', level(edges(trim(filt(y, 40, 2600), 50), .01, 1.5), -3), 'far')

def hiding(p):
    """What somebody hides behind being moved: every kind by its own recording, so that an ear learns to tell them apart."""
    p = mixed(p); H = lambda n, a, b, f=1., lo=None, hi=None: edges(shift(filt(rec(n, a, b), lo, hi) if lo or hi else rec(n, a, b), f), .02, .10); T = lambda n, f=1., lo=None, hi=None: hit(n, f, lo, hi)
    def out(name, i, sec, *parts): p(f'hide_{name}_{i}', level(edges(mix(sec, *parts), .004, .12), -4), 'thing')
    for i, f in enumerate((.92, 1.0, 1.1)):
        c = [T(n, f * 1.5, 1800) for n in ('ratchet1', 'ratchet2', 'button1')]; o = i % 3; w = 'fabric%d'
        out('curtain', i, 1.1, (H(w % (1 + o), 0, .9, f), 0, 1), (H('swish1', 0, .6, .7 * f, 200), .12, .4), *[(c[(j + i) % 3], .05 + j * .085 + .01 * ((j * 7 + i) % 3), .20 - .015 * j) for j in range(7)])      # cloth, and the rings on their rod
        out('sheet', i, 1.0, (H(w % (2 + o), 0, .8, 1.25 * f, 250), 0, 1), (H('swish2', 0, .5, .9 * f, 400), .2, .5))
        out('vines', i, 1.2, (H(w % (4 - o), 0, .9, 1.5 * f, 900), 0, 1), (T('crack%d' % (1 + o), 1.4, 900), .18, .22), (T('crack%d' % (4 + o % 3), 1.6, 1200), .47, .16), (H('plastic%d' % (6 + o), 0, .5, 1.3, 1500), .1, .35))
        out('wardrobe', i, 1.5, (T('case%d' % (1 + o), .8 * f), 0, .6), (H(('hinge3', 'hinge4', 'hinge1')[o], (.34, 1.6, .7)[o], (1.54, 2.8, 1.8)[o], .8 * f), .04, 1), (H('rolling1', 0, 1., .8 * f, hi=2500), .1, .5))
        out('cupboard', i, 1.0, (T('case%d' % (1 + o), 1.2 * f), 0, .9), (H('drawer', 0, .7, 1.1 * f), .05, .8), (T('lid1', 1.2 * f), .5, .3))
        out('drawer', i, 1.1, (H('drawer', 0, 1., .85 * f), 0, 1), (T('shelf%d' % (1 + i % 2), .9 * f, hi=3000), .72, .4))
        out('fridge', i, 1.2, (T('thud%d' % (1 + i % 2), 1.3 * f), 0, .8), (H('sheet3', 0, .5, .8, 300), .03, .3), (H('fridge', 0, 1.2, 1.1 * f), .05, .35), (T('bottle', 1.1 * f), .42, .16))
        out('oven', i, 1.3, (T('metalopen', .8 * f), 0, 1), (H('hinge2', 0, .7, .8 * f, 200), .1, .7), (T('lid%d' % (3 + i % 2), .8 * f), .62, .5))
        out('drum', i, 1.2, (T('button%d' % (1 + i % 2), .8 * f), 0, .6), (T('lid6', .7 * f), .07, .8), (H('spin', 0, .9, .8 * f), .12, .5))
        out('machine', i, 1.4, (T('metal%s' % ('07', '10', '12')[o], .85 * f), 0, .7), (H('scrape%d' % (2 + i % 2), 0, .9, .9 * f), .06, 1), (T('rattle%d' % (1 + i % 2), 1. * f), .3, .3))
        out('panel', i, 1.4, (H('chairroll%d' % (1 + o), 0, .9, .7 * f, hi=3500), .04, .8), (T('creak%d' % (1 + o), .8 * f), 0, .8), (T('thunk%d' % (2 + i % 2), .8 * f), .75, .5))
        out('hatch', i, 1.6, (T('metalslam', .75 * f), 0, .5), (H('rolling2', 0, 1.2, .8 * f), .08, 1), (H('scrape%d' % (3 - i % 2), 0, .8, .7 * f), .1, .7), (T('metal12', .6 * f), 1.05, .6))
        out('stall', i, .9, (T('wrench%d' % (2 if i % 2 else 7), 1.2 * f), 0, .8), (H('hinge5', 0, .6, 1.1 * f), .08, .8), (T('plastic%d' % (6 + o), .8 * f), .55, .4))
        out('shut', i, .7, (T('case%d' % (3 - o), .9 * f), 0, 1), (T('thunk%d' % (2 + i % 2), .9 * f), .015, .6), (T('drawershut', f), .01, .5))
