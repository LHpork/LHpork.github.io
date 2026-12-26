"""The score. One tempo (90 to the minute) and one scale (D, with the flat second that will not settle) for the whole hunt, so that every
layer can lie over every other one: the sound director fades them by what is happening to the listener. Bars are 2.6667 s, loops 8 bars.
Themes of their own: the menu, the holding area, the results."""
from dsp import *
BPM = 90; BEAT = 60 / BPM; BAR = BEAT * 4; L = BAR * 8
hz = lambda m: 440 * 2 ** ((m - 69) / 12)
def blank(bars=8): return np.zeros((round(BAR * bars * R), 2))
def pad(m, sec, cut=900, a=1.2, r=1.6, det=.004, breath=.15):
    """Bowed, not quite in tune with itself."""
    n = round(sec * R); out = np.zeros((n, 2)); k = np.arange(n) / R; f = hz(m)
    for i, d in enumerate((-1, -.4, .3, 1)): vib = 1 + d * det + .0018 * np.sin(2 * pi * (4.4 + i * .3) * k + i); out += stereo(saw(f * vib, sec, .4), d * .7) * .3
    e = np.minimum(1, k / a) * np.minimum(1, (sec - k) / r); return filt(out, 60, cut, 2) * (e * (1 + breath * np.sin(2 * pi * k / sec * 3)))[:, None]
def bow(m, sec, a=.4): k = t(sec); f = hz(m) * (1 + .003 * np.sin(2 * pi * 5.1 * k) * np.minimum(k, 1)); y = filt(saw(f, sec, .8), 200, 2600) + .10 * filt(noise(sec), 1500, 5000); return y * np.minimum(1, k / a) * np.minimum(1, (sec - k) / .35)
def bell(m, d=1.6, sec=5): f = hz(m); return modes(sec, [(f, 1, d), (f * 2.0, .5, d * .6), (f * 2.98, .32, d * .45), (f * 4.2, .2, d * .28), (f * 5.43, .1, d * .2)]) * np.minimum(1, t(sec) / .002)
def felt(m, sec=4): f = hz(m); k = t(sec); y = sum(np.sin(2 * pi * f * h * (1 + .0004 * h * h) * k) / h ** 1.7 * np.exp(-k * (.7 + .35 * h)) for h in range(1, 9)); y[:900] += filt(noise(900 / R), 100, 900) * np.linspace(.3, 0, 900); return edges(filt(y, 40, 1900), .004, .4)
def drum(f=52, d=.35, click=.4, sec=1.3): k = t(sec); return drive(np.sin(sweep(f * (1 + 2.2 * np.exp(-k * 32)))) * np.exp(-k / d), 1.7) + filt(noise(sec), 200, 3000) * np.exp(-k / .02) * click
def tom(f=95, d=.25): return drum(f, d, .25, .9)
def tick(lo=3000, hi=11000, d=.02): return filt(noise(.12), lo, hi) * np.exp(-t(.12) / d)
def scrape(sec, lo, hi, up=True): n = round(sec * R); k = np.linspace(0, 1, n); x = filt(noise(sec), lo, hi); m = modes(sec, [(lo * q, .5, 9) for q in (1, 1.34, 1.87)]); return (x * .6 + m * .3) * (k ** 2 if up else (1 - k) ** 2)
def low(m, sec, bite=1.5): k = t(sec); y = drive(saw(hz(m), sec, .25) * .7 + np.sin(2 * pi * hz(m) * k) * .8, bite); return filt(y, 28, 420) * np.minimum(1, k / .01) * np.minimum(1, (sec - k) / .06)
D = 38  # D2
def cells(p):
    def out(name, x, rms, peak=-2.5): p('music_' + name, level(x, peak, rms), 'music', loop=True)
    # 1 the place itself: a floor of sound that is always there
    x = blank(); [put(x, pad(m, BAR * 5, c, 3, 3), a * BAR, g, w) for m, a, g, w, c in ((D - 12, 0, .9, 0, 300), (D - 12, 4, .9, 0, 260), (D - 5, 0, .30, -.4, 500), (D - 4, 4, .28, .4, 480), (D + 12, 2, .10, .6, 700), (D + 13, 6, .10, -.6, 700))]; out('calm', reverb(x, .5, 4.5, 1800, True), -23)
    x = blank(); [put(x, reverb(bell(m), .9, 5, 3500), a * BEAT, g, w) for m, a, g, w in ((74, 2, .30, -.5), (75, 9, .18, .5), (69, 13.5, .22, .1), (74, 18, .24, .6), (68, 25, .18, -.6), (62, 29, .28, 0))]; out('lonely', x, -28)
    # 2 something is near: a pulse, and strings that cannot settle
    x = blank()
    for b in range(8): put(x, drum(41, .5, .05), b * BAR, .9); put(x, drum(41, .4, .03), b * BAR + BEAT * .75, .45); [put(x, tick(d=.012), b * BAR + BEAT * (i * .5), .05 * (1 + (i % 4 == 3)), (-1) ** i * .5) for i in range(8)]
    [put(x, low(m, BAR * 2 - .1, 1), b * BAR, .20) for b, m in ((0, D), (2, D), (4, D + 1), (6, D))]; out('near', reverb(x, .3, 2.2, 2500, True), -21)
    x = blank(); [put(x, pad(m, BAR * 2.6, 2400, .8, 1.4, .009, .4), a * BAR, .35, w) for m, a, w in ((74, 0, -.6), (75, .5, .6), (74, 2, .5), (77, 3, -.5), (75, 4, -.6), (76, 4.4, .6), (80, 6, .3), (81, 6.3, -.3))]; k = np.arange(len(x)) / R; x *= (.6 + .4 * np.sin(2 * pi * k * round(6.2 * len(x) / R) / (len(x) / R)) ** 2)[:, None]; out('dread', reverb(x, .6, 3.5, 4500, True), -24)
    # 3 it has seen you: drums, bass, and a figure that climbs
    x = blank()
    for b in range(8):
        for s, f, g in ((0, 48, 1), (.75, 48, .7), (1.5, 48, .9), (2, 48, .6), (2.75, 48, .95), (3.5, 48, .6)): put(x, drum(f, .22, .5), b * BAR + s * BEAT, g * .85)
        for s, f, g in ((1, 110, .8), (2.5, 98, .5), (3, 110, .85), (3.25, 92, .5), (3.75, 82, .6)): put(x, tom(f, .16), b * BAR + s * BEAT, g * .6, .4 if f > 100 else -.4)
        [put(x, tick(d=.018 if i % 4 else .05), b * BAR + i * BEAT / 4, (.10, .04, .07, .05)[i % 4], .3 * (-1) ** i) for i in range(16)]
        if b % 4 == 3: [put(x, tom(70 + i * 14, .12), b * BAR + (2 + i * .25) * BEAT, .3 + i * .07, -.6 + i * .17) for i in range(8)]
    out('chase_drums', reverb(x, .22, 1.6, 4000, True), -17, -1)
    x = blank()
    for b, m in enumerate((D, D, D + 1, D, D - 2, D - 2, D + 1, D - 1)): [put(x, low(m - 12 + (12 if i in (3, 11) else 0), BEAT / 4 * .92, 2.4), b * BAR + i * BEAT / 4, .55 if i % 4 else .75) for i in range(16) if i % 8 != 6]
    out('chase_bass', x, -20, -2)
    x = blank()
    for b, r in enumerate((62, 62, 63, 62, 60, 60, 63, 61)):
        fig = (0, 1, 0, 6, 0, 1, 0, 8) if b % 2 == 0 else (0, 1, 3, 6, 7, 6, 3, 1); [put(x, bow(r + 12 * (b > 3) + q, BEAT / 2 * .9, .02), b * BAR + i * BEAT / 2, .22, -.5 + .14 * i) for i, q in enumerate(fig)]
    [put(x, scrape(BAR, 900, 5000), b * BAR, .08, w) for b, w in ((3, -.6), (7, .6))]; out('chase_high', reverb(x, .4, 2.4, 5000, True), -22)
    # 4 you are the hunter: slow, heavy, pleased
    x = blank()
    for b in range(8): put(x, drum(36, .7, .2, 1.8), b * BAR, 1); put(x, drum(36, .5, .1), b * BAR + BEAT * 2.5, .6); put(x, tom(62, .3), b * BAR + BEAT * 3, .35, -.4); put(x, tick(1200, 5000, .05), b * BAR + BEAT * 2, .12, .4)
    [put(x, low(m, BAR - .05, 3), b * BAR, .42) for b, m in enumerate((D - 12, D - 12, D - 11, D - 12, D - 12, D - 12, D - 6, D - 11))]; out('hunter', reverb(x, .3, 2.6, 2200, True), -19)
    x = blank(); [put(x, filt(drive(pad(m, BAR * 1.5, 1300, .3, .8, .012), 2.5), 90, 1500), a * BAR, .30, w) for m, a, w in ((50, 0, -.3), (51, 1.5, .4), (50, 4, .3), (56, 5.5, -.4))]; [put(x, scrape(BAR * .75, 300, 1500, False), a * BAR, .16, w) for a, w in ((1, .5), (3, -.5), (5, -.4), (7, .5))]; out('hunger', reverb(x, .5, 3, 2500, True), -23)
    # 5 the last one: a slow line over a clock
    x = blank(); [put(x, tick(1800, 7000, .015), i * BEAT, .16 if i % 2 else .22, (-1) ** i * .35) for i in range(32)]; [put(x, bow(m, d * BEAT + .3, .5), a * BEAT, .30, .1) for m, a, d in ((62, 0, 6), (65, 6, 2), (64, 8, 4), (63, 12, 4), (62, 16, 6), (70, 22, 2), (69, 24, 5), (63, 29, 3))]; [put(x, pad(m, BAR * 2.4, 700, .8, 1), a * BAR, .30) for m, a in ((50, 0), (53, 0), (48, 2), (55, 2), (46, 4), (53, 4), (45, 6), (51, 6))]; out('last', reverb(x, .5, 3.4, 4000, True), -20)
    # 6 the way out: everything drives, and for once there is a fifth
    x = blank()
    for b in range(8): [put(x, drum(50, .2, .5), b * BAR + i * BEAT, .8) for i in range(4)]; [put(x, tick(d=.02 if i % 2 else .045), b * BAR + i * BEAT / 4, .09, .4 * (-1) ** i) for i in range(16)]; [put(x, tom(100 - 8 * (i % 3), .14), b * BAR + s * BEAT, .45, (-1) ** i * .4) for i, s in enumerate((.75, 1.5, 2.75, 3.5))]
    for b, m in enumerate((D, D, D + 5, D + 5, D + 3, D + 3, D + 1, D + 7)): [put(x, low(m - 12, BEAT / 2 * .9, 2), b * BAR + i * BEAT / 2, .5) for i in range(8)]
    for b, c in enumerate(((62, 69, 74), (62, 69, 77), (67, 74, 79), (67, 74, 82), (65, 72, 77), (65, 72, 81), (63, 70, 75), (69, 73, 79))): [put(x, bow(q, BAR * .98, .15), b * BAR, .13, -.5 + .5 * i) for i, q in enumerate(c)]
    out('escape', reverb(x, .28, 2, 4500, True), -17, -1)
    # menu: a felt piano in a very large empty room
    x = blank(12); seq = [(0, (38, 57, 62, 65)), (3, (62,)), (4, (69,)), (6, (68,)), (8, (34, 58, 62, 65)), (11, (65,)), (12, (64,)), (14, (62,)), (16, (43, 55, 58, 62)), (19, (67,)), (20, (70,)), (22, (69,)), (24, (45, 57, 61, 64)), (27, (63,)), (28, (61,)), (32, (38, 57, 62, 65)), (35, (74,)), (36, (77,)), (38, (76,)), (40, (39, 58, 63, 67)), (43, (75,)), (44, (74,)), (46, (70,))]
    for a, c in seq: [put(x, felt(m, 5), a * BEAT + i * .035, .34 if len(c) == 1 else .22, -.3 + .2 * i) for i, m in enumerate(c)]
    [put(x, pad(m, BAR * 4.4, 520, 2.4, 2.6), a * BAR, .26, w) for m, a, w in ((26, 0, 0), (45, 0, -.5), (22, 4, 0), (46, 4, .5), (26, 8, 0), (51, 8, -.4))]; out('menu', reverb(x, .75, 5, 3000, True), -21)
    # holding area: almost friendly
    x = blank(); [put(x, low(m, BEAT * 1.4, 1), b * BAR + s * BEAT, .30) for b, m in enumerate((D, D, D - 4, D - 4, D + 5, D + 5, D - 5, D - 5)) for s in (0, 2.5)]; [put(x, drum(58, .16, .12, .5), b * BAR + s * BEAT, .42) for b in range(8) for s in (0, 2.25)]; [put(x, filt(noise(.2), 900, 6000) * np.exp(-t(.2) / .05), b * BAR + s * BEAT, .10, .1) for b in range(8) for s in (1, 3)]; [put(x, tick(d=.012), i * BEAT / 2 + (.03 if i % 2 else 0), .06, .4 * (-1) ** i) for i in range(64)]
    for b, c in enumerate(((53, 57, 60, 64), (53, 57, 60, 64), (50, 53, 57, 60), (50, 53, 58, 62), (55, 58, 62, 65), (55, 58, 62, 65), (52, 55, 61, 64), (52, 55, 58, 61))): [put(x, felt(m, 2.6), b * BAR + (.02 * i) + (0 if b % 2 == 0 else BEAT * .5), .15, -.4 + .25 * i) for i, m in enumerate(c)]
    [put(x, reverb(bell(m, .5, 2.5), .6, 2.5), a * BEAT, .09, w) for m, a, w in ((81, 1.5, .5), (77, 5, -.5), (74, 9.5, .3), (76, 13, -.4), (82, 17.5, .5), (79, 21, -.2), (73, 25.5, .4), (76, 30, -.5))]; out('lobby', reverb(x, .3, 2, 4500, True), -21)
def hits(p):
    def out(name, x, peak=-1.5): p('sting_' + name, level(edges(x, .002, .8), peak), 'music')
    x = np.zeros((round(9 * R), 2)); put(x, scrape(3.0, 200, 3000), 0, .4); put(x, reverb(drum(34, 1.1, .8, 3), .7, 4, 1500), 3.0, 1.2); [put(x, reverb(pad(m, 4.5, 900, .05, 3.5, .01), .4, 3), 3.0, .32, w) for m, w in ((38, 0), (45, -.5), (51, .5), (26, 0))]; out('start', x[:round(8.6 * R)])
    x = np.zeros((round(8 * R), 2)); [put(x, reverb(drum(30 + i, .9, .9, 2.6), .7, 4, 1800), a, 1.1) for i, a in enumerate((0, .5, 1.0))]; [put(x, filt(drive(pad(m, 5.5, 2200, .02, 4.5, .02), 3), 60, 2600), 1.0, .26, w) for m, w in ((38, 0), (39, -.5), (44, .5), (50, -.2), (57, .3), (26, 0))]; put(x, scrape(1.0, 700, 6000), 0, .3); out('outbreak', x, -.8)
    x = np.zeros((round(3.4 * R), 2)); put(x, reverb(drum(44, .5, .9, 1.6), .5, 2, 2500), 0, 1); [put(x, bow(m, 1.8, .01) * np.exp(-t(1.8) / .7), 0, .25, w) for m, w in ((74, -.5), (75, .5), (80, 0), (81, .2))]; out('seen', x)
    x = np.zeros((round(5 * R), 2)); [put(x, reverb(bell(m, 1.2, 4), .7, 3), a, .3, w) for m, a, w in ((69, 0, -.3), (74, .18, .3), (81, .36, 0))]; [put(x, pad(m, 3.4, 900, .1, 2.4), .1, .25) for m in (50, 57, 62)]; out('task', x, -5)
    x = np.zeros((round(7 * R), 2)); [put(x, reverb(drum(40, .7, .5, 2), .6, 3), a, .9) for a in (0, 1.333, 2.0)]; [put(x, bow(m, 4.4, 1.2), .3, .22, w) for m, w in ((62, 0), (68, -.4), (74, .4))]; out('last', x)
    x = np.zeros((round(12 * R), 2)); [put(x, pad(m, d, 1500, .5, 2.4), a, .30, w) for m, a, d, w in ((38, 0, 5, 0), (57, 0, 5, -.5), (62, 0, 5, .5), (43, 2.67, 5, 0), (59, 2.67, 5, -.5), (62, 2.67, 5, .5), (38, 5.33, 6, 0), (54, 5.33, 6, -.5), (62, 5.33, 6, .5), (69, 5.33, 6, 0))]; [put(x, reverb(felt(m, 5), .6, 4), a, .5, w) for m, a, w in ((69, .0, 0), (74, 1.33, .2), (79, 2.67, -.2), (78, 4.0, .1), (74, 5.33, 0), (81, 6.67, .3))]; [put(x, reverb(drum(38, .8, .2, 2), .6, 3), a, .7) for a in (0, 2.67, 5.33)]; out('victory', x, -2)
    x = np.zeros((round(11 * R), 2)); [put(x, reverb(drum(32, 1.2, .5, 3), .7, 4, 1400), a, 1) for a in (0, 2.67, 5.33)]; [put(x, bow(m, d, .5), a, .26, w) for m, a, d, w in ((74, 0, 2.7, -.2), (73, 2.6, 2.7, .2), (70, 5.3, 4.5, 0), (62, 0, 5, .4), (63, 5.3, 4.5, -.4))]; [put(x, pad(m, 9.6, 500, .2, 4), 0, .34) for m in (26, 38, 45)]; out('defeat', x, -2)
    x = np.zeros((round(9 * R), 2)); [put(x, reverb(drum(36, .8, .8, 2.4), .6, 3), a, 1) for a in (0, .667, 1.333, 2.667)]; [put(x, filt(drive(pad(m, 6, 1400, .1, 3.6, .015), 3), 50, 1900), 2.667, .3, w) for m, w in ((38, 0), (45, -.5), (50, .5), (51, .1), (26, 0))]; out('hive', x, -1.5)                       # the infected have won
def run(p): cells(p); hits(p)
